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
                var before = Ledger(saved);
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
                    Assert.That(Ledger(resumed).Balance, Is.Zero, "빌리지 않았어요");
                    resumed.StepMap();
                    resumed.PassDaysUntil(() => resumed.Loop.Held);
                    Assert.That(resumed.Loop.DayIndex, Is.EqualTo(day));
                    Assert.That(CardTitle(resumed), Is.EqualTo("생활비가 모자라요"));
                    Assert.That(resumed.Get<FinanceSession>("_finance").PaydayShort, Is.EqualTo(offer));
                    Assert.That(Ledger(resumed).Balance, Is.Zero, "카드만 떴고 빌리지 않았어요");
                }
            }
        }
    }
}
