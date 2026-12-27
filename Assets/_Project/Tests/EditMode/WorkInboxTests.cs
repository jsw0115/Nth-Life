using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using NthLife.Core;
using NthLife.DataModels;
using NthLife.Gauges;
using NthLife.Life;
using UnityEngine;

namespace NthLife.Tests
{
    /// <summary>
    /// 업무함 규칙이에요 (구현설계_고객게시판 3-2-2·48·72, 결정 580): 놓치면 벌점 없이 쌓이고, 늦게 하면 이로운 값만 절반이고,
    /// 한 번만 처리되고, 해가 끝나면 다음 해로 넘어가지 않아요. 저장은 칸이 없던 예전 세이브도 되살아나야 해요.
    /// </summary>
    public sealed class WorkInboxTests
    {
        private SchoolLifeSession _school;
        private WorkSession _work;

        [SetUp]
        public void SetUp()
        {
            (_school, _work) = WorkSessionTests.BeginWork(TestData.Rules(), 40, WorkSessionTests.Start(firstYears: 1));
            _work.Events.Clear();
        }

        /// <summary>그 종류의 일을 놓쳐 업무함에 넣고 그 일을 돌려줘요. 다른 시험도 써요.</summary>
        internal static InboxItem Missed(WorkSession work, WorkEventKind kind, int day = 10)
        {
            Assert.That(work.Miss(new WorkEvent(kind, day)), Is.True);
            return work.Inbox.Items.Last(item => item.Kind == kind);
        }

        private (int performance, int favor, int reputation, int points, long money, int mental) Ledger() =>
            (_work.Performance, _work.BossFavor, _work.Reputation, _work.LifePoints, _school.Money,
                _school.Gauges.Get(GaugeType.Mental));

        private void TiredMembers(int count)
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

        [Test]
        public void MissingCostsNothing()
        {
            TiredMembers(1);
            var before = Ledger();
            Missed(_work, WorkEventKind.ServerOutage, 200);
            Missed(_work, WorkEventKind.ForcedOvertime, 3);
            Missed(_work, WorkEventKind.DeadlineOvertime, 90);
            Missed(_work, WorkEventKind.TeamResignation, 90);
            Assert.That(Ledger(), Is.EqualTo(before));
            Assert.That(_work.Team.Members.Count, Is.EqualTo(1));
            Assert.That(_work.Inbox.Items.Select(i => i.Day), Is.EqualTo(new[] { 3, 90, 90, 200 }), "날짜 순서예요");
            Assert.That(_work.Inbox.Items.Select(i => i.Assignee), Has.All.EqualTo(InboxItem.Nobody));
        }

        [Test]
        public void RumorAndEmptyResignationStayOut()
        {
            Assert.That(_work.Miss(new WorkEvent(WorkEventKind.StockRumor, 5)), Is.False);
            Assert.That(_work.Miss(new WorkEvent(WorkEventKind.TeamResignation, 5)), Is.False, "떠날 팀원이 없어요");
            Assert.That(_work.Inbox.Count, Is.EqualTo(0));
        }

        // 실적 3 → 1, 호감 2 → 1, 택시비 절반이고 멘탈 −8은 그대로예요 (E-02).
        [Test]
        public void LateOvertimeHalvesOnlyTheGains()
        {
            InboxItem item = Missed(_work, WorkEventKind.ForcedOvertime);
            var before = Ledger();
            _work.AcceptOvertime(LateSnack.None, item);
            Assert.That(_work.Performance - before.performance, Is.EqualTo(WorkRules.ForcedAcceptPerformance / 2));
            Assert.That(_work.BossFavor - before.favor, Is.EqualTo(WorkRules.ForcedAcceptFavor / 2));
            Assert.That(_school.Money - before.money, Is.EqualTo(WorkRules.TaxiFare / 2));
            Assert.That(_school.Gauges.Get(GaugeType.Mental) - before.mental, Is.EqualTo(WorkRules.ForcedAcceptMental));
            Assert.That(_work.Inbox.Count, Is.EqualTo(0));
        }

