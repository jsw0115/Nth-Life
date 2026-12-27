using System;
using System.Collections.Generic;
using System.Linq;
using NthLife.Core;
using NthLife.DataModels;
using NthLife.Gauges;

namespace NthLife.Life
{
    /// <summary>
    /// 한 판(고1~고3 9칸)을 진행해요 (결정 314). 처리 순서는 게임 흐름 4-2와 같아요.
    /// 화면은 값을 읽기만 하고, 값을 바꾸는 것은 공개 메서드만 해요 (기술 설계 4-3).
    /// </summary>
    public sealed partial class SchoolLifeSession
    {
        private const string ForcedRestLabel = "강제 휴식";
        private const string HospitalLabel = "입원";

        /// <summary>번아웃으로 쉰 칸의 이름이에요 (게시판 83-1).</summary>
        public const string LeaveLabel = "휴직";
        private const string ParentingLabel = "육아";

        private readonly PrototypeRulesData _rules;
        private readonly ChoiceSystem _choiceSystem;
        private readonly SchoolSystem _schoolSystem;
        private readonly EffectApplier _effects;
        private readonly SchoolGrowth _growth = new SchoolGrowth();
        private readonly List<SlotRecord> _history = new List<SlotRecord>();
        private readonly int[] _carry = new int[EffectPlan.CarrySize];
        private readonly int[] _slotDecay = new int[EffectPlan.CarrySize - 1];
        private readonly List<GaugeType> _talents = new List<GaugeType>(); // 재능 카드로 올려 시작한 능력치
        private readonly CardMemory _cards = new CardMemory(); // 카드 칸의 보장과 지난 카드 (게시판 15·6)
        private GaugeSystem _gaugeSystem;
        private SlotStart _current;
        private EffectPlan _plan;
        private ChoiceData _planChoice;
        private string _planLabel;
        private int _accruedDay = -1;
        private int _accrualDays;
        private bool _spanning;
        private bool _hospitalPending;
        private bool _parentingPending;
        private int _retakeYears;
        private int _universityYears;
        private int _leaveYears;
        private int _jobPrepYears;
        private int _prepYearsAtResign; // 마지막 사직 때까지의 취준 해 (0 = 사직한 적 없음)
        private bool _working;
        private int _workStartSlot = -1;
        private int _workSlots;
        private int _technicalAtGraduation = -1;

        /// <summary>
        /// 데이터와 무작위 수를 받아 만들어요.
        /// </summary>
        public SchoolLifeSession(ChoiceTable choices, SchoolTable schools, PrototypeRulesData rules, IRandom random)
        {
            _rules = rules;
            _choiceSystem = new ChoiceSystem(choices, rules, random);
            // 진짜 재수 해에는 알바가 없어요 (결정 724). 저장한 칸을 id로 되살리게 보기는 지우지 않고 풀에서만 빼요.
            _choiceSystem.Closed = choice => choice.id == DropoutRules.PartTimeId && RealRetake;
            _choiceSystem.FreeWhenPoor = NeedsTuition;
            _schoolSystem = new SchoolSystem(schools);
            _effects = new EffectApplier(rules);
            Gauges = new GaugeSet(rules.start_ability, rules.start_survival);
            Tendency = new Tendency();
            _gaugeSystem = new GaugeSystem(rules.zero_limit);
        }

        /// <summary>게이지 9개.</summary>
        public GaugeSet Gauges { get; private set; }

        /// <summary>성향과 재능.</summary>
        public Tendency Tendency { get; private set; }

        /// <summary>가진 돈(원).</summary>
        public long Money { get; private set; }

        /// <summary>날마다 쪼개 쌓은 돈의 합이에요 (저장 안 해요). 돈 소리는 이 몫을 빼고 들어요 (게시판 7).</summary>
        public long AccruedMoney { get; private set; }

        /// <summary>집안 형편 0~4 (화면에는 1~5단계).</summary>
        public int WealthTier { get; private set; }

        /// <summary>끝낸 칸 수.</summary>
        public int SlotsDone { get; private set; }

        /// <summary>조기 종료됐는지.</summary>
        public bool IsEarlyEnded { get; private set; }

        /// <summary>다니는 학교 id (Start에서 정해요, 시작 전에는 null).</summary>
        public string EnrolledSchoolId { get; private set; }

        /// <summary>칸 기록.</summary>
        public IReadOnlyList<SlotRecord> History => _history;

        /// <summary>내가 고른 활동이 아닌 칸의 이름인지 (강제 휴식, 입원, 번아웃 휴직, 육아).</summary>
        public static bool IsForcedLabel(string label) => label == ForcedRestLabel || label == HospitalLabel
            || label == LeaveLabel || label == ParentingLabel;

        /// <summary>그해 칸이 모두 끝났는지.</summary>
        public bool IsYearComplete => SlotsDone > 0 && SlotsDone % _rules.slots_per_year == 0;

        /// <summary>끝낸 직장 칸 수예요. 지금 다니는 직장의 칸은 그만둘 때(<see cref="EndWork"/>) 더해요.</summary>
        public int WorkSlots => _workSlots;

        /// <summary>
        /// 고교 3년(9칸)과 재수 해, 시작한 대학 해, 더한 취준 해(와 끝낸 직장 칸)가 모두 끝났는지. 대학이나 취준을 시작하기 전에는
        /// 그 앞부분만 봐요.
        /// </summary>
        public bool IsSchoolLifeComplete =>
            !_working && SlotsDone >= UniversityEndSlot + _jobPrepYears * _rules.slots_per_year + _workSlots;

        /// <summary>고교 3년과 재수 해의 칸 수 (대학 칸은 이 뒤에 이어져요).</summary>
        public int HighSchoolSlots => (_rules.years + _retakeYears) * _rules.slots_per_year;

        /// <summary>대학 칸이 끝나는 칸 번호(없으면 고교 끝). 취준 칸은 이 뒤에 이어져요 (취업 구현 계획 R4).</summary>
        public int UniversityEndSlot => HighSchoolSlots + _universityYears * _rules.slots_per_year;

        /// <summary>대학을 시작했고 그 칸을 모두 끝냈는지. 취준 해를 더해도 true로 남아요 (R4).</summary>
        public bool UniversityComplete => _universityYears > 0 && SlotsDone >= UniversityEndSlot;

        /// <summary>더한 재수 해의 수 (수능·대학 입학 설계 4-5).</summary>
        public int RetakeYears => _retakeYears;

        /// <summary>지금 칸이 재수 해에 속하는지. 재수 해에는 학교 상승률이 붙지 않아요.</summary>
        public bool IsRetakeYear =>
            _retakeYears > 0 && SlotsDone >= _rules.years * _rules.slots_per_year && SlotsDone < HighSchoolSlots;

        /// <summary>
        /// 지금 칸의 학교 단계. 고교는 "high", 대학을 시작한 뒤는 "university", 취준 해를 더한 뒤는 "jobprep",
        /// 직장을 시작한 뒤는 "work"예요 (결정 314·336, 대학 4년 설계, 취업 구현 계획 R4).
        /// </summary>
        public string Stage =>
            _working ? "work" : IsJobPrepPhase ? "jobprep" : _universityYears > 0 ? "university" : "high";

        /// <summary>
        /// 마을 버튼 이름의 단계예요. 자퇴한 판은 "dropout", 재수 해는 "retake"예요 (게시판 83-2). 검정고시에 붙은 자퇴생의
        /// 진짜 재수 해도 "retake"예요 (결정 724).
        /// </summary>
        public string TownStage =>
            Stage != "high" ? Stage : DroppedOut && !RealRetake ? "dropout" : _retakeYears > 0 ? "retake" : Stage;

