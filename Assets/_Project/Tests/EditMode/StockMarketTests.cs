using System.Linq;
using NUnit.Framework;
using NthLife.Core;
using NthLife.Life;

namespace NthLife.Tests
{
    /// <summary>
    /// 가상 기업 10곳 주식 시장이에요 (결정 128·143·242·243·372, 인생 초안 5장·5-1).
    /// 해 시작 뽑기는 21번 고정이에요: 폭락 1, 뉴스 5, 기업 10, 소문(기업·결과·날) 3, 힌트(업종·맞음) 2.
    /// </summary>
    public sealed class StockMarketTests
    {
        private static readonly string[] Names =
        {
            "반짝랩스", "구름다리소프트", "큰별그룹", "반딧불칩스", "햇살한끼",
            "포근푸드", "차곡증권", "느티나무금융", "주춧돌건설", "너른터건설",
        };

        private static FakeRandom Draws(
            double crash = 0.5, double rumorStock = 0.0, double rumorResult = 0.9, double rumorDay = 0.5,
            double hintSector = 0.0, double hintCorrect = 0.0, double news = 0.5, double company = 0.5)
        {
            var values = new System.Collections.Generic.List<double> { crash };
            values.AddRange(Enumerable.Repeat(news, 5));
            values.AddRange(Enumerable.Repeat(company, 10));
            values.AddRange(new[] { rumorStock, rumorResult, rumorDay, hintSector, hintCorrect });
            return new FakeRandom(values.ToArray());
        }

        // 흔들림이 없는 달말 (값 0.5 → 흔들림 0)로 닫아요. random을 주면 그 값으로 닫아요 (결정 423).
        private static void CloseMonths(StockMarket market, int count, IRandom random = null)
        {
            random = random ?? new FakeRandom(Enumerable.Repeat(0.5, count * FinanceRules.StockCount).ToArray());
            for (int i = 0; i < count; i++)
            {
                market.CloseMonth(random);
            }
        }

        [Test]
        public void StartsFlat()
        {
            var market = new StockMarket();

            Assert.That(market.Stocks.Count, Is.EqualTo(10));
            Assert.That(market.Stocks.Select(s => s.Name), Is.EqualTo(Names));
            Assert.That(market.Stocks.Select(s => s.Sector), Is.EqualTo(new[]
            {
                StockSector.It, StockSector.It, StockSector.Chip, StockSector.Chip, StockSector.Food,
                StockSector.Food, StockSector.Finance, StockSector.Finance, StockSector.Build, StockSector.Build,
            }));
            for (int i = 0; i < 10; i++)
            {
                Assert.That(market.Price(i), Is.EqualTo(10_000));
                Assert.That(market.Shares(i), Is.EqualTo(0));
            }

            Assert.That(market.Month, Is.EqualTo(0));
            Assert.That(market.Value, Is.EqualTo(0));
        }

        [Test]
        public void PlanFixedSeed()
        {
            var market = new StockMarket();
            var random = Draws();

            market.PlanYear(random);

            Assert.That(random.Remaining, Is.EqualTo(0));
            Assert.That(market.CrashYear, Is.False);
            Assert.That(market.RumorStock, Is.EqualTo(0));
            Assert.That(market.RumorUp, Is.True);
            Assert.That(market.RumorDay, Is.EqualTo(182));
            Assert.That(market.Target(0), Is.EqualTo(13_000));
            Assert.That(market.Target(1), Is.EqualTo(10_500));
            Assert.That(market.Hint.Sector, Is.EqualTo(StockSector.It));
            Assert.That(market.Hint.Up, Is.True);
            CloseMonths(market, 6);
            Assert.That(market.Price(1), Is.EqualTo(10_250));
        }

        [Test]
        public void NewsMovesSector()
        {
            var market = new StockMarket();

            market.PlanYear(Draws(news: 1.0 - 1e-9, company: 0.0, rumorStock: 0.99));

            // 기업 -30% + 뉴스 +10% = -20%. 소문(기업 9) 말고는 모두 8,000원이에요.
            Assert.That(market.Target(2), Is.EqualTo(8_000));
            Assert.That(market.RumorStock, Is.EqualTo(9));
            Assert.That(market.Target(9), Is.EqualTo(13_000));
        }

        [Test]
        public void RumorDown()
        {
            var down = new StockMarket();
            var up = new StockMarket();

            down.PlanYear(Draws(rumorResult: 0.79));
            up.PlanYear(Draws(rumorResult: 0.8));

            Assert.That(down.RumorUp, Is.False);
            Assert.That(down.Target(0), Is.EqualTo(7_000));
            Assert.That(up.RumorUp, Is.True);
            Assert.That(up.Target(0), Is.EqualTo(13_000));
        }

