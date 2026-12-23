using System;
using System.Collections.Generic;
using NUnit.Framework;
using NthLife.Core;
using NthLife.DataModels;
using NthLife.Gauges;
using NthLife.Life;
using NthLife.Save;

namespace NthLife.Tests
{
    /// <summary>
    /// 직장 세션과 직장 사건의 저장·되살리기 왕복이에요 (구현계획_저장 Task 4a, S8·S9·S11·S14·S16, 결정 382).
    /// 값을 바꾼 세션을 저장해 새 세션에 되살리면 끊지 않은 세션과 같아야 해요. 입사 값·뼈대·승진·회사·워라밸·주말·개발자·
    /// 사건과, 8-4에 미뤄 둔 지적 ②·③의 확인이 있어요 (①은 WorkPromotionTests).
    /// </summary>
    public sealed class WorkRoundTripTests
    {
        // 학교와 직장, 직장이 쓰는 학자금 장부와 난수예요 (컨트롤러가 들고 있던 것들).
        private sealed class Run
        {
            public SchoolLifeSession School;
            public LoanLedger Loan = new LoanLedger();
            public IRandom Random = new FakeRandom();
            public WorkSession Work;
        }

        private PrototypeRulesData _rules;

        [SetUp]
        public void SetUp() => _rules = TestData.Rules();

        private static SchoolLifeSession NewSchool(PrototypeRulesData rules) =>
            new SchoolLifeSession(TestData.Choices(), TestData.Schools(), rules, new FakeRandom());

        // 고교 3년과 취준 한 해를 마치고 진로 능력치를 ability로 맞춰 직장을 시작해요.
        private Run Begin(WorkStart start = null, IRandom random = null, int ability = 40)
        {
            SchoolLifeSession school = WorkSessionTests.FinishedJobPrep(_rules);
            WorkSessionTests.Refill(school);
            start = start ?? WorkSessionTests.Start(Career.Office, 2);
            GaugeType type = JobPrepRules.CareerAbility(start.Career, start.Education);
            school.AddGauge(type, ability - school.Gauges.Get(type));
            var run = new Run { School = school, Random = random ?? new FakeRandom() };
            run.Work = new WorkSession(school, start, run.Loan, run.Random);
            run.Work.Begin();
            return run;
        }

        // S14 차례: 학교 → 대출 → 직장 → 사건 → 학교 칸 중간.
        private static LifeSections SectionsFor(Run run)
        {
            var sections = new LifeSections();
            sections.Add(new SchoolSection(run.School));
            sections.Add(new LoanSection(run.Loan));
            sections.Add(new WorkSection(() => run.Work, start =>
                run.Work = new WorkSession(run.School, start, run.Loan, run.Random)));
            sections.Add(new EventsSection(() => run.Work));
            sections.Add(new SlotSection(run.School));
            return sections;
        }

        private static LifeData Capture(Run run)
        {
            var life = new LifeData();
            SectionsFor(run).CaptureAll(life);
            return life;
        }

        private Run Revive(LifeData life, IRandom random = null)
        {
            var target = new Run { School = NewSchool(_rules), Random = random ?? new FakeRandom() };
            Assert.That(SectionsFor(target).RestoreAll(life), Is.Null);
            return target;
        }

        private Run Revive(Run source, IRandom random = null) => Revive(Capture(source), random);

        private static void AssertSameWork(Run expected, Run actual)
        {
            LifeData left = Capture(expected);
            LifeData right = Capture(actual);
            LifeSaveAssert.AreSame(left.school, right.school);
            LifeSaveAssert.AreSame(left.school_slot, right.school_slot);
            LifeSaveAssert.AreSame(left.loans, right.loans);
            LifeSaveAssert.AreSame(left.work_start, right.work_start);
            LifeSaveAssert.AreSame(left.career, right.career);
            LifeSaveAssert.AreSame(left.work_life, right.work_life);
            LifeSaveAssert.AreSame(left.dev, right.dev);
            LifeSaveAssert.AreSame(left.pending_events, right.pending_events);
        }

        private static void AssertSameReport(YearEndReport expected, YearEndReport actual)
        {
            foreach (System.Reflection.PropertyInfo property in typeof(YearEndReport).GetProperties())
            {
                Assert.That(property.GetValue(actual), Is.EqualTo(property.GetValue(expected)), property.Name);
            }
        }

        // 한 해를 [회사]로 지나고 월급날을 모두 지나요. 결산은 부르는 쪽이 해요.
        private static void WorkYear(Run run)
        {
            WorkSessionTests.Year(run.School, Place.Work);
            WorkSessionTests.PassWholeYear(run.Work);
        }

        private static YearEndReport SettleYear(Run run)
        {
            WorkYear(run);
            WorkSessionTests.ChooseCards(run.Work, WorkTrack.Tech);
            return WorkSessionTests.SettleWithExam(run.Work);
        }

        // 2년을 결산하고(첫 승진 2년이라 둘째 해 누락·독기), 셋째 해를 마쳐 시험 점수까지 넣은 채 결산을 기다리는 판이에요.
        private Run ThirdYearWaiting()
        {
            Run run = Begin();
            SettleYear(run);
            SettleYear(run);
            WorkYear(run);
            Assert.That(run.Work.ExamDue, Is.True);
            run.Work.RecordExam(70, new FakeRandom(WorkSessionTests.NeverSpecial));
            return run;
        }

