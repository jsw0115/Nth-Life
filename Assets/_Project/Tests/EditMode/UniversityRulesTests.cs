using System;
using System.Linq;
using NUnit.Framework;
using NthLife.DataModels;
using NthLife.Gauges;
using NthLife.Life;

namespace NthLife.Tests
{
    /// <summary>
    /// 대학 규칙 값, 전공 공부 보기, 학자금 장부 (대학 4년 설계 4-4~4-6, 구현 계획 Task 4). 모든 값은 초안이에요.
    /// </summary>
    public sealed class UniversityRulesTests
    {
        private static UniversityData University(string grade) =>
            TestData.Universities().universities.First(u => u.grade == grade && !u.junior);

        private static MajorData Major(string id) => TestData.Universities().majors.First(m => m.id == id);

        [TestCase(0, 3000000)]
        [TestCase(1, 2200000)]
        [TestCase(2, 1800000)]
        [TestCase(3, 500000)]
        [TestCase(4, 0)]
        public void ScholarshipPerTermIsHalfOfYearly(int tier, int expected)
        {
            Assert.That(UniversityRules.ScholarshipPerTerm(tier), Is.EqualTo(expected));
        }

        [Test]
        public void ScholarshipRejectsUnknownTier()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => UniversityRules.ScholarshipPerTerm(5));
            Assert.Throws<ArgumentOutOfRangeException>(() => UniversityRules.ScholarshipPerTerm(-1));
        }

        [Test]
        public void MajorStudyScalesWithGrade()
        {
            ChoiceData top = UniversityRules.MajorStudy(University("S"), Major("major_engineering"));
            Assert.That(top.effects.coding, Is.EqualTo(6));
            Assert.That(top.effects.mental, Is.EqualTo(-4));
            ChoiceData low = UniversityRules.MajorStudy(University("E"), Major("major_engineering"));
            Assert.That(low.effects.coding, Is.EqualTo(3));
            Assert.That(low.effects.mental, Is.EqualTo(-2));
            Assert.That(UniversityRules.MajorStudy(University("D"), Major("major_natural_science")).effects.math_science,
                Is.EqualTo(3));
        }

        [Test]
        public void MajorStudyAbilityFollowsMajor()
        {
            Assert.That(UniversityRules.MajorStudy(University("B"), Major("major_humanities")).effects.language, Is.EqualTo(4));
            Assert.That(UniversityRules.MajorStudy(University("A"), Major("major_arts")).effects.art, Is.EqualTo(5));
        }

        [Test]
        public void JuniorCollegeStudiesLikeGradeE()
        {
            UniversityData junior = TestData.Universities().universities.First(u => u.junior);
            ChoiceData study = UniversityRules.MajorStudy(junior, Major("major_engineering"));
            Assert.That(study.effects.coding, Is.EqualTo(3));
            Assert.That(study.effects.mental, Is.EqualTo(-2));
        }

        [Test]
        public void MajorStudyIsAtCampus()
        {
            ChoiceData study = UniversityRules.MajorStudy(University("C"), Major("major_arts"));
            Assert.That(Places.Of(study), Is.EqualTo(Place.School));
            Assert.That(study.id, Is.EqualTo("choice_univ_major_reading"));
            Assert.That(study.category, Is.EqualTo("study"));
            Assert.That(study.stage, Is.EqualTo("university"));
            Assert.That(study.weight, Is.EqualTo(2));
        }

        [TestCase("S", "major_engineering")]
        [TestCase("E", "major_arts")]
        [TestCase("B", "major_humanities")]
        public void SeasonalMatchesMajorStudy(string grade, string majorId)
        {
            ChoiceData study = UniversityRules.MajorStudy(University(grade), Major(majorId));
            ChoiceData seasonal = UniversityRules.SeasonalTerm(University(grade), Major(majorId));
            foreach (GaugeType type in Enum.GetValues(typeof(GaugeType)))
            {
                Assert.That(seasonal.effects.Get(type), Is.EqualTo(study.effects.Get(type)), type.ToString());
            }

            Assert.That(seasonal.cost.money, Is.EqualTo(1750000));
            Assert.That(UniversityRules.SeasonalCost, Is.EqualTo(1750000));
            Assert.That(seasonal.earn_money, Is.EqualTo(0));
            Assert.That(seasonal.id, Is.EqualTo("choice_univ_seasonal"));
            Assert.That(seasonal.id, Is.EqualTo(UniversityRules.SeasonalTermId));
            Assert.That(seasonal.stage, Is.EqualTo("university"));
            Assert.That(seasonal.category, Is.EqualTo("study"));
            Assert.That(Places.Of(seasonal), Is.EqualTo(Place.School), "계절학기는 캠퍼스에서 들어요");
        }

        [Test]
        public void SeasonalOfJuniorCollegeStudiesLikeGradeE()
        {
            UniversityData junior = TestData.Universities().universities.First(u => u.junior);
            ChoiceData seasonal = UniversityRules.SeasonalTerm(junior, Major("major_engineering"));
            Assert.That(seasonal.effects.coding, Is.EqualTo(3));
            Assert.That(seasonal.effects.mental, Is.EqualTo(-2));
        }

        [Test]
        public void LoanLedgerAccumulates()
        {
            var ledger = new LoanLedger();
            ledger.Borrow(3500000);
            ledger.Borrow(3500000);
            Assert.That(ledger.Borrowed, Is.EqualTo(7000000));
            Assert.That(ledger.Rate, Is.EqualTo(0.017).Within(1e-9));
            Assert.Throws<ArgumentOutOfRangeException>(() => ledger.Borrow(-1));
            Assert.That(ledger.Borrowed, Is.EqualTo(7000000));
        }
    }
}
