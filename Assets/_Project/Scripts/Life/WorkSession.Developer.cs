using System;

namespace NthLife.Life
{
    /// <summary>
    /// 직장 단계의 개발자 쪽이에요 (구현계획_개발자특화 Task 3·4, D3~D8·D10, 결정 131·138): 기술 부채, 리팩토링 보너스,
    /// 스택 카드, 기술 블로그, 앱, 서버 증설, 칸을 마친 결과 알림. 회사원은 이 값을 받지 않아요 (부채 0, 카드 0).
    /// </summary>
    public sealed partial class WorkSession
    {
        // 종류(StackKind 순서)마다 모은 스택 카드 수예요.
        private readonly int[] _stacks = new int[Enum.GetValues(typeof(StackKind)).Length];
        private int _stackCarry;
        private int _appCarry;
        private bool _serversChosen;
        private WorkNews _news;

        /// <summary>기술 부채 (0~100, 개발자만). 입사 때 0이고 연말 결산 때 +10이에요 (D3).</summary>
        public int TechDebt { get; private set; }

        /// <summary>리팩토링 보너스 (0~5). 해 시작 실적에 더해요 (D4).</summary>
        public int RefactorBonus { get; private set; }

        /// <summary>마지막 리팩토링이 실제로 줄인 기술 부채 (0~30). 부채가 30보다 적었으면 그만큼만이에요.</summary>
        public int LastDebtCut { get; private set; }

        /// <summary>올해 리팩토링을 했는지. 결산하면 비워요.</summary>
        public bool RefactoredThisYear { get; private set; }

        /// <summary>마지막으로 받은 스택 카드 종류.</summary>
        public StackKind LastStack { get; private set; }

        /// <summary>모은 스택 카드 합계 (0~9).</summary>
        public int StackTotal
        {
            get
            {
                int total = 0;
                foreach (int count in _stacks)
                {
                    total += count;
                }

                return total;
            }
        }

        /// <summary>앱 진행 (0~6). 6이 차면 출시해요 (D5a).</summary>
        public int AppProgress { get; private set; }

        /// <summary>앱 상태. 한 판에 앱은 1개예요 (Q3 A).</summary>
        public AppState App { get; private set; }

        /// <summary>서버를 증설했는지. 증설 뒤에는 해마다 장애가 1번이에요 (D8).</summary>
        public bool ServersExpanded { get; private set; }

        /// <summary>
        /// 4단계 개발자가 서버 증설을 아직 안 골랐는지. 고를 때까지 결산할 수 없어요 (Q2 A). 이직·재입사한 회사에서는
        /// 그 회사 결산을 한 번 마친 뒤에 다시 물어요 (결정 413).
        /// </summary>
        public bool ServerOfferPending =>
            !_serversChosen && CompanyYears >= 1 && WorkRules.ServersOffered(_start.Career, Level);

        /// <summary>개발자인지. 업적 첫 배포가 읽어요 (결정 32).</summary>
        public bool IsDeveloper => _start.Career == Career.Developer;

        private bool AppLaunched => App == AppState.Hit || App == AppState.Flop;

        /// <summary>그 종류의 스택 카드 수 (0~3).</summary>
        public int StackCount(StackKind kind) => _stacks[(int)kind];

        /// <summary>칸을 마친 결과 알림을 꺼내요. 없으면 None이고, 꺼내면 비워요 (D10).</summary>
        public WorkNews TakeNews()
        {
            WorkNews news = _news;
            _news = WorkNews.None;
            return news;
        }

        /// <summary>
        /// 서버 증설 제안에 답해요. 제안이 있을 때 한 번만 되고 되돌릴 수 없어요. 증설하면 올해 아직 안 뜬 장애 하나를 빼고,
        /// 다음 해부터 장애가 1번이에요 (Q2 A, D8).
        /// </summary>
        public void ChooseServers(bool expand)
        {
            if (!ServerOfferPending)
            {
                throw new InvalidOperationException("지금은 서버 증설을 고를 때가 아니에요.");
            }

            _serversChosen = true;
            ServersExpanded = expand;
            if (expand)
            {
                Events.Drop(WorkEventKind.ServerOutage);
            }
        }

        // 칸을 마친 보기 id로 개발자 처리를 나눠요. 회사원이면 각 처리가 아무것도 안 해요.
        private void OnDeveloperChoice(string id)
        {
            if (id == RefactorId)
            {
                OnRefactor();
            }
            else if (id == StudyId)
            {
                OnStudy();
            }
            else if (id == BlogId)
            {
                OnBlog();
            }
            else if (id == AppId)
            {
                OnApp();
            }
        }

        // 해 시작 실적: 진로 능력치 + 리팩토링 보너스 + 부채 깎기, 0~100으로 잘라요 (D4).
        private int StartPerformance() =>
            Clamp100(CareerAbilityValue() + RefactorBonus + WorkRules.DebtPenalty(TechDebt));

