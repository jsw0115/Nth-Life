using System;
using NUnit.Framework;
using NthLife.Core;
using NthLife.DataModels;
using NthLife.Gauges;
using NthLife.Life;

namespace NthLife.Tests
{
    /// <summary>
    /// 회사 근속·이직·사직·재입사 (구현계획_이직휴직 Task 3, C5·C7~C11, 결정 345·413, 인생 초안 2-4·3-3).
    /// 세션 만들기와 칸 진행은 뼈대 WorkSessionTests의 도우미를 써요.
    /// </summary>
    public sealed class WorkTransferTests
    {
        private const int Basic = WorkSessionTests.Basic;
        private const double NeverSpecial = WorkSessionTests.NeverSpecial;
        private PrototypeRulesData _rules;

        [SetUp]
        public void SetUp() => _rules = TestData.Rules();

        private static WorkStart Start(int firstYears = 4, string grade = "C") =>
            WorkSessionTests.Start(Career.Office, firstYears, grade);

        private (SchoolLifeSession school, WorkSession work) Begun(int ability, WorkStart start) =>
            Begin(WorkSessionTests.FinishedJobPrep(_rules), ability, start);

        // 진로 능력치를 ability로 맞추고 세션 난수를 늘 0으로 해서 직장을 시작해요 (앱은 대박, 스택 카드는 첫 종류).
        private static (SchoolLifeSession school, WorkSession work) Begin(
            SchoolLifeSession school, int ability, WorkStart start)
        {
            WorkSessionTests.Refill(school);
            GaugeType type = JobPrepRules.CareerAbility(start.Career, start.Education);
            school.AddGauge(type, ability - school.Gauges.Get(type));
            var work = new WorkSession(school, start, new LoanLedger(), new FakeRandom());
            work.Begin();
            return (school, work);
        }

        // 휴직 해를 leaveYears 더한 뒤(나이만 늘어요) 능력치 50·C급 회사원으로 시작해요. 38이면 59세예요.
        private (SchoolLifeSession school, WorkSession work) BegunAfterLeave(int leaveYears)
        {
            SchoolLifeSession school = WorkSessionTests.FinishedJobPrep(_rules);
            for (var i = 0; i < leaveYears; i++)
            {
                school.AddLeaveYear();
            }

            return Begin(school, 50, Start());
        }

        // [집]으로 한 해를 지나 결산해요. 시험 해면 그해 실적을 점수로 넣어요.
        private static YearEndReport SettleYear(SchoolLifeSession school, WorkSession work)
        {
            WorkSessionTests.Year(school, Place.Home);
            return WorkSessionTests.SettleWithExam(work);
        }

        // 정년까지 해마다 결산하고 마지막 결산 카드를 돌려줘요.
        private static YearEndReport SettleToRetirement(SchoolLifeSession school, WorkSession work)
        {
            YearEndReport last = null;
            for (var year = 0; year < 50 && !work.IsRetired; year++)
            {
                last = SettleYear(school, work);
            }

            Assert.That(work.IsRetired, Is.True);
            return last;
        }

        // 시험 0점으로 한 해를 누락해요.
        private static void MissYear(SchoolLifeSession school, WorkSession work)
        {
            WorkSessionTests.Year(school, Place.Home);
            work.RecordExam(0, new FakeRandom(NeverSpecial));
            Assert.That(work.Settle().Promotion, Is.EqualTo(PromotionOutcome.Missed));
        }

        // 그 보기로 칸 하나를 끝까지 지나요.
        private static void Do(SchoolLifeSession school, string choiceId)
        {
            ChoiceData choice = Array.Find(TestData.Choices().choices, c => c.id == choiceId);
            WorkSessionTests.Refill(school);
            school.BeginSlot();
            school.ChooseAtPlace(Places.Of(choice), choice);
        }

        // 칸마다 보기 ids로 지나고 남은 칸은 [집]으로 지나 결산해요. 트랙은 기술, 시험은 100점(특급은 늘 떨어짐)이에요.
        private static void DevYear(SchoolLifeSession school, WorkSession work, params string[] ids)
        {
            foreach (string id in ids)
            {
                Do(school, id);
            }

            FinishDevYear(school, work);
        }

        // 남은 칸을 [집]으로 지나고, 트랙을 골라야 하면 기술, 시험 해면 100점을 넣어 결산해요.
        private static void FinishDevYear(SchoolLifeSession school, WorkSession work)
        {
            while (!work.YearEndPending)
            {
                WorkSessionTests.Slot(school, Place.Home);
            }

            if (work.TrackPending)
            {
                work.ChooseTrack(WorkTrack.Tech);
            }

            if (work.ExamDue)
            {
                work.RecordExam(100, new FakeRandom(NeverSpecial));
            }

            work.Settle();
        }

