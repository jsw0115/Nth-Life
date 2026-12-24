using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using NthLife.DataModels;
using NthLife.Life;

namespace NthLife.Tests
{
    /// <summary>
    /// 돈을 옮기는 세션이에요: 예금·적금·주식·복권·신문과 월급날·월말·연말 (결정 140·141·143·354, 인생 초안 5장).
    /// 생성자의 첫 PlanYear가 FakeRandom 값 21개를 먼저 써요 (M19). 값이 모자라면 0이 나와 폭락 해가 되니
    /// 늘 21개를 채워요.
    /// </summary>
    public sealed class FinanceSessionTests
    {
        // 3/25 (월급날, 월말 아님)과 3/31 (월말), 4/30 (월말).
        private const int Slot = 0;
        private const int Payday = 24;
        private const int MonthEnd1 = 30;
        private const int MonthEnd2 = 60;

        private PrototypeRulesData _rules;

        [SetUp]
        public void SetUp() => _rules = TestData.Rules();

        // 해 시작 뽑기 21개 (StockMarketTests.Draws와 같은 순서). 뒤에 extra를 이어 붙여요.
        internal static FakeRandom Year(double crash = 0.5, params double[] extra)
        {
            return new FakeRandom(YearValues(crash).Concat(extra).ToArray());
        }

        internal static double[] YearValues(double crash)
        {
            var values = new List<double> { crash };
            values.AddRange(Enumerable.Repeat(0.5, 15));
            values.AddRange(new[] { 0.0, 0.9, 0.5, 0.0, 0.0 });
            return values.ToArray();
        }

        // 월말 주가 흔들림 뽑기 10개 (기업마다 하나, 0.5는 흔들림 없음). 월말에 복권 뽑기보다 먼저 써요 (결정 423).
        private static double[] Wobble() => Enumerable.Repeat(0.5, FinanceRules.StockCount).ToArray();

        private FinanceSession Begin(FakeRandom random, long money, out SchoolLifeSession school)
        {
            school = WorkSessionTests.BeginWork(_rules, 50).school;
            school.AddMoney(money - school.Money);
            return new FinanceSession(school, random);
        }

        private FinanceSession Begin(long money, out SchoolLifeSession school) => Begin(Year(), money, out school);

        internal static void MonthEnds(FinanceSession finance, int count)
        {
            int done = 0;
            for (int slot = 0; slot < 4 && done < count; slot++)
            {
                for (int day = 0; day < GameCalendar.DaysIn(slot) && done < count; day++)
                {
                    if (GameCalendar.IsMonthEnd(slot, day))
                    {
                        finance.PassDay(slot, day, false);
                        done++;
                    }
                }
            }
        }

        [Test]
        public void MoneyConserved()
        {
            var finance = Begin(3_000_000, out var school);

            Assert.IsTrue(finance.PutDeposit(1_000_000));
            Assert.IsTrue(finance.TakeDeposit(300_000));
            Assert.IsTrue(finance.JoinSaving(100_000));
            finance.PassDay(Slot, Payday, true);
            Assert.AreEqual(100_000, finance.CancelSaving());
            Assert.AreEqual(1_000_000, finance.BuyStock(0, 1_000_000));
            Assert.AreEqual(1_000_000, finance.SellAllStocks());

            Assert.AreEqual(2_300_000, school.Money);
            Assert.AreEqual(700_000, finance.Deposit.Balance);
            Assert.AreEqual(3_000_000, school.Money + finance.Deposit.Balance);
        }

        // 모자란 돈은 예금, 그다음 주식을 한 주씩 팔아 마련해요. 적금은 안 깨요 (결정 702).
        [Test]
        public void RaiseBreaksTheDepositThenSellsStocksButKeepsTheSaving()
        {
            var finance = Begin(3_000_000, out var school);
            finance.PutDeposit(1_000_000);
            finance.JoinSaving(100_000);
            finance.PassDay(Slot, Payday, true);
            finance.BuyStock(0, 500_000);
            finance.BuyStock(1, 500_000);
            long cash = school.Money;
            Assert.AreEqual(2_000_000, finance.Reserve);

            Assert.AreEqual(600_000, finance.Raise(600_000));
            Assert.AreEqual(400_000, finance.Deposit.Balance);
            Assert.AreEqual(50, finance.Market.Shares(0), "예금부터 깨요");
            Assert.AreEqual(710_000, finance.Raise(705_000), "주식은 한 주씩이라 조금 더 받아요");
            Assert.AreEqual(19, finance.Market.Shares(0));
            Assert.AreEqual(690_000, finance.Raise(10_000_000), "있는 만큼만이에요");
            Assert.AreEqual(0, finance.Raise(1));
            Assert.AreEqual(0, finance.Raise(-5));

            Assert.AreEqual(cash + 2_000_000, school.Money);
            Assert.AreEqual(100_000, finance.Saving.Paid);
        }

