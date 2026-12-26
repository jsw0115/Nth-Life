using System;
using System.Collections.Generic;
using NthLife.Core;
using NthLife.DataModels;

namespace NthLife.Life
{
    /// <summary>칸의 종류.</summary>
    public enum SlotKind
    {
        Choice,
        Place,
        Hospital,

        /// <summary>육아 칸: 보기 없이 집에서 흘러요 (결정 472).</summary>
        Parenting,
    }

    /// <summary>
    /// 마을 방치 진행이에요 (마을 방치 화면 설계 4장). 해마다 한 칸은 직접 고르고, 나머지 칸은 있는 장소가 정해요.
    /// </summary>
    public sealed class TownLoop
    {
        /// <summary>
        /// 한 번에 흐르는 최대 시간(배속 전). 앱이 뒤에 있다 돌아온 긴 프레임이 칸을 건너뛰지 않게 해요.
        /// 배속을 곱한 뒤 여러 날이 넘어가면 하루씩 차례로 처리해요.
        /// </summary>
        public const float MaxStep = 0.25f;

        private readonly SchoolLifeSession _session;
        private readonly PrototypeRulesData _rules;
        private int _choiceYear = -1;
        private int _pickedForSlot = -1; // 칸 사이에 장소를 눌러 바로 고른 칸의 번호 (예약과 같이 "고른 것"으로 쳐요)
        private const int PlanCount = 3;
        private bool _accruing;
        private float _speed = 1f;
        private readonly BubbleDirector _bubbles = new BubbleDirector();
        private readonly IRandom _random;

        /// <summary>세션과 규칙을 받아 만들어요. 새 인생마다 새로 만들어요. 난수가 없으면 말풍선이 뜨지 않아요.</summary>
        public TownLoop(SchoolLifeSession session, PrototypeRulesData rules)
            : this(session, rules, null)
        {
        }

        /// <summary>말풍선을 굴릴 난수까지 받아 만들어요 (하루 흐름 구현 계획 R5).</summary>
        public TownLoop(SchoolLifeSession session, PrototypeRulesData rules, IRandom random)
        {
            _session = session;
            _rules = rules;
            _random = random;
        }

        /// <summary>직장 사건 말풍선에 가려진 동안이에요. 그동안 능력치 말풍선의 시간은 멈춰요 (결정 580).</summary>
        public bool BubbleCovered { get; set; }

        /// <summary>
        /// 지금 수업·근무 중에 떠 있는 말풍선. 없으면 null. 누르면 <see cref="ClaimBubble"/>을 불러요.
        /// 수명은 배속과 상관없이 실제 시간으로 줄어요.
        /// </summary>
        public Bubble Bubble => _bubbles.Active;

        /// <summary>다음 말풍선이 뜰 수 있기까지 남은 쉬는 시간(초, 실제 시간). 멈춘 동안은 줄지 않아요.</summary>
        public float BubbleCooldown => _bubbles.CooldownLeft;

        /// <summary>
        /// 말풍선을 눌렀어요. 떠 있으면 그 능력치가 1 오르고 true, 없으면 false예요. 칸 기록은 남지 않아요.
        /// </summary>
        public bool ClaimBubble()
        {
            Bubble bubble = _bubbles.Active;
            if (bubble == null || !_bubbles.Claim())
            {
                return false;
            }

            _session.ClaimBubble(bubble.Gauge);
            return true;
        }

        /// <summary>지금 있거나 가고 있는 장소.</summary>
        public Place Place { get; private set; } = Place.Home;

        /// <summary>진행 중인 칸. 칸 사이에는 null.</summary>
        public SlotStart Slot { get; private set; }

        /// <summary>진행 중인 칸의 종류.</summary>
        public SlotKind Kind { get; private set; }

        /// <summary>장소에 도착했는지.</summary>
        public bool Arrived { get; private set; }

        /// <summary>위험해서 시간이 멈췄는지.</summary>
        public bool Paused { get; private set; }