        // 4단계 개발자 판: 1~2년째 앱 8칸(대박), 3년째 리팩토링 1칸(부채 20 → 0, 보너스 1), 4년째 공부 4칸(스택 카드 3장),
        // 11번째 결산으로 4단계, 서버 증설, 12년째 리팩토링 2칸(부채 90 → 30, 보너스 2).
        private (SchoolLifeSession school, WorkSession work) DevBoard()
        {
            var (school, work) = Begun(100, WorkSessionTests.Start(Career.Developer, 1));
            string app = WorkSession.AppId;
            string study = WorkSession.StudyCodingId;
            DevYear(school, work, app, app, app, app);
            DevYear(school, work, app, app, app, app);
            DevYear(school, work, WorkSession.RefactorId);
            DevYear(school, work, study, study, study, study);
            for (var year = 0; year < 20 && work.Level < 4; year++)
            {
                DevYear(school, work);
            }

            work.ChooseServers(true);
            Do(school, WorkSession.RefactorId);
            Do(school, WorkSession.RefactorId);
            AssertDevBoard(work);
            return (school, work);
        }

        private static void AssertDevBoard(WorkSession work)
        {
            Assert.That(work.TotalYears, Is.EqualTo(11));
            Assert.That(work.Level, Is.EqualTo(4));
            Assert.That(work.TechDebt, Is.EqualTo(30));
            Assert.That(work.RefactorBonus, Is.EqualTo(2));
            Assert.That(work.RefactoredThisYear, Is.True);
            Assert.That(work.ServersExpanded, Is.True);
            Assert.That(work.StackTotal, Is.EqualTo(3));
            Assert.That(work.App, Is.EqualTo(AppState.Hit));
            Assert.That(work.AppProgress, Is.EqualTo(WorkRules.AppSlots));
        }

        // 결정 413: 회사에 딸린 개발자 상태만 처음으로, 스택 카드·앱은 이어져요.
        private static void AssertCompanyDevReset(WorkSession work)
        {
            Assert.That(work.TechDebt, Is.EqualTo(0));
            Assert.That(work.RefactorBonus, Is.EqualTo(0));
            Assert.That(work.RefactoredThisYear, Is.False);
            Assert.That(work.LastDebtCut, Is.EqualTo(0));
            Assert.That(work.ServersExpanded, Is.False);
            Assert.That(work.ServerOfferPending, Is.False, "증설 카드는 다음 결산 뒤에 다시 물어요");
            Assert.That(work.StackTotal, Is.EqualTo(3));
            Assert.That(work.App, Is.EqualTo(AppState.Hit));
            Assert.That(work.AppProgress, Is.EqualTo(WorkRules.AppSlots));
            Assert.That(work.Level, Is.EqualTo(4));
        }

        // C5: 이직 없는 판의 정년 퇴직금은 뼈대(RetireAt60: 월급 × 전체 근속)와 같아요.
        [Test]
        public void RetireSeveranceUnchanged()
        {
            var (school, work) = BegunAfterLeave(38);
            WorkSessionTests.Year(school, Place.Home);
            Assert.That(work.Preview().Severance, Is.EqualTo(Basic), "59세 입사, 1년");
            work.Settle();
            Assert.That(work.CompanyYears, Is.EqualTo(1));
            Assert.That(work.CompanyYears, Is.EqualTo(work.TotalYears));

            var (school5, work5) = BegunAfterLeave(34);
            YearEndReport last = SettleToRetirement(school5, work5);
            Assert.That(work5.Level, Is.EqualTo(1));
            Assert.That(last.Severance, Is.EqualTo(Basic * 5));
            Assert.That(last.Severance, Is.EqualTo(work5.MonthlyPay * work5.TotalYears));
            Assert.That(work5.CompanyYears, Is.EqualTo(5));
            Assert.That(work5.CompanyYears, Is.EqualTo(work5.TotalYears));
        }

        // 첫 승진 4년·능력치 84로 5년을 결산해 대리(근속 1년, 그 회사 5년)가 돼요.
        private (SchoolLifeSession school, WorkSession work) AtDaeri()
        {
            var (school, work) = Begun(84, Start());
            for (var year = 0; year < 5; year++)
            {
                SettleYear(school, work);
            }

            Assert.That(work.RankName, Is.EqualTo("대리"));
            Assert.That(work.Level, Is.EqualTo(2));
            Assert.That(work.YearsInRank, Is.EqualTo(1));
            Assert.That(work.TotalYears, Is.EqualTo(5));
            Assert.That(work.CompanyYears, Is.EqualTo(5));
            return (school, work);
        }

        // 이직해도 이어지는 값: 직급, 직급 근속, 전체 근속, 실적, 평판, 번아웃 연속.
        private static int[] Kept(WorkSession work) => new[]
        {
            work.Level, work.YearsInRank, work.TotalYears, work.Performance, work.Reputation, work.BurnoutStreak,
        };

        // 새 회사 값: 호감 50, 그 회사 근속 0, A급, 월급 = round(round(3801710 × 1.05) × 1.25).
        private static void AssertNewCompany(WorkSession work)
        {
            Assert.That(work.BossFavor, Is.EqualTo(WorkRules.StartBossFavor));
            Assert.That(work.CompanyYears, Is.EqualTo(0));
            Assert.That(work.CompanyGrade, Is.EqualTo("A"));
            Assert.That(WorkRules.Negotiated(3801710), Is.EqualTo(3991796));
            Assert.That(work.MonthlyPay, Is.EqualTo(4989745), "round(round(3801710 × 1.05) × 1.25)");
        }