        /// <summary>직장을 시작했는지. 직장 단계는 취준 해를 끝낸 뒤에만 열려요 (직장 뼈대 설계 3-8).</summary>
        public bool IsWorkPhase => _working;

        /// <summary>직장을 시작한 칸 번호. 직장 전에는 -1이에요. 선택 기록의 직장 칸 이름을 붙이는 데 써요.</summary>
        public int WorkStartSlot => _workStartSlot;

        /// <summary>취준 해를 더했는지.</summary>
        public bool IsJobPrepPhase => _jobPrepYears > 0;

        /// <summary>더한 취준 해의 수. 상한은 없어요 (취업 설계 4-1).</summary>
        public int JobPrepYears => _jobPrepYears;

        /// <summary>마지막 사직 때까지 더한 취준 해. 0이면 사직한 적이 없거나 옛 저장이에요 (게시판 83-5).</summary>
        public int PrepYearsAtResign => _prepYearsAtResign;

        /// <summary>대학을 시작했는지.</summary>
        public bool IsUniversityPhase => _universityYears > 0;

        /// <summary>시작한 대학 해의 수 (4년제 4, 전문대 2). 시작 전에는 0이에요.</summary>
        public int UniversityYears => _universityYears;

        /// <summary>칸 없이 지난 해의 수(휴학·병역). 나이만 늘어요 (대학 구현 계획 R7, 취업 구현 계획 R20).</summary>
        public int LeaveYears => _leaveYears;

        /// <summary>첫 칸(고1)의 나이 (결정 314).</summary>
        public const int FirstAge = 17;

        /// <summary>지금 나이. 끝낸 해와 칸 없이 지난 해를 더해요.</summary>
        public int Age => FirstAge + SlotsDone / _rules.slots_per_year + _leaveYears;

        /// <summary>
        /// 고3이 끝났을 때(SlotsDone이 years × slots_per_year가 된 순간)의 기술 값. 아직이면 -1이에요.
        /// 재수 해는 졸업 뒤라 바꾸지 않아요 (취업 구현 계획 R15, 결정 90).
        /// </summary>
        public int TechnicalAtGraduation => _technicalAtGraduation;

        /// <summary>
        /// 칸의 보기를 고르고 끝냈을 때 그 보기로 불러요. 강제 휴식·입원은 부르지 않고 대체 보기는 불러요.
        /// 칸 기록까지 끝낸 뒤라 SlotsDone은 이미 늘어 있어요.
        /// </summary>
        public event Action<ChoiceData> ChoiceCompleted;

        /// <summary>
        /// 어떤 칸이든 끝나면 한 번 불러요. 보기 칸은 그 보기, 강제 휴식·입원은 null이에요. 보기 칸이면
        /// ChoiceCompleted 다음에 와요 (결정 238·346). 한 해짜리 기간(휴학 등)은 칸이 아니라 부르지 않아요.
        /// </summary>
        public event Action<ChoiceData> SlotCompleted;

        /// <summary>다음 칸이 입원 칸으로 예약돼 있는지 (게이지 0 입원이나 휴직 예약).</summary>
        public bool HospitalPending => _hospitalPending;

        /// <summary>다음 칸이 육아 칸으로 예약돼 있는지 (결정 472). 입원 예약이 있으면 입원 칸이 먼저예요.</summary>
        public bool ParentingPending => _parentingPending;

        /// <summary>
        /// 보기를 거를 조건을 정해요. false를 돌려주는 보기는 마을 보기와 계열 보기에 나오지 않아요 (정장·인턴처럼 한 번만
        /// 하는 보기, 취업 구현 계획 R7). null이면 모두 허용해요. Start가 지워요.
        /// </summary>
        public void SetChoiceFilter(Predicate<ChoiceData> allowed) => _choiceSystem.SetFilter(allowed);

        /// <summary>
        /// 칸(한 해 안 번호)에 따라 달라지는 보기 거르기를 정해요 (대학 계절학기, 결정 394). SetChoiceFilter와 같은 자리라
        /// 나중에 정한 쪽이 이기고, Start가 지워요.
        /// </summary>
        public void SetSlotChoiceFilter(Func<ChoiceData, int, bool> allowed) => _choiceSystem.SetSlotFilter(allowed);

        /// <summary>
        /// id로 보기를 찾아요 (표·외출·더한 보기·대체 보기). 판 저장이 뽑은 보기를 되살릴 때 써요. 없으면 KeyNotFoundException.
        /// </summary>
        public ChoiceData FindChoice(string id) => _choiceSystem.FindById(id);

        /// <summary>지금 칸 (BeginSlot 뒤 칸이 끝날 때까지, 없으면 null). 마을 루프가 같은 객체를 써요 (구현계획_저장 Task 2b).</summary>
        internal SlotStart CurrentSlot => _current;

        /// <summary>그 장소·단계에 허용된 보기가 있는지. 돈은 보지 않아요.</summary>
        public bool HasAnyAt(Place place, string stage) => _choiceSystem.HasAnyAt(place, stage);

        /// <summary>성별 "male", "female". 주지 않았으면 null.</summary>
        public string Gender { get; private set; }

        /// <summary>
        /// 학교를 골라 시작값으로 초기화해요 (게임 흐름 4-1 시작, 결정 314·316). 학교는 조건 없이 고르고
        /// 입학금은 시작 돈에서 내요. 알 수 없는 학교이거나 입학금이 모자라면 아무것도 바꾸지 않고 예외를 던져요.
        /// talents는 재능 카드예요 (결정 240·443): 고른 능력치를 올려 시작해요. 능력치가 아니거나 겹치면 같은 식으로
        /// 예외예요.
        /// </summary>
        public void Start(
            int wealthTier, string gender, string schoolId, IReadOnlyList<GaugeType> talents = null)
        {
            SchoolData school = FindAffordableSchool(wealthTier, schoolId);
            CheckTalents(talents);
            WealthTier = wealthTier;
            Gender = gender;
            Gauges = new GaugeSet(_rules.start_ability, _rules.start_survival);
            _growth.Reset(school);
            Tendency = new Tendency();
            _gaugeSystem = new GaugeSystem(_rules.zero_limit);
            Money = SchoolSystem.StartMoney(_rules, wealthTier) - school.tuition;
            EnrolledSchoolId = school.id;
            _choiceSystem.ClubsAtSchool = school.id == ChoiceSystem.ClubSchoolId;
            ResetProgress();
            AddTalentBonus(talents);
        }

        private SchoolData FindAffordableSchool(int wealthTier, string schoolId)
        {
            SchoolData school = _schoolSystem.Find(schoolId)
                ?? throw new ArgumentException("알 수 없는 학교예요.", nameof(schoolId));
            if (!SchoolSystem.CanAfford(_rules, school, wealthTier))
            {
                throw new ArgumentException("입학금이 모자라 갈 수 없는 학교예요.", nameof(schoolId));
            }

            return school;
        }

        private static void CheckTalents(IReadOnlyList<GaugeType> talents)
        {
            var seen = new HashSet<GaugeType>();
            foreach (GaugeType type in talents ?? Array.Empty<GaugeType>())
            {
                if (!GaugeTypes.IsAbility(type) || !seen.Add(type))
                {
                    throw new ArgumentException("재능 카드는 능력치마다 한 장이에요.", nameof(talents));
                }
            }
        }