        /// <summary>
        /// 월급날 대출 카드(또는 빚 종료)를 기다리는 동안 참이에요: 날이 지나지 않아요 (결정 536). 저장하지 않아요: 멈춘 동안은
        /// 판을 저장하지 않아서 다시 켜면 같은 월급날에 다시 멈춰요.
        /// </summary>
        public bool Held { get; set; }

        /// <summary>이번 장소 칸에 적용할 선택지. 강제 휴식이거나 아직이면 null.</summary>
        public ChoiceData Pick { get; private set; }

        /// <summary>칸에서 흐른 시간(초, 배속을 곱한 값).</summary>
        public float Elapsed { get; private set; }

        /// <summary>칸 안의 오늘 (0부터). 지나간 날 수와 같아요.</summary>
        public int DayIndex { get; private set; }

        /// <summary>지금(칸 사이면 다음) 칸의 날수 (GameCalendar.DaysIn).</summary>
        public int DaysInSlot => GameCalendar.DaysIn(SlotInYear);

        /// <summary>지금 칸이 지나가는 데 걸리는 시간(초, 배속 1).</summary>
        public float SlotLength => GameCalendar.SlotSeconds(SlotInYear);

        /// <summary>오늘 날짜 "3월 1일" 모양.</summary>
        public string DateText => GameCalendar.Text(SlotInYear, Math.Min(DayIndex, DaysInSlot - 1));

        /// <summary>
        /// 하루가 지날 때마다 그날 번호(칸 안 0부터)로 불려요. 날마다 쌓기를 한 뒤예요. 밤에도 불려서 날짜대로 오는
        /// 월급·이자는 밤에도 들어와요 (결정 391).
        /// </summary>
        public event Action<int> DayPassed;

        /// <summary>
        /// 자는지: 칸의 오늘이 달의 마지막 7일(밤)이에요 (결정 388·392). 밤에는 효과를 쌓지 않고 말풍선도 없어요.
        /// 칸이 끝나도 다음 칸을 시작할 때(Begin)까지 그대로이고, 그때 깨요. 장소·도착·날 번호는 바꾸지 않아요 (달력 개편 C3).
        /// </summary>
        public bool Asleep { get; private set; }

        /// <summary>잠들거나(true) 깰 때(false) 불려요.</summary>
        public event Action<bool> SleepChanged;

        /// <summary>
        /// 시계(분, 0~1439). 한 달이 하루 한 바퀴예요 (결정 389). 오늘 지난 비율(Elapsed)까지 넣어요. 자는 채로 넘어온
        /// 칸 사이는 앞 칸의 마지막 밤이고, 그 밖의 칸 사이는 07:00이에요.
        /// </summary>
        public int ClockMinutes => SleptOver ? GameCalendar.BedMinutes
            : Slot == null ? GameCalendar.WakeMinutes : ClockInSlot();

        /// <summary>칸이 끝나고 자는 중인 칸 사이인지: 날짜 줄은 앞 칸의 마지막 날을 보여 줘요 (게시판 64).</summary>
        public bool SleptOver => Slot == null && Asleep;

        /// <summary>
        /// 위험해 멈춘 칸은 생존 게이지가 모두 경고 기준 이상으로 돌아오면 저절로 풀려요 (게시판 54, 결정 453을 바꿔요).
        /// 화면과 꺼 둔 진행이 같이 써요. 방금 풀었으면 true예요.
        /// </summary>
        public bool ReleaseIfRecovered()
        {
            if (!Paused || _session.Gauges.LowestSurvival() < _rules.warning_threshold)
            {
                return false;
            }

            Paused = false;
            return true;
        }

        private int ClockInSlot()
        {
            int day = Math.Min(DayIndex, DaysInSlot - 1);
            float progress = Elapsed / GameCalendar.DaySeconds - day;
            return GameCalendar.ClockMinutes(GameCalendar.DayOfYear(SlotInYear, day), progress);
        }

        /// <summary>배속 (1·2·4, 기본 1). 0보다 커야 해요.</summary>
        public float Speed
        {
            get => _speed;
            set => _speed = value > 0f
                ? value
                : throw new ArgumentOutOfRangeException(nameof(value), value, "배속은 0보다 커요");
        }

