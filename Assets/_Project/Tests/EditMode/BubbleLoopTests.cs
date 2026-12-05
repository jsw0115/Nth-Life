using NUnit.Framework;
using NthLife.Core;
using NthLife.Gauges;
using NthLife.DataModels;
using NthLife.Life;

namespace NthLife.Tests
{
    /// <summary>
    /// 마을 진행(TownLoop)에서 말풍선이 뜨고 사라지는 규칙이에요 (하루 흐름 구현 계획 Task 4, R5).
    /// </summary>
    public sealed class BubbleLoopTests
    {
        private sealed class StubRandom : IRandom
        {
            private readonly double _roll;

            public StubRandom(double roll) => _roll = roll;

            public double NextDouble() => _roll;

            public int Next(int maxExclusive) => 0;
        }

        private PrototypeRulesData _rules;
        private SchoolLifeSession _session;
        private TownLoop _loop;

        [SetUp]
        public void SetUp()
        {
            _rules = TestData.RulesWithoutStartMoney();
            _session = new SchoolLifeSession(TestData.Choices(), TestData.Schools(), _rules, new FakeRandom());
            _session.Start(2, "male", TestData.GeneralHigh);
        }

        private void NewLoop(double roll) => _loop = new TownLoop(_session, _rules, new StubRandom(roll));

        // 고르는 칸과 여름방학 칸을 마치고 2학기 학교 칸을 시작해요 (도착까지).
        private void StartSecondTermAt(Place place)
        {
            _loop.Begin();
            _session.Choose(_loop.Slot.Affordable[0]);
            _loop.Finish(Place.Playground);
            RunPlaceSlot(Place.Playground, true);
            _loop.Tap(place);
            Assert.That(_loop.Begin(), Is.EqualTo(SlotKind.Place));
            _loop.Arrive();
        }

        private void RunPlaceSlot(Place place, bool finish)
        {
            _loop.Tap(place);
            _loop.Begin();
            _loop.Arrive();
            if (finish)
            {
                Assert.That(Run(_loop.SlotLength + 1f), Is.True);
            }
        }

        private bool Run(float seconds)
        {
            for (float t = 0f; t < seconds; t += TownLoop.MaxStep)
            {
                if (_loop.Tick(TownLoop.MaxStep))
                {
                    return true;
                }
            }

            return false;
        }

        // 칸이 끝날 때까지 흘리며 말풍선이 새로 뜬 횟수를 세요.
        private int CountBubbles(int bubbleDays, out bool onlyAbilities)
        {
            int count = 0;
            onlyAbilities = true;
            Bubble last = null;
            for (int i = 0; i < bubbleDays * 8 && _loop.Slot != null; i++)
            {
                _loop.Tick(TownLoop.MaxStep);
                if (_loop.Bubble != null && _loop.Bubble != last)
                {
                    count++;
                    onlyAbilities &= GaugeTypes.IsAbility(_loop.Bubble.Gauge);
                }

                last = _loop.Bubble;
            }

            return count;
        }

        [Test]
        public void SchoolSlotShowsBubblesOnSomeDays()
        {
            NewLoop(0.0);
            StartSecondTermAt(Place.School);
            Assert.That(_loop.Bubble, Is.Null, "첫날이 지나기 전에는 없어요");
            int count = CountBubbles(_loop.DaysInSlot, out bool onlyAbilities);
            Assert.That(count, Is.GreaterThan(1));
            Assert.That(onlyAbilities, Is.True);
        }

        [Test]
        public void NoBubbleWhenTheRollNeverSucceeds()
        {
            NewLoop(0.99);
            StartSecondTermAt(Place.School);
            Assert.That(CountBubbles(_loop.DaysInSlot, out _), Is.EqualTo(0));
        }

        [TestCase(Place.Playground)]
        [TestCase(Place.Academy)]
        [TestCase(Place.Home)]
        public void NoBubbleAtOtherPlaces(Place place)
        {
            NewLoop(0.0);
            StartSecondTermAt(place);
            Assert.That(CountBubbles(_loop.DaysInSlot, out _), Is.EqualTo(0));
        }