        /// <summary>고1에 시작할 때의 능력치예요 (재능 카드 포함). 재능을 저장하지 않던 옛 세이브는 카드 없이 세요.</summary>
        public int StartAbility(GaugeType type) =>
            _rules.start_ability + (_talents.Contains(type) ? LegacyRules.TalentBonus : 0);

        private void AddTalentBonus(IReadOnlyList<GaugeType> talents)
        {
            _talents.Clear();
            foreach (GaugeType type in talents ?? Array.Empty<GaugeType>())
            {
                _talents.Add(type);
                AddGauge(type, LegacyRules.TalentBonus);
            }
        }

        // 칸 진행과 해 수, 쌓는 중인 칸, 기록을 처음으로 돌려요.
        private void ResetProgress()
        {
            SlotsDone = 0;
            IsEarlyEnded = false;
            _hospitalPending = _parentingPending = false;
            _retakeYears = _universityYears = _leaveYears = _jobPrepYears = _prepYearsAtResign = 0;
            _working = false;
            SetRecoveryBonus(null, 0); // 집 쉬기 덤은 한 인생의 것: 새 인생은 본가(0%)에서 시작해요 (결정 456)
            _workStartSlot = -1;
            _workSlots = 0;
            _technicalAtGraduation = -1;
            ResetDropout();
            _choiceSystem.ClearAdded();
            _choiceSystem.SetFilter(null);
            _current = null;
            _plan = null;
            _spanning = false;
            _history.Clear();
            Array.Clear(_carry, 0, _carry.Length);
            Array.Clear(_slotDecay, 0, _slotDecay.Length);
            SlotAllowance = 0;
            _cards.Restore(0, null);
        }

        /// <summary>
        /// 입학한 뒤 대학 해(4년제 4, 전문대 2)를 이어 붙여요. 고교(와 재수)를 끝낸 판에서 한 번만 부를 수 있어요.
        /// </summary>
        public void BeginUniversity(int years)
        {
            if (!IsSchoolLifeComplete || IsEarlyEnded || _universityYears > 0 || _jobPrepYears > 0 || years <= 0)
            {
                throw new InvalidOperationException("대학은 고교 생활을 끝낸 판에서 한 번만 시작할 수 있어요.");
            }

            _universityYears = years;
        }

        /// <summary>휴학 한 해를 센 값에 더해요. 칸은 쓰지 않아요 (구현 계획 R7).</summary>
        public void AddLeaveYear() => _leaveYears++;

        /// <summary>돈을 더하거나 빼요 (휴학 효과, 등록금). 음수 결과를 막는 일은 부르는 쪽이 해요.</summary>
        public void AddMoney(long amount) => Money += amount;

        /// <summary>게이지를 더하고 기본·올린 상한에 맞춰 잘라요 (어학연수 언어 +30 등, 칸을 쓰지 않는 효과용).</summary>
        public void AddGauge(GaugeType type, int amount)
        {
            Gauges.Add(type, amount);
            Gauges.Clamp(_rules.gauge_min, _rules.gauge_max);
        }

        /// <summary>그 게이지의 지금 상한이에요 (기본 상한과 올린 상한 중 큰 값).</summary>
        public int MaxOf(GaugeType type) => Gauges.MaxOf(type, _rules.gauge_max);

        /// <summary>
        /// 말풍선을 눌러 능력치를 1 올려요 (하루 흐름 구현 계획 R5). 상한을 넘지 않고, 칸 기록은 남기지 않아요.
        /// 칸 도중에 쌓이는 값을 건드리지 않게 그 게이지만 바꾸고 다른 게이지는 자르지 않아요.
        /// </summary>
        public void ClaimBubble(GaugeType type)
        {
            if (!GaugeTypes.IsAbility(type))
            {
                throw new ArgumentException("말풍선은 능력치만 올려요.", nameof(type));
            }

            if (Gauges.Get(type) < Gauges.MaxOf(type, _rules.gauge_max))
            {
                Gauges.Add(type, 1);
            }
        }

        /// <summary>그 게이지의 상한을 올려요 (병역 뒤 체력 +10).</summary>
        public void RaiseMax(GaugeType type, int amount)
        {
            Gauges.SetMax(type, _rules.gauge_max + amount);
        }

        /// <summary>마을·보기 풀에 선택지를 더해요 (전공 공부 보기).</summary>
        public void AddChoice(ChoiceData choice) => _choiceSystem.Add(choice);

        /// <summary>
        /// 재수 한 해(칸 4개)를 더해요. 판이 끝난 뒤에만 부를 수 있고, 조기 종료한 판에서는 못 해요 (결정 126).
        /// </summary>
        public void AddRetakeYear()
        {
            if (!IsSchoolLifeComplete || IsEarlyEnded || _universityYears > 0 || _jobPrepYears > 0)
            {
                throw new InvalidOperationException("재수는 고교 생활을 끝낸 판에서만 할 수 있어요.");
            }

            _retakeYears++;
        }

        /// <summary>
        /// 취준 한 해(칸 4개)를 더해요 (취업 구현 계획 R4). 판이 끝난 뒤(고교나 대학) 칸 사이에만 부를 수 있고,
        /// 조기 종료한 판이거나 한 해짜리 기간이 진행 중이면 못 해요. 해 수 상한은 없어요 (취업 설계 4-1).
        /// </summary>
        public void AddJobPrepYear()
        {
            if (!IsSchoolLifeComplete || IsEarlyEnded || _spanning || _plan != null)
            {
                throw new InvalidOperationException("취준은 학교 생활을 끝낸 판의 칸 사이에만 시작할 수 있어요.");
            }

            _jobPrepYears++;
        }

        /// <summary>
        /// 직장 단계를 시작해요 (직장 뼈대 설계 3-8, 결정 336·337). 취준 해를 끝낸 판의 칸 사이에만 부를 수 있고,
        /// 조기 종료한 판이거나 한 해짜리 기간이 진행 중이면 못 해요. 직장에서는 칸이 끝나지 않고 용돈이 없어요.
        /// </summary>
        public void BeginWork()
        {
            if (!IsJobPrepPhase || !IsSchoolLifeComplete || IsEarlyEnded || _spanning || _plan != null)
            {
                throw new InvalidOperationException("직장은 취준 해를 끝낸 판의 칸 사이에만 시작할 수 있어요.");
            }

            _working = true;
            _workStartSlot = SlotsDone;
        }

        /// <summary>
        /// 직장 단계를 끝내요 (이직·사직, 결정 346). 한 해가 끝난 칸 사이에서만 부를 수 있어요. 직장에서 보낸 칸 수를 판 끝
        /// 계산에 더하고 취준 단계로 돌아가요. 취준 해를 더하면 다시 BeginWork로 직장을 시작할 수 있어요.
        /// </summary>
        public void EndWork()
        {
            if (!_working || !IsYearComplete || IsEarlyEnded || _current != null || _plan != null || _spanning)
            {
                throw new InvalidOperationException("직장은 한 해가 끝난 칸 사이에만 끝낼 수 있어요.");
            }

            _workSlots += SlotsDone - _workStartSlot;
            _prepYearsAtResign = _jobPrepYears;
            _working = false;
        }

        /// <summary>
        /// 다음 칸을 입원 칸으로 예약해요 (휴직, 결정 238). 게이지 0 횟수는 늘리지 않아요. 칸 사이에만 부를 수 있어요.
        /// </summary>
        public void ScheduleLeave()
        {
            if (_current != null || _plan != null || _spanning || IsEarlyEnded)
            {
                throw new InvalidOperationException("휴직은 칸 사이에만 예약할 수 있어요.");
            }

            _hospitalPending = true;
        }

