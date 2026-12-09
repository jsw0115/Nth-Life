using System;

namespace NthLife.Life
{
    /// <summary>
    /// 직장 단계의 개발자 쪽이에요 (구현계획_개발자특화 Task 3, D3~D5·D10, 결정 138): 기술 부채, 리팩토링 보너스,
    /// 스택 카드, 칸을 마친 결과 알림. 회사원은 이 값을 받지 않아요 (부채 0, 카드 0).
    /// </summary>
    public sealed partial class WorkSession
    {
        // 종류(StackKind 순서)마다 모은 스택 카드 수예요.
        private readonly int[] _stacks = new int[Enum.GetValues(typeof(StackKind)).Length];
        private int _stackCarry;
        private WorkNews _news;

        /// <summary>기술 부채 (0~100, 개발자만). 입사 때 0이고 연말 결산 때 +10이에요 (D3).</summary>
        public int TechDebt { get; private set; }

        /// <summary>리팩토링 보너스 (0~5). 해 시작 실적에 더해요 (D4).</summary>
        public int RefactorBonus { get; private set; }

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

        private bool IsDeveloper => _start.Career == Career.Developer;

        /// <summary>그 종류의 스택 카드 수 (0~3).</summary>
        public int StackCount(StackKind kind) => _stacks[(int)kind];

        /// <summary>칸을 마친 결과 알림을 꺼내요. 없으면 None이고, 꺼내면 비워요 (D10).</summary>
        public WorkNews TakeNews()
        {
            WorkNews news = _news;
            _news = WorkNews.None;
            return news;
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

        // 리팩토링 한 칸: 부채 −30(0에서 멈춤), 깎기가 줄어든 만큼 실적을 바로 고쳐요. 그해 처음이면 보너스 +1
        // (최대 +5)이고 그해 실적에도 바로 +1이에요 (D3·D4).
        private void OnRefactor()
        {
            if (!IsDeveloper)
            {
                return;
            }

            int before = WorkRules.DebtPenalty(TechDebt);
            TechDebt = Math.Max(0, TechDebt - WorkRules.RefactorDebt);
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

        // 3장이 안 찬 종류 가운데 (int)(NextDouble() × 남은 종류 수)번째를 골라요. 다 찼으면 굴리지 않아요 (D5).
        private void DrawStack()
        {
            int open = Array.FindAll(_stacks, count => count < WorkRules.StackPerKind).Length;
            if (open == 0)
            {
                _news = WorkNews.StackFull;
                return;
            }

            int pick = Math.Min(open - 1, (int)(_random.NextDouble() * open));
            for (int kind = 0; kind < _stacks.Length; kind++)
            {
                if (_stacks[kind] < WorkRules.StackPerKind && pick-- == 0)
                {
                    _stacks[kind]++;
                    LastStack = (StackKind)kind;
                    _news = WorkNews.StackCard;
                    return;
                }
            }
        }
    }
}
