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
    }
}