        private static void PlayBalance(WorkSession work)
        {
            work.AcceptOvertime(LateSnack.None);
            for (var i = 0; i < 4; i++)
            {
                work.DeclineOvertime();
            }

            Assert.That(work.UnlockHobby(WorkSession.HobbyExerciseId), Is.True);
            work.FinishDeadline(true, LateSnack.None);
            work.HandleOutage();
            work.SetRepayPercent(20);
        }

        [Test]
        public void WorkRoundTrip()
        {
            Run source = ThirdYearWaiting();
            PlayBalance(source.Work);
            Assert.That(source.Work.Grit && source.Work.MissStreak == 1 && source.Work.ExamTaken, Is.True);
            Assert.That(source.Work.LifePoints, Is.EqualTo(5), "거절 네 번에 8점, 취미에 3점");
            Run revived = Revive(source);
            AssertSameWork(source, revived);
            AssertSameReport(source.Work.Preview(), revived.Work.Preview());
            int expectedPay = WorkSessionTests.PassSlot(source.Work, 0);
            Assert.That(WorkSessionTests.PassSlot(revived.Work, 0), Is.EqualTo(expectedPay));
            AssertSameWork(source, revived);
            AssertSameReport(source.Work.Settle(), revived.Work.Settle());
            AssertSameWork(source, revived);
        }

        [Test]
        public void FamilyWorkValuesRoundTrip()
        {
            Run source = Begin();
            source.Work.DeclineOvertime();
            source.Work.DeclineOvertime();
            source.Work.HobbyCostCut = 1;
            Assert.That(source.Work.UnlockHobby(WorkSession.HobbyExerciseId), Is.True, "비혼이면 2점으로 열려요");
            source.Work.OfficeBreakup();
            LifeData life = Capture(source);
            Assert.That(life.work_life.hobby_cost_cut, Is.EqualTo(1));
            Assert.That(life.work_life.office_breakup, Is.True);
            Run revived = Revive(life);
            Assert.That(revived.Work.HobbyCostCut, Is.EqualTo(1));
            AssertSameWork(source, revived);
            WorkSessionTests.PassSlot(source.Work, 0);
            WorkSessionTests.PassSlot(revived.Work, 0);
            Assert.That(revived.Work.Performance, Is.EqualTo(source.Work.Performance), "이별 여파도 이어져요");
            Assert.Throws<ArgumentException>(Spoiled(source, l => l.work_life.hobby_cost_cut = 2));
            Assert.Throws<ArgumentException>(Spoiled(source, l => l.work_life.hobby_cost_cut = -1));
            Assert.Throws<ArgumentException>(Spoiled(source, l => l.work_life.hobby_cost_cut = 0), "3점이면 점수가 모자라요");
        }

        [Test]
        public void WorkRestoreDoesNotReplan()
        {
            Run source = Begin(random: new FakeRandom(0.1, 0.2, 0.3, 0.4, 0.5, 0.6, 0.7));
            WorkEventsSaveData planned = source.Work.Events.ToSave();
            int plannedCount = WorkRules.ForcedCount(false) + WorkRules.DeadlinePerYear;
            Assert.That(planned.pending_days, Has.Count.EqualTo(plannedCount));
            var next = new FakeRandom(0.9, 0.9, 0.9, 0.9, 0.9, 0.9, 0.9);
            Run revived = Revive(source, next);
            Assert.That(next.Remaining, Is.EqualTo(7), "되살리기는 무작위를 뽑지 않아요");
            LifeSaveAssert.AreSame(planned, revived.Work.Events.ToSave());
            Assert.That(revived.Work.Performance, Is.EqualTo(source.Work.Performance));
        }

        private static void Transfer(Run run, string state)
        {
            WorkSession work = run.Work;
            if (state == "changed" || state == "seeking")
            {
                work.BeginTransfer();
            }

            if (state == "changed")
            {
                WorkStart next = WorkSessionTests.Start(Career.Office, 4, "A");
                next.CompanyName = "새 회사";
                work.ChangeCompany(next);
            }

            if (state == "resignPending" || state == "resigned")
            {
                work.RequestResign();
            }
        }

        [TestCase("seeking")]
        [TestCase("changed")]
        [TestCase("resignPending")]
        [TestCase("resigned")]
        public void CareerTransferStateKept(string state)
        {
            Run source = Begin();
            SettleYear(source);
            Transfer(source, state);
            if (state == "resigned")
            {
                WorkYear(source);
                source.Work.Settle();
            }

            Run revived = Revive(source);
            AssertSameWork(source, revived);
            AssertSameTransfer(source.Work, revived.Work);
        }

