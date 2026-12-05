using System;
using System.Linq;
using NUnit.Framework;
using NthLife.DataModels;
using NthLife.Life;

namespace NthLife.Tests
{
    /// <summary>
    /// 대학 지원 범위와 합격률 (결정 254·268, 결정 316, MVP 수치 초안 6-1).
    /// </summary>
    public sealed class UniversitySystemTests
    {
        private static UniversitySystem Make() => new UniversitySystem(TestData.Universities());

        private static UniversityData Univ(string grade) =>
            TestData.Universities().universities.First(u => u.grade == grade && !u.junior);

        private static string[] Grades(UniversitySystem system, string mine) =>
            system.Applicable(mine).Select(u => u.grade).ToArray();

        [Test]
        public void ApplicableIsMyGradeAndBelowPlusOneAbove()
        {
            UniversitySystem system = Make();
            Assert.That(Grades(system, "B"), Is.EquivalentTo(new[] { "A", "B", "C", "D", "E" }));
            Assert.That(Grades(system, "S"), Is.EquivalentTo(new[] { "S", "A", "B", "C", "D", "E" }));
            Assert.That(Grades(system, "E"), Is.EquivalentTo(new[] { "D", "E" }));
        }

        [Test]
        public void JuniorCollegeIsNeverInApplicableButAlwaysAvailable()
        {
            UniversitySystem system = Make();
            Assert.That(system.Applicable("E").Any(u => u.junior), Is.False);
            Assert.That(system.JuniorCollege.junior, Is.True);
        }

        [Test]
        public void OddsByRelativeGrade()
        {
            UniversitySystem system = Make();
            Assert.That(UniversitySystem.Odds("B", Univ("C"), 0, 0), Is.EqualTo(85));
            Assert.That(UniversitySystem.Odds("B", Univ("B"), 0, 0), Is.EqualTo(60));
            Assert.That(UniversitySystem.Odds("B", Univ("A"), 0, 0), Is.EqualTo(25));
            Assert.That(UniversitySystem.Odds("E", system.JuniorCollege, 0, 0), Is.EqualTo(85));
        }

        [Test]
        public void OddsAddBonusAndAnswerAdjustAndClamp()
        {
            Assert.That(UniversitySystem.Odds("B", Univ("A"), 5, 0), Is.EqualTo(30));
            Assert.That(UniversitySystem.Odds("B", Univ("C"), 5, 8), Is.EqualTo(95));
            Assert.That(UniversitySystem.Odds("E", Univ("D"), 0, -40), Is.EqualTo(1));
        }

        [Test]
        public void OddsForUnreachableGradeThrows()
        {
            Assert.Throws<ArgumentException>(() => UniversitySystem.Odds("B", Univ("S"), 0, 0));
        }

        [Test]
        public void BonusOnlyForSameTrack()
        {
            var scienceHigh = new SchoolData { college_bonus = new CollegeBonusData { track = "science", percent = 3 } };
            var general = new SchoolData();
            MajorData[] majors = TestData.Universities().majors;
            MajorData engineering = majors.First(m => m.id == "major_engineering");
            MajorData humanities = majors.First(m => m.id == "major_humanities");
            Assert.That(UniversitySystem.Bonus(scienceHigh, engineering), Is.EqualTo(3));
            Assert.That(UniversitySystem.Bonus(scienceHigh, humanities), Is.EqualTo(0));
            Assert.That(UniversitySystem.Bonus(general, engineering), Is.EqualTo(0));
        }

        [Test]
        public void AdmitUsesRandomBelowOdds()
        {
            Assert.That(UniversitySystem.Admit(60, new FakeRandom(0.59)), Is.True);
            Assert.That(UniversitySystem.Admit(60, new FakeRandom(0.60)), Is.False);
        }
    }
}
