using System;
using System.Collections.Generic;
using NUnit.Framework;
using NthLife.Core;
using NthLife.DataModels;
using NthLife.Gauges;
using NthLife.Life;

namespace NthLife.Tests
{
    /// <summary>
    /// 개발자 기술 부채·리팩토링·스택 카드 (구현계획_개발자특화 Task 3, D3~D5·D9·D10, 결정 138·397).
    /// 세션 만들기와 칸 진행은 뼈대 WorkSessionTests의 도우미를 써요.
    /// </summary>
    public sealed class WorkDeveloperTests
    {
        // 개발자 한 해 일정 뽑기(Begin·Settle마다 한 번)가 먼저 쓰는 NextDouble 수예요 (D9): 강제 야근 4 + 마감 야근 2
        // + 서버 장애 2 = 8. 승진 시험의 특급 주사위는 SettleWithExam이 따로 준 무작위를 써서 세션 난수를 쓰지 않아요.
        private static readonly int PlanDraws = WorkRules.ForcedCount(false) + WorkRules.DeadlinePerYear
            + WorkRules.OutageCount(Career.Developer, false);

        private PrototypeRulesData _rules;

        [SetUp]
        public void SetUp() => _rules = TestData.Rules();

        private static WorkStart Start(Career career = Career.Developer, Education education = Education.University) =>
            WorkSessionTests.Start(career, 4, "C", education);

        // 진로 능력치를 ability로 맞추고, 세션 난수 random으로 직장을 시작해요.
        private (SchoolLifeSession school, WorkSession work) Begun(int ability, IRandom random, WorkStart start = null)
        {
            SchoolLifeSession school = WorkSessionTests.FinishedJobPrep(_rules);
            WorkSessionTests.Refill(school);
            start = start ?? Start();
            GaugeType type = JobPrepRules.CareerAbility(start.Career, start.Education);
            school.AddGauge(type, ability - school.Gauges.Get(type));
            var work = new WorkSession(school, start, new LoanLedger(), random);
            work.Begin();
            return (school, work);
        }

        private (SchoolLifeSession school, WorkSession work) Begun(int ability = 40) =>
            Begun(ability, new FakeRandom());

        // 세션 난수 차례예요. 해마다 일정 뽑기 PlanDraws개(0) 뒤에 그해 카드 굴림을 붙여요 (D9).
        private static double[] Rolls(params double[][] years)
        {
            var rolls = new List<double>();
            foreach (double[] year in years)
            {
                rolls.AddRange(new double[PlanDraws]);
                rolls.AddRange(year);
            }

            return rolls.ToArray();
        }

        // 그 보기로 칸 하나를 끝까지 지나요.
        private static void Do(SchoolLifeSession school, string choiceId)
        {
            ChoiceData choice = Array.Find(TestData.Choices().choices, c => c.id == choiceId);
            WorkSessionTests.Refill(school);
            school.BeginSlot();
            school.ChooseAtPlace(Places.Of(choice), choice);
        }

        // 남은 칸을 [집]으로 지나 결산해요. 트랙을 골라야 하면 기술 트랙을 골라요.
        private static YearEndReport Settle(SchoolLifeSession school, WorkSession work)
        {
            while (!work.YearEndPending)
            {
                WorkSessionTests.Slot(school, Place.Home);
            }

            if (work.TrackPending)
            {
                work.ChooseTrack(WorkTrack.Tech);
            }

            return WorkSessionTests.SettleWithExam(work);
        }

        private static void Settle(SchoolLifeSession school, WorkSession work, int years)
        {
            for (var i = 0; i < years; i++)
            {
                Settle(school, work);
            }
        }

        // 해마다 첫 칸에 리팩토링하고 결산해요.
        private static void RefactorYears(SchoolLifeSession school, WorkSession work, int years)
        {
            for (var i = 0; i < years; i++)
            {
                Do(school, WorkSession.RefactorId);
                Settle(school, work);
            }
        }

        // 한 해 4칸을 모두 코딩 공부로 지나요.
        private static void StudyYear(SchoolLifeSession school)
        {
            for (var slot = 0; slot < GameCalendar.SlotsPerYear; slot++)
            {
                Do(school, WorkSession.StudyCodingId);
            }
        }

