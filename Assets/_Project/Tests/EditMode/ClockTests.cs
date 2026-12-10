using System;
using NUnit.Framework;
using NthLife.Core;

namespace NthLife.Tests
{
    /// <summary>기기 날짜 (구현계획_주말출근 Task 1, 결정 347).</summary>
    public sealed class ClockTests
    {
        [Test]
        public void SystemClockIsDate()
        {
            // 이 테스트만 실제 시계를 읽어요. 나머지 테스트는 고정 날짜를 써요.
            DateTime today = new SystemClock().Today;

            Assert.AreEqual(TimeSpan.Zero, today.TimeOfDay, "시간은 버리고 날짜만 돌려줘요");
            Assert.LessOrEqual(Math.Abs((today - DateTime.Now.Date).TotalDays), 1d);
        }

        [Test]
        public void SystemClockUtc()
        {
            DateTime utc = new SystemClock().UtcNow;

            Assert.AreEqual(DateTimeKind.Utc, utc.Kind);
            Assert.LessOrEqual(Math.Abs((utc - DateTime.UtcNow).TotalMinutes), 1d);
        }
    }
}
