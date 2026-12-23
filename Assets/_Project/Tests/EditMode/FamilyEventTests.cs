using NUnit.Framework;
using NthLife.Core;
using NthLife.DataModels;
using NthLife.Gauges;
using NthLife.Life;

namespace NthLife.Tests
{
    /// <summary>
    /// 대학 연애·이별 이벤트 (대학 4년 설계 4-7, 결정 323, 구현 계획 Task 6). 확률은 제안값 (TBD-008).
    /// </summary>
    public sealed class FamilyEventTests
    {
        // 몇 번 굴렸는지 세는 난수예요. 값은 늘 0.0이라 확률이 0보다 크면 이벤트가 나와요.
        private sealed class CountingRandom : IRandom
        {
            public int Calls { get; private set; }

            public double NextDouble()
            {
                Calls++;
                return 0.0;
            }

            public int Next(int maxExclusive) => 0;
        }

        internal static UniversitySession EnrollWith(IRandom random, out SchoolLifeSession school)
        {
            var effects = new GaugeValues { stamina = 5, mental = 5, health = 5 };
            school = new SchoolLifeSession(TestTables.Uniform(0, effects), TestData.Schools(), TestData.Rules(), new FakeRandom());
            school.Start(4, "female", TestData.GeneralHigh);
            for (var i = 0; i < 3 * GameCalendar.SlotsPerYear; i++)
            {
                school.Choose(school.BeginSlot().Affordable[0]);
            }

            var admission = new AdmissionSession(school, TestData.Schools(), TestData.Universities(),
                new FakeRandom(0.5, 0.5, 0.5, 0.5, 0.0));
            admission.ChooseTrack("science");
            admission.ContinueToPath();
            MajorOption option = admission.MajorOptions()[0];
            admission.Apply(option.Universities[0].id, option.Major.id);
            var univ = new UniversitySession(school, admission, TestData.Universities(), random);
            univ.Begin();
            return univ;
        }

        [Test]
        public void MeetsWhenRollIsUnderChance()
        {
            var director = new FamilyEventDirector(new FakeRandom(0.05), 0.10, 0.10);
            Assert.That(director.Roll(), Is.EqualTo(FamilyEvent.MetPartner));
            Assert.That(director.Dating, Is.True);
        }

        [Test]
        public void NoEventWhenRollIsOverChance()
        {
            var director = new FamilyEventDirector(new FakeRandom(0.5), 0.10, 0.10);
            Assert.That(director.Roll(), Is.EqualTo(FamilyEvent.None));
            Assert.That(director.Dating, Is.False);
        }

        [Test]
        public void BreaksUpOnlyWhileDating()
        {
            var director = new FamilyEventDirector(new FakeRandom(0.5, 0.05), 0.10, 1.0);
            Assert.That(director.Roll(), Is.EqualTo(FamilyEvent.None), "연애 전에는 이별 판정이 없어요");
            Assert.That(director.Breakups, Is.EqualTo(0));
            director = new FamilyEventDirector(new FakeRandom(0.05, 0.05), 0.10, 0.10);
            director.Roll();
            Assert.That(director.Roll(), Is.EqualTo(FamilyEvent.BrokeUp));
            Assert.That(director.Breakups, Is.EqualTo(1));
            Assert.That(director.Dating, Is.False);
        }

        [Test]
        public void SessionAppliesMentalEffects()
        {
            UniversitySession univ = EnrollWith(new FakeRandom(0.05, 0.05), out SchoolLifeSession school);
            school.Gauges.Set(GaugeType.Mental, 50);
            Assert.That(univ.RollFamily(), Is.EqualTo(FamilyEvent.MetPartner));
            Assert.That(univ.Dating, Is.True);
            Assert.That(school.Gauges.Get(GaugeType.Mental), Is.EqualTo(60));
            Assert.That(univ.RollFamily(), Is.EqualTo(FamilyEvent.BrokeUp));
            Assert.That(univ.Breakups, Is.EqualTo(1));
            Assert.That(school.Gauges.Get(GaugeType.Mental), Is.EqualTo(45));
        }

        // 대학 세션은 칸마다 굴리는 확률을 한 해 4칸에 맞춰 줄여 써요: 10% → 약 7.6% (결정 406).
        [TestCase(0.07, FamilyEvent.MetPartner)]
        [TestCase(0.08, FamilyEvent.None)]
        public void SessionUsesPerSlotChance(double roll, FamilyEvent expected)
        {
            UniversitySession univ = EnrollWith(new FakeRandom(roll), out SchoolLifeSession _);
            Assert.That(univ.RollFamily(), Is.EqualTo(expected));
        }

        [TestCase(0.07, FamilyEvent.BrokeUp)]
        [TestCase(0.08, FamilyEvent.None)]
        public void SessionBreakupUsesPerSlotChance(double roll, FamilyEvent expected)
        {
            UniversitySession univ = EnrollWith(new FakeRandom(0.0, roll), out SchoolLifeSession _);
            Assert.That(univ.RollFamily(), Is.EqualTo(FamilyEvent.MetPartner));
            Assert.That(univ.RollFamily(), Is.EqualTo(expected));
        }

        [Test]
        public void NoFamilyRollBeforeCampus()
        {
            var random = new CountingRandom();
            var school = new SchoolLifeSession(TestTables.Uniform(0, new GaugeValues()), TestData.Schools(),
                TestData.Rules(), new FakeRandom());
            school.Start(4, "female", TestData.GeneralHigh);
            var admission = new AdmissionSession(school, TestData.Schools(), TestData.Universities(), new FakeRandom());
            var univ = new UniversitySession(school, admission, TestData.Universities(), random);
            Assert.That(univ.RollFamily(), Is.EqualTo(FamilyEvent.None));
            Assert.That(random.Calls, Is.EqualTo(0));
        }

        [Test]
        public void NoFamilyRollAfterEarlyEnd()
        {
            var random = new CountingRandom();
            UniversitySession univ = EnrollWith(random, out SchoolLifeSession school);
            school.Gauges.Set(GaugeType.Stamina, -100);
            school.Gauges.Set(GaugeType.Mental, -100);
            school.Choose(school.BeginSlot().Affordable[0]);
            Assert.That(school.IsEarlyEnded, Is.True);
            Assert.That(univ.RollFamily(), Is.EqualTo(FamilyEvent.None));
            Assert.That(random.Calls, Is.EqualTo(0));
        }

        [Test]
        public void NoMarriageOrBirthEventsExist()
        {
            string[] events = { "None", "MetPartner", "BrokeUp", "Crisis" };
            Assert.That(System.Enum.GetNames(typeof(FamilyEvent)), Is.EquivalentTo(events));
        }
    }
}
