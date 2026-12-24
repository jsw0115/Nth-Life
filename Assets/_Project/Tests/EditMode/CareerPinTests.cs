using NthLife.Characters;
using NthLife.Gauges;
using NthLife.Life;
using NUnit.Framework;

namespace NthLife.Tests
{
    /// <summary>
    /// 개발자·회사원의 직급·시험·옷·엔딩·사건 수를 지금 값 그대로 못박아요 (게시판 13). 직업 표로 옮겨도 하나도 안 바뀌어야 해요.
    /// 값은 표에서 읽지 않고 여기에 적어요.
    /// </summary>
    public sealed class CareerPinTests
    {
        [TestCase(Career.Developer, WorkTrack.None, "신입 주니어 시니어 테크리드 CTO", "1 1.25 1.5 1.9 3", 5)]
        [TestCase(Career.Developer, WorkTrack.Tech, "신입 주니어 시니어 테크리드 CTO", "1 1.25 1.5 1.9 3", 5)]
        [TestCase(Career.Developer, WorkTrack.Management, "신입 주니어 시니어 팀장 본부장 대표", "1 1.25 1.5 1.9 2.4 3", 6)]
        [TestCase(Career.Office, WorkTrack.None, "사원 대리 과장 부장 이사", "1 1.25 1.5 1.9 2.4", 5)]
        public void RanksAndPay(Career career, WorkTrack track, string ranks, string pay, int top)
        {
            Assert.That(WorkRules.TopLevelOf(career, track), Is.EqualTo(top));
            string[] names = ranks.Split(' ');
            string[] multipliers = pay.Split(' ');
            for (var level = 1; level <= top; level++)
            {
                Assert.That(WorkRules.RankName(career, track, level), Is.EqualTo(names[level - 1]));
                double expected = double.Parse(
                    multipliers[level - 1], System.Globalization.CultureInfo.InvariantCulture);
                Assert.That(WorkRules.PayMultiplier(career, track, level), Is.EqualTo(expected));
            }
        }

        [Test]
        public void StayYearsAreTheSameForBoth()
        {
            int[] expected = { 6, 4, 6, 6, 4, int.MaxValue };
            for (var level = 1; level <= 6; level++)
            {
                Assert.That(WorkRules.MinYears(level, 6), Is.EqualTo(expected[level - 1]));
            }
        }

        [TestCase(Career.Developer, false, 2)]
        [TestCase(Career.Developer, true, 1)]
        [TestCase(Career.Office, false, 0)]
        [TestCase(Career.Office, true, 0)]
        public void OutagesPerYear(Career career, bool expanded, int expected)
        {
            Assert.That(WorkRules.OutageCount(career, expanded), Is.EqualTo(expected));
            Assert.That(WorkRules.ServersOffered(career, 4), Is.EqualTo(career == Career.Developer));
            Assert.That(WorkRules.ServersOffered(career, 3), Is.False);
        }

        [TestCase(Career.Developer, Education.HighSchool, GaugeType.Technical, "기술 공부")]
        [TestCase(Career.Developer, Education.University, GaugeType.Coding, "코딩 공부")]
        [TestCase(Career.Developer, Education.JuniorCollege, GaugeType.Coding, "코딩 공부")]
        [TestCase(Career.Office, Education.HighSchool, GaugeType.Technical, "기술 공부")]
        [TestCase(Career.Office, Education.University, GaugeType.Language, "언어 공부")]
        public void AbilityAndStudy(Career career, Education education, GaugeType ability, string title)
        {
            Assert.That(JobPrepRules.CareerAbility(career, education), Is.EqualTo(ability));
            Assert.That(JobPrepRules.AbilityStudy(career, education).title, Is.EqualTo(title));
        }

        [TestCase(Career.Developer, "코딩 테스트 연습", "포트폴리오 만들기")]
        [TestCase(Career.Office, "업무 상식 공부", "문서·발표 연습")]
        public void PracticeTitles(Career career, string first, string second)
        {
            Assert.That(JobPrepRules.Practice(0, career, Education.University).title, Is.EqualTo(first));
            Assert.That(JobPrepRules.Practice(1, career, Education.University).title, Is.EqualTo(second));
        }

        // 순서: 기본, 대학, 취업학교, 능력, 경력, 자격증, 코딩, 전공, 스터디, 정장, 연습, 학점(게시판 22).
        [TestCase(Career.Developer, new[] { 50, 5, 0, 2, 4, 6, 6, 5, 2, 1, 0, 0 })]
        [TestCase(Career.Office, new[] { 50, 5, 0, 2, 4, 6, 0, 5, 2, 1, 2, 0 })]
        public void RateParts(Career career, int[] expected)
        {
            var profile = new HireProfile
            {
                Career = career, Education = Education.University, UniversityGrade = "B", MajorMatch = true,
                Ability = 60, CareerYears = 1, Intern = true, Certificates = 2, InterviewStudy = true, Suit = true,
                PracticeLevel = 2,
            };

            Assert.That(HiringRules.RateParts(profile, "C", 80), Is.EqualTo(expected));
        }

        [TestCase(Career.Developer, "developer")]
        [TestCase(Career.Office, "office")]
        public void WorkOutfit(Career career, string track)
        {
            Assert.That(LookStage.Of("work", true, false, null, null, career), Is.EqualTo(("worker", track)));
        }

        [TestCase(Career.Developer, WorkTrack.Tech, 5, "Cto")]
        [TestCase(Career.Developer, WorkTrack.Management, 6, "Ceo")]
        [TestCase(Career.Developer, WorkTrack.Management, 5, "")]
        [TestCase(Career.Office, WorkTrack.None, 5, "")]
        public void TopRankEndings(Career career, WorkTrack track, int level, string endings)
        {
            var facts = new EndingFacts(career, track, level, 50, 0, 0, false);

            Assert.That(string.Join(" ", EndingRules.Met(facts)), Is.EqualTo(endings));
        }

        [Test]
        public void EndingPriorityIsUnchanged()
        {
            var developer = new EndingFacts(
                Career.Developer, WorkTrack.Management, 6, 45, 5_000_000_000L, 2_500_000_000L, true);

            Assert.That(string.Join(" ", EndingRules.Met(developer)),
                Is.EqualTo("InvestGod Ceo Fire FullRetirement"));
        }
    }
}