        [Test]
        public void LateDeadlineHalvesTheRewardAndHasNoPenalty()
        {
            var before = Ledger();
            _work.FinishDeadline(true, LateSnack.None, Missed(_work, WorkEventKind.DeadlineOvertime));
            Assert.That(_work.Performance - before.performance, Is.EqualTo(WorkRules.DeadlinePassPerformance / 2));
            Assert.That(_school.Money - before.money,
                Is.EqualTo(WorkRules.DeadlineReward / 2 + WorkRules.TaxiFare / 2));

            before = Ledger();
            _work.FinishDeadline(false, LateSnack.None, Missed(_work, WorkEventKind.DeadlineOvertime));
            Assert.That(_work.Performance, Is.EqualTo(before.performance), "업무함에서는 벌점이 없어요 (결정 747)");
            Assert.That(_work.Reputation, Is.EqualTo(before.reputation));
        }

        [Test]
        public void FailedDeadlineOnTimeStillHasThePenalty()
        {
            var before = Ledger();
            _work.FinishDeadline(false, LateSnack.None);
            Assert.That(_work.Performance - before.performance, Is.EqualTo(WorkRules.DeadlineFailPerformance));
            Assert.That(_work.Reputation - before.reputation, Is.EqualTo(WorkRules.DeadlineFailReputation));
        }

        [Test]
        public void LateOutageHalves()
        {
            var before = Ledger();
            _work.HandleOutage(Missed(_work, WorkEventKind.ServerOutage));
            Assert.That(_work.Performance - before.performance, Is.EqualTo(WorkRules.OutageFixPerformance / 2));
            Assert.That(_work.Reputation - before.reputation, Is.EqualTo(WorkRules.OutageFixReputation / 2));
        }

        [Test]
        public void LateFarewellHalvesReputationOnly()
        {
            TiredMembers(1);
            _school.AddMoney(100000000);
            var before = Ledger();
            long cost = _work.FarewellCost;
            Assert.That(_work.Farewell(Missed(_work, WorkEventKind.TeamResignation)), Is.True);
            Assert.That(_work.Reputation - before.reputation, Is.EqualTo(TeamRules.FarewellReputation / 2));
            Assert.That(before.money - _school.Money, Is.EqualTo(cost));
        }

        // 끝낸 일을 또 끝내도 아무것도 바뀌지 않아요 (두 번 눌러도 한 번만 받아요).
        [Test]
        public void AFinishedItemNeverPaysTwice()
        {
            TiredMembers(1);
            _school.AddMoney(100000000);
            InboxItem overtime = Missed(_work, WorkEventKind.ForcedOvertime);
            InboxItem deadline = Missed(_work, WorkEventKind.DeadlineOvertime);
            InboxItem outage = Missed(_work, WorkEventKind.ServerOutage);
            _work.AcceptOvertime(LateSnack.None, overtime);
            _work.FinishDeadline(true, LateSnack.None, deadline);
            _work.HandleOutage(outage);
            var before = Ledger();
            _work.AcceptOvertime(LateSnack.Chicken, overtime);
            _work.DeclineOvertime(overtime);
            _work.FinishDeadline(false, LateSnack.None, deadline);
            _work.HandleOutage(outage);
            Assert.That(_work.Interview(new InboxItem(WorkEventKind.TeamResignation, 1)), Is.False);
            Assert.That(Ledger(), Is.EqualTo(before));
        }

        // [모두 정리]: 야근마다 워라밸 +1, 호감 그대로. 사직서는 답이 없었으니 팀원이 떠나요 (E-05, D-05).
        [Test]
        public void ClearingCostsNothing()
        {
            TiredMembers(2);
            Missed(_work, WorkEventKind.ForcedOvertime);
            Missed(_work, WorkEventKind.ForcedOvertime);
            Missed(_work, WorkEventKind.DeadlineOvertime);
            Missed(_work, WorkEventKind.ServerOutage);
            Missed(_work, WorkEventKind.TeamResignation);
            var before = Ledger();
            _work.ClearInbox();
            before.points += 2 * WorkRules.ClearedOvertimePoints;
            Assert.That(Ledger(), Is.EqualTo(before));
            Assert.That(_work.Team.Members.Count, Is.EqualTo(1));
            Assert.That(_work.Inbox.Count, Is.EqualTo(0));
        }

