using System;
using System.Linq;
using NUnit.Framework;
using NthLife.Life;

namespace NthLife.Tests
{
    /// <summary>
    /// 합격률·월급 규칙과 회사 6곳 (구현 계획 Task 3, 면접 설계 2·3·5장, 고교 초안 6장, 인생전체 2-4).
    /// 기대값은 sim_high.py의 interview_cases와 life_calc.py의 신입 월급이에요 (R14).
    /// </summary>
    public sealed class HiringRulesTests
    {
        private static HireProfile Profile(string university, int ability, int careerYears, int cert, bool voc,
            bool major, bool developer)
        {
            return new HireProfile
            {
                Career = developer ? Career.Developer : Career.Office,
                Education = university == "none" ? Education.HighSchool : Education.University,
                UniversityGrade = university == "none" ? null : university,
                MajorMatch = major,
                VocationalPreferred = voc,
                Ability = ability,
                CareerYears = careerYears,
                Certificates = cert,
            };
        }

        // 회사, 대학, 능력치, 경력, 자격증, 우대, 지식 맞음, 지식 틀림, 성향 맞음, 성향 틀림, 코딩(-1 없음), 전공, 표시, 최종
        [TestCase("S", "S", 80, 0, 0, false, 4, 0, 1, 0, 80, true, 37, 56)]
        [TestCase("A", "B", 70, 0, 0, false, 3, 1, 1, 0, 80, true, 35, 47)]
        [TestCase("C", "C", 50, 0, 0, false, 2, 1, 0, 1, 80, true, 61, 64)]
        [TestCase("E", "E", 30, 0, 0, false, 1, 1, 0, 1, 80, true, 82, 81)]
        [TestCase("D", "none", 75, 0, 2, true, 1, 1, 1, 0, -1, false, 81, 85)]
        [TestCase("B", "none", 75, 0, 3, true, 3, 0, 1, 0, -1, false, 44, 59)]
        [TestCase("S", "A", 85, 5, 0, false, 4, 0, 1, 0, 90, true, 45, 64)]
        [TestCase("A", "C", 70, 3, 1, false, 3, 1, 1, 0, 50, false, 28, 40)]
        [TestCase("C", "none", 60, 0, 0, false, 2, 1, 0, 1, -1, false, 42, 45)]
        public void ShownAndFinalMatchSimHigh(string company, string university, int ability, int careerYears,
            int cert, bool voc, int known, int wrong, int match, int miss, int coding, bool major, int shown,
            int final)
        {
            HireProfile profile = Profile(university, ability, careerYears, cert, voc, major, coding >= 0);
            int? codingScore = coding >= 0 ? coding : (int?)null;
            var tally = new AnswerTally
            {
                KnownRight = known,
                KnownWrong = wrong,
                StyleMatch = match,
                StyleMiss = miss,
            };

            int shownRate = HiringRules.ShownRate(profile, company, codingScore);

            Assert.That(shownRate, Is.EqualTo(shown));
            Assert.That(HiringRules.FinalRate(shownRate, tally), Is.EqualTo(final));
        }

        [Test]
        public void NewBonusesAddAndClamp()
        {
            HireProfile first = Profile("S", 80, 0, 0, false, true, true);
            Assert.That(HiringRules.ShownRate(first, "S", 80), Is.EqualTo(37));
            first.GradeA = true;
            first.PartTimeYear = true;
            Assert.That(HiringRules.ShownRate(first, "S", 80), Is.EqualTo(41), "학점 A +2, 알바 휴학 경력 +2");
            first.GradeA = false;
            first.PartTimeYear = false;
            first.InterviewStudy = true;
            first.Suit = true;
            Assert.That(HiringRules.ShownRate(first, "S", 80), Is.EqualTo(40));

            HireProfile office = Profile("S", 50, 0, 0, false, false, false);
            int plain = HiringRules.ShownRate(office, "S", null);
            office.PracticeLevel = 3;
            Assert.That(HiringRules.ShownRate(office, "S", null), Is.EqualTo(plain + 3));

            HireProfile developer = Profile("S", 50, 0, 0, false, false, true);
            int noPractice = HiringRules.ShownRate(developer, "S", null);
            developer.PracticeLevel = 3;
            Assert.That(HiringRules.ShownRate(developer, "S", null), Is.EqualTo(noPractice));
        }

