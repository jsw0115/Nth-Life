using System;
using NUnit.Framework;
using NthLife.Life;

namespace NthLife.Tests
{
    /// <summary>
    /// 생활비 대출 장부예요: 5년 60달 원리금 균등, 마감 달에 빚이 남으면 Defaulted (결정 534, 구현계획_노후생활비 L6~L9).
    /// 값은 모두 초안이에요.
    /// </summary>
    public sealed class LivingLoanTests
    {
        private const long Amount = 10_000_000;
        private const int Grade = 3;

        private static LivingLoan Opened(long amount = Amount, int grade = Grade)
        {
            var loan = new LivingLoan();
            loan.Borrow(amount, grade);
            return loan;
        }

        private static long InterestOf(LivingLoan loan)
        {
            return (long)Math.Round(loan.Balance * (loan.Rate / 12), MidpointRounding.AwayFromZero);
        }

        private static void Pay(LivingLoan loan, int times)
        {
            for (int i = 0; i < times; i++)
            {
                loan.Pay();
            }
        }

        [Test]
        public void NewLedgerIsClosed()
        {
            var loan = new LivingLoan();
            Assert.That(loan.IsOpen, Is.False);
            Assert.That(loan.Balance, Is.EqualTo(0));
            Assert.That(loan.Due, Is.EqualTo(0));
            Assert.That(loan.Defaulted, Is.False);
        }

        [Test]
        public void FirstBorrowSetsRateAndDeadline()
        {
            LivingLoan loan = Opened();

            Assert.That(loan.IsOpen, Is.True);
            Assert.That(loan.Balance, Is.EqualTo(Amount));
            Assert.That(loan.Rate, Is.EqualTo(HousingRules.RateFor(Grade)));
            Assert.That(loan.DueMonths, Is.EqualTo(LivingLoan.Months));
            Assert.That(loan.DueMonths, Is.EqualTo(60));
            Assert.That(loan.Monthly, Is.EqualTo(HomeLoan.MonthlyPayment(Amount, loan.Rate, 60)));
        }

        [Test]
        public void SecondBorrowKeepsEarliestDeadline()
        {
            LivingLoan loan = Opened();
            Pay(loan, 30);
            long before = loan.Balance;
            double firstRate = loan.Rate;

            loan.Borrow(5_000_000, 1);

            Assert.That(loan.DueMonths, Is.EqualTo(30));
            Assert.That(loan.Balance, Is.EqualTo(before + 5_000_000));
            Assert.That(loan.Rate, Is.EqualTo(firstRate));
            Assert.That(loan.Monthly, Is.EqualTo(HomeLoan.MonthlyPayment(loan.Balance, firstRate, 30)));
        }

        [Test]
        public void PayShrinksBalanceAndMonths()
        {
            LivingLoan loan = Opened();
            long interest = InterestOf(loan);
            long due = loan.Due;

            loan.Pay();

            Assert.That(due, Is.EqualTo(loan.Monthly));
            Assert.That(loan.Balance, Is.EqualTo(Amount - (due - interest)));
            Assert.That(loan.DueMonths, Is.EqualTo(59));
        }

        [Test]
        public void MissAddsInterestAndCountsDown()
        {
            LivingLoan loan = Opened();
            long interest = InterestOf(loan);
            long monthly = loan.Monthly;

            loan.Miss();

            Assert.That(loan.Balance, Is.EqualTo(Amount + interest));
            Assert.That(loan.Monthly, Is.EqualTo(monthly));
            Assert.That(loan.DueMonths, Is.EqualTo(59));
            Assert.That(loan.Defaulted, Is.False);
        }

        [Test]
        public void DefaultAtDeadlineHappensOnce()
        {
            LivingLoan loan = Opened();
            for (int i = 0; i < 59; i++)
            {
                loan.Miss();
            }

            Assert.That(loan.Defaulted, Is.False);
            Assert.That(loan.DueMonths, Is.EqualTo(1));

            loan.Miss();

            Assert.That(loan.DueMonths, Is.EqualTo(0));
            Assert.That(loan.Defaulted, Is.True);
            Assert.That(loan.IsOpen, Is.True);
            Assert.That(loan.Balance, Is.GreaterThan(Amount));

            loan.Miss();
            Assert.That(loan.Defaulted, Is.True);
            Assert.That(loan.DueMonths, Is.EqualTo(0));
        }