        private static void AssertSameTransfer(WorkSession expected, WorkSession actual)
        {
            Assert.That(actual.CompanyName, Is.EqualTo(expected.CompanyName));
            Assert.That(actual.CompanyGrade, Is.EqualTo(expected.CompanyGrade));
            Assert.That(actual.MonthlyPay, Is.EqualTo(expected.MonthlyPay));
            Assert.That(actual.CompanyYears, Is.EqualTo(expected.CompanyYears));
            Assert.That(actual.CompanyChanges, Is.EqualTo(expected.CompanyChanges));
            Assert.That(actual.ResignPending, Is.EqualTo(expected.ResignPending));
            Assert.That(actual.Resigned, Is.EqualTo(expected.Resigned));
            Assert.That(actual.CanSeekTransfer, Is.EqualTo(expected.CanSeekTransfer));
            Assert.That(actual.TransferOfferPending, Is.EqualTo(expected.TransferOfferPending));
        }

        [Test]
        public void ChangedCompanyKeepsNewStart()
        {
            Run source = Begin();
            SettleYear(source);
            Transfer(source, "changed");
            Run revived = Revive(source);
            Assert.That(revived.Work.CompanyName, Is.EqualTo("새 회사"));
            Assert.That(revived.Work.CompanyGrade, Is.EqualTo("A"));
            Assert.That(revived.Work.CompanyChanges, Is.EqualTo(1));
            Assert.That(revived.Work.CompanyYears, Is.EqualTo(0));
            Assert.That(revived.Work.CanSeekTransfer, Is.False, "올해는 이미 알아봤어요");
        }

        // 8-4 WU-03 지적 ④: EndWork 뒤에도 WorkStartSlot이 옛 값으로 남아도 저장·되살림은 그대로 이어져요 (값은 안 바꿔요).
        [Test]
        public void ResignedSessionRejoinsAfterRestore()
        {
            Run source = Begin();
            SettleYear(source);
            source.Work.RequestResign();
            WorkYear(source);
            source.Work.Settle();
            Assert.That(source.School.IsWorkPhase, Is.False);
            Assert.That(source.School.WorkStartSlot, Is.GreaterThanOrEqualTo(0), "일을 마친 뒤에도 옛 값이 남아요");
            Run revived = Revive(source);
            Assert.That(revived.School.WorkStartSlot, Is.EqualTo(source.School.WorkStartSlot));
            Assert.That(revived.Work.Resigned, Is.True);
            revived.School.AddJobPrepYear();
            for (var i = 0; i < GameCalendar.SlotsPerYear; i++)
            {
                revived.School.Choose(revived.School.BeginSlot().Affordable[0]);
            }

            revived.Work.Rejoin(WorkSessionTests.Start(Career.Office, 2));
            Assert.That(revived.Work.Resigned, Is.False);
            Assert.That(revived.School.WorkStartSlot, Is.EqualTo(revived.School.SlotsDone), "다시 입사하면 새 값이에요");
        }

        private static readonly DateTime s_firstWeekend = new DateTime(2026, 12, 12);
        private static readonly DateTime s_secondWeekend = new DateTime(2026, 12, 20);

        [Test]
        public void WeekendKept()
        {
            Run source = Begin();
            Assert.That(WorkRules.IsWeekend(s_firstWeekend) && WorkRules.IsWeekend(s_secondWeekend), Is.True);
            Assert.That(source.Work.WorkWeekend(s_firstWeekend, false), Is.True);
            Assert.That(source.Work.WorkWeekend(s_secondWeekend, false), Is.True);
            Run revived = Revive(source);
            AssertSameWork(source, revived);
            Assert.That(revived.Work.WorkWeekend(s_secondWeekend, false), Is.False, "같은 날은 다시 못 해요");
            Assert.That(revived.Work.WeekendBlockOn(s_firstWeekend, false), Is.EqualTo(WeekendBlock.DoneToday));
            Assert.That(revived.Work.LastWeekendWork, Is.EqualTo(s_secondWeekend));
            Assert.That(revived.Work.WeekendWeekStreak, Is.EqualTo(2));
            Assert.That(revived.Work.WeekendTokenCount, Is.EqualTo(2));
            Assert.That(revived.Work.WorkWeekend(s_secondWeekend.AddDays(7), false), Is.True);
            Assert.That(revived.Work.WeekendWeekStreak, Is.EqualTo(3), "이어 가요");
        }

        [Test]
        public void WeekendClockGoingBackKeepsLastDate()
        {
            Run source = Begin();
            source.Work.WorkWeekend(s_secondWeekend, false);
            source.Work.WorkWeekend(s_firstWeekend, false);
            Assert.That(source.Work.LastWeekendWork, Is.EqualTo(s_firstWeekend), "시계를 되돌리면 더 이른 날이에요");
            Run revived = Revive(source);
            Assert.That(revived.Work.LastWeekendWork, Is.EqualTo(s_firstWeekend));
            AssertSameWork(source, revived);
        }

