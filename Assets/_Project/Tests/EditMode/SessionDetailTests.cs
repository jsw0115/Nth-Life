using NUnit.Framework;
using NthLife.DataModels;
using NthLife.Gauges;
using NthLife.Life;

namespace NthLife.Tests
{
    /// <summary>
    /// 기술 설계 7-2의 규칙 가운데 SessionRuleTests가 다루지 않는 경계와 경로예요.
    /// </summary>
    public sealed class SessionDetailTests
    {
        private const int Tier = 2;

        private static SchoolLifeSession NewSession(ChoiceTable table)
        {
            var session = new SchoolLifeSession(table, TestData.Schools(), TestData.RulesWithoutStartMoney(), new FakeRandom());
            session.Start(Tier, "male", TestData.GeneralHigh);
            return session;
        }

        [Test]
        public void AllowanceAddedAndCostPaid()
        {
            SchoolLifeSession session = NewSession(TestTables.Uniform(30000, new GaugeValues()));
            SlotStart slot = session.BeginSlot();
            // 용돈과 비용은 칸 날수에 비례하고 돈 나머지 하나를 같이 써요 (결정 390).
            int carry = 0;
            int allowance = SlotWeight.ApplyMoney(TestData.Rules().allowance_per_slot[Tier], 0, ref carry);
            Assert.That(session.Money, Is.EqualTo(allowance));
            session.Choose(slot.Affordable[0]);
            Assert.That(session.Money, Is.EqualTo(allowance + SlotWeight.ApplyMoney(-30000, 0, ref carry)));
        }

        [Test]
        public void UnaffordableChoiceThrowsAndFallbackIsPlay()
        {
            int tooMuch = TestData.Rules().allowance_per_slot[Tier] + 1;
            SchoolLifeSession session = NewSession(TestTables.Uniform(tooMuch, new GaugeValues()));
            SlotStart slot = session.BeginSlot();
            Assert.That(slot.Affordable.Count, Is.EqualTo(1));
            Assert.That(slot.Affordable[0].title, Is.EqualTo("집에서 쉬기"));
            Assert.That(slot.Affordable[0].category, Is.EqualTo("play"));
            Assert.Throws<System.ArgumentException>(() => session.Choose(slot.Options[0]));
            session.Choose(slot.Affordable[0]);
            Assert.That(session.Gauges.Get(GaugeType.Stamina), Is.EqualTo(80 - 3 + 15));
        }

        [Test]
        public void PlayMovesTendencyDownAndArtsAddsTalent()
        {
            SchoolLifeSession session = NewSession(TestTables.Uniform(0, new GaugeValues()));
            ChooseCategory(session, "arts");
            int talent = session.Tendency.TalentCount;
            ChooseCategory(session, "play");
            ChooseCategory(session, "arts");
            Assert.That(session.Tendency.Score, Is.EqualTo(-1));
            Assert.That(talent, Is.EqualTo(1));
            Assert.That(session.Tendency.TalentCount, Is.EqualTo(2));
        }

        [Test]
        public void PartTimeJobAddsMoney()
        {
            ChoiceTable table = TestTables.Uniform(0, new GaugeValues { stamina = -6 });
            table.choices[1].earn_money = 412800;
            SchoolLifeSession session = NewSession(table);
            int carry = 0; // 칸 날수 비례 (결정 390)
            int allowance = SlotWeight.ApplyMoney(TestData.Rules().allowance_per_slot[Tier], 0, ref carry);
            ChooseCategory(session, "play");
            Assert.That(session.Money, Is.EqualTo(allowance + SlotWeight.ApplyMoney(412800, 0, ref carry)));
            Assert.That(session.Gauges.Get(GaugeType.Stamina), Is.EqualTo(80 - 3 - 6));
        }

        [TestCase(2, 5)]
        [TestCase(3, 6)]
        [TestCase(-2, 5)]
        [TestCase(-3, 4)]
        public void TendencyThresholdBoundary(int score, int expected)
        {
            var tendency = new Tendency();
            for (var i = 0; i < System.Math.Abs(score); i++)
            {
                tendency.Move(score > 0 ? "diligent" : "free");
            }

            int scaled = new EffectApplier(TestData.Rules()).Scaled(GaugeType.Language, 5, tendency);
            Assert.That(scaled, Is.EqualTo(expected));
        }

        [Test]
        public void SecondZeroInLaterSlotEndsEarly()
        {
            SchoolLifeSession session = NewSession(TestTables.Uniform(0, new GaugeValues()));
            session.Gauges.Set(GaugeType.Stamina, 3);
            ChooseCategory(session, "study");
            SlotStart hospital = session.BeginSlot();
            Assert.That(hospital.Options, Is.Empty);
            session.ConfirmHospital();
            Assert.That(session.IsEarlyEnded, Is.False);
            session.Gauges.Set(GaugeType.Mental, 2);
            ChooseCategory(session, "study");
            Assert.That(session.IsEarlyEnded, Is.True);
        }

        [Test]
        public void HighestAbilityKeepsFirstOnTie()
        {
            SchoolLifeSession session = NewSession(TestTables.Uniform(0, new GaugeValues { highest_ability = 5 }));
            ChooseCategory(session, "study");
            Assert.That(session.Gauges.Get(GaugeType.Language), Is.EqualTo(15));
            Assert.That(session.Gauges.Get(GaugeType.MathScience), Is.EqualTo(10));
            session.Gauges.Set(GaugeType.Coding, 30);
            session.Gauges.Set(GaugeType.Art, 30);
            Assert.That(session.Gauges.HighestAbility(), Is.EqualTo(GaugeType.Coding));
        }

        private static void ChooseCategory(SchoolLifeSession session, string category)
        {
            SlotStart slot = session.BeginSlot();
            session.Choose(slot.Affordable.Find(choice => choice.category == category));
        }
    }
}
