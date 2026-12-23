using System.Collections.Generic;
using System.Linq;
using NthLife.Core;
using NthLife.Life;
using NthLife.Tests;
using NUnit.Framework;

namespace NthLife.UI.Tests
{
    /// <summary>
    /// 팀 카드 흐름: 사원은 고용이 닫히고, 대리는 고용하고, 과장은 부서를 돌리고, 장비를 사고, 이직하면 비고, 카드가 8개를 안
    /// 넘어요 (구현계획_팀부서장비 Task 5, 결정 561~568). 카드는 발표자로, 컨트롤러 이음(회사 카드 [팀], 의자 쉬기 덤 다시 넣기)은
    /// 장면 빌더의 컨트롤러를 반사로 돌려 봐요. 문구는 모두 초안이에요.
    /// </summary>
    public sealed class TeamFlowTests
    {
        private const long Rich = 100_000_000L;

        private static WorkCardData Card(WorkPlay play, List<string> log = null)
        {
            log = log ?? new List<string>();
            return TeamPresenter.Card(play.Work, () => log.Add("hire"), i => log.Add("cycle" + i),
                e => log.Add("buy" + e), () => log.Add("close"));
        }

        private static CardButton ButtonOf(WorkCardData card, string startsWith) =>
            card.Buttons.First(b => b.Label.StartsWith(startsWith));

        private static WorkPlay RichAt(int level)
        {
            WorkPlay play = WorkPlay.AtLevel(level);
            play.School.AddMoney(Rich);
            return play;
        }

        [Test]
        public void ClerkCannotHireAndSeesWhy()
        {
            WorkPlay play = WorkPlay.Begin();
            play.School.AddMoney(Rich);
            WorkCardData card = Card(play);
            CardButton hire = ButtonOf(card, "고용");
            Assert.That(hire.Enabled, Is.False);
            Assert.That(hire.Label, Is.EqualTo("고용 불가 · 직급 부족"));
            Assert.That(card.Title, Is.EqualTo("우리 팀"));
            Assert.That(card.Message, Does.Contain("고용은 대리부터 할 수 있어요"));
            Assert.That(card.Message, Does.StartWith("팀원 없음 · 해 시작 실적 0"));
        }

        [Test]
        public void ReasonFollowsFullAndPoor()
        {
            WorkPlay play = RichAt(2);
            for (var i = 0; i < TeamRules.MaxMembers; i++)
            {
                Assert.That(play.Work.Hire(), Is.True);
            }

            Assert.That(ButtonOf(Card(play), "고용").Label, Is.EqualTo("고용 불가 · 팀원 가득"));
            WorkPlay poor = WorkPlay.AtLevel(2);
            poor.School.AddMoney(-poor.School.Money);
            WorkCardData broke = Card(poor);
            Assert.That(ButtonOf(broke, "고용").Label, Is.EqualTo("고용 불가 · 돈 부족"));
            Assert.That(broke.Message, Does.Contain("고용 비용 " + UiText.Money(poor.Work.HireCost)));
        }

        [Test]
        public void SeniorHireChangesMoneyPerformanceAndCard()
        {
            WorkPlay play = RichAt(2);
            long money = play.School.Money;
            int performance = play.Work.Performance;
            var log = new List<string>();
            WorkCardData before = Card(play, log);
            Assert.That(ButtonOf(before, "고용").Enabled, Is.True);
            Assert.That(before.Message, Does.Contain("해 시작 실적 0"));
            Assert.That(ButtonOf(before, "고용").Label, Is.EqualTo("고용 · " + UiText.Money(play.Work.HireCost)));

            Assert.That(play.Work.Hire(), Is.True); // 컨트롤러 [고용]이 하는 일
            WorkCardData after = Card(play);

            Assert.That(money - play.School.Money, Is.EqualTo(play.Work.HireCost));
            Assert.That(play.Work.Performance, Is.EqualTo(performance + TeamRules.MemberPerformance));
            string head = $"팀원 1/{TeamRules.MaxMembers}명 · 해 시작 실적 +{TeamRules.MemberPerformance}";
            Assert.That(after.Message, Does.StartWith(head));
            string member = play.Work.Team.Members[0].Name;
            Assert.That(after.Buttons.Select(b => b.Label), Does.Contain($"{member} · 부서는 과장부터 › 피로 0"));
            Assert.That(ButtonOf(after, play.Work.Team.Members[0].Name).Enabled, Is.False, "부서는 3단계부터");
            ButtonOf(before, "고용").Click();
            Assert.That(log, Is.EqualTo(new[] { "hire" }));
        }

