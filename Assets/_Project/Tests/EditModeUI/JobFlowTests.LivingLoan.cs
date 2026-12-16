using System.Linq;
using NthLife.Life;
using NUnit.Framework;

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
                rig.StepMap();
                rig.PassDaysUntil(() => !finance.LivingLoan.IsOpen);
                Assert.That(CardTitle(rig), Is.Null, "카드가 없어요");
                Assert.That(rig.Grade.Hud.MoneyFloatText, Does.EndWith(" · 대출 못 냈어요"));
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
    }
}