        // 여섯째 해 첫 칸을 멘탈 29로 끝내고(번아웃 연속 1) 야근 거절(호감 45)·장애 대응(평판 52, 실적 +3)을 해요.
        private static void StirBeforeTransfer(SchoolLifeSession school, WorkSession work)
        {
            WorkLeaveTests.EndSlot(school, Place.Home, WorkRules.BurnoutMental - 1);
            work.DeclineOvertime();
            work.HandleOutage();
            Assert.That(work.BurnoutStreak, Is.EqualTo(1));
            Assert.That(work.BossFavor, Is.Not.EqualTo(WorkRules.StartBossFavor));
            Assert.That(work.MonthlyPay, Is.EqualTo(2500000));
        }

        // C8: 해 중간에 바로 바뀌어요. 옛 회사 퇴직금(월급 × 그 회사 근속)을 받고, 직급·근속·실적·평판·번아웃 연속은
        // 이어지고 호감은 50.
        [Test]
        public void ChangeCompanyKeepsRank()
        {
            var (school, work) = AtDaeri();
            StirBeforeTransfer(school, work);
            int[] kept = Kept(work);
            long money = school.Money;

            work.BeginTransfer();
            WorkStart next = Start(grade: "A");
            next.BasePay = 3801710;
            Assert.That(work.ChangeCompany(next), Is.EqualTo(2500000 * 5));
            Assert.That(school.Money - money, Is.EqualTo(2500000 * 5));
            Assert.That(Kept(work), Is.EqualTo(kept), "직급·직급 근속·전체 근속·실적·평판·번아웃 연속");
            Assert.That(work.Level, Is.EqualTo(2));
            AssertNewCompany(work);
            Assert.That(next.BasePay, Is.EqualTo(3801710), "넘긴 값은 바꾸지 않아요");
            Assert.Throws<InvalidOperationException>(() => work.ChangeCompany(next), "한 번 알아보기에 한 번");
        }

        // C7: 결산을 1번 이상 마친 뒤, 한 해에 한 번. 사직 예약이 있으면 못 해요.
        [Test]
        public void TransferOncePerYear()
        {
            var (school, work) = Begun(50, Start());
            Assert.That(work.CanSeekTransfer, Is.False);
            Assert.Throws<InvalidOperationException>(() => work.BeginTransfer());
            SettleYear(school, work);
            Assert.That(work.CanSeekTransfer, Is.True);
            work.BeginTransfer();
            Assert.That(work.CanSeekTransfer, Is.False);
            Assert.Throws<InvalidOperationException>(() => work.BeginTransfer());
            SettleYear(school, work);
            Assert.That(work.CanSeekTransfer, Is.True);

            work.RequestResign();
            Assert.That(work.CanSeekTransfer, Is.False, "사직 예약이 있으면 못 해요");
            work.CancelResign();
            Assert.That(work.CanSeekTransfer, Is.True);
        }

        // 결정 485: 육아휴직 칸이 남아 있으면 이직을 못 해요. 휴직이 끝나면 다시 돼요 (사직은 그대로 돼요).
        [Test]
        public void NoTransferDuringParentalLeave()
        {
            var (school, work) = Begun(50, Start());
            SettleYear(school, work);
            Assert.That(work.CanSeekTransfer, Is.True);
            work.StartParentalLeave(1);
            Assert.That(work.CanSeekTransfer, Is.False, "휴직 중에는 못 해요");
            Assert.Throws<InvalidOperationException>(() => work.BeginTransfer());
            WorkSessionTests.ParentingSlot(school);
            Assert.That(work.OnParentalLeave, Is.False);
            Assert.That(work.CanSeekTransfer, Is.True, "휴직이 끝나면 돼요");
        }

        // [회사]로 한 해를 지나(실적 +15) 시험 100점으로 결산해요.
        private static PromotionOutcome PassYear(SchoolLifeSession school, WorkSession work)
        {
            WorkSessionTests.Year(school, Place.Work);
            work.RecordExam(100, new FakeRandom(NeverSpecial));
            return work.Settle().Promotion;
        }

        // C9: 두 번째 누락부터 누락할 때마다 제안이 떠요. 합격하면 꺼져요.
        [Test]
        public void OfferAfterSecondMiss()
        {
            var (school, work) = Begun(58, Start(firstYears: 1));
            MissYear(school, work);
            Assert.That(work.MissStreak, Is.EqualTo(1));
            Assert.That(work.TransferOfferPending, Is.False);
            MissYear(school, work);
            Assert.That(work.TransferOfferPending, Is.True);
            work.DeclineTransferOffer();
            Assert.That(work.TransferOfferPending, Is.False);
            Assert.Throws<InvalidOperationException>(() => work.DeclineTransferOffer());

            MissYear(school, work);
            Assert.That(work.MissStreak, Is.EqualTo(3));
            Assert.That(work.TransferOfferPending, Is.True);
            work.BeginTransfer();
            Assert.That(work.TransferOfferPending, Is.False, "면접 보기도 제안을 꺼요");
            Assert.That(PassYear(school, work), Is.EqualTo(PromotionOutcome.Promoted));
            Assert.That(work.TransferOfferPending, Is.False);
        }

