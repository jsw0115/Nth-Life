using System.Collections.Generic;
using System.Linq;
using NthLife.Life;
using NthLife.Tests;
using NUnit.Framework;
using TMPro;

namespace NthLife.UI.Tests
{
    /// <summary>
    /// 직장 월급날에 받은 생활비 대출이 껐다 켜도 이어지는지 봐요 (구현계획_노후생활비 Task 7, 결정 534·536).
    /// 판을 저장하는 실제 흐름의 장치(WorkingRig)로 돌려요.
    /// </summary>
    public sealed partial class JobFlowTests
    {
        private static (long Balance, int DueMonths, long Monthly, double Rate, bool Defaulted) Ledger(TownRig rig)
        {
            LivingLoan loan = rig.Get<FinanceSession>("_finance").LivingLoan;
            return (loan.Balance, loan.DueMonths, loan.Monthly, loan.Rate, loan.Defaulted);
        }

        // 월급날 대출 카드에서 [대출 받기] 직후 저장하고 켜면 장부·돈이 그대로예요. 같은 월급날의 카드는 다시 뜨지 않고, 며칠
        // 흘러도 빚이 다시 늘지 않아요(이중 대출 없음).
        [Test]
        public void PaydayLoanSurvivesReload()
        {
            using (TownRig saved = HeldPaydayRig())
            {
                ClickCard(saved, "대출 받기");
                (long Balance, int DueMonths, long Monthly, double Rate, bool Defaulted) before = Ledger(saved);
                long money = saved.Session.Money;
                Assert.That(before.Balance, Is.GreaterThan(0));
                saved.Call("SaveLife");
                using (TownRig resumed = TownRig.Resumed(saved.Files))
                {
                    Assert.That(Ledger(resumed), Is.EqualTo(before));
                    Assert.That(resumed.Session.Money, Is.EqualTo(money));
                    Assert.That(resumed.Loop.Held, Is.False);
                    Assert.That(CardTitle(resumed), Is.Null);
                    resumed.StepMap();
                    resumed.PassDay();
                    resumed.PassDay();
                    Assert.That(CardTitle(resumed), Is.Null, "같은 월급날의 카드가 다시 뜨지 않아요");
                    Assert.That(Ledger(resumed), Is.EqualTo(before), "빚이 다시 늘지 않아요");
                }
            }
        }

        // 카드가 떠 있는 동안에는 판을 저장하지 않아서(결정 536) 껐다 켜면 월급날 앞 저장이에요: 장부는 비어 있고 아무것도 빌리지
        // 않았어요. 날이 흘러 같은 월급날에 닿으면 같은 부족분의 카드가 다시 떠요.
        [Test]
        public void CardOpenReloadOffersSamePayday()
        {
            using (TownRig saved = HeldPaydayRig())
            {
                long offer = saved.Get<FinanceSession>("_finance").PaydayShort;
                int day = saved.Loop.DayIndex;
                Assert.That((bool)saved.Call("get_CanSaveLife"), Is.False, "카드가 떠 있으면 저장하지 않아요");
                saved.Call("OnApplicationPause", true);
                using (TownRig resumed = TownRig.Resumed(saved.Files))
                {
                    Assert.That(resumed.Loop.DayIndex, Is.LessThan(day), "월급날 앞 저장이에요");
                    resumed.StepMap();
                    resumed.PassDaysUntil(() => resumed.Loop.Held);
                    Assert.That(resumed.Loop.DayIndex, Is.EqualTo(day));
                    Assert.That(CardTitle(resumed), Is.EqualTo("월급날 대출 상환이 모자라요"));
                    Assert.That(resumed.Get<FinanceSession>("_finance").PaydayShort, Is.EqualTo(offer));
                    Assert.That(Ledger(resumed).Balance, Is.Zero, "카드만 떴고 빌리지 않았어요");
                }
            }
        }

        private static int LoanPaydayIndex() => Enumerable.Range(0, GameCalendar.DaysIn(0))
            .First(d => GameCalendar.Date(0, d).day == WorkRules.PayDay);