        private int SlotInYear => _session.SlotsDone % _rules.slots_per_year;

        /// <summary>다음 장소 칸에 갈 장소 (결정 308). 진행 중인 칸은 바꾸지 못하고 예약만 받아요. 없으면 null.</summary>
        public Place? Queued { get; private set; }

        /// <summary>
        /// 진행 중인 장소 칸이 있어서 장소를 바로 바꿀 수 없는지. 멈춘 칸은 시간이 가지 않아 바꿀 수 있어요.
        /// </summary>
        public bool SlotLocked => Running && !Paused;

        /// <summary>이번 장소 칸이 강제 휴식인지 (경고 상태로 집).</summary>
        public bool Resting => InPlaceSlot && Place == Place.Home && Slot.ForcedRestAvailable;

        private bool InPlaceSlot => Slot != null && Kind == SlotKind.Place;

        // 날짜가 흐르는 칸: 장소 칸, 또는 고른 뒤 시작한 선택·강제 휴식·입원 칸.
        private bool Running => InPlaceSlot || (Slot != null && _accruing);

        /// <summary>다음 칸을 시작하고 종류를 돌려줘요.</summary>
        public SlotKind Begin()
        {
            Slot = _session.BeginSlot();
            Kind = KindOf(Slot);
            Elapsed = 0f;
            DayIndex = 0;
            _accruing = false;
            Pick = null;
            _bubbles.Clear();
            ApplyQueued();
            Paused = Kind == SlotKind.Place && Place != Place.Home && Slot.ForcedRestAvailable;
            if (Kind == SlotKind.Parenting)
            {
                _session.BeginParentingAccrual(); // 고를 것이 없어 곧바로 집에서 흘러요 (결정 472)
                RunAt(Place.Home);
            }

            Draw();
            SetAsleep(false); // 새 칸의 장소·멈춤·보기를 정한 뒤 깨요 (받는 쪽이 새 장소로 걸어가요)
            return Kind;
        }

        /// <summary>장소에서 고른 "다음에 할 일" 보기 id예요 (게시판 1). 없으면 빈 글자예요.</summary>
        public string Reserved { get; private set; } = string.Empty;

        /// <summary>
        /// 누른 장소에서 다음에 할 일 후보예요 (최대 3개, 칸마다 돌아가며). 고교·대학(자퇴한 해도)에서 그 장소로 갈 장소 칸이
        /// 있을 때만이고, 고를 것이 하나뿐이면 비어요. 무작위를 쓰지 않아요 (게시판 1).
        /// </summary>
        public List<ChoiceData> PlanOptions(Place place)
        {
            place = Places.InStage(place, _session.Stage);
            var options = new List<ChoiceData>();
            int slot = TargetSlot();
            if (!Plannable(place, slot))
            {
                return options;
            }

            List<ChoiceData> pool = _session.OptionsAt(place, slot);
            int count = pool.Count;
            for (int i = 0; count > 1 && i < Math.Min(PlanCount, count); i++)
            {
                // 칸 번호로만 돌리면 한 해 안 같은 자리의 칸은 늘 같은 셋이 나와서, 해마다 하나씩 밀어요.
                int turn = slot % _rules.slots_per_year - slot / _rules.slots_per_year;
                options.Add(pool[((turn + i) % count + count) % count]);
            }

            OfferPartTime(options, pool);
            return options;
        }

        // 자퇴생 알바는 늘 보이게 마지막 자리와 바꿔요 (결정 718). 알바는 자퇴한 판의 고교 단계 보기에만 있어요.
        private static void OfferPartTime(List<ChoiceData> options, List<ChoiceData> pool)
        {
            ChoiceData job = pool.Find(c => c.id == DropoutRules.PartTimeId);
            if (job != null && options.Count > 0 && !options.Contains(job))
            {
                options[options.Count - 1] = job;
            }
        }

