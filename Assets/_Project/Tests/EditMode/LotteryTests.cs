using NUnit.Framework;
using NthLife.Core;
using NthLife.Life;

namespace NthLife.Tests
{
    /// <summary>행운 복권 한도와 추첨이에요 (결정 140·153, 인생 초안 5-2).</summary>
    public sealed class LotteryTests
    {
        [Test]
        public void LimitAndAge()
        {
            var box = new LotteryBox();
            Assert.IsFalse(box.CanBuy(19, 1_000_000));
            Assert.IsFalse(box.CanBuy(20, 9999));
            Assert.IsTrue(box.CanBuy(20, 10000));
            for (int i = 0; i < FinanceRules.TicketsPerMonth; i++)
            {
                box.Buy();
            }

            Assert.IsFalse(box.CanBuy(20, 1_000_000));
            Assert.Throws<System.InvalidOperationException>(() => box.Buy());
            box.Draw(new FakeRandom(0.9, 0.9, 0.9, 0.9, 0.9));
            Assert.IsTrue(box.CanBuy(20, 1_000_000));
            Assert.AreEqual(0, box.BoughtThisMonth);
            Assert.AreEqual(5, box.BoughtTotal);
        }

        [Test]
        public void RankBoundaries()
        {
            Assert.AreEqual(1, LotteryBox.Rank(0.0));
            Assert.AreEqual(1, LotteryBox.Rank(0.00000099));
            Assert.AreEqual(2, LotteryBox.Rank(0.0000205));
            Assert.AreEqual(3, LotteryBox.Rank(0.0000215));
            Assert.AreEqual(3, LotteryBox.Rank(0.00202));
            Assert.AreEqual(4, LotteryBox.Rank(0.00203));
            Assert.AreEqual(4, LotteryBox.Rank(0.10202));
            Assert.AreEqual(0, LotteryBox.Rank(0.10203));
        }

        [Test]
        public void DrawSums()
        {
            var box = new LotteryBox();
            box.Buy();
            box.Buy();
            box.Buy();
            var result = box.Draw(new FakeRandom(0.05, 0.9, 0.001));
            Assert.AreEqual(3, result.Tickets);
            Assert.AreEqual(1, result.RankCounts[4]);
            Assert.AreEqual(1, result.RankCounts[3]);
            Assert.AreEqual(1, result.RankCounts[0]);
            Assert.AreEqual(3, result.BestRank);
            Assert.AreEqual(510000L, result.Prize);
            Assert.AreEqual(510000L, box.TotalWon);
        }

        [Test]
        public void RankExactEdgeBelongsToNextRank()
        {
            Assert.AreEqual(2, LotteryBox.Rank(FinanceRules.RankOdds[0]));
            Assert.AreEqual(0, LotteryBox.Rank(0.999));
        }

        [Test]
        public void DrawSameRankSumsAndTotalAccumulates()
        {
            var box = new LotteryBox();
            box.Buy();
            box.Buy();
            var first = box.Draw(new FakeRandom(0.05, 0.05));
            Assert.AreEqual(2, first.RankCounts[4]);
            Assert.AreEqual(20000L, first.Prize);
            Assert.AreEqual(4, first.BestRank);
            box.Buy();
            box.Draw(new FakeRandom(0.05));
            Assert.AreEqual(30000L, box.TotalWon);
            Assert.AreEqual(3, box.BoughtTotal);
        }

        [Test]
        public void DrawNothing()
        {
            var random = new FakeRandom(0.05, 0.9);
            Assert.IsNull(new LotteryBox().Draw(random));
            Assert.AreEqual(2, random.Remaining);
        }

        [Test]
        public void Distribution()
        {
            var random = new SystemRandom(11);
            var counts = new int[5];
            for (int i = 0; i < 200_000; i++)
            {
                counts[LotteryBox.Rank(random.NextDouble())]++;
            }

            Assert.That(counts[4], Is.InRange(19_400, 20_600));
            Assert.That(counts[3], Is.InRange(320, 480));
            Assert.That(counts[1], Is.InRange(0, 3));
        }
    }
}
