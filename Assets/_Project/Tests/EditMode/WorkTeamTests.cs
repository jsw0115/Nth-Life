using System;
using System.Linq;
using NthLife.Life;
using NUnit.Framework;

namespace NthLife.Tests
{
    /// <summary>팀 값 모델: 고용, 부서, 장비, 계산값 (결정 561~564).</summary>
    public sealed class WorkTeamTests
    {
        private static WorkTeam Hired(params Dept[] depts)
        {
            var team = new WorkTeam();
            for (int i = 0; i < depts.Length; i++)
            {
                team.Hire();
                team.Assign(i, depts[i]);
            }

            return team;
        }

        [Test]
        public void EmptyTeamHasNothing()
        {
            var team = new WorkTeam();
            Assert.AreEqual(0, team.PerformanceBonus);
            Assert.AreEqual(0, team.PlanningCount);
            Assert.AreEqual(0, team.SalesCount);
            Assert.AreEqual(0, team.ChairRestPercent);
        }

        [Test]
        public void ThreeDevsGiveNineAndMonitorTwelve()
        {
            WorkTeam team = Hired(Dept.Dev, Dept.Dev, Dept.Dev);
            Assert.AreEqual(9, team.PerformanceBonus);
            team.Buy(Equipment.Monitor);
            Assert.AreEqual(12, team.PerformanceBonus);
        }

        [Test]
        public void MixedDeptsGiveSeven()
        {
            WorkTeam team = Hired(Dept.Dev, Dept.Planning, Dept.Sales);
            Assert.AreEqual(7, team.PerformanceBonus);
            Assert.AreEqual(1, team.PlanningCount);
            Assert.AreEqual(1, team.SalesCount);
        }

        [Test]
        public void UnassignedMemberGivesTwo()
        {
            Assert.AreEqual(2, Hired(Dept.None).PerformanceBonus);
        }

        [Test]
        public void FourthHireThrows()
        {
            WorkTeam team = Hired(Dept.None, Dept.None, Dept.None);
            Assert.Throws<InvalidOperationException>(() => team.Hire());
            Assert.AreEqual(3, team.Members.Count);
        }

        [Test]
        public void NamesFollowFixedOrder()
        {
            WorkTeam team = Hired(Dept.None, Dept.None, Dept.None);
            Assert.AreEqual("민지", team.Members[0].Name);
            Assert.AreEqual("준호", team.Members[1].Name);
            Assert.AreEqual("서연", team.Members[2].Name);
            Assert.AreEqual(3, team.NameCursor);
        }

        // 이름이 한 바퀴 돌아도 아직 있는 팀원의 이름은 건너뛰어요. 맡길 때 이름 번호로 사람을 찾아요 (게시판 74).
        [Test]
        public void TheSeventhHireSkipsNamesStillInUse()
        {
            WorkTeam team = Hired(Dept.None);
            for (var i = 1; i < TeamRules.s_names.Length; i++)
            {
                team.Hire();
                team.Remove(1);
            }

            Assert.AreEqual(0, team.NameCursor);
            Assert.AreEqual("준호", team.Hire().Name);
            Assert.AreEqual("서연", team.Hire().Name);
            CollectionAssert.AllItemsAreUnique(team.Members.Select(m => m.Name));
            for (var i = 0; i < team.Members.Count; i++)
            {
                Assert.AreEqual(i, team.IndexOf(team.Members[i].NameIndex));
            }
        }

        [Test]
        public void ClearEmptiesEverything()
        {
            WorkTeam team = Hired(Dept.Dev, Dept.Sales);
            team.Buy(Equipment.Monitor);
            team.Buy(Equipment.Chair);
            team.Clear();
            Assert.AreEqual(0, team.Members.Count);
            Assert.IsFalse(team.Has(Equipment.Monitor));
            Assert.AreEqual(0, team.ChairRestPercent);
            Assert.AreEqual(0, team.NameCursor);
            Assert.AreEqual("민지", team.Hire().Name);
        }

        [Test]
        public void ChairAddsRestPercentAndBuyIsIdempotent()
        {
            var team = new WorkTeam();
            team.Buy(Equipment.Chair);
            team.Buy(Equipment.Chair);
            Assert.IsTrue(team.Has(Equipment.Chair));
            Assert.IsFalse(team.Has(Equipment.Coffee));
            Assert.AreEqual(TeamRules.ChairRestPercent, team.ChairRestPercent);
        }

        [Test]
        public void AssignValidatesIndexAndDept()
        {
            WorkTeam team = Hired(Dept.None);
            Assert.Throws<ArgumentOutOfRangeException>(() => team.Assign(1, Dept.Dev));
            Assert.Throws<ArgumentOutOfRangeException>(() => team.Assign(-1, Dept.Dev));
            Assert.Throws<ArgumentOutOfRangeException>(() => team.Assign(0, (Dept)9));
            Assert.AreEqual(Dept.None, team.Members[0].Dept);
        }
    }
}
