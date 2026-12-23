using System.Linq;
using NUnit.Framework;
using NthLife.Core;
using NthLife.DataModels;
using NthLife.Gauges;
using NthLife.Life;

namespace NthLife.Tests
{
    /// <summary>
    /// 사직서와 [면담]·[송별회]·놓침 (구현계획_팀부서장비 Task 7, 결정 565·572): 막히면 아무것도 안 바뀌고, 해 시작에 사직서
    /// 말풍선이 나오고, 연말 결산이 팀과 사직서를 비우는 것까지 봐요. 직급 규칙은 Task 2 시험이 하니 팀원은 Team으로 바로 들여요.
    /// </summary>
    public sealed class TeamResignationTests
    {
        private PrototypeRulesData _rules;
        private SchoolLifeSession _school;
        private WorkSession _work;

        [SetUp]
        public void SetUp()
        {
            _rules = TestData.Rules();
            (_school, _work) = WorkSessionTests.BeginWork(_rules, 50, WorkSessionTests.Start(firstYears: 1));
            _school.AddMoney(100000000);
            _work.Events.Clear();
        }

        // 팀원 count명을 들이고 피로를 모두 가득 채워요 (연말을 네 번 지난 것과 같아요).
        private void TiredTeam(int count)
        {
            for (var i = 0; i < count; i++)
            {
                _work.Team.Hire();
            }

            for (var year = 0; year < TeamRules.FatigueMax; year++)
            {
                _work.Team.EndYear();
            }
        }

        private void NextYear()
        {
            WorkSessionTests.Year(_school, Place.Home);
            WorkSessionTests.SettleWithExam(_work);
        }

        private int Mental => _school.Gauges.Get(GaugeType.Mental);

        // 사건 대기열에 있는 사직서(날이 안 된 것, 줄 선 것, 떠 있는 것)의 수예요.
        private int ResignationBubbles()
        {
            WorkEventsSaveData events = _work.Events.ToSave();
            int kind = (int)WorkEventKind.TeamResignation;
            return events.pending_kinds.Count(k => k == kind) + events.queue.Count(k => k == kind)
                + (events.has_active && events.active_kind == kind ? 1 : 0);
        }

        // 새 해 첫날(0일)을 지나 사직서 말풍선을 띄워요. 그날 뽑힌 다른 사건은 먼저 꺼내 비워요 (날짜는 무작위라서요).
        private WorkEvent ShowResignation()
        {
            _work.Events.PassDay(0, true);
            while (_work.Events.Active != null && _work.Events.Active.Kind != WorkEventKind.TeamResignation)
            {
                _work.Events.Claim();
            }

            return _work.Events.Active;
        }

        [Test]
        public void InterviewCostsMentalLowersFatigueAndKeepsMember()
        {
            TiredTeam(2);
            int mental = Mental;
            Assert.That(_work.Interview(), Is.True);
            Assert.That(Mental - mental, Is.EqualTo(TeamRules.InterviewMental));
            Assert.That(_work.Team.Members[0].Fatigue, Is.EqualTo(TeamRules.FatigueMax + TeamRules.InterviewFatigue));
            Assert.That(_work.Team.Members[1].Fatigue, Is.EqualTo(TeamRules.FatigueMax), "다른 팀원은 그대로예요");
            Assert.That(_work.Team.Members.Count, Is.EqualTo(2));
            Assert.That(_work.ResigningIndex, Is.EqualTo(1), "이제 둘째가 사직서를 낼 차례예요");
        }

        [Test]
        public void InterviewStopsMentalAtZero()
        {
            TiredTeam(1);
            _school.Gauges.Set(GaugeType.Mental, 3);
            Assert.That(_work.Interview(), Is.True);
            Assert.That(Mental, Is.EqualTo(0));
            Assert.That(_work.Team.Members[0].Fatigue, Is.EqualTo(TeamRules.FatigueMax + TeamRules.InterviewFatigue));
        }

        [Test]
        public void InterviewBlockedWithoutResigningMemberChangesNothing()
        {
            _work.Team.Hire();
            int mental = Mental;
            Assert.That(_work.ResigningIndex, Is.EqualTo(-1));
            Assert.That(_work.CanInterview, Is.False);
            Assert.That(_work.Interview(), Is.False);
            Assert.That(Mental, Is.EqualTo(mental));
            Assert.That(_work.Team.Members[0].Fatigue, Is.EqualTo(0));
        }

