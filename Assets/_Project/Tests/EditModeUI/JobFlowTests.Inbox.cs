using System;
using System.Collections.Generic;
using System.Linq;
using NthLife.Core;
using NthLife.Life;
using NthLife.Tests;
using NUnit.Framework;

namespace NthLife.UI.Tests
{
    /// <summary>
    /// 업무함을 화면 단위로 못 박아요 (구현설계_고객게시판 3-2-2·48·72, 결정 580): 놓친 일은 벌점 없이 쌓이고, 해가 끝나면 시험·결산
    /// 앞에서 정리해요.
    /// </summary>
    public sealed partial class JobFlowTests
    {
        private const string YearEndInboxTitle = "올해 남은 일";
        private const int IdleYears = 10;
        private const int IdleFrameLimit = 2000;

        // 아무것도 안 누르고 10년: 배속과 관계없이 해마다 새로 잡은 일(개발자 8건)만 있고 앞 해의 일이 넘어오지 않아요
        // (게시판 72: 고치기 전에는 4배속만 7건이 밀렸어요).
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(4)]
        public void TenIdleYearsCarryNothingOver(int speed)
        {
            int planned = WorkRules.ForcedPerYear + WorkRules.DeadlinePerYear + WorkRules.OutagePerYear;
            var carried = new List<int>();
            WorkPlay play = WorkPlay.Begin(Career.Developer, firstYears: 20, random: new SystemRandom(7));
            using (TownRig rig = TownRig.AtWork(play))
            {
                rig.PressSpeedTo(speed);
                for (var year = 0; year < IdleYears; year++)
                {
                    IdleYear(rig);
                    rig.Call("OnYearEndConfirmed");
                    WorkEvents events = play.Work.Events;
                    carried.Add(events.Waiting + (events.Active != null ? 1 : 0) - planned);
                }
            }

            WorkSession work = play.Work;
            Assert.That((work.BossFavor, work.Reputation, work.LifePointsEarned), Is.EqualTo((WorkRules.StartBossFavor,
                WorkRules.StartReputation, IdleYears * WorkRules.ForcedPerYear)), "배속과 관계없이 벌점 없이 정리해요");
            Assert.That(carried, Has.All.EqualTo(0), "해마다 넘어온 건수: " + string.Join(" ", carried));
        }

        // 결산 카드가 뜰 때까지 아무것도 누르지 않아요 (올해 남은 일은 [모두 정리]).
        private static void IdleYear(TownRig rig)
        {
            for (var i = 0; i < IdleFrameLimit && !YearEndShown(rig); i++)
            {
                rig.Refill();
                if (rig.Map.Walking)
                {
                    rig.StepMap();
                }

                rig.Frame(TownLoop.MaxStep);
                if (CardTitle(rig) == YearEndInboxTitle)
                {
                    ClickCard(rig, "모두 정리");
                }
            }

            Assert.That(YearEndShown(rig), Is.True, "한 해가 끝나요");
        }

        // 겨울 칸까지 지난 판에 그 종류의 사건을 하나씩 남겨 한 해를 끝내요. 첫 승진 심사 해예요.
        private static TownRig YearEndRig(params WorkEventKind[] kinds)
        {
            WorkPlay play = WorkPlay.Begin(firstYears: 1);
            for (var i = 0; i < GameCalendar.WinterSlot; i++)
            {
                play.Slot(Place.Home);
            }

            play.Work.Events.Clear();
            TownRig rig = TownRig.AtWork(play);
            rig.PassDaysUntil(() => rig.Loop.DayIndex == rig.Loop.DaysInSlot - 1);
            foreach (WorkEventKind kind in kinds)
            {
                play.Work.Events.Schedule(kind, 3);
            }

            rig.PassDaysUntil(() => rig.Loop.Slot == null);
            FramesUntil(rig, () => CardTitle(rig) != null);
            return rig;
        }

        private static WorkSession InboxWork(TownRig rig) => rig.Get<WorkSession>("_work");