        // ---- 처리 방법 (게시판 74, 설계 3-2-3, E-02~E-04) ----

        private TeamMember Junior(Dept dept = Dept.None)
        {
            TeamMember member = _work.Team.Hire();
            _work.Team.Assign(_work.Team.Members.Count - 1, dept);
            return member;
        }

        [Test]
        public void DelegatingPaysHalfAndTiresTheJuniorInsteadOfMe()
        {
            TeamMember junior = Junior(Dept.Dev);
            InboxItem item = Missed(_work, WorkEventKind.ForcedOvertime);
            var before = Ledger();
            Assert.That(_work.Delegate(item, junior.NameIndex), Is.True);
            Assert.That(_work.Performance - before.performance, Is.EqualTo(WorkRules.ForcedAcceptPerformance / 2));
            Assert.That(_work.BossFavor - before.favor, Is.EqualTo(WorkRules.ForcedAcceptFavor / 2));
            Assert.That(_school.Money - before.money, Is.EqualTo(WorkRules.TaxiFare / 2));
            Assert.That(_school.Gauges.Get(GaugeType.Mental), Is.EqualTo(before.mental), "비용은 후배 피로예요");
            Assert.That((junior.Fatigue, junior.Delegated), Is.EqualTo((1, 1)));
            Assert.That(_work.OvertimeCount, Is.EqualTo(0), "내가 한 야근이 아니에요");
            Assert.That(_work.Inbox.Count, Is.EqualTo(0));
            Assert.That(_work.Delegate(item, junior.NameIndex), Is.False, "두 번 맡기지 못해요");
        }

        // E-03: 개발 = 서버 장애, 기획 = 마감, 영업 = 야근. 부서가 맞으면 4분의 3이에요 (소수는 버려요, 결정 662).
        [TestCase(Dept.Dev, WorkEventKind.ServerOutage)]
        [TestCase(Dept.Planning, WorkEventKind.DeadlineOvertime)]
        [TestCase(Dept.Sales, WorkEventKind.ForcedOvertime)]
        public void MatchingDeptPaysThreeQuarters(Dept dept, WorkEventKind kind)
        {
            TeamMember junior = Junior(dept);
            var expected = Ledger();
            Assert.That(_work.Delegate(Missed(_work, kind), junior.NameIndex), Is.True);
            if (kind == WorkEventKind.ServerOutage)
            {
                expected.performance += WorkRules.OutageFixPerformance * 3 / 4;
                expected.reputation += WorkRules.OutageFixReputation * 3 / 4;
            }
            else
            {
                bool deadline = kind == WorkEventKind.DeadlineOvertime;
                expected.performance +=
                    (deadline ? WorkRules.DeadlinePassPerformance : WorkRules.ForcedAcceptPerformance) * 3 / 4;
                expected.favor += (deadline ? WorkRules.DeadlinePassFavor : WorkRules.ForcedAcceptFavor) * 3 / 4;
                expected.money += (WorkRules.TaxiFare + (deadline ? WorkRules.DeadlineReward : 0)) * 3 / 4;
            }

            Assert.That(Ledger(), Is.EqualTo(expected), "돈·호감·평판도 4분의 3이고 내 멘탈은 그대로예요");
        }

        [Test]
        public void TiredOrGoneJuniorsCannotTakeWork()
        {
            TiredMembers(1);
            InboxItem item = Missed(_work, WorkEventKind.ServerOutage);
            var before = Ledger();
            Assert.That(_work.Delegate(item, _work.Team.Members[0].NameIndex), Is.False, "피로 4");
            Assert.That(_work.Delegate(item, 5), Is.False, "없는 팀원");
            Assert.That(Ledger(), Is.EqualTo(before));
            Assert.That(_work.Inbox.Count, Is.EqualTo(1));
        }

