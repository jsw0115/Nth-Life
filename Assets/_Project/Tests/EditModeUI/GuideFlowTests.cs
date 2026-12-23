using System.Linq;
using System.Reflection;
using NthLife.DataModels;
using NthLife.Gauges;
using NthLife.Life;
using NthLife.Tests;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace NthLife.UI.Tests
{
    /// <summary>
    /// 고객 게시판 안내·흐름 (CB-04): 멈춤(17·54), 다음 칸 안내(19), 알림 순서(61), 칸 사이 밤(64).
    /// </summary>
    public sealed class GuideFlowTests
    {
        private const int DangerBelow = 10;

        // 직장 판에서 멘탈이 낮은 채 다음 칸이 시작돼 시간이 멈춘 마을이에요.
        private static TownRig PausedAtWork(WorkPlay play)
        {
            play.Work.Events.Clear();
            TownRig rig = TownRig.AtWork(play);
            rig.Call("TapPlace", Place.School);
            rig.PassDaysUntil(() => rig.Loop.Slot == null);
            rig.Session.Gauges.Set(GaugeType.Mental, play.Rules.warning_threshold - DangerBelow);
            rig.WaitForNextSlot();
            rig.StepMap();
            rig.Frame(TownLoop.MaxStep);
            Assert.That(rig.Loop.Paused, Is.True);
            return rig;
        }

        private static Image Cover(TownRig rig)
        {
            foreach (Image image in rig.Map.GetComponentsInChildren<Image>(true))
            {
                if (image.name == TownMap.CoverName)
                {
                    return image;
                }
            }

            return null;
        }

        private static Transform Named(Component root, string name) =>
            root.GetComponentsInChildren<Transform>(true).First(node => node.name == name);

        [Test]
        public void PausedTownSaysSoAndDimsTheScene()
        {
            WorkPlay play = WorkPlay.Begin();
            using (TownRig rig = PausedAtWork(play))
            {
                Assert.That(rig.Map.HintText, Is.EqualTo(UiText.PausedHint));
                float plain = TimeOfDay.Tint(rig.Loop.ClockMinutes).a;
                Assert.That(Cover(rig).enabled, Is.True);
                Assert.That(Cover(rig).color.a, Is.GreaterThan(plain + 0.1f), "장면이 살짝 어두워요");
            }
        }

        [Test]
        public void RecoveredGaugeLetsTimeFlowAgain()
        {
            WorkPlay play = WorkPlay.Begin();
            using (TownRig rig = PausedAtWork(play))
            {
                rig.Session.Gauges.Set(GaugeType.Mental, play.Rules.warning_threshold);
                rig.PassDay();
                Assert.That(rig.Loop.Paused, Is.False);
                Assert.That(rig.Loop.DayIndex, Is.GreaterThan(0));
                Assert.That(rig.Map.BubbleText, Is.Empty, "너무 힘들어...가 지워져요");
                Assert.That(rig.Map.HintText, Is.Not.EqualTo(UiText.PausedHint));
                Assert.That(Cover(rig).color.a, Is.EqualTo(TimeOfDay.Tint(rig.Loop.ClockMinutes).a).Within(0.01f));
            }
        }

        [Test]
        public void LowGaugeWarnsBeforeTimeStops()
        {
            WorkPlay play = WorkPlay.Begin();
            play.Work.Events.Clear();
            using (TownRig rig = TownRig.AtWork(play))
            {
                rig.Refill();
                rig.Session.Gauges.Set(GaugeType.Mental, play.Rules.warning_threshold + 5);
                rig.Frame(0f);
                string next = "다음: " + UiText.WorkTerm(rig.Loop.TargetSlotInYear);
                Assert.That(rig.Map.HintText, Is.EqualTo(next + " · 멘탈이 30 아래면 멈춰요"), "어느 칸 얘기인지도 남아요");
                rig.Session.Gauges.Set(GaugeType.Mental, play.Rules.warning_threshold - 5);
                rig.Frame(0f);
                Assert.That(rig.Loop.Paused, Is.False, "이미 시작한 칸은 흘러요");
                Assert.That(rig.Map.HintText, Is.EqualTo(next + "에는 쉴 곳을 골라 주세요"), "이미 30 아래예요");
                rig.Session.Gauges.Set(GaugeType.Mental, play.Rules.warning_threshold + 10);
                rig.Frame(0f);
                Assert.That(rig.Map.HintText, Does.Not.Contain("멈춰요"));
            }
        }

        // 장면의 "너무 힘들어..."는 내 머리 위에 떠요. 상사 머리 위로 읽히지 않게요 (게시판 54).
        [Test]
        public void SpeechBubbleSitsOverMyHead()
        {
            WorkPlay play = WorkPlay.Begin();
            using (TownRig rig = PausedAtWork(play))
            {
                Assert.That(rig.Map.BubbleText, Is.EqualTo("너무 힘들어..."));
                Canvas.ForceUpdateCanvases(); // 장면 틀의 크기를 먼저 잡아요
                rig.Map.Step(1f);
                Canvas.ForceUpdateCanvases();
                var walker = (RectTransform)Named(rig.Map, "캐릭터");
                var bubble = (RectTransform)Named(rig.Map, "말풍선");
                Vector3[] me = Corners(walker);
                Vector3[] said = Corners(bubble);
                Assert.That((said[0].x + said[2].x) / 2f, Is.EqualTo((me[0].x + me[2].x) / 2f).Within(1f));
                Assert.That(said[0].y, Is.GreaterThan((me[0].y + me[2].y) / 2f), "몸 가운데보다 위");
            }
        }

        private static Vector3[] Corners(RectTransform rect)
        {
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            return corners;
        }

        [Test]
        public void HintAndRefusalNameTheSlotTheyMean()
        {
            using (TownRig rig = TownRig.AtAcademy())
            {
                rig.Refill();
                rig.Frame(0f);
                Assert.That(rig.Map.HintText, Is.EqualTo("다음: 여름방학에 갈 곳을 골라 주세요"));
                rig.Call("TapPlace", Place.School);
                Assert.That(rig.Map.BubbleText, Is.EqualTo("다음은 여름방학이라 학교가 쉬어요"));
            }
        }

        [Test]
        public void FloatingNewsShowsOneAtATimeInFrontOfTheTapBubble()
        {
            using (TownRig rig = TownRig.AtAcademy())
            {
                TownMap map = rig.Map;
                map.Teleport(Place.Home);
                map.Float("첫째");
                map.Float("둘째");
                Assert.That(map.FloatText, Is.EqualTo("첫째"));
                map.Step(TownMap.FloatSeconds + 0.1f);
                Assert.That(map.FloatText, Is.EqualTo("둘째"));
                map.Step(TownMap.FloatSeconds + 0.1f);
                Assert.That(map.FloatText, Is.Empty);
                map.Float("셋째");
                Transform floating = Named(map, "효과 글자");
                Assert.That(floating.GetSiblingIndex(), Is.EqualTo(floating.parent.childCount - 1));
            }
        }

        // 빈 글자는 줄에 서지 않아요. 자리만 차지해 다음 글자를 늦추지 않게요 (게시판 61).
        [Test]
        public void EmptyFloatDoesNotQueue()
        {
            using (TownRig rig = TownRig.AtAcademy())
            {
                TownMap map = rig.Map;
                map.Teleport(Place.Home);
                map.Float("첫째");
                map.Float(string.Empty);
                map.Float("둘째");
                map.Step(TownMap.FloatSeconds + 0.1f);
                Assert.That(map.FloatText, Is.EqualTo("둘째"));
            }
        }

        [Test]
        public void SalaryNewsStaysOffTheStatusCard()
        {
            using (TownRig rig = TownRig.AtAcademy())
            {
                HudBar hud = rig.Grade.Hud;
                hud.FloatMoney("+₩2,310,247");
                Canvas.ForceUpdateCanvases();
                var news = (RectTransform)Named(hud, "월급 글자");
                var chip = (RectTransform)news.parent;
                for (var i = 0; i < 3; i++)
                {
                    Assert.That(Corners(news)[0].y, Is.GreaterThanOrEqualTo(Corners(chip)[0].y - 0.5f), "칩 아래로 안 내려와요");
                    hud.Step(0.5f);
                }
            }
        }

        // 말 풀이는 오전에만 떠요: 오후에 뜨면 퇴근·밤에 지워져서 읽기 전에 사라지고 다시 안 떠요 (게시판 18).
        [Test]
        public void NewWordsWaitForTheMorning()
        {
            using (TownRig rig = TownRig.AtAcademy())
            {
                AccountData account = rig.Saves.Data.account;
                rig.PassDaysUntil(() => rig.Loop.ClockMinutes >= TimeOfDay.NoonMinutes);
                account.seen_words = 0;
                rig.Session.Tendency.Restore(5, 0);
                rig.Map.Bubble(string.Empty);
                rig.Frame(0f);
                Assert.That((account.seen_words, rig.Map.BubbleText), Is.EqualTo((0, string.Empty)), "오후에는 기다려요");
                rig.PassDaysUntil(() => account.seen_words != 0);
                Assert.That(rig.Loop.ClockMinutes, Is.LessThan(TimeOfDay.NoonMinutes));
                Assert.That(rig.Map.BubbleText, Is.EqualTo(UiText.TendencyWord));
            }
        }

        [Test]
        public void GuideTextsAreInTheFont()
        {
            var assets = AssetDatabase.LoadAssetAtPath<UiAssets>("Assets/_Project/Art/UI/UiAssets.asset");
            string texts = UiText.PausedHint + UiText.LowGaugeHint(GaugeType.Stamina, 30)
                + UiText.LowGaugeHint(GaugeType.Health, 30) + UiText.NextSlotHint("겨울방학")
                + UiText.ClosedNext("여름방학") + UiText.NoMoneyNext("겨울") + UiText.RestNextHint("상반기")
                + UiText.LowGaugeHint(GaugeType.Mental, 30, "하반기");
            Assert.That(texts.Where(c => !assets.BodyFont.HasCharacter(c, true, true)), Is.Empty);
        }

        // 칸 사이에는 날짜 줄처럼 계절도 앞 칸의 마지막 날이에요: 8월 31일 밤은 아직 여름이에요 (게시판 31·64).
        [Test]
        public void BetweenSlotsKeepsTheSeasonOfTheLastNight()
        {
            WorkPlay play = WorkPlay.Begin();
            play.Work.Events.Clear();
            using (TownRig rig = TownRig.AtWork(play))
            {
                rig.Refill();
                rig.PassDaysUntil(() => rig.Loop.Slot == null);
                rig.WaitForNextSlot();
                rig.StepMap();
                rig.Refill();
                rig.PassDaysUntil(() => rig.Loop.Slot == null);
                rig.Frame(0f);
                Assert.That(rig.Map.DateText, Does.StartWith("8월 31일"));
                FieldInfo season = typeof(TownMap).GetField("_season", BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.That(season.GetValue(rig.Map), Is.EqualTo(Season.Summer));
            }
        }

        [Test]
        public void BetweenSlotsKeepsTheLastNight()
        {
            using (TownRig rig = TownRig.AtAcademy())
            {
                rig.PassDaysUntil(() => rig.Loop.Slot == null);
                rig.Frame(0f);
                Assert.That(rig.Loop.Asleep, Is.True);
                Assert.That(rig.Loop.ClockMinutes, Is.EqualTo(GameCalendar.BedMinutes));
                string last = GameCalendar.Text(0, GameCalendar.DaysIn(0) - 1);
                Assert.That(rig.Map.DateText, Does.StartWith(last + " · 1학기"));
            }
        }
    }
}