        // 업무함 정리 → 승진 시험 → 결산 순서이고, [모두 정리]는 벌점이 없어요.
        [Test]
        public void YearEndInboxComesBeforeTheExam()
        {
            using (TownRig rig = YearEndRig(WorkEventKind.ForcedOvertime, WorkEventKind.DeadlineOvertime))
            {
                WorkSession work = InboxWork(rig);
                (int, int, int) before = (work.Performance, work.BossFavor, work.Reputation);
                Assert.That(CardTitle(rig), Is.EqualTo(YearEndInboxTitle));
                Assert.That(CardButtons(rig),
                    Is.EqualTo(new[] { "3월 4일 · 야근 요청", "3월 4일 · 마감 임박", "모두 정리" }));
                ClickCard(rig, "모두 정리");
                Assert.That(CardTitle(rig), Is.EqualTo(ExamTitle));
                Assert.That((work.Performance, work.BossFavor, work.Reputation), Is.EqualTo(before));
                Assert.That(work.LifePoints, Is.EqualTo(WorkRules.ClearedOvertimePoints));
            }
        }

        [Test]
        public void EmptyInboxShowsNoCard()
        {
            using (TownRig rig = YearEndRig())
            {
                Assert.That(CardTitle(rig), Is.EqualTo(ExamTitle), "남은 일이 없으면 바로 시험이에요");
            }
        }

        // [나중에]는 일을 남기고, 하나를 끝내면 남은 목록으로 돌아와요.
        [Test]
        public void LaterKeepsTheItemAndFinishingReturnsToTheList()
        {
            using (TownRig rig = YearEndRig(WorkEventKind.ForcedOvertime, WorkEventKind.DeadlineOvertime))
            {
                WorkSession work = InboxWork(rig);
                ClickCard(rig, "3월 4일 · 야근 요청");
                ClickCard(rig, "나중에");
                Assert.That(work.Inbox.Count, Is.EqualTo(2));
                ClickCard(rig, "3월 4일 · 야근 요청");
                ClickCard(rig, "거절");
                Assert.That(CardTitle(rig), Is.EqualTo(YearEndInboxTitle));
                Assert.That(work.LifePoints, Is.EqualTo(WorkRules.DeclinedOvertimePoints));
            }
        }

        // 마지막 일(탭 연타와 야식까지)을 끝내면 절반을 받고 시험이에요.
        [Test]
        public void FinishingTheLastItemLeadsToTheExam()
        {
            using (TownRig rig = YearEndRig(WorkEventKind.DeadlineOvertime))
            {
                WorkSession work = InboxWork(rig);
                int performance = work.Performance;
                ClickCard(rig, "3월 4일 · 마감 임박");
                ClickCard(rig, "도전하기");
                Assert.That(work.Inbox.Count, Is.EqualTo(1), "카드를 끝내야 빠져요");
                rig.Call("OnRushFinished", true);
                ClickCard(rig, CardButtons(rig)[0]);
                Assert.That(work.Performance - performance, Is.EqualTo(WorkRules.DeadlinePassPerformance / 2));
                Assert.That(work.Inbox.Count, Is.EqualTo(0));
                Assert.That(CardTitle(rig), Is.EqualTo(ExamTitle));
            }
        }

        // 떠날 팀원이 이미 없는 사직서는 카드 없이 빠지고 멈추지 않아요.
        [Test]
        public void StaleResignationLeavesTheInbox()
        {
            using (TownRig rig = YearEndRig(WorkEventKind.ForcedOvertime))
            {
                WorkSession work = InboxWork(rig);
                work.ClearInbox();
                work.Inbox.Add(new InboxItem(WorkEventKind.TeamResignation, 3));
                rig.Call("ShowInbox");
                ClickCard(rig, CardButtons(rig)[0]);
                Assert.That(work.Inbox.Count, Is.EqualTo(0));
                Assert.That(CardTitle(rig), Is.EqualTo(ExamTitle));
            }
        }