        // 생활비 대출이 마감 달(남은 1달)이고 월급 말고는 돈이 없는 직장 판이에요. owner면 내 집 대출(월 약 188만 원)이 있어서
        // 마지막 납입은 낼 수 있어도 주택 상환까지는 못 내요: 마감 달이라 카드가 없는 틈이에요 (결정 541).
        private static TownRig DeadlineMonthRig(bool owner)
        {
            TownRig rig = WorkingRig();
            FinanceSession finance = rig.Get<FinanceSession>("_finance");
            rig.Session.AddMoney(-rig.Session.Money);
            finance.BorrowLiving(owner ? 600_000 : 2_000_000_000L);
            for (var i = 0; i < LivingLoan.Months - 1; i++)
            {
                rig.Session.AddMoney(finance.LivingLoan.Due);
                finance.PassDay(0, LoanPaydayIndex(), true);
            }

            Assert.That(finance.LivingLoan.DueMonths, Is.EqualTo(1));
            if (owner)
            {
                rig.Session.AddMoney(200_000_000);
                Assert.That(finance.BuyHouse(), Is.True);
            }

            rig.Session.AddMoney(-rig.Session.Money);
            rig.Get<WorkSession>("_work").Events.Clear();
            return rig;
        }

        // 마감 달의 틈(주택 상환까지는 못 내는 월급날)은 카드 없이 예전처럼 흘러요: 월급 글자에 "대출 못 냈어요"가 붙고 신용이
        // 내려가요. 생활비 대출은 그 달에 다 갚아요 (결정 541, 월급날 글자는 결정 458).
        [Test]
        public void DeadlineMonthGapFloatsMissedLoan()
        {
            using (TownRig rig = DeadlineMonthRig(true))
            {
                FinanceSession finance = rig.Get<FinanceSession>("_finance");
                long due = finance.LivingLoan.Due;
                rig.StepMap();
                rig.PassDaysUntil(() => !finance.LivingLoan.IsOpen);
                Assert.That(CardTitle(rig), Is.Null, "카드가 없어요");
                Assert.That(rig.Grade.Hud.MoneyFloatText, Does.EndWith(" · 대출 못 냈어요 · 생활비 대출 −₩" + UiText.Number(due)),
                    "주택은 못 내도 생활비 대출 납입은 따로 보여요 (결정 544)");
                Assert.That(finance.Housing.Credit.Grade, Is.EqualTo(4), "못 낸 달 −1");
                Assert.That(rig.Session.EndedByDebt, Is.False);
            }
        }

        // 같은 틈이 꺼 둔 동안이면 요약에 신용 줄이 있어요(월급날 앞에서 멈추지 않아요).
        [Test]
        public void OfflineDeadlineMonthGapShowsCreditLine()
        {
            using (TownRig rig = DeadlineMonthRig(true))
            {
                long millis = (long)(30 * GameCalendar.DaySeconds * 1000f) + 1;
                var run = ((OfflineReport, System.Action))rig.Call("RunOffline", millis);
                FinanceSession finance = rig.Get<FinanceSession>("_finance");
                Assert.That(run.Item1.Stop, Is.Not.EqualTo(OfflineStop.Popup), "멈추지 않아요");
                Assert.That(finance.Housing.Credit.Grade, Is.EqualTo(4));
                Assert.That(run.Item1.Lines, Has.Some.Contain("신용 4등급으로 내려갔어요"));
            }
        }

        // 꺼 둔 동안 생활비 대출 마감 달 월급날에 다 못 내면 그 자리에서 빚으로 끝나요: 진행이 멈추고 요약에 까닭 줄이 있어요 (L9).
        [Test]
        public void OfflineStopsAtDebtEnd()
        {
            using (TownRig rig = DeadlineMonthRig(false))
            {
                long millis = (long)(30 * GameCalendar.DaySeconds * 1000f) + 1;
                var run = ((OfflineReport, System.Action))rig.Call("RunOffline", millis);
                Assert.That(rig.Session.EndedByDebt, Is.True);
                Assert.That(rig.Loop.Held, Is.True);
                Assert.That(run.Item1.Lines, Does.Contain(OfflinePresenter.DebtEndLine));
            }
        }