        /// <summary>
        /// 다음에 할 일을 정해요. 아직 날이 흐르지 않은 장소 칸이면 바로 바꾸고, 아니면 다음 장소 칸에서 써요.
        /// </summary>
        public void Reserve(ChoiceData choice)
        {
            Reserved = choice.id;
            if (InPlaceSlot && !_accruing && Pick != null && !Resting)
            {
                Pick = TakeReserved() ?? Pick;
            }
        }

        // 학교 단계에서, 눌러 둔 장소로 갈 장소 칸일 때만 골라요. 해의 첫 칸은 카드로 골라요.
        private bool Plannable(Place place, int slot)
        {
            string stage = _session.TownStage;
            bool school = stage == "high" || stage == "university" || stage == "dropout";
            Place next = SlotLocked ? Queued ?? StayingPlace(slot) : Place;
            bool placeSlot = slot / _rules.slots_per_year == _choiceYear && (SlotLocked || Slot == null || InPlaceSlot);
            return school && placeSlot && place == next && CanDo(place);
        }

        // 예약한 보기가 지금 장소와 돈에 맞으면 돌려주고, 맞든 아니든 예약은 한 번만 써요.
        private ChoiceData TakeReserved()
        {
            if (Reserved.Length == 0)
            {
                return null;
            }

            ChoiceData choice = _session.OptionsAt(Place, _session.SlotsDone).Find(c => c.id == Reserved);
            Reserved = string.Empty;
            return choice;
        }

        /// <summary>
        /// 사용자가 장소를 눌렀어요. 할 수 없는 곳(돈이 모자람, 방학의 학교, 이 단계에 할 일이 없는 곳)은 false예요
        /// (결정 310·312, 취업 R8). 장소 칸이 진행 중이면 그 칸은 그대로 두고
        /// 다음 칸으로 예약해요(같은 장소를 다시 누르면 예약을 지워요. 대학 겨울 칸의 캠퍼스는 지금 캠퍼스에 있어도
        /// 예약이에요, 결정 405). 그 밖에는 바로 옮기고 멈춤을 풀어요.
        /// </summary>
        public bool Tap(Place place)
        {
            place = Places.InStage(place, _session.Stage);
            if (!CanDo(place))
            {
                return false;
            }

            Reserved = string.Empty; // 장소를 다시 정하면 할 일도 다시 골라요
            if (SlotLocked)
            {
                Queued = place == StayingPlace(TargetSlot()) || place == Queued ? (Place?)null : place;
                return true;
            }

            _pickedForSlot = _session.SlotsDone;
            Paused = false;
            if (place != Place)
            {
                MoveTo(place);
            }

            return true;
        }

        /// <summary>
        /// 지금 누르면 갈 칸에서 그 장소를 할 수 있는지: 돈이 되고, 학교가 쉬는 방학(여름, 고교의 겨울)이 아니면 학교도 열려
        /// 있어요 (결정 310·312·394).
        /// 취준에서는 학교 버튼이 회사(Work)라서 회사를 가리켜요 (취업 구현 계획 R5).
        /// </summary>
        public bool CanDo(Place place)
        {
            place = Places.InStage(place, _session.Stage);
            int slot = TargetSlot();
            return _session.CanDoAt(place, slot) && !Closed(place, slot);
        }

        /// <summary>그 장소 버튼을 누르면 적용되는 칸의 비용 범위예요 (게시판 20).</summary>
        public (int Min, int Max)? PriceAt(Place place) =>
            _session.PriceAt(Places.InStage(place, _session.Stage), TargetSlot());

        /// <summary>그 장소가 쉬는지: 방학의 학교, 또는 이 단계에 할 일이 없는 곳 (취준 놀이터).</summary>
        public bool IsClosed(Place place) => Closed(Places.InStage(place, _session.Stage), TargetSlot());

        /// <summary>이 단계에 그 장소에서 할 보기가 하나도 없어서 닫혔는지 (돈과 상관없이). 집은 늘 열려 있어요.</summary>
        public bool ClosedForStage(Place place)
        {
            place = Places.InStage(place, _session.Stage);
            return place != Place.Home && !_session.HasAnyAt(place, _session.Stage);
        }

