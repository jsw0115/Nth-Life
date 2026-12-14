using System;
using NUnit.Framework;
using NthLife.Core;
using NthLife.DataModels;
using NthLife.Gauges;
using NthLife.Life;

namespace NthLife.Tests
{
    /// <summary>
    /// 은퇴 규칙: 대표는 정년 없음, 은퇴 예약, 사직한 취준 해의 은퇴, 은퇴 직전 월급 (구현계획_엔딩대물림 Task 2, 결정
    /// 161·439·491). 세션 만들기와 칸 진행은 뼈대 WorkSessionTests의 도우미를 써요.
    /// </summary>
    public sealed class RetireTests
    {
        private PrototypeRulesData _rules;

        [SetUp]
        public void SetUp() => _rules = TestData.Rules();

        private static WorkStart Developer() => WorkSessionTests.Start(Career.Developer);

        // 휴직 해를 leaveYears 더하고(나이만 늘어요) 능력치 100으로 시작해요. 38이면 59세, 첫 결산 때 60세예요.
        private (SchoolLifeSession school, WorkSession work) Begun(int leaveYears, WorkStart start = null)
        {
            SchoolLifeSession school = WorkSessionTests.FinishedJobPrep(_rules);
            for (var i = 0; i < leaveYears; i++)
            {
                school.AddLeaveYear();
            }

            WorkSessionTests.Refill(school);
            start = start ?? WorkSessionTests.Start();
            GaugeType type = JobPrepRules.CareerAbility(start.Career, start.Education);
            school.AddGauge(type, 100 - school.Gauges.Get(type));
            var work = new WorkSession(school, start, new LoanLedger(), new FakeRandom());
            work.Begin();
            return (school, work);
        }

        // 저장 칸을 거쳐 새 세션으로 되살려요. edit로 직급 같은 값을 바꿀 수 있어요.
        private static WorkSession Reload(
            SchoolLifeSession school, WorkSession work, Action<CareerData> edit = null)
        {
            var career = new CareerData();
            var life = new WorkLifeSaveData();
            var dev = new DevSaveData();
            work.ToSave(career, life, dev);
            edit?.Invoke(career);
            work.Detach();
            var next = new WorkSession(
                school, WorkStart.From(work.StartToSave()), new LoanLedger(), new FakeRandom());
            next.Restore(career, life, dev);
            return next;
        }

        // 개발자로 시작해 트랙과 직급을 맞춰요.
        private (SchoolLifeSession school, WorkSession work) Ranked(int leaveYears, WorkTrack track, int level)
        {
            var (school, work) = Begun(leaveYears, Developer());
            return (school, Reload(school, work, career =>
            {
                career.track = (int)track;
                career.level = level;
            }));
        }

        private static YearEndReport SettleYear(SchoolLifeSession school, WorkSession work)
        {
            WorkSessionTests.Year(school, Place.Home);
            return SettleNow(work);
        }

        private static YearEndReport SettleNow(WorkSession work)
        {
            WorkSessionTests.ChooseCards(work, WorkTrack.Tech);
            return WorkSessionTests.SettleWithExam(work);
        }

        // 사직 결산을 하고 취준 해를 지나요.
        private static void ResignAndPrep(SchoolLifeSession school, WorkSession work)
        {
            work.RequestResign();
            Assert.That(SettleYear(school, work).Resigned, Is.True);
            school.AddJobPrepYear();
            WorkSessionTests.Year(school, Place.Home);
        }

        [Test]
        public void CeoKeepsWorkingAt60()
        {
            var (school, work) = Ranked(38, WorkTrack.Management, 6);
            Assert.That(work.IsCeo && work.CanRetire, Is.True);
            YearEndReport report = SettleYear(school, work);
            Assert.That(school.Age, Is.EqualTo(60));
            Assert.That(report.Retired, Is.False);
            Assert.That(report.Severance, Is.EqualTo(0));
            Assert.That(SettleYear(school, work).Retired, Is.False, "61세에도 일해요");
            Assert.That(work.IsRetired, Is.False);
            Assert.That(work.LastPay, Is.EqualTo(0));
        }

