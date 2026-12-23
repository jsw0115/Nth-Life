using System;
using System.Collections.Generic;
using NUnit.Framework;
using NthLife.Characters;
using NthLife.Core;
using NthLife.DataModels;
using NthLife.Gauges;
using NthLife.Life;

namespace NthLife.Tests
{
    /// <summary>
    /// 업적 판정과 직장 횟수 6개 (구현계획_출석업적 Task 3, 결정 6·32, 콘텐츠 목록 4장).
    /// 세션 만들기와 칸 진행은 뼈대 WorkSessionTests의 도우미를 써요.
    /// </summary>
    public sealed class AchievementJudgeTests
    {
        private static readonly DateTime s_sat = new DateTime(2026, 12, 12);
        private PrototypeRulesData _rules;

        [SetUp]
        public void SetUp() => _rules = TestData.Rules();

        // 진로 능력치를 ability로 맞추고 세션 난수를 늘 0으로 해서 직장을 시작해요.
        private (SchoolLifeSession school, WorkSession work) Begun(
            int ability = 50, int firstYears = 4, Career career = Career.Office, LoanLedger loan = null)
        {
            SchoolLifeSession school = WorkSessionTests.FinishedJobPrep(_rules);
            WorkSessionTests.Refill(school);
            WorkStart start = WorkSessionTests.Start(career, firstYears);
            GaugeType type = JobPrepRules.CareerAbility(start.Career, start.Education);
            school.AddGauge(type, ability - school.Gauges.Get(type));
            var work = new WorkSession(school, start, loan ?? new LoanLedger(), new FakeRandom());
            work.Begin();
            return (school, work);
        }

        // [집]으로 한 해를 지나 결산해요. 시험 해면 그해 실적을 점수로 넣어요.
        private static void SettleYear(SchoolLifeSession school, WorkSession work)
        {
            WorkSessionTests.Year(school, Place.Home);
            WorkSessionTests.ChooseCards(work, WorkTrack.Tech);
            WorkSessionTests.SettleWithExam(work);
        }

        // 3단계까지 올라 둔 세션이에요 (첫 승진 1년, 다음 승진 4년 근속). 실적을 100으로 시작해서, 먼저 한 야근 거절의
        // 호감 -5가 있어도 승진 점수가 모자라지 않아요.
        private (SchoolLifeSession school, WorkSession work) AtLevel3(Action<WorkSession> beforePromotion = null)
        {
            (SchoolLifeSession school, WorkSession work) = Begun(100, 1);
            beforePromotion?.Invoke(work);
            for (var year = 0; year < 5; year++)
            {
                SettleYear(school, work);
            }

            Assert.That(work.Level, Is.EqualTo(3));
            return (school, work);
        }

        private static void Weekend(WorkSession work, params DateTime[] days)
        {
            foreach (DateTime day in days)
            {
                Assert.That(work.WorkWeekend(day, false), Is.True);
            }
        }

        [Test] // 학교 사건 5번, 쉬거나 입원 없이 마친 고교 학기 (게시판 34)
        public void SchoolAchievements()
        {
            var history = new List<SlotRecord>
            {
                new SlotRecord { SlotIndex = 0, Label = "입원" },
                new SlotRecord { SlotIndex = 1, Label = "방학 알바" },
                new SlotRecord { SlotIndex = 2, Label = "강제 휴식" },
            };
            Assert.That(AchievementJudge.School(4, history, 12), Is.Empty);
            history.Add(new SlotRecord { SlotIndex = 4, Label = "국어 공부" });
            Assert.That(AchievementJudge.School(5, history, 12),
                Is.EqualTo(new[] { AchievementTable.SchoolStar, AchievementTable.TermAttendance }));
            Assert.That(AchievementJudge.School(0, history, 4), Is.Empty, "고교 칸만 세요");
        }