        // 4a 리뷰 지적: 번아웃 4칸째에 조기 종료가 나면 연속이 BurnoutSlots로 남는데 그 판도 되살아나요.
        [Test]
        public void EarlyEndAtBurnoutLimitRestores()
        {
            Run source = Begin();
            for (var i = 0; i < WorkRules.BurnoutSlots - 1; i++)
            {
                WorkLeaveTests.EndSlot(source.School, Place.Home, WorkRules.BurnoutMental - 1);
            }

            WorkLeaveTests.EndSlot(source.School, Place.Home, 0, stamina: 0);
            Assert.That(source.School.IsEarlyEnded, Is.True);
            Assert.That(source.Work.BurnoutStreak, Is.EqualTo(WorkRules.BurnoutSlots));
            Run revived = Revive(source);
            Assert.That(revived.Work.BurnoutStreak, Is.EqualTo(WorkRules.BurnoutSlots));
            AssertSameWork(source, revived);
        }

        // 개발자가 4단계까지 오르는 판이에요 (둘째 해 끝에 앱을 출시하고, 서버 증설 제안이 결산 직후 서요).
        private Run LevelFour()
        {
            Run run = Begin(WorkSessionTests.Start(Career.Developer, 1), ability: 100);
            for (var year = 0; year < 20 && run.Work.Level < 4; year++)
            {
                WorkYear(run);
                if (run.Work.TrackPending)
                {
                    run.Work.ChooseTrack(WorkTrack.Tech);
                }

                SettleWithExam(run);
            }

            Assert.That(run.Work.Level, Is.EqualTo(4));
            return run;
        }

        private static void SettleWithExam(Run run)
        {
            if (run.Work.ExamDue)
            {
                run.Work.RecordExam(100, new FakeRandom(WorkSessionTests.NeverSpecial));
            }

            run.Work.Settle();
        }

        private static void DoChoice(Run run, string id)
        {
            ChoiceData choice = Array.Find(TestData.Choices().choices, c => c.id == id);
            WorkSessionTests.Refill(run.School);
            run.School.BeginSlot();
            run.School.ChooseAtPlace(Places.Of(choice), choice);
        }

        // 개발자: 스택 카드, 앱 이월, 그해 앱 수입, 서버 증설을 거절한 상태, 알림이 모두 있는 판이에요.
        private Run DeveloperPlayed()
        {
            Run run = Begin(WorkSessionTests.Start(Career.Developer, 1), ability: 100);
            for (var i = 0; i < 8; i++)
            {
                if (run.Work.YearEndPending)
                {
                    SettleStep(run);
                }

                DoChoice(run, WorkSession.AppId);
            }

            Assert.That(run.Work.App, Is.EqualTo(AppState.Hit));
            return DeveloperDeclined(run);
        }

        private static void SettleStep(Run run)
        {
            if (run.Work.TrackPending)
            {
                run.Work.ChooseTrack(WorkTrack.Tech);
            }

            SettleWithExam(run);
        }

        private static Run DeveloperDeclined(Run run)
        {
            if (run.Work.YearEndPending)
            {
                SettleStep(run);
            }

            while (run.Work.Level < 4)
            {
                WorkSessionTests.Year(run.School, Place.Home);
                SettleStep(run);
            }

            Assert.That(run.Work.ServerOfferPending, Is.True);
            run.Work.ChooseServers(false);
            DoChoice(run, WorkSession.StudyCodingId);
            WorkSessionTests.PassSlot(run.Work, 0);
            return run;
        }

        [Test]
        public void DeveloperKept()
        {
            Run source = DeveloperPlayed();
            Assert.That(source.Work.StackTotal, Is.GreaterThan(0));
            Assert.That(Capture(source).career.year_app, Is.GreaterThan(0));
            Assert.That(Capture(source).dev.stack_carry, Is.Not.EqualTo(0), "이월이 0이면 저장을 못 봐요");
            Run revived = Revive(source);
            AssertSameWork(source, revived);
            Assert.That(revived.Work.TakeNews(), Is.EqualTo(source.Work.TakeNews()));
            DoChoice(source, WorkSession.StudyCodingId);
            DoChoice(revived, WorkSession.StudyCodingId);
            AssertSameWork(source, revived);
            Assert.That(revived.Work.ServerOfferPending, Is.False);
            Assert.That(source.Work.ServerOfferPending, Is.False);
            WorkSessionTests.PassWholeYear(source.Work);
            WorkSessionTests.PassWholeYear(revived.Work);
            AssertSameReport(source.Work.Preview(), revived.Work.Preview());
        }

        // 4a 리뷰 지적: 해 중간의 이월(실적·스택·앱)이 저장돼요. 한 해를 다 채우면 이월이 0으로 돌아오고 앱은 출시하면 더 안
        // 쌓여서, 해 끝 판(WorkRoundTrip·DeveloperKept)으로는 이월이 저장되는지 볼 수 없어요.
        [Test]
        public void MidYearCarriesKept()
        {
            Run source = Begin(WorkSessionTests.Start(Career.Developer, 1), ability: 100);
            WorkSessionTests.Slot(source.School, Place.Work);
            DoChoice(source, WorkSession.StudyCodingId);
            DoChoice(source, WorkSession.AppId);
            CareerData career = Capture(source).career;
            Assert.That(career.performance_carry, Is.Not.EqualTo(0));
            Assert.That(Capture(source).dev.stack_carry, Is.Not.EqualTo(0));
            Assert.That(Capture(source).dev.app_carry, Is.Not.EqualTo(0));
            Run revived = Revive(source);
            AssertSameWork(source, revived);
            DoChoice(source, WorkSession.AppId);
            DoChoice(revived, WorkSession.AppId);
            AssertSameWork(source, revived);
            Assert.That(revived.Work.AppProgress, Is.EqualTo(source.Work.AppProgress));
        }