        // 백그라운드에 둔 동안 마감을 넘겨 빚으로 끝나면 돌아와서 요약에 까닭 줄이 있고, 요약을 닫으면 마무리 화면이에요 (결정 544).
        [Test]
        public void OfflineDebtEndShowsFinalScreen()
        {
            using (TownRig rig = DeadlineMonthRig(false))
            {
                BackgroundFor(rig, (long)(30 * GameCalendar.DaySeconds * 1000f) + 1);
                Assert.That(rig.Session.EndedByDebt, Is.True);
                var popup = rig.Get<FamilyEventPopup>("_familyEvent");
                Assert.That(FamilyTitle(rig), Is.EqualTo(OfflinePresenter.Title));
                Assert.That(popup.GetComponentsInChildren<TMP_Text>().Select(t => t.text),
                    Has.Some.Contain(OfflinePresenter.DebtEndLine));
                rig.Call("OnPopupConfirmed");
                rig.Frame(TownLoop.MaxStep); // 마을을 그리는 다음 프레임에 멈춘 까닭을 봐요 (ShowPaydayLoanCard)
                Assert.That(rig.Get<FinalView>("_final").gameObject.activeSelf, Is.True, "마무리 화면");
                Assert.That(CardTitle(rig), Is.Null, "다른 카드가 끼지 않아요");
            }
        }

        // 사직서를 낸 해를 결산해 취준 해 첫 칸(쉬기)에 들어간 판이에요 (결정 548). 생활비 대출 600만 원을 받아 남은 달이
        // dueMonths가 되게 미리 내 두고, 돈은 money예요. owner면 내 집 대출도 있어요.
        private static TownRig JobSeekingRig(long money, int dueMonths = LivingLoan.Months, bool owner = false)
        {
            JobPlay jobs = JobPlay.HighSchoolOnly("female");
            WorkSession work = ResignedWork(jobs);
            TownRig rig = ResignedYearEnd(jobs, work, new FinanceSession(jobs.School, new ConstantRandom(0.5)));
            Assert.That((bool)rig.Call("get_JobSeekingYear"), Is.True);
            PickFirstChoice(rig);
            BorrowAndSettle(rig, money, dueMonths, owner);
            return rig;
        }

        // 생활비 대출 600만 원을 받아 남은 달이 dueMonths가 되게 미리 내 두고, 돈을 money로 맞춰요 (owner면 내 집 대출도 있어요).
        private static void BorrowAndSettle(TownRig rig, long money, int dueMonths, bool owner)
        {
            FinanceSession finance = rig.Get<FinanceSession>("_finance");
            finance.BorrowLiving(6_000_000);
            for (int i = LivingLoan.Months; i > dueMonths; i--)
            {
                rig.Session.AddMoney(finance.LivingLoan.Due - rig.Session.Money);
                finance.PassDay(0, LoanPaydayIndex(), true);
            }

            if (owner)
            {
                rig.Session.AddMoney(200_000_000);
                Assert.That(finance.BuyHouse(), Is.True);
            }

            rig.Session.AddMoney(money - rig.Session.Money);
            rig.StepMap();
        }

        // 다음에 지날 날이 월급날(25일)이 될 때까지 지나요.
        private static void PassToPayday(TownRig rig) => rig.PassDaysUntil(() =>
            GameCalendar.Date(rig.Session.SlotInYear, rig.Loop.DayIndex).day == WorkRules.PayDay);