        [Test]
        public void PutNeedsCash()
        {
            var finance = Begin(100_000, out var school);

            Assert.IsFalse(finance.PutDeposit(100_001));
            Assert.IsFalse(finance.PutDeposit(0));
            Assert.AreEqual(100_000, school.Money);
            Assert.AreEqual(0, finance.Deposit.Balance);
            Assert.IsTrue(finance.PutDeposit(100_000));
            Assert.IsFalse(finance.TakeDeposit(100_001));
            Assert.IsFalse(finance.TakeDeposit(-1));
            Assert.AreEqual(0, school.Money);
            Assert.AreEqual(100_000, finance.Deposit.Balance);
        }

        [Test]
        public void FailedOperationsChangeNothing()
        {
            var finance = Begin(5_000, out var school);

            Assert.IsFalse(finance.JoinSaving(150_000));
            Assert.IsFalse(finance.JoinSaving(600_000));
            Assert.IsFalse(finance.Saving.Joined);
            Assert.AreEqual(0, finance.CancelSaving());
            Assert.AreEqual(0, finance.BuyStock(0, 5_000));
            Assert.AreEqual(0, finance.BuyStock(10, 5_000));
            Assert.AreEqual(0, finance.BuyStock(-1, 5_000));
            Assert.AreEqual(0, finance.SellStock(0, 1));
            Assert.AreEqual(0, finance.SellStock(10, 1));
            Assert.AreEqual(0, finance.SellAllStocks());
            Assert.IsFalse(finance.BuyTicket());
            Assert.AreEqual(5_000, school.Money);
            Assert.AreEqual(0, finance.Lottery.BoughtThisMonth);
        }

        [Test]
        public void SavingCanBeUsedOnce()
        {
            var finance = Begin(1_000_000, out _);

            Assert.IsTrue(finance.JoinSaving(100_000));
            Assert.IsFalse(finance.JoinSaving(100_000));
            finance.CancelSaving();
            Assert.IsFalse(finance.JoinSaving(100_000));
        }

        [Test]
        public void BuyStockSpendsOnlyWhatItCosts()
        {
            var finance = Begin(25_000, out var school);

            Assert.AreEqual(20_000, finance.BuyStock(1, 1_000_000));
            Assert.AreEqual(5_000, school.Money);
            Assert.AreEqual(2, finance.Market.Shares(1));
            Assert.AreEqual(10_000, finance.SellStock(1, 1));
            Assert.AreEqual(15_000, school.Money);
        }

        [Test]
        public void PaydaySaving()
        {
            var finance = Begin(1_000_000, out var school);
            finance.JoinSaving(300_000);

            finance.PassDay(Slot, Payday, false);
            Assert.AreEqual(1_000_000, school.Money);
            Assert.AreEqual(0, finance.Saving.MonthsPaid);

            finance.PassDay(Slot, Payday, true);
            Assert.AreEqual(700_000, school.Money);
            Assert.AreEqual(1, finance.Saving.MonthsPaid);
        }

        [Test]
        public void PaydaySavingSkipsWhenShort()
        {
            var finance = Begin(299_999, out var school);
            finance.JoinSaving(300_000);

            finance.PassDay(Slot, Payday, true);

            Assert.AreEqual(299_999, school.Money);
            Assert.AreEqual(0, finance.Saving.MonthsPaid);
            Assert.IsTrue(finance.Saving.Joined);
        }

        [Test]
        public void SavingMaturesOnPayday()
        {
            var finance = Begin(100_000_000, out var school);
            finance.JoinSaving(500_000);
            for (int i = 0; i < 35; i++)
            {
                finance.PassDay(Slot, Payday, true);
            }

            long before = school.Money;
            Assert.AreEqual(FinanceNews.None, finance.TakeNews());

            finance.PassDay(Slot, Payday, true);

            long payout = 500_000L * 36 * 106 / 100;
            Assert.AreEqual(before + payout - 500_000, school.Money);
            Assert.AreEqual(payout, finance.LastPayout);
            Assert.IsFalse(finance.Saving.Joined);
            Assert.AreEqual(FinanceNews.SavingMatured, finance.TakeNews());
            Assert.AreEqual(FinanceNews.None, finance.TakeNews());
        }

