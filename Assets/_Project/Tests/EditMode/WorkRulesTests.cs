using System;
using NUnit.Framework;
using NthLife.Core;
using NthLife.DataModels;
using NthLife.Gauges;
using NthLife.Life;

namespace NthLife.Tests
{
    /// <summary>직장 계산 규칙 (직장 뼈대 구현 계획 Task 3, 인생 초안 3-1~3-3, 결정 257).</summary>
    public sealed class WorkRulesTests
    {
        [Test]
        public void RankNames()
        {
            Assert.AreEqual("과장", WorkRules.RankName(Career.Office, 3));
            Assert.AreEqual("CTO", WorkRules.RankName(Career.Developer, 5));
            Assert.AreEqual("사원", WorkRules.RankName(Career.Office, 1));
            Assert.AreEqual("신입", WorkRules.RankName(Career.Developer, 1));
        }

        [Test]
        public void PayByLevel()
        {
            Assert.AreEqual(3689895, WorkRules.MonthlyPay(2951916, Career.Office, 2));
            Assert.AreEqual(6000000, WorkRules.MonthlyPay(2000000, Career.Developer, 5));
            Assert.AreEqual(4800000, WorkRules.MonthlyPay(2000000, Career.Office, 5));
        }

        [Test]
        public void ExamDifficulty()
        {
            Assert.AreEqual("easy", WorkRules.ExamDifficulty(2));
            Assert.AreEqual("easy", WorkRules.ExamDifficulty(3));
            Assert.AreEqual("normal", WorkRules.ExamDifficulty(4));
            Assert.AreEqual("hard", WorkRules.ExamDifficulty(5));
            Assert.AreEqual("hard", WorkRules.ExamDifficulty(6));
        }

        [Test]
        public void MinYearsByLevel()
        {
            Assert.AreEqual(6, WorkRules.MinYears(1, 6));
            Assert.AreEqual(4, WorkRules.MinYears(2, 4));
            Assert.AreEqual(6, WorkRules.MinYears(3, 4));
            Assert.AreEqual(6, WorkRules.MinYears(4, 4));
        }

        [Test]
        public void NoPromotionAtTopLevel()
        {
            Assert.AreEqual(int.MaxValue, WorkRules.MinYears(5, 4));
        }

        [Test]
        public void LivingCostIs70Percent()
        {
            Assert.AreEqual(1565410, WorkRules.LivingCost(2236300));
            Assert.AreEqual(670890, WorkRules.NetPay(2236300));
        }

        [Test]
        public void BonusFormula()
        {
            Assert.AreEqual(0, WorkRules.Bonus(2000000, 59));
            Assert.AreEqual(0, WorkRules.Bonus(2000000, 60));
            Assert.AreEqual(600000, WorkRules.Bonus(2000000, 72));
            Assert.AreEqual(2000000, WorkRules.Bonus(2000000, 100));
        }

        [Test]
        public void PromotionLine()
        {
            Assert.IsTrue(WorkRules.Passes(WorkRules.PromotionScore(84, 50, 50, 84)));
            Assert.IsFalse(WorkRules.Passes(WorkRules.PromotionScore(83, 50, 50, 83)));
        }

        [Test]
        public void LearningByGrade()
        {
            Assert.AreEqual(3, WorkRules.Learning("S"));
            Assert.AreEqual(3, WorkRules.Learning("A"));
            Assert.AreEqual(2, WorkRules.Learning("B"));
            Assert.AreEqual(2, WorkRules.Learning("C"));
            Assert.AreEqual(1, WorkRules.Learning("D"));
            Assert.AreEqual(1, WorkRules.Learning("E"));
        }

        [Test]
        public void SeveranceAndRepay()
        {
            Assert.AreEqual(24000000, WorkRules.Severance(3000000, 8));
            Assert.AreEqual(2400000, WorkRules.RepayAmount(2000000, 10));
        }

        [Test]
        public void WorkLifeConstants()
        {
            Assert.AreEqual(50, WorkRules.StartReputation);
            Assert.AreEqual(50, WorkRules.StartBossFavor);
            Assert.AreEqual(4, WorkRules.ForcedPerYear);
            Assert.AreEqual(2, WorkRules.ForcedAfterKaltoe);
            Assert.AreEqual(2, WorkRules.DeadlinePerYear);
            Assert.AreEqual(2, WorkRules.OutagePerYear);
            Assert.AreEqual(30000, WorkRules.TaxiFare);
            Assert.AreEqual(500000, WorkRules.DeadlineReward);
            Assert.AreEqual(20, WorkRules.RushGoal);
            Assert.AreEqual(10f, WorkRules.RushSeconds);
            Assert.AreEqual(10, WorkRules.PointMental);
            Assert.AreEqual(3, WorkRules.HobbyCost);
            Assert.AreEqual(3, WorkRules.KaltoeLevel);
            Assert.AreEqual(10, WorkRules.KaltoeEarned);
        }

        [Test]
        public void KaltoeReadyNeedsLevelAndPoints()
        {
            Assert.IsFalse(WorkRules.KaltoeReady(2, 10));
            Assert.IsFalse(WorkRules.KaltoeReady(3, 9));
            Assert.IsTrue(WorkRules.KaltoeReady(3, 10));
            Assert.IsTrue(WorkRules.KaltoeReady(5, 30));
        }

        [Test]
        public void ForcedCountDropsAfterKaltoe()
        {
            Assert.AreEqual(4, WorkRules.ForcedCount(false));
            Assert.AreEqual(2, WorkRules.ForcedCount(true));
        }

        [Test]
        public void SnackEffects()
        {
            Assert.That(SnackDelta(LateSnack.None), Is.EqualTo(new[] { 0, 0, 0 }));
            Assert.That(SnackDelta(LateSnack.Chicken), Is.EqualTo(new[] { 0, 5, 0 }));
            Assert.That(SnackDelta(LateSnack.Pizza), Is.EqualTo(new[] { 5, 0, 0 }));
            Assert.That(SnackDelta(LateSnack.CupRamen), Is.EqualTo(new[] { 2, 2, -2 }));
        }

        // 체력·멘탈·건강을 50으로 맞추고 야식을 먹었을 때 바뀐 양이에요.
        private static int[] SnackDelta(LateSnack snack)
        {
            var school = new SchoolLifeSession(
                TestData.Choices(), TestData.Schools(), TestData.Rules(), new FakeRandom());
            school.Start(4, "male", TestData.GeneralHigh);
            foreach (GaugeType type in GaugeTypes.Survival)
            {
                school.Gauges.Set(type, 50);
            }

            WorkRules.ApplySnack(school, snack);
            return new[]
            {
                school.Gauges.Get(GaugeType.Stamina) - 50, school.Gauges.Get(GaugeType.Mental) - 50,
                school.Gauges.Get(GaugeType.Health) - 50,
            };
        }
    }
}
