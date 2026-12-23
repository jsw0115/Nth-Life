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
            Assert.That(system.PickForPlace(NthLife.Life.Place.Outing, "high", 10000000, 0).category,
                Is.EqualTo("outing"));
            Assert.That(system.PickForPlace(NthLife.Life.Place.Outing, "university", 10000000, 0).category,
                Is.EqualTo("outing"));
        }

        [Test]
        public void JobPrepChoicesExist()
        {
            ChoiceData[] job = TestData.Choices().choices.Where(choice => choice.stage == "jobprep").ToArray();
            Assert.That(job.Select(choice => choice.id), Is.EquivalentTo(new[]
            {
                "choice_job_certificate", "choice_job_rest_at_home", "choice_job_interview_study",
                "choice_job_suit", "choice_job_intern",
            }));
            Assert.That(job.All(choice => choice.id.StartsWith("choice_job_") && choice.weight == 1), Is.True);
            Assert.That(job.All(choice => choice.conditions.min_age == 19), Is.True);
            Assert.That(job.All(choice => choice.conditions.max_age == 60), Is.True);
            Assert.That(Find(job, "choice_job_interview_study").cost.money, Is.EqualTo(300_000));
            Assert.That(Find(job, "choice_job_suit").cost.money, Is.EqualTo(200_000));
            Assert.That(Find(job, "choice_job_certificate").cost.money, Is.EqualTo(30_000));
            Assert.That(Find(job, "choice_job_certificate").effects.technical, Is.EqualTo(15));
            Assert.That(Find(job, "choice_job_certificate").effects.mental, Is.EqualTo(-6));
            Assert.That(Find(job, "choice_job_rest_at_home").effects.stamina, Is.EqualTo(15));
            Assert.That(Find(job, "choice_job_intern").effects.stamina, Is.EqualTo(-10));
            Assert.That(Find(job, "choice_job_intern").cost.money, Is.EqualTo(0));
        }

        // 고교 자격증 공부는 미술 카드와 크기를 맞춰요 (91차 667).
        [Test]
        public void HighCertificateStudyGain()
        {
            ChoiceData study = TestData.Choices().choices.Single(c => c.id == "choice_high_certificate_study");
            Assert.That((study.effects.technical, study.effects.mental), Is.EqualTo((12, -6)));
        }

        [Test]
        public void OutingsExistForJobPrep()
        {
            var drafts = NthLife.Life.Outings.Drafts("jobprep");
            Assert.That(drafts.Count, Is.EqualTo(4));
            Assert.That(drafts.TrueForAll(d => d.id.StartsWith("choice_job_outing_") && d.stage == "jobprep"), Is.True);
            Assert.That(drafts.TrueForAll(d => d.conditions.min_age == 19 && d.conditions.max_age == 60), Is.True);
            var univ = NthLife.Life.Outings.Drafts("university");
            Assert.That(drafts.ConvertAll(d => d.cost.money), Is.EqualTo(univ.ConvertAll(d => d.cost.money)));
            Assert.That(drafts.ConvertAll(d => d.effects.mental), Is.EqualTo(univ.ConvertAll(d => d.effects.mental)));
        }

        private static ChoiceData Find(ChoiceData[] choices, string id) => System.Array.Find(choices, c => c.id == id);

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