        [Test]
        public void ManagerPicksDeptOnceAYear()
        {
            WorkPlay play = RichAt(3);
            play.Work.Hire();
            var log = new List<string>();
            CardButton member = ButtonOf(Card(play, log), play.Work.Team.Members[0].Name);
            Assert.That(member.Enabled, Is.True);
            member.Click();
            Assert.That(log, Is.EqualTo(new[] { "cycle0" }));
            Assert.That(Card(play).Message, Does.Not.Contain("부서는"));

            Assert.That(Enabled(PickDept(play)), Is.EqualTo(new[] { "기획", "개발", "영업", "뒤로" }));
            Assert.That(play.Work.Assign(0, Dept.Planning), Is.True);
            Assert.That(Enabled(PickDept(play)), Is.EqualTo(new[] { "개발", "영업", "뒤로" }), "처음 정하기는 안 세요");
            Assert.That(play.Work.Assign(0, Dept.Dev), Is.True);
            WorkCardData done = PickDept(play);
            Assert.That(Enabled(done), Is.EqualTo(new[] { "뒤로" }));
            Assert.That(done.Message, Is.EqualTo("올해는 이미 한 번 바꿨어요\n내년에 다시 바꿀 수 있어요"));
        }

        private static WorkCardData PickDept(WorkPlay play) =>
            TeamPresenter.PickDept(play.Work, 0, dept => { }, () => { });

        private static string[] Enabled(WorkCardData card) =>
            card.Buttons.Where(button => button.Enabled).Select(button => button.Label).ToArray();

        [Test]
        public void DevMemberRaisesStartBonusInCard()
        {
            WorkPlay play = RichAt(3);
            play.Work.Hire();
            play.Work.Assign(0, Dept.Dev);
            WorkCardData card = Card(play);
            Assert.That(card.Message, Does.Contain($"해 시작 실적 +{TeamRules.DevPerformance}"));
            string member = play.Work.Team.Members[0].Name;
            Assert.That(card.Buttons.Select(b => b.Label), Does.Contain($"{member} · 개발 › 피로 0"));
        }

        [Test]
        public void BoughtEquipmentShowsDoneAndChairAddsRest()
        {
            WorkPlay play = WorkPlay.Begin();
            play.School.AddMoney(Rich);
            var finance = new FinanceSession(play.School, new FakeRandom(Enumerable.Repeat(0.5, 21).ToArray()));
            int rest = play.School.RecoveryBonusPercent;
            Assert.That(play.Work.Buy(Equipment.Monitor), Is.True);
            Assert.That(play.Work.Buy(Equipment.Chair), Is.True);
            finance.SetTeamRestPercent(play.Work.TeamChairPercent);

            WorkCardData card = Card(play);
            Assert.That(ButtonOf(card, "듀얼 모니터").Label, Is.EqualTo("듀얼 모니터 · 산 것"));
            Assert.That(ButtonOf(card, "인체공학 의자").Label, Is.EqualTo("인체공학 의자 · 산 것"));
            Assert.That(ButtonOf(card, "듀얼 모니터").Enabled || ButtonOf(card, "인체공학 의자").Enabled, Is.False);
            Assert.That(ButtonOf(card, "커피머신").Enabled, Is.True);
            Assert.That(card.Message, Does.Contain("듀얼 모니터 ✓ · 의자 ✓ · 커피머신"));
            Assert.That(card.Message, Does.Contain($"해 시작 실적 +{TeamRules.MonitorPerformance}"));
            Assert.That(play.School.RecoveryBonusPercent, Is.EqualTo(rest + TeamRules.ChairRestPercent));
        }

        [Test]
        public void EquipmentBlockedWhenPoor()
        {
            WorkPlay play = WorkPlay.Begin();
            play.School.AddMoney(-play.School.Money);
            WorkCardData card = Card(play);
            Assert.That(ButtonOf(card, "커피머신").Enabled, Is.False);
            string price = UiText.Money(play.Work.EquipmentCost(Equipment.Coffee));
            Assert.That(ButtonOf(card, "커피머신").Label, Is.EqualTo("커피머신 · " + price));
        }