        [Test]
        public void NoBubbleInTheVacationSlot()
        {
            NewLoop(0.0);
            _loop.Begin();
            _session.Choose(_loop.Slot.Affordable[0]);
            _loop.Finish(Place.School);
            Assert.That(_session.IsVacation(_session.SlotsDone), Is.True);
            _loop.Begin();
            _loop.Arrive();
            Assert.That(_loop.Place, Is.EqualTo(Place.Home), "방학에는 학교에 가지 못해요");
            Assert.That(CountBubbles(_loop.DaysInSlot, out _), Is.EqualTo(0));
        }

        [Test]
        public void NoBubbleWhilePaused()
        {
            NewLoop(0.0);
            _loop.Begin();
            _session.Choose(_loop.Slot.Affordable[0]);
            _loop.Finish(Place.Playground);
            RunPlaceSlot(Place.Playground, true);
            _session.Gauges.Set(GaugeType.Stamina, 1);
            _loop.Tap(Place.School);
            _loop.Begin();
            _loop.Arrive();
            Assert.That(_loop.Paused, Is.True);
            Assert.That(Run(5f), Is.False);
            Assert.That(_loop.Bubble, Is.Null);
        }

        [Test]
        public void BubbleIsClearedWhenTheSlotCompletes()
        {
            NewLoop(0.0);
            StartSecondTermAt(Place.School);
            Run(_loop.SlotLength - 0.5f);
            Assert.That(_loop.Bubble, Is.Not.Null);
            Assert.That(Run(1f), Is.True);
            Assert.That(_loop.Bubble, Is.Null);
        }

        [Test]
        public void LifeCountsRealSecondsEvenAtFourTimesSpeed()
        {
            NewLoop(0.0);
            StartSecondTermAt(Place.School);
            _loop.Speed = 4f;
            _loop.Tick(TownLoop.MaxStep);
            Assert.That(_loop.Bubble.Remaining, Is.EqualTo(BubbleDirector.LifeSeconds));
            _loop.Tick(TownLoop.MaxStep);
            float expected = BubbleDirector.LifeSeconds - TownLoop.MaxStep;
            Assert.That(_loop.Bubble.Remaining, Is.EqualTo(expected).Within(0.0001f));
        }

        [Test]
        public void TappingTheBubbleRaisesItsGaugeOnceAndKeepsTheSlotGoing()
        {
            NewLoop(0.0);
            StartSecondTermAt(Place.School);
            _loop.Tick(TownLoop.MaxStep);
            GaugeType gauge = _loop.Bubble.Gauge;
            int before = _session.Gauges.Get(gauge);
            int slots = _session.SlotsDone;
            Assert.That(_loop.ClaimBubble(), Is.True);
            Assert.That(_session.Gauges.Get(gauge), Is.EqualTo(before + 1));
            Assert.That(_loop.Bubble, Is.Null);
            Assert.That(_loop.ClaimBubble(), Is.False);
            Assert.That(_session.Gauges.Get(gauge), Is.EqualTo(before + 1));
            Assert.That(_session.SlotsDone, Is.EqualTo(slots));
        }

        [Test]
        public void MissedBubbleCostsNothing()
        {
            int[] withoutBubbles = PlaySchoolSlot(0.99);
            SetUp();
            int[] withBubbles = PlaySchoolSlot(0.0);
            Assert.That(withBubbles, Is.EqualTo(withoutBubbles), "누르지 않으면 말풍선이 있어도 결과가 같아요");
        }

        private int[] PlaySchoolSlot(double roll)
        {
            NewLoop(roll);
            StartSecondTermAt(Place.School);
            Assert.That(Run(_loop.SlotLength + 1f), Is.True);
            return EffectPlan.Snapshot(_session.Gauges);
        }

        [Test]
        public void LoopWithoutARandomNeverShowsBubbles()
        {
            _loop = new TownLoop(_session, _rules);
            StartSecondTermAt(Place.School);
            Assert.That(CountBubbles(_loop.DaysInSlot, out _), Is.EqualTo(0));
        }
    }
}
