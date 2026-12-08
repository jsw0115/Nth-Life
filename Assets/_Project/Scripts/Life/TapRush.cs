using System;

namespace NthLife.Life
{
    /// <summary>
    /// 마감 야근의 탭 연타예요: 제한 시간 안에 목표 횟수만큼 누르면 성공이에요
    /// (<see cref="WorkRules.RushSeconds"/>초 안에 <see cref="WorkRules.RushGoal"/>번, 구현계획_직장말풍선 Task 4).
    /// 계산만 해요. 시간은 화면이 <see cref="Tick"/>으로 흘려 줘요.
    /// </summary>
    public sealed class TapRush
    {
        /// <summary>목표 횟수와 제한 시간으로 시작해요.</summary>
        public TapRush()
        {
            Left = WorkRules.RushSeconds;
        }

        /// <summary>지금까지 누른 횟수.</summary>
        public int Taps { get; private set; }

        /// <summary>남은 시간(초). 끝나면 성공해도 그대로 남고, 시간이 다 되면 0이에요.</summary>
        public float Left { get; private set; }

        /// <summary>성공했는지.</summary>
        public bool Succeeded { get; private set; }

        /// <summary>끝났는지 (성공했거나 시간이 다 됐어요).</summary>
        public bool Done => Succeeded || Left <= 0f;

        /// <summary>한 번 눌러요. 끝난 뒤에는 아무 일도 없어요.</summary>
        public void Tap()
        {
            if (Done)
            {
                return;
            }

            Taps++;
            Succeeded = Taps >= WorkRules.RushGoal;
        }

        /// <summary>시간을 흘려요. 끝난 뒤에는 아무 일도 없어요.</summary>
        public void Tick(float seconds)
        {
            if (Done)
            {
                return;
            }

            Left = Math.Max(0f, Left - seconds);
        }
    }
}