        private bool Closed(Place place, int slot) => SchoolClosed(place, slot) || ClosedForStage(place);

        // 지금 장소를 누르면 적용되는 칸 번호: 진행 중인 칸이 잠겨 있으면 다음 칸, 아니면 지금(칸 사이는 다음) 칸이에요.
        private int TargetSlot() => SlotLocked ? _session.SlotsDone + 1 : _session.SlotsDone;

        /// <summary>
        /// 지금 장소를 누르면 적용되는 칸의 한 해 안 번호예요 (진행 중이면 다음 칸). 마을 버튼의 "유료"·"무료"를 그 칸
        /// 기준으로 보여 줘요 (대학 겨울 캠퍼스는 계절학기, 결정 405).
        /// </summary>
        public int TargetSlotInYear => TargetSlot() % _rules.slots_per_year;

        private bool SchoolClosed(Place place, int slot) => place == Place.School && _session.SchoolClosedIn(slot);

        // 예약 없이 그 칸을 시작하면 있게 될 곳: 지금 장소예요. 다만 대학 겨울 칸의 캠퍼스(계절학기)는 고른 때만 가서,
        // 2학기 캠퍼스에서 이어지면 집이에요 (결정 405).
        private Place StayingPlace(int slot)
        {
            bool seasonal = Places.SeasonalCampus(Place, _session.Stage, slot % _rules.slots_per_year);
            return seasonal ? Place.Home : Place;
        }

        /// <summary>장소에 도착했어요.</summary>
        public void Arrive()
        {
            Arrived = true;
            Draw();
        }

        /// <summary>
        /// 시간을 흘려요. min(seconds, MaxStep) × Speed만큼 흐르고, 넘어간 날을 하루씩 차례로 쌓아요.
        /// 칸의 마지막 날이 지나 칸을 끝냈으면 true.
        /// </summary>
        public bool Tick(float seconds)
        {
            if (!Running || !Arrived || Paused || Held)
            {
                return false;
            }

            float real = Math.Min(Math.Max(0f, seconds), MaxStep);
            if (!BubbleCovered || _bubbles.Active == null)
            {
                _bubbles.Tick(real);
            }

            Elapsed += real * Speed;
            return PassDays();
        }

        // 쌓인 시간만큼 날을 하루씩 지나요. 마지막 날이 지나 칸을 끝냈으면 true.
        private bool PassDays()
        {
            int days = DaysInSlot;
            while (!Held && DayIndex < days && Elapsed >= (DayIndex + 1) * GameCalendar.DaySeconds)
            {
                PassDay(days);
            }

            if (DayIndex < days)
            {
                return false;
            }

            Complete();
            return true;
        }

        /// <summary>
        /// 선택 칸에서 고른 보기로 날짜 흐름을 시작해요 (하루 흐름 구현 계획 R2). 그 보기를 하는 장소로 가요.
        /// 고를 수 없는 보기면 아무것도 바꾸지 않고 예외를 던져요.
        /// </summary>
        public void StartChosen(ChoiceData choice)
        {
            EnsureKind(SlotKind.Choice);
            _session.BeginAccrual(choice);
            RunAt(Places.Of(choice));
            Pick = choice;
        }

        /// <summary>선택 칸에서 강제 휴식을 골랐어요. 집에서 날짜가 흘러요.</summary>
        public void StartForcedRest()
        {
            EnsureKind(SlotKind.Choice);
            _session.BeginForcedRestAccrual();
            RunAt(Place.Home);
        }

        /// <summary>입원(번아웃이면 휴직)을 확인했어요. 집에서 날짜가 흘러요.</summary>
        public void StartHospital(bool burnout = false)
        {
            EnsureKind(SlotKind.Hospital);
            _session.BeginHospitalAccrual(burnout);
            RunAt(Place.Home);
        }

        private void EnsureKind(SlotKind kind)
        {
            if (Slot == null || Kind != kind || _accruing)
            {
                throw new InvalidOperationException("지금 칸에서는 시작할 수 없어요.");
            }
        }