        [Test]
        public void NewspaperFee()
        {
            var finance = Begin(1_000_000, out var school);

            finance.PassDay(Slot, Payday, true);
            Assert.AreEqual(1_000_000, school.Money);

            finance.SetNewspaper(true);
            finance.PassDay(Slot, Payday, false);
            Assert.AreEqual(1_000_000, school.Money);
            finance.PassDay(Slot, Payday, true);
            Assert.AreEqual(970_000, school.Money);
            Assert.IsTrue(finance.Newspaper);
        }

        [Test]
        public void NewspaperStopsWhenShort()
        {
            var finance = Begin(29_999, out var school);
            finance.SetNewspaper(true);

            finance.PassDay(Slot, Payday, true);

            Assert.IsFalse(finance.Newspaper);
            Assert.AreEqual(29_999, school.Money);
        }

        [Test]
        public void NewspaperHintNeedsAPaidPayday()
        {
            var finance = Begin(1_000_000, out _);
            Assert.IsFalse(finance.NewspaperPaid);

            finance.SetNewspaper(true);
            Assert.IsFalse(finance.NewspaperPaid, "켜기만 하면 아직이에요");
            finance.PassDay(Slot, Payday, false);
            Assert.IsFalse(finance.NewspaperPaid, "월급날이 아니에요");
            finance.PassDay(Slot, Payday, true);
            Assert.IsTrue(finance.NewspaperPaid, "신문값을 낸 뒤부터예요");
        }

        [Test]
        public void NewspaperPaidIsFalseWhenTheFeeWasNotTaken()
        {
            var finance = Begin(29_999, out _);
            finance.SetNewspaper(true);

            finance.PassDay(Slot, Payday, true);

            Assert.IsFalse(finance.Newspaper);
            Assert.IsFalse(finance.NewspaperPaid, "돈이 모자라 못 냈어요");
        }

        [Test]
        public void NewspaperPaidResetsInTheNewYear()
        {
            var finance = Begin(Year(0.5, YearValues(0.5).Append(0.5).ToArray()), 5_000_000, out _); // 22번째는 집값
            finance.SetNewspaper(true);
            finance.PassDay(Slot, Payday, true);
            Assert.IsTrue(finance.NewspaperPaid);

            finance.Settle("없는회사", 50);

            Assert.IsTrue(finance.Newspaper, "구독은 이어져요");
            Assert.IsFalse(finance.NewspaperPaid, "새 해 힌트는 다시 내야 봐요");
            finance.PassDay(Slot, Payday, true);
            Assert.IsTrue(finance.NewspaperPaid);
        }

        [Test]
        public void MonthEndDraw()
        {
            var finance = Begin(Year(0.5, Wobble().Concat(new[] { 0.0, 0.9 }).ToArray()), 1_000_000, out var school);
            Assert.GreaterOrEqual(school.Age, FinanceRules.LotteryMinAge);

            Assert.IsTrue(finance.BuyTicket());
            Assert.IsTrue(finance.BuyTicket());
            Assert.AreEqual(980_000, school.Money);

            Assert.IsNull(finance.PassDay(Slot, Payday, false));
            var result = finance.PassDay(Slot, MonthEnd1, false);

            Assert.AreEqual(2, result.Tickets);
            Assert.AreEqual(1, result.BestRank);
            Assert.AreEqual(1_000_000_000L, result.Prize);
            Assert.AreEqual(980_000 + 1_000_000_000L, school.Money);
            Assert.AreEqual(0, finance.Lottery.BoughtThisMonth);
            Assert.AreEqual(FinanceNews.LotteryFirst, finance.TakeNews());
            Assert.AreEqual(FinanceNews.None, finance.TakeNews());
        }

        [Test]
        public void SecondPrizeNewsAndNoNewsForLowRanks()
        {
            double[] extra = Wobble().Concat(new[] { 0.00001, 0.05 }).Concat(Wobble()).Append(0.05).ToArray();
            var finance = Begin(Year(0.5, extra), 1_000_000, out _);
            finance.BuyTicket();
            finance.BuyTicket();

            var result = finance.PassDay(Slot, MonthEnd1, false);

            Assert.AreEqual(2, result.BestRank);
            Assert.AreEqual(FinanceNews.LotterySecond, finance.TakeNews());
            finance.BuyTicket();
            finance.PassDay(Slot, MonthEnd2, false);
            Assert.AreEqual(FinanceNews.None, finance.TakeNews());
        }

