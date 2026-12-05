using NUnit.Framework;
using NthLife.Life;

namespace NthLife.Tests
{
    /// <summary>하루 시계 (결정 308): 07:00에 일어나 22:00에 자요. 한 해의 칸 3개가 그 사이 15시간을 나눠 써요.</summary>
    public sealed class GameClockTests
    {
        [Test]
        public void MinorsWakeAtSevenAndSleepAtTen()
        {
            Assert.That(GameClock.Text(GameClock.WakeMinutes), Is.EqualTo("07:00"));
            Assert.That(GameClock.Text(GameClock.MinorBedtimeMinutes), Is.EqualTo("22:00"));
            Assert.That(GameClock.AwakeMinutes, Is.EqualTo(15 * 60));
            Assert.That(GameClock.SleepMinutes, Is.EqualTo(9 * 60));
        }

        [TestCase(0, 0f, "07:00")]
        [TestCase(0, 1f, "12:00")]
        [TestCase(1, 0.5f, "14:30")]
        [TestCase(2, 1f, "22:00")]
        [TestCase(3, 0f, "22:00")]
        public void AwakeClockDividesTheDayAmongSlots(int slot, float progress, string expected)
        {
            Assert.That(GameClock.Text(GameClock.Awake(slot, progress, 3)), Is.EqualTo(expected));
        }

        [Test]
        public void SleepClockRunsFromTenToSevenNextMorning()
        {
            Assert.That(GameClock.Text(GameClock.Asleep(0f)), Is.EqualTo("22:00"));
            Assert.That(GameClock.Text(GameClock.Asleep(0.5f)), Is.EqualTo("02:30"));
            Assert.That(GameClock.Text(GameClock.Asleep(1f)), Is.EqualTo("07:00"));
            Assert.That(GameClock.Text(GameClock.Asleep(2f)), Is.EqualTo("07:00"), "넘치는 값은 막아요");
        }

        [TestCase(5 * 60, "새벽")]
        [TestCase(6 * 60 + 59, "새벽")]
        [TestCase(7 * 60, "낮")]
        [TestCase(16 * 60 + 59, "낮")]
        [TestCase(17 * 60, "저녁")]
        [TestCase(20 * 60, "밤")]
        [TestCase(0, "밤")]
        [TestCase(4 * 60 + 59, "밤")]
        public void PhaseNamesDawnDayEveningNight(int minutes, string name)
        {
            Assert.That(GameClock.PhaseName(minutes), Is.EqualTo(name));
        }

        [TestCase(7 * 60, false)]
        [TestCase(17 * 60 + 59, false)]
        [TestCase(18 * 60, true)]
        [TestCase(2 * 60, true)]
        public void DarkAfterSixInTheEvening(int minutes, bool dark)
        {
            Assert.That(GameClock.IsDark(minutes), Is.EqualTo(dark));
        }
    }
}