        // [집]으로 칸 count개를 지나요.
        private static void SlotsHome(SchoolLifeSession school, int count)
        {
            for (var i = 0; i < count; i++)
            {
                WorkSessionTests.Slot(school, Place.Home);
            }
        }

        // 둘째 해 두 칸 뒤 사직서를 내고, 남은 칸도 월급이 나오는지 봐요.
        private static void ResignMidYear(SchoolLifeSession school, WorkSession work)
        {
            SlotsHome(school, 2);
            work.RequestResign();
            Assert.That(work.ResignPending, Is.True);
            Assert.Throws<InvalidOperationException>(() => work.RequestResign());
            for (var slot = 2; slot < GameCalendar.SlotsPerYear; slot++)
            {
                WorkSessionTests.Slot(school, Place.Home);
                Assert.That(WorkSessionTests.PassSlot(work, slot), Is.GreaterThan(0), $"{slot}번째 칸 월급");
            }
        }

        // 사건 말풍선 하나를 띄워요.
        private static void ShowEvent(WorkSession work)
        {
            for (var day = 0; day < WorkEvents.DaysPerYear && work.Events.Active == null; day++)
            {
                work.Events.PassDay(day, true);
            }

            Assert.That(work.Events.Active, Is.Not.Null, "말풍선이 떠 있어요");
        }

        private static void AssertResignPreview(WorkSession work)
        {
            YearEndReport preview = work.Preview();
            Assert.That(preview.Resigned, Is.True);
            Assert.That(preview.Retired, Is.False);
            Assert.That(preview.Severance, Is.EqualTo(work.MonthlyPay * (work.CompanyYears + 1)));
            Assert.That(preview.Severance, Is.EqualTo(Basic * 2));
        }

        // 사직 결산 뒤: 회사를 떠나 취준 단계, 말풍선 없음, 결산·이직·월급 없음, 근속 2년.
        private static void AssertResigned(SchoolLifeSession school, WorkSession work)
        {
            Assert.That(work.Resigned, Is.True);
            Assert.That(work.ResignPending, Is.False);
            Assert.That(school.Stage, Is.EqualTo("jobprep"));
            Assert.That(work.Events.Active, Is.Null);
            Assert.That(work.YearEndPending, Is.False);
            Assert.That(work.CanSeekTransfer, Is.False);
            Assert.That(work.PassDay(0, 24), Is.EqualTo(0), "사직한 뒤에는 월급이 없어요");
            Assert.That(work.CompanyYears, Is.EqualTo(2));
            Assert.That(work.TotalYears, Is.EqualTo(2));
        }

        // C10: 사직서는 올해 결산 때 처리해요. 남은 칸도 월급이 나와요.
        [Test]
        public void ResignAtYearEnd()
        {
            var (school, work) = Begun(50, Start());
            SettleYear(school, work);
            ResignMidYear(school, work);
            ShowEvent(work);
            AssertResignPreview(work);
            long money = school.Money;
            YearEndReport report = work.Settle();
            Assert.That(school.Money - money, Is.EqualTo(report.Bonus + report.Severance));
            AssertResigned(school, work);
        }

        // C10: 결산 전에는 사직서를 취소할 수 있고, 그러면 보통 결산이에요.
        [Test]
        public void CancelResign()
        {
            var (school, work) = Begun(50, Start());
            Assert.Throws<InvalidOperationException>(() => work.CancelResign());
            WorkSessionTests.Year(school, Place.Home);
            work.RequestResign();
            work.CancelResign();
            Assert.That(work.ResignPending, Is.False);
            YearEndReport report = WorkSessionTests.SettleWithExam(work);
            Assert.That(report.Resigned, Is.False);
            Assert.That(report.Severance, Is.EqualTo(0));
            Assert.That(work.Resigned, Is.False);
            Assert.That(school.Stage, Is.EqualTo("work"));
            Assert.That(work.CompanyYears, Is.EqualTo(1));
        }

        // 정년 결산 뒤: 사직 없이 정년이고, 직장 단계에 남고, 이직·사직은 못 해요.
        private static void AssertRetiredNotResigned(SchoolLifeSession school, WorkSession work, YearEndReport report)
        {
            Assert.That(report.Retired, Is.True);
            Assert.That(report.Resigned, Is.False);
            Assert.That(report.Severance, Is.EqualTo(Basic));
            Assert.That(work.IsRetired, Is.True);
            Assert.That(work.Resigned, Is.False);
            Assert.That(school.Stage, Is.EqualTo("work"));
            Assert.That(work.CanSeekTransfer, Is.False);
            Assert.That(work.TransferOfferPending, Is.False);
            Assert.Throws<InvalidOperationException>(() => work.RequestResign());
        }

        // C10: 정년 결산과 겹치면 정년이 먼저예요 (사직 없음).
        [Test]
        public void RetireBeatsResign()
        {
            var (school, work) = BegunAfterLeave(38);
            WorkSessionTests.Slot(school, Place.Home);
            work.RequestResign();
            SlotsHome(school, GameCalendar.SlotsPerYear - 1);
            YearEndReport preview = work.Preview();
            Assert.That(preview.Retired, Is.True);
            Assert.That(preview.Resigned, Is.False);
            AssertRetiredNotResigned(school, work, work.Settle());
        }

