using System;

namespace NthLife.Core
{
    /// <summary>
    /// 오늘 날짜예요. 테스트에서는 정해진 날짜를 돌려주는 가짜로 바꿔요 (결정 78, 347).
    /// </summary>
    public interface IClock
    {
        /// <summary>
        /// 기기의 오늘 날짜예요. 시간은 0시로 버려요.
        /// </summary>
        DateTime Today { get; }

        /// <summary>
        /// 지금의 UTC 시각이에요. 꺼 둔 시간처럼 기기 지역과 상관없는 시간 차에 써요 (WU-20).
        /// </summary>
        DateTime UtcNow { get; }
    }

    /// <summary>
    /// 기기 시계를 쓰는 실제 날짜예요 (결정 347).
    /// </summary>
    public sealed class SystemClock : IClock
    {
        /// <inheritdoc />
        public DateTime Today
        {
            get { return DateTime.Now.Date; }
        }

        /// <inheritdoc />
        public DateTime UtcNow
        {
            get { return DateTime.UtcNow; }
        }
    }
}
