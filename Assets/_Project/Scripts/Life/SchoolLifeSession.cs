using System;
using System.Collections.Generic;
using NthLife.Core;
using NthLife.DataModels;
using NthLife.Gauges;

namespace NthLife.Life
{
    /// <summary>
    /// 한 판(고1~고3 9칸)을 진행해요 (결정 314). 처리 순서는 게임 흐름 4-2와 같아요.
    /// 화면은 값을 읽기만 하고, 값을 바꾸는 것은 공개 메서드만 해요 (기술 설계 4-3).
    /// </summary>
    public sealed class SchoolLifeSession
    {
        private const string ForcedRestLabel = "강제 휴식";
        private const string HospitalLabel = "입원";

        private readonly PrototypeRulesData _rules;
        private readonly ChoiceSystem _choiceSystem;
        private readonly SchoolSystem _schoolSystem;
        private readonly EffectApplier _effects;
        private readonly SchoolGrowth _growth = new SchoolGrowth();
        private readonly List<SlotRecord> _history = new List<SlotRecord>();
        private GaugeSystem _gaugeSystem;
        private SlotStart _current;
        private bool _hospitalPending;
        private int _retakeYears;

        /// <summary>
        /// 데이터와 무작위 수를 받아 만들어요.
        /// </summary>
        public SchoolLifeSession(ChoiceTable choices, SchoolTable schools, PrototypeRulesData rules, IRandom random)
        {
            _rules = rules;
            _choiceSystem = new ChoiceSystem(choices, rules, random);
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
        public int Money { get; private set; }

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

        /// <summary>그해 3칸이 끝났는지.</summary>
        public bool IsYearComplete => SlotsDone > 0 && SlotsDone % _rules.slots_per_year == 0;

        /// <summary>고교 3년(9칸)과 재수 해가 모두 끝났는지.</summary>
        public bool IsSchoolLifeComplete => SlotsDone >= (_rules.years + _retakeYears) * _rules.slots_per_year;

        /// <summary>더한 재수 해의 수 (수능·대학 입학 설계 4-5).</summary>
        public int RetakeYears => _retakeYears;

        /// <summary>지금 칸이 재수 해에 속하는지. 재수 해에는 학교 상승률이 붙지 않아요.</summary>
        public bool IsRetakeYear => _retakeYears > 0 && SlotsDone >= _rules.years * _rules.slots_per_year;

        /// <summary>지금 칸의 학교 단계. 고교만 남아서 늘 "high"예요 (결정 314).</summary>
        public string Stage => "high";

        /// <summary>성별 "male", "female". 주지 않았으면 null.</summary>
        public string Gender { get; private set; }

        /// <summary>
        /// 학교를 골라 시작값으로 초기화해요 (게임 흐름 4-1 시작, 결정 314·316). 학교는 조건 없이 고르고
        /// 입학금은 시작 돈에서 내요. 알 수 없는 학교이거나 입학금이 모자라면 아무것도 바꾸지 않고 예외를 던져요.
        /// </summary>
        public void Start(int wealthTier, string gender, string schoolId)
        {
            SchoolData school = _schoolSystem.Find(schoolId)
                ?? throw new ArgumentException("알 수 없는 학교예요.", nameof(schoolId));
            if (!SchoolSystem.CanAfford(_rules, school, wealthTier))
            {
                throw new ArgumentException("입학금이 모자라 갈 수 없는 학교예요.", nameof(schoolId));
            }

            WealthTier = wealthTier;
            Gender = gender;
            Gauges = new GaugeSet(_rules.start_ability, _rules.start_survival);
            _growth.Reset(school);
            Tendency = new Tendency();
            _gaugeSystem = new GaugeSystem(_rules.zero_limit);
            Money = SchoolSystem.StartMoney(_rules, wealthTier) - school.tuition;
            SlotsDone = 0;
            IsEarlyEnded = false;
            EnrolledSchoolId = school.id;
            _hospitalPending = false;
            _retakeYears = 0;
            _current = null;
            _history.Clear();
        }

        /// <summary>
        /// 재수 한 해(칸 3개)를 더해요. 판이 끝난 뒤에만 부를 수 있고, 조기 종료한 판에서는 못 해요 (결정 126).
        /// </summary>
        public void AddRetakeYear()
        {
            if (!IsSchoolLifeComplete || IsEarlyEnded)
            {
                throw new InvalidOperationException("재수는 고교 생활을 끝낸 판에서만 할 수 있어요.");
            }

            _retakeYears++;
        }

        /// <summary>
        /// SCR-02에서 [선택하기]를 누를 때 불러요. 용돈·자연 감소를 적용하고 입원 칸인지와 보기를 돌려줘요.
        /// </summary>
        public SlotStart BeginSlot()
        {
            EnsurePlayable();
            Money += _rules.allowance_per_slot[WealthTier];
            foreach (GaugeType type in GaugeTypes.Survival)
            {
                Gauges.Add(type, -_rules.decay_per_slot.Get(type));
            }

            _current = _hospitalPending ? new SlotStart { IsHospital = true } : DrawSlot();
            return _current;
        }

        /// <summary>
        /// 고른 보기를 적용해요 (게임 흐름 4-2 7번).
        /// </summary>
        public void Choose(ChoiceData choice)
        {
            EnsureChoosing();
            if (!_current.Affordable.Contains(choice))
            {
                throw new ArgumentException("고를 수 없는 보기예요.", nameof(choice));
            }

            ApplyChoice(choice);
        }

        /// <summary>
        /// 이번 칸에 그 장소에서 할 선택지를 뽑아요. 값은 바꾸지 않아요.
        /// </summary>
        public ChoiceData PickForPlace(Place place)
        {
            EnsureChoosing();
            return _choiceSystem.PickForPlace(place, Stage, Money);
        }

        /// <summary>
        /// 한 해의 몇 번째 칸이 여름방학인지 (0부터, 칸 이름표 UiText와 같은 번호). 결정 312.
        /// shortcut: 코드 상수예요. 규칙 파일로 옮기려면 prototype_rules.json과 convert_prototype.py도 고쳐요.
        /// </summary>
        public const int VacationSlotInYear = 1;

        /// <summary>그 칸(0부터 센 번호)이 여름방학인지. 방학에는 학교가 쉬어요 (결정 312).</summary>
        public bool IsVacation(int slotIndex) => slotIndex % _rules.slots_per_year == VacationSlotInYear;

        /// <summary>그 장소에서 지금 가진 돈으로 할 수 있는 일이 있는지 (결정 310).</summary>
        public bool CanDoAt(Place place) => _choiceSystem.CanDoAt(place, Stage, Money);

        /// <summary>
        /// 장소에서 뽑은 선택지를 고른 것과 똑같이 적용해요 (마을 방치 화면 설계 4장).
        /// </summary>
        public void ChooseAtPlace(Place place, ChoiceData pick)
        {
            EnsureChoosing();
            bool here = pick != null && (pick.id == Places.FallbackId || Places.Of(pick) == place);
            if (!here || pick.cost.money > Money)
            {
                throw new ArgumentException("이 장소에서 할 수 없는 보기예요.", nameof(pick));
            }

            ApplyChoice(pick);
        }

        private void ApplyChoice(ChoiceData choice)
        {
            Money += choice.earn_money - choice.cost.money;
            int[] before = SchoolGrowth.Snapshot(Gauges);
            _effects.Apply(Gauges, choice.effects, Tendency);
            if (!IsRetakeYear)
            {
                _growth.Apply(Gauges, before, SlotsDone / _rules.slots_per_year);
            }

            if (Stage == _rules.tendency_stage)
            {
                Tendency.Move(choice.tendency);
            }

            if (choice.category == _rules.talent_category)
            {
                Tendency.AddTalent();
            }

            FinishSlot(choice.title);
        }

        /// <summary>
        /// 강제 휴식을 적용해요. 돈·성향·재능은 그대로예요.
        /// </summary>
        public void ChooseForcedRest()
        {
            EnsureChoosing();
            if (!_current.ForcedRestAvailable)
            {
                throw new InvalidOperationException("강제 휴식이 나오지 않은 칸이에요.");
            }

            _effects.Apply(Gauges, _rules.forced_rest, Tendency);
            FinishSlot(ForcedRestLabel);
        }

        /// <summary>
        /// 입원 회복량을 적용해요 (POP-01 확인).
        /// </summary>
        public void ConfirmHospital()
        {
            if (_current == null || !_current.IsHospital)
            {
                throw new InvalidOperationException("입원 칸이 아니에요.");
            }

            _hospitalPending = false;
            _effects.Apply(Gauges, _rules.hospital, Tendency);
            FinishSlot(HospitalLabel);
        }

        private SlotStart DrawSlot()
        {
            List<ChoiceData> options = _choiceSystem.DrawOptions(Stage);
            return new SlotStart
            {
                Options = options,
                Affordable = _choiceSystem.Affordable(options, Money),
                ForcedRestAvailable = _choiceSystem.NeedsForcedRest(Gauges),
            };
        }

        private void FinishSlot(string label)
        {
            Gauges.Clamp(_rules.gauge_min, _rules.gauge_max);
            ZeroResult zero = _gaugeSystem.CheckZeros(Gauges);
            IsEarlyEnded = zero == ZeroResult.EarlyEnd;
            _hospitalPending = zero == ZeroResult.Hospital;
            _history.Add(new SlotRecord { SlotIndex = SlotsDone, Label = label });
            SlotsDone++;
            _current = null;
        }

        private void EnsurePlayable()
        {
            if (IsEarlyEnded || IsSchoolLifeComplete || _current != null)
            {
                throw new InvalidOperationException("지금은 새 칸을 시작할 수 없어요.");
            }
        }

        private void EnsureChoosing()
        {
            if (_current == null || _current.IsHospital)
            {
                throw new InvalidOperationException("보기를 고를 칸이 아니에요.");
            }
        }
    }
}