        // 사직서를 내고 마지막 칸을 멘탈 29로 끝내(번아웃 연속 1) 결산한 뒤, 취준 해(칸 4개)를 지나요.
        private static void ResignAndPrep(SchoolLifeSession school, WorkSession work)
        {
            work.RequestResign();
            SlotsHome(school, GameCalendar.SlotsPerYear - 1);
            WorkLeaveTests.EndSlot(school, Place.Home, WorkRules.BurnoutMental - 1);
            Assert.That(work.BurnoutStreak, Is.EqualTo(1));
            WorkSessionTests.SettleWithExam(work);
            Assert.That(work.Resigned, Is.True);
            school.AddJobPrepYear();
            WorkSessionTests.Year(school, Place.Home);
            Assert.That(work.YearEndPending, Is.False);
        }

        // 재입사 뒤 값: 직급 그대로, 근속 0, E급, 호감 50, 협상한 월급, 번아웃 연속·휴직 예약 비움, 보기 거르기 다시 붙음.
        private static void AssertRejoined(SchoolLifeSession school, WorkSession work)
        {
            Assert.That(school.Stage, Is.EqualTo("work"));
            Assert.That(work.Resigned, Is.False);
            Assert.That(work.Level, Is.EqualTo(2));
            Assert.That(work.TotalYears, Is.EqualTo(2));
            Assert.That(work.CompanyYears, Is.EqualTo(0));
            Assert.That(work.CompanyGrade, Is.EqualTo("E"));
            Assert.That(work.BossFavor, Is.EqualTo(WorkRules.StartBossFavor));
            Assert.That(work.MonthlyPay, Is.EqualTo(2625000), "round(2000000 × 1.05) × 1.25");
            Assert.That(work.BurnoutStreak, Is.EqualTo(0));
            Assert.That(work.PendingLeave, Is.EqualTo(LeaveCause.None));
            Assert.That(school.HasAnyAt(Place.Academy, "work"), Is.False, "직장 보기 거르기가 다시 붙어요");
        }

        // 칸 3개 동안은 결산을 기다리지 않고, 4개째에 기다려요.
        private static void AssertYearEndAfterFour(SchoolLifeSession school, WorkSession work)
        {
            for (var slot = 0; slot < GameCalendar.SlotsPerYear - 1; slot++)
            {
                WorkSessionTests.Slot(school, Place.Home);
                Assert.That(work.YearEndPending, Is.False, $"{slot + 1}칸 뒤");
            }

            WorkSessionTests.Slot(school, Place.Home);
            Assert.That(work.YearEndPending, Is.True);
        }

        // C11 (Q2 A): 사직 → 취준 칸 4개 → 재입사. 같은 세션이 이어지고 결산은 다시 4칸마다예요.
        [Test]
        public void RejoinKeepsYearCycle()
        {
            var (school, work) = Begun(84, Start(firstYears: 1));
            Assert.That(SettleYear(school, work).Promotion, Is.EqualTo(PromotionOutcome.Promoted));
            Assert.Throws<InvalidOperationException>(() => work.Rejoin(Start(grade: "E")), "사직하지 않았어요");
            ResignAndPrep(school, work);
            work.Rejoin(Start(grade: "E"));
            AssertRejoined(school, work);
            Assert.That(WorkSessionTests.PassSlot(work, 0), Is.GreaterThan(0));
            AssertYearEndAfterFour(school, work);
            WorkSessionTests.SettleWithExam(work);
            Assert.That(work.CompanyYears, Is.EqualTo(1));
            Assert.That(work.TotalYears, Is.EqualTo(3));
        }

        // 사직 → 재입사 → 다시 사직: EndWork를 두 번째로 불러도 직장 칸이 두 번의 재직만큼만 쌓여요 (취준 해는 빼요).
        [Test]
        public void ResignRejoinResignCycle()
        {
            var (school, work) = Begun(50, Start());
            ResignAndPrep(school, work);
            Assert.That(school.WorkSlots, Is.EqualTo(GameCalendar.SlotsPerYear));
            work.Rejoin(Start(grade: "E"));
            ResignAndPrep(school, work);
            Assert.That(school.WorkSlots, Is.EqualTo(2 * GameCalendar.SlotsPerYear));
            Assert.That(school.Stage, Is.EqualTo("jobprep"));
            Assert.That(school.IsSchoolLifeComplete, Is.True);
            Assert.That(work.Resigned, Is.True);
            Assert.That(work.TotalYears, Is.EqualTo(2));
        }

