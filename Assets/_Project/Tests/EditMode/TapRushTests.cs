using NthLife.Life;
using NUnit.Framework;

namespace NthLife.Tests
{
    /// <summary>마감 야근의 탭 연타 계산이에요: 10초 안에 20번 (구현계획_직장말풍선 Task 4, 결정 341·351).</summary>
    public sealed class TapRushTests
    {
        [Test]
        public void StartsWithGoalAndTime()
        {
            var rush = new TapRush();
            Assert.That(rush.Taps, Is.EqualTo(0));
            Assert.That(rush.Left, Is.EqualTo(WorkRules.RushSeconds));
            Assert.That(rush.Done, Is.False);
            Assert.That(rush.Succeeded, Is.False);
        }

        [Test]
        public void TwentyTapsSucceedAtOnce()
        {
            var rush = new TapRush();
            for (int i = 0; i < WorkRules.RushGoal - 1; i++)
            {
                rush.Tap();
                Assert.That(rush.Done, Is.False, $"{i + 1}번째");
            }

            rush.Tap();
            Assert.That(rush.Done, Is.True);
            Assert.That(rush.Succeeded, Is.True);
        }

        [Test]
        public void TimeRunningOutFails()
        {
            var rush = new TapRush();
            for (int i = 0; i < WorkRules.RushGoal - 1; i++)
            {
                rush.Tap();
            }

            rush.Tick(WorkRules.RushSeconds);
            Assert.That(rush.Done, Is.True);
            Assert.That(rush.Succeeded, Is.False);
            Assert.That(rush.Left, Is.EqualTo(0f));
        }

        [Test]
        public void TickBeforeTheEndKeepsGoing()
        {
            var rush = new TapRush();
            rush.Tick(4f);
            Assert.That(rush.Left, Is.EqualTo(6f).Within(0.001f));
            Assert.That(rush.Done, Is.False);
        }

        [Test]
        public void NothingChangesAfterItEnds()
        {
            var failed = new TapRush();
            failed.Tick(WorkRules.RushSeconds);
            failed.Tap();
            Assert.That(failed.Taps, Is.EqualTo(0));

            var won = new TapRush();
            for (int i = 0; i < WorkRules.RushGoal; i++)
            {
                won.Tap();
            }

            won.Tap();
            won.Tick(WorkRules.RushSeconds);
            Assert.That(won.Taps, Is.EqualTo(WorkRules.RushGoal));
            Assert.That(won.Succeeded, Is.True);
            Assert.That(won.Left, Is.EqualTo(WorkRules.RushSeconds));
        }
    }
}
