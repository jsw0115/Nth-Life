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

        private static void CloseMonths(StockMarket market, int count)
        {
            for (int i = 0; i < count; i++)
            {
                market.CloseMonth();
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

            market.CloseMonth();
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