        [Test]
        public void HintMatchesNews()
        {
            var right = new StockMarket();
            var wrong = new StockMarket();

            right.PlanYear(Draws(news: 0.9, hintSector: 0.5, hintCorrect: 0.59));
            wrong.PlanYear(Draws(news: 0.9, hintSector: 0.5, hintCorrect: 0.6));

            Assert.That(right.Hint.Sector, Is.EqualTo(StockSector.Food));
            Assert.That(right.Hint.Up, Is.True);
            Assert.That(wrong.Hint.Up, Is.False);
        }

        [Test]
        public void CrashDropsAtFirstMonth()
        {
            var market = new StockMarket();

            market.PlanYear(Draws(crash: 0.1));

            Assert.That(market.CrashYear, Is.True);
            Assert.That(market.RumorStock, Is.EqualTo(-1));
            Assert.That(market.RumorDay, Is.EqualTo(-1));
            for (int i = 0; i < 10; i++)
            {
                Assert.That(market.Target(i), Is.EqualTo(6_500));
                Assert.That(market.Price(i), Is.EqualTo(10_000));
            }

            CloseMonths(market, 1);
            for (int i = 0; i < 10; i++)
            {
                Assert.That(market.Price(i), Is.EqualTo(6_500));
            }
        }

        [Test]
        public void CrashRecovery()
        {
            var market = new StockMarket();
            market.PlanYear(Draws(crash: 0.1));
            market.SettleYear(-1, 50);

            long first = market.StartPrice(1);
            market.PlanYear(Draws());
            Assert.That(market.Target(1), Is.EqualTo(System.Math.Round(first * 1.25)));
            market.SettleYear(-1, 50);

            long second = market.StartPrice(1);
            market.PlanYear(Draws());
            Assert.That(market.Target(1), Is.EqualTo(System.Math.Round(second * 1.25)));
            market.SettleYear(-1, 50);

            long third = market.StartPrice(1);
            market.PlanYear(Draws());
            Assert.That(market.Target(1), Is.EqualTo(System.Math.Round(third * 1.05)));
        }

        [Test]
        public void CrashInRecoveryRestarts()
        {
            var market = new StockMarket();
            market.PlanYear(Draws(crash: 0.1));
            market.SettleYear(-1, 50);
            market.PlanYear(Draws());
            market.SettleYear(-1, 50);

            market.PlanYear(Draws(crash: 0.1));
            Assert.That(market.Target(1), Is.EqualTo(System.Math.Round(market.StartPrice(1) * 0.65)));
            market.SettleYear(-1, 50);

            long start = market.StartPrice(1);
            market.PlanYear(Draws());
            Assert.That(market.Target(1), Is.EqualTo(System.Math.Round(start * 1.25)));
        }

        [Test]
        public void CrashFrequency()
        {
            var market = new StockMarket();
            var random = new SystemRandom(7);
            int crashes = 0;

            for (int i = 0; i < 7000; i++)
            {
                market.PlanYear(random);
                crashes += market.CrashYear ? 1 : 0;
            }

            Assert.That(crashes, Is.InRange(900, 1100));
        }

        // 연구원은 회사 이름에 일터 말이 붙어요 ("큰별그룹 연구소"). 그래도 내 회사예요 (게시판 13, 결정 242).
        [Test]
        public void WorkplaceSuffixStillCountsAsEmployer()
        {
            var market = new StockMarket();
            string lab = "큰별그룹" + CareerTable.Of(Career.Researcher).Workplace;

            Assert.That(market.EmployerIndex(lab), Is.EqualTo(market.EmployerIndex("큰별그룹")));
            Assert.That(market.EmployerIndex("큰별그룹랩"), Is.EqualTo(-1));
        }

        [Test]
        public void EmployerMove()
        {
            int index = new StockMarket().EmployerIndex("큰별그룹");
            Assert.That(index, Is.EqualTo(2));

            Assert.That(SettledStart(index, 70), Is.EqualTo(10_800));
            Assert.That(SettledStart(index, 39), Is.EqualTo(10_200));
            Assert.That(SettledStart(index, 40), Is.EqualTo(10_500));
            Assert.That(SettledStart(index, 50), Is.EqualTo(10_500));
            Assert.That(new StockMarket().EmployerIndex("다솜테크"), Is.EqualTo(-1));
        }

        private static long SettledStart(int index, int performance)
        {
            var market = new StockMarket();
            market.PlanYear(Draws());
            Assert.That(market.Target(index), Is.EqualTo(10_500));
            market.SettleYear(index, performance);
            return market.StartPrice(index);
        }