        private static int Coding(SchoolLifeSession school) => school.Gauges.Get(GaugeType.Coding);

        [Test]
        public void StartsClean()
        {
            var (_, work) = Begun();
            Assert.That(work.TechDebt, Is.EqualTo(0));
            Assert.That(work.RefactorBonus, Is.EqualTo(0));
            Assert.That(work.RefactoredThisYear, Is.False);
            Assert.That(work.StackTotal, Is.EqualTo(0));
            Assert.That(work.TakeNews(), Is.EqualTo(WorkNews.None));
            Assert.That(work.Performance, Is.EqualTo(40));
        }

        [Test]
        public void DebtGrowsAtSettle()
        {
            var (school, work) = Begun();
            YearEndReport first = Settle(school, work);
            Assert.That(first.TechDebt, Is.EqualTo(0), "결산 카드는 그해 부채예요");
            Assert.That(first.DebtPenalty, Is.EqualTo(0));
            Assert.That(work.TechDebt, Is.EqualTo(10));
            Assert.That(work.Performance, Is.EqualTo(Coding(school) - 2));
            Assert.That(work.Preview().TechDebt, Is.EqualTo(10));
            Assert.That(work.Preview().DebtPenalty, Is.EqualTo(-2));

            Settle(school, work, 9);
            Assert.That(work.TechDebt, Is.EqualTo(100));
            Assert.That(Settle(school, work).TechDebt, Is.EqualTo(100));
            Assert.That(work.TechDebt, Is.EqualTo(100), "100에서 멈춰요");
            Assert.That(work.Preview().DebtPenalty, Is.EqualTo(-20));
            Assert.That(work.Performance, Is.EqualTo(Math.Max(0, Coding(school) - 20)));
        }

        [Test]
        public void RefactorCutsDebt()
        {
            var (school, work) = Begun();
            Settle(school, work, 4);
            Assert.That(work.TechDebt, Is.EqualTo(40));
            int performance = work.Performance;

            Do(school, WorkSession.RefactorId);
            Assert.That(work.TechDebt, Is.EqualTo(10));
            Assert.That(work.Performance, Is.EqualTo(performance + 6 + 1), "깎기 −8 → −2, 보너스 +1");
            Assert.That(work.RefactorBonus, Is.EqualTo(1));
            Assert.That(work.RefactoredThisYear, Is.True);
            Assert.That(work.TakeNews(), Is.EqualTo(WorkNews.Refactored));
            Assert.That(work.TakeNews(), Is.EqualTo(WorkNews.None), "꺼내면 비워요");
        }

        [Test]
        public void RefactorBonusOncePerYear()
        {
            var (school, work) = Begun();
            Settle(school, work, 4);
            Do(school, WorkSession.RefactorId);
            int performance = work.Performance;

            Do(school, WorkSession.RefactorId);
            Assert.That(work.TechDebt, Is.EqualTo(0));
            Assert.That(work.Performance, Is.EqualTo(performance + 2), "깎기 −2 → 0만");
            Assert.That(work.RefactorBonus, Is.EqualTo(1));
        }

        [Test]
        public void RefactorBonusCaps()
        {
            var (school, work) = Begun();
            RefactorYears(school, work, 6);
            Assert.That(work.RefactorBonus, Is.EqualTo(5));
            Assert.That(work.RefactoredThisYear, Is.False, "결산하면 비워요");
            Assert.That(work.TechDebt, Is.EqualTo(10));
            Assert.That(work.Performance, Is.EqualTo(Coding(school) + 5 - 2));

            int performance = work.Performance;
            Do(school, WorkSession.RefactorId);
            Assert.That(work.RefactorBonus, Is.EqualTo(5), "최대 +5");
            Assert.That(work.Performance, Is.EqualTo(performance + 2), "보너스가 꽉 차면 깎기 차이만");

            school.AddGauge(GaugeType.Coding, 100);
            Settle(school, work);
            Assert.That(Coding(school) + 5 - 2, Is.GreaterThan(100));
            Assert.That(work.Performance, Is.EqualTo(100), "해 시작 실적은 0~100에서 잘라요");
        }

        [Test]
        public void DebtNotBelowZero()
        {
            var (school, work) = Begun();
            Do(school, WorkSession.RefactorId);
            Assert.That(work.TechDebt, Is.EqualTo(0));
            Assert.That(work.Performance, Is.EqualTo(40 + 1), "보너스 +1만");
        }

