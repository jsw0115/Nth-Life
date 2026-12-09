using System.Collections.Generic;
using NUnit.Framework;
using NthLife.DataModels;
using NthLife.Gauges;
using NthLife.Life;

namespace NthLife.Tests
{
    /// <summary>
    /// 기술 설계 7-2 "보기 구성", "돈 부족", "경고".
    /// </summary>
    public sealed class ChoiceSystemTests
    {
        [Test]
        public void OptionsAreOnePerCategoryFromCurrentStage()
        {
            var system = new ChoiceSystem(TestData.Choices(), TestData.Rules(), new FakeRandom(0.99, 0.5, 0.1));
            List<ChoiceData> options = system.DrawOptions("high");
            Assert.That(options.ConvertAll(choice => choice.category), Is.EqualTo(new[] { "study", "play", "arts" }));
            Assert.That(options.TrueForAll(choice => choice.stage == "high"), Is.True);
        }

        [Test]
        public void FallbackWhenNothingAffordable()
        {
            ChoiceTable table = TestTables.Uniform(10000, new GaugeValues());
            var system = new ChoiceSystem(table, TestData.Rules(), new FakeRandom());
            List<ChoiceData> affordable = system.Affordable(system.DrawOptions("high"), 0, 0);
            Assert.That(affordable.Count, Is.EqualTo(1));
            Assert.That(affordable[0].title, Is.EqualTo("집에서 쉬기"));
            Assert.That(affordable[0].effects.stamina, Is.EqualTo(15));
        }

        [Test]
        public void AffordableWithLongMoney()
        {
            ChoiceTable table = TestTables.Uniform(10000, new GaugeValues());
            var system = new ChoiceSystem(table, TestData.Rules(), new FakeRandom());
            List<ChoiceData> options = system.DrawOptions("high");
            Assert.That(options.TrueForAll(choice => choice.cost.money > 0), Is.True);
            Assert.That(system.Affordable(options, 3_000_000_000L, 0), Is.EqualTo(options));
            List<ChoiceData> none = system.Affordable(options, 0L, 0);
            Assert.That(none.Count, Is.EqualTo(1));
            Assert.That(none[0].id, Is.EqualTo(Places.FallbackId), "돈이 0이면 집에서 쉬기뿐이에요");
        }

        [Test]
        public void OutingsAreAvailableInHighStage()
        {
            var system = new ChoiceSystem(TestData.Choices(), TestData.Rules(), new FakeRandom());
            ChoiceData pick = system.PickForPlace(Place.Outing, "high", 100000, 0);
            Assert.That(pick.id, Is.Not.EqualTo(Places.FallbackId));
            Assert.That(pick.category, Is.EqualTo("outing"));
        }

        [TestCase(29, true)]
        [TestCase(30, false)]
        public void ForcedRestBelowWarning(int lowest, bool expected)
        {
            var system = new ChoiceSystem(TestData.Choices(), TestData.Rules(), new FakeRandom());
            var gauges = new GaugeSet(10, 80);
            gauges.Set(GaugeType.Mental, lowest);
            Assert.That(system.NeedsForcedRest(gauges), Is.EqualTo(expected));
        }
    }
}