        // 맡겨서는 피로가 3까지만 올라요. 3이면 더 못 맡기고 사직서도 안 와요 (결정 663).
        [Test]
        public void DelegationStopsAtThree()
        {
            TeamMember junior = Junior();
            DelegateToLimit(junior);
            InboxItem more = Missed(_work, WorkEventKind.ServerOutage, 9);
            Assert.That(_work.Delegate(more, junior.NameIndex), Is.False, "피로 3");
            Assert.That((junior.Fatigue, _work.Inbox.Count), Is.EqualTo((TeamRules.MaxDelegatedFatigue, 1)));
            Assert.That(_work.ResigningIndex, Is.EqualTo(-1));
        }

        // 3까지 맡긴 후배는 해가 지나 4가 되면 사직서를 한 건 보내요 (결정 663·572).
        [Test]
        public void DelegatedToThreeResignsAfterTheYear()
        {
            TeamMember junior = Junior();
            DelegateToLimit(junior);
            WorkSessionTests.Year(_school, Place.Work);
            WorkSessionTests.SettleWithExam(_work);
            Assert.That(_work.Team.Members.Single(), Is.SameAs(junior));
            Assert.That(_work.Inbox.Count, Is.EqualTo(0));
            Assert.That(_work.Events.TakeAll().Count(e => e.Kind == WorkEventKind.TeamResignation), Is.EqualTo(1));
        }

        private void DelegateToLimit(TeamMember junior)
        {
            for (var i = 0; i < TeamRules.MaxDelegatedFatigue; i++)
            {
                Assert.That(_work.Delegate(Missed(_work, WorkEventKind.ServerOutage, i), junior.NameIndex), Is.True);
            }
        }

        [Test]
        public void ResignationAndFavorCannotBeHandedOver()
        {
            TiredMembers(1);
            TeamMember junior = Junior();
            InboxItem resignation = Missed(_work, WorkEventKind.TeamResignation);
            Assert.That(_work.Delegate(resignation, junior.NameIndex), Is.False);
            Assert.That(_work.AskColleague(resignation), Is.False);
        }

        // E-04: 동료에게 부탁하면 절반을 받고 "동료의 부탁"이 들어와요. 갚기 전에는 다시 부탁하지 못해요.
        [Test]
        public void AskingAColleagueOwesAFavorUntilRepaid()
        {
            var before = Ledger();
            Assert.That(_work.AskColleague(Missed(_work, WorkEventKind.ServerOutage)), Is.True);
            Assert.That(_work.Performance - before.performance, Is.EqualTo(WorkRules.OutageFixPerformance / 2));
            InboxItem favor = _work.Inbox.Items.Single();
            Assert.That((favor.Kind, favor.Day), Is.EqualTo((WorkEventKind.ColleagueFavor, WorkEvents.UnknownDay)),
                "앞 일의 날짜를 부탁한 날처럼 보이지 않아요");
            Assert.That(_work.AskColleague(Missed(_work, WorkEventKind.ForcedOvertime)), Is.False);

            before = Ledger();
            Assert.That(_work.RepayFavor(favor), Is.True);
            before.mental += WorkRules.FavorMental;
            Assert.That(Ledger(), Is.EqualTo(before), "보상이 없어요");
            Assert.That(_work.RepayFavor(favor), Is.False);
            Assert.That(_work.CanAskColleague(_work.Inbox.Items.Single()), Is.True);
        }