        // 사직 해 마지막 칸 끝에 사내 이별이 나도 그 여파(다음 칸 실적 −10%)는 취준 해를 건너 재입사 뒤 첫 칸에 가지 않아요
        // (결정 471, 최종 검토).
        [Test]
        public void RejoinClearsOfficeBreakup()
        {
            var (school, work) = Begun(50, Start());
            work.RequestResign();
            SlotsHome(school, GameCalendar.SlotsPerYear);
            work.OfficeBreakup();
            WorkSessionTests.SettleWithExam(work);
            Assert.That(work.Resigned, Is.True);
            school.AddJobPrepYear();
            WorkSessionTests.Year(school, Place.Home);
            Assert.That(OfficeBreakupSaved(work), Is.True, "취준 해에는 칸이 끝나도 그대로예요");
            work.Rejoin(Start(grade: "E"));
            Assert.That(OfficeBreakupSaved(work), Is.False);
        }

        private static bool OfficeBreakupSaved(WorkSession work)
        {
            var life = new WorkLifeSaveData();
            work.ToSave(new CareerData(), life, new DevSaveData());
            return life.office_breakup;
        }

        // 사직 해 마지막 칸에 쓰러지면(휴직 까닭 쓰러짐) 취준 첫 칸이 입원이고, 재입사하면 휴직 예약이 비어요.
        [Test]
        public void RejoinClearsLeave()
        {
            var (school, work) = Begun(50, Start());
            work.RequestResign();
            SlotsHome(school, GameCalendar.SlotsPerYear - 1);
            WorkLeaveTests.EndSlot(school, Place.Home, 50, stamina: 0);
            Assert.That(work.PendingLeave, Is.EqualTo(LeaveCause.Collapse));
            WorkSessionTests.SettleWithExam(work);
            Assert.That(work.Resigned, Is.True);
            school.AddJobPrepYear();
            Assert.That(school.BeginSlot().IsHospital, Is.True, "취준 첫 칸이 입원이에요");
            school.ConfirmHospital();
            SlotsHome(school, GameCalendar.SlotsPerYear - 1);
            Assert.That(work.PendingLeave, Is.EqualTo(LeaveCause.None), "잡힌 휴직 칸이 끝났어요");
            work.Rejoin(Start(grade: "E"));
            Assert.That(work.PendingLeave, Is.EqualTo(LeaveCause.None));
            Assert.That(work.BurnoutStreak, Is.EqualTo(0));
        }

        // 사직 해 마지막 칸에 잡힌 번아웃 휴직은 취준 첫 칸까지예요. 앱을 껐다 켜도 같고, 뒤에 쓰러져도 번아웃이 아니에요.
        [Test]
        public void ResignYearLeaveEndsAfterItsSlot()
        {
            var (school, work) = Begun(50, Start());
            work.RequestResign();
            for (var slot = 0; slot < GameCalendar.SlotsPerYear; slot++)
            {
                WorkLeaveTests.EndSlot(school, Place.Home, WorkRules.BurnoutMental - 1);
            }

            Assert.That(work.PendingLeave, Is.EqualTo(LeaveCause.Burnout));
            WorkSessionTests.SettleWithExam(work);
            school.AddJobPrepYear();
            var (restartedSchool, restarted) = Restarted(school, work);
            AssertLeaveEnds(school, work);
            AssertLeaveEnds(restartedSchool, restarted);
            var (_, stale) = Restarted(restartedSchool, restarted, LeaveCause.Burnout);
            Assert.That(stale.PendingLeave, Is.EqualTo(LeaveCause.None), "예전 세이브에 남은 값은 없는 것으로 읽어요");
        }

        // 저장한 값으로 새 세션 둘을 만들어요 (앱을 껐다 켠 것과 같아요). leave를 주면 저장의 휴직 까닭을 바꿔 넣어요.
        private (SchoolLifeSession school, WorkSession work) Restarted(
            SchoolLifeSession school, WorkSession work, LeaveCause? leave = null)
        {
            var career = new CareerData();
            var life = new WorkLifeSaveData();
            var dev = new DevSaveData();
            work.ToSave(career, life, dev);
            career.pending_leave = (int)(leave ?? (LeaveCause)career.pending_leave);
            var copy = new SchoolLifeSession(TestData.Choices(), TestData.Schools(), _rules, new FakeRandom());
            copy.Restore(school.ToSave());
            var revived = new WorkSession(copy, WorkStart.From(work.StartToSave()), new LoanLedger(), new FakeRandom());
            revived.Restore(career, life, dev);
            return (copy, revived);
        }

        private static void AssertLeaveEnds(SchoolLifeSession school, WorkSession work)
        {
            Assert.That(work.PendingLeave, Is.EqualTo(LeaveCause.Burnout), "잡힌 휴직 칸의 안내는 번아웃이에요");
            Assert.That(school.BeginSlot().IsHospital, Is.True);
            school.ConfirmHospital();
            Assert.That(work.PendingLeave, Is.EqualTo(LeaveCause.None));
            WorkLeaveTests.EndSlot(school, Place.Home, 50, stamina: 0);
            Assert.That(school.HospitalPending, Is.True);
            Assert.That(work.PendingLeave, Is.EqualTo(LeaveCause.None), "취준 중 쓰러짐은 학교 입원 안내예요");
        }