        /// <summary>
        /// 다음 칸을 육아 칸으로 예약해요 (결정 472). 보기 없이 흐르고 회복이 없어요(자연 감소만). 칸 사이에만 부를 수 있어요.
        /// </summary>
        public void ScheduleParenting()
        {
            if (_current != null || _plan != null || _spanning || IsEarlyEnded)
            {
                throw new InvalidOperationException("육아 칸은 칸 사이에만 예약할 수 있어요.");
            }

            _parentingPending = true;
        }

        /// <summary>육아 칸 예약을 지워요 (사직하면 남은 육아 칸을 비워요, F21 ③).</summary>
        public void CancelParenting() => _parentingPending = false;

        /// <summary>
        /// SCR-02에서 [선택하기]를 누를 때 불러요. 용돈·자연 감소를 칸 날수에 비례해 적용하고(결정 390)
        /// 입원 칸인지와 보기를 돌려줘요.
        /// </summary>
        public SlotStart BeginSlot()
        {
            EnsurePlayable();
            int factor = Stage == "university" ? UniversityRules.AllowanceFactor : 1; // 결정 660
            int allowance = GetsAllowance ? _rules.allowance_per_slot[WealthTier] * factor : 0;
            SlotAllowance = SlotWeight.ApplyMoney(allowance, SlotInYear, ref _carry[_carry.Length - 1]);
            Money += SlotAllowance;
            Array.Clear(_slotDecay, 0, _slotDecay.Length);
            foreach (GaugeType type in GaugeTypes.Survival)
            {
                // 나머지는 보기 효과와 같은 게이지 변화(감소는 음수)로 넘겨요. 부호가 다르면 서로 지워져요.
                int decay = -SlotWeight.Apply(-_rules.decay_per_slot.Get(type), SlotInYear, ref _carry[(int)type]);
                _slotDecay[(int)type] = decay;
                Gauges.Add(type, -decay);
            }

            _current = _hospitalPending ? new SlotStart { IsHospital = true }
                : _parentingPending ? new SlotStart { IsParenting = true } : DrawSlot();
            return _current;
        }

        /// <summary>
        /// 지금 칸에서 value원(비용은 음수)이 실제로 움직일 돈이에요. 넘어온 몫의 복사본으로 셈해서 적용과 같아요 (게시판 39).
        /// </summary>
        public int SlotMoney(int value)
        {
            int carry = _carry[_carry.Length - 1];
            return SlotWeight.ApplyMoney(value, SlotInYear, ref carry);
        }

        /// <summary>
        /// 칸마다 용돈을 받는지. 직장에 다니는 동안과, 한 번 일한 뒤(사직 뒤 취준 해)에는 없어요 (결정 416).
        /// 첫 취준 해까지는 받아요.
        /// </summary>
        public bool GetsAllowance => !_working && _workSlots == 0;

        /// <summary>
        /// 지금(또는 막 끝낸) 칸이 받은 용돈(원). 칸 날수에 비례한 값이에요 (결정 390). 돈 나머지는 보기 비용·번 돈과
        /// 같이 써서 한 칸의 용돈은 따로 나눈 값과 ±1원 다를 수 있지만, 한 해 용돈과 비용을 합친 값은 정확해요.
        /// </summary>
        public int SlotAllowance { get; private set; }

        /// <summary>지금(또는 막 끝낸) 칸에 줄어든 그 생존 게이지 값. 칸 날수에 비례한 값이에요 (결정 390).</summary>
        public int SlotDecay(GaugeType type) => _slotDecay[(int)type];

        /// <summary>지금 칸(SlotsDone)이 한 해의 몇 번째 칸인지 (0부터).</summary>
        public int SlotInYear => SlotsDone % _rules.slots_per_year;

        /// <summary>
        /// 막 끝낸 칸이 한 해의 몇 번째 칸인지 (0부터). ChoiceCompleted는 SlotsDone을 올린 뒤에 오므로 그 앞 칸이에요.
        /// 칸 끝에 세는 값(실적, 취준 연습·자격증)을 칸 날수에 비례해 나눌 때 써요 (결정 397).
        /// </summary>
        public int CompletedSlotInYear => (SlotsDone + _rules.slots_per_year - 1) % _rules.slots_per_year;

        /// <summary>
        /// 고른 보기를 칸 전체에 한 번에 적용해요 (게임 흐름 4-2 7번). BeginAccrual·모든 날 AccrueDay·CompleteAccrual과 같아요.
        /// </summary>
        public void Choose(ChoiceData choice)
        {
            BeginAccrual(choice);
            AccrueWholeSlot();
        }

        /// <summary>
        /// 고른 보기로 칸의 날마다 쌓기를 시작해요. 효과는 지금 게이지로 한 번 계산해 합만 기억하고 값은 그대로 둬요.
        /// </summary>
        public void BeginAccrual(ChoiceData choice)
        {
            EnsureChoosing();
            if (!_current.Affordable.Contains(choice))
            {
                throw new ArgumentException("고를 수 없는 보기예요.", nameof(choice));
            }

            PlanChoice(choice);
        }

        /// <summary>쌓는 중인 칸이 있는지 (BeginAccrual 뒤 CompleteAccrual 전).</summary>
        public bool IsAccruing => _plan != null && !_spanning;

        /// <summary>
        /// 칸의 dayIndex번째 날(0부터, totalDays일 중)까지 쌓일 몫만큼 게이지·돈을 더해요. 범위 자르기와 0 판정은
        /// CompleteAccrual에서 해요. 이미 쌓은 날은 다시 쌓지 않아요. totalDays가 앞서 준 날수와 다르면 예외예요.
        /// </summary>
        public void AccrueDay(int dayIndex, int totalDays)
        {
            EnsureAccruing();
            AccrueTo(dayIndex, totalDays);
        }

        private void AccrueTo(int dayIndex, int totalDays)
        {
            if (_accrualDays != 0 && totalDays != _accrualDays)
            {
                throw new ArgumentException("같은 기간 안에서는 날수가 같아야 해요.", nameof(totalDays));
            }

            if (dayIndex <= _accruedDay)
            {
                return;
            }

            AddAccrued(_plan.AddDays(Gauges, _accruedDay, dayIndex, totalDays));
            _accruedDay = dayIndex;
            _accrualDays = totalDays;
        }

        /// <summary>
        /// 남은 몫을 마저 더하고 성장 보정·성향·재능·범위 자르기·0 판정·기록을 지금까지와 똑같이 처리해 칸을 끝내요.
        /// </summary>
        public void CompleteAccrual()
        {
            EnsureAccruing();
            AddRemaining();
            EffectPlan plan = _plan;
            ChoiceData choice = _planChoice;
            _plan = null;
            if (choice != null)
            {
                FinishChoice(choice, plan);
            }

            FinishSlot(_planLabel);
            if (choice != null)
            {
                ChoiceCompleted?.Invoke(choice);
            }

            SlotCompleted?.Invoke(choice);
        }

        // 아직 쌓지 않은 몫을 마저 더해요. 아무 날도 쌓지 않았으면 전부 더해요.
        private void AddRemaining()
        {
            int days = Math.Max(1, _accrualDays);
            AddAccrued(_plan.AddDays(Gauges, _accruedDay, days - 1, days));
        }

        private void AddAccrued(int money)
        {
            Money += money;
            AccruedMoney += money;
        }

