using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using NthLife.Core;
using UnityEngine;
using NthLife.Gauges;
using NthLife.Life;
using NUnit.Framework;
using UnityEngine;

namespace NthLife.UI.Tests
{
    /// <summary>
    /// 학교 사건의 말풍선, 카드, 성적표, 축제 장면이에요 (게시판 3-1, 구현계획_고객게시판사건 Task 6).
    /// </summary>
    public sealed class SchoolEventFlowTests
    {
        [TestCase(SchoolEventKind.Class, "수업!", "수업 중")]
        [TestCase(SchoolEventKind.GroupWork, "조별!", "조별 과제")]
        [TestCase(SchoolEventKind.Academy, "학원!", "학원 반 편성")]
        public void BubbleOpensCardAndPickRewardsOnce(SchoolEventKind kind, string bubble, string title)
        {
            using (TownRig rig = WithEvent(kind))
            {
                Assert.That(rig.Map.TapBubbleLabel, Is.EqualTo(bubble));
                int language = rig.Session.Gauges.Get(GaugeType.Language);
                rig.Call("OnBubbleTapped");
                Assert.That(EndingFlowTests.Title(rig), Is.EqualTo(title));
                EndingFlowTests.Click(rig, EndingFlowTests.Buttons(rig)[0]);
                Assert.That(rig.Session.Gauges.Get(GaugeType.Language), Is.EqualTo(language + 1));
                Assert.That(CardShown(rig), Is.False);
                Assert.That(Events(rig).ToSave(), Is.Empty);
                Assert.That(rig.Reload().Data.life.school_events, Is.Empty, "고른 뒤 저장해요");
            }
        }

        [Test]
        public void ExamEndsWithReportCard()
        {
            using (TownRig rig = WithEvent(SchoolEventKind.Exam))
            {
                rig.Call("OnBubbleTapped");
                EndingFlowTests.Click(rig, "일찍 자기 · 멘탈 +3");
                Assert.That(EndingFlowTests.Title(rig), Is.EqualTo("성적표"));
                Assert.That(EndingFlowTests.Message(rig), Does.Contain("이번 시험: 멘탈 +3"));
                Assert.That(Scene(rig), Is.Null, "성적표에는 앞 카드의 장면이 남지 않아요");
                EndingFlowTests.Click(rig, "확인");
                Assert.That(CardShown(rig), Is.False);
            }
        }

        [Test]
        public void FestivalShowsItsSceneWhileTheCardIsOpen()
        {
            using (TownRig rig = WithEvent(SchoolEventKind.Festival))
            {
                string before = rig.Map.CurrentScene;
                rig.Call("OnBubbleTapped");
                Assert.That(rig.Map.CurrentScene, Is.EqualTo("festival"));
                EndingFlowTests.Click(rig, "음식 팔기 · ₩ 20,000");
                Assert.That(rig.Map.CurrentScene, Is.EqualTo(before));
            }
        }

        // 잠든 밤에는 말풍선을 숨기니까 24일에 세지 않아요 (게시판 2, 결정 580).
        [Test]
        public void NightDaysDoNotCount()
        {
            using (TownRig rig = WithEvent(SchoolEventKind.Class))
            {
                int night = Enumerable.Range(0, GameCalendar.DaysInYear).First(day => Night(rig, day));
                Events(rig).Restore(new List<int> { (int)SchoolEventKind.Class, night, (int)GaugeType.Language, 0 });
                rig.Call("OnSchoolDay", night);

                Assert.That(Events(rig).ToSave()[1], Is.EqualTo(night + 1));
            }
        }

        private static bool Night(TownRig rig, int day) =>
            GameCalendar.IsNight(GameCalendar.DayOfYear(rig.Session.SlotInYear, day));

        // 학원 칸의 첫 달에 그 사건 하나가 떠 있는 판이에요.
        private static TownRig WithEvent(SchoolEventKind kind)
        {
            TownRig rig = TownRig.AtAcademy();
            rig.Set("_schoolEventsOff", false);
            Events(rig).Restore(new List<int> { (int)kind, rig.Loop.DayIndex, (int)GaugeType.Language, 0 });
            rig.Frame(0f);
            return rig;
        }