        [Test]
        public void BuySellGain()
        {
            var market = new StockMarket();

            Assert.That(market.Buy(0, 1_000_000), Is.EqualTo(1_000_000));
            Assert.That(market.Shares(0), Is.EqualTo(100));
            market.PlanYear(Draws());
            CloseMonths(market, 12);
            Assert.That(market.Price(0), Is.EqualTo(13_000));
            Assert.That(market.Month, Is.EqualTo(12));

            Assert.That(market.Sell(0, 50), Is.EqualTo(650_000));

            Assert.That(market.Shares(0), Is.EqualTo(50));
            Assert.That(market.RealizedGain, Is.EqualTo(150_000));
            Assert.That(market.UnrealizedGain, Is.EqualTo(150_000));
            Assert.That(market.Value, Is.EqualTo(650_000));
        }

        [Test]
        public void SellAllAndClamp()
        {
            var market = new StockMarket();
            market.Buy(0, 100_000);
            market.Buy(5, 250_000);

            Assert.That(market.Sell(0, 99), Is.EqualTo(100_000));
            Assert.That(market.Sell(0, 1), Is.EqualTo(0));
            Assert.That(market.SellAll(), Is.EqualTo(250_000));
            Assert.That(market.Value, Is.EqualTo(0));
            Assert.That(market.UnrealizedGain, Is.EqualTo(0));
            Assert.That(market.RealizedGain, Is.EqualTo(0));
        }

        [Test]
        public void BuyTooSmall()
        {
            var market = new StockMarket();

            Assert.That(market.Buy(0, 9_999), Is.EqualTo(0));
            Assert.That(market.Shares(0), Is.EqualTo(0));
            Assert.That(market.Value, Is.EqualTo(0));
        }

        [Test]
        public void MinPrice()
        {
            var market = new StockMarket();
            for (int year = 0; year < 15; year++)
            {
                market.PlanYear(Draws(crash: 0.0));
                market.SettleYear(-1, 50);
            }

            market.PlanYear(Draws(crash: 0.0));

            Assert.That(market.StartPrice(0), Is.EqualTo(100));
            Assert.That(market.Target(0), Is.EqualTo(100));
            CloseMonths(market, 1);
            Assert.That(market.Price(0), Is.EqualTo(100));
        }

        // 달말 가격은 직선 위에 -10%~+10% 흔들림이 얹혀요 (결정 423). 0.0은 -10%, 1.0에 가까우면 +10%, 0.5는 흔들림 없음이에요.
        [Test]
        public void MonthCloseWobblesTheLine()
        {
            var market = new StockMarket();
            market.PlanYear(Draws());
            var wobble = new FakeRandom(0.0, 1.0 - 1e-9, 0.5, 0.5, 0.5, 0.5, 0.5, 0.5, 0.5, 0.5);

            market.CloseMonth(wobble);

            Assert.That(wobble.Remaining, Is.EqualTo(0), "기업마다 한 번씩 10번 뽑아요");
            Assert.That(market.Month, Is.EqualTo(1));
            Assert.That(market.Price(0), Is.EqualTo(9_225), "직선 10,250 -10%");
            Assert.That(market.Price(1), Is.EqualTo(11_045), "직선 10,041 +10%");
            Assert.That(market.Price(2), Is.EqualTo(10_041), "흔들림 없음");
        }

        [Test]
        public void WobbleStaysWithinTenPercentOfTheLine()
        {
            var market = new StockMarket();
            var random = new SystemRandom(11);
            market.PlanYear(Draws());

            for (int month = 1; month < 12; month++)
            {
                market.CloseMonth(random);
                for (int i = 0; i < 10; i++)
                {
                    double line = market.StartPrice(i) + (market.Target(i) - market.StartPrice(i)) * month / 12;
                    Assert.That(market.Price(i), Is.InRange(System.Math.Max(100, line * 0.9 - 1), line * 1.1 + 1),
                        $"{month}월 {i}번");
                }
            }
        }

        [Test]
        public void YearEndMonthIsExactlyTheTarget()
        {
            var market = new StockMarket();
            var random = new FakeRandom(Enumerable.Repeat(0.9, 110).ToArray());
            market.PlanYear(Draws());

            for (int month = 0; month < 12; month++)
            {
                market.CloseMonth(random);
            }

            Assert.That(random.Remaining, Is.EqualTo(0), "12번째 달말은 뽑지 않아요 (11 x 10)");
            for (int i = 0; i < 10; i++)
            {
                Assert.That(market.Price(i), Is.EqualTo(market.Target(i)));
            }

            market.CloseMonth(new FakeRandom(0.0));
            Assert.That(market.Month, Is.EqualTo(12), "12달 뒤에는 더 안 가요");
            Assert.That(market.Price(0), Is.EqualTo(market.Target(0)));
        }