        // 그 칸에 쉬는 곳이면(방학의 학교, 할 일이 없는 곳) 집으로 가요. 다른 곳이면 걸어가요(도착은 Arrive).
        private void RunAt(Place place)
        {
            Pick = null; // 입원·강제 휴식은 보기가 없어요. 고른 보기는 StartChosen이 곧바로 다시 넣어요.
            if (Closed(place, _session.SlotsDone))
            {
                place = Place.Home;
            }

            if (place != Place)
            {
                MoveTo(place);
            }

            _accruing = true;
        }

        // 하루를 지나요. 깨어 있는 날만 쌓고(결정 391), 칸 합계는 깨어 있는 날 수로 나눠 그대로예요. 다음 날이 밤이면
        // 잠들고(떠 있던 말풍선은 사라짐) 깨어 있는 날이면 말풍선을 굴려요.
        private void PassDay(int days)
        {
            if (!_accruing)
            {
                StartPlaceAccrual();
            }

            if (!NightOn(DayIndex))
            {
                _session.AccrueDay(GameCalendar.AwakeIndex(SlotInYear, DayIndex), GameCalendar.AwakeDaysIn(SlotInYear));
            }

            int passed = DayIndex;
            DayIndex++;
            if (DayIndex < days)
            {
                SetAsleep(NightOn(DayIndex));
            }

            RollBubble(days);
            DayPassed?.Invoke(passed);
        }

        private bool NightOn(int dayInSlot) => GameCalendar.IsNight(GameCalendar.DayOfYear(SlotInYear, dayInSlot));

        private void SetAsleep(bool asleep)
        {
            if (asleep == Asleep)
            {
                return;
            }

            Asleep = asleep;
            if (asleep)
            {
                _bubbles.Clear();
            }

            SleepChanged?.Invoke(asleep);
        }

        // 수업 중(학교가 쉬지 않는 칸의 학교)이나 근무 중(회사)인 깨어 있는 날에 말풍선을 굴려요. 칸의 마지막 날은 바로 끝나서
        // 굴리지 않아요.
        private void RollBubble(int days)
        {
            if (_random != null && DayIndex < days && !Asleep)
            {
                _bubbles.Roll(Place, _session.SchoolClosedIn(_session.SlotsDone), Pick, _random);
            }
        }

        // 장소 칸은 첫날이 지날 때 그 장소의 선택지(위험하면 강제 휴식)로 쌓기를 시작해요.
        private void StartPlaceAccrual()
        {
            if (Resting)
            {
                _session.BeginForcedRestAccrual();
            }
            else
            {
                _session.BeginAccrualAt(Place, Pick);
            }

            _accruing = true;
        }

        /// <summary>선택 칸이나 입원 칸을 세션에 적용한 뒤 불러요. destination으로 걸어가요.</summary>
        public void Finish(Place destination)
        {
            Slot = null;
            if (Closed(destination, _session.SlotsDone))
            {
                destination = Place.Home;
            }

            if (destination != Place)
            {
                MoveTo(destination);
            }
        }

        // 새 칸이 장소 칸이면 예약한 장소로 가요. 선택·입원 칸이면 예약은 사라져요 (그 칸의 결과가 갈 곳을 정해요).
        // 육아 칸은 집에서 흘러 갈 곳을 정하지 않아서 예약을 남겨 휴직 뒤 첫 장소 칸에서 써요.
        // 예약이 없으면 지금 장소에 있지만, 대학 겨울 칸의 캠퍼스는 칸 사이에 직접 누른 때만 남아요 (결정 405).
        // 장소 칸이 쉬는 곳이면 집으로 돌아가요: 방학인데 학교에 있거나 (결정 312. 칸이 이어져 흘러도 방학을 학교에서 지내지 않게),
        // 인턴을 마쳐 할 일이 없어진 회사에 있을 때예요 (취업 구현 계획 R5. 회사에서 날이 흐르는 칸은 인턴 칸뿐).
        private void ApplyQueued()
        {
            Place? next = Queued;
            Queued = Kind == SlotKind.Parenting ? next : null;
            if (Kind != SlotKind.Place)
            {
                Reserved = Kind == SlotKind.Parenting ? Reserved : string.Empty; // 카드 칸·입원 칸은 그 결과를 따라요
                return;
            }

            bool picked = _pickedForSlot == _session.SlotsDone;
            Place target = next ?? (picked ? Place : StayingPlace(_session.SlotsDone));
            if (Closed(target, _session.SlotsDone))
            {
                target = Place.Home;
            }

            if (target != Place)
            {
                MoveTo(target);
            }
        }