        // E-04: 연말 정리와 결산에도 빚은 남고, 그것만으로는 "올해 남은 일"이 뜨지 않아요.
        [Test]
        public void TheFavorSurvivesClearingAndSettlement()
        {
            Assert.That(_work.AskColleague(Missed(_work, WorkEventKind.ServerOutage)), Is.True);
            EndYearWithLeftovers();
            _work.ClearInbox();
            Assert.That(_work.Inbox.Items.Select(i => i.Kind), Is.EqualTo(new[] { WorkEventKind.ColleagueFavor }));
            Assert.That(_work.InboxReviewDue, Is.False);
            WorkSessionTests.SettleWithExam(_work);
            Assert.That(_work.Inbox.Items.Select(i => i.Kind), Is.EqualTo(new[] { WorkEventKind.ColleagueFavor }));
        }

        [Test]
        public void LeavingTheCompanyDropsTheFavor()
        {
            Assert.That(_work.AskColleague(Missed(_work, WorkEventKind.ServerOutage)), Is.True);
            _work.RequestResign();
            EndYearWithLeftovers();
            _work.ClearInbox();
            WorkSessionTests.SettleWithExam(_work);
            Assert.That(_work.Inbox.Count, Is.EqualTo(0));
        }

        [Test]
        public void DelegatedCountRoundTripsAndOldSavesStartAtZero()
        {
            TeamMember junior = Junior();
            Junior();
            _work.Delegate(Missed(_work, WorkEventKind.ServerOutage), junior.NameIndex);
            TeamSaveData save = _work.Team.ToSave();
            Assert.That(Delegated(Json(save)), Is.EqualTo(new[] { 1, 0 }));
            Assert.That(Delegated(Json(save, "members_delegated")), Is.EqualTo(new[] { 0, 0 }), "칸이 없던 세이브");
        }

        // 맡긴 수는 글에만 쓰여서, 길이나 값이 이상해도 판을 버리지 않고 읽을 수 있는 만큼 읽어요.
        [Test]
        public void OddDelegatedCountsNeverLoseTheLife()
        {
            Junior();
            Junior();
            TeamSaveData save = _work.Team.ToSave();
            foreach ((int[] saved, int[] read) in new[]
            {
                (null, new[] { 0, 0 }), (new int[0], new[] { 0, 0 }), (new[] { 3 }, new[] { 3, 0 }),
                (new[] { 1, 2, 3 }, new[] { 1, 2 }), (new[] { -5, 4 }, new[] { 0, 4 }),
            })
            {
                save.members_delegated = saved;
                Assert.That(Delegated(save), Is.EqualTo(read));
            }
        }

        private static int[] Delegated(TeamSaveData save)
        {
            var team = new WorkTeam();
            team.Restore(save);
            return team.Members.Select(member => member.Delegated).ToArray();
        }

        // 게시판 47: 상황 글은 그 일을 끝낼 때마다 다음 것이고, 저장 칸이 없던 세이브는 처음부터예요.
        [Test]
        public void FinishedEventsTurnTheStoryAndRoundTrip()
        {
            TeamMember junior = Junior();
            _work.AcceptOvertime(LateSnack.None);
            _work.DeclineOvertime();
            _work.FinishDeadline(true, LateSnack.None);
            _work.HandleOutage(Missed(_work, WorkEventKind.ServerOutage));
            _work.Delegate(Missed(_work, WorkEventKind.ServerOutage), junior.NameIndex);
            _work.AskColleague(Missed(_work, WorkEventKind.ForcedOvertime));
            WorkEventKind[] kinds =
                { WorkEventKind.ForcedOvertime, WorkEventKind.DeadlineOvertime, WorkEventKind.ServerOutage };
            Assert.That(kinds.Select(_work.TurnsOf), Is.EqualTo(new[] { 3, 1, 2 }));
            Assert.That(kinds.Select(Revive().TurnsOf), Is.EqualTo(new[] { 3, 1, 2 }));
            Assert.That(kinds.Select(Revive("situation_turns").TurnsOf), Is.EqualTo(new[] { 0, 0, 0 }));
            Assert.Throws<ArgumentException>(() => Revive(life => life.situation_turns[0] = -1));
        }

