using System.Linq;
using NUnit.Framework;
using NthLife.DataModels;

namespace NthLife.Tests
{
    /// <summary>
    /// 기술 설계 7-2 "데이터 읽기".
    /// </summary>
    public sealed class DataLoadTests
    {
        [Test]
        public void ChoicesHave28RowsSplitByStage()
        {
            ChoiceTable table = TestData.Choices();
            Assert.That(table.choices.Length, Is.EqualTo(28));
            Assert.That(table.choices.Count(choice => choice.stage == "elementary"), Is.EqualTo(10));
            Assert.That(table.choices.Count(choice => choice.stage == "middle"), Is.EqualTo(18));
        }

        [Test]
        public void SchoolsAndRulesMatchDraft()
        {
            Assert.That(TestData.Schools().schools.Length, Is.EqualTo(5));
            PrototypeRulesData rules = TestData.Rules();
            Assert.That(rules.start_survival, Is.EqualTo(80));
            Assert.That(rules.warning_threshold, Is.EqualTo(30));
            Assert.That(rules.allowance_per_slot.Length, Is.EqualTo(5));
            Assert.That(rules.zero_limit, Is.EqualTo(2));
        }

        [Test]
        public void MissingEffectFieldIsZero()
        {
            ChoiceData reading = TestData.Choices().choices.First(choice => choice.id == "choice_elem_reading");
            Assert.That(reading.effects.language, Is.EqualTo(6));
            Assert.That(reading.effects.math_science, Is.EqualTo(0));
        }
    }
}
