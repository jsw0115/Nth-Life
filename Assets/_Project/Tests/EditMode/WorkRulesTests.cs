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
        public void WeekendDays()
        {
            Assert.IsFalse(WorkRules.IsWeekend(new DateTime(2026, 12, 11)), "금요일");
            Assert.IsTrue(WorkRules.IsWeekend(new DateTime(2026, 12, 12)), "토요일");
            Assert.IsTrue(WorkRules.IsWeekend(new DateTime(2026, 12, 13)), "일요일");
            Assert.IsFalse(WorkRules.IsWeekend(new DateTime(2026, 12, 14)), "월요일");
            Assert.IsTrue(WorkRules.IsWeekend(new DateTime(2026, 12, 13, 23, 59, 0)), "일요일 밤도 주말이에요");
        }

        [Test]
        public void ItemCosts()
        {
            Assert.AreEqual(1, WorkRules.Cost(WeekendItem.Coffee));
            Assert.AreEqual(2, WorkRules.Cost(WeekendItem.Vitamin));
            Assert.AreEqual(3, WorkRules.Cost(WeekendItem.RestTicket));
        }

        [Test]
        public void BurnoutStages()
        {
            Assert.AreEqual(BurnoutStage.Normal, WorkRules.StageOf(0));
            Assert.AreEqual(BurnoutStage.Tired, WorkRules.StageOf(1));
            Assert.AreEqual(BurnoutStage.Exhausted, WorkRules.StageOf(2));
            Assert.AreEqual(BurnoutStage.Exhausted, WorkRules.StageOf(3));
            Assert.AreEqual(BurnoutStage.Burnout, WorkRules.StageOf(4));
            Assert.AreEqual(30, WorkRules.BurnoutMental);
            Assert.AreEqual(4, WorkRules.BurnoutSlots);
        }

        [Test]
        public void NegotiatedAddsFivePercent()
        {
            Assert.AreEqual(2100000, WorkRules.Negotiated(2000000));
            Assert.AreEqual(2348115, WorkRules.Negotiated(2236300));
            Assert.AreEqual(31500000, WorkRules.Negotiated(30000000), "큰 월급도 넘치지 않아요");
        }

        [Test]
        public void FullTenureNeedsTenYears()
        {
            Assert.IsFalse(WorkRules.FullTenure(9));
            Assert.IsTrue(WorkRules.FullTenure(10));
            Assert.AreEqual(2, WorkRules.TransferMisses);
            Assert.AreEqual(1, WorkRules.TransferMinYears);
        }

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
            // 5단계는 이제 관리 트랙 본부장→대표 근속 4년이라, 승진이 없는 맨 위는 6단계예요 (인생 초안 3-1, 결정 23·31·125).
            Assert.AreEqual(int.MaxValue, WorkRules.MinYears(6, 4));
        }

        [Test]
        public void MinYearsTop()
        {
            Assert.AreEqual(4, WorkRules.MinYears(5, 4));
            Assert.AreEqual(int.MaxValue, WorkRules.MinYears(6, 4));
        }

        [Test]
        public void ScoreBoundary()
        {
            double below = WorkRules.PromotionScore(69, 70, 70, 70);
            Assert.AreEqual(69.6, below);
            Assert.IsFalse(WorkRules.Passes(below));
            double exact = WorkRules.PromotionScore(70, 70, 70, 70);
            Assert.AreEqual(70.0, exact);
            Assert.IsTrue(WorkRules.Passes(exact));
            Assert.IsTrue(WorkRules.SpecialPasses(WorkRules.PromotionScore(100, 100, 50, 100)));
            Assert.AreEqual(88.0, WorkRules.PromotionScore(100, 100, 50, 90));
            Assert.IsFalse(WorkRules.SpecialPasses(WorkRules.PromotionScore(100, 100, 50, 90)));
        }

        [Test]
        public void TopLevels()
        {
            Assert.AreEqual(5, WorkRules.TopLevelOf(Career.Office, WorkTrack.None));
            Assert.AreEqual(5, WorkRules.TopLevelOf(Career.Developer, WorkTrack.Tech));
            Assert.AreEqual(6, WorkRules.TopLevelOf(Career.Developer, WorkTrack.Management));
            Assert.AreEqual(5, WorkRules.TopLevelOf(Career.Developer, WorkTrack.None));
        }

        [Test]
        public void ManagementRanks()
        {
            Assert.AreEqual("팀장", WorkRules.RankName(Career.Developer, WorkTrack.Management, 4));
            Assert.AreEqual("본부장", WorkRules.RankName(Career.Developer, WorkTrack.Management, 5));
            Assert.AreEqual("대표", WorkRules.RankName(Career.Developer, WorkTrack.Management, 6));
            Assert.AreEqual(1.9, WorkRules.PayMultiplier(Career.Developer, WorkTrack.Management, 4));
            Assert.AreEqual(2.4, WorkRules.PayMultiplier(Career.Developer, WorkTrack.Management, 5));
            Assert.AreEqual(3.0, WorkRules.PayMultiplier(Career.Developer, WorkTrack.Management, 6));
            Assert.AreEqual("테크리드", WorkRules.RankName(Career.Developer, WorkTrack.Tech, 4));
            Assert.AreEqual("CTO", WorkRules.RankName(Career.Developer, WorkTrack.Tech, 5));
            Assert.AreEqual(3.0, WorkRules.PayMultiplier(Career.Developer, WorkTrack.Tech, 5));
            foreach (WorkTrack track in new[] { WorkTrack.None, WorkTrack.Tech, WorkTrack.Management })
            {
                Assert.AreEqual("신입", WorkRules.RankName(Career.Developer, track, 1));
                Assert.AreEqual("주니어", WorkRules.RankName(Career.Developer, track, 2));
                Assert.AreEqual("시니어", WorkRules.RankName(Career.Developer, track, 3));
            }

            Assert.AreEqual(6000000, WorkRules.MonthlyPay(2000000, Career.Developer, WorkTrack.Management, 6));
        }

        [Test]
        public void SpecialChance()
        {
            Assert.AreEqual(30, WorkRules.SpecialChancePercent(Education.University));
            Assert.AreEqual(20, WorkRules.SpecialChancePercent(Education.JuniorCollege));
            Assert.AreEqual(15, WorkRules.SpecialChancePercent(Education.HighSchool));
        }

        [Test]
        public void Grit()
        {
            Assert.AreEqual(72, WorkRules.WithGrit(60));
            Assert.AreEqual(69, WorkRules.WithGrit(58));
            Assert.AreEqual(100, WorkRules.WithGrit(90));
            Assert.AreEqual(0, WorkRules.WithGrit(0));
        }

        [Test]
        public void CommuteByLevel()
        {
            Assert.AreEqual(Commute.Walk, WorkRules.CommuteOf(1));
            Assert.AreEqual(Commute.Bus, WorkRules.CommuteOf(2));
            Assert.AreEqual(Commute.Subway, WorkRules.CommuteOf(3));
            Assert.AreEqual(Commute.Car, WorkRules.CommuteOf(4));
            Assert.AreEqual(Commute.Car, WorkRules.CommuteOf(5));
            Assert.AreEqual(Commute.Car, WorkRules.CommuteOf(6));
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

        [Test]
        public void DebtPenaltyIsMinusTwoPerTen()
        {
            Assert.AreEqual(0, WorkRules.DebtPenalty(0));
            Assert.AreEqual(0, WorkRules.DebtPenalty(9));
            Assert.AreEqual(-2, WorkRules.DebtPenalty(10));
            Assert.AreEqual(-10, WorkRules.DebtPenalty(55));
            Assert.AreEqual(-20, WorkRules.DebtPenalty(100));
        }

        [Test]
        public void OutageCountByCareerAndExpansion()
        {
            Assert.AreEqual(0, WorkRules.OutageCount(Career.Office, false));
            Assert.AreEqual(0, WorkRules.OutageCount(Career.Office, true));
            Assert.AreEqual(2, WorkRules.OutageCount(Career.Developer, false));
            Assert.AreEqual(1, WorkRules.OutageCount(Career.Developer, true));
        }

        [Test]
        public void AppHitsBelowTwentyPercent()
        {
            Assert.IsTrue(WorkRules.AppHits(0.0));
            Assert.IsTrue(WorkRules.AppHits(0.199));
            Assert.IsFalse(WorkRules.AppHits(0.20));
            Assert.IsFalse(WorkRules.AppHits(0.99));
        }

        [Test]
        public void ServersOfferedToLevelFourDevelopers()
        {
            Assert.IsFalse(WorkRules.ServersOffered(Career.Developer, 3));
            Assert.IsTrue(WorkRules.ServersOffered(Career.Developer, 4));
            Assert.IsTrue(WorkRules.ServersOffered(Career.Developer, 6));
            Assert.IsFalse(WorkRules.ServersOffered(Career.Office, 4));
        }

        [Test]
        public void DeveloperConstants()
        {
            Assert.AreEqual(10, WorkRules.DebtPerYear);
            Assert.AreEqual(100, WorkRules.DebtMax);
            Assert.AreEqual(30, WorkRules.RefactorDebt);
            Assert.AreEqual(5, WorkRules.RefactorBonusMax);
            Assert.AreEqual(3, WorkRules.StackPerKind);
            Assert.AreEqual(4, WorkRules.ServerLevel);
            Assert.AreEqual(1, WorkRules.OutageExpanded);
            Assert.AreEqual(2, WorkRules.BlogReputation);
            Assert.AreEqual(6, WorkRules.AppSlots);
            Assert.AreEqual(20, WorkRules.AppChancePercent);
            Assert.AreEqual(300000, WorkRules.AppMonthly);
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