        [TestCase(WorkTrack.Management)]
        [TestCase(WorkTrack.Tech)]
        public void ManagerRetiresAt60(WorkTrack track)
        {
            var (school, work) = Ranked(38, track, 5);
            Assert.That(work.IsCeo || work.CanRetire, Is.False);
            WorkSessionTests.Year(school, Place.Home);
            WorkSessionTests.ChooseCards(work, track);
            if (work.ExamDue)
            {
                work.RecordExam(0, new FakeRandom(WorkSessionTests.NeverSpecial));
            }

            Assert.That(work.Settle().Retired, Is.True);
            Assert.That(work.IsRetired, Is.True);
        }

        // 두 해를 결산하고 셋째 해 중간에 은퇴를 예약한 뒤 결산 앞까지 가요.
        private (SchoolLifeSession school, WorkSession work) ReservedMidThirdYear()
        {
            var (school, work) = Begun(19);
            SettleYear(school, work);
            SettleYear(school, work);
            WorkSessionTests.Slot(school, Place.Home);
            work.ReserveRetirement();
            Assert.That(work.RetirePending, Is.True);
            Assert.That(work.IsRetired, Is.False, "결산까지는 다녀요");
            for (var i = 1; i < GameCalendar.SlotsPerYear; i++)
            {
                WorkSessionTests.Slot(school, Place.Home);
            }

            return (school, work);
        }

        [Test]
        public void ReservedRetiresAtSettle()
        {
            var (school, work) = ReservedMidThirdYear();
            YearEndReport report = SettleNow(work);
            Assert.That(school.Age, Is.LessThan(WorkRules.RetireAge));
            Assert.That(report.Retired, Is.True);
            Assert.That(work.IsRetired, Is.True);
            Assert.That(work.CompanyYears, Is.EqualTo(3));
            Assert.That(report.Severance, Is.EqualTo(work.MonthlyPay * 3));
            Assert.That(work.LastPay, Is.EqualTo(work.MonthlyPay));
            Assert.Throws<InvalidOperationException>(() => work.ReserveRetirement());
        }

        [Test]
        public void CeoReservationRetires()
        {
            var (school, work) = Ranked(19, WorkTrack.Management, 6);
            work.ReserveRetirement();
            Assert.That(SettleYear(school, work).Retired, Is.True);
            Assert.That(work.CanRetire, Is.False);
        }

        [Test]
        public void ReservationBeatsResign()
        {
            var (school, work) = Begun(19);
            work.RequestResign();
            work.ReserveRetirement();
            WorkSessionTests.Year(school, Place.Home);
            YearEndReport report = SettleNow(work);
            Assert.That(report.Retired, Is.True);
            Assert.That(report.Resigned, Is.False);
            Assert.That(work.Resigned, Is.False);
        }

        [Test]
        public void CeoResignsAt60()
        {
            var (school, work) = Ranked(38, WorkTrack.Management, 6);
            work.RequestResign();
            YearEndReport report = SettleYear(school, work);
            Assert.That(report.Retired, Is.False);
            Assert.That(report.Resigned, Is.True);
            Assert.That(report.Severance, Is.GreaterThan(0));
            Assert.That(work.Resigned, Is.True);
        }

        // 59세에 시작한 본부장 4년 차예요. 이번 결산(60세)에 심사하면 대표가 돼요. 마지막 칸까지 지나요.
        private (SchoolLifeSession school, WorkSession work) DueForCeo()
        {
            var (school, work) = Begun(38, Developer());
            work = Reload(school, work, career =>
            {
                career.track = (int)WorkTrack.Management;
                career.level = 5;
                career.years_in_rank = career.total_years = 3;
                career.start_slot -= 3 * GameCalendar.SlotsPerYear;
                career.reputation = career.boss_favor = 100;
            });
            WorkSessionTests.Year(school, Place.Home);
            WorkSessionTests.ChooseCards(work, WorkTrack.Management);
            return (school, work);
        }

