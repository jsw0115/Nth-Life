using System;
using System.Collections.Generic;
using NthLife.Core;
using NthLife.DataModels;
using NthLife.Gauges;

namespace NthLife.Life
{
    /// <summary>입사할 때 정해지는 값이에요. HireRecord의 setter가 internal이라 테스트가 직접 만들 수 있게 따로 둬요.</summary>
    public sealed class WorkStart
    {
        /// <summary>회사 등급 (S~E). 직장 학습 크기를 정해요.</summary>
        public string CompanyGrade { get; set; }

        /// <summary>회사 이름.</summary>
        public string CompanyName { get; set; }

        /// <summary>진로.</summary>
        public Career Career { get; set; }

        /// <summary>학력.</summary>
        public Education Education { get; set; }

        /// <summary>기본 월급(원). 직급 배율을 곱하기 전 입사 월급이에요.</summary>
        public int BasePay { get; set; }

        /// <summary>1단계에서 2단계로 오르려고 일해야 하는 최소 햇수.</summary>
        public int FirstPromotionYears { get; set; }

        /// <summary>입사 기록으로 시작값을 만들어요.</summary>
        public static WorkStart From(HireRecord hire)
        {
            if (hire == null)
            {
                throw new ArgumentNullException(nameof(hire));
            }

            return new WorkStart
            {
                CompanyGrade = hire.CompanyGrade, CompanyName = hire.CompanyName, Career = hire.Career,
                Education = hire.Education, BasePay = hire.MonthlyPay, FirstPromotionYears = hire.FirstPromotionYears,
            };
        }
    }

    /// <summary>연말 승진 심사 결과예요 (직장 뼈대 설계 3-6).</summary>
    public enum PromotionOutcome
    {
        /// <summary>그 직급에서 일한 햇수가 아직 모자라요.</summary>
        NotYet,
        /// <summary>합격해서 한 단계 올라요.</summary>
        Promoted,
        /// <summary>근속은 채웠지만 점수가 모자라 누락이에요.</summary>
        Missed,
        /// <summary>가장 높은 직급이라 심사가 없어요.</summary>
        Top,
    }

    /// <summary>연말 결산 카드에 보여 줄 숫자예요 (직장 뼈대 설계 3-5). 미리 보기와 결산이 같은 값을 돌려줘요.</summary>
    public sealed class YearEndReport
    {
        /// <summary>성과급(원).</summary>
        public int Bonus { get; set; }

        /// <summary>승진 심사 결과.</summary>
        public PromotionOutcome Promotion { get; set; }

        /// <summary>결산 뒤 직급 이름 (승진하면 새 직급).</summary>
        public string NewRank { get; set; }

        /// <summary>직장 학습으로 오르는 진로 능력치.</summary>
        public int Learning { get; set; }

        /// <summary>학자금에 더한 이자(원).</summary>
        public int Interest { get; set; }

        /// <summary>학자금으로 갚은 금액(원). 가진 돈과 남은 빚을 넘지 않아요.</summary>
        public int Repaid { get; set; }

        /// <summary>결산 뒤 남은 학자금(원).</summary>
        public int LoanLeft { get; set; }

        /// <summary>한 해 월급 합계(원, 생활비를 떼기 전).</summary>
        public int YearPay { get; set; }

        /// <summary>한 해 생활비 합계(원).</summary>
        public int YearLiving { get; set; }

        /// <summary>정년퇴직금(원). 정년이 아니면 0.</summary>
        public int Severance { get; set; }

        /// <summary>이번 결산으로 정년퇴직하는지.</summary>
        public bool Retired { get; set; }
    }

    /// <summary>
    /// 직장 단계의 상태예요 (직장 뼈대 설계 3-2~3-7, 구현 계획 Task 4). 직급·근속·실적·월급날·연말 결산·승진·학자금·정년을
    /// 들고, 칸 진행은 SchoolLifeSession이 맡아요. 순수 C#이에요.
    /// </summary>
    public sealed class WorkSession : IDisposable
    {
        /// <summary>[집 쉬기] 보기 id.</summary>
        public const string RestId = "choice_work_rest_at_home";