        // 사직 뒤 취준 해 25일에 생활비 대출 납입만 나가요: 남은 달 −1, 주택 대출은 그대로(상환이 멈춰요), 카드 없음 (결정 548).
        [Test]
        public void JobSeekingPaydayPaysLivingLoan()
        {
            using (TownRig rig = JobSeekingRig(10_000_000, owner: true))
            {
                FinanceSession finance = rig.Get<FinanceSession>("_finance");
                long home = finance.Housing.LoanBalance;
                PassToPayday(rig);
                long money = rig.Session.Money;
                long due = finance.LivingLoan.Due;
                rig.PassDay();
                Assert.That(rig.Session.Money, Is.EqualTo(money - due), "생활비 대출 납입만큼 줄어요");
                Assert.That(finance.LivingLoan.DueMonths, Is.EqualTo(LivingLoan.Months - 1));
                Assert.That(finance.Housing.LoanBalance, Is.EqualTo(home), "주택 상환은 멈춰요");
                Assert.That(CardTitle(rig), Is.Null);
                Assert.That(rig.Loop.Held, Is.False);
            }
        }

        // 돈이 모자라면 카드 없이 이자만 붙고 남은 달이 줄어요. 날은 멈추지 않아요 (결정 548).
        [Test]
        public void JobSeekingShortMissesWithoutCard()
        {
            using (TownRig rig = JobSeekingRig(0))
            {
                LivingLoan loan = rig.Get<FinanceSession>("_finance").LivingLoan;
                long balance = loan.Balance;
                PassToPayday(rig);
                rig.PassDay();
                Assert.That(loan.DueMonths, Is.EqualTo(LivingLoan.Months - 1), "못 낸 달도 남은 달이 줄어요");
                Assert.That(loan.Balance, Is.GreaterThan(balance), "이자만 붙어요");
                Assert.That(CardTitle(rig), Is.Null, "카드가 없어요");
                Assert.That(rig.Loop.Held, Is.False);
                Assert.That(rig.Session.EndedByDebt, Is.False);
            }
        }

        // 취준 해 월급날에는 월급이 없어서 "생활비 대출 −₩N" 글자만 떠요. 못 냈으면 글자가 없어요 (결정 544, C7).
        [Test]
        public void JobSeekingFloatShowsLivingRepaid()
        {
            using (TownRig rig = JobSeekingRig(10_000_000))
            {
                PassToPayday(rig);
                long due = rig.Get<FinanceSession>("_finance").LivingLoan.Due;
                rig.Grade.Hud.ClearFloat();
                rig.PassDay();
                Assert.That(rig.Grade.Hud.MoneyFloatText, Is.EqualTo("생활비 대출 −₩" + UiText.Number(due)));
            }

            using (TownRig rig = JobSeekingRig(0))
            {
                PassToPayday(rig);
                rig.Grade.Hud.ClearFloat();
                rig.PassDay();
                Assert.That(rig.Grade.Hud.MoneyFloatShown, Is.False, "못 냈으면 글자가 없어요");
            }
        }

        // 꺼 둔 동안 낸 생활비 대출 납입은 요약에 "상환 · 남은" 줄로 나와요: 취준 해와 직장 마감 달 둘 다예요 (결정 544, C7).
        [Test]
        public void OfflineSummaryShowsLivingLine()
        {
            long millis = (long)(30 * GameCalendar.DaySeconds * 1000f) + 1;
            using (TownRig rig = JobSeekingRig(1_000_000))
            {
                LivingLoan loan = rig.Get<FinanceSession>("_finance").LivingLoan;
                long due = loan.Due;
                var run = ((OfflineReport, System.Action))rig.Call("RunOffline", millis);
                Assert.That(run.Item1.Lines, Does.Contain(OfflinePresenter.LivingLine(due, loan.Balance)));
                Assert.That(OfflinePresenter.LivingLine(due, loan.Balance), Does.StartWith("생활비 대출 상환 "));
            }

            using (TownRig rig = DeadlineMonthRig(true))
            {
                long due = rig.Get<FinanceSession>("_finance").LivingLoan.Due;
                var run = ((OfflineReport, System.Action))rig.Call("RunOffline", millis);
                Assert.That(run.Item1.Lines, Does.Contain(OfflinePresenter.LivingLine(due, 0)));
            }
        }