        [Test]
        public void SameSeedGivesSamePrices()
        {
            StockMarket first = Played(5);
            StockMarket second = Played(5);
            StockMarket other = Played(6);

            for (int month = 0; month <= 12; month++)
            {
                Assert.That(first.PriceAt(3, month), Is.EqualTo(second.PriceAt(3, month)));
            }

            Assert.That(Enumerable.Range(0, 13).Select(m => first.PriceAt(3, m)),
                Is.Not.EqualTo(Enumerable.Range(0, 13).Select(m => other.PriceAt(3, m))));
        }

        private static StockMarket Played(int seed)
        {
            var market = new StockMarket();
            var random = new SystemRandom(seed);
            market.PlanYear(random);
            for (int month = 0; month < 12; month++)
            {
                market.CloseMonth(random);
            }

            return market;
        }

        [Test]
        public void GraphKeepsEachClosedMonthEndPrice()
        {
            var market = new StockMarket();
            market.PlanYear(Draws());
            CloseMonths(market, 1, new FakeRandom(Enumerable.Repeat(0.0, 10).ToArray()));
            long first = market.Price(1);
            CloseMonths(market, 1, new FakeRandom(Enumerable.Repeat(0.9, 10).ToArray()));

            Assert.That(market.PriceAt(1, 0), Is.EqualTo(10_000));
            Assert.That(market.PriceAt(1, 1), Is.EqualTo(first), "지난 달말 가격은 그대로예요");
            Assert.That(market.Price(1), Is.EqualTo(market.PriceAt(1, 2)));
            Assert.That(market.Price(1), Is.Not.EqualTo(first));
            Assert.That(market.PriceAt(1, 9), Is.EqualTo(market.Price(1)), "아직 안 닫은 달은 지금 가격이에요");
        }

        [Test]
        public void CrashStillShowsAtFirstMonthEndWithWobbleOnTop()
        {
            var calm = new StockMarket();
            var low = new StockMarket();
            calm.PlanYear(Draws(crash: 0.1));
            low.PlanYear(Draws(crash: 0.1));

            CloseMonths(calm, 1);
            CloseMonths(low, 1, new FakeRandom(Enumerable.Repeat(0.0, 10).ToArray()));

            Assert.That(calm.Price(0), Is.EqualTo(6_500));
            Assert.That(low.Price(0), Is.EqualTo(5_850), "내려앉은 가격 6,500의 -10%");
        }

        [Test]
        public void WobbleNeverGoesBelowMinPrice()
        {
            var market = new StockMarket();
            for (int year = 0; year < 15; year++)
            {
                market.PlanYear(Draws(crash: 0.0));
                market.SettleYear(-1, 50);
            }

            market.PlanYear(Draws(crash: 0.0));
            CloseMonths(market, 1, new FakeRandom(Enumerable.Repeat(0.0, 10).ToArray()));

            Assert.That(market.Price(0), Is.EqualTo(100));
        }

        [Test]
        public void SellingHugeHoldingDoesNotOverflowTheCost()
        {
            var market = new StockMarket();
            for (int year = 0; year < 15; year++)
            {
                market.PlanYear(Draws(crash: 0.0));
                market.SettleYear(-1, 50);
            }

            Assert.That(market.Price(0), Is.EqualTo(100));
            Assert.That(market.Buy(0, 99_900_000_000L), Is.EqualTo(99_900_000_000L));
            Assert.That(market.Shares(0), Is.EqualTo(999_000_000));

            long received = market.Sell(0, 499_500_000);

            Assert.That(received, Is.EqualTo(49_950_000_000L));
            Assert.That(market.RealizedGain, Is.EqualTo(0), "산 값도 절반만 덜어요");
            Assert.That(market.UnrealizedGain, Is.EqualTo(0));
            Assert.That(market.Shares(0), Is.EqualTo(499_500_000));
        }

        [Test]
        public void YearPercent()
        {
            var market = new StockMarket();
            market.Buy(1, 1_000_000);
            market.PlanYear(Draws());

            Assert.That(market.PreviewYear(-1, 50), Is.EqualTo(0.05).Within(1e-9));
            Assert.That(market.StartPrice(1), Is.EqualTo(10_000));
            Assert.That(market.Month, Is.EqualTo(0));
            Assert.That(market.SettleYear(-1, 50), Is.EqualTo(0.05).Within(1e-9));
            Assert.That(market.StartPrice(1), Is.EqualTo(10_500));
            Assert.That(market.Target(1), Is.EqualTo(10_500));
            Assert.That(market.Month, Is.EqualTo(0));
            Assert.That(market.Shares(1), Is.EqualTo(100));
        }

        [Test]
        public void YearPercentNoHolding()
        {
            var market = new StockMarket();
            market.PlanYear(Draws());

            Assert.That(market.SettleYear(-1, 50), Is.EqualTo(0.0));
        }
    }
}
