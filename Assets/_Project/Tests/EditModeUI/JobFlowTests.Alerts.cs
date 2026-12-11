using System;
using NthLife.Gauges;
using NthLife.Life;
using NthLife.Tests;
using NUnit.Framework;

namespace NthLife.UI.Tests
{
    /// <summary>
    /// 알림 대기열과 어른의 위험 멈춤을 화면 단위로 못 박아요 (구현계획_알림대기열 Task 1·2, 결정 348).
    /// </summary>
    public sealed partial class JobFlowTests
    {
        // 어른도 새 칸을 시작할 때 생존 게이지가 위험하면 마을에서 시간이 멈춰요. 안내 줄이 그렇게 말하고, 날이 안 가요.
        // 장소를 누르면 풀려서 다시 하루가 지나요 (결정 348).
        [Test]
        public void AdultDangerPausesTown()
        {
            WorkPlay play = WorkPlay.Begin();
            play.Work.Events.Clear();
            using (TownRig rig = TownRig.AtWork(play))
            {
                TownLoop loop = rig.Loop;
                rig.Call("TapPlace", Place.School); // 다음 칸 예약 (직장에서는 회사)
                rig.PassDaysUntil(() => loop.Slot == null);
                rig.Session.Gauges.Set(GaugeType.Mental, play.Rules.warning_threshold - DangerBelow);
                rig.WaitForNextSlot();
                rig.StepMap();
                AssertTownHeld(rig);
                rig.Call("TapPlace", Place.School);
                Assert.That(loop.Paused, Is.False);
                rig.PassDay();
                Assert.That(loop.DayIndex, Is.GreaterThan(0), "풀리면 하루가 지나요");
            }
        }

        // 위험해 멈춘 마을에서는 직장 말풍선이 감춰지고 남은 시간이 안 줄어요. 장소를 눌러 풀면 말풍선이 다시 떠서 멈춘
        // 시간부터 줄어요 (결정 453). 사건은 앞 칸 마지막 밤 주에 날짜가 돼 새 칸 아침(멈춘 채)에 줄에 서요.
        [Test]
        public void WorkBubbleWhileDangerPaused()
        {
            WorkPlay play = WorkPlay.Begin();
            PlanOneEvent(play, GameCalendar.DayOfYear(0, GameCalendar.DaysIn(0) - 3));
            using (TownRig rig = TownRig.AtWork(play))
            {
                rig.Call("TapPlace", Place.School); // 다음 칸 예약
                rig.PassDaysUntil(() => rig.Loop.Slot == null);
                rig.Session.Gauges.Set(GaugeType.Mental, play.Rules.warning_threshold - DangerBelow);
                rig.WaitForNextSlot();
                rig.StepMap();
                AssertBubbleHeld(rig, play.Work.Events);
                rig.Call("TapPlace", Place.School);
                Assert.That(rig.Loop.Paused, Is.False);
                AssertBubbleShownAndCounting(rig, play.Work.Events);
            }
        }

        // 떠 있던 직장 말풍선은 칸이 끝나 연말 결산 카드가 뜨는 동안 남은 시간이 멈췄다가, 다음 칸 아침에 이어서 줄어요
        // (결정 349). 겨울 칸의 마지막 밤 며칠 앞에 사건 하나를 둬서 밤 → 칸 끝 → 결산 카드로 이어 가요.
        [Test]
        public void BubbleFrozenThroughYearEnd()
        {
            WorkPlay play = WinterPlay();
            PlanOneEvent(play, LastNightDay() - 2);
            using (TownRig rig = TownRig.AtWork(play))
            {
                WorkEvents events = play.Work.Events;
                rig.PassDaysUntil(() => events.Active != null);
                rig.PassDaysUntil(() => rig.Loop.Asleep);
                float left = events.Active.Remaining;
                Assert.That(left, Is.LessThan(WorkEvents.LifeSeconds), "밤 전에 조금 줄었어요");
                rig.PassDaysUntil(() => rig.Loop.Slot == null);
                FramesUntil(rig, () => YearEndShown(rig));
                AssertRemaining(rig, events, left);
                AssertBubbleResumes(rig, events, left);
            }
        }

        // 휴직(입원) 안내보다 연말 결산 카드가 먼저예요. 휴직 안내는 결산을 확인한 뒤 새 칸을 시작할 때 떠요
        // (결정 451: 지금 차례 직장 → 입원을 못 박아요).
        [Test]
        public void YearEndBeforeLeavePopup()
        {
            WorkPlay play = WinterPlay();
            play.Work.Events.Clear();
            using (TownRig rig = TownRig.AtWork(play))
            {
                rig.PassDaysUntil(() => rig.Loop.DayIndex == rig.Loop.DaysInSlot - 1);
                rig.Session.Gauges.Set(GaugeType.Stamina, -100); // 겨울 칸 마지막 날(밤)에 낮춰야 칸 끝에 입원이 잡혀요
                rig.PassDaysUntil(() => rig.Loop.Slot == null);
                FramesUntil(rig, () => YearEndShown(rig));
                Assert.That(rig.Get<HospitalPopup>("_hospital").gameObject.activeSelf, Is.False, "결산이 먼저예요");
                rig.Call("OnYearEndConfirmed");
                Assert.That(rig.Loop.Kind, Is.EqualTo(SlotKind.Hospital));
                Assert.That(rig.Get<HospitalPopup>("_hospital").gameObject.activeSelf, Is.True, "새 칸에서 휴직 안내");
            }
        }

        // 겨울 칸 앞(여름·가을까지 세 칸)을 집에서 쉬어 지난 직장 판이에요. 다음 칸이 겨울 칸이에요.
        private static WorkPlay WinterPlay()
        {
            WorkPlay play = WorkPlay.Begin();
            for (var i = 0; i < GameCalendar.WinterSlot; i++)
            {
                play.Slot(Place.Home);
            }

            return play;
        }

