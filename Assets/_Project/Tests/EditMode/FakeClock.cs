using System;
using NthLife.Core;

namespace NthLife.Tests
{
    /// <summary>
    /// 테스트가 날짜와 시각을 정하는 가짜 시계예요.
    /// </summary>
    public sealed class FakeClock : IClock
    {
        /// <summary>기기 날짜. 테스트가 바꿔요.</summary>
        public DateTime Today { get; set; }

        /// <summary>UTC 시각. 테스트가 바꿔요.</summary>
        public DateTime UtcNow { get; set; }
    }
}