        [Test]
        public void TicketLimitAndMoney()
        {
            var finance = Begin(1_000_000, out var school);
            for (int i = 0; i < FinanceRules.TicketsPerMonth; i++)
            {
                Assert.IsTrue(finance.BuyTicket());
            }

            Assert.IsFalse(finance.BuyTicket());
            Assert.AreEqual(1_000_000 - 50_000, school.Money);
            Assert.AreEqual(5, finance.Lottery.BoughtThisMonth);
        }

        [Test]
        public void NoTicketsNoDraw()
        {
            var random = Year();
            var finance = Begin(random, 1_000_000, out _);

            Assert.IsNull(finance.PassDay(Slot, MonthEnd1, false));
            Assert.AreEqual(0, random.Remaining);
            Assert.AreEqual(1, finance.Market.Month);
        }

        [Test]
        public void CrashNews()
        {
            var finance = Begin(Year(0.1), 1_000_000, out _);
            Assert.IsTrue(finance.Market.CrashYear);

            finance.PassDay(Slot, Payday, false);
            Assert.AreEqual(FinanceNews.None, finance.TakeNews());
            finance.PassDay(Slot, MonthEnd1, false);
            Assert.AreEqual(FinanceNews.Crash, finance.TakeNews());
            Assert.AreEqual(FinanceNews.None, finance.TakeNews());

            finance.PassDay(Slot, MonthEnd2, false);
            Assert.AreEqual(FinanceNews.None, finance.TakeNews());
        }

        [Test]
        public void NoCrashNewsInNormalYear()
        {
            var finance = Begin(1_000_000, out _);

            MonthEnds(finance, 3);

            Assert.AreEqual(FinanceNews.None, finance.TakeNews());
        }

        [Test]
        public void EmployerUsesYearPerformance()
        {
            var finance = Begin(5_000_000, out _);
            finance.BuyStock(2, 1_000_000);

            double other = finance.Preview("다른회사", 70).StockChange;
            double preview = finance.Preview("큰별그룹", 70).StockChange;
            double low = finance.Preview("큰별그룹", 39).StockChange;
            double mid = finance.Preview("큰별그룹", 55).StockChange;
            double settle = finance.Settle("큰별그룹", 70).StockChange;

            Assert.AreEqual(0.05, other, 1e-9);
            Assert.AreEqual(0.05, mid, 1e-9);
            Assert.AreEqual(0.08, preview, 1e-9);
            Assert.AreEqual(0.02, low, 1e-9);
            Assert.AreEqual(preview, settle, 1e-9);
        }

        [Test]
        public void YearEndFields()
        {
            var finance = Begin(Year(), 50_000_000, out var school);
            finance.PutDeposit(1_200_000);
            finance.JoinSaving(100_000);
            for (int i = 0; i < 24; i++)
            {
                finance.PassDay(Slot, Payday, true);
            }

            MonthEnds(finance, 12);
            long money = school.Money;

            var first = finance.Preview("없는회사", 50);
            var second = finance.Preview("없는회사", 50);

            Assert.AreEqual(36_000, first.Interest);
            Assert.AreEqual(1_236_000, first.DepositBalance);
            Assert.IsFalse(first.HasStocks);
            Assert.IsTrue(first.SavingJoined);
            Assert.AreEqual(24, first.SavingMonths);
            Assert.AreEqual(2_400_000, first.SavingPaid);
            Assert.AreEqual(first.Interest, second.Interest);
            Assert.AreEqual(1_200_000, finance.Deposit.Balance);
            Assert.AreEqual(36_000, finance.Deposit.Accrued);
            Assert.AreEqual(12, finance.Market.Month);
            Assert.AreEqual(money, school.Money);
        }

        [Test]
        public void SettlePaysInterestAndFixesStocks()
        {
            var finance = Begin(50_000_000, out _);
            finance.PutDeposit(1_200_000);
            finance.BuyStock(3, 1_000_000);
            MonthEnds(finance, 12);

            var settled = finance.Settle("없는회사", 50);

            Assert.AreEqual(36_000, settled.Interest);
            Assert.AreEqual(1_236_000, settled.DepositBalance);
            Assert.AreEqual(1_236_000, finance.Deposit.Balance);
            Assert.AreEqual(0, finance.Deposit.Accrued);
            Assert.IsTrue(settled.HasStocks);
            Assert.AreEqual(100, finance.Market.Shares(3));
            Assert.AreEqual(finance.Market.Value, settled.StockValue);
            Assert.AreEqual(0, finance.Market.Month);
        }