        // 마감 달에 다 못 내면 그 자리에서 빚으로 끝나 마무리 화면이에요. 꺼 둔 동안이면 그 월급날에서 진행이 멈추고 까닭 줄이
        // 있어요 (결정 548, L9).
        [Test]
        public void JobSeekingDeadlineEndsByDebt()
        {
            using (TownRig rig = JobSeekingRig(0, 1))
            {
                PassToPayday(rig);
                rig.PassDay();
                Assert.That(rig.Session.EndedByDebt, Is.True);
                Assert.That(rig.Loop.Held, Is.True);
                Assert.That(rig.Get<FinalView>("_final").gameObject.activeSelf, Is.True, "마무리 화면");
            }

            using (TownRig rig = JobSeekingRig(0, 1))
            {
                long millis = (long)(30 * GameCalendar.DaySeconds * 1000f) + 1;
                var run = ((OfflineReport, System.Action))rig.Call("RunOffline", millis);
                Assert.That(rig.Session.EndedByDebt, Is.True);
                Assert.That(rig.Loop.Held, Is.True);
                Assert.That(run.Item1.Days, Is.EqualTo(LoanPaydayIndex() + 1), "월급날에서 멈춰요");
                Assert.That(run.Item1.Lines, Does.Contain(OfflinePresenter.DebtEndLine));
            }
        }

        // 꺼 둔 동안 취준 해의 월급날도 화면에서 같은 날수를 흘린 판과 돈·장부가 같아요 (결정 548).
        [Test]
        public void OfflineJobSeekingMatchesOnline()
        {
            using (TownRig offline = JobSeekingRig(1_000_000))
            using (TownRig online = JobSeekingRig(1_000_000))
            {
                long millis = (long)(30 * GameCalendar.DaySeconds * 1000f) + 1;
                var run = ((OfflineReport, System.Action))offline.Call("RunOffline", millis);
                PassDays(online, run.Item1.Days);
                Assert.That(run.Item1.Days, Is.EqualTo(30));
                Assert.That(Ledger(offline).DueMonths, Is.EqualTo(LivingLoan.Months - 1), "한 번 냈어요");
                Assert.That(Ledger(offline), Is.EqualTo(Ledger(online)));
                Assert.That(offline.Session.Money, Is.EqualTo(online.Session.Money));
            }
        }

        // 취준 해의 월급날에 한 번 내고, 재입사한 뒤의 월급날에도 한 번만 내요: 새 갈래와 직장 월급날이 겹치지 않아요 (결정 548).
        [Test]
        public void RejoinPaysOncePerPayday()
        {
            JobPlay jobs = JobPlay.HighSchoolOnly("female");
            WorkSession work = ResignedWork(jobs);
            var finance = new FinanceSession(jobs.School, new ConstantRandom(0.5));
            using (TownRig rig = TownRig.AtYearEnd(jobs, work, finance))
            {
                SettleResignedAndBorrow(rig, work, finance);
                rig.Call("OnWorkDay", LoanPaydayIndex());
                Assert.That(finance.LivingLoan.DueMonths, Is.EqualTo(LivingLoan.Months - 1), "취준 해 월급날 한 번");

                jobs.ReachSeason(Career.Office);
                Assert.That(jobs.ApplyAndDecide("E", true).Hired, Is.True);
                rig.Call("OnRejoinHired");
                Assert.That((bool)rig.Call("get_JobSeekingYear"), Is.False);
                rig.Call("OnWorkDay", LoanPaydayIndex());
                Assert.That(finance.LivingLoan.DueMonths, Is.EqualTo(LivingLoan.Months - 2), "재입사 뒤 월급날도 한 번");
            }
        }