        /// <summary>[회사] 더 일하기 보기 id.</summary>
        public const string OvertimeId = "choice_work_overtime";

        /// <summary>개발자 [공부] 보기 id.</summary>
        public const string StudyCodingId = "choice_work_study_coding";

        /// <summary>회사원 [공부] 보기 id.</summary>
        public const string StudyLanguageId = "choice_work_study_language";

        /// <summary>개발자 [부업] 보기 id.</summary>
        public const string SideJobId = "choice_work_side_job";

        /// <summary>취미 [운동] 보기 id.</summary>
        public const string HobbyExerciseId = "choice_work_hobby_exercise";

        /// <summary>취미 [악기] 보기 id.</summary>
        public const string HobbyInstrumentId = "choice_work_hobby_instrument";

        /// <summary>취미 [독서] 보기 id.</summary>
        public const string HobbyReadingId = "choice_work_hobby_reading";

        private const int MaxPerformance = 100;
        private const int MinPerformance = 0;
        private const int SlotsPerYear = 3;

        private static readonly string[] s_hobbyIds = { HobbyExerciseId, HobbyInstrumentId, HobbyReadingId };
        private static readonly IReadOnlyList<string> s_hobbyView = Array.AsReadOnly(s_hobbyIds);

        private readonly SchoolLifeSession _school;
        private readonly WorkStart _start;
        private readonly IRandom _random;
        private readonly List<string> _hobbies = new List<string>();
        private bool _attached;
        private int _startSlot;
        private int _yearPay;
        private int _yearLiving;

        /// <summary>세션, 입사 값, 학자금 장부를 받아 만들어요. 사건 날짜는 시간으로 시드한 무작위로 뽑아요.</summary>
        public WorkSession(SchoolLifeSession school, WorkStart start, LoanLedger loan)
            : this(school, start, loan, new SystemRandom(Environment.TickCount))
        {
        }

        /// <summary>세션, 입사 값, 학자금 장부, 사건 날짜를 뽑을 무작위를 받아 만들어요. 일은 Begin에서 시작해요.</summary>
        public WorkSession(SchoolLifeSession school, WorkStart start, LoanLedger loan, IRandom random)
        {
            _school = school ?? throw new ArgumentNullException(nameof(school));
            _start = start ?? throw new ArgumentNullException(nameof(start));
            Loan = loan ?? throw new ArgumentNullException(nameof(loan));
            _random = random ?? throw new ArgumentNullException(nameof(random));
        }

        /// <summary>취미 보기 id 3개 (운동, 악기, 독서). 고칠 수 없는 목록이에요.</summary>
        public static IReadOnlyList<string> HobbyIds => s_hobbyView;

        /// <summary>직급 단계 (1~5).</summary>
        public int Level { get; private set; } = 1;

        /// <summary>직급 이름.</summary>
        public string RankName => WorkRules.RankName(_start.Career, Level);

        /// <summary>지금 월급(원). 기본 월급 × 직급 배율.</summary>
        public int MonthlyPay => WorkRules.MonthlyPay(_start.BasePay, _start.Career, Level);

        /// <summary>이번 해의 실적 (0~100). 해마다 진로 능력치에서 시작해요.</summary>
        public int Performance { get; private set; }

        /// <summary>지금 직급에서 결산을 마친 햇수.</summary>
        public int YearsInRank { get; private set; }

        /// <summary>결산을 마친 근속 햇수.</summary>
        public int TotalYears { get; private set; }

        /// <summary>학자금을 갚는 비율(연봉의 5·10·20%).</summary>
        public int RepayPercent { get; private set; } = WorkRules.DefaultRepayPercent;

        /// <summary>회사 이름.</summary>
        public string CompanyName => _start.CompanyName;

        /// <summary>진로 (개발자, 회사원). 화면이 닫힌 버튼과 직장 학습 줄을 정할 때 읽어요.</summary>
        public Career Career => _start.Career;

        /// <summary>직장 학습과 실적이 따르는 진로 능력치.</summary>
        public GaugeType CareerAbility => JobPrepRules.CareerAbility(_start.Career, _start.Education);

