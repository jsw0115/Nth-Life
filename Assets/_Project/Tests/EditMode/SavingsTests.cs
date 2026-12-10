using System;
using NUnit.Framework;
using NthLife.Life;

namespace NthLife.Tests
{
    /// <summary>
    /// 예금과 청년미래적금 계산이에요: 예금 3.0%(월말 잔액 × 3% ÷ 12를 쌓아 연말에 지급, 결정 371), 적금은 19~34세·
    /// 월 최대 50만원·36달·기여금 6%·해지하면 기여금 없음 (인생 초안 5장·5-1, 결정 141·354).
    /// </summary>
    public sealed class SavingsTests
    {
        [Test]
        public void InterestMonthly()
        {
            var account = new SavingsAccount();
            account.Put(1_200_000);
            for (int i = 0; i < 12; i++)
            {
                account.CloseMonth();
            }

            Assert.That(account.Accrued, Is.EqualTo(36_000));
            Assert.That(account.PayInterest(), Is.EqualTo(36_000));
            Assert.That(account.Balance, Is.EqualTo(1_236_000));
            Assert.That(account.Accrued, Is.EqualTo(0));
        }

        [Test]
        public void InterestLateDeposit()
        {
            var account = new SavingsAccount();
            for (int i = 0; i < 11; i++)
            {
                account.CloseMonth();
            }

            account.Put(1_200_000);
            account.CloseMonth();

            Assert.That(account.Accrued, Is.EqualTo(3_000));
        }

        [Test]
        public void InterestFloors()
        {
            var account = new SavingsAccount();
            account.Put(1_000);
            account.CloseMonth();

            Assert.That(account.Accrued, Is.EqualTo(2));
        }

        [Test]
        public void TakeRules()
        {
            var account = new SavingsAccount();
            account.Put(10_000);

            Assert.Throws<ArgumentOutOfRangeException>(() => account.Take(10_001));
            Assert.Throws<ArgumentOutOfRangeException>(() => account.Take(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => account.Put(0));
            account.Take(4_000);
            Assert.That(account.Balance, Is.EqualTo(6_000));
        }

        [TestCase(18, false, false)]
        [TestCase(19, false, true)]
        [TestCase(34, false, true)]
        [TestCase(35, false, false)]
        [TestCase(25, true, false)]
        public void JoinAgeBoundary(int age, bool used, bool expected)
        {
            Assert.That(YouthSaving.CanJoin(age, used), Is.EqualTo(expected));
        }

        [Test]
        public void JoinOutsideAgeThrows()
        {
            var saving = new YouthSaving();

            Assert.Throws<InvalidOperationException>(() => saving.Join(35, 100_000));
            Assert.That(saving.Joined, Is.False);
        }

        [TestCase(150_000)]
        [TestCase(600_000)]
        [TestCase(0)]
        public void JoinAmountOutsideStepThrows(int monthly)
        {
            var saving = new YouthSaving();

            Assert.Throws<ArgumentException>(() => saving.Join(25, monthly));
        }

        [Test]
        public void JoinMaxAmount()
        {
            var saving = new YouthSaving();
            saving.Join(25, 500_000);

            Assert.That(saving.Joined, Is.True);
            Assert.That(saving.Monthly, Is.EqualTo(500_000));
        }

        [Test]
        public void Maturity()
        {
            var saving = new YouthSaving();
            saving.Join(25, 500_000);
            for (int i = 0; i < 35; i++)
            {
                Assert.That(saving.Pay(), Is.False);
            }

            Assert.That(saving.Pay(), Is.True);
            Assert.That(saving.Paid, Is.EqualTo(18_000_000));
            Assert.That(saving.Payout(), Is.EqualTo(19_080_000));
            Assert.That(saving.Joined, Is.False);
            Assert.That(saving.Used, Is.True);
        }

        [Test]
        public void CancelNoBonus()
        {
            var saving = new YouthSaving();
            saving.Join(25, 500_000);
            for (int i = 0; i < 10; i++)
            {
                saving.Pay();
            }

            Assert.That(saving.Cancel(), Is.EqualTo(5_000_000));
            Assert.That(saving.Joined, Is.False);
            Assert.That(YouthSaving.CanJoin(25, saving.Used), Is.False);
        }
    }
}
