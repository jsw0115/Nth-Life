using System;
using NUnit.Framework;
using NthLife.Life;

namespace NthLife.Tests
{
    /// <summary>
    /// 신용 등급과 주거 상수예요: 등급 1~5, 시작 3, 12달 연속 제때 갚으면 +1, 못 갚으면 −1이에요
    /// (결정 455~464, 구현계획_주거 Task 1, 인생 초안 4-2·4-3). 값은 모두 초안이에요.
    /// </summary>
    public sealed class CreditGradeTests
    {
        [Test]
        public void StartsAtThree()
        {
            var credit = new CreditGrade();

            Assert.AreEqual(3, credit.Grade);
            Assert.AreEqual(0, credit.Streak);
        }

        [Test]
        public void GradeClamps()
        {
            var credit = new CreditGrade();

            Assert.AreEqual(CreditChange.Down, credit.Missed());
            Assert.AreEqual(4, credit.Grade);
            Assert.AreEqual(CreditChange.Down, credit.Missed());
            Assert.AreEqual(5, credit.Grade);
            Assert.AreEqual(CreditChange.None, credit.Missed());
            Assert.AreEqual(5, credit.Grade);

            var best = new CreditGrade();
            Assert.AreEqual(CreditChange.Up, best.StudentLoanCleared());
            Assert.AreEqual(CreditChange.Up, best.StudentLoanCleared());
            Assert.AreEqual(1, best.Grade);
            Assert.AreEqual(CreditChange.None, best.StudentLoanCleared());
            Assert.AreEqual(1, best.Grade);
        }

        [Test]
        public void TwelveOnTimeRaises()
        {
            var credit = new CreditGrade();

            for (int i = 0; i < 11; i++)
            {
                Assert.AreEqual(CreditChange.None, credit.PaidOnTime());
            }

            Assert.AreEqual(3, credit.Grade);
            Assert.AreEqual(11, credit.Streak);
            Assert.AreEqual(CreditChange.Up, credit.PaidOnTime());
            Assert.AreEqual(2, credit.Grade);
            Assert.AreEqual(0, credit.Streak);
        }

        [Test]
        public void MissResetsStreak()
        {
            var credit = new CreditGrade();
            for (int i = 0; i < 5; i++)
            {
                credit.PaidOnTime();
            }

            Assert.AreEqual(CreditChange.Down, credit.Missed());

            Assert.AreEqual(4, credit.Grade);
            Assert.AreEqual(0, credit.Streak);
        }

        [Test]
        public void StudentLoanShortKeepsStreak()
        {
            var credit = new CreditGrade();
            for (int i = 0; i < 5; i++)
            {
                credit.PaidOnTime();
            }

            Assert.AreEqual(CreditChange.Down, credit.StudentLoanShort());

            Assert.AreEqual(4, credit.Grade);
            Assert.AreEqual(5, credit.Streak);
        }

        [Test]
        public void RateTable()
        {
            double[] expected = { 0.04, 0.045, 0.05, 0.06, 0.08 };
            for (int grade = 1; grade <= 5; grade++)
            {
                Assert.That(HousingRules.RateFor(grade), Is.EqualTo(expected[grade - 1]).Within(1e-9));
            }

            Assert.Throws<ArgumentOutOfRangeException>(() => HousingRules.RateFor(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => HousingRules.RateFor(6));
        }

        [Test]
        public void StageTables()
        {
            Assert.AreEqual(5, HousingRules.MonthlyCost.Length);
            Assert.AreEqual(5, HousingRules.Deposit.Length);
            Assert.AreEqual(5, HousingRules.RestBonusPercent.Length);
            Assert.AreEqual(200_000_000L, HousingRules.Deposit[(int)HomeStage.Jeonse]);
        }
    }
}