        // 겨울 칸 마지막 밤 주의 첫 날이에요 (한 해 안의 날).
        private static int LastNightDay()
        {
            int night = GameCalendar.DayOfYear(
                GameCalendar.WinterSlot, GameCalendar.DaysIn(GameCalendar.WinterSlot) - GameCalendar.NightDays);
            Assert.That(GameCalendar.IsNight(night), Is.True);
            Assert.That(GameCalendar.IsNight(night - 1), Is.False);
            return night;
        }

        // 앞으로 올 사건을 비우고 강제 야근 하나를 그날로 잡아요 (날 = (int)(r × 365), PresenterWorkTests와 같아요).
        private static void PlanOneEvent(WorkPlay play, int day)
        {
            play.Work.Events.Clear();
            play.Work.Events.PlanYear(1, 0, 0, new FakeRandom((day + 0.5) / GameCalendar.DaysInYear));
        }

        private const int FrameLimit = 400;

        private static bool YearEndShown(TownRig rig) => rig.Get<YearEndView>("_yearEnd").gameObject.activeSelf;

        // 조건이 될 때까지 프레임을 돌려요 (횟수 제한이 있어요).
        private static void FramesUntil(TownRig rig, Func<bool> done)
        {
            for (var i = 0; i < FrameLimit && !done(); i++)
            {
                rig.Frame(TownLoop.MaxStep);
            }

            Assert.That(done(), Is.True, "프레임을 돌리면 조건이 돼요");
        }

        // 결산 카드가 떠 있으면 프레임을 여러 번 돌려도 말풍선의 남은 시간이 그대로예요.
        private static void AssertRemaining(TownRig rig, WorkEvents events, float left)
        {
            Assert.That(events.Active.Remaining, Is.EqualTo(left), "결산 카드가 뜨는 동안 안 줄어요");
            for (var i = 0; i < 10; i++)
            {
                rig.Frame(TownLoop.MaxStep);
            }

            Assert.That(YearEndShown(rig), Is.True);
            Assert.That(events.Active.Remaining, Is.EqualTo(left), "카드가 떠 있는 동안 계속 같아요");
        }

        // 결산을 확인하고 새 칸 아침이 되면 같은 사건이 남아 있고 다시 줄어요.
        private static void AssertBubbleResumes(TownRig rig, WorkEvents events, float left)
        {
            WorkEventKind kind = events.Active.Kind;
            rig.Call("OnYearEndConfirmed");
            rig.StepMap();
            Assert.That(events.Active, Is.Not.Null);
            Assert.That(events.Active.Kind, Is.EqualTo(kind), "다음 해에도 이어져요");
            rig.Frame(TownLoop.MaxStep);
            Assert.That(events.Active.Remaining, Is.LessThan(left), "다음 칸 아침에 이어서 줄어요");
        }

        // 위험 기준보다 이만큼 낮게 맞춰요 (기준 값은 데이터에서 읽어요).
        private const int DangerBelow = 10;

        // 시간이 멈춘 마을이에요: 안내 줄이 그렇게 말하고, 프레임을 여러 번 돌려도 날이 안 가요.
        private static void AssertTownHeld(TownRig rig)
        {
            Assert.That(rig.Loop.Paused, Is.True);
            Assert.That(rig.Grade.StatusText, Is.EqualTo("시간이 멈췄어요. 장소를 눌러 주세요"));
            for (var i = 0; i < 10; i++)
            {
                rig.Frame(TownLoop.MaxStep);
            }

            Assert.That(rig.Loop.DayIndex, Is.EqualTo(0), "멈춘 동안 날이 안 가요");
        }

        // 멈춘 마을: 사건은 떠 있는데 말풍선은 감춰지고, 8초가 넘게 프레임을 돌려도 남은 시간이 그대로예요.
        private static void AssertBubbleHeld(TownRig rig, WorkEvents events)
        {
            Assert.That(rig.Loop.Paused, Is.True);
            Assert.That(events.Active, Is.Not.Null, "아침에 사건이 줄에 서요");
            float left = events.Active.Remaining;
            for (var i = 0; i < (int)(WorkEvents.LifeSeconds / TownLoop.MaxStep) + 10; i++)
            {
                rig.Frame(TownLoop.MaxStep);
            }

            Assert.That(rig.Map.TapBubbleShown, Is.False, "멈춘 동안 말풍선이 감춰져요");
            Assert.That(events.Active, Is.Not.Null, "놓치지 않아요");
            Assert.That(events.Active.Remaining, Is.EqualTo(left), "남은 시간이 그대로예요");
            Assert.That(rig.Map.FloatText, Is.Not.EqualTo(MissedText(OvertimeAnswer.Decline)), "놓친 글자가 안 떠요");
            Assert.That(rig.Map.FloatText, Is.Not.EqualTo(MissedText(OvertimeAnswer.Accept)), "놓친 글자가 안 떠요");
        }

        private static string MissedText(OvertimeAnswer answer) =>
            UiText.WorkEventMissed(WorkEventKind.ForcedOvertime, answer);

        // 풀린 마을: 같은 사건의 말풍선이 보이고 남은 시간이 다시 줄어요.
        private static void AssertBubbleShownAndCounting(TownRig rig, WorkEvents events)
        {
            float left = events.Active.Remaining;
            rig.Frame(TownLoop.MaxStep);
            Assert.That(rig.Map.TapBubbleShown, Is.True, "풀리면 말풍선이 떠요");
            Assert.That(events.Active.Remaining, Is.LessThan(left), "풀리면 다시 줄어요");
        }
    }
}
