using System;
using NthLife.DataModels;

namespace NthLife.Life
{
    /// <summary>칸의 종류.</summary>
    public enum SlotKind
    {
        Choice,
        Place,
        Hospital,
    }

    /// <summary>
    /// 마을 방치 진행이에요 (마을 방치 화면 설계 4장). 해마다 한 칸은 직접 고르고, 나머지 칸은 있는 장소가 정해요.
    /// </summary>
    public sealed class TownLoop
    {
        /// <summary>장소 칸의 길이(초).</summary>
        public const float SlotSeconds = 15f; // 결정 313 (처음 8초)

        /// <summary>한 번에 흐르는 최대 시간. 앱이 뒤에 있다 돌아온 긴 프레임이 칸을 건너뛰지 않게 해요.</summary>
        public const float MaxStep = 0.25f;

        private readonly SchoolLifeSession _session;
        private readonly PrototypeRulesData _rules;
        private int _choiceYear = -1;

        /// <summary>세션과 규칙을 받아 만들어요. 새 인생마다 새로 만들어요.</summary>
        public TownLoop(SchoolLifeSession session, PrototypeRulesData rules)
        {
            _session = session;
            _rules = rules;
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

        /// <summary>이번 장소 칸에 적용할 선택지. 강제 휴식이거나 아직이면 null.</summary>
        public ChoiceData Pick { get; private set; }

        /// <summary>장소 칸에서 흐른 시간(초).</summary>
        public float Elapsed { get; private set; }

        /// <summary>다음 장소 칸에 갈 장소 (결정 308). 진행 중인 칸은 바꾸지 못하고 예약만 받아요. 없으면 null.</summary>
        public Place? Queued { get; private set; }

        /// <summary>
        /// 진행 중인 장소 칸이 있어서 장소를 바로 바꿀 수 없는지. 멈춘 칸은 시간이 가지 않아 바꿀 수 있어요.
        /// </summary>
        public bool SlotLocked => InPlaceSlot && !Paused;

        /// <summary>지금 하루 시계의 시각 (분, 0시부터). 장소 칸은 도착한 뒤부터 흘러요.</summary>
        public int ClockMinutes
        {
            get
            {
                int perYear = _rules.slots_per_year;
                if (Slot == null && _session.IsYearComplete)
                {
                    return GameClock.Awake(perYear, 0f, perYear);
                }

                float progress = InPlaceSlot && Arrived ? Elapsed / SlotSeconds : 0f;
                return GameClock.Awake(_session.SlotsDone % perYear, progress, perYear);
            }
        }

        /// <summary>이번 장소 칸이 강제 휴식인지 (경고 상태로 집).</summary>
        public bool Resting => InPlaceSlot && Place == Place.Home && Slot.ForcedRestAvailable;

        private bool InPlaceSlot => Slot != null && Kind == SlotKind.Place;

        /// <summary>다음 칸을 시작하고 종류를 돌려줘요.</summary>
        public SlotKind Begin()
        {
            Slot = _session.BeginSlot();
            Kind = KindOf(Slot);
            Elapsed = 0f;
            Pick = null;
            ApplyQueued();
            Paused = Kind == SlotKind.Place && Place != Place.Home && Slot.ForcedRestAvailable;
            Draw();
            return Kind;
        }

        /// <summary>
        /// 사용자가 장소를 눌렀어요. 돈이 모자라 할 수 있는 일이 없는 곳은 false예요(결정 310). 장소 칸이 진행 중이면 그 칸은 그대로 두고
        /// 다음 칸으로 예약해요(같은 장소를 다시 누르면 예약을 지워요). 그 밖에는 바로 옮기고 멈춤을 풀어요.
        /// </summary>
        public bool Tap(Place place)
        {
            if (!CanDo(place))
            {
                return false;
            }

            if (SlotLocked)
            {
                Queued = place == Place || place == Queued ? (Place?)null : place;
                return true;
            }

            Paused = false;
            if (place != Place)
            {
                MoveTo(place);
            }

            return true;
        }

        /// <summary>
        /// 지금 누르면 갈 칸에서 그 장소를 할 수 있는지: 돈이 되고, 방학이 아니면 학교도 열려 있어요 (결정 310·312).
        /// </summary>
        public bool CanDo(Place place)
        {
            return _session.CanDoAt(place) && !SchoolClosed(place, TargetSlot());
        }

        /// <summary>그 장소가 방학이라 쉬는지.</summary>
        public bool IsClosed(Place place) => SchoolClosed(place, TargetSlot());

        // 지금 장소를 누르면 적용되는 칸 번호: 진행 중인 칸이 잠겨 있으면 다음 칸, 아니면 지금(칸 사이는 다음) 칸이에요.
        private int TargetSlot() => SlotLocked ? _session.SlotsDone + 1 : _session.SlotsDone;

        private bool SchoolClosed(Place place, int slot) => place == Place.School && _session.IsVacation(slot);

        /// <summary>장소에 도착했어요.</summary>
        public void Arrive()
        {
            Arrived = true;
            Draw();
        }

        /// <summary>시간을 흘려요. 장소 칸이 끝나 적용했으면 true.</summary>
        public bool Tick(float seconds)
        {
            if (!InPlaceSlot || !Arrived || Paused)
            {
                return false;
            }

            Elapsed += Math.Min(seconds, MaxStep);
            if (Elapsed < SlotSeconds)
            {
                return false;
            }

            Complete();
            return true;
        }

        /// <summary>선택 칸이나 입원 칸을 세션에 적용한 뒤 불러요. destination으로 걸어가요.</summary>
        public void Finish(Place destination)
        {
            Slot = null;
            if (SchoolClosed(destination, _session.SlotsDone))
            {
                destination = Place.Home;
            }

            if (destination != Place)
            {
                MoveTo(destination);
            }
        }

        /// <summary>취침 시간이에요. 집으로 가요. 예약은 지워요.</summary>
        public void GoToBed()
        {
            Queued = null;
            if (Place != Place.Home)
            {
                MoveTo(Place.Home);
            }
        }

        // 새 칸이 장소 칸이면 예약한 장소로 가요. 선택·입원 칸이면 예약은 사라져요 (그 칸의 결과가 갈 곳을 정해요).
        private void ApplyQueued()
        {
            Place? next = Queued;
            Queued = null;
            if (Kind == SlotKind.Place && next.HasValue && next.Value != Place)
            {
                MoveTo(next.Value);
            }
        }

        private void MoveTo(Place place)
        {
            Place = place;
            Arrived = false;
            Pick = null;
            Elapsed = 0f;
        }

        private void Draw()
        {
            if (InPlaceSlot && Arrived && Pick == null && !Resting)
            {
                Pick = _session.PickForPlace(Place);
            }
        }

        private void Complete()
        {
            if (Resting)
            {
                _session.ChooseForcedRest();
            }
            else
            {
                _session.ChooseAtPlace(Place, Pick);
            }

            Slot = null;
            Pick = null;
        }

        // 그해의 첫 칸(입원이면 다음 칸)이 선택 칸이에요.
        private SlotKind KindOf(SlotStart slot)
        {
            if (slot.IsHospital)
            {
                return SlotKind.Hospital;
            }

            int year = _session.SlotsDone / _rules.slots_per_year;
            if (year == _choiceYear)
            {
                return SlotKind.Place;
            }

            _choiceYear = year;
            return SlotKind.Choice;
        }
    }
}