        /// <summary>한 해짜리 기간(휴학·병역 등)을 지나는 중인지. 그동안은 칸을 시작할 수 없어요.</summary>
        public bool IsSpanRunning => _spanning;

        /// <summary>
        /// 칸 사이에서 한 해짜리 기간(휴학·병역·어학연수·워킹홀리데이·유학)의 날마다 쌓기를 시작해요 (하루 흐름 R3).
        /// plan은 그 한 해 동안의 게이지·돈 변화 합이에요. 칸을 쓰지 않아요 (대학 구현 계획 R7).
        /// </summary>
        public void BeginSpanAccrual(EffectPlan plan)
        {
            if (plan == null)
            {
                throw new ArgumentNullException(nameof(plan));
            }

            if (_current != null || _plan != null || IsEarlyEnded)
            {
                throw new InvalidOperationException("칸 사이에만 한 해짜리 기간을 시작할 수 있어요.");
            }

            _plan = plan;
            _spanning = true;
            _accruedDay = -1;
            _accrualDays = 0;
        }

        /// <summary>기간의 dayIndex번째 날(0부터, totalDays일 중)까지의 몫을 더해요. 날수가 바뀌면 예외예요.</summary>
        public void AccrueSpanDay(int dayIndex, int totalDays)
        {
            EnsureSpanning();
            AccrueTo(dayIndex, totalDays);
        }

        /// <summary>
        /// 남은 몫을 더하고 기간을 끝내요. 게이지가 바뀌는 기간이면 즉시 적용(AddGauge)처럼 범위를 자르고, 휴학 해를 하나 더해요.
        /// </summary>
        public void CompleteSpan()
        {
            EnsureSpanning();
            AddRemaining();
            bool clamp = _plan.ChangesGauges;
            _plan = null;
            _spanning = false;
            if (clamp)
            {
                Gauges.Clamp(_rules.gauge_min, _rules.gauge_max);
            }

            _leaveYears++;
        }

        private void EnsureSpanning()
        {
            if (!_spanning)
            {
                throw new InvalidOperationException("지나는 중인 기간이 없어요.");
            }
        }

        /// <summary>지금 칸(한 해 안 번호)의 날수예요.</summary>
        public int DaysInCurrentSlot => GameCalendar.DaysIn(SlotInYear);

        private void AccrueWholeSlot()
        {
            int days = DaysInCurrentSlot;
            for (int day = 0; day < days; day++)
            {
                AccrueDay(day, days);
            }

            CompleteAccrual();
        }

        /// <summary>
        /// 이번 칸에 그 장소에서 할 선택지를 뽑아요. 값은 바꾸지 않아요.
        /// </summary>
        public ChoiceData PickForPlace(Place place)
        {
            EnsureChoosing();
            return _choiceSystem.PickForPlace(place, Stage, Money, SlotInYear);
        }

        /// <summary>
        /// 그 칸(0부터 센 번호)이 방학(여름방학·겨울방학)인지. 문구에 쓰는 이름표예요 (결정 312·387).
        /// 학교가 쉬는지는 SchoolClosedIn으로 봐요.
        /// </summary>
        public bool IsVacation(int slotIndex) => GameCalendar.IsVacationSlot(slotIndex % _rules.slots_per_year);

        /// <summary>
        /// 그 칸(0부터 센 번호)에 학교가 쉬는지. 여름방학은 늘 쉬고, 겨울방학은 고교(와 그 아래)만 쉬어요. 대학은 겨울에
        /// 캠퍼스를 열어요(계절학기 칸). 단계는 지금 단계로 봐요 (결정 312·394, 달력 개편 C8). 취준·직장에서도 겨울에
        /// true지만, 그 단계에는 학교 버튼이 회사(Place.Work)로 바뀌고(Places.InStage) 회사는 방학이 없어 쓰이지 않아요.
        /// 자퇴한 판의 학교 버튼은 도서관이라 방학에도 열어요 (구현계획_고교자퇴 R2).
        /// </summary>
        public bool SchoolClosedIn(int slotIndex)
        {
            int inYear = slotIndex % _rules.slots_per_year;
            bool vacation = inYear == GameCalendar.SummerSlot
                || (inYear == GameCalendar.WinterSlot && Stage != "university");
            return vacation && TownStage != "dropout";
        }

        /// <summary>그 장소에서 지금 가진 돈으로 지금 칸에 할 수 있는 일이 있는지 (결정 310·390).</summary>
        public bool CanDoAt(Place place) => CanDoAt(place, SlotsDone);

        /// <summary>
        /// 그 장소에서 slotIndex번째 칸에 지금 돈으로 고를 수 있는 보기예요 (게시판 1). 뽑지 않고 표 차례 그대로예요.
        /// </summary>
        public List<ChoiceData> OptionsAt(Place place, int slotIndex)
        {
            int inYear = slotIndex % _rules.slots_per_year;
            return _choiceSystem.At(place, Stage, inYear).FindAll(c => _choiceSystem.CanTake(c, Money, inYear));
        }

        /// <summary>
        /// 그 장소에서 지금 가진 돈으로 slotIndex번째 칸(0부터 센 번호)에 할 수 있는 일이 있는지. 비용은 그 칸의
        /// 날수에 비례한 값으로 봐요 (결정 310·390).
        /// </summary>
        public bool CanDoAt(Place place, int slotIndex)
        {
            return _choiceSystem.CanDoAt(place, Stage, Money, slotIndex % _rules.slots_per_year);
        }

        /// <summary>
        /// 그 장소에서 slotIndex번째 칸에 드는 비용의 범위(원)예요 (게시판 20). 돈이 드는 보기가 없으면 null이에요.
        /// </summary>
        public (int Min, int Max)? PriceAt(Place place, int slotIndex)
        {
            int inYear = slotIndex % _rules.slots_per_year;
            var prices = _choiceSystem.At(place, Stage, inYear)
                .ConvertAll(choice => SlotWeight.PreviewMoney(CostAt(choice, inYear), inYear));
            prices.RemoveAll(price => price <= 0);
            prices.Sort();
            return prices.Count == 0 ? ((int, int)?)null : (prices[0], prices[prices.Count - 1]);
        }

        /// <summary>
        /// 장소에서 뽑은 선택지를 고른 것과 똑같이 적용해요 (마을 방치 화면 설계 4장).
        /// </summary>
        public void ChooseAtPlace(Place place, ChoiceData pick)
        {
            BeginAccrualAt(place, pick);
            AccrueWholeSlot();
        }

        /// <summary>장소에서 뽑은 선택지로 칸의 날마다 쌓기를 시작해요 (ChooseAtPlace의 날마다 판).</summary>
        public void BeginAccrualAt(Place place, ChoiceData pick)
        {
            EnsureChoosing();
            bool here = pick != null && (pick.id == Places.FallbackId || _choiceSystem.IsAt(pick, place));
            if (!here || !_choiceSystem.CanTake(pick, Money, SlotInYear))
            {
                throw new ArgumentException("이 장소에서 할 수 없는 보기예요.", nameof(pick));
            }

            PlanChoice(pick);
        }

        /// <summary>회복 배율을 받는 보기 id예요 (없으면 null).</summary>
        public string RecoveryBonusId { get; private set; }

        /// <summary>회복 배율(%)이에요. 0이면 배율이 없어요.</summary>
        public int RecoveryBonusPercent { get; private set; }