        [Test]
        public void TransferEmptiesTeamCardAndChair()
        {
            WorkPlay play = RichAt(2);
            var finance = new FinanceSession(play.School, new FakeRandom(Enumerable.Repeat(0.5, 21).ToArray()));
            int rest = play.School.RecoveryBonusPercent;
            play.Work.Hire();
            play.Work.Buy(Equipment.Chair);
            finance.SetTeamRestPercent(play.Work.TeamChairPercent);
            Assert.That(play.School.RecoveryBonusPercent, Is.EqualTo(rest + TeamRules.ChairRestPercent));

            play.MoveToBrightLabs();
            finance.SetTeamRestPercent(play.Work.TeamChairPercent); // 컨트롤러 SyncTeamRest가 하는 일

            WorkCardData card = Card(play);
            Assert.That(card.Message, Does.StartWith("팀원 없음"));
            Assert.That(card.Message, Does.Contain("듀얼 모니터 · 의자 · 커피머신"));
            Assert.That(card.Buttons.Select(b => b.Label).Any(l => l.EndsWith("산 것")), Is.False);
            Assert.That(play.School.RecoveryBonusPercent, Is.EqualTo(rest));
        }

        [Test]
        public void MemberButtonShowsFatigueAndStaysWithinEightButtons()
        {
            WorkPlay play = RichAt(3);
            for (var i = 0; i < TeamRules.MaxMembers; i++)
            {
                play.Work.Hire();
            }

            play.Work.Team.EndYear();
            play.Work.Team.EndYear();
            WorkCardData card = Card(play);
            string name = play.Work.Team.Members[1].Name;
            Assert.That(card.Buttons.Select(b => b.Label), Does.Contain($"{name} · 부서 없음 › 피로 2"));
            Assert.That(card.Buttons.Count, Is.EqualTo(WorkCardData.MaxButtons));
        }

        [Test]
        public void EquipmentLineUsesTheSharedNames()
        {
            WorkPlay play = RichAt(2);
            play.Work.Buy(Equipment.Chair);
            string line = Card(play).Message.Split('\n')[1];
            Assert.That(line, Is.EqualTo(
                $"{UiText.EquipmentName(Equipment.Monitor, true)} · {UiText.EquipmentName(Equipment.Chair, true)} ✓"
                + $" · {UiText.EquipmentName(Equipment.Coffee, true)}"));
        }

        [Test]
        public void HireReasonSaysNotEmployedAfterResigning()
        {
            WorkPlay play = WorkPlay.Tenured(1);
            play.School.AddMoney(Rich);
            play.Work.RequestResign();
            play.Year();
            Assert.That(play.Work.Settle().Resigned, Is.True);
            Assert.That(ButtonOf(Card(play), "고용").Label, Is.EqualTo("고용 불가 · 재직 아님"));
        }

        [Test]
        public void ResignationCardShowsNameChoicesAndCosts()
        {
            var log = new List<string>();
            WorkCardData card = WorkEventPresenter.Resignation(
                "민지", true, 1_500_000L, () => log.Add("talk"), () => log.Add("party"));
            Assert.That(card.Title, Is.EqualTo("사직서 도착!"));
            Assert.That(card.Message, Does.Contain("민지"));
            Assert.That(card.Message, Does.Contain($"멘탈 {UiText.Signed(TeamRules.InterviewMental)}"));
            Assert.That(card.Message, Does.Contain($"평판 {UiText.Signed(TeamRules.FarewellReputation)}"));
            Assert.That(card.Buttons.Select(b => b.Label), Is.EqualTo(new[] { "면담 · 멘탈 −8", "송별회 · ₩ 1,500,000" }));
            card.Buttons.ForEach(b => b.Click());
            Assert.That(log, Is.EqualTo(new[] { "talk", "party" }));
        }

        [Test]
        public void ResignationFarewellClosesWithReasonWhenPoor()
        {
            WorkCardData card = WorkEventPresenter.Resignation("준호", false, 900_000L, () => { }, () => { });
            Assert.That(card.Buttons[0].Enabled, Is.True);
            Assert.That(card.Buttons[1].Enabled, Is.False);
            Assert.That(card.Buttons[1].Label, Is.EqualTo("송별회 불가 · 돈 부족"));
        }