        [Test]
        public void ShownRateStaysBetweenOneAndNinetyFive()
        {
            HireProfile best = Profile("S", 100, 10, 3, true, true, false);
            best.InterviewStudy = true;
            best.Suit = true;
            best.PracticeLevel = 3;
            Assert.That(HiringRules.ShownRate(best, "E", null), Is.EqualTo(HiringRules.MaxRate));

            HireProfile worst = Profile("none", 0, 0, 0, false, false, true);
            Assert.That(HiringRules.ShownRate(worst, "S", 0), Is.EqualTo(HiringRules.MinRate));
            Assert.That(HiringRules.FinalRate(1, new AnswerTally { KnownWrong = 4 }), Is.EqualTo(1));
            Assert.That(HiringRules.FinalRate(95, new AnswerTally { KnownRight = 4 }), Is.EqualTo(95));
        }

        [Test]
        public void CareerBonusCountsInternAndCaps()
        {
            HireProfile intern = Profile("C", 50, 0, 0, false, false, false);
            int none = HiringRules.ShownRate(intern, "C", null);
            intern.Intern = true;
            Assert.That(HiringRules.ShownRate(intern, "C", null), Is.EqualTo(none + 2));
            intern.CareerYears = 9;
            Assert.That(HiringRules.ShownRate(intern, "C", null), Is.EqualTo(none + 10));
        }

        [Test]
        public void CodingScorePracticeCapsAt100()
        {
            Assert.That(HiringRules.CodingScore(95, 3), Is.EqualTo(100));
            Assert.That(HiringRules.CodingScore(60, 2), Is.EqualTo(70));
            Assert.That(HiringRules.CodingScore(60, 0), Is.EqualTo(60));
        }

        [TestCase(80, 6)]
        [TestCase(75, 5)]
        [TestCase(52, 0)]
        [TestCase(53, 1)]
        [TestCase(30, -4)]
        public void AdjustUsesBankersRounding(int value, int expected)
        {
            Assert.That(HiringRules.Adjust(value), Is.EqualTo(expected));
        }

        [TestCase("S", 5, 5)]
        [TestCase("A", 4, 5)]
        [TestCase("B", 4, 4)]
        [TestCase("C", 3, 4)]
        [TestCase("D", 3, 3)]
        [TestCase("E", 2, 3)]
        public void InterviewShapeFollowsGrade(string grade, int options, int questions)
        {
            Assert.That(HiringRules.OptionCount(grade), Is.EqualTo(options));
            Assert.That(HiringRules.InterviewQuestions(grade), Is.EqualTo(questions));
            Assert.That(HiringRules.KnowledgeDifficulties(grade).Count, Is.EqualTo(questions - 1));
        }

        [Test]
        public void DifficultiesFollowGrade()
        {
            Assert.That(HiringRules.KnowledgeDifficulties("S"), Is.EqualTo(new[] { "hard", "hard", "hard", "hard" }));
            Assert.That(HiringRules.KnowledgeDifficulties("A"),
                Is.EqualTo(new[] { "hard", "hard", "normal", "normal" }));
            Assert.That(HiringRules.KnowledgeDifficulties("B"), Is.EqualTo(new[] { "normal", "normal", "normal" }));
            Assert.That(HiringRules.KnowledgeDifficulties("C"), Is.EqualTo(new[] { "normal", "normal", "easy" }));
            Assert.That(HiringRules.KnowledgeDifficulties("D"), Is.EqualTo(new[] { "easy", "easy" }));
            Assert.That(HiringRules.KnowledgeDifficulties("E"), Is.EqualTo(new[] { "easy", "easy" }));
            Assert.That("SABCDE".Select(g => HiringRules.CompanyDifficulty(g.ToString())),
                Is.EqualTo(new[] { "hard", "hard", "normal", "normal", "easy", "easy" }));
            Assert.That(HiringRules.CodingDifficulty("B"), Is.EqualTo(HiringRules.CompanyDifficulty("B")));
        }

