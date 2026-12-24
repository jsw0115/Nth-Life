using System;
using NthLife.Characters;
using NthLife.DataModels;
using NthLife.Gauges;
using NthLife.Life;
using NUnit.Framework;

namespace NthLife.Tests
{
    /// <summary>연구원의 수치와 직장 규칙이에요 (게시판 13, 결정 653·656). 값은 인생전체 수치 초안 8-1장 B안이에요.</summary>
    public sealed class ResearcherTests
    {
        private PrototypeRulesData _rules;

        [SetUp]
        public void SetUp() => _rules = TestData.Rules();

        [Test]
        public void RanksPayAndStayYears()
        {
            string[] ranks = { "연구원", "선임", "책임", "수석", "연구소장" };
            double[] pay = { 1.0, 1.3, 1.6, 2.0, 2.6 };
            int[] stay = { 4, 4, 6, 6 };
            Assert.That(WorkRules.TopLevelOf(Career.Researcher, WorkTrack.None), Is.EqualTo(5));
            for (var level = 1; level <= 5; level++)
            {
                Assert.That(WorkRules.RankName(Career.Researcher, level), Is.EqualTo(ranks[level - 1]));
                Assert.That(WorkRules.PayMultiplier(Career.Researcher, level), Is.EqualTo(pay[level - 1]));
            }

            for (var level = 1; level <= 4; level++)
            {
                Assert.That(WorkRules.MinYears(level, 4), Is.EqualTo(stay[level - 1]));
            }

            Assert.That(WorkRules.OutageCount(Career.Researcher, false), Is.Zero);
        }

        [Test]
        public void AbilityIsMathScience()
        {
            Assert.That(JobPrepRules.CareerAbility(Career.Researcher, Education.University),
                Is.EqualTo(GaugeType.MathScience));
            Assert.That(JobPrepRules.AbilityStudy(Career.Researcher, Education.University).title,
                Is.EqualTo("수리·과학 공부"));
            Assert.That(JobPrepRules.AbilityStudy(Career.Researcher, Education.University).effects.math_science,
                Is.EqualTo(JobPrepRules.AbilityStudyGain));
        }

        [Test]
        public void WorksWithTheMathStudyOnly()
        {
            var (_, work) = Begun(Career.Researcher);
            ChoiceData math = Study(WorkSession.StudyMathId);

            Assert.That(work.StudyId, Is.EqualTo(WorkSession.StudyMathId));
            Assert.That(work.Allows(math), Is.True);
            Assert.That(work.Allows(Study(WorkSession.StudyLanguageId)), Is.False);
            Assert.That(work.Allows(Study(WorkSession.RefactorId)), Is.False);
            Assert.That(math.effects.math_science, Is.EqualTo(2));
            Assert.That(Places.Of(math), Is.EqualTo(Place.HomeStudy));
        }

        [TestCase(Career.Developer)]
        [TestCase(Career.Office)]
        public void OthersNeverSeeTheMathStudy(Career career)
        {
            var (_, work) = Begun(career);

            Assert.That(work.Allows(Study(WorkSession.StudyMathId)), Is.False);
        }

        [Test]
        public void TopRankIsItsOwnEndingBesideCto()
        {
            var top = new EndingFacts(Career.Researcher, WorkTrack.None, 5, 50, 0, 0, true);

            Assert.That(string.Join(" ", EndingRules.Met(top)), Is.EqualTo("LabDirector FullRetirement"));
            Assert.That((int)EndingKind.LabDirector, Is.EqualTo((int)EndingKind.Cto + 1), "우선순위는 CTO 바로 뒤예요");
            var below = new EndingFacts(Career.Researcher, WorkTrack.None, 4, 50, 0, 0, false);
            Assert.That(EndingRules.Met(below), Is.Empty);
        }

        [Test]
        public void NewPeaksStayOutOfTheEndingCollector()
        {
            Assert.That(AchievementJudge.CollectorEndings, Does.Not.Contain("LabDirector"));
            Assert.That(AchievementJudge.CollectorEndings, Is.EquivalentTo(new[]
            {
                "InvestGod", "Ceo", "Cto", "Fire", "FullRetirement", "HappyOld", "EarlyEnd",
            }));
        }

        [Test]
        public void WearsTheLabCoat()
        {
            var wardrobe = new Wardrobe(TestData.Outfits());
            (string stage, string track) = LookStage.Of("work", true, false, null, null, Career.Researcher);

            Assert.That(wardrobe.DefaultFor("female", stage, track).id, Is.EqualTo("campus_science"));
        }

        [Test]
        public void OfficeRomanceMakesAResearcherSpouse()
        {
            var ledger = new FamilyLedger();
            ledger.RollSlot(new FakeRandom(0.0, 0.0));
            ledger.Marry(Career.Researcher, new FakeRandom());

            Assert.That(ledger.Spouse, Is.EqualTo(SpouseJob.Researcher));
            Assert.That(CareerTable.SpouseAbility(SpouseJob.Researcher), Is.EqualTo(GaugeType.MathScience));
            Assert.That(CareerTable.SpouseAbility(SpouseJob.Developer), Is.EqualTo(GaugeType.Coding));
            Assert.That(CareerTable.SpouseAbility(SpouseJob.Office), Is.EqualTo(GaugeType.Language));
        }

        [Test]
        public void SavedCareerComesBack()
        {
            var (_, work) = Begun(Career.Researcher);
            WorkStartSaveData saved = work.StartToSave();

            Assert.That(saved.career, Is.EqualTo(2), "새 진로는 맨 끝 번호예요");
            Assert.That(WorkStart.From(saved).Career, Is.EqualTo(Career.Researcher));
        }

        private static ChoiceData Study(string id) => Array.Find(TestData.Choices().choices, c => c.id == id);

        private (SchoolLifeSession school, WorkSession work) Begun(Career career) =>
            WorkSessionTests.BeginWork(_rules, 60, WorkSessionTests.Start(career, 4, "C", Education.University));
    }
}