        [TestCase(SchoolEventKind.Exam, "밤 책상")]
        [TestCase(SchoolEventKind.Class, "수업 중")]
        [TestCase(SchoolEventKind.GroupWork, null)]
        public void CardShowsSceneNowAndFromTodo(SchoolEventKind kind, string scene) // 작업 E
        {
            using (TownRig rig = WithEvent(kind))
            {
                rig.Call("OnBubbleTapped");
                Assert.That(Scene(rig), Is.EqualTo(scene));
                rig.Get<WorkCardPopup>("_workCard").Hide();
                SchoolEvent late = Events(rig).Shown(rig.Loop.DayIndex);
                late.Missed = true;
                rig.Call("OnPhoneTodo", late);
                Assert.That(Scene(rig), Is.EqualTo(scene), "할 일에서 늦게 연 카드");
            }
        }

        [Test] // 장면의 주인공은 성별과 옷이 반영되고, 수업 장면의 두 자세는 서로 달라요 (작업 E)
        public void ScenePixelsFollowPersonAndPose()
        {
            var girl = new PixelLook { HairStyle = "hair_bob", Skirt = true };
            var boy = new PixelLook { HairStyle = "hair_short", TopColor = new Color32(0x22, 0x44, 0x66, 255) };

            Color32[] seats = CardPictures.ClassSeats(girl).GetPixels32();

            Assert.That(seats, Is.Not.EqualTo(CardPictures.ClassSeats(boy).GetPixels32()));
            Assert.That(CardPictures.NightDesk(girl).GetPixels32(),
                Is.Not.EqualTo(CardPictures.NightDesk(boy).GetPixels32()));
            Assert.That(PixelFigure.Draw(girl, new PixelPose(CharacterPose.For("raise", 0f))).ToTexture("a").GetPixels32(),
                Is.Not.EqualTo(PixelFigure.Draw(girl, new PixelPose(CharacterPose.For("doze", 0f)))
                    .ToTexture("b").GetPixels32()));
            Assert.That(CardPictures.ClassSeats(null), Is.Null);
            Assert.That(CardPictures.NightDesk(null), Is.Null);
        }

        // 카드에 보이는 장면 그림의 이름. 없으면 null이에요.
        private static string Scene(TownRig rig) => rig.Get<WorkCardPopup>("_workCard")
            .GetComponentsInChildren<UnityEngine.UI.RawImage>()
            .Where(i => i.name == "그림").Select(i => i.texture.name).SingleOrDefault();

        private static SchoolEvents Events(TownRig rig) => rig.Get<SchoolEvents>("_schoolEvents");

        private static bool CardShown(TownRig rig) => rig.Get<WorkCardPopup>("_workCard").gameObject.activeSelf;

        [Test] // 장소를 누르면 다음에 할 일을 고를 수 있고, 고르면 예약돼요 (게시판 1)
        public void TappingAPlaceOffersWhatToDoNext()
        {
            using (TownRig rig = TownRig.AtAcademy())
            {
                rig.Call("OnPlaceTapped", Place.Academy);
                var bar = rig.Get<PlacePlanBar>("_planBar");
                Assert.That(bar, Is.Not.Null);
                Assert.That(bar.gameObject.activeSelf, Is.True);
                bar.GetComponentInChildren<UnityEngine.UI.Button>().onClick.Invoke();
                Assert.That(rig.Loop.Reserved, Is.Not.Empty);
                Assert.That(bar.gameObject.activeSelf, Is.False);
            }
        }