        // 게시판 74: 사직서 글은 쌓인 까닭(맡긴 일, 부서)에 따라 세 가지예요.
        [Test]
        public void ResignationReasonFollowsWhatPiledUp()
        {
            var idle = new TeamMember(0);
            var busy = new TeamMember(1, Dept.Dev);
            var team = new WorkTeam();
            team.Hire();
            team.Delegate(0);
            string[] reasons = new[] { idle, busy, team.Members[0] }.Select(UiText.ResignReason).ToArray();
            Assert.That(reasons.Distinct().Count(), Is.EqualTo(3));
            Assert.That(reasons[1], Does.Contain("개발"));
            Assert.That(reasons[2], Does.Contain("1건"));
            WorkCardData card = WorkEventPresenter.Resignation(
                "민지", true, 1000, () => { }, () => { }, null, reasons[2]);
            Assert.That(card.Message, Does.Contain(reasons[2]));
        }

        [Test]
        public void CardNeverExceedsMaxButtons()
        {
            WorkPlay play = RichAt(3);
            Assert.That(Card(play).Buttons.Count, Is.EqualTo(5), "고용 + 장비 3 + 닫기");
            for (var i = 0; i < TeamRules.MaxMembers; i++)
            {
                play.Work.Hire();
            }

            WorkCardData card = Card(play);
            Assert.That(card.Buttons.Count, Is.EqualTo(WorkCardData.MaxButtons));
            Assert.That(card.Buttons.Last().Label, Is.EqualTo("닫기"));
        }

        // ---- 컨트롤러 이음 (장면 빌더의 컨트롤러를 반사로 돌려요) ----

        private static TownRig WorkRig(out JobPlay jobs, out WorkSession work)
        {
            jobs = EndingFlowTests.Hired(out work);
            TownRig rig = EndingFlowTests.Rig(jobs, work);
            jobs.School.AddMoney(Rich);
            return rig;
        }

        [Test]
        public void CompanyCardOpensTeamCardAndBackAndChairApplies()
        {
            using (TownRig rig = WorkRig(out JobPlay jobs, out WorkSession work))
            {
                int rest = jobs.School.RecoveryBonusPercent;
                rig.Call("OpenCompanyCard");
                Assert.That(EndingFlowTests.Buttons(rig), Does.Contain("팀"));
                EndingFlowTests.Click(rig, "팀");
                Assert.That(EndingFlowTests.Title(rig), Is.EqualTo("우리 팀"));
                string chair = "인체공학 의자 · " + UiText.Money(work.EquipmentCost(Equipment.Chair));
                EndingFlowTests.Click(rig, chair);

                Assert.That(work.Team.Has(Equipment.Chair), Is.True);
                Assert.That(EndingFlowTests.Buttons(rig), Does.Contain("인체공학 의자 · 산 것"), "카드를 다시 그려요");
                Assert.That(jobs.School.RecoveryBonusPercent, Is.EqualTo(rest + TeamRules.ChairRestPercent));
                EndingFlowTests.Click(rig, "닫기");
                Assert.That(EndingFlowTests.Title(rig), Does.Contain("급"), "회사 카드로 돌아와요");
            }
        }

        // 실제 버튼 클릭: [고용]은 돈을 내고 카드를 다시 그리고, 팀원 버튼은 부서를 돌려요 (컨트롤러 OnHire·OnAssignCycle).
        [Test]
        public void HireAndAssignClicksGoThroughTheController()
        {
            JobPlay jobs = EndingFlowTests.Ceo(out WorkSession work);
            using (TownRig rig = EndingFlowTests.Rig(jobs, work))
            {
                jobs.School.AddMoney(Rich);
                long money = jobs.School.Money;
                rig.Call("OpenCompanyCard");
                EndingFlowTests.Click(rig, "팀");
                EndingFlowTests.Click(rig, "고용 · " + UiText.Money(work.HireCost));
                AskThenCancel(rig, jobs, work);
                EndingFlowTests.Click(rig, "고용 · " + UiText.Money(work.HireCost));
                EndingFlowTests.Click(rig, "뽑기");

                Assert.That(work.Team.Members.Count, Is.EqualTo(1));
                Assert.That(money - jobs.School.Money, Is.EqualTo(TeamRules.HireCost(work.MonthlyPay)));
                Assert.That(EndingFlowTests.Message(rig), Does.StartWith($"팀원 1/{TeamRules.MaxMembers}명"));
                string name = work.Team.Members[0].Name;
                EndingFlowTests.Click(rig, $"{name} · 부서 없음 › 피로 0");
                EndingFlowTests.Click(rig, "기획");
                Assert.That(work.Team.Members[0].Dept, Is.EqualTo(Dept.Planning));
                Assert.That(EndingFlowTests.Buttons(rig), Does.Contain($"{name} · 기획 › 피로 0"), "카드를 다시 그려요");
            }
        }