        [Test]
        public void PayingEveryMonthClosesWithoutDefault()
        {
            LivingLoan loan = Opened();

            Pay(loan, 60);

            Assert.That(loan.Balance, Is.EqualTo(0));
            Assert.That(loan.IsOpen, Is.False);
            Assert.That(loan.Defaulted, Is.False);
            Assert.That(loan.DueMonths, Is.EqualTo(0));
        }

        [Test]
        public void LastMonthDueIsWholeBalance()
        {
            LivingLoan loan = Opened();
            Pay(loan, 59);

            Assert.That(loan.DueMonths, Is.EqualTo(1));
            Assert.That(loan.Due, Is.EqualTo(loan.Balance + InterestOf(loan)));
        }

        [Test]
        public void PayOffEarlyClosesLoan()
        {
            LivingLoan loan = Opened();
            Pay(loan, 10);

            long paid = loan.PayOff(loan.Balance + 1_000);

            Assert.That(paid, Is.GreaterThan(0));
            Assert.That(loan.Balance, Is.EqualTo(0));
            Assert.That(loan.IsOpen, Is.False);
            Assert.That(loan.Defaulted, Is.False);
        }

        [Test]
        public void PayOffPartKeepsLoanOpen()
        {
            LivingLoan loan = Opened();

            long paid = loan.PayOff(3_000_000);

            Assert.That(paid, Is.EqualTo(3_000_000));
            Assert.That(loan.Balance, Is.EqualTo(Amount - 3_000_000));
            Assert.That(loan.IsOpen, Is.True);
            Assert.That(loan.PayOff(-5), Is.EqualTo(0));
        }

        [Test]
        public void BorrowAfterClosedStartsFresh()
        {
            LivingLoan loan = Opened(grade: 5);
            loan.PayOff(Amount);
            Assert.That(loan.IsOpen, Is.False);

            loan.Borrow(2_000_000, 1);

            Assert.That(loan.IsOpen, Is.True);
            Assert.That(loan.Balance, Is.EqualTo(2_000_000));
            Assert.That(loan.Rate, Is.EqualTo(HousingRules.RateFor(1)));
            Assert.That(loan.DueMonths, Is.EqualTo(60));
            Assert.That(loan.Defaulted, Is.False);
        }

        [Test]
        public void BorrowRejectsBadGradeAndAmount()
        {
            var loan = new LivingLoan();

            Assert.Throws<ArgumentOutOfRangeException>(() => loan.Borrow(1_000_000, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => loan.Borrow(1_000_000, 6));
            Assert.Throws<ArgumentOutOfRangeException>(() => loan.Borrow(0, Grade));
            Assert.Throws<ArgumentOutOfRangeException>(() => loan.Borrow(-1, Grade));
            Assert.That(loan.IsOpen, Is.False);
        }

        [Test]
        public void RestoreKeepsValues()
        {
            LivingLoan loan = LivingLoan.Restore(7_000_000, 0.05, 40, 200_000, false);

            Assert.That(loan.Balance, Is.EqualTo(7_000_000));
            Assert.That(loan.Rate, Is.EqualTo(0.05));
            Assert.That(loan.DueMonths, Is.EqualTo(40));
            Assert.That(loan.Monthly, Is.EqualTo(200_000));
            Assert.That(loan.Defaulted, Is.False);
        }

        [Test]
        public void RestoreRejectsNegatives()
        {
            Assert.Throws<ArgumentException>(() => LivingLoan.Restore(-1, 0.05, 40, 200_000, false));
            Assert.Throws<ArgumentException>(() => LivingLoan.Restore(1, 0.05, -1, 200_000, false));
            Assert.Throws<ArgumentException>(() => LivingLoan.Restore(1, 0.05, 61, 200_000, false));
            Assert.Throws<ArgumentException>(() => LivingLoan.Restore(1, 0.05, 40, -1, false));
            Assert.Throws<ArgumentException>(() => LivingLoan.Restore(1, 1.5, 40, 200_000, false));
        }
    }
}