        // 해의 마지막 칸이 끝나면 떠 있거나 줄 서거나 날이 안 된 일이 원래 날짜로 들어오고, 새 해는 빈 채로 시작해요 (게시판 72).
        [Test]
        public void YearEndSweepsLeftoversWithTheirDays()
        {
            EndYearWithLeftovers();
            Assert.That(_work.Inbox.Items.Select(i => (i.Kind, i.Day)), Is.EqualTo(new[]
            {
                (WorkEventKind.ForcedOvertime, 5), (WorkEventKind.ServerOutage, 6),
                (WorkEventKind.DeadlineOvertime, 360),
            }));
            Assert.That(_work.Events.Active, Is.Null);
            Assert.That(_work.Events.Waiting, Is.EqualTo(0));
        }

        [Test]
        public void ReviewIsDueOnlyWhileLeftoversWaitAtYearEnd()
        {
            EndYearWithLeftovers();
            Assert.That(_work.InboxReviewDue, Is.True);
            _work.ClearInbox();
            Assert.That(_work.InboxReviewDue, Is.False);
            WorkSessionTests.SettleWithExam(_work);
            Assert.That(_work.Inbox.Count, Is.EqualTo(0));
        }

        // 떠 있는 야근, 줄 선 장애·소문, 날이 안 된 마감을 남기고 한 해를 끝내요.
        private void EndYearWithLeftovers()
        {
            for (var slot = 0; slot < GameCalendar.SlotsPerYear - 1; slot++)
            {
                WorkSessionTests.Slot(_school, Place.Work);
            }

            _work.Events.Schedule(WorkEventKind.ForcedOvertime, 5);
            _work.Events.Schedule(WorkEventKind.ServerOutage, 6);
            _work.Events.Schedule(WorkEventKind.StockRumor, 7);
            _work.Events.Schedule(WorkEventKind.DeadlineOvertime, 360);
            _work.Events.PassDay(10, true);
            Assert.That(_work.InboxReviewDue, Is.False);
            WorkSessionTests.Slot(_school, Place.Work);
        }

        [Test]
        public void LeavingTheCompanyEmptiesTheInbox()
        {
            for (var year = 0; year < WorkRules.TransferMinYears; year++)
            {
                WorkSessionTests.Year(_school, Place.Work);
                WorkSessionTests.SettleWithExam(_work);
            }

            Missed(_work, WorkEventKind.ForcedOvertime);
            _work.BeginTransfer();
            _work.ChangeCompany(WorkSessionTests.Start(Career.Office, 4, "A"));
            Assert.That(_work.Inbox.Count, Is.EqualTo(0), "이직");

            Missed(_work, WorkEventKind.ForcedOvertime);
            _work.RequestResign();
            WorkSessionTests.Year(_school, Place.Work);
            WorkSessionTests.SettleWithExam(_work);
            Assert.That(_work.Resigned, Is.True);
            Assert.That(_work.Inbox.Count, Is.EqualTo(0), "사직 (정년도 같은 결산이에요)");
        }

        // ---- 저장 ----

        private static T Json<T>(T data, params string[] without)
        {
            string json = JsonUtility.ToJson(data);
            foreach (string key in without)
            {
                string left = Regex.Replace(json, $",?\"{key}\":(\\[[^\\]]*\\]|-?[0-9.]+)", string.Empty);
                Assert.That(left, Is.Not.EqualTo(json), key + " 칸을 뺐어요");
                json = left;
            }

            return JsonUtility.FromJson<T>(json);
        }

        private WorkSession Revive(params string[] without) => Revive(life => { }, without);

        private WorkSession Revive(Action<WorkLifeSaveData> change, params string[] without)
        {
            var career = new CareerData();
            var life = new WorkLifeSaveData();
            var dev = new DevSaveData();
            _work.ToSave(career, life, dev);
            life = Json(life, without);
            change(life);
            var school = new SchoolLifeSession(
                TestData.Choices(), TestData.Schools(), TestData.Rules(), new FakeRandom());
            school.Restore(_school.ToSave());
            school.RestoreSlot(_school.ToSlotSave());
            var work = new WorkSession(school, WorkStart.From(_work.StartToSave()), new LoanLedger());
            work.Restore(career, life, dev);
            return work;
        }