        private void MoveTo(Place place)
        {
            Place = place;
            Arrived = false;
            Pick = null;
            Elapsed = 0f;
            DayIndex = 0;
            _bubbles.Clear();
        }

        private void Draw()
        {
            if (InPlaceSlot && Arrived && Pick == null && !Resting)
            {
                Pick = TakeReserved() ?? _session.PickForPlace(Place);
            }
        }

        private void Complete()
        {
            _session.CompleteAccrual();
            _accruing = false;
            Slot = null;
            Pick = null;
            Elapsed = 0f;
            DayIndex = 0;
            _bubbles.Clear();
        }

        /// <summary>
        /// 마을 진행을 저장 칸에 담아요 (구현계획_저장 Task 2b, S7·S11). 칸 자체는 세션의 칸과 같은 객체라 있는지만
        /// 담고, 고른 보기는 id로 담아요. <c>Asleep</c>·배속·걷는 그림은 담지 않아요 (날짜에서 다시 만들거나 컨트롤러 몫).
        /// </summary>
        public TownSaveData ToSave()
        {
            return new TownSaveData
            {
                place = (int)Place,
                queued = Queued.HasValue ? (int)Queued.Value : -1,
                has_slot = Slot != null,
                kind = (int)Kind,
                arrived = Arrived,
                paused = Paused,
                pick_id = Pick != null ? Pick.id : string.Empty,
                elapsed = Elapsed,
                day_index = DayIndex,
                accruing = _accruing,
                choice_year = _choiceYear,
                picked_for_slot = _pickedForSlot,
                reserved_id = Reserved,
                bubble = _bubbles.ToSave(),
            };
        }

        /// <summary>
        /// 저장한 마을 진행으로 되살려요 (S14, 결정 383·405). 막 만든 마을에만, 세션이 <c>Restore</c>·<c>RestoreSlot</c>으로
        /// 되살아난 뒤에 불러요. <c>Begin</c>·<c>Draw</c>처럼 보기를 뽑거나 칸을 시작하지 않고 값만 넣어요. 칸은 세션의
        /// 지금 칸과 같은 객체를 받고, 보기는 id로 찾고(모르는 id는 KeyNotFoundException), <c>Asleep</c>은 날짜로 다시
        /// 계산해요(<c>SleepChanged</c>는 부르지 않아요, S11). 맞지 않는 값은 ArgumentException, 진행 중이면
        /// InvalidOperationException이에요 (S9).
        /// </summary>
        public void Restore(TownSaveData data)
        {
            if (data == null)
            {
                throw new ArgumentNullException(nameof(data));
            }

            if (!IsFresh)
            {
                throw new InvalidOperationException("진행 중인 마을에는 되살릴 수 없어요.");
            }

            CheckSave(data);
            ChoiceData pick = string.IsNullOrEmpty(data.pick_id) ? null : _session.FindChoice(data.pick_id);
            _bubbles.Restore(data.bubble);
            Apply(data, pick);
            Asleep = AsleepFromDate();
        }

        // 막 만든 마을인지 (아직 칸도 장소 이동도 말풍선도 없어요).
        private bool IsFresh => Slot == null && Pick == null && Queued == null && Place == Place.Home
            && Reserved.Length == 0
            && !_accruing && !Arrived && !Paused && Elapsed == 0f && DayIndex == 0
            && _choiceYear == -1 && _pickedForSlot == -1 && _bubbles.Active == null && _bubbles.CooldownLeft == 0f;

