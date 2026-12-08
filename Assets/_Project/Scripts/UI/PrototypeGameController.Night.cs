using NthLife.Life;

namespace NthLife.UI
{
    /// <summary>
    /// 밤에 집으로 걸어가 자고, 아침에 칸의 장소로 돌아가요 (결정 388, 구현계획_달력개편 1-3, Task 6).
    /// 걷는 것은 화면만이라 칸의 장소·보기·날 번호는 그대로이고 날짜도 계속 흘러요 (C3). 칸이 바뀌는 때는 늘 아침이라
    /// 칸 사이(쉬는 3초)에는 집에서 자다가, 새 칸이 시작되면(Begin이 깨움) 새 칸의 장소로 걸어 나가요.
    /// 집에 닿기 전에 아침이 오면(4배속 밤은 약 1.2초) 순간 이동 없이 그 자리에서 돌아서 칸의 장소로 걸어가요.
    /// </summary>
    public sealed partial class PrototypeGameController
    {
        // 밤이라 집으로 걷는 중이거나 집에서 자는 중이에요. 이때 지도가 도착해도 칸에 도착을 알리지 않아요.
        private bool _nightWalk;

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

        // 말풍선을 거두고 집으로 걸어가요. 누운 자세와 "쿨쿨"은 집에 닿은 뒤예요 (OnNightArrived).
        private void GoToBed()
        {
            _nightWalk = true;
            _grade.Map.SetTapBubble(null);
            _grade.Map.Bubble(string.Empty);
            _grade.Map.SetAction("idle");
            _grade.Map.WalkHome();
        }

        // 일어나서 칸의 장소로 걸어가요. 한 해 기간에는 갈 장소가 없어 집에 있어요.
        private void WakeUp()
        {
            _nightWalk = false;
            _grade.Map.SetSleeping(false);
            if (_span != null || _loop == null)
            {
                return;
            }

            _grade.Map.SetAction("idle");
            _grade.Map.WalkTo(_loop.Place);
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
