using System;

namespace NthLife.Idle
{
    /// <summary>
    /// 1년 진행 게이지예요. 다 차는 데 정한 시간이 걸리고, 다 차면 "다음 해로"가 열려요 (명세서 5-2, 기획서 4-1).
    /// </summary>
    public sealed class AgeClock
    {
        private readonly long _yearMillis;

        /// <summary>한 해가 차는 시간(밀리초)을 받아 만들어요.</summary>
        public AgeClock(long yearMillis)
        {
            if (yearMillis <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(yearMillis));
            }

            _yearMillis = yearMillis;
        }

        /// <summary>지금까지 찬 시간(밀리초).</summary>
        public long Progress { get; private set; }

        /// <summary>0~1.</summary>
        public float Ratio => (float)Progress / _yearMillis;

        /// <summary>가득 찼는지.</summary>
        public bool IsFull => Progress >= _yearMillis;

        /// <summary>"다음 해로"를 누를 수 있는지.</summary>
        public bool CanAdvanceYear => IsFull;

        /// <summary>
        /// 시간만큼 채워요. 가득 차기 전까지 쓴 시간을 돌려줘요 (그만큼만 생산해요).
        /// </summary>
        public long Advance(long millis)
        {
            long used = Math.Max(0, Math.Min(millis, _yearMillis - Progress));
            Progress += used;
            return used;
        }

        /// <summary>다음 해로 넘어가요. 게이지를 비워요.</summary>
        public void NextYear()
        {
            if (!CanAdvanceYear)
            {
                throw new InvalidOperationException("1년 진행 게이지가 아직 차지 않았어요.");
            }

            Progress = 0;
        }
    }
}