        // [메뉴] 알약은 연말 업무함을 덮지 않고, 덮였다가 닫혀도 카드가 다시 떠서 멈추지 않아요 (결정 528·578).
        [Test]
        public void MenuOverTheYearEndInboxDoesNotFreeze()
        {
            using (TownRig rig = YearEndRig(WorkEventKind.ForcedOvertime))
            {
                PressMenuPill(rig);
                Assert.That(CardTitle(rig), Is.EqualTo(YearEndInboxTitle));
                Assert.That(StallWarningsOver(rig, 5), Is.EqualTo(0), "카드를 기다리는 것은 멈춤이 아니에요");

                rig.Call("OpenMenu");
                ClickCard(rig, "닫기");
                FramesUntil(rig, () => CardTitle(rig) != null);
                Assert.That(CardTitle(rig), Is.EqualTo(YearEndInboxTitle));
                Assert.That(InboxWork(rig).Inbox.Count, Is.EqualTo(1));
            }
        }

        // 해 중간: 회사 카드 [업무함 N]으로 열고, 카드를 보다가 꺼도 일이 한 번만 남아 있고, 끝내면 한 번만 받아요.
        [Test]
        public void QuittingInTheMiddleOfACardKeepsTheItemOnce()
        {
            using (TownRig saved = WorkingRig())
            {
                InboxWork(saved).Miss(new WorkEvent(WorkEventKind.ServerOutage, 5));
                saved.Call("OpenCompanyCard");
                ClickCard(saved, "업무함 1");
                ClickCard(saved, "3월 6일 · 서버 장애");
                Assert.That(CardTitle(saved), Is.EqualTo("서버 장애!"));
                saved.Call("OnApplicationPause", true);
                int performance = InboxWork(saved).Performance;
                HandleOutageAfterResume(saved.Files);
                using (TownRig again = TownRig.Resumed(saved.Files))
                {
                    Assert.That(InboxWork(again).Inbox.Count, Is.EqualTo(0));
                    Assert.That(InboxWork(again).Performance - performance,
                        Is.EqualTo(WorkRules.OutageFixPerformance / 2), "한 번만 받아요");
                }
            }
        }

        private static void HandleOutageAfterResume(MemorySaveStore files)
        {
            using (TownRig resumed = TownRig.Resumed(files))
            {
                Assert.That(InboxWork(resumed).Inbox.Count, Is.EqualTo(1));
                resumed.Call("ShowInbox");
                ClickCard(resumed, "3월 6일 · 서버 장애");
                ClickCard(resumed, "바로 고치기");
                Assert.That(CardTitle(resumed), Is.Null, "남은 일이 없으면 마을이에요");
            }
        }

        // 게시판 74: 업무함에서 연 일은 후배에게 맡길 수 있고, [뒤로]는 그 일의 카드로 돌아와요.
        [Test]
        public void DelegatingFromTheInboxTiresTheJunior()
        {
            using (TownRig rig = YearEndRig(WorkEventKind.ServerOutage))
            {
                WorkSession work = InboxWork(rig);
                work.Team.Hire();
                ClickCard(rig, "3월 4일 · 서버 장애");
                Assert.That(CardButtons(rig), Does.Contain("후배에게 맡기기").And.Contain("동료에게 부탁하기"));
                ClickCard(rig, "후배에게 맡기기");
                Assert.That(CardTitle(rig), Is.EqualTo("누구에게 맡길까요?"));
                ClickCard(rig, "뒤로");
                Assert.That(CardTitle(rig), Is.EqualTo("서버 장애!"));
                ClickCard(rig, "후배에게 맡기기");
                ClickCard(rig, $"{work.Team.Members[0].Name} · 부서 없음 · 피로 0 · 절반");
                Assert.That(work.Team.Members[0].Fatigue, Is.EqualTo(1));
                Assert.That(work.Inbox.Count, Is.EqualTo(0));
                Assert.That(CardTitle(rig), Is.EqualTo(ExamTitle));
            }
        }

