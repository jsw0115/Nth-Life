using System;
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

        /// <summary>
        /// 입사 값을 저장 칸에 담아요 (구현계획_저장 Task 4a). 이직·재입사 뒤에는 입사 기록이 아니라 직장이 지금 들고 있는
        /// 값이라 이 객체를 담아요.
        /// </summary>
        public WorkStartSaveData ToSave()
        {
            return new WorkStartSaveData
            {
                has_start = true, company_grade = CompanyGrade ?? string.Empty,
                company_name = CompanyName ?? string.Empty, career = (int)Career, education = (int)Education,
                base_pay = BasePay, first_promotion_years = FirstPromotionYears,
            };
        }

        /// <summary>
        /// 저장한 값으로 입사 값을 만들어요. 입사 값이 없거나(<c>has_start == false</c>) 등급·진로·학력·월급이 맞지 않으면
        /// ArgumentException이에요 (S9).
        /// </summary>
        public static WorkStart From(WorkStartSaveData data)
        {
            if (data == null)
            {
                throw new ArgumentNullException(nameof(data));
            }

            bool valid = data.has_start && data.company_grade != null && data.company_name != null
                && Array.IndexOf(SuneungRules.Grades, data.company_grade) >= 0
                && Enum.IsDefined(typeof(Career), data.career) && Enum.IsDefined(typeof(Education), data.education)
                && data.base_pay > 0 && data.first_promotion_years >= 0;
            if (!valid)
            {
                throw new ArgumentException("입사 세이브의 값이 맞지 않아요.", nameof(data));
            }

            return new WorkStart
            {
                CompanyGrade = data.company_grade, CompanyName = data.company_name, Career = (Career)data.career,
                Education = (Education)data.education, BasePay = data.base_pay,
                FirstPromotionYears = data.first_promotion_years,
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

    /// <summary>개발자가 칸을 마친 결과 알림이에요. 컨트롤러가 캐릭터 위에 글자로 띄워요 (구현계획_개발자특화 D10).</summary>
    public enum WorkNews
    {
        /// <summary>알림이 없어요.</summary>
        None,
        /// <summary>리팩토링으로 기술 부채를 줄였어요.</summary>
        Refactored,
        /// <summary>스택 카드를 한 장 받았어요.</summary>
        StackCard,
        /// <summary>마지막(9장째) 스택 카드를 받아 다 모았어요. 그 칸에 한 번만 와요 (결정 410).</summary>
        StackFull,
        /// <summary>기술 블로그를 썼어요.</summary>
        Blog,
        /// <summary>앱을 만드는 중이에요.</summary>
        AppProgress,
        /// <summary>앱을 출시했고 대박이에요.</summary>
        AppHit,
        /// <summary>앱을 출시했고 쪽박이에요.</summary>
        AppFlop,
    }

    /// <summary>연말 결산 카드에 보여 줄 숫자예요 (직장 뼈대 설계 3-5). 미리 보기와 결산이 같은 값을 돌려줘요.</summary>
    public sealed class YearEndReport
    {
        /// <summary>성과급(원).</summary>
        public int Bonus { get; set; }

        /// <summary>승진 심사 결과.</summary>
        public PromotionOutcome Promotion { get; set; }

        /// <summary>승진 점수 (0~100, 소수 첫째 자리). 심사가 없는 해는 0 (구현계획_승진시험 P4).</summary>
        public double Score { get; set; }

        /// <summary>특급승진으로 올랐는지 (결정 149, P5).</summary>
        public bool Special { get; set; }

        /// <summary>이번 결산에 독기(실적 × 1.2)를 썼는지 (결정 361).</summary>
        public bool Grit { get; set; }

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

        /// <summary>
        /// 학자금을 덜 갚았는지. 갚은 돈이 고른 비율 금액과 이자를 더한 잔액 가운데 작은 쪽보다 적을 때 true예요
        /// (신용 등급이 내려요, 결정 458).
        /// </summary>
        public bool RepayShort { get; set; }

        /// <summary>한 해 월급 합계(원, 생활비를 떼기 전).</summary>
        public int YearPay { get; set; }

        /// <summary>한 해 생활비 합계(원).</summary>
        public int YearLiving { get; set; }

        /// <summary>정년·사직 퇴직금(원). 월급 × 그 회사 근속이에요. 정년도 사직도 아니면 0.</summary>
        public int Severance { get; set; }

        /// <summary>결산 앞에 함께 일하던 후배 이름이에요. 은퇴하면 팀이 비어서 미리 담아요 (게시판 76).</summary>
        public string[] Juniors { get; set; } = Array.Empty<string>();

        /// <summary>이번 결산으로 정년퇴직하는지.</summary>
        public bool Retired { get; set; }

        /// <summary>이번 결산으로 사직하는지 (사직 예약이 있고 정년이 아닐 때, 구현계획_이직휴직 C10).</summary>
        public bool Resigned { get; set; }

        /// <summary>그해 기술 부채 (0~100, 결산으로 더하기 전). 회사원은 0 (구현계획_개발자특화 D3).</summary>
        public int TechDebt { get; set; }

        /// <summary>그해 부채가 깎은 실적 (0 이하, 부채 10마다 −2).</summary>
        public int DebtPenalty { get; set; }

        /// <summary>그해 앱 수입 합계(원). 대박 뒤 월급날마다 더해요 (구현계획_개발자특화 D7).</summary>
        public int AppIncome { get; set; }
    }

    /// <summary>
    /// 직장 단계의 상태예요 (직장 뼈대 설계 3-2~3-7, 구현 계획 Task 4). 직급·근속·실적·월급날·연말 결산·승진·학자금·정년을
    /// 들고, 칸 진행은 SchoolLifeSession이 맡아요. 순수 C#이에요. 사건 결과·워라밸·취미·칼퇴는 WorkSession.Balance.cs,
    /// 승진 시험·특급승진·독기·트랙은 WorkSession.Promotion.cs, 기술 부채·리팩토링·스택 카드·블로그·앱·서버 증설은
    /// WorkSession.Developer.cs, 회사 근속·이직·사직·재입사는 WorkSession.Career.cs예요.
    /// </summary>
    public sealed partial class WorkSession : IDisposable
    {
        /// <summary>[집 쉬기] 보기 id.</summary>
        public const string RestId = "choice_work_rest_at_home";

        /// <summary>[회사] 더 일하기 보기 id.</summary>
        public const string OvertimeId = "choice_work_overtime";

        /// <summary>개발자 [공부] 보기 id.</summary>
        public const string StudyCodingId = "choice_work_study_coding";

        /// <summary>회사원 [공부] 보기 id.</summary>
        public const string StudyLanguageId = "choice_work_study_language";

        /// <summary>고졸 직원 [공부] 보기 id (결정 356).</summary>
        public const string StudyTechnicalId = "choice_work_study_technical";

        /// <summary>연구원 [공부] 보기 id (게시판 13).</summary>
        public const string StudyMathId = "choice_work_study_math";

        /// <summary>개발자 [부업] 보기 id.</summary>
        public const string SideJobId = "choice_work_side_job";

        /// <summary>개발자 [공부] 보기 하나: 리팩토링 (인생 초안 3-6, 결정 131).</summary>
        public const string RefactorId = "choice_work_study_refactor";

        /// <summary>개발자 [부업] 보기 하나: 기술 블로그 (인생 초안 3-7, 결정 138).</summary>
        public const string BlogId = "choice_work_side_job_blog";

        /// <summary>개발자 [부업] 보기 하나: 앱 만들기 (인생 초안 3-7, 결정 138).</summary>
        public const string AppId = "choice_work_side_job_app";

        private const int MaxPerformance = 100;
        private const int MinPerformance = 0;
        private readonly SchoolLifeSession _school;
        private WorkStart _start;
        private readonly IRandom _random;
        private bool _attached;
        private int _startSlot;
        private int _yearPay;

        private int _yearLiving;
        private int _performanceCarry;
        private bool _officeBreakup;
        private int _yearApp;
        private LeaveCause _pendingLeave;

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

        /// <summary>직급 단계 (1~5, 개발자 관리 트랙은 6까지).</summary>
        public int Level { get; private set; } = 1;

        /// <summary>직급 이름 (트랙에 따라 달라요).</summary>
        public string RankName => WorkRules.RankName(_start.Career, Track, Level);

        /// <summary>
        /// 입사 뒤 월급날에 받은 돈(실수령 + 앱 수입) 합계(원). 월급은 돈 칩 "+₩"에만 띄우고 칸 끝 글자에서는 빼는 데
        /// 써요 (결정 411). 여러 해를 더해 int를 넘을 수 있어 long이에요.
        /// </summary>
        public long PaidTotal { get; private set; }

        /// <summary>월급을 받은 날 수예요. 입사 뒤 PassDay가 월급을 준 날마다 1씩 늘어요 (업적 첫 월급, 결정 32).</summary>
        public int PayCount { get; private set; }

        /// <summary>지금 월급(원). 기본 월급 × 직급 배율 (트랙에 따라 달라요).</summary>
        public int MonthlyPay => WorkRules.MonthlyPay(_start.BasePay, _start.Career, Track, Level, TotalYears);

        /// <summary>이번 해의 실적 (0~100). 해마다 진로 능력치 + 리팩토링 보너스 + 부채 깎기에서 시작해요.</summary>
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

        /// <summary>이 직원의 [공부] 보기 id. 진로 능력치에 맞춰요 (코딩, 언어, 고졸은 기술).</summary>
        public string StudyId
        {
            get
            {
                GaugeType ability = CareerAbility;
                return ability == GaugeType.Technical ? StudyTechnicalId
                    : ability == GaugeType.Coding ? StudyCodingId
                    : ability == GaugeType.MathScience ? StudyMathId : StudyLanguageId;
            }
        }

        /// <summary>평판 (0~100). 50에서 시작해요. 승진 점수의 20%예요 (결정 343).</summary>
        public int Reputation { get; private set; } = WorkRules.StartReputation;

        /// <summary>상사 호감 (0~100). 50에서 시작해요. 승진 점수의 20%예요 (결정 343).</summary>
        public int BossFavor { get; private set; } = WorkRules.StartBossFavor;

        /// <summary>멘탈이 30 미만으로 끝난 칸이 이어진 수예요 (결정 346). 입사 전 칸은 안 세요. 쓰러지거나 번아웃 휴직이 잡히면 0이에요.</summary>
        public int BurnoutStreak { get; private set; }

        /// <summary>지금 번아웃 단계예요. 연속 칸 수로 정해요.</summary>
        public BurnoutStage Burnout => WorkRules.StageOf(BurnoutStreak);

        /// <summary>다음 칸이 휴직(입원) 칸이면 그 까닭이에요. 휴직 칸이 끝나면 None이에요 (결정 238·346).</summary>
        // 사직해 떠나면 칸 알림을 안 받아 값이 남아요. 그래서 떠난 뒤에는 마지막 결산 바로 뒤 칸까지만 읽어요.
        public LeaveCause PendingLeave =>
            _attached || _school.SlotsDone == _startSlot + TotalYears * GameCalendar.SlotsPerYear
                ? _pendingLeave : LeaveCause.None;

        /// <summary>한 해의 사건 일정과 떠 있는 말풍선이에요.</summary>
        public WorkEvents Events { get; } = new WorkEvents();

        /// <summary>학자금 장부.</summary>
        public LoanLedger Loan { get; }

        /// <summary>은퇴했는지 (정년·예약).</summary>
        public bool IsRetired { get; private set; }

        /// <summary>한 해(칸 4개: 상반기·여름·하반기·겨울)를 마쳐 결산을 기다리는지.</summary>
        public bool YearEndPending => _attached && !IsRetired && _school.IsYearComplete
            && (_school.SlotsDone - _startSlot) / GameCalendar.SlotsPerYear > TotalYears;

        /// <summary>
        /// 직장을 시작해요. 세션을 직장 단계로 넘기고, 진로에 맞게 보기를 거르고, 칸 완료를 듣기 시작해요.
        /// 같은 세션에 이미 붙은 보기 거르기(취준)는 바꿔 끼워요.
        /// </summary>
        public void Begin()
        {
            if (_attached || Resigned)
            {
                throw new InvalidOperationException("직장을 이미 시작했어요. 사직 뒤에는 Rejoin으로 다시 입사해요.");
            }

            _school.BeginWork();
            Attach();
            _startSlot = _school.SlotsDone;
            Performance = StartPerformance();
            StartParentingYear();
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
            _school.SlotCompleted -= OnSlotCompleted;
            _school.SetChoiceFilter(null);
            Events.Clear();
            Inbox.Clear();
            _attached = false;
        }

        // 세션에 붙어요. 칸 완료 알림(보기 효과·휴직 세기)을 듣고 보기 거르기를 바꿔 끼워요. Begin과 재입사가 같이 써요.
        private void Attach()
        {
            _school.ChoiceCompleted += OnChoiceCompleted;
            _school.SlotCompleted += OnSlotCompleted;
            _school.SetChoiceFilter(Allows);
            _attached = true;
        }

        /// <inheritdoc />
        public void Dispose() => Detach();

        /// <summary>
        /// 하루가 지났어요. 그날이 월급날(25일)이면 월급에서 생활비를 뗀 순수입(앱이 대박이면 앱 수입까지)을 돈에 더하고
        /// 돌려줘요. 아니면 0. 입원 칸이어도 월급은 나와요 (칸 선택과 관계없음, 구현계획_개발자특화 D7). 정년 뒤와 사직한 뒤에는
        /// 0이에요. 육아휴직 중이면 월급 대신 휴직 급여에서 생활비를 떼요 (결정 472).
        /// </summary>
        public int PassDay(int slotInYear, int dayInSlot)
        {
            (_, int day) = GameCalendar.Date(slotInYear, dayInSlot);
            if (IsRetired || Resigned || day != WorkRules.PayDay)
            {
                return 0;
            }

            int pay = PaydayPay();
            int net = WorkRules.NetPay(pay);
            int app = App == AppState.Hit ? WorkRules.AppMonthly : 0;
            _school.AddMoney(net + app);
            PaidTotal += net + app;
            PayCount++;
            _yearPay += pay;
            _yearLiving += pay - net;
            _yearApp += app;
            return net + app;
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
                Bonus = YearBonus, YearPay = _yearPay, YearLiving = _yearLiving,
                Learning = WorkRules.Learning(_start.CompanyGrade), Grit = Grit,
                TechDebt = TechDebt, DebtPenalty = WorkRules.DebtPenalty(TechDebt), AppIncome = _yearApp,
                Juniors = JuniorNames(),
            };
            PreviewPromotion(report);
            PreviewLoan(report);
            PreviewRetirement(report);
            return report;
        }

        /// <summary>
        /// 연말 결산을 해요. 업무함은 화면이 앞에서 정리하고(<see cref="InboxReviewDue"/>), 남은 것이 있어도 새 해로 넘기지
        /// 않아요 (성과급 → 승진 → 직장 학습 → 학자금 → 정년·사직 순서, 사직 결산은 승진 없음). 새 직급 월급은
        /// 다음 해 첫 월급부터이고, 한 해 합계와 실적은 새로 시작해요. 사직 결산이면 퇴직금을 더한 뒤 세션에서 떼고 취준 단계로 돌아가요 (C10).
        /// 결산할 때가 아니거나, 시험 해인데 시험을 안 봤거나, 트랙이나 서버 증설을 골라야 하면 예외예요.
        /// </summary>
        public YearEndReport Settle()
        {
            EnsureCanSettle();
            YearEndReport report = Preview();
            _school.AddMoney(report.Bonus);
            ApplyReview(report);
            CheckKaltoe();
            _school.AddGauge(CareerAbility, report.Learning);
            ApplyLoan(report);
            _school.AddMoney(report.Severance);
            IsRetired = report.Retired;
            TotalYears++;
            Inbox.ClearKeepingFavor();
            EndCareerYear(report);
            EndDeveloperYear();
            EndTeamYear();
            NextYearOrLeave();
            return report;
        }

        // 한 해 합계와 실적을 새로 시작하고 다음 해 사건 일정을 뽑아요. 실적은 보너스·부채 깎기를 넣어 0~100이에요.
        private void StartNewYear()
        {
            _yearPay = 0;
            _yearLiving = 0;
            _yearApp = 0;
            Performance = StartPerformance();
            DaysOffUsed = 0;
            RaiseTeamReputation();
            StartParentingYear();
            _performanceCarry = 0; // 실적이 새로 시작하니 앞 해의 나머지도 넘기지 않아요
            ClearExam();
            PlanEvents();
            ScheduleTeamResignations();
        }

        // 다음 해 사건 일정을 뽑아요. 서버 장애는 개발자만 있고, 증설 뒤에는 1번이에요 (E12, D8).
        private void PlanEvents()
        {
            int outage = WorkRules.OutageCount(_start.Career, ServersExpanded);
            Events.PlanYear(WorkRules.ForcedCount(KaltoeUnlocked), WorkRules.DeadlinePerYear, outage, _random);
        }

        private void AddPerformance(int change) =>
            Performance = Math.Max(MinPerformance, Math.Min(MaxPerformance, Performance + change));

        private int CareerAbilityValue() => _school.Gauges.Get(CareerAbility);

        // [회사]는 실적 +5, [여행]은 -5. 다른 칸은 바꾸지 않아요 (설계 3-4). 끝난 칸의 날수에 비례해 나누고 나머지는
        // 다음 칸으로 넘겨서 한 해 4칸의 합이 칸 3개였던 때(±15)와 같아요 (결정 397). 0~100으로 잘라요.
        // 개발자의 리팩토링·자기 공부·블로그·앱 보기는 id로 나눠 처리해요 (WorkSession.Developer.cs).
        private void OnChoiceCompleted(ChoiceData choice)
        {
            OnDeveloperChoice(choice.id);
            Place place = Places.Of(choice);
            int change = place == Place.Work ? WorkRules.OvertimePerformance
                : place == Place.Outing ? WorkRules.TripPerformance : 0;
            if (change != 0)
            {
                int share = SlotWeight.Apply(change, _school.CompletedSlotInYear, ref _performanceCarry);
                AddPerformance(_officeBreakup && share > 0 ? CutBreakup(share) : share);
            }

            _officeBreakup = false; // 사내 이별의 여파는 다음 한 칸만이에요
        }

        /// <summary>
        /// 사내 연애가 깨졌어요: 다음 한 칸에 쌓이는 실적 몫이 10% 줄어요(정수 버림, 줄어드는 몫만, 5는 4). 다음 보기를 한 칸
        /// 마칠 때 끝나요 (결정 471, 인생 초안 4-6). 직장 저장(<c>work_life.office_breakup</c>)에 담겨요.
        /// </summary>
        public void OfficeBreakup() => _officeBreakup = true;

        private static int CutBreakup(int share) => share * (100 + FamilyRules.OfficeBreakupPerformancePercent) / 100;

        // 칸이 끝났어요 (보기 칸이든 입원·강제 휴식·육아 칸이든). 육아 칸이면 먼저 남은 칸을 세요. 순서: 게이지 0으로 입원이
        // 잡혔으면(휴직 칸 안이어도) 쓰러짐 → 휴직 칸이 끝났으면 None → [여행]이면 연속 0 → 육아 칸이면 번아웃을 세지 않음 →
        // 멘탈이 30 미만이면 +1, 4칸이면 번아웃 휴직 → 아니면 0 (결정 7·238·346·472).
        private void OnSlotCompleted(ChoiceData choice)
        {
            SweepEventsAtYearEnd();
            bool parenting = PassParentingSlot();
            if (_school.HospitalPending)
            {
                _pendingLeave = LeaveCause.Collapse;
                BurnoutStreak = 0;
            }
            else if (choice == null && PendingLeave != LeaveCause.None)
            {
                _pendingLeave = LeaveCause.None;
            }
            else if (choice != null && Places.Of(choice) == Place.Outing)
            {
                BurnoutStreak = 0;
            }
            else if (!parenting)
            {
                CountBurnout();
            }
        }

        // 멘탈이 기준 미만이면 연속을 늘리고, 4칸째면 다음 칸을 휴직으로 잡아요. 판이 이미 끝났으면 잡지 않아요.
        private void CountBurnout()
        {
            bool tired = _school.Gauges.Get(GaugeType.Mental) < WorkRules.BurnoutMental;
            BurnoutStreak = tired ? BurnoutStreak + 1 : 0;
            if (BurnoutStreak < WorkRules.BurnoutSlots || _school.IsEarlyEnded)
            {
                return;
            }

            _school.ScheduleLeave();
            _pendingLeave = LeaveCause.Burnout;
            BurnoutStreak = 0;
        }

        /// <summary>
        /// 이 직원에게 나올 수 있는 보기인지. 공부 보기는 진로 능력치에 맞는 하나만 남기고, 부업(side_job으로 시작하는
        /// 외주·블로그·앱)과 리팩토링은 개발자만 해요 (설계 3-2, 결정 356, 인생 초안 3-6·3-7). 취미 보기는 연 것만 나와요 (E11).
        /// 앱은 한 판에 하나라 출시한 뒤에는 안 나와요 (Q3 A).
        /// </summary>
        public bool Allows(ChoiceData choice)
        {
            if (Array.IndexOf(s_hobbyIds, choice.id) >= 0)
            {
                return _hobbies.Contains(choice.id);
            }

            if (choice.id == StudyCodingId || choice.id == StudyLanguageId || choice.id == StudyTechnicalId
                || choice.id == StudyMathId || choice.id == ShopSession.StudyArtId)
            {
                return choice.id == StudyId;
            }

            bool developerOnly = choice.id == RefactorId || choice.id.StartsWith(SideJobId, StringComparison.Ordinal);
            return (!developerOnly || IsDeveloper) && !(choice.id == AppId && AppLaunched);
        }

        // 이자를 더한 뒤 상환해요. 갚는 돈은 성과급까지 받은 돈을 넘지 않아요 (돈이 음수가 되지 않음).
        private void PreviewLoan(YearEndReport report)
        {
            int interest = (int)Math.Round(Loan.Balance * Loan.Rate);
            int balance = Loan.Balance + interest;
            int wanted = WorkRules.RepayAmount(MonthlyPay, RepayPercent);
            long canPay = Math.Max(0L, _school.Money + report.Bonus);
            report.Interest = interest;
            report.Repaid = (int)Math.Min(Math.Min(wanted, balance), canPay);
            report.LoanLeft = balance - report.Repaid;
            report.RepayShort = report.Repaid < Math.Min(wanted, balance);
        }

        // 은퇴 예약이 있거나, 나이가 정년 이상이고 이번 결산 뒤 대표가 아니면 은퇴해요 (결정 161·439). 100세가 되는 결산에는
        // 대표도 은퇴해요 (결정 507). 은퇴가 아니고 사직 예약이 있으면 사직해요 (C10). 퇴직금은 (승진 뒤) 월급 × 이번 결산까지의 그 회사 근속이에요 (설계 3-7, C5).
        // 이직이 없으면 그 회사 근속이 전체 근속이에요.
        private void PreviewRetirement(YearEndReport report)
        {
            int level = report.Promotion == PromotionOutcome.Promoted ? Level + 1 : Level;
            bool aged = _school.Age >= WorkRules.RetireAge && level != WorkRules.ManagementTopLevel;
            report.Retired = RetirePending || aged || _school.Age >= RetirementRules.EndAge;
            report.Resigned = !report.Retired && ResignsAtSettle;
            if (!report.Retired && !report.Resigned)
            {
                return;
            }

            int pay = WorkRules.MonthlyPay(_start.BasePay, _start.Career, Track, level, TotalYears);
            report.Severance = WorkRules.Severance(pay, CompanyYears + 1);
        }

        private void ApplyLoan(YearEndReport report)
        {
            Loan.AddInterest(Loan.Rate);
            Loan.Repay(report.Repaid);
            _school.AddMoney(-report.Repaid);
        }
    }
}
