using System;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using NthLife.DataModels;
using NthLife.Life;
using NthLife.Tests;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace NthLife.UI.Tests
{
    /// <summary>
    /// 육아휴직 [4개월] 직후 마을이 멈춘 일(결정 528)의 재현 시험이에요. 관측한 상태: 28세 3월 1일, <c>_delay</c>=0,
    /// 칸 없음, 팝업 없음, <c>ParentingPending</c>·<c>ExamDue</c>가 참. <c>NextSlot()</c>을 부르면 승진 시험 카드가 떴어요.
    /// </summary>
    public sealed partial class JobFlowTests
    {
        private const string ExamTitle = "승진 시험";

        // 아기 소식 → 이름 → [4개월] 뒤 쉬는 시간이 지나면 승진 시험 카드가 떠요 (칸보다 먼저) (재현 A).
        [Test]
        public void ExamCardAfterLeavePick()
        {
            using (TownRig rig = ExamYearMarriedRig())
            {
                PickFourMonths(rig);
                FramesUntil(rig, () => CardTitle(rig) != null || rig.Loop.Slot != null);
                Assert.That(CardTitle(rig), Is.EqualTo(ExamTitle));
                Assert.That(rig.Loop.Slot, Is.Null, "시험 카드가 칸보다 먼저예요");
            }
        }

        // [4개월] 바로 뒤(쉬는 시간 중)에 짧게·길게 꺼 뒀다 켜도 시험 카드나 칸으로 이어져요 (재현 B).
        [TestCase(1000L)]
        [TestCase(10 * Minute)]
        public void ExamCardAfterLeaveAndBackground(long millis)
        {
            using (TownRig rig = ExamYearMarriedRig())
            {
                PickFourMonths(rig);
                BackgroundFor(rig, millis);
                if (FamilyTitle(rig) != null)
                {
                    rig.Call("OnPopupConfirmed"); // 꺼 둔 진행 요약
                }

                FramesUntil(rig, () => CardTitle(rig) != null || rig.Loop.Slot != null);
                Assert.That(CardTitle(rig), Is.EqualTo(ExamTitle));
            }
        }

        // 시험 카드를 띄운 채 [메뉴]→[가족]→[닫기]를 해도 시험 카드가 다시 떠요 (재현 C).
        [Test]
        public void ExamCardBackAfterMenuClosed()
        {
            using (TownRig rig = ExamYearMarriedRig())
            {
                LeaveThenExamCard(rig);
                rig.Call("OpenMenu");
                ClickCard(rig, "가족");
                ClickCard(rig, "닫기");
                FramesUntil(rig, () => CardTitle(rig) != null);
                Assert.That(CardTitle(rig), Is.EqualTo(ExamTitle));
            }
        }

        // 불변식: 쉬는 시간이 끝났고 칸·팝업이 없는데 시험을 기다리면 Update가 시험 카드를 띄워요 (재현 D, 관측한 상태).
        [Test]
        public void LostExamCardComesBack()
        {
            using (TownRig rig = ExamYearMarriedRig())
            {
                LeaveThenExamCard(rig);
                rig.Get<WorkCardPopup>("_workCard").Hide(); // 카드만 사라진 상태
                AssertStalled(rig);
                LogAssert.Expect(LogType.Warning, new Regex("칸이 시작되지 않은 마을"));
                rig.Call("Update");
                Assert.That(CardTitle(rig), Is.EqualTo(ExamTitle));
                Assert.That(rig.Loop.Slot, Is.Null, "시험 카드가 칸보다 먼저예요");
            }
        }

        // 시험 카드가 떠 있으면 마을의 [메뉴] 알약을 눌러도 메뉴가 그 카드를 덮지 않아요 (결정 528). 카드가 없을 때 알약이
        // 메뉴를 여는 것은 MenuPillOpensTheMenuAndStopsTime, 카드 안의 [메뉴]·[취소]는 노후·포기·은퇴 시험이 봐요.
        [Test]
        public void MenuPillKeepsExamCard()
        {
            using (TownRig rig = ExamYearMarriedRig())
            {
                LeaveThenExamCard(rig);
                PressMenuPill(rig);
                Assert.That(CardTitle(rig), Is.EqualTo(ExamTitle));
            }
        }

        // 해 중간 칸 사이에 쉬는 시간이 끝났는데 칸·팝업이 없으면(기다리는 카드도 없음) 안전망이 다음 칸을 시작해요 (결정 528).
        [Test]
        public void NetStartsNextSlot()
        {
            using (TownRig rig = ExamYearMarriedRig())
            {
                StallMidYear(rig);
                LogAssert.Expect(LogType.Warning, new Regex("칸이 시작되지 않은 마을"));
                rig.Call("Update");
                Assert.That(rig.Loop.Slot, Is.Not.Null);
            }
        }

        // 안전망은 멈출 까닭이 있으면 칸을 시작하지 않아요: 카드(메뉴), 안내 팝업의 이어 갈 동작, 월급날 대출 카드 대기(Held),
        // 정년 뒤 노후, 판이 끝난 마무리 화면. rig.Frame은 Update의 문(TimeRuns)을 거치지 않아서 안전망 스스로 막아야 해요.
        [TestCase("card")]
        [TestCase("afterPopup")]
        [TestCase("held")]
        [TestCase("retired")]
        [TestCase("final")]
        public void NetHoldsWhenStopped(string reason)
        {
            using (TownRig rig = ExamYearMarriedRig())
            {
                StallMidYear(rig);
                Block(rig, reason);
                for (var i = 0; i < 3; i++)
                {
                    rig.Frame(TownLoop.MaxStep);
                }

                Assert.That(rig.Loop.Slot, Is.Null);
                Assert.That(CardTitle(rig), Is.EqualTo(reason == "card" ? "메뉴" : null));
            }
        }

        // 같은 멈춤 상태는 경고를 한 번만 남겨요 (이어 갈 동작이 남아 안전망이 칸을 시작하지 않는 동안).
        [Test]
        public void StallWarnedOnce()
        {
            using (TownRig rig = ExamYearMarriedRig())
            {
                StallMidYear(rig);
                Block(rig, "afterPopup");
                Assert.That(StallWarningsOver(rig, 3), Is.EqualTo(1));
                Assert.That(rig.Loop.Slot, Is.Null);
            }
        }

        // 안전망이 풀어 준 뒤 같은 상태로 또 멈추면 경고를 다시 남겨요 (안전망이 멈춤을 감추니 로그가 유일한 흔적이에요).
        [Test]
        public void StallWarnedAgainAfterNet()
        {
            using (TownRig rig = ExamYearMarriedRig())
            {
                StallMidYear(rig);
                Assert.That(StallWarningsOver(rig, 1), Is.EqualTo(1));
                Assert.That(rig.Loop.Slot, Is.Not.Null, "안전망이 칸을 시작했어요");
                StallMidYear(rig);
                Assert.That(StallWarningsOver(rig, 1), Is.EqualTo(1));
            }
        }

        // 프레임을 그만큼 돌리는 동안 남은 멈춤 경고 수예요.
        private static int StallWarningsOver(TownRig rig, int frames)
        {
            var count = 0;
            Application.LogCallback counter = (text, stack, type) =>
                count += type == LogType.Warning && text.Contains("칸이 시작되지 않은 마을") ? 1 : 0;
            Application.logMessageReceived += counter;
            try
            {
                for (var i = 0; i < frames; i++)
                {
                    rig.Frame(TownLoop.MaxStep);
                }
            }
            finally
            {
                Application.logMessageReceived -= counter;
            }

            return count;
        }

        // 멈출 까닭 하나를 만들어요.
        private static void Block(TownRig rig, string reason)
        {
            switch (reason)
            {
                case "card":
                    rig.Call("OpenMenu");
                    break;
                case "afterPopup":
                    rig.Set("_afterPopup", (Action)(() => { }));
                    break;
                case "held":
                    rig.Loop.Held = true;
                    break;
                case "retired":
                    typeof(WorkSession).GetProperty(nameof(WorkSession.IsRetired))
                        .SetValue(rig.Get<WorkSession>("_work"), true);
                    break;
                default:
                    rig.Call("ShowFinal");
                    break;
            }
        }

        // 해 첫 칸을 마치고 쉬는 시간만 0으로 만들어요: 칸 없음, 팝업 없음, 기다리는 단계 화면 없음.
        private static void StallMidYear(TownRig rig)
        {
            rig.Refill();
            rig.PassDaysUntil(() => rig.Loop.Slot == null);
            Assert.That(CardTitle(rig), Is.Null);
            Assert.That(rig.Get<WorkSession>("_work").ExamDue, Is.False, "해 중간이에요");
            rig.Set("_delay", 0f);
        }

        // 마을의 [메뉴] 알약을 눌러요 (편집 모드에서는 버튼을 직접 이어야 해요).
        private static void PressMenuPill(TownRig rig)
        {
            rig.Set("_locked", false);
            typeof(GradeView).GetMethod("Wire", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(rig.Grade, null);
            rig.Grade.GetComponentsInChildren<Button>(true).First(b => b.name == GradeView.MenuName).onClick.Invoke();
        }

        // 관측한 멈춤 상태예요: 쉬는 시간 0, 칸 없음, 팝업 없음, 육아 칸 예약, 시험 대기.
        private static void AssertStalled(TownRig rig)
        {
            Assert.That(rig.Get<float>("_delay"), Is.EqualTo(0f));
            Assert.That(rig.Loop.Slot, Is.Null);
            Assert.That((bool)rig.Call("PopupOpen"), Is.False);
            Assert.That(rig.Session.ParentingPending, Is.True);
            Assert.That(rig.Get<WorkSession>("_work").ExamDue, Is.True);
            Assert.That(rig.Loop.Asleep, Is.True, "칸 사이에는 자고 있어요 (그래서 안전망은 잠을 보지 않아요)");
        }

        // [4개월]을 고르고 쉬는 시간이 지나 시험 카드가 뜬 때까지 가요.
        private static void LeaveThenExamCard(TownRig rig)
        {
            PickFourMonths(rig);
            FramesUntil(rig, () => CardTitle(rig) == ExamTitle);
        }

        // 해 끝 아기 소식 → 이름 → [4개월]을 골라요. 카드가 닫히고 쉬는 시간이 남아 있어요.
        private static void PickFourMonths(TownRig rig)
        {
            BirthAtYearEnd(rig);
            Assert.That(rig.Get<WorkSession>("_work").ExamDue, Is.True, "심사 해예요");
            ClickCard(rig, "아이를 맞이하기");
            ClickCard(rig, "하늘");
            ClickCard(rig, "4개월");
            Assert.That(CardTitle(rig), Is.Null);
            Assert.That(rig.Session.ParentingPending, Is.True);
            Assert.That(rig.Get<float>("_delay"), Is.GreaterThan(0f), "쉬는 시간이 남아 있어요");
        }

        // 첫 승진이 한 해라 첫 해 끝이 심사 해인 고졸 직장에 들어가 28세로 결혼한 판이에요 (4배속, 첫 칸에 도착).
        private static TownRig ExamYearMarriedRig()
        {
            JobPlay jobs = JobPlay.HighSchoolOnly("female");
            jobs.ReachSeason(Career.Office);
            Assert.That(jobs.ApplyAndDecide("E", true).Hired, Is.True);
            WorkStart start = WorkStart.From(jobs.Job.ConfirmHire());
            start.FirstPromotionYears = 1;
            var work = new WorkSession(jobs.School, start, new LoanLedger());
            WorkFlow.Start(jobs.Job, work);
            work.Events.Clear();
            TownRig rig = TownRig.WithPlay(jobs, work);
            rig.Call("AttachFinance", new FinanceSession(rig.Session, new ConstantRandom(0.5)));
            AgeTo(rig, 28);
            rig.Get<FinanceSession>("_finance").Family.Restore(new FamilySaveData
            {
                has_family = true, relation = (int)Relation.Married, spouse = (int)SpouseJob.Office,
            });
            rig.PressSpeedTo(4);
            rig.Call("NextSlot");
            rig.StepMap();
            return rig;
        }
    }
}