        /// <summary>평판 (0~100). 50에서 시작해요. 승진 점수의 20%예요 (결정 343).</summary>
        public int Reputation { get; private set; } = WorkRules.StartReputation;

        /// <summary>상사 호감 (0~100). 50에서 시작해요. 승진 점수의 20%예요 (결정 343).</summary>
        public int BossFavor { get; private set; } = WorkRules.StartBossFavor;

        /// <summary>쓸 수 있는 워라밸 포인트. 강제 야근을 거절하면 1점씩 쌓여요.</summary>
        public int LifePoints { get; private set; }

        /// <summary>지금까지 쌓은 워라밸 포인트 합계. 쓴 점수도 셈해요. 칼퇴 문화 조건이에요.</summary>
        public int LifePointsEarned { get; private set; }

        /// <summary>칼퇴 문화가 열렸는지.</summary>
        public bool KaltoeUnlocked { get; private set; }

        /// <summary>칼퇴 문화가 열렸다는 안내를 아직 안 보여 줬는지. <see cref="AckKaltoe"/>로 꺼요.</summary>
        public bool KaltoeNewsPending { get; private set; }

        /// <summary>연 취미 id들 (열린 차례).</summary>
        public IReadOnlyCollection<string> Hobbies => _hobbies;

        /// <summary>강제 야근 말풍선을 놓쳤을 때의 대답이에요. 처음은 거절이에요 (구현계획_직장말풍선 E3).</summary>
        public OvertimeAnswer MissedOvertime { get; set; } = OvertimeAnswer.Decline;

        /// <summary>한 해의 사건 일정과 떠 있는 말풍선이에요.</summary>
        public WorkEvents Events { get; } = new WorkEvents();

        /// <summary>학자금 장부.</summary>
        public LoanLedger Loan { get; }

        /// <summary>정년퇴직했는지.</summary>
        public bool IsRetired { get; private set; }

        /// <summary>한 해(칸 3개)를 마쳐 결산을 기다리는지.</summary>
        public bool YearEndPending => _attached && !IsRetired && _school.IsYearComplete
            && (_school.SlotsDone - _startSlot) / SlotsPerYear > TotalYears;

        /// <summary>
        /// 직장을 시작해요. 세션을 직장 단계로 넘기고, 진로에 맞게 보기를 거르고, 칸 완료를 듣기 시작해요.
        /// 같은 세션에 이미 붙은 보기 거르기(취준)는 바꿔 끼워요.
        /// </summary>
        public void Begin()
        {
            if (_attached)
            {
                throw new InvalidOperationException("직장을 이미 시작했어요.");
            }

            _school.BeginWork();
            _school.ChoiceCompleted += OnChoiceCompleted;
            _school.SetChoiceFilter(Allowed);
            _attached = true;
            _startSlot = _school.SlotsDone;
            Performance = CareerAbilityValue();
            PlanEvents();
        }

        /// <summary>세션에서 떼어 내요. 칸 완료 알림을 그만 받고 보기 거르기를 풀어요. 여러 번 불러도 괜찮아요.</summary>
        public void Detach()
        {
            if (!_attached)
            {
                return;
            }

            _school.ChoiceCompleted -= OnChoiceCompleted;
            _school.SetChoiceFilter(null);
            Events.Clear();
            _attached = false;
        }

        /// <inheritdoc />
        public void Dispose() => Detach();

        /// <summary>
        /// 하루가 지났어요. 그날이 월급날(25일)이면 월급에서 생활비를 뗀 순수입을 돈에 더하고 돌려줘요. 아니면 0.
        /// 입원 칸이어도 월급은 나와요 (칸 선택과 관계없음).
        /// </summary>
        public int PassDay(int slotInYear, int dayInSlot)
        {
            (_, int day) = GameCalendar.Date(slotInYear, dayInSlot);
            if (IsRetired || day != WorkRules.PayDay)
            {
                return 0;
            }

            int pay = MonthlyPay;
            int net = WorkRules.NetPay(pay);
            Credit(net);
            _yearPay += pay;
            _yearLiving += pay - net;
            return net;
        }