        [Test]
        public void CountersStartZero()
        {
            var (_, work) = Begun();
            Assert.That(work.OvertimeCount, Is.EqualTo(0));
            Assert.That(work.ForcedAccepted, Is.EqualTo(0));
            Assert.That(work.PayCount, Is.EqualTo(0));
            Assert.That(work.OutagesHandled, Is.EqualTo(0));
            Assert.That(work.CompanyChanges, Is.EqualTo(0));
            Assert.That(work.WeekendWeekStreak, Is.EqualTo(0));
            Assert.That(AchievementJudge.Work(work), Is.Empty);
        }

        [Test]
        public void OvertimeCountRule()
        {
            var (_, work) = Begun();
            work.AcceptOvertime(LateSnack.None);
            Assert.That(work.OvertimeCount, Is.EqualTo(1));
            work.AcceptOvertime(LateSnack.None, WorkInboxTests.Missed(work, WorkEventKind.ForcedOvertime));
            Assert.That(work.OvertimeCount, Is.EqualTo(2), "업무함에서 늦게 해도 세요");
            work.FinishDeadline(false, LateSnack.None);
            Assert.That(work.OvertimeCount, Is.EqualTo(3));
            work.DeclineOvertime();
            WorkInboxTests.Missed(work, WorkEventKind.ForcedOvertime);
            work.ClearInbox();
            Assert.That(work.OvertimeCount, Is.EqualTo(3), "거절은 세지 않아요");
            Assert.That(work.ForcedAccepted, Is.EqualTo(2), "마감 야근은 강제 야근이 아니에요");
        }

        [Test]
        public void FirstPay()
        {
            var (_, work) = Begun();
            Assert.That(AchievementJudge.Work(work), Does.Not.Contain(AchievementTable.FirstPay));
            Assert.That(WorkSessionTests.PassWholeYear(work), Is.GreaterThan(0));
            Assert.That(work.PayCount, Is.EqualTo(12));
            Assert.That(AchievementJudge.Work(work), Does.Contain(AchievementTable.FirstPay));
        }

        [Test]
        public void KaltoeGodNeedsNoForced()
        {
            var (_, work) = AtLevel3(w => w.DeclineOvertime());
            Assert.That(work.ForcedAccepted, Is.EqualTo(0));
            Assert.That(AchievementJudge.Work(work), Is.SupersetOf(new[]
            {
                AchievementTable.KaltoeGod, AchievementTable.FirstPromotion,
            }));
        }

        [Test]
        public void KaltoeGodBrokenByLateAccept()
        {
            var (_, work) = AtLevel3(w =>
                w.AcceptOvertime(LateSnack.None, WorkInboxTests.Missed(w, WorkEventKind.ForcedOvertime)));
            Assert.That(work.ForcedAccepted, Is.EqualTo(1));
            Assert.That(AchievementJudge.Work(work), Does.Contain(AchievementTable.FirstPromotion));
            Assert.That(AchievementJudge.Work(work), Does.Not.Contain(AchievementTable.KaltoeGod));
        }

        [Test]
        public void KaltoeGodIgnoresDeadline()
        {
            var (_, work) = AtLevel3(w => w.FinishDeadline(true, LateSnack.None));
            Assert.That(work.OvertimeCount, Is.EqualTo(1));
            Assert.That(AchievementJudge.Work(work), Does.Contain(AchievementTable.KaltoeGod));
        }

        [Test]
        public void KaltoeGodNeedsLevel3()
        {
            var (school, work) = Begun(84, 1);
            SettleYear(school, work);
            Assert.That(work.Level, Is.EqualTo(2));
            Assert.That(AchievementJudge.Work(work), Does.Not.Contain(AchievementTable.KaltoeGod));
        }

