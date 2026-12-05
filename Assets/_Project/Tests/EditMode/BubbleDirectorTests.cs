using NUnit.Framework;
using NthLife.Core;
using NthLife.DataModels;
using NthLife.Gauges;
using NthLife.Life;

namespace NthLife.Tests
{
    /// <summary>
    /// 수업 중 말풍선 이벤트예요 (하루 흐름 구현 계획 Task 4, R5).
    /// </summary>
    public sealed class BubbleDirectorTests
    {
        // 굴림 값과 능력치 고르기를 정해 두는 가짜 난수예요.
        private sealed class StubRandom : IRandom
        {
            private readonly double _roll;
            private readonly int _index;

            public StubRandom(double roll, int index = 0)
            {
                _roll = roll;
                _index = index;
            }

            public int Calls { get; private set; }

            public double NextDouble()
            {
                Calls++;
                return _roll;
            }

            public int Next(int maxExclusive) => _index;
        }

        private static readonly IRandom Always = new StubRandom(0.0);
        private static readonly IRandom Never = new StubRandom(0.99);

        private BubbleDirector _director;
        private PrototypeRulesData _rules;
        private SchoolLifeSession _session;

        [SetUp]
        public void SetUp()
        {
            _director = new BubbleDirector();
            _rules = TestData.RulesWithoutStartMoney();
            _session = new SchoolLifeSession(TestData.Choices(), TestData.Schools(), _rules, new FakeRandom());
            _session.Start(2, "male", TestData.GeneralHigh);
        }

        private static ChoiceData PickWith(GaugeValues effects) => new ChoiceData { id = "test", effects = effects };

        [Test]
        public void BubbleAppearsInClassWithFullLife()
        {
            Bubble bubble = _director.Roll(Place.School, false, null, Always);
            Assert.That(bubble, Is.Not.Null);
            Assert.That(_director.Active, Is.SameAs(bubble));
            Assert.That(bubble.Remaining, Is.EqualTo(BubbleDirector.LifeSeconds));
            Assert.That(BubbleDirector.LifeSeconds, Is.EqualTo(4f));
            Assert.That(BubbleDirector.OneInDays, Is.EqualTo(15));
        }