        // 연말 정리에서 맡겨 피로가 가득 차면 사직서가 그 자리에 와요. 답하거나 [모두 정리]하면 시험이라 멈추지 않아요 (게시판 74).
        [TestCase("면담 · 멘탈 −8", 1)]
        [TestCase("모두 정리", 0)]
        public void DelegatingAtYearEndBringsTheLetterRightAway(string answer, int left)
        {
            using (TownRig rig = YearEndRig(WorkEventKind.ServerOutage))
            {
                WorkSession work = InboxWork(rig);
                HireTired(work, TeamRules.FatigueMax - 1);
                ClickCard(rig, "3월 4일 · 서버 장애");
                ClickCard(rig, "후배에게 맡기기");
                ClickCard(rig, CardButtons(rig)[0]);
                Assert.That(CardTitle(rig), Is.EqualTo(YearEndInboxTitle));
                Assert.That(CardButtons(rig), Is.EqualTo(new[] { "사직서 도착", "모두 정리" }));
                if (left > 0)
                {
                    ClickCard(rig, "사직서 도착");
                }

                ClickCard(rig, answer);
                Assert.That(CardTitle(rig), Is.EqualTo(ExamTitle));
                Assert.That(work.Team.Members.Count, Is.EqualTo(left));
            }
        }

        private static void HireTired(WorkSession work, int fatigue)
        {
            work.Team.Hire();
            for (var i = 0; i < fatigue; i++)
            {
                work.Team.EndYear();
            }
        }

        // 기술 부채가 없으면 [원인까지 찾기]는 멘탈만 쓰는 버튼이라 나오지 않아요 (게시판 47).
        [Test]
        public void RootCauseIsOfferedOnlyWithDebt()
        {
            foreach (WorkPlay play in new[] { WorkPlay.Begin(Career.Developer), WorkPlay.DebtThirty() })
            {
                using (TownRig rig = TownRig.AtWork(play))
                {
                    bool debt = play.Work.TechDebt > 0;
                    rig.Call("OpenWorkEvent", new WorkEvent(WorkEventKind.ServerOutage), null);
                    Assert.That(CardButtons(rig).Contains("원인까지 찾기"), Is.EqualTo(debt));
                    Assert.That(CardMessage(rig).Contains("기술 부채"), Is.EqualTo(debt));
                }
            }
        }

        // E-04: 부탁하면 "동료의 부탁"이 남지만 해는 넘어가고, 나중에 업무함에서 갚아요.
        [Test]
        public void TheColleagueFavorStaysAndIsRepaidFromTheInbox()
        {
            using (TownRig rig = YearEndRig(WorkEventKind.ServerOutage))
            {
                WorkSession work = InboxWork(rig);
                ClickCard(rig, "3월 4일 · 서버 장애");
                Assert.That(CardButtons(rig), Does.Not.Contain("후배에게 맡기기"), "후배가 없어요");
                ClickCard(rig, "동료에게 부탁하기");
                Assert.That(CardTitle(rig), Is.EqualTo(ExamTitle), "빚만 남으면 멈추지 않아요");
                Assert.That(work.Inbox.Items.Single().Kind, Is.EqualTo(WorkEventKind.ColleagueFavor));
                rig.Call("ShowInbox");
                ClickCard(rig, "동료의 부탁");
                Assert.That(CardTitle(rig), Is.EqualTo("동료의 부탁!"));
                ClickCard(rig, "도와주기");
                Assert.That(work.Inbox.Count, Is.EqualTo(0));
            }
        }

        // 종류를 늘리면 이름과 카드 갈래를 함께 넣어야 해요 (기본 갈래는 서버 장애예요).
        [Test]
        public void EveryKindHasItsOwnNameAndCard()
        {
            var kinds = Enum.GetValues(typeof(WorkEventKind)).Cast<WorkEventKind>().ToList();
            Assert.That(kinds.Select(UiText.WorkEventLabel).Distinct().Count(), Is.EqualTo(kinds.Count));
            using (TownRig rig = YearEndRig())
            {
                WorkSession work = InboxWork(rig);
                HireTired(work, TeamRules.FatigueMax);
                foreach (WorkEventKind kind in kinds.Where(k => k != WorkEventKind.StockRumor))
                {
                    var item = new InboxItem(kind, 3);
                    work.Inbox.Add(item);
                    rig.Call("OpenWorkEvent", new WorkEvent(kind, 3), item);
                    Assert.That(CardTitle(rig), Is.EqualTo(UiText.WorkEventLabel(kind)), kind.ToString());
                }
            }
        }