        [Test]
        public void OvertimeFifty()
        {
            var (_, work) = Begun();
            for (var i = 0; i < 49; i++)
            {
                work.FinishDeadline(true, LateSnack.None);
            }

            Assert.That(AchievementJudge.Work(work), Does.Not.Contain(AchievementTable.CompanyLamp));
            work.AcceptOvertime(LateSnack.None);
            Assert.That(work.OvertimeCount, Is.EqualTo(50));
            Assert.That(AchievementJudge.Work(work), Does.Contain(AchievementTable.CompanyLamp));
        }

        [Test]
        public void WorkLifeTen()
        {
            var (_, work) = Begun();
            for (var i = 0; i < 4; i++)
            {
                work.DeclineOvertime(); // 직접 거절은 2점씩이에요
            }

            Assert.That(AchievementJudge.Work(work), Does.Not.Contain(AchievementTable.WorkLifeBalance));
            work.DeclineOvertime();
            Assert.That(AchievementJudge.Work(work), Does.Contain(AchievementTable.WorkLifeBalance));
        }

        [Test]
        public void LoanPaidOff()
        {
            var loan = new LoanLedger();
            var (_, work) = Begun(50, 4, Career.Office, loan);
            Assert.That(AchievementJudge.Work(work), Does.Not.Contain(AchievementTable.DebtFree), "빌린 적이 없어요");
            loan.Borrow(1000000);
            Assert.That(AchievementJudge.Work(work), Does.Not.Contain(AchievementTable.DebtFree), "아직 빚이 있어요");
            loan.Repay(loan.Balance);
            Assert.That(AchievementJudge.Work(work), Does.Contain(AchievementTable.DebtFree));
        }

        // 첫 해를 마친 것만으로는 안 받고, 앱을 출시하면 받아요. 마감 성공은 화면이 그때 줘요 (게시판 55).
        [Test]
        public void FirstDeployNeedsADeploy()
        {
            var (devSchool, dev) = Begun(50, 4, Career.Developer);
            SettleYear(devSchool, dev);
            Assert.That(dev.TotalYears, Is.EqualTo(1));
            Assert.That(AchievementJudge.Work(dev), Does.Not.Contain(AchievementTable.FirstDeploy));
        }

        [Test]
        public void FirstOutage()
        {
            var (_, work) = Begun(50, 4, Career.Developer);
            WorkInboxTests.Missed(work, WorkEventKind.ServerOutage);
            work.ClearInbox();
            Assert.That(work.OutagesHandled, Is.EqualTo(0));
            Assert.That(AchievementJudge.Work(work), Does.Not.Contain(AchievementTable.FirstOutage));
            work.HandleOutage();
            Assert.That(work.OutagesHandled, Is.EqualTo(1));
            Assert.That(AchievementJudge.Work(work), Does.Contain(AchievementTable.FirstOutage));
        }

        [Test]
        public void FirstTransfer()
        {
            var (school, work) = Begun();
            SettleYear(school, work);
            Assert.That(AchievementJudge.Work(work), Does.Not.Contain(AchievementTable.FirstTransfer));
            work.BeginTransfer();
            Assert.That(work.CompanyChanges, Is.EqualTo(0), "알아보기만으로는 안 세요");
            work.ChangeCompany(WorkSessionTests.Start(Career.Office, 4, "A"));
            Assert.That(work.CompanyChanges, Is.EqualTo(1));
            Assert.That(AchievementJudge.Work(work), Does.Contain(AchievementTable.FirstTransfer));
        }

        [Test]
        public void WeekendWeeks()
        {
            var (_, work) = Begun();
            Weekend(work, s_sat, new DateTime(2026, 12, 19), new DateTime(2026, 12, 26));
            Assert.That(work.WeekendWeekStreak, Is.EqualTo(3));
            Assert.That(AchievementJudge.Work(work), Does.Not.Contain(AchievementTable.WeekendStreak));
            Weekend(work, new DateTime(2027, 1, 2));
            Assert.That(work.WeekendWeekStreak, Is.EqualTo(4));
            Assert.That(AchievementJudge.Work(work), Does.Contain(AchievementTable.WeekendStreak));
        }