        /// <summary>학자금 상환 비율을 정해요. 5·10·20만 돼요.</summary>
        public void SetRepayPercent(int percent)
        {
            if (percent != 5 && percent != 10 && percent != 20)
            {
                throw new ArgumentOutOfRangeException(nameof(percent), percent, "상환 비율은 5, 10, 20 중 하나예요.");
            }

            RepayPercent = percent;
        }

        /// <summary>결산 카드에 보여 줄 숫자를 미리 계산해요. 아무것도 바꾸지 않아요.</summary>
        public YearEndReport Preview()
        {
            var report = new YearEndReport
            {
                Bonus = WorkRules.Bonus(MonthlyPay, Performance), YearPay = _yearPay, YearLiving = _yearLiving,
                Learning = WorkRules.Learning(_start.CompanyGrade),
            };
            PreviewPromotion(report);
            PreviewLoan(report);
            PreviewRetirement(report);
            return report;
        }

        /// <summary>
        /// 연말 결산을 해요 (성과급 → 승진 → 직장 학습 → 학자금 → 정년 순서). 새 직급 월급은 다음 해 첫 월급부터이고,
        /// 한 해 합계와 실적은 새로 시작해요. 결산할 때가 아니면 예외예요.
        /// </summary>
        public YearEndReport Settle()
        {
            if (!YearEndPending)
            {
                throw new InvalidOperationException("결산할 해가 끝나지 않았어요.");
            }

            YearEndReport report = Preview();
            Credit(report.Bonus);
            ApplyPromotion(report);
            CheckKaltoe();
            _school.AddGauge(CareerAbility, report.Learning);
            ApplyLoan(report);
            Credit(report.Severance);
            IsRetired = report.Retired;
            TotalYears++;
            StartNewYear();
            return report;
        }

        // 한 해 합계와 실적을 새로 시작하고 다음 해 사건 일정을 뽑아요.
        private void StartNewYear()
        {
            _yearPay = 0;
            _yearLiving = 0;
            Performance = CareerAbilityValue();
            PlanEvents();
        }

        /// <summary>
        /// 강제 야근을 받아요. 실적 +3, 멘탈 -8과 야식(게이지마다 합쳐 한 번에), 상사 호감 +2, 택시비를 받아요 (인생 초안 3-4).
        /// </summary>
        public void AcceptOvertime(LateSnack snack)
        {
            AddPerformance(WorkRules.ForcedAcceptPerformance);
            WorkRules.ApplySnack(_school, snack, WorkRules.ForcedAcceptMental);
            BossFavor = Clamp100(BossFavor + WorkRules.ForcedAcceptFavor);
            Credit(WorkRules.TaxiFare);
        }

        /// <summary>강제 야근을 거절해요. 상사 호감 -5, 워라밸 포인트 +1이고, 칼퇴 문화가 열릴 수 있어요.</summary>
        public void DeclineOvertime()
        {
            BossFavor = Clamp100(BossFavor + WorkRules.ForcedDeclineFavor);
            LifePoints++;
            LifePointsEarned++;
            CheckKaltoe();
        }

        /// <summary>놓친 강제 야근을 <see cref="MissedOvertime"/> 대답대로 처리해요. 받기여도 야식은 없어요 (E8).</summary>
        public void MissOvertime()
        {
            if (MissedOvertime == OvertimeAnswer.Accept)
            {
                AcceptOvertime(LateSnack.None);
                return;
            }

            DeclineOvertime();
        }

        /// <summary>마감 야근이 끝났어요. 성공 실적 +8·500000원·호감 +3, 실패 실적 -5·평판 -3. 택시비와 야식은 늘 받아요.</summary>
        public void FinishDeadline(bool success, LateSnack snack)
        {
            AddPerformance(success ? WorkRules.DeadlinePassPerformance : WorkRules.DeadlineFailPerformance);
            if (success)
            {
                BossFavor = Clamp100(BossFavor + WorkRules.DeadlinePassFavor);
                Credit(WorkRules.DeadlineReward);
            }
            else
            {
                Reputation = Clamp100(Reputation + WorkRules.DeadlineFailReputation);
            }

            Credit(WorkRules.TaxiFare);
            WorkRules.ApplySnack(_school, snack);
        }