        [TestCase(Place.Home)]
        [TestCase(Place.HomeStudy)]
        [TestCase(Place.Academy)]
        [TestCase(Place.Playground)]
        [TestCase(Place.Outing)]
        public void NoBubbleOutsideTheSchool(Place place)
        {
            Assert.That(_director.Roll(place, false, null, Always), Is.Null);
            Assert.That(_director.Active, Is.Null);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void RollsAtWorkEvenInVacation(bool vacation)
        {
            Bubble bubble = _director.Roll(Place.Work, vacation, null, new FakeRandom(0.0));
            Assert.That(bubble, Is.Not.Null, "회사에는 방학이 없어요");
            Assert.That(GaugeTypes.IsAbility(bubble.Gauge), Is.True);
        }

        [TestCase(Place.Academy, true)]
        [TestCase(Place.Academy, false)]
        [TestCase(Place.Home, true)]
        [TestCase(Place.Home, false)]
        public void WorkDoesNotOpenOtherPlaces(Place place, bool vacation)
        {
            Assert.That(_director.Roll(place, vacation, null, new FakeRandom(0.0)), Is.Null);
        }

        [Test]
        public void WorkFollowsTheSameRollAndOneAtATimeRules()
        {
            Assert.That(_director.Roll(Place.Work, true, null, Never), Is.Null);
            Bubble first = _director.Roll(Place.Work, true, null, Always);
            Assert.That(_director.Roll(Place.Work, true, null, Always), Is.Null);
            Assert.That(_director.Active, Is.SameAs(first));
        }

        [Test]
        public void NoBubbleDuringVacation()
        {
            Assert.That(_director.Roll(Place.School, true, null, Always), Is.Null);
            Assert.That(_director.Active, Is.Null);
        }

        [Test]
        public void FailedRollMakesNoBubble()
        {
            Assert.That(_director.Roll(Place.School, false, null, Never), Is.Null);
            var edge = new StubRandom(1.0 / BubbleDirector.OneInDays);
            Assert.That(_director.Roll(Place.School, false, null, edge), Is.Null);
            Assert.That(_director.Active, Is.Null);
        }

        [Test]
        public void OnlyOneBubbleAtATime()
        {
            Bubble first = _director.Roll(Place.School, false, null, Always);
            Assert.That(_director.Roll(Place.School, false, null, Always), Is.Null);
            Assert.That(_director.Active, Is.SameAs(first));
        }

        [Test]
        public void BubbleDisappearsAfterFourSeconds()
        {
            _director.Roll(Place.School, false, null, Always);
            _director.Tick(3f);
            Assert.That(_director.Active, Is.Not.Null);
            Assert.That(_director.Active.Remaining, Is.EqualTo(1f).Within(0.0001f));
            _director.Tick(1f);
            Assert.That(_director.Active, Is.Null);
        }

        [Test]
        public void ClaimWorksOnceAndClears()
        {
            _director.Roll(Place.School, false, null, Always);
            Assert.That(_director.Claim(), Is.True);
            Assert.That(_director.Active, Is.Null);
            Assert.That(_director.Claim(), Is.False);
        }

        [Test]
        public void ClaimWithoutBubbleIsFalse()
        {
            Assert.That(_director.Claim(), Is.False);
        }

        [Test]
        public void ClearRemovesTheBubbleAndAllowsANewOne()
        {
            _director.Roll(Place.School, false, null, Always);
            _director.Clear();
            Assert.That(_director.Active, Is.Null);
            Assert.That(_director.Roll(Place.School, false, null, Always), Is.Null, "쉬는 시간이에요");
            _director.Tick(BubbleDirector.CooldownSeconds);
            Assert.That(_director.Roll(Place.School, false, null, Always), Is.Not.Null);
        }

        [Test]
        public void GaugeIsThePicksLargestAbilityEffect()
        {
            var effects = new GaugeValues { language = 1, coding = 5, sports = 3, stamina = 20, art = -9 };
            Bubble bubble = _director.Roll(Place.School, false, PickWith(effects), Always);
            Assert.That(bubble.Gauge, Is.EqualTo(GaugeType.Coding));
        }

        [Test]
        public void TiedAbilityEffectsTakeTheFirstInOrder()
        {
            var effects = new GaugeValues { art = 4, math_science = 4 };
            Bubble bubble = _director.Roll(Place.School, false, PickWith(effects), Always);
            Assert.That(bubble.Gauge, Is.EqualTo(GaugeType.MathScience));
        }

        [TestCase(0, GaugeType.Language)]
        [TestCase(3, GaugeType.Art)]
        [TestCase(5, GaugeType.Sports)]
        public void WithoutPickTheGaugeIsARandomAbility(int index, GaugeType expected)
        {
            Bubble bubble = _director.Roll(Place.School, false, null, new StubRandom(0.0, index));
            Assert.That(bubble.Gauge, Is.EqualTo(expected));
        }

        [Test]
        public void PickWithoutAbilityGainsUsesARandomAbility()
        {
            var effects = new GaugeValues { stamina = 10, mental = 5, language = -3 };
            Bubble bubble = _director.Roll(Place.School, false, PickWith(effects), new StubRandom(0.0, 4));
            Assert.That(bubble.Gauge, Is.EqualTo(GaugeType.Technical));
        }

        [Test]
        public void CooldownIsFifteenRealSecondsAndStartsEmpty()
        {
            Assert.That(BubbleDirector.CooldownSeconds, Is.EqualTo(15f));
            Assert.That(_director.CooldownLeft, Is.EqualTo(0f));
        }

        [Test]
        public void NoRollDuringCooldownAndNoRandomIsUsed()
        {
            _director.Roll(Place.School, false, null, Always);
            _director.Claim();
            var random = new StubRandom(0.0);
            Assert.That(_director.Roll(Place.School, false, null, random), Is.Null);
            Assert.That(random.Calls, Is.EqualTo(0));
        }

        [Test]
        public void RollWorksAgainWhenTheCooldownRunsOut()
        {
            _director.Roll(Place.School, false, null, Always);
            _director.Claim();
            _director.Tick(14f);
            Assert.That(_director.Roll(Place.School, false, null, Always), Is.Null);
            _director.Tick(1f);
            Assert.That(_director.CooldownLeft, Is.EqualTo(0f));
            Assert.That(_director.Roll(Place.School, false, null, Always), Is.Not.Null);
        }

        [Test]
        public void CooldownStartsWhenABubbleExpires()
        {
            _director.Roll(Place.School, false, null, Always);
            _director.Tick(BubbleDirector.LifeSeconds);
            Assert.That(_director.Active, Is.Null);
            Assert.That(_director.CooldownLeft, Is.EqualTo(BubbleDirector.CooldownSeconds));
            _director.Tick(14f);
            Assert.That(_director.Roll(Place.School, false, null, Always), Is.Null);
            _director.Tick(1f);
            Assert.That(_director.Roll(Place.School, false, null, Always), Is.Not.Null);
        }

        [Test]
        public void CooldownStartsWhenABubbleIsClearedButNotWithoutOne()
        {
            _director.Clear();
            Assert.That(_director.CooldownLeft, Is.EqualTo(0f));
            _director.Roll(Place.School, false, null, Always);
            _director.Clear();
            Assert.That(_director.CooldownLeft, Is.EqualTo(BubbleDirector.CooldownSeconds));
        }

        [Test]
        public void CooldownDoesNotCountWhileABubbleIsUp()
        {
            _director.Roll(Place.School, false, null, Always);
            _director.Tick(1f);
            Assert.That(_director.CooldownLeft, Is.EqualTo(0f));
            Assert.That(_director.Active.Remaining, Is.EqualTo(3f).Within(0.0001f));
        }

        [Test]
        public void ClaimBubbleAddsOnePointWithoutAnyRecord()
        {
            _session.Gauges.Set(GaugeType.Coding, 10);
            int records = _session.History.Count;
            int slots = _session.SlotsDone;
            _session.ClaimBubble(GaugeType.Coding);
            Assert.That(_session.Gauges.Get(GaugeType.Coding), Is.EqualTo(11));
            Assert.That(_session.History.Count, Is.EqualTo(records));
            Assert.That(_session.SlotsDone, Is.EqualTo(slots));
        }

        [Test]
        public void ClaimBubbleStopsAtTheGaugeMax()
        {
            _session.Gauges.Set(GaugeType.Coding, _rules.gauge_max);
            _session.ClaimBubble(GaugeType.Coding);
            Assert.That(_session.Gauges.Get(GaugeType.Coding), Is.EqualTo(_rules.gauge_max));
        }

        [Test]
        public void ClaimBubbleRespectsARaisedMax()
        {
            _session.RaiseMax(GaugeType.Sports, 10);
            _session.Gauges.Set(GaugeType.Sports, _rules.gauge_max);
            _session.ClaimBubble(GaugeType.Sports);
            Assert.That(_session.Gauges.Get(GaugeType.Sports), Is.EqualTo(_rules.gauge_max + 1));
        }

        [Test]
        public void ClaimBubbleDoesNotTouchOtherGauges()
        {
            _session.Gauges.Set(GaugeType.Art, _rules.gauge_max + 5);
            _session.ClaimBubble(GaugeType.Coding);
            Assert.That(_session.Gauges.Get(GaugeType.Art), Is.EqualTo(_rules.gauge_max + 5));
        }

        [Test]
        public void ClaimBubbleRejectsSurvivalGauges()
        {
            Assert.Throws<System.ArgumentException>(() => _session.ClaimBubble(GaugeType.Health));
        }
    }
}
