using System.Collections.Generic;
using NUnit.Framework;
using NthLife.DataModels;
using NthLife.Gauges;
using NthLife.Life;
using NthLife.Tests;

namespace NthLife.UI.Tests
{
    /// <summary>
    /// 화면에 보여 주는 칸 값도 칸 날수에 비례해요 (결정 390, 달력 개편 Task 2). 데이터 칸 수 검사도 여기 둬요.
    /// </summary>
    public sealed class SlotWeightUiTests
    {
        private const int Cost = 100000;

        private static SchoolLifeSession NewSession()
        {
            var effects = new GaugeValues { art = 10, stamina = -4 };
            var session = new SchoolLifeSession(TestTables.Uniform(Cost, effects), TestData.Schools(), TestData.Rules(),
                new FakeRandom());
            session.Start(2, "male", TestData.GeneralHigh);
            return session;
        }

        private static ChoiceCardData ArtsCard(PrototypePresenter presenter, SlotStart slot)
        {
            List<ChoiceCardData> cards = presenter.Choice(slot, pick => { }, () => { }).Cards;
            return cards.Find(card => card.CategoryKey == "arts");
        }

        [Test]
        public void ChoicePreview()
        {
            SchoolLifeSession session = NewSession();
            var presenter = new PrototypePresenter(session, TestData.Rules(), TestData.Schools());
            SlotStart first = session.BeginSlot();
            ChoiceCardData spring = ArtsCard(presenter, first);
            Assert.That(spring.Effect, Does.Contain("+10").And.Contain("−4"));
            Assert.That(spring.Cost, Is.EqualTo(UiText.Won(SlotWeight.Preview(Cost, 0))));
            session.Choose(first.Affordable.Find(choice => choice.category == "arts"));

            ChoiceCardData summer = ArtsCard(presenter, session.BeginSlot());
            Assert.That(summer.Effect, Does.Contain("+5").And.Contain("−2"), "여름 칸(62일)은 반쯤이에요");
            Assert.That(summer.Cost, Is.EqualTo(UiText.Won(SlotWeight.Preview(Cost, 1))));
        }

        [Test]
        public void DataCheckRefusesADifferentSlotCount()
        {
            PrototypeRulesData rules = TestData.Rules();
            Assert.That(PrototypeDataCheck.Validate(TestData.Choices(), TestData.Schools(), rules), Is.Null);
            rules.slots_per_year = GameCalendar.SlotsPerYear - 1;
            string error = PrototypeDataCheck.Validate(TestData.Choices(), TestData.Schools(), rules);
            Assert.That(error, Does.Contain("칸 수"));
        }
    }
}