        /// <summary>
        /// 그 보기를 고를 때 체력·멘탈·건강의 늘어나는 몫에 percent%를 더해요. 줄어드는 몫과 다른 게이지, 다른 보기는 그대로예요.
        /// 칸마다 얼마를 더할지는 HousingRules.RecoveryExtra가 정해요 (결정 456, 초안).
        /// </summary>
        public void SetRecoveryBonus(string choiceId, int percent)
        {
            if (percent < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(percent), percent, "회복 배율은 0 이상이에요");
            }

            RecoveryBonusId = choiceId;
            RecoveryBonusPercent = percent;
        }

        private void PlanChoice(ChoiceData choice)
        {
            int[] before = EffectPlan.Snapshot(Gauges);
            _effects.Apply(Gauges, EffectsOf(choice), Tendency);
            SetPlan(before, choice.earn_money - CostOf(choice), choice.title, choice);
            AddRecoveryBonus(choice);
        }

        // 회복 배율을 받는 보기면 칸 몫을 나눈 뒤의 계획에 체력·멘탈·건강의 덤을 더해요. 덤은 칸마다 정수로 나눠 한 해 합이
        // 3 × 값 × 배율 / 100이 되게 해요 (결정 456, 이 판단은 구현계획_주거 Task 3 수정 1). 범위는 날마다 쌓은 뒤 잘라요.
        private void AddRecoveryBonus(ChoiceData choice)
        {
            if (RecoveryBonusPercent == 0 || choice.id != RecoveryBonusId)
            {
                return;
            }

            foreach (GaugeType type in s_recoveryGauges)
            {
                int extra = HousingRules.RecoveryExtra(choice.effects.Get(type), RecoveryBonusPercent, SlotInYear);
                _plan = _plan.Plus(type, extra);
            }
        }

        private static readonly GaugeType[] s_recoveryGauges =
            { GaugeType.Stamina, GaugeType.Mental, GaugeType.Health };

        // 적용해 본 게이지와 before의 차이를 합으로 기억하고 게이지는 before로 되돌려요. 보기·강제 휴식은 칸 하나의
        // 값이라 칸 날수에 비례해 나눠요 (결정 390). 입원 회복은 나누지 않아요 (제안, 달력 개편 Task 2 보고).
        private void SetPlan(int[] before, int money, string label, ChoiceData choice, bool weigh = true)
        {
            EffectPlan plan = EffectPlan.Between(before, Gauges, money);
            _plan = weigh ? plan.Weighed(SlotInYear, _carry) : plan;
            EffectPlan.Restore(Gauges, before);
            _planLabel = label;
            _planChoice = choice;
            _accruedDay = -1;
            _accrualDays = 0;
        }

        // 지금까지 ApplyChoice가 효과 뒤에 하던 일이에요. 성장 보정은 이 칸 효과로 오른 만큼(plan)만 봐요.
        private void FinishChoice(ChoiceData choice, EffectPlan plan)
        {
            if (SlotsDone < HighSchoolSlots && !IsRetakeYear && !DroppedOut)
            {
                _growth.Apply(Gauges, BeforeEffect(plan), SlotsDone / _rules.slots_per_year);
            }

            if (Stage == _rules.tendency_stage)
            {
                Tendency.Move(choice.tendency);
            }

            if (choice.category == _rules.talent_category)
            {
                Tendency.AddTalent();
            }
        }

        // 이 칸 효과를 받기 전 능력치 (지금 값에서 이 칸 효과의 합을 뺀 값).
        private int[] BeforeEffect(EffectPlan plan)
        {
            int[] before = SchoolGrowth.Snapshot(Gauges);
            for (int i = 0; i < before.Length; i++)
            {
                before[i] -= plan.Gauge(GaugeTypes.Abilities[i]);
            }

            return before;
        }

        /// <summary>
        /// 강제 휴식을 칸 전체에 한 번에 적용해요. 돈·성향·재능은 그대로예요.
        /// </summary>
        public void ChooseForcedRest()
        {
            BeginForcedRestAccrual();
            AccrueWholeSlot();
        }

        /// <summary>강제 휴식으로 칸의 날마다 쌓기를 시작해요.</summary>
        public void BeginForcedRestAccrual()
        {
            EnsureChoosing();
            if (!_current.ForcedRestAvailable)
            {
                throw new InvalidOperationException("강제 휴식이 나오지 않은 칸이에요.");
            }

            int[] before = EffectPlan.Snapshot(Gauges);
            _effects.Apply(Gauges, _rules.forced_rest, Tendency);
            SetPlan(before, 0, ForcedRestLabel, null);
        }

        /// <summary>
        /// 입원 회복량을 칸 전체에 한 번에 적용해요 (POP-01 확인).
        /// </summary>
        public void ConfirmHospital()
        {
            BeginHospitalAccrual();
            AccrueWholeSlot();
        }

        /// <summary>입원 회복으로 칸의 날마다 쌓기를 시작해요. 번아웃 휴직이면 기록에 "휴직"으로 남아요.</summary>
        public void BeginHospitalAccrual(bool burnout = false)
        {
            if (_current == null || !_current.IsHospital || _plan != null)
            {
                throw new InvalidOperationException("입원 칸이 아니에요.");
            }

            _hospitalPending = false;
            int[] before = EffectPlan.Snapshot(Gauges);
            _effects.Apply(Gauges, _rules.hospital, Tendency);
            SetPlan(before, 0, burnout ? LeaveLabel : HospitalLabel, null, false);
        }

        /// <summary>육아 칸을 칸 전체에 한 번에 지나요 (게이지는 BeginSlot의 자연 감소만).</summary>
        public void ConfirmParenting()
        {
            BeginParentingAccrual();
            AccrueWholeSlot();
        }

        /// <summary>육아 칸의 날마다 쌓기를 시작해요. 쌓을 효과가 없어요 (결정 472).</summary>
        public void BeginParentingAccrual()
        {
            if (_current == null || !_current.IsParenting || _plan != null)
            {
                throw new InvalidOperationException("육아 칸이 아니에요.");
            }

            _parentingPending = false;
            int[] now = EffectPlan.Snapshot(Gauges);
            SetPlan(now, 0, ParentingLabel, null, false);
        }

        // 해의 첫 뽑기(입원 칸 빼고)만 화면에 보이는 카드예요. 직장 칸에는 카드가 없어요.
        private List<ChoiceData> DrawCards()
        {
            int year = SlotsDone / _rules.slots_per_year;
            if (_working || !_cards.IsCardDraw(year, SlotInYear))
            {
                return _choiceSystem.DrawOptions(Stage, SlotInYear);
            }

            string[] school = Stage == "high" && !IsRetakeYear && !DroppedOut
                ? _schoolSystem.Find(EnrolledSchoolId)?.growth.abilities : null;
            List<ChoiceData> cards = _choiceSystem.DrawOptions(Stage, SlotInYear, (category, pool) =>
                _cards.Narrow(category, pool, school, c => _choiceSystem.CanTake(c, Money, SlotInYear)));
            _cards.Remember(year, cards);
            return cards;
        }

        private SlotStart DrawSlot()
        {
            List<ChoiceData> options = DrawCards();
            if (Stage == "high" && SlotsDone == (_rules.years - 1) * _rules.slots_per_year)
            {
                options.Add(_choiceSystem.SuneungStudy()); // 고3 1학기 카드 (게시판 2), 뽑은 뒤에 더해 무작위는 그대로예요
            }

            return new SlotStart
            {
                Options = options,
                Affordable = _choiceSystem.Affordable(options, Money, SlotInYear),
                ForcedRestAvailable = _choiceSystem.NeedsForcedRest(Gauges),
            };
        }

