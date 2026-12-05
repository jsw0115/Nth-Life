using System;
using NUnit.Framework;
using NthLife.Life;

namespace NthLife.Tests
{
    /// <summary>
    /// 학자금 상환 장부 (구현 계획 Task 3, R18). 상환을 부르는 곳은 직장 설계에서 만들어요.
    /// </summary>
    public sealed class LoanLedgerTests
    {
        private static LoanLedger Borrowed7M()
        {
            var ledger = new LoanLedger();
            ledger.Borrow(7000000);
            return ledger;
        }

        [Test]
        public void BorrowRaisesBalanceAndBorrowed()
        {
            LoanLedger ledger = Borrowed7M();
            Assert.That(ledger.Balance, Is.EqualTo(7000000));
            Assert.That(ledger.Borrowed, Is.EqualTo(7000000));
            Assert.That(ledger.Repaid, Is.EqualTo(0));
        }

        [Test]
        public void InterestIsAddedToBalanceOnly()
        {
            LoanLedger ledger = Borrowed7M();
            Assert.That(ledger.AddInterest(0.017), Is.EqualTo(119000));
            Assert.That(ledger.Balance, Is.EqualTo(7119000));
            Assert.That(ledger.Borrowed, Is.EqualTo(7000000));
        }

        [Test]
        public void InterestRoundsHalfToEven()
        {
            var ledger = new LoanLedger();
            ledger.Borrow(250);
            Assert.That(ledger.AddInterest(0.01), Is.EqualTo(2));
            Assert.That(ledger.Balance, Is.EqualTo(252));
        }

        [Test]
        public void RepayReturnsPaidAmount()
        {
            LoanLedger ledger = Borrowed7M();
            Assert.That(ledger.Repay(1000000), Is.EqualTo(1000000));
            Assert.That(ledger.Balance, Is.EqualTo(6000000));
            Assert.That(ledger.Repaid, Is.EqualTo(1000000));
            Assert.That(ledger.Borrowed, Is.EqualTo(7000000));
        }

        [Test]
        public void RepayMoreThanBalancePaysOnlyBalance()
        {
            LoanLedger ledger = Borrowed7M();
            Assert.That(ledger.Repay(9000000), Is.EqualTo(7000000));
            Assert.That(ledger.Balance, Is.EqualTo(0));
            Assert.That(ledger.Repaid, Is.EqualTo(7000000));
            Assert.That(ledger.Repay(100), Is.EqualTo(0));
        }

        [Test]
        public void NegativeArgumentsThrow()
        {
            LoanLedger ledger = Borrowed7M();
            Assert.Throws<ArgumentOutOfRangeException>(() => ledger.Repay(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => ledger.AddInterest(-0.01));
            Assert.That(ledger.Balance, Is.EqualTo(7000000));
        }
    }
}
