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
        public void HighSchoolDataHasThreeYearsAndHighChoices()
        {
            PrototypeRulesData rules = TestData.Rules();
            Assert.That(rules.years, Is.EqualTo(3));
            Assert.That(rules.elementary_years, Is.EqualTo(0));
            Assert.That(rules.tendency_stage, Is.EqualTo("high"));
            ChoiceData[] high = TestData.Choices().choices.Where(choice => choice.stage == "high").ToArray();
            Assert.That(high.Length, Is.EqualTo(19));
            foreach (string category in new[] { "study", "play", "arts" })
            {
                Assert.That(high.Any(choice => choice.category == category), Is.True, category);
            }
        }

        [Test]
        public void UniversityChoicesCoverEveryCategory()
        {
            ChoiceData[] univ = TestData.Choices().choices.Where(choice => choice.stage == "university").ToArray();
            Assert.That(univ.Length, Is.EqualTo(13));
            Assert.That(univ.All(choice => choice.id.StartsWith("choice_univ_")), Is.True);
            foreach (string category in new[] { "study", "play", "arts" })
            {
                Assert.That(univ.Any(choice => choice.category == category), Is.True, category);
            }

            ChoiceData job = univ.First(choice => choice.id == "choice_univ_part_time");
            Assert.That(job.earn_money, Is.EqualTo(1000000));
            Assert.That(job.effects.stamina, Is.EqualTo(-5));
            Assert.That(job.conditions.min_age, Is.EqualTo(19));
            Assert.That(job.conditions.max_age, Is.EqualTo(22));
        }

        [Test]
        public void OutingsExistForBothStages()
        {
            var system = new NthLife.Life.ChoiceSystem(TestData.Choices(), TestData.Rules(), new FakeRandom());
            Assert.That(system.PickForPlace(NthLife.Life.Place.Outing, "high", 10000000).category, Is.EqualTo("outing"));
            Assert.That(system.PickForPlace(NthLife.Life.Place.Outing, "university", 10000000).category,
                Is.EqualTo("outing"));
        }

        [Test]
        public void HighSchoolHasNoPartTime()
        {
            ChoiceData[] high = TestData.Choices().choices.Where(choice => choice.stage == "high").ToArray();
            Assert.That(high.Any(choice => choice.id == "choice_high_part_time"), Is.False);
            Assert.That(high.Length, Is.EqualTo(19));
        }

        [Test]
        public void SchoolsAndRulesMatchDraft()
        {
            Assert.That(TestData.Schools().schools.Length, Is.EqualTo(6));
            PrototypeRulesData rules = TestData.Rules();
            Assert.That(rules.start_survival, Is.EqualTo(80));
            Assert.That(rules.warning_threshold, Is.EqualTo(30));
            Assert.That(rules.allowance_per_slot.Length, Is.EqualTo(5));
            Assert.That(rules.zero_limit, Is.EqualTo(2));
            Assert.That(rules.start_money_by_tier, Is.EqualTo(new[] { 1000000, 1500000, 2000000, 3000000, 4000000 }));
        }

        [Test]
        public void UniversitiesHaveSixGradesAndFourMajors()
        {
            UniversityTable table = TestData.Universities();
            Assert.That(table.universities.Length, Is.EqualTo(7));
            Assert.That(table.universities.Where(u => !u.junior).Select(u => u.grade),
                Is.EquivalentTo(new[] { "S", "A", "B", "C", "D", "E" }));
            Assert.That(table.universities.Count(u => u.junior), Is.EqualTo(1));
            Assert.That(table.majors.Select(m => m.id), Is.EqualTo(new[]
            {
                "major_engineering", "major_natural_science", "major_humanities", "major_arts",
            }));
            Assert.That(table.majors.Select(m => m.track), Is.EqualTo(new[] { "science", "science", "humanities", "arts" }));
        }

        [Test]
        public void MissingEffectFieldIsZero()
        {
            ChoiceData reading = TestData.Choices().choices.First(choice => choice.id == "choice_high_reading");
            Assert.That(reading.effects.language, Is.EqualTo(6));
            Assert.That(reading.effects.math_science, Is.EqualTo(0));
        }
    }
}
