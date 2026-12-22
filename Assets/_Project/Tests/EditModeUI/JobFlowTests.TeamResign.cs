using System.Linq;
using NthLife.Core;
using NthLife.Gauges;
using NthLife.Life;
using NUnit.Framework;

namespace NthLife.UI.Tests
{
    /// <summary>
    /// 팀원 사직서 말풍선을 컨트롤러에 이어요 (구현계획_팀부서장비 Task 7, 결정 565·572): 말풍선을 누르면 사직서 카드가 뜨고,
    /// [면담]·[송별회]가 일하고, 놓치면 업무함에 쌓이고, 꺼도 같은 카드예요. 이직·재입사는 의자 쉬기 덤을 비워요 (Task 5 남은 시험).
    /// </summary>
    public sealed partial class JobFlowTests
    {
        private const long TeamRich = 100_000_000L;

        // 일하는 판의 팀에 피로가 가득 찬 팀원 count명을 들이고 사직서 말풍선 하나를 띄워요.
        private static TownRig ResigningRig(int count = 1)
        {
            TownRig rig = WorkingRig();
            WorkSession work = rig.Get<WorkSession>("_work");
            rig.Session.AddMoney(TeamRich);
            for (var i = 0; i < count; i++)
            {
                work.Team.Hire();
            }

            for (var year = 0; year < TeamRules.FatigueMax; year++)
            {
                work.Team.EndYear();
            }

            ShowEventBubble(rig, WorkEventKind.TeamResignation);
            return rig;
        }

        private static WorkSession WorkOf(TownRig rig) => rig.Get<WorkSession>("_work");

        [Test]
        public void ResignationBubbleOpensTheCardWithNameAndTwoChoices()
        {
            using (TownRig rig = ResigningRig())
            {
                Assert.That((bool)rig.Call("ClaimWorkEvent"), Is.True);
                WorkSession work = WorkOf(rig);
                Assert.That(EndingFlowTests.Title(rig), Is.EqualTo("사직서 도착!"));
                Assert.That(EndingFlowTests.Message(rig), Does.Contain(work.Team.Members[0].Name));
                Assert.That(EndingFlowTests.Buttons(rig), Is.EqualTo(new[]
                {
                    "면담 · 멘탈 −8", "송별회 · " + UiText.Money(work.FarewellCost),
                }));
                Assert.That(rig.Get<int>("_claimedEvent"), Is.EqualTo((int)WorkEventKind.TeamResignation));
            }
        }

        [Test]
        public void InterviewClickChangesMentalAndFatigueAndClosesTheCard()
        {
            using (TownRig rig = ResigningRig())
            {
                WorkSession work = WorkOf(rig);
                int mental = rig.Session.Gauges.Get(GaugeType.Mental);
                rig.Call("ClaimWorkEvent");
                EndingFlowTests.Click(rig, "면담 · 멘탈 −8");
                Assert.That(rig.Session.Gauges.Get(GaugeType.Mental) - mental, Is.EqualTo(TeamRules.InterviewMental));
                int fatigue = TeamRules.FatigueMax + TeamRules.InterviewFatigue;
                Assert.That(work.Team.Members[0].Fatigue, Is.EqualTo(fatigue));
                Assert.That(work.Team.Members.Count, Is.EqualTo(1));
                Assert.That(CardTitle(rig), Is.Null, "카드가 닫혔어요");
                Assert.That(rig.Get<int>("_claimedEvent"), Is.EqualTo(-1));
            }
        }

        [Test]
        public void FarewellClickPaysRaisesReputationAndMemberLeaves()
        {
            using (TownRig rig = ResigningRig(2))
            {
                WorkSession work = WorkOf(rig);
                long money = rig.Session.Money;
                int reputation = work.Reputation;
                rig.Call("ClaimWorkEvent");
                EndingFlowTests.Click(rig, "송별회 · " + UiText.Money(work.FarewellCost));
                Assert.That(money - rig.Session.Money, Is.EqualTo(TeamRules.FarewellCost(work.MonthlyPay)));
                Assert.That(work.Reputation, Is.EqualTo(reputation + TeamRules.FarewellReputation));
                Assert.That(work.Team.Members.Count, Is.EqualTo(1));
                Assert.That(CardTitle(rig), Is.Null);
            }
        }

        [Test]
        public void FarewellIsClosedWithAReasonWhenMoneyIsShort()
        {
            using (TownRig rig = ResigningRig())
            {
                rig.Session.AddMoney(-rig.Session.Money);
                rig.Call("ClaimWorkEvent");
                Assert.That(EndingFlowTests.Buttons(rig), Does.Contain("송별회 불가 · 돈 부족"));
                Assert.That(EndingFlowTests.Buttons(rig), Does.Contain("면담 · 멘탈 −8"));
            }
        }