        private static YearEndReport SettleWithFullExam(WorkSession work)
        {
            work.RecordExam(100, new FakeRandom(WorkSessionTests.NeverSpecial));
            return work.Settle();
        }

        // 대표로 올라가는 결산이 60세 해여도 남아요.
        [Test]
        public void PromotedToCeoAt60Stays()
        {
            var (school, work) = DueForCeo();
            YearEndReport report = SettleWithFullExam(work);
            Assert.That(school.Age, Is.EqualTo(60));
            Assert.That(report.Promotion, Is.EqualTo(PromotionOutcome.Promoted));
            Assert.That(report.Retired || report.Resigned, Is.False);
            Assert.That(work.IsCeo, Is.True);
            Assert.That(work.IsRetired, Is.False);
        }

        // 사직서를 낸 해는 60세여도 시험·심사가 없어서 대표가 못 되고, 그해 끝에 정년퇴직 뱃지 없이 은퇴해요 (결정 418·501).
        [Test]
        public void ResignAt60SkipsReviewAndRetires()
        {
            var (_, work) = DueForCeo();
            work.RequestResign();
            Assert.That(work.ExamDue, Is.False);
            YearEndReport report = work.Settle();
            Assert.That(report.Promotion, Is.EqualTo(PromotionOutcome.NotYet));
            Assert.That(report.Retired, Is.True);
            Assert.That(report.Resigned, Is.False);
            Assert.That(work.IsCeo || work.Resigned, Is.False);
            Assert.That(work.IsRetired, Is.True);
            Assert.That(work.LastPay, Is.EqualTo(work.MonthlyPay));
        }

        // 은퇴를 예약했으면 사직서가 있어도 심사해요.
        [Test]
        public void ReservationKeepsReview()
        {
            var (_, work) = DueForCeo();
            work.RequestResign();
            work.ReserveRetirement();
            Assert.That(work.ExamDue, Is.True);
            YearEndReport report = SettleWithFullExam(work);
            Assert.That(report.Promotion, Is.EqualTo(PromotionOutcome.Promoted));
            Assert.That(report.Retired, Is.True);
            Assert.That(report.Resigned, Is.False);
        }

        // 결정 499: 결산 전에는 은퇴 예약을 취소할 수 있어요.
        [Test]
        public void CancelRetirement()
        {
            var (school, work) = Begun(19);
            Assert.Throws<InvalidOperationException>(() => work.CancelRetirement());
            work.ReserveRetirement();
            work.CancelRetirement();
            Assert.That(work.RetirePending, Is.False);
            Assert.That(SettleYear(school, work).Retired, Is.False);
            work.ReserveRetirement();
            Assert.That(SettleYear(school, work).Retired, Is.True);
            Assert.Throws<InvalidOperationException>(() => work.CancelRetirement());
        }

        [Test]
        public void CancelRetirementAfterResign()
        {
            var (school, work) = Begun(19);
            ResignAndPrep(school, work);
            work.ReserveRetirement();
            work.CancelRetirement();
            Assert.That(work.RetirePending, Is.False);
            Assert.That(work.RetireIfDue(), Is.False);
        }

        // 결정 500: 은퇴를 예약하면 이직을 알아볼 수 없고 제안도 숨어요. 취소하면 돌아와요.
        [Test]
        public void NoTransferWhileReserved()
        {
            var (school, work) = Begun(19);
            SettleYear(school, work);
            work = Reload(school, work, career => career.transfer_offer = true);
            Assert.That(work.TransferOfferPending, Is.True);
            work.ReserveRetirement();
            Assert.That(work.CanSeekTransfer || work.TransferOfferPending, Is.False);
            Assert.Throws<InvalidOperationException>(() => work.BeginTransfer());
            work.CancelRetirement();
            Assert.That(work.CanSeekTransfer && work.TransferOfferPending, Is.True);
        }