        // 칸 몫 1·0·1·1(결정 397). 세 종류 모두 3장 전이라 (int)(굴림 × 3): 0.0 → 언어, 0.5 → 프레임워크, 0.9 → 클라우드.
        [Test]
        public void StackCardFromStudy()
        {
            var (school, work) = Begun(40, new FakeRandom(Rolls(new[] { 0.0, 0.5, 0.9 })));
            int[] coding = { 2, 1, 2, 1 };
            int[] cards = { 1, 0, 1, 1 };
            for (var slot = 0; slot < GameCalendar.SlotsPerYear; slot++)
            {
                int before = Coding(school);
                int total = work.StackTotal;
                Do(school, WorkSession.StudyCodingId);
                Assert.That(Coding(school) - before, Is.EqualTo(coding[slot]), $"{slot}번째 칸 코딩");
                Assert.That(work.StackTotal - total, Is.EqualTo(cards[slot]), $"{slot}번째 칸 카드");
                WorkNews news = cards[slot] == 1 ? WorkNews.StackCard : WorkNews.None;
                Assert.That(work.TakeNews(), Is.EqualTo(news), $"{slot}번째 칸 알림");
            }

            Assert.That(work.StackCount(StackKind.Language), Is.EqualTo(1));
            Assert.That(work.StackCount(StackKind.Framework), Is.EqualTo(1));
            Assert.That(work.StackCount(StackKind.Cloud), Is.EqualTo(1));
            Assert.That(work.LastStack, Is.EqualTo(StackKind.Cloud));
        }

        // 고졸 개발자는 자기 공부 보기(기술 공부)로 카드를 받아요 (2026-12-09 오너 결정).
        [Test]
        public void StackCardFromTechnicalStudy()
        {
            var (school, work) = Begun(40, new FakeRandom(), Start(Career.Developer, Education.HighSchool));
            Assert.That(work.StudyId, Is.EqualTo(WorkSession.StudyTechnicalId));
            int before = school.Gauges.Get(GaugeType.Technical);

            Do(school, WorkSession.StudyTechnicalId);
            Assert.That(school.Gauges.Get(GaugeType.Technical) - before, Is.EqualTo(2));
            Assert.That(work.StackTotal, Is.EqualTo(1));
            Assert.That(work.TakeNews(), Is.EqualTo(WorkNews.StackCard));
        }

        // 굴림이 늘 0.9라 남은 종류의 맨 뒤를 골라요: 클라우드 3장 → 프레임워크 3장 → 언어 3장.
        [Test]
        public void StackCap()
        {
            double[] year = { 0.9, 0.9, 0.9 };
            var (school, work) = Begun(40, new FakeRandom(Rolls(year, year, year)));
            StackKind[] filled = { StackKind.Cloud, StackKind.Framework, StackKind.Language };
            foreach (StackKind kind in filled)
            {
                StudyYear(school);
                Assert.That(work.StackCount(kind), Is.EqualTo(WorkRules.StackPerKind), kind.ToString());
                Settle(school, work);
            }

            Assert.That(work.StackTotal, Is.EqualTo(9));
            work.TakeNews();
            int before = Coding(school);
            Do(school, WorkSession.StudyCodingId);
            Assert.That(work.StackTotal, Is.EqualTo(9));
            Assert.That(Coding(school) - before, Is.EqualTo(2), "카드가 꽉 차도 공부 효과는 그대로");
            Assert.That(work.TakeNews(), Is.EqualTo(WorkNews.StackFull));
        }

        [Test]
        public void OfficeUntouched()
        {
            var (school, work) = Begun(40, new FakeRandom(), Start(Career.Office));
            Do(school, WorkSession.StudyLanguageId);
            Assert.That(work.StackTotal, Is.EqualTo(0));
            Assert.That(work.TakeNews(), Is.EqualTo(WorkNews.None));

            Settle(school, work, 11);
            Assert.That(work.TechDebt, Is.EqualTo(0));
            Assert.That(work.Preview().TechDebt, Is.EqualTo(0));
            Assert.That(work.Preview().DebtPenalty, Is.EqualTo(0));
        }
    }
}
