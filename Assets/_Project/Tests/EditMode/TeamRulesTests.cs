using NthLife.Life;
using NUnit.Framework;

namespace NthLife.Tests
{
    /// <summary>팀 규칙의 가격 계산이에요 (결정 562, 564).</summary>
    public sealed class TeamRulesTests
    {
        private const int Pay = 3_000_000;

        [Test]
        public void HireCostIsTwoMonths()
        {
            Assert.AreEqual(6_000_000L, TeamRules.HireCost(Pay));
        }

        [Test]
        public void EquipmentCostIsMonthsOfPay()
        {
            Assert.AreEqual(9_000_000L, TeamRules.EquipmentCost(Equipment.Monitor, Pay));
            Assert.AreEqual(6_000_000L, TeamRules.EquipmentCost(Equipment.Chair, Pay));
            Assert.AreEqual(3_000_000L, TeamRules.EquipmentCost(Equipment.Coffee, Pay));
        }

        [Test]
        public void CostsDoNotOverflowInt()
        {
            Assert.AreEqual(2_000_000_000L * 3, TeamRules.EquipmentCost(Equipment.Monitor, 2_000_000_000));
            Assert.AreEqual(2_000_000_000L * 2, TeamRules.HireCost(2_000_000_000));
        }

        [Test]
        public void DeptOrderIsSaved()
        {
            Assert.AreEqual(0, (int)Dept.None);
            Assert.AreEqual(1, (int)Dept.Planning);
            Assert.AreEqual(2, (int)Dept.Dev);
            Assert.AreEqual(3, (int)Dept.Sales);
        }
    }
}