        // 8-4 WU-04 지적 ③: 서버 증설을 고른 뒤에는 해 중간에 불러와도 카드가 다시 오지 않고, 장애가 이미 뜬 해에 고르면
        // 올해 일정에서 뺄 것이 없어서 false예요.
        [Test]
        public void ServerCardNotAgainAfterRestore()
        {
            Run source = LevelFour();
            int waiting = source.Work.Events.Waiting;
            source.Work.ChooseServers(true);
            Assert.That(source.Work.Events.Waiting, Is.EqualTo(waiting - 1), "올해 아직 안 뜬 장애 하나를 뺐어요");
            Assert.That(source.Work.ServersExpanded, Is.True);
            WorkSessionTests.Slot(source.School, Place.Home);
            Run revived = Revive(source);
            Assert.That(revived.Work.ServerOfferPending, Is.False);
            Assert.That(revived.Work.ServersExpanded, Is.True);
            AssertSameWork(source, revived);
            Assert.Throws<InvalidOperationException>(() => revived.Work.ChooseServers(true));
        }

        [Test]
        public void ServerChoiceAfterOutagesFiredDropsNothing()
        {
            Run run = LevelFour();
            run.Work.Events.PassDay(WorkEvents.DaysPerYear - 1, true);
            int waiting = run.Work.Events.Waiting;
            run.Work.ChooseServers(true);
            Assert.That(run.Work.Events.Waiting, Is.EqualTo(waiting), "올해 장애는 이미 줄을 섰어요");
            Run revived = Revive(run);
            Assert.That(revived.Work.ServerOfferPending, Is.False);
            AssertSameWork(run, revived);
        }

        // 8-4 WU-04 지적 ②: 정년퇴직한 뒤에는 서버 증설 제안이 거짓이에요 (3단계에서 4단계로 오르는 결산이 정년과 겹쳐요).
        [Test]
        public void ServerOfferOffAfterRetire()
        {
            Run run = Begin(WorkSessionTests.Start(Career.Developer, 1), ability: 100);
            for (var year = 0; year < 20 && !AboutToReachLevelFour(run); year++)
            {
                SettleStep(run);
            }

            Assert.That(run.Work.Level, Is.EqualTo(3));

            while (run.School.Age < WorkRules.RetireAge)
            {
                run.School.AddLeaveYear();
            }

            Assert.That(run.Work.Preview().Retired, Is.True);
            run.Work.Settle();
            Assert.That(run.Work.IsRetired && run.Work.Level == 4, Is.True);
            Assert.That(run.Work.CompanyYears, Is.GreaterThanOrEqualTo(1));
            Assert.That(run.Work.ServerOfferPending, Is.False);
        }

        // 한 해를 지나 3단계의 승진 결산을 기다리는지 (이 해를 결산하면 4단계예요).
        private static bool AboutToReachLevelFour(Run run)
        {
            WorkYear(run);
            if (run.Work.TrackPending)
            {
                run.Work.ChooseTrack(WorkTrack.Tech);
            }

            if (run.Work.ExamDue)
            {
                run.Work.RecordExam(100, new FakeRandom(WorkSessionTests.NeverSpecial));
            }

            return run.Work.Level == 3 && run.Work.Preview().Promotion == PromotionOutcome.Promoted;
        }

        [Test]
        public void EventsRoundTrip()
        {
            Run source = Begin(random: new FakeRandom(0.1, 0.2, 0.3, 0.4, 0.5, 0.6));
            WorkEvents events = source.Work.Events;
            events.Schedule(WorkEventKind.StockRumor, 300);
            events.PassDay(events.ToSave().pending_days[0], true);
            Assert.That(events.Active, Is.Not.Null);
            events.PassDay(365, true);
            events.Tick(4.5f);
            WorkEventsSaveData saved = events.ToSave();
            Assert.That(saved.queue.Count, Is.GreaterThan(0));
            Assert.That(saved.active_remaining, Is.EqualTo(WorkEvents.LifeSeconds - 4.5f).Within(0.001f));
            Run revived = Revive(source);
            LifeSaveAssert.AreSame(saved, revived.Work.Events.ToSave());
            Assert.That(revived.Work.Events.Active.Remaining, Is.EqualTo(events.Active.Remaining));
            Assert.That(revived.Work.Events.Waiting, Is.EqualTo(events.Waiting));
        }

        [Test]
        public void EventsKeepPendingDaysAndRemaining()
        {
            var events = new WorkEvents();
            events.Schedule(WorkEventKind.ForcedOvertime, 40);
            events.Schedule(WorkEventKind.DeadlineOvertime, 80);
            events.Schedule(WorkEventKind.ServerOutage, 10);
            events.PassDay(10, true);
            events.Tick(4.5f);
            Assert.That(events.Active.Remaining, Is.EqualTo(3.5f));
            var revived = new WorkEvents();
            revived.Restore(events.ToSave());
            Assert.That(revived.Active.Kind, Is.EqualTo(WorkEventKind.ServerOutage));
            Assert.That(revived.Active.Remaining, Is.EqualTo(3.5f));
            Assert.That(revived.Waiting, Is.EqualTo(2));
            LifeSaveAssert.AreSame(events.ToSave(), revived.ToSave());
            Assert.That(revived.Drop(WorkEventKind.DeadlineOvertime), Is.True, "날이 안 된 사건이 살아 있어요");
        }