        // 놓친 사직서는 업무함에 쌓이고 팀원은 그대로예요. 연말까지 답이 없으면 떠나요 (D-05, 결정 572를 580이 바꿨어요).
        [Test]
        public void MissedResignationWaitsInTheInbox()
        {
            using (TownRig rig = ResigningRig(2))
            {
                WorkSession work = WorkOf(rig);
                long money = rig.Session.Money;
                rig.Call("TickWorkEvents", WorkEvents.LifeSeconds);
                Assert.That(work.Team.Members.Count, Is.EqualTo(2));
                Assert.That(work.Inbox.Items.Single().Kind, Is.EqualTo(WorkEventKind.TeamResignation));
                Assert.That(rig.Map.FloatText, Is.EqualTo(UiText.WorkEventMissed(WorkEventKind.TeamResignation)));
                Assert.That(rig.Session.Money, Is.EqualTo(money));
            }
        }

        [Test]
        public void StaleBubbleAfterTheTeamIsGoneShowsNoCardAndNoFloat()
        {
            using (TownRig rig = ResigningRig())
            {
                WorkOf(rig).Team.Clear(); // 이직·사직으로 팀이 비었어요
                Assert.That((bool)rig.Call("ClaimWorkEvent"), Is.True);
                Assert.That(CardTitle(rig), Is.Null, "카드가 없어요");
                Assert.That(rig.Get<int>("_claimedEvent"), Is.EqualTo(-1));

                ShowEventBubble(rig, WorkEventKind.TeamResignation);
                rig.Call("TickWorkEvents", WorkEvents.LifeSeconds);
                Assert.That(WorkOf(rig).Events.Active, Is.Null, "사건이 실제로 놓쳐졌어요");
                Assert.That(WorkOf(rig).Inbox.Count, Is.EqualTo(0));
                Assert.That(rig.Map.FloatText ?? string.Empty, Does.Not.Contain("업무함"));
            }
        }

        [Test]
        public void ResignationCardComesBackAfterResume()
        {
            using (TownRig saved = ResigningRig())
            {
                saved.Call("ClaimWorkEvent");
                string title = CardTitle(saved);
                using (TownRig resumed = TownRig.Resumed(saved.Files))
                {
                    Assert.That(CardTitle(resumed), Is.EqualTo(title));
                    Assert.That(WorkOf(resumed).ResigningIndex, Is.EqualTo(0));
                    Assert.That(resumed.Get<int>("_claimedEvent"), Is.EqualTo((int)WorkEventKind.TeamResignation));
                    Assert.That(WorkOf(resumed).Events.Active, Is.Null, "사건이 다시 나오지 않아요");
                }
            }
        }

        [Test]
        public void ResumeWithTheMemberAlreadyGoneShowsNoCard()
        {
            using (TownRig saved = ResigningRig())
            {
                saved.Call("ClaimWorkEvent");
                WorkOf(saved).MissResignation();
                saved.Call("SaveLife");
                using (TownRig resumed = TownRig.Resumed(saved.Files))
                {
                    Assert.That(CardTitle(resumed), Is.Null);
                    Assert.That(resumed.Get<int>("_claimedEvent"), Is.EqualTo(-1));
                }
            }
        }

        // 이직하면 팀이 비어서 돈 세션의 의자 덤도 0으로 돌아와요 (OnTransferHired의 SyncTeamRest).
        [Test]
        public void TransferHireClearsTheChairBonusInFinance()
        {
            JobPlay jobs = JobPlay.HighSchoolOnly("female");
            using (TownRig rig = TransferApplied(jobs))
            {
                FinanceSession finance = AttachFinanceWithChair(rig, jobs);
                jobs.AnswerAll(jobs.Job.Current.Interview, true);
                Assert.That(jobs.Job.Decide().Hired, Is.True);
                rig.Call("OnTransferHired");
                Assert.That(WorkOf(rig).Team.Has(Equipment.Chair), Is.False);
                Assert.That(finance.TeamRestPercent, Is.EqualTo(0));
            }
        }

        // 사직 뒤 재입사하면 돈 세션의 의자 덤도 0이에요 (OnRejoinHired의 SyncTeamRest). 앞 단계가 안 비운 값을 일부러 남겨요.
        [Test]
        public void RejoinHireClearsTheChairBonusInFinance()
        {
            JobPlay jobs = RejoinHiredPlay(out WorkSession work);
            using (TownRig rig = TownRig.WithPlay(jobs, work))
            {
                var finance = new FinanceSession(jobs.School, new SystemRandom(1));
                rig.Call("AttachFinance", finance);
                finance.SetTeamRestPercent(TeamRules.ChairRestPercent);
                rig.Call("OnRejoinHired");
                Assert.That(finance.TeamRestPercent, Is.EqualTo(0));
            }
        }

        private static FinanceSession AttachFinanceWithChair(TownRig rig, JobPlay jobs)
        {
            var finance = new FinanceSession(jobs.School, new SystemRandom(1));
            rig.Call("AttachFinance", finance);
            jobs.School.AddMoney(TeamRich);
            Assert.That(WorkOf(rig).Buy(Equipment.Chair), Is.True);
            rig.Call("SyncTeamRest");
            Assert.That(finance.TeamRestPercent, Is.EqualTo(TeamRules.ChairRestPercent));
            return finance;
        }
    }
}
