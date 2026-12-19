using System;
using NUnit.Framework;
using NthLife.Life;

namespace NthLife.Tests
{
    /// <summary>팀원 피로: 해마다 +1(커피머신은 두 해에 한 번), 면담·떠남, 사직서 대기 목록 (구현계획_팀부서장비 Task 6, 결정 565).</summary>
    public sealed class TeamFatigueTests
    {
        private static WorkTeam Hired(int count)
        {
            var team = new WorkTeam();
            for (var i = 0; i < count; i++)
            {
                team.Hire();
            }

            return team;
        }

        private static void Years(WorkTeam team, int years)
        {
            for (var i = 0; i < years; i++)
            {
                team.EndYear();
            }
        }

        [Test]
        public void FatigueRisesOneAYearAndStopsAtMax()
        {
            WorkTeam team = Hired(1);
            for (var year = 1; year <= 4; year++)
            {
                team.EndYear();
                Assert.That(team.Members[0].Fatigue, Is.EqualTo(year));
            }

            team.EndYear();
            Assert.That(team.Members[0].Fatigue, Is.EqualTo(TeamRules.FatigueMax));
        }

        [Test]
        public void CoffeeMachineSlowsFatigueToEveryOtherYear()
        {
            WorkTeam team = Hired(1);
            team.Buy(Equipment.Coffee);
            Years(team, 1);
            Assert.That(team.Members[0].Fatigue, Is.EqualTo(0));
            Years(team, 6);
            Assert.That(team.Members[0].Fatigue, Is.EqualTo(3), "7년째");
            Years(team, 1);
            Assert.That(team.Members[0].Fatigue, Is.EqualTo(4), "8년째");
        }

        [Test]
        public void NewMemberStartsRestedAndClearResetsCoffeeTick()
        {
            WorkTeam team = Hired(1);
            team.Buy(Equipment.Coffee);
            Years(team, 1);
            Assert.That(team.CoffeeTick, Is.EqualTo(1));
            team.Clear();
            Assert.That(team.CoffeeTick, Is.EqualTo(0));
            Years(team, 3);
            team.Hire();
            Assert.That(team.Members[0].Fatigue, Is.EqualTo(0));
            Assert.That(team.CoffeeTick, Is.EqualTo(0));
        }

        [Test]
        public void CoffeeTickIgnoresYearsWithNoMembers()
        {
            WorkTeam team = new WorkTeam();
            team.Buy(Equipment.Coffee);
            Years(team, 3);
            Assert.That(team.CoffeeTick, Is.EqualTo(0), "쉴 사람이 없는 해는 세지 않아요 (R7)");
            team.Hire();
            Years(team, 1);
            Assert.That(team.Members[0].Fatigue, Is.EqualTo(0), "첫 해는 아직 안 올라요");
        }

        [Test]
        public void ResigningListsOnlyFullyTiredMembersInOrder()
        {
            WorkTeam team = Hired(1);
            Years(team, 2);
            team.Hire();
            Years(team, 2);
            team.Hire();
            Assert.That(team.ResigningMembers(), Is.EqualTo(new[] { team.Members[0] }));
            Years(team, 2);
            Assert.That(team.ResigningMembers(), Is.EqualTo(new[] { team.Members[0], team.Members[1] }));
        }

        [Test]
        public void InterviewLowersFatigueByTwoDownToZero()
        {
            WorkTeam team = Hired(2);
            Years(team, 4);
            team.Interview(1);
            Assert.That(team.Members[1].Fatigue, Is.EqualTo(4 + TeamRules.InterviewFatigue));
            Assert.That(team.Members[0].Fatigue, Is.EqualTo(4));
            team.Interview(1);
            team.Interview(1);
            Assert.That(team.Members[1].Fatigue, Is.EqualTo(0));
        }

        [Test]
        public void RemoveKeepsOthersNamesAndNeverReusesAName()
        {
            WorkTeam team = Hired(3);
            string[] names = TeamRules.s_names;
            team.Remove(1);
            Assert.That(team.Members.Count, Is.EqualTo(2));
            Assert.That(team.Members[0].Name, Is.EqualTo(names[0]));
            Assert.That(team.Members[1].Name, Is.EqualTo(names[2]));
            Assert.That(team.NameCursor, Is.EqualTo(3));
            Assert.That(team.Hire().Name, Is.EqualTo(names[3]));
        }

        [Test]
        public void BadIndexThrows()
        {
            WorkTeam team = Hired(1);
            Assert.Throws<ArgumentOutOfRangeException>(() => team.Interview(1));
            Assert.Throws<ArgumentOutOfRangeException>(() => team.Remove(-1));
            Assert.That(team.Members.Count, Is.EqualTo(1));
        }

        [Test]
        public void FarewellCostIsHalfAMonthAsLong()
        {
            Assert.That(TeamRules.FarewellCost(3000), Is.EqualTo(1500L));
            Assert.That(TeamRules.FarewellCost(int.MaxValue), Is.EqualTo(int.MaxValue / 2L));
        }
    }
}