        [Test]
        public void FarewellPaysHalfMonthRemovesMemberAndRaisesReputation()
        {
            TiredTeam(2);
            long money = _school.Money;
            int reputation = _work.Reputation;
            long cost = TeamRules.FarewellCost(_work.MonthlyPay);
            Assert.That(_work.FarewellCost, Is.EqualTo(cost));
            Assert.That(_work.Farewell(), Is.True);
            Assert.That(money - _school.Money, Is.EqualTo(cost));
            Assert.That(_work.Reputation, Is.EqualTo(reputation + TeamRules.FarewellReputation));
            Assert.That(_work.Team.Members.Select(m => m.Name), Is.EqualTo(new[] { TeamRules.s_names[1] }));
        }

        [Test]
        public void FarewellReputationStopsAt100()
        {
            TiredTeam(1);
            for (var i = 0; i < 60; i++)
            {
                _work.HandleOutage();
            }

            Assert.That(_work.Reputation, Is.EqualTo(100));
            Assert.That(_work.Farewell(), Is.True);
            Assert.That(_work.Reputation, Is.EqualTo(100));
        }

        [Test]
        public void FarewellBlockedWhenMoneyIsShort()
        {
            TiredTeam(1);
            _school.AddMoney(-_school.Money + _work.FarewellCost - 1);
            long money = _school.Money;
            int reputation = _work.Reputation;
            Assert.That(_work.CanFarewell, Is.False);
            Assert.That(_work.Farewell(), Is.False);
            Assert.That(_school.Money, Is.EqualTo(money));
            Assert.That(_work.Reputation, Is.EqualTo(reputation));
            Assert.That(_work.Team.Members.Count, Is.EqualTo(1));
            Assert.That(_work.CanInterview, Is.True, "면담은 돈이 없어도 해요");
        }

        [Test]
        public void MissResignationLeavesQuietlyOneAtATime()
        {
            TiredTeam(2);
            _work.Team.Hire();
            long money = _school.Money;
            int reputation = _work.Reputation;
            Assert.That(_work.MissResignation(), Is.EqualTo(TeamRules.s_names[0]));
            Assert.That(_work.MissResignation(), Is.EqualTo(TeamRules.s_names[1]));
            Assert.That(_work.MissResignation(), Is.Null, "남은 팀원은 아직 지치지 않았어요");
            Assert.That(_work.Team.Members.Select(m => m.Name), Is.EqualTo(new[] { TeamRules.s_names[2] }));
            Assert.That(_school.Money, Is.EqualTo(money));
            Assert.That(_work.Reputation, Is.EqualTo(reputation));
        }

        [Test]
        public void RemovingAMemberKeepsTheChair()
        {
            TiredTeam(1);
            Assert.That(_work.Buy(Equipment.Chair), Is.True);
            _work.MissResignation();
            Assert.That(_work.Team.Members, Is.Empty);
            Assert.That(_work.TeamChairPercent, Is.EqualTo(TeamRules.ChairRestPercent));
        }

        [Test]
        public void ResignationBubbleComesOnDayZeroOfTheNextYearAndTheSecondQueues()
        {
            _work.Team.Hire();
            _work.Team.Hire();
            for (var year = 0; year < TeamRules.FatigueMax; year++)
            {
                NextYear();
            }

            Assert.That(ResignationBubbles(), Is.EqualTo(2));
            Assert.That(ShowResignation(), Is.Not.Null);
            Assert.That(ResignationBubbles(), Is.EqualTo(2));
            Assert.That(_work.Events.Waiting, Is.GreaterThanOrEqualTo(1));
            _work.Events.Claim();
            Assert.That(_work.Events.Active.Kind, Is.EqualTo(WorkEventKind.TeamResignation), "줄 선 둘째가 떠요");
        }

        // 육아 칸으로 시작하는 해의 사직서는 휴직 뒤에 한 번만 떠요. 휴직 중에 저장해 이어 해도 같아요.
        [Test]
        public void ResignationWaitsForTheParentalLeaveToEnd()
        {
            StartYearOnLeave(1);
            PassParentingDays();
            WorkEventsSaveData saved = _work.Events.ToSave();
            _work.Events.Clear();
            _work.Events.Restore(saved);
            Assert.That(ResignationBubbles(), Is.EqualTo(1));
            WorkSessionTests.ParentingSlot(_school);
            int day = GameCalendar.DaysIn(0);
            _work.Events.PassDay(day, true);
            while (_work.Events.Active != null && _work.Events.Active.Kind != WorkEventKind.TeamResignation)
            {
                _work.Events.Claim();
            }

            Assert.That(_work.Events.Claim()?.Kind, Is.EqualTo(WorkEventKind.TeamResignation));
            Assert.That(ResignationBubbles(), Is.EqualTo(0));
            WorkSessionTests.Slot(_school, Place.Home);
            WorkSessionTests.Slot(_school, Place.Home);
            WorkSessionTests.Slot(_school, Place.Home);
            Assert.That(InboxResignations(), Is.EqualTo(0), "해 끝에 또 오지 않아요");
        }

