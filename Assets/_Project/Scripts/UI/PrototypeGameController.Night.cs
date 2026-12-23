using NthLife.Life;

namespace NthLife.UI
{
    /// <summary>
    /// 밤에 집으로 걸어가 자고, 아침에 칸의 장소로 돌아가요 (결정 388, 구현계획_달력개편 1-3, Task 6).
    /// 걷는 것은 화면만이라 칸의 장소·보기·날 번호는 그대로이고 날짜도 계속 흘러요 (C3). 칸이 바뀌는 때는 늘 아침이라
    /// 칸 사이(쉬는 3초)에는 집에서 자다가, 새 칸이 시작되면(Begin이 깨움) 새 칸의 장소로 걸어 나가요.
    /// 1배속에서 집에 닿기 전에 아침이 오면 순간 이동 없이 그 자리에서 돌아서 칸의 장소로 걸어가요.
    /// 2배속·4배속은 걷지 않아요: 밤이 되면 집에서 바로 자고, 아침이면 칸의 장소에 바로 있어요 (결정 404).
    /// 어느 쪽이든 칸에 도착을 알리지(_loop.Arrive) 않아요.
    /// </summary>
    public sealed partial class PrototypeGameController
    {
        // 밤이라 집으로 걷는 중이거나 집에서 자는 중이에요. 이때 지도가 도착해도 칸에 도착을 알리지 않아요.
        private bool _nightWalk;

        // 걷지 않고 바로 옮기는 배속인지 (2x·4x, 결정 404).
        private bool FastNight => _speed > 1;

        // 칸(TownLoop)이나 한 해 기간(SpanLoop)이 잠들거나 깰 때 불려요.
        private void OnSleepChanged(bool asleep)
        {
            if (_touring)
            {
                return;
            }

            if (asleep)
            {
                GoToBed();
            }
            else
            {
                WakeUp();
            }
        }

        // 말풍선을 거두고 집으로 가요. 1배속은 걸어가서 닿은 뒤에(OnNightArrived), 빠른 배속은 바로 집에서 자요.
        private void GoToBed()
        {
            _nightWalk = true;
            RollCry();
            _grade.Map.SetTapBubble(null);
            _grade.Map.Bubble(string.Empty);
            SettleForNight();
            if (FastNight)
            {
                _grade.Map.JumpHome();
                _grade.Map.SetSleeping(true);
                return;
            }

            _grade.Map.WalkHome();
        }

        // 이어 하기: 되살린 날이 밤이면 자러 가요. 되살릴 때는 SleepChanged가 불리지 않아서 직접 불러요 (구현계획_저장 S11).
        private void GoToBedIfNight()
        {
            bool asleep = _span != null ? _span.Asleep : _loop.Asleep;
            if (asleep)
            {
                GoToBed();
            }
        }

        // 밤에는 회사에서 나오고, 한 해 기간에는 그 밤의 장소(병역은 생활관)를 보여 줘요.
        private void SettleForNight()
        {
            if (_atOffice)
            {
                LeaveOffice();
            }

            _grade.Map.SetAction("idle");
            ShowSpanSceneIfAny();
        }

        // 일어나서 칸의 장소로 가요. 한 해 기간에는 갈 장소가 없어 집에 있어요. 입원 칸은 입원 안내 뒤에서 앞 칸의
        // 장소로 나가지 않게 그대로 둬요 (입원은 집에서 지내요).
        private void WakeUp()
        {
            _nightWalk = false;
            _crying = false;
            _grade.Map.SetSleeping(false);
            if (_span != null || _loop == null || _loop.Kind == SlotKind.Hospital)
            {
                ShowSpanSceneIfAny();
                return;
            }

            if (FastNight)
            {
                AppearAtSlotPlace();
                return;
            }

            _grade.Map.SetAction("idle");
            _grade.Map.WalkTo(_loop.Place);
        }

        private void ShowSpanSceneIfAny()
        {
            if (_span != null)
            {
                ShowSpanScene();
            }
        }

        // 빠른 배속의 아침: 칸의 장소에 바로 있어요. 이미 도착한 칸이면 하던 일을 그대로 보여요. 장소가 막 바뀐 새 칸은
        // BeginPlaceSlot이 그 자리에서 도착을 받아요(보기는 그때 뽑음).
        private void AppearAtSlotPlace()
        {
            _grade.Map.JumpTo(_loop.Place);
            if (_loop.Arrived)
            {
                ShowActivity();
            }
        }

        // 지도가 도착했을 때 밤이면 true예요. 집에 닿았으면 자요. 칸에는 도착을 알리지 않아요 (칸은 이미 도착해 있음).
        private bool OnNightArrived()
        {
            if (!_nightWalk || _touring)
            {
                return false;
            }

            _grade.Map.SetSleeping(true);
            return true;
        }

        // 새 칸을 시작해요. 새 칸은 늘 아침이라 Begin이 깨워요. 앞 칸 마지막 밤 주에 날짜가 된 직장 사건은 깬 지금
        // 바로 줄에 세워 첫 아침에 떠요 (리뷰 Minor 4).
        private SlotKind BeginSlotAtDawn()
        {
            SlotKind kind = _loop.Begin();
            WakeIfStillAsleep();
            PassWorkEventsAtDawn();
            return kind;
        }

        // 새 칸을 시작했는데 아직 자고 있으면(한 해 기간이 밤에 끝나 칸이 깨움을 알리지 않은 때) 깨워요.
        private void WakeIfStillAsleep()
        {
            if (_nightWalk)
            {
                WakeUp();
            }
        }

        // 밤에 장소를 눌러 칸 사이에 장소가 바로 바뀌었으면, 걸어가지 않고 자면서 다음 칸 장소로 표시해요.
        private bool KeepSleepingOnTap()
        {
            if (!_nightWalk || _touring)
            {
                return false;
            }

            _grade.Map.SetNext(_loop.Place);
            return true;
        }

        // 지금 칸이 밤이에요 (안내 줄·직장 사건). 칸 사이(아침 07:00)와 한 해 기간은 아니에요.
        private bool NightInSlot => _span == null && _loop.Slot != null && _loop.Asleep;

        // 새 인생·구경을 시작할 때 밤 상태를 지워요. 지도는 Teleport가 깨워요.
        private void ClearNight()
        {
            _nightWalk = false;
        }
    }
}