        private void FinishSlot(string label)
        {
            Gauges.Clamp(_rules.gauge_min, _rules.gauge_max);
            ZeroResult zero = _gaugeSystem.CheckZeros(Gauges);
            IsEarlyEnded = IsEarlyEnded || zero == ZeroResult.EarlyEnd; // 칸 중간 빚 종료(EndByDebt)를 지우지 않아요
            _hospitalPending = zero == ZeroResult.Hospital;
            _history.Add(new SlotRecord { SlotIndex = SlotsDone, Label = label });
            SlotsDone++;
            _current = null;
            if (SlotsDone == _rules.years * _rules.slots_per_year)
            {
                _technicalAtGraduation = Gauges.Get(GaugeType.Technical);
            }
        }

        /// <summary>노후의 칸을 넘겨요. 보기·용돈·자연 감소가 없어요 (구현계획_엔딩대물림 G7·G8).</summary>
        public void PassRetiredSlot() => SlotsDone++;

        /// <summary>생존 게이지 0 횟수가 한도에 닿았는지.</summary>
        public bool ZeroLimitReached => _gaugeSystem.ZeroCount >= _rules.zero_limit;

        /// <summary>생활비를 못 내서 인생을 끝내요 (결정 533·534). early_ended로 저장되고 0 횟수는 그대로예요.</summary>
        public void EndByDebt() => IsEarlyEnded = true;

        /// <summary>
        /// 빚으로 끝난 판이에요: 조기 종료인데 두 번째 0이 아니에요(0으로 끝나면 늘 한도에 닿아요). 따로 저장하지 않아도
        /// 다시 켜면 같아요.
        /// </summary>
        public bool EndedByDebt => IsEarlyEnded && !ZeroLimitReached;

        /// <summary>
        /// 노후의 해 끝 0 판정이에요. 범위를 자르고 지금까지의 횟수에 이어서 세요. 첫 번째 0이면 칸을 쓰지 않고 바로
        /// 입원 회복을 받아요 (G9).
        /// </summary>
        public ZeroResult CheckRetiredZeros()
        {
            Gauges.Clamp(_rules.gauge_min, _rules.gauge_max);
            ZeroResult zero = _gaugeSystem.CheckZeros(Gauges);
            if (zero == ZeroResult.Hospital)
            {
                RecoverInHospital();
            }

            return zero;
        }

        /// <summary>은퇴해서 올 칸이 없는 입원 예약이 있으면 바로 회복하고 true예요.</summary>
        public bool RecoverPendingHospital()
        {
            if (!_hospitalPending)
            {
                return false;
            }

            _hospitalPending = false;
            RecoverInHospital();
            return true;
        }

        private void RecoverInHospital()
        {
            _effects.Apply(Gauges, _rules.hospital, Tendency);
            Gauges.Clamp(_rules.gauge_min, _rules.gauge_max);
        }

        /// <summary>
        /// 칸 사이의 값을 저장 칸에 담아요 (구현계획_저장 Task 2a, S11). 게이지·성향·성장 이월·0 횟수도 같이 담아요.
        /// 칸 중간 값(_current·_plan)은 ToSlotSave가 따로 담아요.
        /// </summary>
        public SchoolSaveData ToSave()
        {
            var data = new SchoolSaveData
            {
                gender = Gender ?? string.Empty,
                wealth_tier = WealthTier,
                school_id = EnrolledSchoolId ?? string.Empty,
                slots_done = SlotsDone,
                money = Money,
                early_ended = IsEarlyEnded,
                carry = (int[])_carry.Clone(),
                slot_decay = (int[])_slotDecay.Clone(),
            };
            data.talents.AddRange(_talents.Select(type => (int)type));
            CaptureHistory(data);
            CaptureProgress(data);
            CaptureGauges(data);
            return data;
        }

        private void CaptureHistory(SchoolSaveData data)
        {
            foreach (SlotRecord record in _history)
            {
                data.history.Add(new SlotRecordSaveData { slot_index = record.SlotIndex, label = record.Label });
            }
        }

        private void CaptureProgress(SchoolSaveData data)
        {
            data.retake_years = _retakeYears;
            data.university_years = _universityYears;
            data.leave_years = _leaveYears;
            data.job_prep_years = _jobPrepYears;
            data.working = _working;
            data.work_start_slot = _workStartSlot;
            data.work_slots = _workSlots;
            data.prep_years_at_resign = _prepYearsAtResign;
            data.card_year = _cards.Year;
            data.last_cards = new List<string>(_cards.Last);
            data.technical_at_graduation = _technicalAtGraduation;
            data.hospital_pending = _hospitalPending;
            data.parenting_pending = _parentingPending;
            data.spanning = _spanning;
            data.slot_allowance = SlotAllowance;
            CaptureDropout(data);
        }

        private void CaptureGauges(SchoolSaveData data)
        {
            foreach (GaugeType type in Enum.GetValues(typeof(GaugeType)))
            {
                data.gauges[(int)type] = Gauges.Get(type);
                data.caps[(int)type] = Gauges.MaxOf(type, 0);
            }

            data.zero_count = _gaugeSystem.ZeroCount;
            data.tendency_score = Tendency.Score;
            data.talent_count = Tendency.TalentCount;
            data.growth_carry = _growth.CarryArray();
        }

        /// <summary>
        /// 저장한 칸 사이 값으로 되살려요 (구현계획_저장 Task 2a, S14). 막 만든 세션에만 불러요. 진행 중이면
        /// InvalidOperationException, 모르는 학교나 길이가 맞지 않는 배열은 ArgumentException이에요 (S9). 칸을 시작하거나
        /// 기간을 만들지 않고 값만 넣어요. 학교 성장 값은 학교 id로 다시 읽어요. 대학·직장이 더한 보기와 거르기는
        /// 그 세션이 다시 붙여요 (S14).
        /// </summary>
        public void Restore(SchoolSaveData data)
        {
            if (data == null)
            {
                throw new ArgumentNullException(nameof(data));
            }

            if (EnrolledSchoolId != null || SlotsDone != 0 || _current != null || _plan != null || _spanning)
            {
                throw new InvalidOperationException("진행 중인 세션에는 되살릴 수 없어요.");
            }

            SchoolData school = _schoolSystem.Find(data.school_id)
                ?? throw new ArgumentException("알 수 없는 학교예요.", nameof(data));
            CheckSaveArrays(data);
            CheckWealthTier(data);
            _growth.Reset(school);
            _growth.RestoreCarry(data.growth_carry);
            Gauges = new GaugeSet(_rules.start_ability, _rules.start_survival);
            RestoreGauges(data);
            RestoreProgress(data);
            EnrolledSchoolId = school.id;
            RestoreSchoolPerks(data); // 동아리는 학교 id를 넣은 뒤에 정해요
        }

        private static void CheckSaveArrays(SchoolSaveData data)
        {
            bool sized = data.carry != null && data.carry.Length == LifeSaveSizes.Carry
                && data.slot_decay != null && data.slot_decay.Length == LifeSaveSizes.Gauges
                && data.gauges != null && data.gauges.Length == LifeSaveSizes.Gauges
                && data.caps != null && data.caps.Length == LifeSaveSizes.Gauges
                && data.history != null && data.slots_done >= 0
                && data.talents != null && data.talents.All(type => GaugeTypes.IsAbility((GaugeType)type));
            if (!sized)
            {
                throw new ArgumentException("학교 세이브의 배열 길이나 칸 수가 맞지 않아요.", nameof(data));
            }
        }