        [Test]
        public void ExamRunKept()
        {
            Run source = ThirdYearWaitingWithoutExam();
            InterviewSession exam = InterviewSession.PromotionExam(
                TestData.Bank(), Career.Office, "C", 2, new SystemRandom(11));
            exam.Answer(0);
            exam.Answer(0);
            source.Work.ExamRun = exam;
            Run revived = Revive(source);
            Assert.That(revived.Work.ExamRun, Is.Not.Null);
            Assert.That(revived.Work.ExamRun.Index, Is.EqualTo(2));
            LifeSaveAssert.AreSame(exam.ToSave(), revived.Work.ExamRun.ToSave());
            Assert.That(Capture(revived).career.has_exam_run, Is.True);
            Assert.That(Capture(Revive(ThirdYearWaitingWithoutExam())).career.has_exam_run, Is.False);
        }

        private Run ThirdYearWaitingWithoutExam()
        {
            Run run = Begin();
            SettleYear(run);
            SettleYear(run);
            WorkYear(run);
            return run;
        }

        [Test]
        public void SpecialWonKept()
        {
            Run source = Begin(WorkSessionTests.Start(Career.Developer, 4), ability: 100);
            for (var i = 0; i < 2; i++)
            {
                SettleYear(source);
            }

            WorkYear(source);
            for (var i = 0; i < 25; i++)
            {
                source.Work.HandleOutage();
            }

            source.Work.RecordExam(100, new FakeRandom(0.0));
            Assert.That(Capture(source).career.special_won, Is.True);
            Run revived = Revive(source);
            Assert.That(revived.Work.Preview().Special, Is.True);
            AssertSameReport(source.Work.Preview(), revived.Work.Preview());
        }

        // ---- 대출 장부 하나 (S14) ----

        private static LifeSections StageSections(StageRoundTripTests.Stage stage, Func<WorkSession> current,
            Func<WorkStart, WorkSession> create)
        {
            var sections = new LifeSections();
            sections.Add(new SchoolSection(stage.School));
            sections.Add(new AdmissionSection(stage.Admission));
            sections.Add(new UniversitySection(stage.University));
            sections.Add(new LoanSection(stage.University.Loan));
            sections.Add(new JobSection(stage.Job));
            sections.Add(new WorkSection(current, create));
            sections.Add(new EventsSection(current));
            sections.Add(new SlotSection(stage.School));
            return sections;
        }

        // 대학 대출이 있는 판에서 입사해요. 직장은 대학의 장부와 같은 객체를 받아요 (컨트롤러 StartWork와 같아요).
        private static WorkSession Enter(StageRoundTripTests.Stage stage)
        {
            stage.Job.Detach();
            var work = new WorkSession(stage.School, WorkStart.From(stage.Job.Hire), stage.University.Loan);
            work.Begin();
            return work;
        }

        [Test]
        public void LoanSharedOnce()
        {
            StageRoundTripTests.Stage source = StageRoundTripTests.JoinedStage();
            WorkSession sourceWork = Enter(source);
            Assert.That(sourceWork.Loan, Is.SameAs(source.University.Loan));
            sourceWork.Loan.Repay(500000);
            var life = new LifeData();
            StageSections(source, () => sourceWork, start => null).CaptureAll(life);
            Assert.That(life.loans.repaid, Is.EqualTo(500000));

            StageRoundTripTests.Stage target = StageRoundTripTests.Blank(source.Table);
            WorkSession revived = null;
            LifeSections sections = StageSections(target, () => revived, start => revived = new WorkSession(
                target.School, start, target.University.Started ? target.University.Loan : new LoanLedger(),
                new FakeRandom()));
            Assert.That(sections.RestoreAll(life), Is.Null);
            Assert.That(revived.Loan, Is.SameAs(target.University.Loan));
            LifeSaveAssert.AreSame(sourceWork.Loan.ToSave(), revived.Loan.ToSave());
            Assert.That(revived.Loan.Balance, Is.GreaterThan(0));
            Assert.That(revived.Loan.Repaid, Is.EqualTo(500000));
            Assert.That(revived.Level, Is.EqualTo(sourceWork.Level));
            Assert.That(revived.CompanyName, Is.EqualTo(sourceWork.CompanyName));
        }

        // ---- 나쁜 값 (S9) ----

        private static TestDelegate RestoreOf(Run source, Action<LifeData> spoil, Run target)
        {
            return () =>
            {
                LifeData life = Capture(source);
                spoil(life);
                WorkStart start = WorkStart.From(life.work_start);
                target.Work = new WorkSession(target.School, start, target.Loan, target.Random);
                target.Work.Restore(life.career, life.work_life, life.dev);
            };
        }