        private void CheckSave(TownSaveData data)
        {
            bool known = Enum.IsDefined(typeof(Place), data.place) && Enum.IsDefined(typeof(SlotKind), data.kind)
                && (data.queued == -1 || Enum.IsDefined(typeof(Place), data.queued))
                && data.bubble != null && data.choice_year >= -1 && data.picked_for_slot >= -1;
            if (!known)
            {
                throw new ArgumentException("마을 세이브의 장소·종류·번호가 맞지 않아요.", nameof(data));
            }

            if (data.has_slot != (_session.CurrentSlot != null) || (data.accruing && !_session.IsAccruing))
            {
                throw new ArgumentException("마을 세이브의 칸이 세션의 칸과 맞지 않아요.", nameof(data));
            }

            CheckClock(data);
        }

        // 칸 안이면 오늘이 칸 안의 날이고 시간은 오늘이 끝나기 전이에요(Tick이 넘어간 날을 곧바로 지나요). 칸 사이면 시간이 0이에요
        // (Complete·MoveTo가 비워요).
        private void CheckClock(TownSaveData data)
        {
            bool finite = data.elapsed >= 0f && !float.IsInfinity(data.elapsed);
            bool inSlot = data.has_slot && data.day_index >= 0 && data.day_index < DaysInSlot
                && data.elapsed < (data.day_index + 1) * GameCalendar.DaySeconds; // 지난 날 수에 맞는 시간이에요
            bool between = !data.has_slot && data.day_index == 0 && data.elapsed == 0f;
            if (!finite || !(inSlot || between))
            {
                throw new ArgumentException("마을 세이브의 시간이나 날 번호가 맞지 않아요.", nameof(data));
            }
        }

        private void Apply(TownSaveData data, ChoiceData pick)
        {
            Place = (Place)data.place;
            Queued = data.queued == -1 ? (Place?)null : (Place)data.queued;
            Slot = data.has_slot ? _session.CurrentSlot : null;
            Kind = (SlotKind)data.kind;
            Arrived = data.arrived;
            Paused = data.paused;
            Pick = pick;
            // 하루가 짧던 때(한 해 240초)의 저장은 오늘보다 앞이라 오늘의 시작으로 올려요 (결정 722).
            Elapsed = Math.Max(data.elapsed, data.day_index * GameCalendar.DaySeconds);
            DayIndex = data.day_index;
            _accruing = data.accruing;
            _choiceYear = data.choice_year;
            _pickedForSlot = data.picked_for_slot;
            Reserved = data.reserved_id ?? string.Empty;
        }

        // 자는지는 날짜로 다시 계산해요 (S11): 칸 안이면 오늘이 밤인지, 칸 사이면 방금 끝난 칸의 마지막 날이 밤인지
        // (칸은 모두 달 끝에서 끝나 칸 사이에는 다음 칸을 시작할 때까지 자고 있어요, 달력 개편 C3).
        private bool AsleepFromDate()
        {
            if (Slot != null)
            {
                return NightOn(DayIndex);
            }

            int done = _session.SlotsDone;
            if (done == 0)
            {
                return false;
            }

            int last = (done - 1) % _rules.slots_per_year;
            return GameCalendar.IsNight(GameCalendar.DayOfYear(last, GameCalendar.DaysIn(last) - 1));
        }

        // 그해의 첫 칸(입원이면 다음 칸)이 선택 칸이에요. 입원·육아 칸은 그 종류예요.
        private SlotKind KindOf(SlotStart slot)
        {
            if (slot.IsHospital)
            {
                return SlotKind.Hospital;
            }

            if (slot.IsParenting)
            {
                return SlotKind.Parenting;
            }

            if (_session.IsWorkPhase)
            {
                return SlotKind.Place;
            }

            int year = _session.SlotsDone / _rules.slots_per_year;
            bool firstOfYear = year != _choiceYear;
            _choiceYear = year;
            return firstOfYear ? SlotKind.Choice : SlotKind.Place;
        }
    }
}