        /// <summary>서버 장애를 대응했어요. 실적 +3, 평판 +2 (인생 초안 3-7).</summary>
        public void HandleOutage()
        {
            AddPerformance(WorkRules.OutageFixPerformance);
            Reputation = Clamp100(Reputation + WorkRules.OutageFixReputation);
        }

        /// <summary>서버 장애를 놓쳤어요. 실적 -5, 멘탈 -5 (인생 초안 3-7).</summary>
        public void MissOutage()
        {
            AddPerformance(WorkRules.OutageMissPerformance);
            WorkRules.AddSurvival(_school, GaugeType.Mental, WorkRules.OutageMissMental);
        }

        /// <summary>워라밸 포인트를 쓸 수 있는지: 1점 이상이고 멘탈이 아직 상한 아래예요 (포인트를 헛되이 쓰지 않게).</summary>
        public bool CanSpendPoint =>
            LifePoints >= 1 && _school.Gauges.Get(GaugeType.Mental) < _school.MaxOf(GaugeType.Mental);

        /// <summary>워라밸 포인트 1점으로 멘탈을 +10 올려요. 포인트가 없거나 멘탈이 이미 상한이면 false예요.</summary>
        public bool SpendPoint()
        {
            if (!CanSpendPoint)
            {
                return false;
            }

            LifePoints--;
            WorkRules.AddSurvival(_school, GaugeType.Mental, WorkRules.PointMental);
            return true;
        }

        /// <summary>그 취미를 지금 열 수 있는지: 포인트가 3점 이상이고 아직 안 열었어요. 모르는 id는 false예요.</summary>
        public bool CanUnlockHobby(string hobbyId)
        {
            return Array.IndexOf(s_hobbyIds, hobbyId) >= 0 && !_hobbies.Contains(hobbyId)
                && LifePoints >= WorkRules.HobbyCost;
        }

        /// <summary>워라밸 포인트 3점으로 취미를 열어요. 열 수 없으면 false, 모르는 id는 예외예요.</summary>
        public bool UnlockHobby(string hobbyId)
        {
            if (Array.IndexOf(s_hobbyIds, hobbyId) < 0)
            {
                throw new ArgumentException("모르는 취미예요: " + hobbyId, nameof(hobbyId));
            }

            if (!CanUnlockHobby(hobbyId))
            {
                return false;
            }

            LifePoints -= WorkRules.HobbyCost;
            _hobbies.Add(hobbyId);
            return true;
        }

        /// <summary>칼퇴 문화 안내를 보여 줬어요. 안내 표시를 꺼요.</summary>
        public void AckKaltoe() => KaltoeNewsPending = false;

        // 칼퇴 문화는 조건이 처음 맞는 순간 한 번만 열려요 (E9). 이미 뽑은 올해 일정은 그대로예요.
        private void CheckKaltoe()
        {
            if (!KaltoeUnlocked && WorkRules.KaltoeReady(Level, LifePointsEarned))
            {
                KaltoeUnlocked = true;
                KaltoeNewsPending = true;
            }
        }

        // 다음 해 사건 일정을 뽑아요. 서버 장애는 개발자만 있어요 (E12).
        private void PlanEvents()
        {
            int outage = _start.Career == Career.Developer ? WorkRules.OutagePerYear : 0;
            Events.PlanYear(WorkRules.ForcedCount(KaltoeUnlocked), WorkRules.DeadlinePerYear, outage, _random);
        }

        private void AddPerformance(int change) =>
            Performance = Math.Max(MinPerformance, Math.Min(MaxPerformance, Performance + change));

        private static int Clamp100(int value) => Math.Max(0, Math.Min(100, value));