        // 한 해 모두 육아 칸이면 해 끝에 업무함으로 와서 정리할 때 답해요.
        [Test]
        public void ResignationReachesTheInboxAfterAWholeYearOfLeave()
        {
            StartYearOnLeave(GameCalendar.SlotsPerYear);
            PassParentingDays();
            for (var i = 0; i < GameCalendar.SlotsPerYear; i++)
            {
                WorkSessionTests.ParentingSlot(_school);
            }

            Assert.That(InboxResignations(), Is.EqualTo(1));
            Assert.That(_work.InboxReviewDue, Is.True);
        }

        private int InboxResignations() =>
            _work.Inbox.Items.Count(item => item.Kind == WorkEventKind.TeamResignation);

        // 지친 팀원 하나와 새 해를 맞고 육아휴직을 시작해요.
        private void StartYearOnLeave(int slots)
        {
            _work.Team.Hire();
            for (var year = 0; year < TeamRules.FatigueMax; year++)
            {
                NextYear();
            }

            Assert.That(ResignationBubbles(), Is.EqualTo(1));
            _work.StartParentalLeave(slots);
        }

        // 화면과 꺼 둔 진행이 육아 칸(첫 칸)의 날마다 부르는 것이에요.
        private void PassParentingDays()
        {
            for (var day = 0; day < GameCalendar.DaysIn(0); day++)
            {
                _work.Events.PassDay(day, false, true);
            }
        }

        [Test]
        public void NextYearStartDropsAnUnansweredActiveBubbleAndSchedulesOneNew()
        {
            _work.Team.Hire();
            for (var year = 0; year < TeamRules.FatigueMax; year++)
            {
                NextYear();
            }

            Assert.That(ShowResignation(), Is.Not.Null);
            NextYear();
            Assert.That(_work.Events.Active?.Kind, Is.Not.EqualTo(WorkEventKind.TeamResignation), "버려져요 (R4)");
            Assert.That(ResignationBubbles(), Is.EqualTo(1));
        }

        [Test]
        public void ResignSettleDropsAnActiveResignationBubble()
        {
            _work.Team.Hire();
            for (var year = 0; year < TeamRules.FatigueMax; year++)
            {
                NextYear();
            }

            Assert.That(ShowResignation(), Is.Not.Null);
            _work.RequestResign();
            NextYear();
            Assert.That(_work.Team.Members, Is.Empty);
            Assert.That(ResignationBubbles(), Is.EqualTo(0));
        }

        [Test]
        public void RetireSettleLeavesNoTeamAndNoResignationBubble()
        {
            _school = WorkSessionTests.FinishedJobPrep(_rules);
            for (var i = 0; i < 38; i++)
            {
                _school.AddLeaveYear();
            }

            _school.AddMoney(100000000);
            _work = new WorkSession(_school, WorkSessionTests.Start(), new LoanLedger());
            _work.Begin();
            _work.Team.Hire();
            _work.Events.Schedule(WorkEventKind.TeamResignation, 0);
            Assert.That(ShowResignation(), Is.Not.Null);
            WorkSessionTests.Year(_school, Place.Home);
            Assert.That(_work.Settle().Retired, Is.True);
            Assert.That(_work.Team.Members, Is.Empty);
            Assert.That(ResignationBubbles(), Is.EqualTo(0));
        }

        [Test]
        public void CoffeeMachineHalvesFatigueThroughSettle()
        {
            _work.Team.Hire();
            Assert.That(_work.Buy(Equipment.Coffee), Is.True);
            NextYear();
            Assert.That(_work.Team.Members[0].Fatigue, Is.EqualTo(0), "첫 해는 안 올라요");
            NextYear();
            Assert.That(_work.Team.Members[0].Fatigue, Is.EqualTo(1), "둘째 해에 +1");
            NextYear();
            Assert.That(_work.Team.Members[0].Fatigue, Is.EqualTo(1));
            NextYear();
            Assert.That(_work.Team.Members[0].Fatigue, Is.EqualTo(2));
        }
    }
}