        // 예전 세이브는 연말 화면에서 기다리며 사건이 남아 있을 수 있어요. 이어 하면 업무함에 들어와요 (게시판 72).
        [Test]
        public void OldSaveAtYearEndMovesLeftoversToTheInbox()
        {
            using (TownRig rig = WorkingRig())
            {
                ReachLastSlot(rig);
                rig.PassDaysUntil(() => rig.Loop.Slot == null);
                InboxWork(rig).ClearInbox();
                InboxWork(rig).Events.Clear();
                InboxWork(rig).Events.Schedule(WorkEventKind.ForcedOvertime, 3);
                rig.Call("SaveLife");
                using (TownRig resumed = TownRig.Resumed(rig.Files))
                {
                    Assert.That(InboxWork(resumed).Inbox.Items.Select(i => (i.Kind, i.Day)),
                        Is.EqualTo(new[] { (WorkEventKind.ForcedOvertime, 3) }));
                    Assert.That(InboxWork(resumed).Events.Waiting, Is.EqualTo(0));
                    FramesUntil(resumed, () => CardTitle(resumed) != null);
                    Assert.That(CardTitle(resumed), Is.EqualTo(YearEndInboxTitle));
                }
            }
        }

        // 게시판 3-2-4·3-2-5: 일을 끝내면 업무함 위에 한마디가 붙고, 승진한 날에는 알림을 본 뒤에 다음 칸이에요.
        [Test]
        public void FinishedWorkGetsARemarkAndPromotionIsAnnounced()
        {
            using (TownRig rig = YearEndRig(WorkEventKind.ForcedOvertime, WorkEventKind.ForcedOvertime))
            {
                WorkSession work = InboxWork(rig);
                ClickCard(rig, "3월 4일 · 야근 요청");
                Assert.That(CardMessage(rig), Does.Contain("시켰어요"));
                ClickCard(rig, "받기");
                ClickCard(rig, CardButtons(rig)[0]);
                Assert.That(CardMessage(rig), Does.StartWith(BossPresenter.Name(work) + ": \""));
            }
        }

        [Test]
        public void PromotionDayIsAnnouncedBeforeTheNextSlot()
        {
            WorkPlay play = WorkPlay.Begin(ability: 84, firstYears: 1);
            play.Year();
            play.Work.RecordExam(100, new ConstantRandom(0.99));
            using (TownRig rig = TownRig.AtYearEnd(play, null))
            {
                rig.Call("OnYearEndConfirmed");
                Assert.That(play.Work.Level, Is.EqualTo(2));
                Assert.That(CardTitle(rig), Is.EqualTo($"승진! {play.Work.RankName}"));
                Assert.That(CardMessage(rig), Does.Contain("창가 자리").And.Contain("이제 팀원을 뽑고")
                    .And.Contain("후배에게 한마디"));
                Assert.That(rig.Loop.Slot, Is.Null, "알림을 닫아야 다음 칸이에요");
                PressMenuPill(rig);
                Assert.That(CardTitle(rig), Is.EqualTo($"승진! {play.Work.RankName}"), "[메뉴]가 덮지 않아요");
                ClickCard(rig, "확인");
                Assert.That(rig.Loop.Slot, Is.Not.Null);
            }
        }

        private static string CardMessage(TownRig rig) =>
            rig.Get<WorkCardPopup>("_workCard").GetComponentsInChildren<TMPro.TMP_Text>()[1].text;

        // 꺼 둔 진행은 연말 업무함 앞에서 멈추고, 요약을 닫으면 그 카드예요.
        [Test]
        public void OfflineStopsAtTheYearEndInbox()
        {
            using (TownRig rig = WorkingRig())
            {
                InboxWork(rig).Miss(new WorkEvent(WorkEventKind.ForcedOvertime, 5));
                BackgroundFor(rig, 10 * Minute);
                rig.Call("OnPopupConfirmed");
                Assert.That(CardTitle(rig), Is.EqualTo(YearEndInboxTitle));
                Assert.That(rig.Loop.Slot, Is.Null);
            }
        }
    }
}
