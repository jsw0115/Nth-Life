using System;
using NUnit.Framework;
using NthLife.Core;
using NthLife.DataModels;
using NthLife.Gauges;
using NthLife.Life;
using NthLife.Save;

namespace NthLife.Tests
{
    /// <summary>
    /// 은퇴·엔딩 저장 (구현계획_엔딩대물림 Task 4, 결정 144·145). 새로 담는 것은 채운 엔딩(<c>life.retirement</c>)뿐이에요.
    /// 은퇴 여부·은퇴 직전 월급은 직장 칸에, 나이와 두 번째 0은 학교 칸에 이미 있어요.
    /// </summary>
    public sealed class RetirementRoundTripTests
    {
        private PrototypeRulesData _rules;

        [SetUp]
        public void SetUp() => _rules = TestData.Rules();

        private sealed class Run
        {
            public SchoolLifeSession School;
            public LoanLedger Loan = new LoanLedger();
            public WorkSession Work;
            public FinanceSession Finance;
            public EndingLedger Endings = new EndingLedger();
        }

        private static ILifeSection Section(Run run) =>
            new RetirementSection(() => run.Endings, endings => run.Endings = endings);

        private static SaveData ThroughJson(SaveData data)
        {
            var serializer = new TestSaveSerializer();
            return serializer.FromJson(serializer.ToJson(data));
        }

        [Test]
        public void LedgerRoundTrip()
        {
            var source = new Run();
            source.Endings.Record(new[] { EndingKind.Fire, EndingKind.Ceo });
            var data = new SaveData();
            Section(source).Capture(data.life);
            Assert.That(data.life.retirement.filled, Is.EqualTo(new[] { "Ceo", "Fire" }), "이름으로 담아요");
            var target = new Run();

            Section(target).Restore(ThroughJson(data).life);

            Assert.That(target.Endings.Filled, Is.EqualTo(new[] { EndingKind.Ceo, EndingKind.Fire }));
        }

        private static LifeSections SectionsFor(Run run)
        {
            var sections = new LifeSections();
            sections.Add(new SchoolSection(run.School));
            sections.Add(new LoanSection(run.Loan));
            sections.Add(new WorkSection(() => run.Work, start =>
                run.Work = new WorkSession(run.School, start, run.Loan, new FakeRandom())));
            sections.Add(new FinanceSection(
                run.School, new ConstantRandom(0.5), () => run.Finance, (f, d) => run.Finance = f));
            sections.Add(new HousingSection(run.School, () => run.Finance));
            sections.Add(Section(run));
            return sections;
        }

        // 59세에 직장을 시작해 첫 결산(60세)에 정년퇴직하고, age까지 나이를 먹은 판이에요.
        private Run Retired(int age)
        {
            SchoolLifeSession school = WorkSessionTests.FinishedJobPrep(_rules);
            for (var i = 0; i < 38; i++)
            {
                school.AddLeaveYear();
            }

            WorkSessionTests.Refill(school);
            var run = new Run { School = school };
            run.Work = new WorkSession(school, WorkSessionTests.Start(), run.Loan, new FakeRandom());
            run.Work.Begin();
            WorkSessionTests.Year(school, Place.Home);
            WorkSessionTests.ChooseCards(run.Work, WorkTrack.Tech);
            WorkSessionTests.SettleWithExam(run.Work);
            run.Finance = new FinanceSession(school, new ConstantRandom(0.5));
            while (school.Age < age)
            {
                school.AddLeaveYear();
            }

            return run;
        }

        private static RetirementSession Old(Run run) => new RetirementSession(run.School, run.Finance,
            run.Work.LastPay, run.School.FindChoice(WorkSession.RestId), new ConstantRandom(0.5));

        [TestCase(65, false)]
        [TestCase(100, true)]
        public void RetiredRoundTrip(int age, bool over)
        {
            Run source = Retired(age);
            var data = new SaveData();
            SectionsFor(source).CaptureAll(data.life);
            var target = new Run
            {
                School = new SchoolLifeSession(TestData.Choices(), TestData.Schools(), _rules, new FakeRandom()),
            };

            Assert.That(SectionsFor(target).RestoreAll(ThroughJson(data).life), Is.Null);

            Assert.That(target.Work.IsRetired, Is.True);
            Assert.That(target.School.Age, Is.EqualTo(age));
            Assert.That(target.Work.LastPay, Is.EqualTo(source.Work.LastPay).And.GreaterThan(0));
            RetirementSession expected = Old(source);
            RetirementSession actual = Old(target);
            Assert.That(actual.Pension, Is.EqualTo(expected.Pension).And.GreaterThan(0));
            Assert.That((actual.Over, expected.Over), Is.EqualTo((over, over)));
        }

        [Test]
        public void OldSaveWithoutRetirement()
        {
            SaveData old = new TestSaveSerializer().FromJson("{\"life\":{\"in_progress\":true}}");
            var run = new Run();
            run.Endings.Record(new[] { EndingKind.Ceo });

            Section(run).Restore(old.life);

            Assert.That(run.Endings.Filled, Is.Empty);
            Assert.That(old.life.career.retired, Is.False);
        }

        // 묶음 끝 나이(day_flow.bundle_end)가 없는 예전 세이브는 0이에요: 새 5년 묶음이에요 (결정 544, C9).
        [Test]
        public void OldSaveHasNoBundleEnd()
        {
            SaveData old = new TestSaveSerializer().FromJson(
                "{\"life\":{\"in_progress\":true,\"day_flow\":{\"speed\":2,\"span_end\":0}}}");
            DayFlowSaveData restored = null;

            new FlowSection(() => new DayFlowSaveData(), data => restored = data).Restore(old.life);

            Assert.That((restored.speed, restored.bundle_end), Is.EqualTo((2, 0)));
        }

        [TestCase("Nobel")]
        [TestCase("1")]
        [TestCase("ceo")]
        [TestCase("Ceo, Fire")]
        [TestCase("")]
        [TestCase(null)]
        public void UnknownEndingNameFails(string name)
        {
            var life = new LifeData();
            life.retirement.filled.Add("Ceo");
            life.retirement.filled.Add(name);
            var run = new Run();
            var sections = new LifeSections();
            sections.Add(Section(run));

            Assert.That(() => Section(run).Restore(life), Throws.InstanceOf<ArgumentException>());
            Assert.That(sections.RestoreAll(life), Is.EqualTo("은퇴"), "이어 하기가 판을 버려요");
            Assert.That(run.Endings.Filled, Is.Empty);
        }
    }
}