        private Run Fresh(Run source)
        {
            var target = new Run { School = NewSchool(_rules) };
            target.School.Restore(source.School.ToSave());
            target.School.RestoreSlot(source.School.ToSlotSave());
            return target;
        }

        private TestDelegate Spoiled(Run source, Action<LifeData> spoil) =>
            RestoreOf(source, spoil, Fresh(source));

        [Test]
        public void BadWorkDataIsReportedAsArgumentExceptions()
        {
            Run source = ThirdYearWaiting();
            Assert.DoesNotThrow(Spoiled(source, life => { }));
            Assert.Throws<ArgumentException>(Spoiled(source, life => life.career.level = 99));
            Assert.Throws<ArgumentException>(Spoiled(source, life => life.career.level = 0));
            Assert.Throws<ArgumentException>(Spoiled(source, life => life.career.repay_percent = 7));
            Assert.Throws<ArgumentException>(Spoiled(source, life => life.career.reputation = 101));
            Assert.Throws<ArgumentException>(Spoiled(source, life => life.career.track = 9));
            Assert.Throws<ArgumentException>(Spoiled(source, life => life.career.pending_leave = -1));
            Assert.Throws<ArgumentException>(Spoiled(source, life => life.career.performance_carry = 365));
            Assert.Throws<ArgumentException>(Spoiled(source, life => life.career.company_years = 9));
            Assert.Throws<ArgumentException>(Spoiled(source, life => life.career.exam_taken = false));
            Assert.Throws<ArgumentException>(Spoiled(source, life => life.career.resigned = true));
            Assert.Throws<ArgumentException>(Spoiled(source, life => life.career.attached = false));
        }

        [Test]
        public void BadBalanceWeekendAndDeveloperDataIsReported()
        {
            Run source = Begin(WorkSessionTests.Start(Career.Developer, 4));
            source.Work.WorkWeekend(s_firstWeekend, false);
            Assert.DoesNotThrow(Spoiled(source, life => { }));
            Assert.Throws<ArgumentException>(Spoiled(source, life => life.work_life.hobbies.Add("취미_없음")));
            Assert.Throws<ArgumentException>(Spoiled(source, life => life.work_life.life_points = 5));
            Assert.Throws<ArgumentException>(Spoiled(source, life => life.work_life.weekend_days[0] = "2026-13-45"));
            Assert.Throws<ArgumentException>(Spoiled(source, life => life.work_life.weekend_days[0] = "12/12/2026"));
            Assert.Throws<ArgumentException>(Spoiled(source, life => life.work_life.last_weekend_work = "2026-12-13"));
            Assert.Throws<ArgumentException>(Spoiled(source, life => life.work_life.weekend_work_total = 2));
            Assert.Throws<ArgumentException>(Spoiled(source, life => life.dev.stacks[0] = 4));
            Assert.Throws<ArgumentException>(Spoiled(source, life => life.dev.app = 2));
            Assert.Throws<ArgumentException>(Spoiled(source, life => life.dev.tech_debt = 101));
            Assert.Throws<ArgumentException>(Spoiled(source, life => life.dev.servers_expanded = true));
            Assert.Throws<ArgumentException>(Spoiled(source, life => life.dev.news = 99));
        }

        [Test]
        public void BadWorkStartIsReported()
        {
            Run source = Begin();
            LifeData life = Capture(source);
            Assert.DoesNotThrow(() => WorkStart.From(life.work_start));
            Assert.Throws<ArgumentException>(() => WorkStart.From(new WorkStartSaveData()));
            life.work_start.company_grade = "Z";
            Assert.Throws<ArgumentException>(() => WorkStart.From(life.work_start));
            life = Capture(source);
            life.work_start.career = 7;
            Assert.Throws<ArgumentException>(() => WorkStart.From(life.work_start));
            life = Capture(source);
            life.work_start.base_pay = 0;
            Assert.Throws<ArgumentException>(() => WorkStart.From(life.work_start));
            Assert.Throws<ArgumentNullException>(() => WorkStart.From((WorkStartSaveData)null));
        }

        [Test]
        public void RestoreRejectsUsedSessionOrMismatchedSchool()
        {
            Run source = ThirdYearWaiting();
            LifeData life = Capture(source);
            Assert.Throws<InvalidOperationException>(() => source.Work.Restore(life.career, life.work_life, life.dev));
            var work = new WorkSession(NewSchool(_rules), WorkStart.From(life.work_start), new LoanLedger());
            Assert.Throws<InvalidOperationException>(() => work.Restore(life.career, life.work_life, life.dev));
            Assert.Throws<ArgumentNullException>(() => work.Restore(null, life.work_life, life.dev));
        }

        [Test]
        public void FailedRestoreLeavesSessionFresh()
        {
            Run source = ThirdYearWaiting();
            Run target = Fresh(source);
            LifeData life = Capture(source);
            var work = new WorkSession(target.School, WorkStart.From(life.work_start), target.Loan, target.Random);
            life.dev.tech_debt = -1;
            Assert.Throws<ArgumentException>(() => work.Restore(life.career, life.work_life, life.dev));
            Assert.That(work.PayCount, Is.EqualTo(0));
            Assert.That(work.Level, Is.EqualTo(1));
            life = Capture(source);
            Assert.DoesNotThrow(() => work.Restore(life.career, life.work_life, life.dev));
            Assert.That(work.PayCount, Is.EqualTo(source.Work.PayCount));
        }