        [Test] // 핸드폰에서 글에 답하고, 확인하고 가짜 돈으로 사고, 10초 누르기를 해요 (게시판 3-5)
        public void PhoneAppsWork()
        {
            using (TownRig rig = TownRig.AtAcademy())
            {
                var phone = rig.Get<Phone>("_phone");
                for (int i = 0; i < Phone.MessageGap; i++)
                {
                    phone.PassDay(PhoneStage.High, false, false);
                }

                rig.Call("ShowPhone", PhoneApp.Messenger);
                var view = rig.Get<PhoneView>("_phoneView");
                Assert.That(view.IsOpen, Is.True);
                Assert.That(phone.Unread, Is.EqualTo(0));
                Press(view, "에게:");
                Assert.That(phone.Messages[0].Reply, Is.Not.EqualTo(PhoneMessage.NoReply));
                rig.Call("ShowPhone", PhoneApp.Stock);
                Press(view, "사기");
                EndingFlowTests.Click(rig, "사기");
                Assert.That(phone.Traded, Is.True);
                rig.Call("ShowPhone", PhoneApp.Game);
                ClayButton tap = Find(view, "누르기!");
                Press(view, "누르기!");
                Press(view, "누르기!");
                Assert.That(rig.Get<int>("_taps"), Is.EqualTo(2));
                Assert.That(tap != null, Is.True, "누르는 버튼은 다시 만들지 않아요");
                rig.Call("SaveLife");
                rig.Call("ShowPhone", PhoneApp.Album);
                Assert.That(phone.Photos.Select(photo => photo.Kind), Is.EqualTo(new[] { PhotoKind.Entrance }));
                Assert.That(view.GetComponentsInChildren<UnityEngine.UI.Image>().Any(i => i.name.StartsWith("입학")));
                foreach (PhoneApp app in new[] { PhoneApp.Home, PhoneApp.Bank, PhoneApp.Album, PhoneApp.Todo })
                {
                    rig.Call("ShowPhone", app);
                    Assert.That(view.IsOpen, Is.True, app.ToString());
                }
            }
        }

        [Test] // 연 화면은 값이 바뀐 날에 다시 그려요: 새 가격, 새 글 (게시판 3-5-1·3-5-3)
        public void OpenPhonePagesFollowNewPricesAndMessages()
        {
            using (TownRig rig = TownRig.AtAcademy())
            {
                var phone = rig.Get<Phone>("_phone");
                rig.Call("ShowPhone", PhoneApp.Stock);
                var view = rig.Get<PhoneView>("_phoneView");
                long price = phone.Market.Price(0);
                for (int i = 0; i < 360 && phone.Market.Price(0) == price; i++)
                {
                    rig.Call("OnPhoneDay", 1);
                }

                Assert.That(phone.Market.Price(0), Is.Not.EqualTo(price));
                Assert.That(Find(view, UiText.Won(phone.Market.Price(0))), Is.Not.Null);
                rig.Call("ShowPhone", PhoneApp.Messenger);
                int count = phone.Messages.Count;
                for (int i = 0; i < Phone.MessageGap; i++)
                {
                    rig.Call("OnPhoneDay", 1);
                }

                Assert.That(phone.Messages.Count, Is.GreaterThan(count));
                Assert.That(phone.Unread, Is.EqualTo(0), "보고 있는 글은 읽은 글이에요");
                string shown = string.Join("|",
                    view.GetComponentsInChildren<TMPro.TMP_Text>().Select(text => text.text));
                Assert.That(shown, Does.Contain(PhoneTexts.Body(phone.Messages.Last().Text)));
            }
        }

        // 날이 지나며 메신저를 다시 그릴 때는 저장하지 않아요. 칸의 마지막 날 값으로 저장하면 다음에 판을 못 읽어요.
        [Test]
        public void RedrawWhileADayPassesDoesNotSave()
        {
            using (TownRig rig = TownRig.AtAcademy())
            {
                var phone = rig.Get<Phone>("_phone");
                rig.Call("ShowPhone", PhoneApp.Messenger);
                int count = phone.Messages.Count;
                int during = -1; // 하루가 다 지나면 화면이 저장해요. 지나는 중(DayPassed)의 저장만 봐요.
                rig.Loop.DayPassed += _ =>
                {
                    if (during < 0 && phone.Messages.Count > count)
                    {
                        during = rig.Reload().Data.life.phone_messages.Count;
                    }
                };
                rig.PassDaysUntil(() => phone.Messages.Count > count);
                Assert.That(phone.Unread, Is.EqualTo(0), "보고 있는 글은 읽은 글이에요");
                Assert.That(during, Is.InRange(0, count), "새 글까지 저장하지 않아요");
            }
        }