        // 결산 끝(새 해 시작 앞)에 올해 리팩토링 표시를 비우고, 개발자면 부채를 +10 쌓아요 (100에서 멈춤, D3).
        private void EndDeveloperYear()
        {
            RefactoredThisYear = false;
            if (IsDeveloper)
            {
                TechDebt = Math.Min(WorkRules.DebtMax, TechDebt + WorkRules.DebtPerYear);
            }
        }

        // 이직·재입사 때 회사에 딸린 개발자 상태를 처음으로 돌려요: 기술 부채, 리팩토링 보너스·올해 리팩토링, 서버 증설과
        // 증설 카드 고름(4단계면 다시 물어요). 스택 카드·블로그·앱은 사람에게 딸려 이어져요 (결정 413).
        private void ResetCompanyDeveloper()
        {
            TechDebt = 0;
            RefactorBonus = 0;
            RefactoredThisYear = false;
            LastDebtCut = 0;
            ServersExpanded = false;
            _serversChosen = false;
        }

        // 리팩토링 한 칸: 부채 −30(0에서 멈춤), 깎기가 줄어든 만큼 실적을 바로 고쳐요. 그해 처음이면 보너스 +1
        // (최대 +5)이고 그해 실적에도 바로 +1이에요 (D3·D4).
        private void OnRefactor()
        {
            if (!IsDeveloper)
            {
                return;
            }

            int before = WorkRules.DebtPenalty(TechDebt);
            LastDebtCut = Math.Min(WorkRules.RefactorDebt, TechDebt);
            TechDebt -= LastDebtCut;
            int gain = !RefactoredThisYear && RefactorBonus < WorkRules.RefactorBonusMax ? 1 : 0;
            RefactorBonus += gain;
            RefactoredThisYear = true;
            AddPerformance(WorkRules.DebtPenalty(TechDebt) - before + gain);
            _news = WorkNews.Refactored;
        }

        // 개발자가 자기 공부 보기(StudyId) 한 칸을 마치면 칸 날수 비례 몫(한 해 4칸 1·0·1·1)만큼 카드를 받아요
        // (D5, 결정 397). 카드는 공부 효과(데이터의 능력치 +2)와 따로 세는 수라 효과를 더하지 않아요 (Q4 A).
        private void OnStudy()
        {
            if (!IsDeveloper)
            {
                return;
            }

            int cards = SlotWeight.Apply(1, _school.CompletedSlotInYear, ref _stackCarry);
            for (int i = 0; i < cards; i++)
            {
                DrawStack();
            }
        }

        // 기술 블로그 한 칸: 평판 +2 (0~100). 돈 10만 원은 데이터의 earn으로 들어와요 (D6).
        private void OnBlog()
        {
            if (!IsDeveloper)
            {
                return;
            }

            Reputation = Clamp100(Reputation + WorkRules.BlogReputation);
            _news = WorkNews.Blog;
        }

        // 앱 한 칸: 칸 날수 비례 몫(한 해 4칸 1·0·1·1)만큼 진행을 더해요. 6이 차면 세션 난수로 한 번 굴려
        // 대박(roll × 100 < 20)·쪽박을 정해요 (D5a, 결정 397). 출시한 앱은 보기에서 빠져요 (Q3 A).
        private void OnApp()
        {
            if (!IsDeveloper || AppLaunched)
            {
                return;
            }

            App = AppState.Building;
            int gain = SlotWeight.Apply(1, _school.CompletedSlotInYear, ref _appCarry);
            AppProgress = Math.Min(WorkRules.AppSlots, AppProgress + gain);
            if (AppProgress < WorkRules.AppSlots)
            {
                _news = WorkNews.AppProgress;
                return;
            }

            App = WorkRules.AppHits(_random.NextDouble()) ? AppState.Hit : AppState.Flop;
            _news = App == AppState.Hit ? WorkNews.AppHit : WorkNews.AppFlop;
        }

        // 3장이 안 찬 종류 가운데 (int)(NextDouble() × 남은 종류 수)번째를 골라요. 다 찼으면 굴리지 않고 알림도 없어요
        // (D5). "다 모았어요"는 마지막 카드가 들어온 칸에 한 번만이에요 (결정 410).
        private void DrawStack()
        {
            int open = Array.FindAll(_stacks, count => count < WorkRules.StackPerKind).Length;
            if (open == 0)
            {
                return;
            }

            int pick = Math.Min(open - 1, (int)(_random.NextDouble() * open));
            for (int kind = 0; kind < _stacks.Length; kind++)
            {
                if (_stacks[kind] < WorkRules.StackPerKind && pick-- == 0)
                {
                    _stacks[kind]++;
                    LastStack = (StackKind)kind;
                    bool full = StackTotal == _stacks.Length * WorkRules.StackPerKind;
                    _news = full ? WorkNews.StackFull : WorkNews.StackCard;
                    return;
                }
            }
        }
    }
}