        // 사직 결산을 하고 취준 해로 들어가 생활비 대출을 받고 돈을 넉넉히 둬요.
        private static void SettleResignedAndBorrow(TownRig rig, WorkSession work, FinanceSession finance)
        {
            var (company, performance) = ((string, int))rig.Call("BeforeWorkSettle");
            YearEndReport report = work.Settle();
            rig.Call("AfterWorkSettle", company, performance, report);
            rig.Call("RejoinJobSearchIfResigned", report);
            finance.BorrowLiving(6_000_000);
            rig.Session.AddMoney(100_000_000);
        }

        // 입사 전과 노후(사직 뒤 은퇴한 판도)에는 새 갈래가 돌지 않아요. 노후 납입은 기존 길(RetirementSession)로만 나가요.
        [Test]
        public void JobSeekingBranchSkipsPreHireAndOldAge()
        {
            AssertBranchSkipsPreHire();
            AssertBranchSkipsOldAge();
        }

        private static void AssertBranchSkipsPreHire()
        {
            JobPlay jobs = JobPlay.HighSchoolOnly("female");
            using (TownRig before = TownRig.WithPlay(jobs))
            {
                var finance = new FinanceSession(jobs.School, new ConstantRandom(0.5));
                finance.BorrowLiving(6_000_000);
                before.Set("_finance", finance);
                before.Call("OnWorkDay", LoanPaydayIndex());
                Assert.That((bool)before.Call("get_JobSeekingYear"), Is.False, "입사 전");
                Assert.That(finance.LivingLoan.DueMonths, Is.EqualTo(LivingLoan.Months));
            }
        }

        private static void AssertBranchSkipsOldAge()
        {
            using (TownRig old = EndingFlowTests.Retired(out JobPlay retired, out WorkSession work))
            {
                // 사직한 뒤 취준 해 끝에 은퇴한 판과 같은 상태예요 (PresenterWorkTests.ResignedThenRetiredHud)
                typeof(WorkSession).GetProperty(nameof(WorkSession.Resigned)).SetValue(work, true);
                FinanceSession finance = old.Get<FinanceSession>("_finance");
                finance.BorrowLiving(6_000_000);
                retired.School.AddMoney(1_000_000_000);
                old.Call("OnWorkDay", LoanPaydayIndex());
                old.Call("PassJobSeekingDayOffline", new OfflineReport());
                Assert.That((bool)old.Call("get_JobSeekingYear"), Is.False, "노후");
                Assert.That(finance.LivingLoan.DueMonths, Is.EqualTo(LivingLoan.Months));
                EndingFlowTests.Click(old, "5년 보내기");
                Assert.That(finance.LivingLoan.IsOpen, Is.False, "노후 납입은 기존 길로 60달 다 나가요");
                Assert.That(finance.LivingLoan.Defaulted, Is.False);
            }
        }

        // 꺼 둔 동안 마감을 넘긴 취준 해도 요약을 닫으면 마무리 화면이에요 (결정 548, 재직 쪽은 OfflineDebtEndShowsFinalScreen).
        [Test]
        public void JobSeekingOfflineDebtEndShowsFinalScreen()
        {
            using (TownRig rig = JobSeekingRig(0, 1))
            {
                BackgroundFor(rig, (long)(30 * GameCalendar.DaySeconds * 1000f) + 1);
                Assert.That(rig.Session.EndedByDebt, Is.True);
                Assert.That(FamilyTitle(rig), Is.EqualTo(OfflinePresenter.Title));
                rig.Call("OnPopupConfirmed");
                rig.Frame(TownLoop.MaxStep);
                Assert.That(rig.Get<FinalView>("_final").gameObject.activeSelf, Is.True, "마무리 화면");
            }
        }

        // 입사한 판에서 사직서를 내고 칸을 채워 둬요.
        private static WorkSession ResignedWork(JobPlay jobs)
        {
            WorkSession work = HiredWork(jobs);
            work.Events.Clear();
            work.RequestResign();
            PrepSlots(jobs);
            return work;
        }

