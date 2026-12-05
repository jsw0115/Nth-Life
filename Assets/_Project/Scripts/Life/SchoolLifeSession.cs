using System;
using System.Collections.Generic;
using NthLife.Core;
using NthLife.DataModels;
using NthLife.Gauges;

namespace NthLife.Life
{
    /// <summary>
    /// 한 판(초1~중3 27칸 + 고교 입시)을 진행해요. 처리 순서는 게임 흐름 4-2와 같아요.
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
        private readonly List<SlotRecord> _history = new List<SlotRecord>();
        private GaugeSystem _gaugeSystem;
        private SlotStart _current;
        private bool _hospitalPending;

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

        /// <summary>진학한 학교 id (고교 입시 전에는 null).</summary>
        public string EnrolledSchoolId { get; private set; }

        /// <summary>칸 기록.</summary>
        public IReadOnlyList<SlotRecord> History => _history;

        /// <summary>그해 3칸이 끝났는지.</summary>
        public bool IsYearComplete => SlotsDone > 0 && SlotsDone % _rules.slots_per_year == 0;

        /// <summary>27칸이 모두 끝났는지.</summary>
        public bool IsSchoolLifeComplete => SlotsDone >= _rules.years * _rules.slots_per_year;

        /// <summary>지금 칸의 학교 단계: elementary, middle.</summary>
        public string Stage => SlotsDone < _rules.elementary_years * _rules.slots_per_year ? "elementary" : "middle";

        /// <summary>성별 "male", "female". 주지 않았으면 null.</summary>
        public string Gender { get; private set; }

        /// <summary>
        /// 시작값으로 초기화해요 (게임 흐름 4-1 시작).
        /// </summary>
        public void Start(int wealthTier, string gender = null)
        {
            WealthTier = wealthTier;
            Gender = gender;
            Gauges = new GaugeSet(_rules.start_ability, _rules.start_survival);
            Tendency = new Tendency();
            _gaugeSystem = new GaugeSystem(_rules.zero_limit);
            Money = _rules.start_money;
            SlotsDone = 0;
            IsEarlyEnded = false;
            EnrolledSchoolId = null;
            _hospitalPending = false;
            _current = null;
            _history.Clear();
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
            Money -= choice.cost.money;
            _effects.Apply(Gauges, choice.effects, Tendency);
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

        /// <summary>
        /// 고교 입시에서 갈 수 있는 학교예요.
        /// </summary>
        public List<SchoolData> GetEligibleSchools()
        {
            return _schoolSystem.Eligible(Gauges);
        }

        /// <summary>
        /// 학교에 진학해요. 갈 수 없는 학교면 예외를 던져요.
        /// </summary>
        public void Enroll(string schoolId)
        {
            if (!IsSchoolLifeComplete || IsEarlyEnded)
            {
                throw new InvalidOperationException("고교 입시 때가 아니에요.");
            }

            SchoolData school = GetEligibleSchools().Find(candidate => candidate.id == schoolId);
            EnrolledSchoolId = school?.id ?? throw new ArgumentException("갈 수 없는 학교예요.", nameof(schoolId));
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
