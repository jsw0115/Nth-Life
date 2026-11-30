using NUnit.Framework;
using NthLife.DataModels;
using NthLife.Gauges;
using NthLife.Life;

namespace NthLife.Tests
{
    /// <summary>
    /// 기술 설계 7-2 "강제 휴식", "성향", "재능", "범위", "입원", "조기 종료", "한 판".
    /// </summary>
    public sealed class SessionRuleTests
    {
        private static SchoolLifeSession NewSession(ChoiceTable table)
        {
            var session = new SchoolLifeSession(table, TestData.Schools(), TestData.Rules(), new FakeRandom());
            session.Start(2);
            return session;
        }

        [Test]
        public void ForcedRestKeepsMoneyTendencyTalent()
        {
            SchoolLifeSession session = NewSession(TestTables.Uniform(0, new GaugeValues()));
            session.Gauges.Set(GaugeType.Stamina, 20);
            SlotStart slot = session.BeginSlot();
            int money = session.Money;
            Assert.That(slot.ForcedRestAvailable, Is.True);
            session.ChooseForcedRest();
            Assert.That(session.Money, Is.EqualTo(money));
            Assert.That(session.Tendency.Score, Is.EqualTo(0));
            Assert.That(session.Tendency.TalentCount, Is.EqualTo(0));
            Assert.That(session.Gauges.Get(GaugeType.Stamina), Is.EqualTo(20 - 3 + 15));
        }

        [Test]
        public void TendencyMovesOnlyInMiddleSchool()
        {
            SchoolLifeSession session = NewSession(TestTables.Uniform(0, new GaugeValues()));
            ChooseFirstStudy(session);
            Assert.That(session.Tendency.Score, Is.EqualTo(0));
            while (session.Stage == "elementary")
            {
                ChooseFirstStudy(session);
            }

            ChooseFirstStudy(session);
            Assert.That(session.Tendency.Score, Is.EqualTo(1));
        }

        [Test]
        public void MultipliersFollowTendencyAndTalent()
        {
            var applier = new EffectApplier(TestData.Rules());
            var tendency = new Tendency();
            for (var i = 0; i < 3; i++)
            {
                tendency.Move("diligent");
                tendency.AddTalent();
            }

            Assert.That(applier.Scaled(GaugeType.Language, 5, tendency), Is.EqualTo(6));
            Assert.That(applier.Scaled(GaugeType.Art, 10, tendency), Is.EqualTo(10));
            tendency.AddTalent();
            Assert.That(applier.Scaled(GaugeType.Art, 10, tendency), Is.EqualTo(12));
            Assert.That(applier.Scaled(GaugeType.Mental, -5, tendency), Is.EqualTo(-6));
        }

        [Test]
        public void FreeSpiritLowersAbilityGain()
        {
            var applier = new EffectApplier(TestData.Rules());
            var tendency = new Tendency();
            for (var i = 0; i < 3; i++)
            {
                tendency.Move("free");
            }

            Assert.That(applier.Scaled(GaugeType.Language, 5, tendency), Is.EqualTo(4));
            Assert.That(applier.Scaled(GaugeType.Mental, 5, tendency), Is.EqualTo(6));
        }

        [Test]
        public void GaugesAreClamped()
        {
            var effects = new GaugeValues { language = 500, stamina = 500 };
            SchoolLifeSession session = NewSession(TestTables.Uniform(0, effects));
            ChooseFirstStudy(session);
            Assert.That(session.Gauges.Get(GaugeType.Language), Is.EqualTo(100));
            Assert.That(session.Gauges.Get(GaugeType.Stamina), Is.EqualTo(100));
        }

        [Test]
        public void FirstZeroMeansHospitalNextSlot()
        {
            SchoolLifeSession session = NewSession(TestTables.Uniform(0, new GaugeValues()));
            session.Gauges.Set(GaugeType.Stamina, 3);
            ChooseFirstStudy(session);
            Assert.That(session.IsEarlyEnded, Is.False);
            int money = session.Money;
            SlotStart hospital = session.BeginSlot();
            Assert.That(hospital.IsHospital, Is.True);
            Assert.That(session.Money, Is.EqualTo(money + TestData.Rules().allowance_per_slot[2]));
            session.ConfirmHospital();
            Assert.That(session.Gauges.Get(GaugeType.Stamina), Is.EqualTo(0 - 3 + 30));
        }

        [Test]
        public void TwoZerosInOneSlotEndEarly()
        {
            SchoolLifeSession session = NewSession(TestTables.Uniform(0, new GaugeValues()));
            session.Gauges.Set(GaugeType.Stamina, 3);
            session.Gauges.Set(GaugeType.Mental, 2);
            ChooseFirstStudy(session);
            Assert.That(session.IsEarlyEnded, Is.True);
        }

        [Test]
        public void FullRunRecords27Slots()
        {
            SchoolLifeSession session = NewSession(TestTables.Uniform(0, new GaugeValues { stamina = 5, mental = 5 }));
            while (!session.IsSchoolLifeComplete)
            {
                ChooseFirstStudy(session);
            }

            Assert.That(session.History.Count, Is.EqualTo(27));
            Assert.That(session.IsEarlyEnded, Is.False);
            session.Enroll("school_general_high");
            Assert.That(session.EnrolledSchoolId, Is.EqualTo("school_general_high"));
        }

        private static void ChooseFirstStudy(SchoolLifeSession session)
        {
            SlotStart slot = session.BeginSlot();
            session.Choose(slot.Affordable.Find(choice => choice.category == "study") ?? slot.Affordable[0]);
        }
    }
}