        [Test]
        public void UnknownGradeThrows()
        {
            Assert.Throws<ArgumentException>(() => HiringRules.BaseRate("F"));
            Assert.Throws<ArgumentException>(() => HiringRules.OptionCount("X"));
            Assert.Throws<ArgumentException>(() => HiringRules.CompanyMultiplier(""));
        }

        [Test]
        public void HighSchoolLocksSAndA()
        {
            Assert.That(HiringRules.LockedForFirstJob(Education.HighSchool, "S", 0), Is.True);
            Assert.That(HiringRules.LockedForFirstJob(Education.HighSchool, "A", 2), Is.True);
            Assert.That(HiringRules.LockedForFirstJob(Education.HighSchool, "B", 0), Is.False);
            Assert.That(HiringRules.LockedForFirstJob(Education.HighSchool, "S", 3), Is.False);
            Assert.That(HiringRules.LockedForFirstJob(Education.JuniorCollege, "S", 0), Is.False);
            Assert.That(HiringRules.LockedForFirstJob(Education.University, "A", 0), Is.False);
        }

        [Test]
        public void StartingPayFollowsEducation()
        {
            Assert.That(HiringRules.StartingPay("C", Education.University, "C"), Is.EqualTo(2951916));
            Assert.That(HiringRules.StartingPay("C", Education.HighSchool, null), Is.EqualTo(2683560));
            Assert.That(HiringRules.StartingPay("S", Education.University, "S"), Is.EqualTo(5367120));
            Assert.That(HiringRules.StartingPay("A", Education.University, "A"), Is.EqualTo(4371966));
            Assert.That(HiringRules.StartingPay("E", Education.JuniorCollege, null), Is.EqualTo(2236300));
        }

        [Test]
        public void FirstPromotionTakesLongerWithoutDegree()
        {
            Assert.That(HiringRules.FirstPromotionYears(Education.University), Is.EqualTo(4));
            Assert.That(HiringRules.FirstPromotionYears(Education.JuniorCollege), Is.EqualTo(5));
            Assert.That(HiringRules.FirstPromotionYears(Education.HighSchool), Is.EqualTo(6));
        }

        [Test]
        public void CompaniesMatchContentList()
        {
            string[] names = { "큰별그룹", "반짝랩스", "든든공단", "다솜테크", "꿈틀소프트", "골목상사" };
            string[] kinds = { "대기업", "성장한 스타트업", "공기업", "중견기업", "작은 스타트업", "작은 회사" };
            string[] styles = { "cooperation", "challenge", "stability", "cooperation", "challenge", "stability" };
            Assert.That(Companies.All.Count, Is.EqualTo(6));
            Assert.That(Companies.All.Select(c => c.Grade), Is.EqualTo(new[] { "S", "A", "B", "C", "D", "E" }));
            Assert.That(Companies.All.Select(c => c.Name), Is.EqualTo(names));
            Assert.That(Companies.All.Select(c => c.Kind), Is.EqualTo(kinds));
            Assert.That(Companies.All.Select(c => c.Style), Is.EqualTo(styles));
            Assert.That(Companies.All.All(c => !string.IsNullOrEmpty(c.Hint)), Is.True);
            Assert.That(Companies.Of("B").Name, Is.EqualTo("든든공단"));
            Assert.Throws<ArgumentException>(() => Companies.Of("F"));
        }
    }
}
