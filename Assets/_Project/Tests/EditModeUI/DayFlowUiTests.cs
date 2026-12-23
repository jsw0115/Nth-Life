using System.Linq;
using System.Reflection;
using NthLife.DataModels;
using NthLife.Gauges;
using NthLife.Life;
using NthLife.Tests;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace NthLife.UI.Tests
{
    /// <summary>
    /// 마을 화면의 하루 흐름 표시: 날짜 줄, 배속 버튼, 말풍선 버튼, 건너뛰기 버튼이 없음 (하루 흐름 구현 계획 Task 5).
    /// </summary>
    public sealed class DayFlowUiTests
    {
        private GameObject _root;

        [TearDown]
        public void TearDown()
        {
            if (_root != null)
            {
                Object.DestroyImmediate(_root);
            }
        }

        [TestCase(0, 0, "3월 1일 · 1학기 · 낮")]
        [TestCase(0, 121, "6월 30일 · 1학기 · 낮")]
        [TestCase(1, 0, "7월 1일 · 여름방학 · 낮")]
        [TestCase(1, 61, "8월 31일 · 여름방학 · 낮")]
        [TestCase(2, 0, "9월 1일 · 2학기 · 낮")]
        [TestCase(2, 121, "12월 31일 · 2학기 · 낮")]
        [TestCase(3, 0, "1월 1일 · 겨울방학 · 낮")]
        [TestCase(3, 58, "2월 28일 · 겨울방학 · 낮")]
        [TestCase(0, 999, "6월 30일 · 1학기 · 낮")]
        [TestCase(1, -3, "7월 1일 · 여름방학 · 낮")]
        public void SlotDateShowsTheCalendarDayAndTerm(int slot, int day, string expected)
        {
            Assert.That(UiText.SlotDate(slot, day, SkyPhase.Day), Is.EqualTo(expected));
        }

        [TestCase(0, LeaveKind.PartTimeYear, "3월 1일 · 휴학 중 · 낮")]
        [TestCase(122, LeaveKind.Military, "7월 1일 · 병역 중 · 낮")]
        [TestCase(184, LeaveKind.LanguageStudy, "9월 1일 · 어학연수 중 · 낮")]
        [TestCase(200, LeaveKind.WorkingHoliday, "9월 17일 · 워킹홀리데이 중 · 낮")]
        [TestCase(364, LeaveKind.StudyAbroad, "2월 28일 · 유학 중 · 낮")]
        [TestCase(365, LeaveKind.StudyAbroad, "2월 28일 · 유학 중 · 낮")]
        public void SpanDateShowsTheDayAndWhatTheYearIs(int day, LeaveKind kind, string expected)
        {
            Assert.That(UiText.SpanDate(day, kind, SkyPhase.Day), Is.EqualTo(expected));
        }

        [Test]
        public void DoingLineCountsDaysLeftInsteadOfSeconds()
        {
            Assert.That(UiText.Doing("문제집 풀기", 37),
                Is.EqualTo(StatusLineExpect.Of("문제집 푸는 중", "37일 남음")));
            Assert.That(UiText.Doing("문제집 풀기", 1),
                Is.EqualTo(StatusLineExpect.Of("문제집 푸는 중", "1일 남음")), "다음 일은 초록 띠에만 (게시판 63)");
        }

        [Test]
        public void HospitalAndRestReadAsStatesNotActivities()
        {
            Assert.That(UiText.DoingPhrase("입원", "hospital"), Is.EqualTo("입원 중"));
            Assert.That(UiText.DoingPhrase("휴직", "leave"), Is.EqualTo("휴직 중"), "게시판 83-1");
            Assert.That(UiText.DoingPhrase("강제 휴식", "rest"), Is.EqualTo("푹 쉬는 중"));
            Assert.That(UiText.DoingPhrase("문제집 풀기", "study"), Is.EqualTo("문제집 푸는 중"));
            Assert.That(UiText.DoingPhrase("문제집 풀기", null), Is.EqualTo("문제집 푸는 중"));
            Assert.That(UiText.DoingPhrase("카페", null), Is.EqualTo("카페에서 노는 중"), "게시판 44");
            Assert.That(UiText.DoingPhrase("카페", UiText.TripKey), Is.EqualTo("카페 여행 중"), "직장 여행 (게시판 62)");
            Assert.That(UiText.DoingPhrase("놀이공원", null), Is.EqualTo("놀이공원에서 노는 중"));
            Assert.That(UiText.During("입원 중", 12), Is.EqualTo(StatusLineExpect.Of("입원 중", "12일 남음")));
            Assert.That(UiText.During("푹 쉬는 중", 3), Is.EqualTo(StatusLineExpect.Of("푹 쉬는 중", "3일 남음")));
        }

        [Test]
        public void VacationLineSaysTheSchoolIsOff()
        {
            Assert.That(UiText.VacationPhrase("집에서 쉬기 하는 중", true), Is.EqualTo("방학 · 집에서 쉬는 중"));
            Assert.That(UiText.VacationPhrase("친구랑 놀기 하는 중", false), Is.EqualTo("방학 · 친구랑 놀기 하는 중"));
        }

        [Test]
        public void BubbleTextsNameTheAbility()
        {
            Assert.That(UiText.BubbleClaim(GaugeType.Language), Is.EqualTo("+1 언어"));
            Assert.That(UiText.BubbleClaim(GaugeType.Coding), Is.EqualTo("+1 코딩"));
            Assert.That(UiText.BubbleLabel(GaugeType.Art), Is.EqualTo("미술!"));
        }

        [Test]
        public void SpeedCyclesOneTwoFour()
        {
            Assert.That(GameSpeed.Next(1), Is.EqualTo(2));
            Assert.That(GameSpeed.Next(2), Is.EqualTo(4));
            Assert.That(GameSpeed.Next(4), Is.EqualTo(1));
            Assert.That(GameSpeed.Next(3), Is.EqualTo(1), "모르는 값은 1x로 돌아와요");
            Assert.That(GameSpeed.Label(1), Is.EqualTo("1x"));
            Assert.That(GameSpeed.Label(4), Is.EqualTo("4x"));
        }

        [Test]
        public void GaugesShownMidSlotAreClampedToTheirRange()
        {
            PrototypeRulesDataHolder holder = PrototypeRulesDataHolder.Make();
            holder.Session.Gauges.Add(GaugeType.Language, 1000);
            holder.Session.Gauges.Add(GaugeType.Stamina, -1000);
            GradeScreenData grade = holder.Presenter.Grade(false);
            Assert.That(grade.Abilities.First(line => line.Name == "언어").Value, Is.EqualTo(holder.Rules.gauge_max));
            Assert.That(grade.Survival.First(line => line.Name == "체력").Value, Is.EqualTo(holder.Rules.gauge_min));
            Assert.That(holder.Session.Gauges.Get(GaugeType.Language), Is.GreaterThan(holder.Rules.gauge_max),
                "값 자체는 칸 끝까지 자르지 않아요");
        }

        [Test]
        public void TapBubbleShowsHidesAndReportsPresses()
        {
            TownMap map = BuildMap();
            int taps = 0;
            map.BubbleTapped += () => taps++;
            Assert.That(map.TapBubbleShown, Is.False);
            map.SetTapBubble("언어!");
            Assert.That(map.TapBubbleShown, Is.True);
            Assert.That(map.TapBubbleLabel, Is.EqualTo("언어!"));
            Button button = map.GetComponentsInChildren<Button>(true).First(b => b.name == TownMap.TapBubbleName);
            button.onClick.Invoke();
            Assert.That(taps, Is.EqualTo(1));
            map.Step(1f); // 누르면 짧게 커졌다 사라져요
            map.SetTapBubble(null);
            Assert.That(map.TapBubbleShown, Is.False);
        }

        [Test]
        public void MapShowsTheDateLineWhereTheClockWas()
        {
            TownMap map = BuildMap();
            map.SetDate("3월 1일 · 1학기");
            Assert.That(map.DateText, Is.EqualTo("3월 1일 · 1학기"));
            Assert.That(map.DateShown, Is.True);
            map.SetDate(null);
            Assert.That(map.DateShown, Is.False);
        }

        [Test]
        public void LongestSpanDateFitsOnOneLine()
        {
            TownMap map = BuildMap();
            const string longest = "12월 31일 · 워킹홀리데이 중 · 새벽";
            map.SetDate(longest);
            TMP_Text text = map.GetComponentsInChildren<TMP_Text>(true).First(t => t.text == longest);
            Assert.That(text.preferredWidth, Is.LessThanOrEqualTo(text.rectTransform.rect.width + 1f));
        }

        [Test]
        public void TownHasASpeedButtonAndNoSkipButton()
        {
            GradeView view = BuildGrade();
            Assert.That(typeof(GradeView).GetEvent("SkipPressed"), Is.Null);
            Assert.That(typeof(GradeView).GetMethod("SetSkip"), Is.Null);
            string[] texts = view.GetComponentsInChildren<TMP_Text>(true).Select(text => text.text).ToArray();
            Assert.That(texts, Does.Not.Contain("잠 건너뛰기"));
            Assert.That(view.SpeedLabel, Is.EqualTo("1x"));
            view.SetSpeed(4);
            Assert.That(view.SpeedLabel, Is.EqualTo("4x"));
        }

        [Test]
        public void SpeedButtonRaisesSpeedPressed()
        {
            GradeView view = BuildGrade();
            int pressed = 0;
            view.SpeedPressed += () => pressed++;
            typeof(GradeView).GetMethod("Wire", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(view, null);
            Button button = view.GetComponentsInChildren<Button>(true).First(b => b.name == GradeView.SpeedName);
            button.onClick.Invoke();
            Assert.That(pressed, Is.EqualTo(1));
        }

        // 밤(달의 마지막 7일)이 되면 지도는 집으로 걸어가고, 걷는 동안에도 날짜는 흘러요 (결정 388, 달력 개편 C3).
        [Test]
        public void NightWalksHome()
        {
            using (TownRig rig = TownRig.AtAcademy())
            {
                TownLoop loop = rig.Loop;
                rig.PassDaysUntil(() => loop.Asleep);
                Assert.That(rig.Map.Walking, Is.True);
                Assert.That(rig.Map.Destination, Is.EqualTo(Place.Home));
                Assert.That(rig.Map.TapBubbleShown, Is.False, "밤에는 말풍선이 없어요");
                int day = loop.DayIndex;
                rig.Map.Step(0.1f);
                rig.PassDay();
                Assert.That(rig.Map.Walking, Is.True, "아직 걷는 중");
                Assert.That(loop.DayIndex, Is.EqualTo(day + 1), "걷는 동안에도 날짜가 흘러요");
            }
        }

        // 집에 닿으면 누운 자세에 "쿨쿨". 칸의 장소·보기·도착은 그대로예요.
        [Test]
        public void NightArrivalKeepsSlot()
        {
            using (TownRig rig = TownRig.AtAcademy())
            {
                TownLoop loop = rig.Loop;
                ChoiceData pick = loop.Pick;
                rig.PassDaysUntil(() => loop.Asleep);
                rig.StepMap();
                Assert.That(rig.Map.Position, Is.EqualTo(TownMap.Stand(Place.Home)));
                Assert.That(rig.Map.Sleeping, Is.True);
                Assert.That(rig.Map.ShownAction, Is.EqualTo("rest"));
                Assert.That(rig.Map.BubbleText, Is.EqualTo(UiText.Snore));
                Assert.That(loop.Place, Is.EqualTo(Place.Academy));
                Assert.That(loop.Pick, Is.SameAs(pick));
                Assert.That(loop.Arrived, Is.True);
            }
        }

        // 자는 동안 상태 줄은 "자는 중 · N일 남음"(오너 선택, 결정 403), 아침이면 칸의 원래 문구로 돌아와요.
        [Test]
        public void NightStatusSaysSleeping()
        {
            using (TownRig rig = TownRig.AtAcademy())
            {
                TownLoop loop = rig.Loop;
                rig.PassDaysUntil(() => loop.Asleep);
                Assert.That(rig.Grade.StatusText, Is.EqualTo(Sleeping(loop)));
                rig.PassDay();
                Assert.That(rig.Grade.StatusText, Is.EqualTo(Sleeping(loop)));
                rig.PassDaysUntil(() => !loop.Asleep);
                Assert.That(rig.Grade.StatusText, Does.Not.Contain("자는 중"));
                Assert.That(rig.Grade.StatusText,
                    Does.Contain($"하는 중</nobr> <nobr>· {loop.DaysInSlot - loop.DayIndex}일 남음</nobr>"));
            }
        }

        private static string Sleeping(TownLoop loop) =>
            StatusLineExpect.Of("자는 중", $"{loop.DaysInSlot - loop.DayIndex}일 남음");

        // 2배속·4배속에서는 밤이 되는 그 틱에 걷지 않고 집에서 자고, 아침에는 칸의 장소에 바로 있어요 (결정 404).
        // 칸의 장소·보기·도착은 그대로예요.
        [TestCase(2)]
        [TestCase(4)]
        public void FastNightAppearsAtHomeAndBack(int speed)
        {
            using (TownRig rig = TownRig.AtAcademy())
            {
                rig.PressSpeedTo(speed);
                TownLoop loop = rig.Loop;
                ChoiceData pick = loop.Pick;
                rig.PassDaysUntil(() => loop.Asleep);
                AssertAsleepAtHomeWithoutWalking(rig);
                Assert.That(loop.Place, Is.EqualTo(Place.Academy));
                Assert.That(loop.Pick, Is.SameAs(pick));
                rig.PassDaysUntil(() => !loop.Asleep);
                AssertAwakeAtAcademyWithoutWalking(rig, pick);
            }
        }

        private static void AssertAsleepAtHomeWithoutWalking(TownRig rig)
        {
            Assert.That(rig.Map.Walking, Is.False, "걷지 않아요");
            Assert.That(rig.Map.Position, Is.EqualTo(TownMap.Stand(Place.Home)));
            Assert.That(rig.Map.Sleeping, Is.True);
            Assert.That(rig.Map.ShownAction, Is.EqualTo("rest"));
        }

        private static void AssertAwakeAtAcademyWithoutWalking(TownRig rig, ChoiceData pick)
        {
            Assert.That(rig.Map.Walking, Is.False, "걷지 않아요");
            Assert.That(rig.Map.Position, Is.EqualTo(TownMap.Stand(Place.Academy)));
            Assert.That(rig.Map.Sleeping, Is.False);
            Assert.That(rig.Map.ShownAction, Is.EqualTo(Places.ActionFor(Place.Academy, pick)));
            Assert.That(rig.Loop.Pick, Is.SameAs(pick));
            Assert.That(rig.Loop.Arrived, Is.True);
        }

        // 1배속은 그대로 걸어가요 (결정 404).
        [Test]
        public void SlowNightStillWalks()
        {
            using (TownRig rig = TownRig.AtAcademy())
            {
                rig.PressSpeedTo(1);
                TownLoop loop = rig.Loop;
                rig.PassDaysUntil(() => loop.Asleep);
                Assert.That(rig.Map.Walking, Is.True);
                Assert.That(rig.Map.Sleeping, Is.False);
                rig.StepMap();
                rig.PassDaysUntil(() => !loop.Asleep);
                Assert.That(rig.Map.Walking, Is.True);
                Assert.That(rig.Map.Destination, Is.EqualTo(Place.Academy));
            }
        }

        // 1배속으로 집에 걸어가는 중에 4배속으로 바꾸면 걷던 길은 집에서 끝나 자고, 아침에는 걷지 않고 칸의 장소에
        // 바로 있어요 (결정 404, 최종 리뷰 Minor 6).
        [Test]
        public void SpeedUpWhileWalkingHome()
        {
            using (TownRig rig = TownRig.AtAcademy())
            {
                rig.PressSpeedTo(1);
                TownLoop loop = rig.Loop;
                ChoiceData pick = loop.Pick;
                rig.PassDaysUntil(() => loop.Asleep);
                Assert.That(rig.Map.Walking, Is.True, "1배속은 걸어가요");
                rig.PressSpeedTo(4);
                rig.StepMap();
                AssertAsleepAtHomeWithoutWalking(rig);
                rig.PassDaysUntil(() => !loop.Asleep);
                AssertAwakeAtAcademyWithoutWalking(rig, pick);
            }
        }

        // 4배속으로 집에서 자는 중에 1배속으로 바꾸면 아침에 칸의 장소로 걸어 나가 도착해요 (결정 404, 최종 리뷰 Minor 6).
        [Test]
        public void SlowDownWhileAsleep()
        {
            using (TownRig rig = TownRig.AtAcademy())
            {
                rig.PressSpeedTo(4);
                TownLoop loop = rig.Loop;
                ChoiceData pick = loop.Pick;
                rig.PassDaysUntil(() => loop.Asleep);
                AssertAsleepAtHomeWithoutWalking(rig);
                rig.PressSpeedTo(1);
                rig.PassDaysUntil(() => !loop.Asleep);
                Assert.That(rig.Map.Walking, Is.True, "1배속 아침은 걸어 나가요");
                Assert.That(rig.Map.Destination, Is.EqualTo(Place.Academy));
                Assert.That(rig.Map.Sleeping, Is.False);
                rig.StepMap();
                Assert.That(rig.Map.Position, Is.EqualTo(TownMap.Stand(Place.Academy)));
                Assert.That(rig.Map.ShownAction, Is.EqualTo(Places.ActionFor(Place.Academy, pick)));
                Assert.That(loop.Pick, Is.SameAs(pick));
            }
        }

        // 입원 칸이 시작되며 깨도 입원 안내 뒤에서 앞 칸의 장소로 걸어 나가지 않아요 (리뷰 Minor 2).
        [Test]
        public void HospitalWakeStaysHome()
        {
            using (TownRig rig = TownRig.AtAcademy())
            {
                TownLoop loop = rig.Loop;
                rig.PassDaysUntil(() => loop.DayIndex == loop.DaysInSlot - 1);
                rig.Session.Gauges.Set(GaugeType.Health, 0); // 칸이 끝나면 입원
                rig.PassDaysUntil(() => loop.Slot == null);
                rig.Call("OnResultConfirmed");
                rig.StepMap();
                rig.WaitForNextSlot();
                Assert.That(loop.Kind, Is.EqualTo(SlotKind.Hospital));
                Assert.That(rig.Map.Walking, Is.False, "걸어 나가지 않아요");
                Assert.That(rig.Map.Position, Is.EqualTo(TownMap.Stand(Place.Home)));
            }
        }

        // 마을 덮개와 날짜 줄은 칸의 시계를 따라가요: 아침은 거의 맑고 "낮", 밤 주에는 어둡고 "밤" (결정 389·396).
        [Test]
        public void NightDarkensTheTownAndNamesThePhase()
        {
            using (TownRig rig = TownRig.AtAcademy())
            {
                TownLoop loop = rig.Loop;
                rig.Frame(0f);
                Assert.That(rig.Map.DateText, Does.EndWith(" · 낮"));
                Assert.That(rig.Map.CoverColor.a, Is.LessThanOrEqualTo(0.1f));
                rig.PassDaysUntil(() => loop.Asleep);
                rig.PassDay();
                rig.PassDay();
                Assert.That(rig.Map.DateText, Does.EndWith(" · 밤"));
                Assert.That(rig.Map.Sky, Is.EqualTo(SkyPhase.Night));
                Assert.That(rig.Map.CoverColor.a, Is.GreaterThanOrEqualTo(0.45f));
            }
        }

        // 한 해 기간(휴학·병역 등)에는 기간의 시계를 봐요. 칸 시계는 칸 사이(07:00)에 멈춰 있어요.
        [Test]
        public void SpanUsesItsOwnClock()
        {
            using (TownRig rig = TownRig.AtAcademy())
            {
                rig.PassDaysUntil(() => rig.Loop.Slot == null);
                var span = new SpanLoop(rig.Session, EffectPlan.Of(0));
                rig.Call("StartSpan", span, LeaveKind.Military, null);
                for (int i = 0; i < SpanLoop.DaysInSpan && !span.Asleep; i++)
                {
                    span.TickDay();
                }

                span.TickDay();
                span.TickDay();
                rig.Frame(0f);
                Assert.That(rig.Loop.ClockMinutes, Is.EqualTo(GameCalendar.BedMinutes), "칸 시계는 잠든 그대로 (게시판 64)");
                Assert.That(rig.Map.DateText, Does.EndWith("병역 중 · 밤"));
                Assert.That(rig.Map.CoverColor.a, Is.GreaterThanOrEqualTo(0.45f));
            }
        }

        // 병역 한 해에는 집이 아니라 훈련장에서 군복을 입고, 장소는 못 누르고, 어디로 가는지 카드가 알려요 (게시판 71).
        [Test]
        public void MilitaryYearIsSpentInTheArmy()
        {
            using (TownRig rig = TownRig.AtAcademy())
            {
                rig.PassDaysUntil(() => rig.Loop.Slot == null);
                var span = new SpanLoop(rig.Session, EffectPlan.Of(0));
                rig.Call("StartSpan", span, LeaveKind.Military, null);
                CharacterRig me = rig.Map.GetComponentsInChildren<CharacterRig>(true)
                    .First(r => r.GetComponentsInParent<RectTransform>(true).Any(p => p.name == "캐릭터"));
                Assert.That(rig.Map.CurrentScene, Is.EqualTo("drill"));
                Assert.That(me.OutfitId, Is.EqualTo("military_uniform"));
                Assert.That(rig.Map.GetComponentsInChildren<Button>(true).Count(b => b.interactable),
                    Is.LessThan(Places.ButtonCount));
                Assert.That(rig.Map.GetComponentsInChildren<TMP_Text>(true).Count(t => t.text == "복무 중"),
                    Is.EqualTo(Places.ButtonCount));
                Assert.That(rig.Get<FamilyEventPopup>("_familyEvent").gameObject.activeSelf, Is.True, "입대 카드");
                rig.Call("OnPopupConfirmed");
                rig.Call("ClearSpan");
                Assert.That(rig.Map.CurrentScene, Is.Not.EqualTo("drill"));
                Assert.That(me.OutfitId, Is.Not.EqualTo("military_uniform"), "옷장 옷으로 돌아와요");
            }
        }

        // 직장의 낮에는 고른 장소와 상관없이 회사에서 일하고, 18시부터는 고른 곳이에요 (E-01).
        [Test]
        public void WorkDaytimeIsSpentAtTheOffice()
        {
            WorkPlay play = WorkPlay.Begin(Career.Office);
            string boss = BossPresenter.Look(play.Work).Key;
            using (TownRig rig = TownRig.AtWork(play))
            {
                rig.Frame(0f);
                Assert.That(rig.Loop.ClockMinutes, Is.LessThan(18 * 60));
                Assert.That(rig.Map.CurrentScene, Is.EqualTo("company"));
                Assert.That(rig.Map.ShownAction, Is.EqualTo("type"));
                Assert.That(Wearing(rig, boss), Is.EqualTo(1), "사건 카드의 상사가 상사 자리에 있어요 (게시판 47)");
                rig.GoOffWork();
                Assert.That(Wearing(rig, boss), Is.EqualTo(0));
                Assert.That(rig.Loop.ClockMinutes, Is.GreaterThanOrEqualTo(18 * 60));
                Assert.That(rig.Get<bool>("_atOffice"), Is.False);
                Assert.That(rig.Map.CurrentScene, Is.Not.EqualTo("company"), "퇴근하면 고른 장소예요");
            }
        }

        // 업무함에 쌓인 일은 사무실 내 책상 위의 서류로 보여요. 퇴근하면 사라져요 (게시판 3-2-2).
        [Test]
        public void InboxPilesPapersOnMyDesk()
        {
            WorkPlay play = WorkPlay.Begin(Career.Office);
            using (TownRig rig = TownRig.AtWork(play))
            {
                rig.Frame(0f);
                Assert.That(Papers(rig), Is.Null, "업무함이 비면 없어요");
                play.Work.Miss(new WorkEvent(WorkEventKind.ForcedOvertime, 10));
                rig.Frame(0f);
                Assert.That(Papers(rig), Is.Not.Null);
                rig.GoOffWork();
                Assert.That(Papers(rig), Is.Null);
            }
        }

        private static Image Papers(TownRig rig) =>
            rig.Map.GetComponentsInChildren<Image>().FirstOrDefault(image => image.name == "서류");

        private static int Wearing(TownRig rig, string look) => rig.Map.GetComponentsInChildren<CharacterRig>(true)
            .Count(person => person.Look?.Key == look);

        // TownRig가 반사로 쓰는 멤버는 한 표에 있고, 없으면 이름을 대요 (리뷰 Minor 1).
        [Test]
        public void RigNamesMissingMembers()
        {
            TownRig.CheckMembers();
            Assert.That(TownRig.Missing("_loop", false), Is.Null);
            Assert.That(TownRig.Missing("Advance", true), Is.Null);
            Assert.That(TownRig.Missing("_noSuch", false), Is.EqualTo("PrototypeGameController._noSuch not found"));
            Assert.That(TownRig.Missing("NoSuch", true), Is.EqualTo("PrototypeGameController.NoSuch not found"));
        }

        // 아침이면 칸의 장소(학원)로 걸어가 원래 하던 일을 해요.
        [Test]
        public void MorningWalksBack()
        {
            using (TownRig rig = TownRig.AtAcademy())
            {
                TownLoop loop = rig.Loop;
                ChoiceData pick = loop.Pick;
                rig.PassDaysUntil(() => loop.Asleep);
                rig.StepMap();
                rig.PassDaysUntil(() => !loop.Asleep);
                Assert.That(rig.Map.Walking, Is.True);
                Assert.That(rig.Map.Destination, Is.EqualTo(Place.Academy));
                Assert.That(rig.Map.Sleeping, Is.False);
                Assert.That(rig.Map.BubbleText, Is.Empty);
                rig.StepMap();
                Assert.That(rig.Map.Position, Is.EqualTo(TownMap.Stand(Place.Academy)));
                Assert.That(rig.Map.ShownAction, Is.EqualTo(Places.ActionFor(Place.Academy, pick)));
                Assert.That(loop.Pick, Is.SameAs(pick));
            }
        }

        // 집에 닿기 전에 아침이 오면(4배속) 순간 이동 없이 돌아서 칸의 장소로 걸어가요 (Task 6에서 정한 규칙).
        [Test]
        public void MorningBeforeHomeTurnsBack()
        {
            using (TownRig rig = TownRig.AtAcademy())
            {
                TownLoop loop = rig.Loop;
                rig.PassDaysUntil(() => loop.Asleep);
                rig.Map.Step(0.1f);
                Assert.That(rig.Map.Destination, Is.EqualTo(Place.Home), "집으로 가던 중");
                Vector2 halfway = rig.Map.Position;
                rig.PassDaysUntil(() => !loop.Asleep);
                Assert.That(rig.Map.Position, Is.EqualTo(halfway), "순간 이동하지 않아요");
                Assert.That(rig.Map.Destination, Is.EqualTo(Place.Academy));
                rig.StepMap();
                Assert.That(rig.Map.Position, Is.EqualTo(TownMap.Stand(Place.Academy)));
                Assert.That(rig.Map.Sleeping, Is.False);
            }
        }

        // 칸은 늘 밤에 끝나요. 칸 사이에는 집에서 자고, 새 칸이 시작되면(아침) 예약한 새 장소로 걸어 나가요.
        [Test]
        public void NewSlotAtDawnWalksOut()
        {
            using (TownRig rig = TownRig.AtAcademy())
            {
                TownLoop loop = rig.Loop;
                rig.PassDaysUntil(() => loop.Asleep);
                rig.Call("TapPlace", Place.Playground);
                Assert.That(loop.Queued, Is.EqualTo(Place.Playground));
                rig.PassDaysUntil(() => loop.Slot == null);
                rig.Call("OnResultConfirmed"); // 첫 칸은 고른 칸이라 결과 화면을 거쳐요
                rig.StepMap();
                Assert.That(rig.Map.Sleeping, Is.True, "칸 사이에는 집에서 자요");
                rig.Refill();
                rig.WaitForNextSlot();
                Assert.That(loop.Place, Is.EqualTo(Place.Playground));
                Assert.That(rig.Map.Walking, Is.True);
                Assert.That(rig.Map.Destination, Is.EqualTo(Place.Playground));
                Assert.That(rig.Map.Sleeping, Is.False);
                rig.StepMap();
                Assert.That(rig.Map.Position, Is.EqualTo(TownMap.Stand(Place.Playground)));
            }
        }

        // 칸 사이(쉬는 3초)에 장소를 누르면 그 장소가 바로 다음 칸이 되지만, 걸어 나가지 않고 자다가 새 칸에 나가요.
        [Test]
        public void TapBetweenSlotsKeepsSleeping()
        {
            using (TownRig rig = TownRig.AtAcademy())
            {
                TownLoop loop = rig.Loop;
                rig.PassDaysUntil(() => loop.Slot == null);
                rig.Call("OnResultConfirmed");
                rig.StepMap();
                rig.Call("TapPlace", Place.Playground);
                rig.Map.Step(0.1f);
                Assert.That(rig.Map.Walking, Is.False);
                Assert.That(rig.Map.Sleeping, Is.True, "칸 사이에 눌러도 자는 채로예요");
                rig.Refill();
                rig.WaitForNextSlot();
                Assert.That(loop.Place, Is.EqualTo(Place.Playground));
                Assert.That(rig.Map.Destination, Is.EqualTo(Place.Playground));
                Assert.That(rig.Map.Sleeping, Is.False);
            }
        }

        // 밤에 장소를 누르면 다음 칸 예약이 되고(지금 칸은 그대로), 안내 줄은 잘 시간이라고 해요.
        [Test]
        public void TapAtNightQueues()
        {
            using (TownRig rig = TownRig.AtAcademy())
            {
                TownLoop loop = rig.Loop;
                rig.PassDaysUntil(() => loop.Asleep);
                rig.StepMap();
                rig.Call("TapPlace", Place.Playground);
                rig.Frame(0f);
                Assert.That(loop.Queued, Is.EqualTo(Place.Playground));
                Assert.That(loop.Place, Is.EqualTo(Place.Academy));
                Assert.That(rig.Map.Sleeping, Is.True, "자는 채로 예약만 해요");
                Assert.That(rig.Map.HintText, Is.EqualTo(UiText.SleepHint));
            }
        }

        private static UiFactory Factory()
        {
            return new UiFactory(AssetDatabase.LoadAssetAtPath<UiAssets>("Assets/_Project/Art/UI/UiAssets.asset"));
        }

        private TownMap BuildMap()
        {
            _root = new GameObject("root", typeof(RectTransform));
            TownMap map = TownMap.Create(Factory(), _root.transform);
            map.SetLook("male", "high", null);
            map.Teleport(Place.School);
            map.Wire();
            return map;
        }

        [Test]
        public void HudMoneyFloat()
        {
            GradeView view = BuildGrade();
            view.Hud.FloatMoney("+₩300,000");
            Assert.That(view.Hud.MoneyFloatShown, Is.True);
            Assert.That(view.Hud.MoneyFloatText, Is.EqualTo("+₩300,000"));
            TextMeshProUGUI money = view.Hud.GetComponentsInChildren<TextMeshProUGUI>(true)
                .First(t => t.text == "+₩300,000");
            Transform chip = money.transform.parent.parent;
            Assert.That(chip.name, Is.EqualTo("Chip"), "글자는 돈 칩의 자식");
            view.Hud.Step(TownMap.FloatSeconds + 0.1f);
            Assert.That(view.Hud.MoneyFloatShown, Is.False);
        }

        // 시간 칩은 TimeTappable일 때만 눌려서 TimeTapped를 올려요 (결정 412). 칩 줄 크기는 그대로예요.
        [Test]
        public void TimeChipTapRaisesOnlyWhenTappable()
        {
            GradeView view = BuildGrade();
            var taps = 0;
            view.Hud.TimeTapped += () => taps++;
            Button chip = view.Hud.GetComponentInChildren<Button>(true);
            ShowTime(view, true);
            Assert.That(chip.interactable, Is.True);
            chip.onClick.Invoke();
            Assert.That(taps, Is.EqualTo(1));
            ShowTime(view, false);
            Assert.That(chip.interactable, Is.False, "눌러도 소용없는 화면은 눌림 표시도 없어요");
            chip.onClick.Invoke();
            Assert.That(taps, Is.EqualTo(1), "눌러도 안 되는 화면이에요");
            ShowTime(view, true);
            chip.onClick.Invoke();
            Assert.That(taps, Is.EqualTo(2));
        }

        // 만들 때 붙인 누르기 연결은 씬에 저장되지 않아서, 버튼을 씬에 저장하고 실행할 때 Wire로 다시 이어요.
        // 다시 이어도 한 번 누르면 한 번이에요.
        [Test]
        public void TimeChipSurvivesSceneSave()
        {
            GradeView view = BuildGrade();
            var saved = new UnityEditor.SerializedObject(view.Hud);
            Assert.That(saved.FindProperty("_timeButton")?.objectReferenceValue, Is.Not.Null, "씬에 저장돼요");
            var taps = 0;
            view.Hud.TimeTapped += () => taps++;
            view.Hud.Wire();
            ShowTime(view, true);
            view.Hud.GetComponentInChildren<Button>(true).onClick.Invoke();
            Assert.That(taps, Is.EqualTo(1));
        }

        private static void ShowTime(GradeView view, bool tappable) =>
            view.Hud.Show(new HudData { Time = "30세 · 사원 · 상반기", TimeTappable = tappable });

        // 시간 칩과 돈 칩만 누를 수 있어요 (결정 412, 370). 돈 칩이 생겨서 누를 수 있는 칩이 둘이에요 (구현계획_돈메뉴 Task 5).
        [Test]
        public void TimeAndMoneyAreTheOnlyTappableChips()
        {
            GradeView view = BuildGrade();
            Button[] buttons = view.Hud.GetComponentsInChildren<Button>(true);
            Assert.That(buttons.Length, Is.EqualTo(2));
            TextMeshProUGUI label = buttons[0].GetComponentInChildren<TextMeshProUGUI>();
            view.Hud.Show(new HudData { Time = "30세 · 사원 · 상반기", Money = 152_000, TimeTappable = true });
            Assert.That(label.text, Is.EqualTo("30세 · 사원 · 상반기"));
            Assert.That(buttons[1].GetComponentInChildren<TextMeshProUGUI>().text, Is.EqualTo("₩ 152,000"));
        }

        // 돈 칩은 SetMoneyButton(true)일 때만 눌려서 MoneyPressed를 올리고, 눌리는 칩에는 "›"가 붙어요 (결정 370, Q1 A).
        [Test]
        public void HudMoneyChip()
        {
            GradeView view = BuildGrade();
            var taps = 0;
            view.Hud.MoneyPressed += () => taps++;
            Button chip = view.Hud.GetComponentsInChildren<Button>(true)[1];
            TextMeshProUGUI label = chip.GetComponentInChildren<TextMeshProUGUI>();
            view.Hud.Show(new HudData { Time = "30세 · 사원 · 상반기", Money = 152_000 });

            view.Hud.SetMoneyButton(false);
            chip.onClick.Invoke();
            Assert.That(taps, Is.EqualTo(0));
            Assert.That(view.Hud.MoneyButtonOn, Is.False);
            Assert.That(chip.interactable, Is.False);
            Assert.That(label.text, Is.EqualTo("₩ 152,000"));

            view.Hud.SetMoneyButton(true);
            chip.onClick.Invoke();
            Assert.That(taps, Is.EqualTo(1));
            Assert.That(view.Hud.MoneyButtonOn, Is.True);
            Assert.That(chip.interactable, Is.True);
            Assert.That(label.text, Is.EqualTo("₩ 152,000 ›"));

            view.Hud.Show(new HudData { Time = "30세 · 사원 · 하반기", Money = 2_452_000 });
            Assert.That(label.text, Is.EqualTo("₩ 2,452,000 ›"), "새로 보여 줘도 눌리는 칩이에요");
        }

        [Test]
        public void MoneyChipSurvivesSceneSaveAndGradeViewForwardsIt()
        {
            GradeView view = BuildGrade();
            var saved = new UnityEditor.SerializedObject(view.Hud);
            Assert.That(saved.FindProperty("_moneyButton")?.objectReferenceValue, Is.Not.Null, "씬에 저장돼요");
            var taps = 0;
            view.MoneyPressed += () => taps++;
            typeof(GradeView).GetMethod("Wire", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(view, null);
            typeof(GradeView).GetMethod("Wire", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(view, null);
            view.Hud.SetMoneyButton(true);
            view.Hud.GetComponentsInChildren<Button>(true)[1].onClick.Invoke();
            Assert.That(taps, Is.EqualTo(1), "두 번 이어도 한 번 누르면 한 번이에요");
        }

        // 두 줄 월급 글자는 같은 크기로 한 줄씩 차례로 떠요 (결정 651).
        [Test]
        public void HudTwoLineMoneyFloatsOneLineAtATime()
        {
            GradeView view = BuildGrade();
            view.Hud.FloatMoney("+₩300,000\n생활비 대출 −₩10,000");
            TextMeshProUGUI label = view.Hud.GetComponentsInChildren<TextMeshProUGUI>(true)
                .First(t => t.text == "+₩300,000");
            Assert.That(label.fontSize, Is.EqualTo(UiFactory.Px(11f)));
            view.Hud.Step(TownMap.FloatSeconds);
            Assert.That(view.Hud.MoneyFloatShown, Is.True, "아랫줄이 이어 떠요");
            Assert.That(view.Hud.MoneyFloatText, Is.EqualTo("생활비 대출 −₩10,000"));
            Assert.That(label.fontSize, Is.EqualTo(UiFactory.Px(11f)));
            view.Hud.Step(TownMap.FloatSeconds);
            Assert.That(view.Hud.MoneyFloatShown, Is.False);
        }

        [Test]
        public void HudClearFloatKeepsTheUnseenSecondLine() // 아직 안 뜬 아랫줄은 마을이 다시 보일 때 떠요 (결정 651)
        {
            GradeView view = BuildGrade();
            view.Hud.FloatMoney("+₩1\n+₩2");
            view.Hud.ClearFloat();
            Assert.That(view.Hud.MoneyFloatShown, Is.False);
            view.Hud.Step(0.1f);
            Assert.That(view.Hud.MoneyFloatShown, Is.True);
            Assert.That(view.Hud.MoneyFloatText, Is.EqualTo("+₩2"));
            view.Hud.ClearFloat();
            view.Hud.Step(0.1f);
            Assert.That(view.Hud.MoneyFloatShown, Is.False, "뜬 줄은 다시 안 떠요");
        }

        [Test]
        public void HudClearFloatHidesAtOnce()
        {
            GradeView view = BuildGrade();
            view.Hud.FloatMoney("+₩300,000");
            view.Hud.ClearFloat();
            Assert.That(view.Hud.MoneyFloatShown, Is.False);
            view.Hud.Step(0.1f);
            Assert.That(view.Hud.MoneyFloatShown, Is.False, "다시 떠오르지 않아요");
        }

        [Test]
        public void HudFloatKeepsChipRow()
        {
            GradeView view = BuildGrade();
            RectTransform chip = view.Hud.GetComponentsInChildren<RectTransform>(true)
                .Where(r => r.name == "Chip").Last();
            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)view.Hud.transform);
            Vector2 before = chip.anchoredPosition;
            Vector2 sizeBefore = chip.sizeDelta;
            view.Hud.FloatMoney("+₩2,400,000");
            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)view.Hud.transform);
            Assert.That(chip.anchoredPosition, Is.EqualTo(before));
            Assert.That(chip.sizeDelta, Is.EqualTo(sizeBefore));
            Assert.That(chip.GetComponentsInChildren<LayoutElement>(true).Any(e => e.ignoreLayout), Is.True);
        }

        [Test]
        public void HudFloatRisesAndFades()
        {
            GradeView view = BuildGrade();
            view.Hud.FloatMoney("+₩1");
            Transform box = view.Hud.GetComponentsInChildren<TextMeshProUGUI>(true)
                .First(t => t.text == "+₩1").transform.parent;
            float startY = ((RectTransform)box).anchoredPosition.y;
            view.Hud.Step(TownMap.FloatSeconds * 0.75f);
            Assert.That(((RectTransform)box).anchoredPosition.y, Is.GreaterThan(startY));
            Assert.That(box.GetComponent<CanvasGroup>().alpha, Is.LessThan(1f));
        }

        // 칩 줄은 상태 카드보다 먼저 그려져요. 칩 아래로 내려온 글자가 카드에 가려지지 않게 따로 위에 그려요.
        [Test]
        public void HudFloatDrawsAboveTheStatsCard()
        {
            GradeView view = BuildGrade();
            view.Hud.FloatMoney("+₩1");
            Transform box = view.Hud.GetComponentsInChildren<TextMeshProUGUI>(true)
                .First(t => t.text == "+₩1").transform.parent;
            Canvas own = box.GetComponent<Canvas>();
            Assert.That(own, Is.Not.Null);
            Assert.That(own.overrideSorting, Is.True);
            Assert.That(own.sortingOrder, Is.GreaterThan(0));
            Assert.That(box.GetComponent<GraphicRaycaster>(), Is.Null, "탭을 막지 않아요");
            Assert.That(box.GetComponent<CanvasGroup>().blocksRaycasts, Is.False);
        }

        [Test]
        public void PayFloatText()
        {
            Assert.That(UiText.PayFloat(2400000), Is.EqualTo("+₩2,400,000"));
            Assert.That(UiText.PayFloat(2400000, 0), Is.EqualTo("+₩2,400,000"));
            Assert.That(UiText.PayFloat(2400000, 200000), Is.EqualTo("+₩2,400,000 · 청년월세 +₩200,000"));
        }

        // 대출이 있는 월급날 글자: 상환액, 전세는 "대출 이자", 못 냈으면 "대출 못 냈어요" (최종 리뷰 B I-1).
        [Test]
        public void PayFloatLoanPart()
        {
            Assert.That(UiText.PayFloat(900000, 0, 1878876, false, false), Is.EqualTo("+₩900,000 · 대출 −₩1,878,876"));
            Assert.That(UiText.PayFloat(900000, 0, 583333, true, false), Is.EqualTo("+₩900,000 · 대출 이자 −₩583,333"));
            Assert.That(UiText.PayFloat(900000, 0, 0, false, true), Is.EqualTo("+₩900,000 · 대출 못 냈어요"));
            Assert.That(UiText.PayFloat(900000, 0, 0, false, false), Is.EqualTo("+₩900,000"), "대출이 없으면 월급만");
            Assert.That(UiText.PayFloat(900000, 200000, 1878876, false, false),
                Is.EqualTo("+₩900,000 · 청년월세 +₩200,000 · 대출 −₩1,878,876"), "둘이 함께여도 안전해요");
        }

        // 생활비 대출 납입은 주택 상환 글자 뒤에 따로 붙어요. 주택을 못 냈으면 "대출 못 냈어요"가 남아요 (결정 544, C7).
        [Test]
        public void PayFloatShowsLivingRepaid()
        {
            Assert.That(UiText.PayFloat(900000, 0, 1878876, false, false, 312345),
                Is.EqualTo("+₩900,000 · 대출 −₩1,878,876 · 생활비 대출 −₩312,345"));
            Assert.That(UiText.PayFloat(900000, 0, 0, false, true, 312345),
                Is.EqualTo("+₩900,000 · 대출 못 냈어요 · 생활비 대출 −₩312,345"));
            Assert.That(UiText.PayFloat(900000, 0, 0, false, false, 312345),
                Is.EqualTo("+₩900,000 · 생활비 대출 −₩312,345"));
            Assert.That(UiText.PayFloat(900000, 0, 0, false, false, 0), Is.EqualTo("+₩900,000"), "안 냈으면 글자 없음");
            Assert.That(UiText.LivingFloat(312345), Is.EqualTo("생활비 대출 −₩312,345"));
        }

        // 월급 · 주택 · 생활비 대출 · 부모급여 넷이면 생활비 대출부터 둘째 줄이에요. 셋 이하는 한 줄 그대로예요 (결정 558).
        [Test]
        public void PayDayFloatBreaksLineOnlyWithFourParts()
        {
            Assert.That(UiText.PayDayFloat(900000, 0, 1878876, false, false, 312345, 1000000),
                Is.EqualTo("+₩900,000 · 대출 −₩1,878,876\n생활비 대출 −₩312,345 · 부모급여 +₩1,000,000"));
            Assert.That(UiText.PayDayFloat(900000, 0, 0, false, true, 312345, 1000000),
                Is.EqualTo("+₩900,000 · 대출 못 냈어요\n생활비 대출 −₩312,345 · 부모급여 +₩1,000,000"));
            Assert.That(UiText.PayDayFloat(900000, 200000, 0, false, false, 312345, 1000000),
                Is.EqualTo("+₩900,000 · 청년월세 +₩200,000\n생활비 대출 −₩312,345 · 부모급여 +₩1,000,000"), "청년월세도 주택 마디");
            Assert.That(UiText.PayDayFloat(900000, 0, 0, false, false, 312345, 1000000),
                Is.EqualTo("+₩900,000 · 생활비 대출 −₩312,345 · 부모급여 +₩1,000,000"), "주택이 없으면 셋이라 한 줄");
            Assert.That(UiText.PayDayFloat(900000, 0, 1878876, false, false, 0, 1000000),
                Is.EqualTo("+₩900,000 · 대출 −₩1,878,876 · 부모급여 +₩1,000,000"), "생활비가 없으면 셋이라 한 줄");
            Assert.That(UiText.PayDayFloat(900000, 0, 1878876, false, false, 312345, 0),
                Is.EqualTo(UiText.PayFloat(900000, 0, 1878876, false, false, 312345)), "부모급여가 없으면 셋이라 한 줄");
        }

        private GradeView BuildGrade()
        {
            _root = new GameObject("root", typeof(RectTransform), typeof(Canvas));
            var go = new GameObject("GradeView", typeof(RectTransform));
            go.transform.SetParent(_root.transform, false);
            GradeView view = go.AddComponent<GradeView>();
            view.EnsureBuilt(Factory());
            return view;
        }

        // 세션·발표자·규칙을 한 번에 만들어요.
        private sealed class PrototypeRulesDataHolder
        {
            public NthLife.DataModels.PrototypeRulesData Rules;
            public SchoolLifeSession Session;
            public PrototypePresenter Presenter;

            public static PrototypeRulesDataHolder Make()
            {
                var holder = new PrototypeRulesDataHolder { Rules = TestData.Rules() };
                holder.Session = new SchoolLifeSession(
                    TestData.Choices(), TestData.Schools(), holder.Rules, new FakeRandom());
                holder.Presenter = new PrototypePresenter(holder.Session, holder.Rules, TestData.Schools());
                holder.Session.Start(2, "female", TestData.GeneralHigh);
                return holder;
            }
        }
    }
}