        // 사직 결산을 넘겨 취준 해로 들어가요.
        private static TownRig ResignedYearEnd(JobPlay jobs, WorkSession work, FinanceSession finance)
        {
            TownRig rig = TownRig.AtYearEnd(jobs, work, finance);
            rig.Set("_jobPresenter", new JobPresenter(jobs.School, jobs.Job, jobs.Rules)); // 마무리 화면의 입사 줄용
            rig.Call("OnYearEndConfirmed");
            return rig;
        }

        // 첫 칸이 잠기지 않았으면 첫 보기를 골라요.
        private static void PickFirstChoice(TownRig rig)
        {
            if (!rig.Loop.SlotLocked)
            {
                rig.Call("OnChoicePicked", rig.Loop.Slot.Affordable.First());
            }
        }

        // 사직 결산이 끝난 취준 해 판이에요. loan이면 생활비 대출을 사직 결산 앞에 받아 둬요 (결정 549: 칩은 결산이 정해요).
        private static TownRig ResignedRig(bool loan, long money = 500_000_000)
        {
            JobPlay jobs = JobPlay.HighSchoolOnly("female");
            WorkSession work = ResignedWork(jobs);
            var finance = new FinanceSession(jobs.School, new ConstantRandom(0.5));
            if (loan)
            {
                finance.BorrowLiving(6_000_000);
            }

            TownRig rig = ResignedYearEnd(jobs, work, finance);
            PickFirstChoice(rig);
            rig.Session.AddMoney(money - rig.Session.Money);
            rig.StepMap();
            return rig;
        }

        private static bool MenuOpens(TownRig rig)
        {
            rig.Call("OpenMoneyMenu", MoneyTab.House);
            bool open = rig.Get<MoneyMenuView>("_moneyMenu").gameObject.activeSelf;
            rig.Call("CloseMoneyMenu");
            return open;
        }

        // 취준 해에는 생활비 대출이 열려 있을 때만 돈 칩이 켜지고 [돈 관리]가 열려요: 사직 결산 뒤와 이어 한 뒤가 같아요
        // (결정 549, C5).
        [Test]
        public void JobSeekingChipOnOnlyWithLoan()
        {
            AssertChipOnWithLoan();
            AssertChipOffWithoutLoan();
        }

        private static void AssertChipOnWithLoan()
        {
            using (TownRig rig = ResignedRig(true))
            {
                Assert.That(rig.Grade.Hud.MoneyButtonOn, Is.True, "사직 결산 뒤 대출이 있으면 켜요");
                Assert.That(MenuOpens(rig), Is.True);
                rig.Call("SaveLife");
                using (TownRig resumed = TownRig.Resumed(rig.Files))
                {
                    Assert.That((bool)resumed.Call("get_JobSeekingYear"), Is.True);
                    Assert.That(resumed.Grade.Hud.MoneyButtonOn, Is.True, "이어 해도 켜요");
                    Assert.That(MenuOpens(resumed), Is.True);
                }
            }
        }

        private static void AssertChipOffWithoutLoan()
        {
            using (TownRig rig = ResignedRig(false))
            {
                Assert.That(rig.Grade.Hud.MoneyButtonOn, Is.False, "대출이 없으면 꺼요");
                Assert.That(MenuOpens(rig), Is.False);
                rig.Call("SaveLife");
                using (TownRig resumed = TownRig.Resumed(rig.Files))
                {
                    Assert.That(resumed.Grade.Hud.MoneyButtonOn, Is.False);
                    Assert.That(MenuOpens(resumed), Is.False);
                }
            }
        }