        // 결정 413: 이직·재입사 때 기술 부채·리팩토링 보너스·올해 리팩토링·서버 증설만 새로예요. 4단계면 증설 카드는
        // 새 회사의 다음 결산 뒤에 다시 물어요.
        [Test]
        public void TransferResetsCompanyDev()
        {
            var (school, work) = DevBoard();
            work.BeginTransfer();
            work.ChangeCompany(WorkSessionTests.Start(Career.Developer, 1, "A"));
            AssertCompanyDevReset(work);
            FinishDevYear(school, work);
            Assert.That(work.CompanyYears, Is.EqualTo(1));
            Assert.That(work.ServerOfferPending, Is.True, "다음 결산 뒤");
        }

        // 결정 413: 재입사도 이직과 같아요.
        [Test]
        public void RejoinResetsCompanyDev()
        {
            WorkStart next = WorkSessionTests.Start(Career.Developer, 1, "A");
            var (school, resigned) = DevBoard();
            resigned.RequestResign();
            DevYear(school, resigned);
            Assert.That(resigned.Resigned, Is.True);
            Assert.That(resigned.TechDebt, Is.EqualTo(40));
            Assert.That(resigned.RefactorBonus, Is.EqualTo(2));
            Assert.That(resigned.ServersExpanded, Is.True);
            school.AddJobPrepYear();
            WorkSessionTests.Year(school, Place.Home);
            resigned.Rejoin(next);
            AssertCompanyDevReset(resigned);
        }

        // 이직 합격 기록의 첫 승진 햇수는 자리표시라서, 사원의 첫 승진까지 최소 근속은 옮겨도 그대로예요 (Task 6 판단 1).
        // 첫 승진 4년이면 3년째 끝(특급 심사 해)에 처음 시험이에요.
        [Test]
        public void TransferKeepsFirstPromotionYears()
        {
            var (school, work) = Begun(50, Start(firstYears: 4));
            SettleYear(school, work);
            work.BeginTransfer();
            work.ChangeCompany(Start(firstYears: 1, grade: "A"));
            Assert.That(work.Level, Is.EqualTo(1));
            WorkSessionTests.Year(school, Place.Home);
            Assert.That(work.ExamDue, Is.False, "2년째 끝은 아직 심사 해가 아니에요");
            WorkSessionTests.SettleWithExam(work);
            WorkSessionTests.Year(school, Place.Home);
            Assert.That(work.ExamDue, Is.True, "3년째 끝");
        }

        // 옮기면 사직 예약은 새 회사로 이어지지 않아요 (Task 6 판단 2).
        [Test]
        public void TransferClearsResign()
        {
            var (school, work) = Begun(50, Start());
            SettleYear(school, work);
            work.BeginTransfer();
            work.RequestResign();
            work.ChangeCompany(Start(grade: "A"));
            Assert.That(work.ResignPending, Is.False);
            WorkSessionTests.Year(school, Place.Home);
            Assert.That(WorkSessionTests.SettleWithExam(work).Resigned, Is.False);
            Assert.That(work.Resigned, Is.False);
        }

        // 결산을 기다리는 동안(마지막 칸과 결산 카드 사이)은 이직을 알아볼 수 없어요 (Task 6 판단 3).
        [Test]
        public void NoTransferWhileYearEndPending()
        {
            var (school, work) = Begun(50, Start());
            SettleYear(school, work);
            WorkSessionTests.Year(school, Place.Home);
            Assert.That(work.YearEndPending, Is.True);
            Assert.That(work.CanSeekTransfer, Is.False);
            Assert.Throws<InvalidOperationException>(() => work.BeginTransfer());
            WorkSessionTests.SettleWithExam(work);
            Assert.That(work.CanSeekTransfer, Is.True);
        }

        // 두 번째 누락부터 제안이 켜져도, 정년 결산 뒤에는 이직 제안이 없어요 (Task 6 판단 4).
        [Test]
        public void NoTransferOfferAfterRetire()
        {
            SchoolLifeSession school = WorkSessionTests.FinishedJobPrep(_rules);
            for (var i = 0; i < 36; i++)
            {
                school.AddLeaveYear();
            }

            var (_, work) = Begin(school, 50, Start(firstYears: 1));
            MissYear(school, work);
            MissYear(school, work);
            Assert.That(work.TransferOfferPending, Is.True, "정년 전 두 번째 누락");
            work.DeclineTransferOffer();
            MissYear(school, work);
            Assert.That(work.IsRetired, Is.True);
            Assert.That(work.MissStreak, Is.GreaterThanOrEqualTo(WorkRules.TransferMisses));
            Assert.That(work.TransferOfferPending, Is.False);
        }

        // 결정 345: 그 회사 10년이면 정년을 온전히 인정받아요.
        [Test]
        public void FullTenureBoundary()
        {
            var (school9, work9) = BegunAfterLeave(30);
            SettleToRetirement(school9, work9);
            Assert.That(work9.CompanyYears, Is.EqualTo(9));
            Assert.That(work9.FullTenure, Is.False);

            var (school10, work10) = BegunAfterLeave(29);
            SettleToRetirement(school10, work10);
            Assert.That(work10.CompanyYears, Is.EqualTo(10));
            Assert.That(work10.FullTenure, Is.True);
        }