        // 게시판 74: [고용]은 먼저 돈이 얼마 드는지 묻고, [그만두기]면 아무것도 안 바뀌어요.
        private static void AskThenCancel(TownRig rig, JobPlay jobs, WorkSession work)
        {
            long money = jobs.School.Money;
            Assert.That(EndingFlowTests.Title(rig), Is.EqualTo("팀원을 뽑을까요?"));
            Assert.That(EndingFlowTests.Message(rig),
                Is.EqualTo($"월급 {TeamRules.HireMonths}달치 {UiText.Money(work.HireCost)}이 들어요"));
            EndingFlowTests.Click(rig, "그만두기");
            Assert.That(work.Team.Members.Count, Is.EqualTo(0));
            Assert.That(jobs.School.Money, Is.EqualTo(money));
        }

        [Test]
        public void ResignedYearEndClearsChairInFinance()
        {
            using (TownRig rig = WorkRig(out JobPlay jobs, out WorkSession work))
            {
                int rest = jobs.School.RecoveryBonusPercent;
                Assert.That(work.Buy(Equipment.Chair), Is.True);
                rig.Call("SyncTeamRest");
                Assert.That(jobs.School.RecoveryBonusPercent, Is.EqualTo(rest + TeamRules.ChairRestPercent));

                work.RequestResign();
                EndingFlowTests.SettleYear(rig, jobs);

                Assert.That(work.Resigned, Is.True);
                Assert.That(work.TeamChairPercent, Is.EqualTo(0));
                Assert.That(rig.Get<FinanceSession>("_finance").TeamRestPercent, Is.EqualTo(0));
                Assert.That(jobs.School.RecoveryBonusPercent, Is.EqualTo(rest));
            }
        }

        // 정년퇴직 결산 뒤에는 팀이 비고 쉬기 덤이 의자 없는 값으로 돌아와요 (결정 571). 노후는 같은 돈 세션을 써요.
        [Test]
        public void RetirementYearEndClearsChairInFinance()
        {
            JobPlay jobs = EndingFlowTests.Hired(out WorkSession work, 59);
            using (TownRig rig = EndingFlowTests.Rig(jobs, work))
            {
                jobs.School.AddMoney(Rich);
                int rest = jobs.School.RecoveryBonusPercent;
                Assert.That(work.Buy(Equipment.Chair), Is.True);
                rig.Call("SyncTeamRest");
                Assert.That(jobs.School.RecoveryBonusPercent, Is.EqualTo(rest + TeamRules.ChairRestPercent));

                EndingFlowTests.SettleYear(rig, jobs);

                Assert.That(work.IsRetired, Is.True);
                Assert.That(work.Team.Has(Equipment.Chair), Is.False);
                Assert.That(rig.Get<FinanceSession>("_finance").TeamRestPercent, Is.EqualTo(0));
                Assert.That(jobs.School.RecoveryBonusPercent, Is.EqualTo(rest));
            }
        }

        [Test]
        public void ChairComesBackAfterResume()
        {
            using (TownRig saved = WorkRig(out JobPlay jobs, out WorkSession work))
            {
                work.Buy(Equipment.Chair);
                saved.Call("SyncTeamRest");
                saved.Call("SaveLife");
                using (TownRig resumed = TownRig.Resumed(saved.Files))
                {
                    var back = resumed.Get<WorkSession>("_work");
                    Assert.That(back.Team.Has(Equipment.Chair), Is.True);
                    Assert.That(resumed.Get<FinanceSession>("_finance").TeamRestPercent,
                        Is.EqualTo(TeamRules.ChairRestPercent));
                }
            }
        }
    }
}