        [Test]
        public void NoCompanyChangeWhileReserved()
        {
            var (school, work) = Begun(19);
            SettleYear(school, work);
            work.BeginTransfer();
            work.ReserveRetirement();
            Assert.Throws<InvalidOperationException>(() => work.ChangeCompany(WorkSessionTests.Start()));
        }

        [Test]
        public void LastPayKept()
        {
            var (school, work) = Begun(38);
            Assert.That(work.LastPay, Is.EqualTo(0));
            SettleYear(school, work);
            Assert.That(work.IsRetired, Is.True);
            int pay = work.MonthlyPay;
            Assert.That(work.LastPay, Is.EqualTo(pay));
            Assert.That(Reload(school, work).LastPay, Is.EqualTo(pay));
        }

        [Test]
        public void ResignKeepsLastPay()
        {
            var (school, work) = Begun(19);
            int pay = work.MonthlyPay;
            ResignAndPrep(school, work);
            Assert.That(work.LastPay, Is.EqualTo(pay));
        }

        [Test]
        public void ReserveAfterResignStays()
        {
            var (school, work) = Begun(19);
            ResignAndPrep(school, work);
            Assert.That(work.RetireIfDue(), Is.False, "60세 전이고 예약도 없어요");
            work.ReserveRetirement();
            Assert.That(work.RetirePending, Is.True);
            int lastPay = work.LastPay;
            long money = school.Money;
            Assert.That(work.RetireIfDue(), Is.True);
            Assert.That(work.IsRetired, Is.True);
            Assert.That(school.Money, Is.EqualTo(money), "퇴직금은 사직 때 받았어요");
            Assert.That(work.LastPay, Is.EqualTo(lastPay));
            Assert.That(work.RetireIfDue(), Is.False);
            Assert.Throws<InvalidOperationException>(() => work.ReserveRetirement());
            Assert.Throws<InvalidOperationException>(() => work.Rejoin(WorkSessionTests.Start()));
        }

        [Test]
        public void ResignedRetiresAt60()
        {
            var (school, work) = Begun(37);
            ResignAndPrep(school, work);
            Assert.That(school.Age, Is.EqualTo(60));
            Assert.That(work.RetirePending, Is.False);
            Assert.That(work.RetireIfDue(), Is.True);
            Assert.That(Reload(school, work).IsRetired, Is.True);
        }

        [Test]
        public void EmployedIsNeverRetireIfDue()
        {
            var (_, work) = Begun(40);
            work.ReserveRetirement();
            Assert.That(work.RetireIfDue(), Is.False);
            Assert.That(work.IsRetired, Is.False);
        }

        [Test]
        public void RetirePendingRoundTripEmployed()
        {
            var (school, work) = Begun(19);
            work.ReserveRetirement();
            work = Reload(school, work);
            Assert.That(work.RetirePending, Is.True, "재직");
            work.RequestResign();
            WorkSessionTests.Year(school, Place.Home);
            Assert.That(SettleNow(work).Retired, Is.True);
            Assert.That(Reload(school, work).IsRetired, Is.True);
        }

        [Test]
        public void RetirePendingRoundTripResigned()
        {
            var (school, work) = Begun(19);
            ResignAndPrep(school, work);
            work.ReserveRetirement();
            work = Reload(school, work);
            Assert.That(work.RetirePending && work.Resigned, Is.True);
            Assert.That(work.RetireIfDue(), Is.True);
            work = Reload(school, work);
            Assert.That(work.IsRetired && work.Resigned, Is.True);
        }

        [Test]
        public void ReserveBeforeBeginThrows()
        {
            var school = WorkSessionTests.FinishedJobPrep(_rules);
            var work = new WorkSession(school, WorkSessionTests.Start(), new LoanLedger(), new FakeRandom());
            Assert.Throws<InvalidOperationException>(() => work.ReserveRetirement());
            Assert.That(work.CanRetire, Is.False);
        }

        [Test]
        public void NegativeLastPayFails()
        {
            var (school, work) = Begun(19);
            Assert.Throws<ArgumentException>(() => Reload(school, work, career => career.last_pay = -1));
        }
    }
}
