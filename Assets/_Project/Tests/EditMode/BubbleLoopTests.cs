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
            public StubRandom(double roll) => Roll = roll;

            public double Roll { get; set; }

            public double NextDouble() => Roll;

            public int Next(int maxExclusive) => 0;
        }

        private PrototypeRulesData _rules;
        private SchoolLifeSession _session;
        private TownLoop _loop;
        private StubRandom _random;
        private int _ticks;

        [SetUp]
        public void SetUp()
        {
            _rules = TestData.RulesWithoutStartMoney();
            _session = new SchoolLifeSession(TestData.Choices(), TestData.Schools(), _rules, new FakeRandom());
            _session.Start(2, "male", TestData.GeneralHigh);
        }

        private void NewLoop(double roll)
        {
            _random = new StubRandom(roll);
            _loop = new TownLoop(_session, _rules, _random);
        }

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
            _ticks = 0;
            onlyAbilities = true;
            Bubble last = null;
            for (int i = 0; i < bubbleDays * 8 && _loop.Slot != null; i++)
            {
                _loop.Tick(TownLoop.MaxStep);
                _ticks++;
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
            NewLoop(0.99);
            StartSecondTermAt(Place.School);
            while (_loop.DayIndex < _loop.DaysInSlot - 2)
            {
                _loop.Tick(TownLoop.MaxStep);
            }

            _random.Roll = 0.0;
            _loop.Tick(TownLoop.MaxStep);
            Assert.That(_loop.Bubble, Is.Not.Null, "마지막 날 전날에 떴어요");
            Assert.That(_loop.Tick(TownLoop.MaxStep), Is.True);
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

        [TestCase(1f)]
        [TestCase(4f)]
        public void BubblesNeverComeFasterThanLifeAndCooldownAllow(float speed)
        {
            NewLoop(0.0);
            StartSecondTermAt(Place.School);
            _loop.Speed = speed;
            int count = CountBubbles(_loop.DaysInSlot, out _);
            float realSeconds = _ticks * TownLoop.MaxStep;
            float spacing = BubbleDirector.LifeSeconds + BubbleDirector.CooldownSeconds;
            Assert.That(count, Is.GreaterThan(0));
            Assert.That(count, Is.LessThanOrEqualTo((int)(realSeconds / spacing) + 1));
        }

        [Test]
        public void ASecondBubbleWaitsForTheCooldownAfterTheFirstIsTapped()
        {
            NewLoop(0.0);
            StartSecondTermAt(Place.School);
            _loop.Tick(TownLoop.MaxStep);
            Assert.That(_loop.ClaimBubble(), Is.True);
            for (float t = 0f; t < BubbleDirector.CooldownSeconds - 0.5f; t += TownLoop.MaxStep)
            {
                _loop.Tick(TownLoop.MaxStep);
                Assert.That(_loop.Bubble, Is.Null);
            }

            Run(1f);
            Assert.That(_loop.Bubble, Is.Not.Null);
        }

        [Test]
        public void PausedLoopFreezesTheCooldown()
        {
            NewLoop(0.99);
            StartSecondTermAt(Place.School);
            while (_loop.DayIndex < _loop.DaysInSlot - 2)
            {
                _loop.Tick(TownLoop.MaxStep);
            }

            _random.Roll = 0.0;
            _loop.Tick(TownLoop.MaxStep);
            Assert.That(_loop.ClaimBubble(), Is.True);
            Assert.That(_loop.Tick(TownLoop.MaxStep), Is.True);
            float left = _loop.BubbleCooldown;
            Assert.That(left, Is.GreaterThan(0f));
            StartPausedVacationSlot();
            Assert.That(Run(20f), Is.False);
            Assert.That(_loop.BubbleCooldown, Is.EqualTo(left));
        }

        // 다음 해 선택 칸을 지나, 위험해서 멈춘 여름방학 칸(놀이터)으로 가요.
        private void StartPausedVacationSlot()
        {
            _loop.Begin();
            _session.Choose(_loop.Slot.Affordable[0]);
            _loop.Finish(Place.Playground);
            _session.Gauges.Set(GaugeType.Stamina, 1);
            Assert.That(_loop.Begin(), Is.EqualTo(SlotKind.Place));
            _loop.Arrive();
            Assert.That(_loop.Paused, Is.True);
        }

        [Test]
        public void NoBubbleAtSchoolEvenIfTheSlotIsAVacationSlot()
        {
            NewLoop(0.0);
            _loop.Begin();
            _session.Choose(_loop.Slot.Affordable[0]);
            _loop.Finish(Place.Home);
            Assert.That(_session.IsVacation(_session.SlotsDone), Is.True);
            _loop.Tap(Place.Home);
            _loop.Begin();
            ForcePlace(Place.School);
            _loop.Arrive();
            Assert.That(_loop.Place, Is.EqualTo(Place.School));
            Assert.That(CountBubbles(_loop.DaysInSlot, out _), Is.EqualTo(0));
        }

        // 화면 규칙으로는 방학에 학교로 갈 수 없어서, 방학 검사만 따로 확인하려고 장소를 강제로 바꿔요.
        private void ForcePlace(Place place)
        {
            typeof(TownLoop).GetProperty(nameof(TownLoop.Place)).SetValue(_loop, place);
        }

        [Test]
        public void TappingDuringAGrowthSlotAddsExactlyOneToTheNoTapTotals()
        {
            int[] untouched = PlaySchoolSlot(0.0);
            SetUp();
            NewLoop(0.0);
            StartSecondTermAt(Place.School);
            _loop.Tick(TownLoop.MaxStep);
            GaugeType gauge = _loop.Bubble.Gauge;
            Assert.That(_loop.ClaimBubble(), Is.True);
            Assert.That(Run(_loop.SlotLength + 1f), Is.True);
            int[] tapped = EffectPlan.Snapshot(_session.Gauges);
            untouched[(int)gauge] += 1;
            Assert.That(tapped, Is.EqualTo(untouched));
        }

        [Test]
        public void InternDayRollsBubble()
        {
            JobPrepFixture fixture = JobPrepFixture.Start();
            fixture.DrawRoll = 0.99;
            _loop = new TownLoop(fixture.School, fixture.Rules, new StubRandom(0.0));
            Assert.That(_loop.Begin(), Is.EqualTo(SlotKind.Choice));
            ChoiceData intern = _loop.Slot.Affordable.Find(choice => choice.id == JobPrepRules.InternId);
            Assert.That(intern, Is.Not.Null);
            _loop.StartChosen(intern);
            _loop.Arrive();
            Assert.That(_loop.Place, Is.EqualTo(Place.Work));
            _loop.Tick(TownLoop.MaxStep);
            Assert.That(_loop.Bubble, Is.Not.Null, "인턴을 하는 날도 말풍선이 떠요");
            GaugeType gauge = _loop.Bubble.Gauge;
            int before = fixture.School.Gauges.Get(gauge);
            Assert.That(_loop.ClaimBubble(), Is.True);
            Assert.That(fixture.School.Gauges.Get(gauge), Is.EqualTo(before + 1));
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