        // 형편 등급은 용돈 표를 가리켜요 (Restore 뒤 칸마다 allowance_per_slot[WealthTier]를 읽어요).
        private void CheckWealthTier(SchoolSaveData data)
        {
            if (data.wealth_tier < 0 || data.wealth_tier >= _rules.allowance_per_slot.Length)
            {
                throw new ArgumentException("형편 등급이 범위를 벗어났어요.", nameof(data));
            }
        }

        private void RestoreGauges(SchoolSaveData data)
        {
            foreach (GaugeType type in Enum.GetValues(typeof(GaugeType)))
            {
                Gauges.Set(type, data.gauges[(int)type]);
                Gauges.SetMax(type, data.caps[(int)type]);
            }

            Tendency = new Tendency();
            Tendency.Restore(data.tendency_score, data.talent_count);
            _gaugeSystem.RestoreZeroCount(data.zero_count);
        }

        private void RestoreProgress(SchoolSaveData data)
        {
            Gender = string.IsNullOrEmpty(data.gender) ? null : data.gender;
            WealthTier = data.wealth_tier;
            SlotsDone = data.slots_done;
            Money = data.money;
            IsEarlyEnded = data.early_ended;
            Array.Copy(data.carry, _carry, _carry.Length);
            Array.Copy(data.slot_decay, _slotDecay, _slotDecay.Length);
            _talents.Clear();
            _talents.AddRange(data.talents.Select(type => (GaugeType)type));
            _history.Clear();
            foreach (SlotRecordSaveData record in data.history)
            {
                _history.Add(new SlotRecord { SlotIndex = record.slot_index, Label = record.label ?? string.Empty });
            }

            RestoreYears(data);
        }

        private void RestoreYears(SchoolSaveData data)
        {
            _retakeYears = data.retake_years;
            _universityYears = data.university_years;
            _leaveYears = data.leave_years;
            _jobPrepYears = data.job_prep_years;
            _working = data.working;
            _workStartSlot = data.work_start_slot;
            _workSlots = data.work_slots;
            _prepYearsAtResign = data.prep_years_at_resign;
            _cards.Restore(data.card_year, data.last_cards);
            _technicalAtGraduation = data.technical_at_graduation;
            _hospitalPending = data.hospital_pending;
            _parentingPending = data.parenting_pending;
            _spanning = data.spanning;
            SlotAllowance = data.slot_allowance;
        }

        /// <summary>
        /// 칸 중간 값(지금 칸의 보기 id들, 쌓는 효과, 고른 보기, 이미 쌓은 날)을 담아요 (S2·S3 ②). 보기는 id만 남겨요.
        /// 한 해짜리 기간(휴학·병역)이 흐르는 중이면 칸은 없고 쌓는 효과만 있어요.
        /// </summary>
        public SchoolSlotSaveData ToSlotSave()
        {
            var data = new SchoolSlotSaveData();
            if (_current != null)
            {
                data.has_slot = true;
                data.is_hospital = _current.IsHospital;
                data.is_parenting = _current.IsParenting;
                data.forced_rest_available = _current.ForcedRestAvailable;
                data.option_ids.AddRange(_current.Options.ConvertAll(choice => choice.id));
                data.affordable_ids.AddRange(_current.Affordable.ConvertAll(choice => choice.id));
            }

            if (_plan != null)
            {
                CapturePlan(data);
            }

            return data;
        }

        private void CapturePlan(SchoolSlotSaveData data)
        {
            int[] values = _plan.ToArray();
            data.has_plan = true;
            Array.Copy(values, data.plan_gauges, data.plan_gauges.Length);
            data.plan_money = values[values.Length - 1];
            data.plan_choice_id = _planChoice?.id ?? string.Empty;
            data.plan_label = _planLabel ?? string.Empty;
            data.accrued_day = _accruedDay;
            data.accrual_days = _accrualDays;
        }

        /// <summary>
        /// 저장한 칸 중간 값으로 되살려요 (구현계획_저장 Task 2a, S14). Restore 뒤, 대학·취준·직장이 보기를 더하고 거른 뒤에
        /// 불러요. 칸이나 쌓는 효과가 이미 있으면 InvalidOperationException, 모르는 보기 id는 KeyNotFoundException,
        /// 배열 길이가 맞지 않거나 기간이 흐른다는데 쌓는 효과가 없으면 ArgumentException이에요. 쌓기를 다시 시작하지 않고 값만 넣어요.
        /// </summary>
        public void RestoreSlot(SchoolSlotSaveData data)
        {
            CheckSlotRestorable(data);
            SlotStart slot = data.has_slot ? RebuildSlot(data) : null;
            EffectPlan plan = null;
            if (data.has_plan)
            {
                plan = RebuildPlan(data);
            }

            _current = slot;
            _plan = plan;
        }

        private void CheckSlotRestorable(SchoolSlotSaveData data)
        {
            if (data == null)
            {
                throw new ArgumentNullException(nameof(data));
            }

            if (_current != null || _plan != null)
            {
                throw new InvalidOperationException("진행 중인 칸에는 되살릴 수 없어요.");
            }

            if (_spanning && !data.has_plan)
            {
                throw new ArgumentException("기간이 흐르는 세이브에 쌓는 효과가 없어요.", nameof(data));
            }
        }

        private SlotStart RebuildSlot(SchoolSlotSaveData data)
        {
            if (data.option_ids == null || data.affordable_ids == null)
            {
                throw new ArgumentException("칸 세이브의 보기 목록이 없어요.", nameof(data));
            }

            return new SlotStart
            {
                IsHospital = data.is_hospital,
                IsParenting = data.is_parenting,
                ForcedRestAvailable = data.forced_rest_available,
                Options = data.option_ids.ConvertAll(FindChoice),
                Affordable = data.affordable_ids.ConvertAll(FindChoice),
            };
        }

        // 쌓는 효과와 함께 고른 보기·이름·쌓은 날을 되돌려요. 실패해도 세션이 반쯤 바뀌지 않게 값을 다 만든 뒤 넣어요.
        private EffectPlan RebuildPlan(SchoolSlotSaveData data)
        {
            if (data.plan_gauges == null || data.plan_gauges.Length != LifeSaveSizes.Gauges)
            {
                throw new ArgumentException("쌓는 효과의 게이지 배열 길이가 맞지 않아요.", nameof(data));
            }

            var values = new int[EffectPlan.CarrySize];
            Array.Copy(data.plan_gauges, values, data.plan_gauges.Length);
            values[values.Length - 1] = data.plan_money;
            EffectPlan plan = EffectPlan.FromArray(values);
            _planChoice = string.IsNullOrEmpty(data.plan_choice_id) ? null : FindChoice(data.plan_choice_id);
            _planLabel = data.plan_label ?? string.Empty;
            _accruedDay = data.accrued_day;
            _accrualDays = data.accrual_days;
            return plan;
        }

        private void EnsurePlayable()
        {
            if (IsEarlyEnded || IsSchoolLifeComplete || _current != null || _spanning)
            {
                throw new InvalidOperationException("지금은 새 칸을 시작할 수 없어요.");
            }
        }

        private void EnsureChoosing()
        {
            if (_current == null || _current.IsHospital || _current.IsParenting)
            {
                throw new InvalidOperationException("보기를 고를 칸이 아니에요.");
            }

            if (_plan != null)
            {
                throw new InvalidOperationException("이 칸은 이미 골랐어요.");
            }
        }

        private void EnsureAccruing()
        {
            if (_plan == null || _spanning)
            {
                throw new InvalidOperationException("쌓는 중인 칸이 없어요.");
            }
        }
    }
}