        // 취준 해 메뉴에서는 예금 빼기·주식 팔기·대출 갚기만 켜요. 기업 고르기도 켜요 (결정 550).
        [Test]
        public void JobSeekingOnlyTakeSellPayEnabled()
        {
            using (TownRig rig = ResignedRig(true))
            {
                FinanceSession finance = rig.Get<FinanceSession>("_finance");
                finance.PutDeposit(5_000_000);
                Assert.That(finance.BuyStock(0, 10_000_000), Is.GreaterThan(0));
                rig.Call("OpenMoneyMenu", MoneyTab.House);
                var menus = new[] { MoneyTab.House, MoneyTab.Saving, MoneyTab.Stock, MoneyTab.Lottery };
                MoneyActions actions = (MoneyActions)rig.Call("NewMoneyActions");
                var presenter = rig.Get<MoneyPresenter>("_moneyPresenter");
                Assert.That(presenter.Restricted, Is.True);
                string[] enabled = menus.SelectMany(t => EnabledLabels(presenter.Menu(t, actions))).ToArray();
                Assert.That(enabled, Does.Contain("10만 빼기").And.Contain("100만 빼기").And.Contain("모두 빼기"));
                Assert.That(enabled, Does.Contain("절반 팔기").And.Contain("모두 팔기"));
                Assert.That(enabled, Does.Contain("100만").And.Contain("1,000만").And.Contain("전부"));
                string[] blocked = enabled.Where(l => l.EndsWith("넣기") || l.EndsWith("사기") || l.StartsWith("월 ")
                    || l == "해지" || l == "팔기" || l.StartsWith("구독") || l.Contains("보증금")).ToArray();
                Assert.That(blocked, Is.Empty, string.Join(",", blocked));
                Assert.That(EnabledLabels(presenter.Menu(MoneyTab.Lottery, actions)), Is.Empty);
                Assert.That(enabled.Length, Is.EqualTo(3 + 2 + 3 + 10), "빼기 3 + 팔기 2 + 갚기 3 + 기업 10");
            }
        }

        private static IEnumerable<string> EnabledLabels(MoneyMenuData data) =>
            data.Rows.SelectMany(r => r.Buttons).Where(b => b.Enabled).Select(b => b.Label)
                .Select(l => l.Contains("원") ? "기업" : l); // 기업 버튼 글자는 가격이 붙어요

        // 취준 해에 대출을 전부 갚으면 메뉴가 열려 있는 동안은 칩이 그대로고, 메뉴를 닫을 때 꺼져요 (C5).
        [Test]
        public void ChipOffAfterPayingAll()
        {
            using (TownRig rig = ResignedRig(true))
            {
                rig.Call("OpenMoneyMenu", MoneyTab.House);
                rig.Call("OnMoneyPayLiving", rig.Get<FinanceSession>("_finance").LivingLoan.Balance);
                Assert.That(rig.Get<FinanceSession>("_finance").LivingLoan.IsOpen, Is.False);
                Assert.That(rig.Grade.Hud.MoneyButtonOn, Is.True, "열려 있는 동안은 그대로예요");
                rig.Call("OpenMoneyMenu", MoneyTab.Saving);
                Assert.That(rig.Get<MoneyTab>("_moneyTab"), Is.EqualTo(MoneyTab.Saving), "탭은 바꿀 수 있어요");
                rig.Call("CloseMoneyMenu");
                Assert.That(rig.Grade.Hud.MoneyButtonOn, Is.False, "닫으면 꺼져요");
                Assert.That(MenuOpens(rig), Is.False);
            }
        }

        // 취준 해에 생활비 대출이 없어 돈 칩이 꺼진 채 60세에 은퇴하면 칩이 켜져요 (RetireAfterPrepYear, 결정 549).
        [Test]
        public void RetireAfterPrepYearTurnsMoneyChipOn()
        {
            JobPlay jobs = EndingFlowTests.Hired(out WorkSession work, 58);
            PrepSlots(jobs);
            work.RequestResign();
            work.Settle();
            jobs.Job.Rejoin(work.TotalYears);
            jobs.Job.ChooseCareer(Career.Office);
            PrepSlots(jobs);
            using (TownRig rig = EndingFlowTests.Rig(jobs, work))
            {
                Assert.That(rig.Grade.Hud.MoneyButtonOn, Is.False, "취준 해 · 대출 없음");
                rig.Call("NextSlot");
                Assert.That(work.IsRetired, Is.True);
                Assert.That(rig.Grade.Hud.MoneyButtonOn, Is.True, "은퇴로 칩이 켜져요");
            }
        }
    }
}