        [Test]
        public void BadEventsDataIsReported()
        {
            Run source = Begin();
            WorkEventsSaveData good = source.Work.Events.ToSave();
            Assert.DoesNotThrow(() => new WorkEvents().Restore(good));
            Assert.Throws<ArgumentException>(() => new WorkEvents().Restore(With(good, d => d.pending_kinds[0] = 9)));
            Assert.Throws<ArgumentException>(() => new WorkEvents().Restore(With(good, d => d.pending_days[0] = 365)));
            Assert.Throws<ArgumentException>(() => new WorkEvents().Restore(With(good, d => d.pending_days.Add(1))));
            Assert.Throws<ArgumentException>(() => new WorkEvents().Restore(With(good, d => d.queue.Add(0))));
            Assert.Throws<ArgumentException>(() => new WorkEvents().Restore(With(good, d => d.queue_days.Add(1))));
            Assert.Throws<ArgumentException>(() => new WorkEvents().Restore(With(good, d => d.has_active = true)));
            Assert.Throws<ArgumentException>(() => new WorkEvents().Restore(With(good, d =>
            {
                d.has_active = true;
                d.active_remaining = WorkEvents.LifeSeconds + 1f;
            })));
            Assert.Throws<InvalidOperationException>(() => source.Work.Events.Restore(good), "찬 대기열에는 안 돼요");
        }

        private static WorkEventsSaveData With(WorkEventsSaveData source, Action<WorkEventsSaveData> change)
        {
            var copy = new WorkEventsSaveData
            {
                pending_days = new List<int>(source.pending_days), pending_kinds = new List<int>(source.pending_kinds),
                queue = new List<int>(source.queue), queue_days = new List<int>(source.queue_days),
                has_active = source.has_active, active_kind = source.active_kind, active_day = source.active_day,
                active_remaining = source.active_remaining,
            };
            change(copy);
            return copy;
        }

        [Test]
        public void EventsSectionRejectsEventsWithoutWork()
        {
            Run source = Begin();
            LifeData life = Capture(source);
            var none = new LifeSections();
            none.Add(new EventsSection(() => null));
            Assert.That(none.RestoreAll(life), Is.EqualTo("사건"));
            Assert.That(none.RestoreAll(new LifeData()), Is.Null, "직장이 없고 사건도 없으면 괜찮아요");
            Assert.Throws<ArgumentNullException>(() => new EventsSection(null));
            Assert.Throws<ArgumentNullException>(() => new WorkSection(null, start => null));
            Assert.Throws<ArgumentNullException>(() => new WorkSection(() => null, null));
        }

        [Test]
        public void WorkSectionNamesBadWork()
        {
            Run source = ThirdYearWaiting();
            LifeData life = Capture(source);
            life.career.level = 99;
            var target = new Run { School = NewSchool(_rules) };
            Assert.That(SectionsFor(target).RestoreAll(life), Is.EqualTo("직장"));
            Assert.That(Revive(Capture(source)).Work.Level, Is.EqualTo(source.Work.Level));
        }

        [Test]
        public void NoWorkCapturesDefaults()
        {
            var life = new LifeData();
            var sections = new LifeSections();
            sections.Add(new WorkSection(() => null, start => throw new InvalidOperationException()));
            sections.Add(new EventsSection(() => null));
            sections.CaptureAll(life);
            Assert.That(life.work_start.has_start, Is.False);
            Assert.That(sections.RestoreAll(life), Is.Null, "직장이 없으면 만들지 않아요");
        }

        // 육아휴직 해 심사의 시작값이 없던 예전 세이브(-1)를 한 해 가운데 불러오면 불러온 때 실적을 시작값으로 봐요. 그 해에
        // 휴직해도 실적이 부풀지 않아요 (구현계획_가족 Task 7 리뷰).
        [Test]
        public void OldSaveLeaveYearNotInflated()
        {
            Run run = Begin(WorkSessionTests.Start(Career.Office, 1), null, 60);
            WorkSessionTests.Slot(run.School, Place.Work);
            WorkSessionTests.Slot(run.School, Place.Work);
            LifeData life = Capture(run);
            life.work_life.year_start_performance = -1;
            Run old = Revive(life);
            int loaded = old.Work.Performance;

            old.Work.StartParentalLeave(2);
            WorkSessionTests.ParentingSlot(old.School);
            WorkSessionTests.ParentingSlot(old.School);
            old.Work.RecordExam(50, new FakeRandom(WorkSessionTests.NeverSpecial));

            double expected = WorkRules.PromotionScore(loaded, old.Work.Reputation, old.Work.BossFavor, 50);
            Assert.That(old.Work.Preview().Score, Is.EqualTo(expected));
            Assert.That(Capture(old).work_life.year_start_performance, Is.EqualTo(loaded));
        }
    }
}