        [Test]
        public void InboxRoundTrips()
        {
            Missed(_work, WorkEventKind.ServerOutage, 200);
            Missed(_work, WorkEventKind.ForcedOvertime, 3);
            Missed(_work, WorkEventKind.DeadlineOvertime, WorkEvents.UnknownDay);
            Assert.That(Revive().Inbox.Items.Select(i => (i.Kind, i.Day, i.Assignee)),
                Is.EqualTo(_work.Inbox.Items.Select(i => (i.Kind, i.Day, i.Assignee))));
        }

        // 동료의 부탁이 든 업무함도 그대로 이어지고, 이어 한 뒤에도 갚기 전에는 부탁하지 못해요 (E-04).
        [Test]
        public void TheOwedFavorRoundTrips()
        {
            Assert.That(_work.AskColleague(Missed(_work, WorkEventKind.ServerOutage, 200)), Is.True);
            Missed(_work, WorkEventKind.ForcedOvertime, 3);
            WorkSession revived = Revive();
            Assert.That(revived.Inbox.Items.Select(i => (i.Kind, i.Day)), Is.EqualTo(new[]
            {
                (WorkEventKind.ColleagueFavor, WorkEvents.UnknownDay), (WorkEventKind.ForcedOvertime, 3),
            }));
            Assert.That(revived.CanAskColleague(revived.Inbox.Items[1]), Is.False);
            Assert.That(revived.RepayFavor(revived.Inbox.Items[0]), Is.True);
            Assert.That(revived.CanAskColleague(revived.Inbox.Items[0]), Is.True);
        }

        // 업무함 칸이 없던 세이브는 빈 업무함으로 되살아나요 (되살리기가 실패하면 인생을 통째로 잃어요).
        [Test]
        public void OldSaveWithoutInboxRestoresEmpty()
        {
            Missed(_work, WorkEventKind.ForcedOvertime);
            WorkSession old = Revive("inbox_kinds", "inbox_days", "inbox_assignees");
            Assert.That(old.Inbox.Count, Is.EqualTo(0));
            Assert.That(old.Performance, Is.EqualTo(_work.Performance));
        }

        [Test]
        public void BadInboxIsReported()
        {
            Missed(_work, WorkEventKind.ForcedOvertime);
            foreach (Action<WorkLifeSaveData> spoil in new Action<WorkLifeSaveData>[]
            {
                l => l.inbox_kinds[0] = 99, l => l.inbox_days[0] = 365, l => l.inbox_days.Add(1),
                l => l.inbox_assignees[0] = -2, l => l.inbox_assignees.Clear(),
            })
            {
                Assert.Throws<ArgumentException>(() => Revive(spoil));
            }
        }

        // 줄 선 사건과 떠 있는 사건의 날이 없던 세이브도 되살아나고, 날은 모르는 날이에요.
        [Test]
        public void OldEventsWithoutDaysRestore()
        {
            _work.Events.Schedule(WorkEventKind.ForcedOvertime, 3);
            _work.Events.Schedule(WorkEventKind.ServerOutage, 4);
            _work.Events.PassDay(10, true);
            WorkEventsSaveData saved = _work.Events.ToSave();
            var kept = new WorkEvents();
            kept.Restore(Json(saved));
            Assert.That(kept.TakeAll().ConvertAll(e => e.Day), Is.EqualTo(new[] { 3, 4 }));

            var old = new WorkEvents();
            old.Restore(Json(saved, "queue_days", "active_day"));
            List<WorkEvent> left = old.TakeAll();
            Assert.That(left.ConvertAll(e => e.Kind), Is.EqualTo(new[]
                { WorkEventKind.ForcedOvertime, WorkEventKind.ServerOutage }));
            Assert.That(left.ConvertAll(e => e.Day), Has.All.EqualTo(WorkEvents.UnknownDay));
        }
    }
}
