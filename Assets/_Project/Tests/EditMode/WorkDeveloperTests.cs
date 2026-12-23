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
    /// 개발자 기술 부채·리팩토링·스택 카드·블로그·앱·서버 증설 (구현계획_개발자특화 Task 3·4, D3~D10, 결정 131·138·397).
    /// 세션 만들기와 칸 진행은 뼈대 WorkSessionTests의 도우미를 써요.
    /// </summary>
    public sealed class WorkDeveloperTests
    {
        // 개발자 한 해 일정 뽑기(Begin·Settle마다 한 번)가 먼저 쓰는 NextDouble 수예요 (D9): 강제 야근 4 + 마감 야근 2
        // + 서버 장애 2 = 8. 승진 시험의 특급 주사위는 SettleWithExam이 따로 준 무작위를 써서 세션 난수를 쓰지 않아요.
        // 서버를 증설한 뒤의 해는 장애가 1번이라 7개예요 — 아래 Rolls는 증설하지 않는 판에만 써요.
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

        // 남은 칸을 [집]으로 지나 결산해요. 트랙을 골라야 하면 기술 트랙을, 서버 증설 제안이 있으면 안 함을 골라요
        // (안 함은 장애 수가 그대로라 세션 난수 차례가 바뀌지 않아요).
        private static YearEndReport Settle(SchoolLifeSession school, WorkSession work)
        {
            while (!work.YearEndPending)
            {
                WorkSessionTests.Slot(school, Place.Home);
            }

            WorkSessionTests.ChooseCards(work, WorkTrack.Tech);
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

        private static ChoiceData Choice(string id) => Array.Find(TestData.Choices().choices, c => c.id == id);

        // 결산을 끼워 가며 그 보기로 칸을 count번 지나요.
        private static void DoMany(SchoolLifeSession school, WorkSession work, string choiceId, int count)
        {
            for (var i = 0; i < count; i++)
            {
                if (work.YearEndPending)
                {
                    Settle(school, work);
                }

                Do(school, choiceId);
            }
        }

        // 앱 8칸(진행 몫 1·0·1·1 · 1·0·1·1)으로 둘째 해 마지막 칸에 출시해요. 출시 굴림은 roll이에요.
        private (SchoolLifeSession school, WorkSession work) Launched(double roll)
        {
            var (school, work) = Begun(40, new FakeRandom(Rolls(new double[0], new[] { roll })));
            DoMany(school, work, WorkSession.AppId, 8);
            return (school, work);
        }

        // 1월 1일부터 하루씩 지나 처음 월급날의 PassDay 값을 돌려줘요.
        private static int FirstPayDay(WorkSession work)
        {
            for (var day = 0; day < GameCalendar.DaysIn(0); day++)
            {
                int paid = work.PassDay(0, day);
                if (paid != 0)
                {
                    return paid;
                }
            }

            throw new InvalidOperationException("첫 칸에 월급날이 없어요");
        }

        // 날 0~364를 지나며 뜬 사건을 모두 꺼내고, 그 가운데 서버 장애 수를 돌려줘요.
        private static int Outages(WorkSession work)
        {
            int outages = 0;
            for (var day = 0; day < WorkEvents.DaysPerYear; day++)
            {
                work.Events.PassDay(day, true);
                while (work.Events.Active != null)
                {
                    outages += work.Events.Claim().Kind == WorkEventKind.ServerOutage ? 1 : 0;
                }
            }

            return outages;
        }

        // 한 해를 [회사]로 지나고 사건을 비운 뒤, 시험 해면 100점을 넣어요. 결산은 부르는 쪽이 해요.
        private static void WorkYear(SchoolLifeSession school, WorkSession work)
        {
            WorkSessionTests.Year(school, Place.Work);
            Outages(work);
            if (work.TrackPending)
            {
                work.ChooseTrack(WorkTrack.Tech);
            }

            if (work.ExamDue)
            {
                work.RecordExam(100, new FakeRandom(WorkSessionTests.NeverSpecial));
            }
        }

        // 능력치 100·첫 승진 1년으로 4단계까지 올라요. 3단계일 때 증설 제안이 없는지 봐요. 올해 사건은 비우지 않아요.
        private (SchoolLifeSession school, WorkSession work) AtLevelFour(Career career)
        {
            var (school, work) = Begun(100, new FakeRandom(), WorkSessionTests.Start(career, 1));
            for (var year = 0; year < 20 && work.Level < 4; year++)
            {
                WorkYear(school, work);
                Assert.That(work.ServerOfferPending, Is.False, $"{work.Level}단계");
                work.Settle();
            }

            Assert.That(work.Level, Is.EqualTo(4));
            return (school, work);
        }

        // 게시판 47: [원인까지 찾기]는 보상은 같고 멘탈 −3, 기술 부채 −5예요.
        [Test]
        public void DiggingUpAnOutageCutsDebtForSomeMental()
        {
            (SchoolLifeSession school, WorkSession work) = Begun();
            Settle(school, work);
            int debt = work.TechDebt;
            Assert.That(debt, Is.GreaterThanOrEqualTo(WorkRules.RootCauseDebt));
            WorkSessionTests.Refill(school);
            int mental = school.Gauges.Get(GaugeType.Mental);
            int performance = work.Performance;
            int penalty = WorkRules.DebtPenalty(debt);
            work.HandleOutage(null, true);
            Assert.That(work.TechDebt, Is.EqualTo(debt - WorkRules.RootCauseDebt));
            Assert.That(school.Gauges.Get(GaugeType.Mental), Is.EqualTo(mental + WorkRules.RootCauseMental));
            Assert.That(work.Performance - performance, Is.EqualTo(
                WorkRules.OutageFixPerformance + WorkRules.DebtPenalty(work.TechDebt) - penalty));
        }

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
            Assert.That(work.LastDebtCut, Is.EqualTo(30));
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
            Assert.That(work.LastDebtCut, Is.EqualTo(10), "실제로 줄어든 만큼이에요 (리뷰 Minor 1)");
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
            Assert.That(work.LastDebtCut, Is.EqualTo(0));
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
        // "다 모았어요"는 9장째가 들어온 칸에 한 번만이고, 그 뒤 공부 칸은 알림이 없어요 (결정 410).
        [Test]
        public void StackCap()
        {
            double[] year = { 0.9, 0.9, 0.9 };
            var (school, work) = Begun(40, new FakeRandom(Rolls(year, year, year)));
            StackKind[] filled = { StackKind.Cloud, StackKind.Framework, StackKind.Language };
            WorkNews[] last = { WorkNews.StackCard, WorkNews.StackCard, WorkNews.StackFull };
            for (var i = 0; i < filled.Length; i++)
            {
                StudyYear(school);
                Assert.That(work.StackCount(filled[i]), Is.EqualTo(WorkRules.StackPerKind), filled[i].ToString());
                Assert.That(work.TakeNews(), Is.EqualTo(last[i]), $"{i + 1}번째 해 마지막 칸 알림");
                Settle(school, work);
            }

            Assert.That(work.StackTotal, Is.EqualTo(9));
            StudyYearWithoutNews(school, work);
            Assert.That(work.StackTotal, Is.EqualTo(9));
        }

        // 카드를 다 모은 뒤 한 해 공부: 공부 효과는 그대로이고 칸마다 알림이 없어요.
        private static void StudyYearWithoutNews(SchoolLifeSession school, WorkSession work)
        {
            for (var slot = 0; slot < GameCalendar.SlotsPerYear; slot++)
            {
                int before = Coding(school);
                Do(school, WorkSession.StudyCodingId);
                Assert.That(Coding(school) - before, Is.GreaterThan(0), "카드가 꽉 차도 공부 효과는 그대로");
                Assert.That(work.TakeNews(), Is.EqualTo(WorkNews.None), $"{slot}번째 칸은 알림 없음");
            }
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

        // 돈은 데이터의 earn 10만 원이에요. 칸 날수 비례(결정 390)라 첫 칸(122일)의 몫은 100000 × 366 / 365 ≈ 100273이고
        // 나머지는 세션 carry로 넘어가요.
        [Test]
        public void BlogRaisesReputation()
        {
            var (school, work) = Begun();
            int earn = Choice(WorkSession.BlogId).earn_money;
            Assert.That(earn, Is.EqualTo(100000));
            long money = school.Money;
            int share = school.SlotMoney(earn);
            Do(school, WorkSession.BlogId);
            Assert.That(work.Reputation, Is.EqualTo(52));
            Assert.That(school.Money - money, Is.EqualTo(share).Within(1),
                "돈은 earn에서만 와요");
            Assert.That(work.TakeNews(), Is.EqualTo(WorkNews.Blog));

            DoMany(school, work, WorkSession.BlogId, 24);
            Assert.That(work.Reputation, Is.EqualTo(100));
        }

        // 앱 진행 몫은 해마다 1·0·1·1 (결정 397). 7칸에 5, 8칸째에 6이 되어 굴려요: 0.19 × 100 < 20 대박, 0.20 쪽박.
        [Test]
        public void AppLaunchesAtSix()
        {
            var (school, work) = Begun(40, new FakeRandom(Rolls(new double[0], new[] { 0.19 })));
            DoMany(school, work, WorkSession.AppId, 7);
            Assert.That(work.AppProgress, Is.EqualTo(5));
            Assert.That(work.App, Is.EqualTo(AppState.Building));
            Assert.That(work.TakeNews(), Is.EqualTo(WorkNews.AppProgress));

            Do(school, WorkSession.AppId);
            Assert.That(work.AppProgress, Is.EqualTo(6));
            Assert.That(work.App, Is.EqualTo(AppState.Hit));
            Assert.That(work.TakeNews(), Is.EqualTo(WorkNews.AppHit));
            int net = WorkRules.NetPay(work.MonthlyPay);
            long money = school.Money;
            Assert.That(FirstPayDay(work), Is.EqualTo(net + WorkRules.AppMonthly));
            Assert.That(school.Money - money, Is.EqualTo(net + WorkRules.AppMonthly));

            var (_, flop) = Launched(0.20);
            Assert.That(flop.App, Is.EqualTo(AppState.Flop));
            Assert.That(flop.TakeNews(), Is.EqualTo(WorkNews.AppFlop));
            Assert.That(FirstPayDay(flop), Is.EqualTo(WorkRules.NetPay(flop.MonthlyPay)));
        }

        // 한 판에 앱 1개 (Q3 A): 출시하면 대박이든 쪽박이든 앱 보기가 안 나와요.
        [Test]
        public void AppOnlyOnce()
        {
            ChoiceData app = Choice(WorkSession.AppId);
            var (_, hit) = Launched(0.0);
            Assert.That(hit.App, Is.EqualTo(AppState.Hit));
            Assert.That(hit.Allows(app), Is.False);

            var (_, flop) = Launched(0.99);
            Assert.That(flop.App, Is.EqualTo(AppState.Flop));
            Assert.That(flop.Allows(app), Is.False);

            var (_, fresh) = Begun();
            Assert.That(fresh.Allows(app), Is.True);
        }

        // 둘째 칸부터 앱을 만들면 진행 몫이 0·1·0 · 2·0·1·0 · 2라 셋째 해 첫 칸에 출시해요. 남은 세 칸의 월급날마다
        // 앱 수입이 결산 카드에 쌓여요.
        [Test]
        public void AppIncomeInReport()
        {
            var (school, work) = Begun();
            WorkSessionTests.Slot(school, Place.Home);
            DoMany(school, work, WorkSession.AppId, 8);
            Assert.That(work.App, Is.EqualTo(AppState.Hit));
            Assert.That(school.CompletedSlotInYear, Is.EqualTo(0), "셋째 해 첫 칸에 출시");

            int payDays = 0;
            for (var slot = 1; slot < GameCalendar.SlotsPerYear; slot++)
            {
                for (var day = 0; day < GameCalendar.DaysIn(slot); day++)
                {
                    payDays += work.PassDay(slot, day) != 0 ? 1 : 0;
                }
            }

            Assert.That(payDays, Is.GreaterThan(0));
            Assert.That(work.Preview().AppIncome, Is.EqualTo(payDays * WorkRules.AppMonthly));
            Assert.That(Settle(school, work).AppIncome, Is.EqualTo(payDays * WorkRules.AppMonthly));
            Assert.That(work.Preview().AppIncome, Is.EqualTo(0), "다음 해는 0에서 시작");
        }

        // 4단계 개발자에게 결산 직후 한 번 (Q2 A). 증설하면 올해 아직 안 뜬 장애 하나를 빼요 (D8).
        [Test]
        public void ServerOffer()
        {
            var (school, work) = AtLevelFour(Career.Developer);
            Assert.That(work.ServerOfferPending, Is.True);
            WorkYear(school, work);
            Assert.Throws<InvalidOperationException>(() => work.Settle(), "증설을 고르기 전에는 결산하지 않아요");

            var (_, expanded) = AtLevelFour(Career.Developer);
            expanded.ChooseServers(true);
            Assert.That(expanded.ServersExpanded, Is.True);
            Assert.That(expanded.ServerOfferPending, Is.False);
            Assert.That(Outages(expanded), Is.EqualTo(1));
            Assert.Throws<InvalidOperationException>(() => expanded.ChooseServers(true), "한 번만 골라요");
        }

        // 증설을 안 하면 장애는 그대로 2번이고 다시 제안하지 않아요. 회사원은 4단계여도 제안이 없어요 (Q2 A).
        [Test]
        public void ServerOfferDeclined()
        {
            var (keptSchool, kept) = AtLevelFour(Career.Developer);
            kept.ChooseServers(false);
            Assert.That(kept.ServersExpanded, Is.False);
            Assert.That(Outages(kept), Is.EqualTo(2));
            WorkYear(keptSchool, kept);
            kept.Settle();
            Assert.That(kept.ServerOfferPending, Is.False, "다시 제안하지 않아요");

            var (_, office) = AtLevelFour(Career.Office);
            Assert.That(office.ServerOfferPending, Is.False, "회사원은 제안이 없어요");
        }

        [Test]
        public void ExpandedPlansOne()
        {
            var (school, work) = AtLevelFour(Career.Developer);
            work.ChooseServers(true);
            WorkYear(school, work);
            work.Settle();
            Assert.That(Outages(work), Is.EqualTo(WorkRules.OutageExpanded));
        }
    }
}