        // 답장을 고를 때와 10초 누르기가 도는 동안에만 시간이 멈춰요 (결정 586).
        [Test]
        public void PhoneChoicesStopTime()
        {
            using (TownRig rig = TownRig.AtAcademy())
            {
                PassMessageDays(rig.Get<Phone>("_phone"));
                rig.Call("ShowPhone", PhoneApp.Messenger);
                var view = rig.Get<PhoneView>("_phoneView");
                Assert.That((bool)rig.Call("TimeRuns"), Is.False, "답장 고르기");
                Press(view, "에게:");
                Assert.That((bool)rig.Call("TimeRuns"), Is.True);
                rig.Call("ShowPhone", PhoneApp.Game);
                Assert.That((bool)rig.Call("TimeRuns"), Is.True);
                Press(view, "누르기!");
                Assert.That((bool)rig.Call("TimeRuns"), Is.False, "10초 누르기");
                rig.Call("ShowPhone", PhoneApp.Home);
                Assert.That((bool)rig.Call("TimeRuns"), Is.True, "[뒤로]로 나오면 흘러요");
                view.Close();
                rig.Call("ShowPhone", PhoneApp.Home);
                Assert.That((bool)rig.Call("TimeRuns"), Is.True, "닫았다 열어도 흘러요");
                rig.Call("ShowPhone", PhoneApp.Game);
                Assert.That((bool)rig.Call("TimeRuns"), Is.False, "남은 누르기로 돌아가면 멈춰요");
                view.Close();
                Assert.That((bool)rig.Call("TimeRuns"), Is.True);
            }
        }

        // 가짜 돈으로 사고팔 때도 한 번 물어요. 묻는 동안 시간이 멈춰요 (결정 586).
        [Test]
        public void MockTradesAskFirst()
        {
            using (TownRig rig = TownRig.AtAcademy())
            {
                var phone = rig.Get<Phone>("_phone");
                rig.Call("ShowPhone", PhoneApp.Stock);
                var view = rig.Get<PhoneView>("_phoneView");
                Press(view, "사기");
                Assert.That(phone.Traded, Is.False, "아직 안 샀어요");
                Assert.That((bool)rig.Call("TimeRuns"), Is.False);
                EndingFlowTests.Click(rig, "사기");
                Assert.That(phone.Shares(0), Is.GreaterThan(0));
                Assert.That(CardShown(rig), Is.False);
                Assert.That(view.IsOpen, Is.True, "주식 화면으로 돌아와요");
                Press(view, "팔기");
                EndingFlowTests.Click(rig, "돌아가기");
                Assert.That(phone.Shares(0), Is.GreaterThan(0));
                Assert.That(view.IsOpen, Is.True);
            }
        }

        private static void PassMessageDays(Phone phone)
        {
            for (int i = 0; i < Phone.MessageGap; i++)
            {
                phone.PassDay(PhoneStage.High, false, false);
            }
        }

        // 마을이 결산·결과 화면으로 바뀌면 핸드폰을 접어요 (게시판 3-5).
        [Test]
        public void PhoneFoldsWhenTheTownIsHidden()
        {
            using (TownRig rig = TownRig.AtAcademy())
            {
                rig.Call("ShowPhone", PhoneApp.Home);
                rig.Grade.gameObject.SetActive(false);
                rig.Call("Update");
                Assert.That(rig.Get<PhoneView>("_phoneView").IsOpen, Is.False);
            }
        }