        [Test]
        public void PreviewStockValueMatchesSettle()
        {
            var finance = Begin(50_000_000, out _);
            finance.BuyStock(2, 1_000_000);
            MonthEnds(finance, 12);

            var preview = finance.Preview("큰별그룹", 80);
            var settled = finance.Settle("큰별그룹", 80);

            Assert.AreEqual(settled.StockValue, preview.StockValue);
            Assert.AreEqual(1_080_000, settled.StockValue);
        }

        [Test]
        public void SettleDrawsNextYear()
        {
            var random = Year(0.5, YearValues(0.1).Append(0.5).ToArray()); // 22번째는 집값 (H13)
            var finance = Begin(random, 1_000_000, out _);
            Assert.IsFalse(finance.Market.CrashYear);
            Assert.AreEqual(22, random.Remaining, "다음 해 계획 21개와 집값 하나");

            finance.Settle("없는회사", 50);

            Assert.AreEqual(0, random.Remaining);
            Assert.IsTrue(finance.Market.CrashYear);
            Assert.AreEqual(0, finance.Market.Month);
        }

        [Test]
        public void NetWorthAndFire()
        {
            var finance = Begin(140_000_000, out var school);
            finance.PutDeposit(40_000_000);

            Assert.AreEqual(100_000_000, school.Money);
            Assert.AreEqual(130_000_000L, finance.NetWorth(10_000_000));
            Assert.AreEqual(0.26, finance.FireProgress(10_000_000), 1e-12);

            school.AddMoney(600_000_000 - school.Money);
            Assert.AreEqual(1.0, finance.FireProgress(0));
            Assert.AreEqual(0.0, finance.FireProgress(10_000_000_000L));
        }

        [Test]
        public void NetWorthCountsSavingAndStocks()
        {
            var finance = Begin(10_000_000, out _);
            finance.JoinSaving(500_000);
            finance.PassDay(Slot, Payday, true);
            finance.BuyStock(0, 1_000_000);

            Assert.AreEqual(10_000_000L, finance.NetWorth(0));
        }

        // 월급날 낸 생활비 대출 납입은 PaydayLivingRepaid에 담겨요. 대출이 없는 월급날과 월급날이 아닌 날은 0이에요 (결정 544).
        [Test]
        public void PaydayLivingRepaidHoldsPaidDue()
        {
            var finance = Begin(0, out _);
            finance.PassDay(Slot, Payday, true);
            Assert.AreEqual(0L, finance.PaydayLivingRepaid, "대출이 없어요");
            finance.BorrowLiving(6_000_000);
            long due = finance.LivingLoan.Due;

            finance.PassDay(Slot, Payday, true);
            Assert.AreEqual(due, finance.PaydayLivingRepaid, "낸 납입이에요");
            finance.PassDay(Slot, Payday + 1, false);
            Assert.AreEqual(0L, finance.PaydayLivingRepaid, "월급날이 아니에요");
        }

        // 돈이 모자라 못 낸 월급날은 0이에요 (결정 544).
        [Test]
        public void PaydayLivingRepaidIsZeroWhenShort()
        {
            var finance = Begin(0, out var school);
            finance.BorrowLiving(6_000_000);
            school.AddMoney(finance.LivingLoan.Due - 1 - school.Money);

            finance.PassDay(Slot, Payday, true);

            Assert.AreEqual(0L, finance.PaydayLivingRepaid, "모자라서 못 냈어요");
            Assert.AreEqual(LivingLoan.Months - 1, finance.LivingLoan.DueMonths, "남은 달은 줄어요");
        }

        // 취준 해 월급날(PassLivingLoanPayday)도 낸 만큼만 담고, 못 내면 0이에요 (결정 548).
        [Test]
        public void PaydayLivingRepaidOnJobSeekingPayday()
        {
            var finance = Begin(0, out var school);
            finance.BorrowLiving(6_000_000);
            long due = finance.LivingLoan.Due;

            finance.PassLivingLoanPayday();
            Assert.AreEqual(due, finance.PaydayLivingRepaid, "낸 납입이에요");
            school.AddMoney(-school.Money);
            finance.PassLivingLoanPayday();
            Assert.AreEqual(0L, finance.PaydayLivingRepaid, "돈이 모자라 못 냈어요");
        }
    }
}