        [Test]
        public void WeekendSameWeekDoesNotCount()
        {
            var (_, work) = Begun();
            Weekend(work, s_sat, s_sat.AddDays(1));
            Assert.That(work.WeekendWeekStreak, Is.EqualTo(1), "토·일은 같은 주예요");
            Assert.That(work.WorkWeekend(s_sat.AddDays(2), false), Is.False, "월요일은 막혀요");
            Assert.That(work.WeekendWeekStreak, Is.EqualTo(1), "막힌 출근은 세지 않아요");
        }

        [Test]
        public void WeekendSkippedWeekRestarts()
        {
            var (_, work) = Begun();
            Weekend(work, s_sat, new DateTime(2026, 12, 19));
            Assert.That(work.WeekendWeekStreak, Is.EqualTo(2));
            Weekend(work, new DateTime(2027, 1, 2));
            Assert.That(work.WeekendWeekStreak, Is.EqualTo(1), "12-26 주를 건너뛰었어요");

            var (_, other) = Begun();
            Weekend(other, s_sat, new DateTime(2026, 12, 26));
            Assert.That(other.WeekendWeekStreak, Is.EqualTo(1));
        }

        [Test]
        public void WeekendSundayThenNextSaturdayContinues()
        {
            var (_, work) = Begun();
            Weekend(work, new DateTime(2026, 12, 13), new DateTime(2026, 12, 19));
            Assert.That(work.WeekendWeekStreak, Is.EqualTo(2), "일요일(12-13) 다음 토요일(12-19)은 바로 다음 주예요");
        }

        [Test]
        public void SuneungAndAttendance()
        {
            Assert.That(AchievementJudge.Suneung("S"), Is.EqualTo(new[] { AchievementTable.SuneungS }));
            Assert.That(AchievementJudge.Suneung("A"), Is.Empty);
            Assert.That(AchievementJudge.Attendance(29), Is.Empty);
            Assert.That(AchievementJudge.Attendance(30), Is.EqualTo(new[] { AchievementTable.PerfectAttendance }));
        }

        [Test]
        public void FirstStockNeedsOneShare()
        {
            var (school, _) = Begun();
            school.AddMoney(1_000_000);
            var finance = new FinanceSession(school, FinanceSessionTests.Year());
            Assert.That(AchievementJudge.Money(finance), Is.Empty);
            Assert.That(finance.BuyStock(2, 100_000), Is.GreaterThan(0));
            Assert.That(AchievementJudge.Money(finance), Is.EqualTo(new[] { AchievementTable.FirstStock }));
        }

        [Test]
        public void OwnHomeOnlyWhileOwned()
        {
            var (school, _) = Begun();
            school.AddMoney(300_000_000);
            var finance = new FinanceSession(school, FinanceSessionTests.Year());
            Assert.That(AchievementJudge.Money(finance), Is.Empty);
            Assert.That(finance.BuyHouse(), Is.True);
            Assert.That(AchievementJudge.Money(finance), Is.EqualTo(new[] { AchievementTable.OwnHome }));
            Assert.That(finance.SellHouse(), Is.True);
            Assert.That(AchievementJudge.Money(finance), Is.Empty, "팔면 판정에서 빠져요");
        }

        [Test]
        public void NewLifeDoesNotRegrant()
        {
            var book = new AchievementBook(new AccountData());
            var (_, first) = Begun();
            WorkSessionTests.PassWholeYear(first);
            Assert.That(AchievementJudge.Work(first), Does.Contain(AchievementTable.FirstPay));
            Assert.That(book.Grant(AchievementTable.FirstPay), Is.Not.Null);

            var (_, second) = Begun();
            WorkSessionTests.PassWholeYear(second);
            Assert.That(AchievementJudge.Work(second), Does.Contain(AchievementTable.FirstPay));
            Assert.That(book.Grant(AchievementTable.FirstPay), Is.Null);
        }
    }
}