        // 다음에 할 일 줄이 핸드폰 화면을 덮지 않아요.
        [Test]
        public void PlanBarStaysUnderThePhone()
        {
            using (TownRig rig = TownRig.AtAcademy())
            {
                rig.Call("ShowPhone", PhoneApp.Home);
                rig.Call("TapPlace", Place.Academy); // 핸드폰이 열리면 장소 단추는 안 눌려요. 줄이 뜨는 길만 불러요
                Transform bar = rig.Get<PlacePlanBar>("_planBar").transform;
                Transform phone = rig.Get<PhoneView>("_phoneView").transform;
                Assert.That(bar.parent, Is.SameAs(phone.parent));
                Assert.That(phone.GetSiblingIndex(), Is.GreaterThan(bar.GetSiblingIndex()));
            }
        }

        // 안 누르면 남는 학교 사건이 4초짜리 능력치 말풍선을 가리지 않아요 (결정 580).
        [Test]
        public void AbilityBubbleShowsOverAWaitingSchoolEvent()
        {
            using (TownRig rig = WithEvent(SchoolEventKind.Class))
            {
                ShowAbilityBubble(rig);
                rig.Frame(0f);
                Assert.That(rig.Map.TapBubbleLabel, Is.Not.EqualTo("수업!"));
                GaugeType gauge = rig.Loop.Bubble.Gauge;
                int value = rig.Session.Gauges.Get(gauge);
                rig.Call("OnBubbleTapped");
                Assert.That(rig.Session.Gauges.Get(gauge), Is.EqualTo(value + 1));
                Assert.That(Events(rig).ToSave(), Is.Not.Empty);
                rig.Frame(0f);
                Assert.That(rig.Map.TapBubbleLabel, Is.EqualTo("수업!"));
            }
        }

        // 능력치 말풍선에 가려진 날은 사건의 24일에 세지 않아요 (게시판 2, 결정 580).
        [Test]
        public void SchoolEventWaitsWhileTheAbilityBubbleCoversIt()
        {
            using (TownRig rig = WithEvent(SchoolEventKind.Class))
            {
                ShowAbilityBubble(rig);
                int day = 1; // 0일은 학기 첫날이라 새 사건을 정해요
                int covered = day + SchoolEvents.ShowDays * 2;
                for (; day < covered; day++)
                {
                    rig.Call("OnSchoolDay", day);
                }

                Assert.That(Events(rig).Missed, Is.Empty);
                Assert.That(Events(rig).Shown(day), Is.Not.Null, "말풍선이 사라지면 보여요");
                Assert.That(rig.Loop.ClaimBubble(), Is.True);
                for (int seen = 0; seen < SchoolEvents.ShowDays; day++)
                {
                    rig.Call("OnSchoolDay", day);
                    seen += Night(rig, day) ? 0 : 1; // 잠든 밤은 세지 않아요
                }

                Assert.That(day, Is.LessThan(GameCalendar.DaysIn(rig.Session.SlotInYear)), "학기 끝 때문이 아니에요");
                Assert.That(Events(rig).Missed.Count, Is.EqualTo(1), "안 가려진 24일이 지나면 할 일이에요");
            }
        }

        // 굴림은 1/15라 뜰 때까지 굴려요. 쉬는 시간이 남은 판에서는 못 띄워요.
        internal static void ShowAbilityBubble(TownRig rig)
        {
            var director = (BubbleDirector)typeof(TownLoop)
                .GetField("_bubbles", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(rig.Loop);
            Assert.That(director.CooldownLeft, Is.EqualTo(0f));
            var random = new SystemRandom(1);
            while (director.Active == null)
            {
                director.Roll(Place.Work, false, rig.Loop.Pick, random);
            }
        }

        private static ClayButton Find(PhoneView view, string label) =>
            view.GetComponentsInChildren<ClayButton>()
                .First(b => b.GetComponentInChildren<TMPro.TMP_Text>().text.Contains(label));

        private static void Press(PhoneView view, string label) =>
            Find(view, label).GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
    }
}