        // 결정 417: 새 회사에서는 연속 누락을 새로 세요. 옮긴 뒤 첫 누락에는 이직 제안이 없어요.
        [Test]
        public void TransferResetsMissStreak()
        {
            var (school, work) = Begun(58, Start(firstYears: 1));
            MissYear(school, work);
            MissYear(school, work);
            Assert.That(work.MissStreak, Is.EqualTo(2));
            work.BeginTransfer();
            work.ChangeCompany(Start(firstYears: 1, grade: "A"));
            Assert.That(work.MissStreak, Is.EqualTo(0));
            MissYear(school, work);
            Assert.That(work.MissStreak, Is.EqualTo(1));
            Assert.That(work.TransferOfferPending, Is.False, "새 회사의 첫 누락");
        }

        // 결정 417: 재입사해도 연속 누락을 새로 세요.
        [Test]
        public void RejoinResetsMissStreak()
        {
            var (school, work) = Begun(58, Start(firstYears: 1));
            MissYear(school, work);
            ResignAndPrep(school, work);
            Assert.That(work.MissStreak, Is.EqualTo(1), "사직하는 해는 심사가 없어요 (결정 418)");
            work.Rejoin(Start(grade: "E"));
            Assert.That(work.MissStreak, Is.EqualTo(0));
        }

        // 결정 418: 사직서를 낸 채 해를 마치면 승진 시험도 심사도 없어요. 연속 누락·독기·직급은 그대로예요.
        [Test]
        public void ResignYearHasNoReview()
        {
            var (school, work) = Begun(58, Start(firstYears: 1));
            MissYear(school, work);
            SlotsHome(school, GameCalendar.SlotsPerYear - 1);
            work.RequestResign();
            WorkSessionTests.Slot(school, Place.Home);
            Assert.That(work.YearEndPending, Is.True);
            Assert.That(work.ExamDue, Is.False, "심사 해지만 시험이 없어요");
            YearEndReport report = work.Settle();
            Assert.That(report.Resigned, Is.True);
            Assert.That(report.Promotion, Is.EqualTo(PromotionOutcome.NotYet));
            Assert.That(report.Score, Is.EqualTo(0));
            Assert.That(work.MissStreak, Is.EqualTo(1));
            Assert.That(work.Grit, Is.True);
            Assert.That(work.Level, Is.EqualTo(1));
        }

        // 결정 418: 결산 전에 사직서를 거두면 시험과 심사가 다시 있어요.
        [Test]
        public void CancelledResignKeepsReview()
        {
            var (school, work) = Begun(58, Start(firstYears: 1));
            work.RequestResign();
            WorkSessionTests.Year(school, Place.Home);
            Assert.That(work.ExamDue, Is.False);
            work.CancelResign();
            Assert.That(work.ExamDue, Is.True);
            work.RecordExam(0, new FakeRandom(NeverSpecial));
            Assert.That(work.Settle().Promotion, Is.EqualTo(PromotionOutcome.Missed));
            Assert.That(work.MissStreak, Is.EqualTo(1));
        }

        // 재입사할 때 학교 세션에 입원 칸이 잡혀 있으면(취준 마지막 칸에 쓰러짐) 휴직 까닭은 쓰러짐이에요.
        [Test]
        public void RejoinKeepsPendingCollapse()
        {
            var (school, work) = Begun(50, Start());
            work.RequestResign();
            SlotsHome(school, GameCalendar.SlotsPerYear);
            WorkSessionTests.SettleWithExam(work);
            school.AddJobPrepYear();
            SlotsHome(school, GameCalendar.SlotsPerYear - 1);
            WorkLeaveTests.EndSlot(school, Place.Home, 50, stamina: 0);
            Assert.That(school.HospitalPending, Is.True);
            work.Rejoin(Start(grade: "E"));
            Assert.That(work.PendingLeave, Is.EqualTo(LeaveCause.Collapse));
            Assert.That(school.BeginSlot().IsHospital, Is.True);
            school.ConfirmHospital();
            Assert.That(work.PendingLeave, Is.EqualTo(LeaveCause.None), "휴직 칸이 끝났어요");
        }

        // 결정 416: 한 번 일한 사람은 사직 뒤 취준 해에 용돈이 없어요 (첫 취준 해는 그대로 받아요).
        [Test]
        public void NoAllowanceAfterResign()
        {
            var (school, work) = Begun(50, Start());
            Assert.That(school.SlotAllowance, Is.GreaterThan(0), "첫 취준 해 마지막 칸");
            Assert.That(school.GetsAllowance, Is.False, "직장");
            work.RequestResign();
            SlotsHome(school, GameCalendar.SlotsPerYear);
            WorkSessionTests.SettleWithExam(work);
            school.AddJobPrepYear();
            Assert.That(school.GetsAllowance, Is.False);
            for (var slot = 0; slot < GameCalendar.SlotsPerYear; slot++)
            {
                WorkSessionTests.Refill(school);
                long money = school.Money;
                school.BeginSlot();
                Assert.That(school.SlotAllowance, Is.EqualTo(0), $"{slot + 1}번째 칸");
                Assert.That(school.Money, Is.EqualTo(money));
                school.ChooseAtPlace(Place.Home, school.PickForPlace(Place.Home));
            }
        }
    }
}
