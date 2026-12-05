using NUnit.Framework;
using NthLife.Gauges;
using NthLife.Idle;

namespace NthLife.Tests
{
    /// <summary>
    /// 로드맵 2단계 테스트 (기술 설계 2단계 7장): 1년 진행 게이지, 방치 수입, 오프라인 정산.
    /// 시간은 모두 밀리초 정수예요.
    /// </summary>
    public sealed class IdleTests
    {
        private const long Minute = 60000;
        private const long Hour = 3600000;
        private static readonly IdleRate Rate = new IdleRate(10, 2);

        private static IdleState State(long settled, bool pending = false) =>
            new IdleState { SettledUntil = settled, OfflinePending = pending };

        [Test]
        public void IncomeIsRateTimesSeconds()
        {
            Assert.That(Rate.Earn(5000), Is.EqualTo(new IdleReward(50, 10)));
            Assert.That(Rate.Earn(0), Is.EqualTo(new IdleReward(0, 0)));
        }

        [Test]
        public void YearGaugeFillsAndStopsAtFull()
        {
            var clock = new AgeClock(60000);
            Assert.That(clock.Advance(20000), Is.EqualTo(20000));
            Assert.That(clock.IsFull, Is.False);
            Assert.That(clock.Advance(70000), Is.EqualTo(40000));
            Assert.That(clock.IsFull, Is.True);
            Assert.That(clock.Advance(1000), Is.EqualTo(0));
            Assert.That(clock.Ratio, Is.EqualTo(1f));
        }

        [Test]
        public void NextYearOpensOnlyWhenFullAndResetsGauge()
        {
            var clock = new AgeClock(60000);
            clock.Advance(59999);
            Assert.That(clock.CanAdvanceYear, Is.False);
            clock.Advance(1);
            Assert.That(clock.CanAdvanceYear, Is.True);
            clock.NextYear();
            Assert.That(clock.Progress, Is.EqualTo(0));
            Assert.That(clock.CanAdvanceYear, Is.False);
        }

        [Test]
        public void RunningIdleStopsProducingWhenYearGaugeIsFull()
        {
            var clock = new AgeClock(60000);
            var state = State(0);
            IdleReward reward = IdleEngine.Run(state, clock, Rate, 90000);
            Assert.That(reward, Is.EqualTo(Rate.Earn(60000)));
            Assert.That(state.SettledUntil, Is.EqualTo(90000));
        }

        [Test]
        public void RunningWithoutServerTimeStillEarns()
        {
            var state = State(1000, pending: true);
            IdleReward reward = IdleEngine.Run(state, new AgeClock(60000), Rate, 3000);
            Assert.That(reward.Money, Is.EqualTo(30));
            Assert.That(state.OfflinePending, Is.True);
        }

        [Test]
        public void OfflineRewardIsRateTimesElapsed()
        {
            var state = State(1000);
            IdleReward reward = OfflineSettlement.Settle(state, new AgeClock(60000), Rate, 1000 + 10 * Minute, 8 * Hour);
            Assert.That(reward, Is.EqualTo(Rate.Earn(10 * Minute)));
            Assert.That(state.SettledUntil, Is.EqualTo(1000 + 10 * Minute));
        }

        [Test]
        public void OfflineRewardStopsAtTheCap()
        {
            var state = State(0);
            IdleReward reward = OfflineSettlement.Settle(state, new AgeClock(60000), Rate, 20 * Hour, 8 * Hour);
            Assert.That(reward, Is.EqualTo(Rate.Earn(8 * Hour)));
        }

        [Test]
        public void TimeGoingBackwardGivesNothingAndKeepsSettledUntil()
        {
            var state = State(10000);
            IdleReward reward = OfflineSettlement.Settle(state, new AgeClock(60000), Rate, 5000, 8 * Hour);
            Assert.That(reward, Is.EqualTo(new IdleReward(0, 0)));
            Assert.That(state.SettledUntil, Is.EqualTo(10000));
        }

        [Test]
        public void NoServerTimeHoldsTheRewardAndSetsPending()
        {
            var state = State(1000);
            IdleReward reward = OfflineSettlement.Settle(state, new AgeClock(60000), Rate, null, 8 * Hour);
            Assert.That(reward, Is.EqualTo(new IdleReward(0, 0)));
            Assert.That(state.OfflinePending, Is.True);
            Assert.That(state.SettledUntil, Is.EqualTo(1000));
        }

        [Test]
        public void PendingIsSettledOnceWhenServerTimeReturns()
        {
            var state = State(1000, pending: true);
            IdleReward first = OfflineSettlement.Settle(state, new AgeClock(60000), Rate, 1000 + Hour, 8 * Hour);
            IdleReward second = OfflineSettlement.Settle(state, new AgeClock(60000), Rate, 1000 + Hour, 8 * Hour);
            Assert.That(first, Is.EqualTo(Rate.Earn(Hour)));
            Assert.That(second, Is.EqualTo(new IdleReward(0, 0)));
            Assert.That(state.OfflinePending, Is.False);
        }

        [Test]
        public void TimeAlreadyRunWhileOnIsNotPaidAgain()
        {
            var state = State(0);
            IdleEngine.Run(state, new AgeClock(60000), Rate, 5 * Minute);
            IdleReward offline = OfflineSettlement.Settle(state, new AgeClock(60000), Rate, 8 * Minute, 8 * Hour);
            Assert.That(offline, Is.EqualTo(Rate.Earn(3 * Minute)));
        }

        [Test]
        public void YearGaugeFillsWhileOffEvenPastOneMinuteButRewardIsNotCut()
        {
            var clock = new AgeClock(60000);
            IdleReward reward = OfflineSettlement.Settle(State(0), clock, Rate, 2 * Hour, 8 * Hour);
            Assert.That(clock.IsFull, Is.True);
            Assert.That(reward, Is.EqualTo(Rate.Earn(2 * Hour)));
        }

        [Test]
        public void SurvivalGaugesAreRaisedToTheFloorOnly()
        {
            var gauges = new GaugeSet(10, 80);
            gauges.Set(GaugeType.Stamina, 4);
            gauges.Set(GaugeType.Mental, 50);
            OfflineSettlement.ApplySurvivalFloor(gauges, 10);
            Assert.That(gauges.Get(GaugeType.Stamina), Is.EqualTo(10));
            Assert.That(gauges.Get(GaugeType.Mental), Is.EqualTo(50));
            Assert.That(gauges.Get(GaugeType.Health), Is.EqualTo(80));
        }
    }
}
