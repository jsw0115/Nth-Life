using NUnit.Framework;
using NthLife.Core;
using NthLife.Life;

namespace NthLife.Tests
{
    /// <summary>
    /// 주택·전세 대출과 집값이에요 (구현계획_주거 Task 7, H13·H14, 결정 460~462, 인생 초안 4-2·5·8장). 값은 모두 초안이에요.
    /// </summary>
    public sealed class HomeLoanTests
    {
        private const long Principal = 350_000_000L;

        [Test]
        public void MonthlyPaymentTable()
        {
            long[] expected = { 1_670_954, 1_773_399, 1_878_876, 2_098_427, 2_568_176 };
            for (int grade = 1; grade <= 5; grade++)
            {
                Assert.AreEqual(expected[grade - 1], HomeLoan.Mortgage(Principal, grade).Monthly, "등급 " + grade);
            }
        }

        [Test]
        public void FirstMonthSplit()
        {
            var loan = HomeLoan.Mortgage(Principal, 3);

            Assert.AreEqual(1_878_876, loan.Due);
            loan.Pay();

            Assert.AreEqual(349_579_457, loan.Balance);
            Assert.AreEqual(359, loan.MonthsLeft);
        }

        [Test]
        public void PaysOffIn360()
        {
            var loan = HomeLoan.Mortgage(Principal, 3);
            for (int i = 0; i < 359; i++)
            {
                loan.Pay();
            }

            Assert.AreEqual(1, loan.MonthsLeft);
            Assert.LessOrEqual(loan.Due, loan.Monthly);
            loan.Pay();
            Assert.AreEqual(0, loan.Balance);
            Assert.AreEqual(0, loan.MonthsLeft);
            Assert.AreEqual(0, loan.Due);
        }

        [Test]
        public void MissAddsInterestOnly()
        {
            var loan = HomeLoan.Mortgage(Principal, 3);

            loan.Miss();

            Assert.AreEqual(351_458_333, loan.Balance);
            Assert.AreEqual(360, loan.MonthsLeft);
            for (int i = 0; i < 360; i++)
            {
                Assert.Greater(loan.Balance, 0, "달 " + (i + 2));
                loan.Pay();
            }

            Assert.AreEqual(0, loan.Balance);
        }

        [Test]
        public void JeonseInterestOnly()
        {
            var loan = HomeLoan.Jeonse(140_000_000L, 3);

            Assert.IsTrue(loan.InterestOnly);
            Assert.AreEqual(583_333, loan.Due);
            loan.Pay();
            Assert.AreEqual(140_000_000L, loan.Balance);
        }

        [Test]
        public void PayOffCapsAtBalance()
        {
            var loan = HomeLoan.Jeonse(140_000_000L, 3);

            Assert.AreEqual(40_000_000L, loan.PayOff(40_000_000L));
            Assert.AreEqual(100_000_000L, loan.Balance);
            Assert.AreEqual(100_000_000L, loan.PayOff(500_000_000L));
            Assert.AreEqual(0, loan.Balance);
            Assert.AreEqual(0, loan.Due);
        }

        [Test]
        public void TriangleChange()
        {
            Assert.AreEqual(-0.05, HouseMarket.Change(0), 1e-9);
            Assert.AreEqual(0.08, HouseMarket.Change(1), 1e-9);
            Assert.AreEqual(0.03, HouseMarket.Change(8.0 / 13), 1e-9);

            var random = new SystemRandom(5);
            double sum = 0;
            for (int i = 0; i < 100_000; i++)
            {
                double c = HouseMarket.Change(random.NextDouble());
                Assert.GreaterOrEqual(c, -0.05);
                Assert.LessOrEqual(c, 0.08);
                sum += c;
            }

            Assert.That(sum / 100_000, Is.InRange(0.019, 0.021));
        }

        [Test]
        public void RollPrice()
        {
            var market = new HouseMarket();

            double change = market.Roll(new FakeRandom(8.0 / 13));

            Assert.AreEqual(0.03, change, 1e-9);
            Assert.AreEqual(515_000_000L, market.Price);
        }

        [Test]
        public void SaleTax()
        {
            Assert.AreEqual(20_000_000L, HouseMarket.SaleTax(600_000_000L, 500_000_000L));
            Assert.AreEqual(0, HouseMarket.SaleTax(450_000_000L, 500_000_000L));
        }
    }
}