        // 돈은 int(원)이라 가장 좋은 길에서는 21억을 넘을 수 있어요. 넘치면 int 최댓값에서 멈춰요 (음수로 돌지 않게).
        private void Credit(int amount)
        {
            long total = (long)_school.Money + amount;
            _school.AddMoney((int)(Math.Min(total, int.MaxValue) - _school.Money));
        }

        private int CareerAbilityValue() => _school.Gauges.Get(CareerAbility);

        // [회사]는 실적 +5, [여행]은 -5. 다른 칸은 바꾸지 않아요 (설계 3-4). 0~100으로 잘라요.
        private void OnChoiceCompleted(ChoiceData choice)
        {
            Place place = Places.Of(choice);
            int change = place == Place.Work ? WorkRules.OvertimePerformance
                : place == Place.Outing ? WorkRules.TripPerformance : 0;
            AddPerformance(change);
        }

        // 회사원은 코딩 공부·부업을, 개발자는 언어 공부를 숨겨요 (설계 3-2). 취미 보기는 연 것만 나와요 (E11).
        private bool Allowed(ChoiceData choice)
        {
            if (Array.IndexOf(s_hobbyIds, choice.id) >= 0)
            {
                return _hobbies.Contains(choice.id);
            }

            if (_start.Career == Career.Developer)
            {
                return choice.id != StudyLanguageId;
            }

            return choice.id != StudyCodingId && choice.id != SideJobId;
        }

        private void PreviewPromotion(YearEndReport report)
        {
            PromotionOutcome outcome = Judge();
            int level = outcome == PromotionOutcome.Promoted ? Level + 1 : Level;
            report.Promotion = outcome;
            report.NewRank = WorkRules.RankName(_start.Career, level);
        }

        // 심사: 최소 근속을 채운 해부터, 점수는 실적 40% + 평판 20% + 상사 호감 20% + 시험 자리에 실적 (설계 3-6, E10).
        private PromotionOutcome Judge()
        {
            if (Level >= WorkRules.TopLevel)
            {
                return PromotionOutcome.Top;
            }

            if (YearsInRank + 1 < WorkRules.MinYears(Level, _start.FirstPromotionYears))
            {
                return PromotionOutcome.NotYet;
            }

            double score = WorkRules.PromotionScore(
                Performance, Reputation, BossFavor, Performance);
            return WorkRules.Passes(score) ? PromotionOutcome.Promoted : PromotionOutcome.Missed;
        }

        // 이자를 더한 뒤 상환해요. 갚는 돈은 성과급까지 받은 돈을 넘지 않아요 (돈이 음수가 되지 않음).
        private void PreviewLoan(YearEndReport report)
        {
            int interest = (int)Math.Round(Loan.Balance * Loan.Rate);
            int balance = Loan.Balance + interest;
            int wanted = WorkRules.RepayAmount(MonthlyPay, RepayPercent);
            int canPay = (int)Math.Max(0L, Math.Min(int.MaxValue, (long)_school.Money + report.Bonus));
            report.Interest = interest;
            report.Repaid = Math.Min(wanted, Math.Min(canPay, balance));
            report.LoanLeft = balance - report.Repaid;
        }

        // 결산을 확인했을 때 나이가 정년 이상이면 퇴직해요. 퇴직금은 (승진 뒤) 월급 × 근속 햇수 (설계 3-7).
        private void PreviewRetirement(YearEndReport report)
        {
            report.Retired = _school.Age >= WorkRules.RetireAge;
            if (!report.Retired)
            {
                return;
            }

            int level = report.Promotion == PromotionOutcome.Promoted ? Level + 1 : Level;
            int pay = WorkRules.MonthlyPay(_start.BasePay, _start.Career, level);
            report.Severance = WorkRules.Severance(pay, TotalYears + 1);
        }

        private void ApplyPromotion(YearEndReport report)
        {
            if (report.Promotion == PromotionOutcome.Promoted)
            {
                Level++;
                YearsInRank = 0;
                return;
            }

            YearsInRank++;
        }

        private void ApplyLoan(YearEndReport report)
        {
            Loan.AddInterest(Loan.Rate);
            Loan.Repay(report.Repaid);
            _school.AddMoney(-report.Repaid);
        }
    }
}
