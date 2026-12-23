using NthLife.Tests;
using NthLife.DataModels;
using System.Linq;
using System.Reflection;
using NthLife.Life;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace NthLife.UI.Tests
{
    /// <summary>
    /// 마을 캐릭터는 걸어서 도착하고(순간 이동 없음), 동작마다 움직임이 달라요.
    /// </summary>
    public sealed class TownMapTests
    {
        private GameObject _root;
        private TownMap _map;

        [SetUp]
        public void SetUp()
        {
            var assets = AssetDatabase.LoadAssetAtPath<UiAssets>("Assets/_Project/Art/UI/UiAssets.asset");
            _root = new GameObject("root", typeof(RectTransform));
            _map = TownMap.Create(new UiFactory(assets), _root.transform);
            _map.SetLook("male", "elementary", null);
            _map.Teleport(Place.Home);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_root);

        [Test] // 글자 크기 [크게]면 머리 위 말풍선 글자도 커요. 칸 높이 때문에 다시 줄지 않아요 (결정 650).
        public void SpeechBubbleKeepsTheLargeTextSize()
        {
            _root.AddComponent<Canvas>(); // 캔버스 밑이어야 글자 자동 크기가 계산돼요
            _map.Bubble("너무 힘들어...");
            TMP_Text text = _root.GetComponentsInChildren<TMP_Text>().Single(t => t.text == "너무 힘들어...");
            UiFactory.Rescale(text, UiTheme.LargeTextScale);
            _map.Bubble("너무 힘들어...");
            _map.Step(0f);
            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)text.transform.parent.parent);
            text.ForceMeshUpdate();
            Assert.That(text.fontSize, Is.EqualTo(UiFactory.Px(11f) * UiTheme.LargeTextScale).Within(0.2f));
        }

        [Test]
        public void WalksThereAndReportsArrivalOnce()
        {
            int arrived = 0;
            _map.Arrived += () => arrived++;
            _map.WalkTo(Place.School);
            _map.Step(0.25f);
            Assert.That(_map.Position, Is.Not.EqualTo(TownMap.Stand(Place.School)));
            Assert.That(_map.Position, Is.Not.EqualTo(TownMap.Stand(Place.Home)));
            for (int i = 0; i < 40; i++)
            {
                _map.Step(0.25f);
            }

            Assert.That(_map.Position, Is.EqualTo(TownMap.Stand(Place.School)));
            Assert.That(arrived, Is.EqualTo(1));
        }

        [Test]
        public void WalkingToCurrentPlaceArrivesOnNextStep()
        {
            int arrived = 0;
            _map.Arrived += () => arrived++;
            _map.WalkTo(Place.Home);
            _map.Step(0.01f);
            Assert.That(arrived, Is.EqualTo(1));
        }

        [Test]
        public void ShowsTheStreetWhileWalkingAndTheRoomOnArrival()
        {
            Assert.That(_map.CurrentScene, Is.EqualTo("home"));
            _map.WalkTo(Place.Outing);
            Assert.That(_map.CurrentScene, Is.EqualTo("street"));
            for (int i = 0; i < 40; i++)
            {
                _map.Step(0.25f);
            }

            Assert.That(_map.CurrentScene, Is.EqualTo("amusement"));
        }

        [TestCase("street")]
        [TestCase("home")]
        [TestCase("school")]
        [TestCase("playground")]
        [TestCase("academy")]
        [TestCase("academy_class")]
        [TestCase("library")]
        [TestCase("company_ceo")]
        [TestCase("drill")]
        [TestCase("barracks")]
        [TestCase("dorm")]
        [TestCase("cafe_abroad")]
        [TestCase("company")]
        [TestCase("amusement")]
        [TestCase("arcade")]
        [TestCase("cinema")]
        [TestCase("cafe")]
        public void EverySceneIsBuilt(string name)
        {
            PixelScenes.Scene scene = PixelScenes.Find(name);
            Assert.That(scene.back, Is.Not.Null);
            Assert.That(scene.back.texture.filterMode, Is.EqualTo(FilterMode.Point));
        }

        // 책상에서 하는 일은 자리에 앉아서 하고, 책상 앞면이 사람 위에 덮여요 (게시판 3).
        [TestCase("write")]
        [TestCase("type")]
        public void DeskWorkIsDoneAtTheSeat(string action)
        {
            _map.Teleport(Place.School);
            _map.SetAction(action);
            RectTransform walker = Child("캐릭터");
            RectTransform[] desks = System.Array.FindAll(
                _root.GetComponentsInChildren<RectTransform>(), rect => rect.name == "책상");
            Assert.That(walker.anchorMin.y, Is.EqualTo(PixelScenes.Find("school").seat.Value.y).Within(0.01f));
            Assert.That(System.Array.Exists(desks, desk => desk.GetSiblingIndex() > walker.GetSiblingIndex()), Is.True);
        }

        [Test]
        public void AcademyRoomFollowsWhatIsDone()
        {
            _map.Teleport(Place.Academy);
            _map.SetAction("write");
            Assert.That(_map.CurrentScene, Is.EqualTo("academy_class"));
            _map.SetAction("sports");
            Assert.That(_map.CurrentScene, Is.EqualTo("academy"), "운동은 체육관이에요");
            _map.SetStage("university");
            _map.SetAction("write");
            Assert.That(_map.CurrentScene, Is.EqualTo("library"));
        }

        // 다른 장면을 대신 보여 주는 동안에도 도착은 그대로이고, 되돌리면 그 장소예요 (게시판 4).
        [Test]
        public void AwayReplacesThePlaceUntilCleared()
        {
            _map.SetAway("cafe_abroad");
            Assert.That(_map.CurrentScene, Is.EqualTo("cafe_abroad"));
            _map.Teleport(Place.Home);
            Assert.That(_map.CurrentScene, Is.EqualTo("cafe_abroad"));
            _map.SetAway(null);
            Assert.That(_map.CurrentScene, Is.EqualTo("home"));
        }

        // 대신 보여 주는 장면에 있으면 여행지를 정해도 그 장면이고, 되돌리면 여행지예요 (게시판 3-2-1).
        [Test]
        public void VenueWaitsWhileAway()
        {
            _map.SetAway("company");
            _map.Teleport(Place.Outing);
            _map.SetVenue("arcade");
            Assert.That(_map.CurrentScene, Is.EqualTo("company"));
            _map.SetAway(null);
            Assert.That(_map.CurrentScene, Is.EqualTo("arcade"));
        }

        // 대신 보여 주는 장면에서는 붙박이 대신 정한 사람들이 있고, 나는 정한 자리에 앉아요 (게시판 3-2-1).
        [Test]
        public void CompanionsReplaceTheSceneFolkWhileAway()
        {
            var junior = new PixelScenes.Person
            {
                who = "male_worker", name = "민지", spot = PixelScenes.JuniorSeats(1)[0], action = "type",
            };
            _map.SetAway("company");
            _map.SetCompanions(new[] { junior }, PixelScenes.RankSeat(2));
            _map.SetAction("type");
            Assert.That(Child("캐릭터").anchorMin.y, Is.EqualTo(PixelScenes.RankSeat(2).y).Within(0.01f));
            Assert.That(_root.GetComponentsInChildren<CharacterRig>().Length, Is.EqualTo(2));
            _map.SetCompanions(null);
            _map.SetAway(null);
            Assert.That(_map.CurrentScene, Is.EqualTo("home"));
        }

        private RectTransform Child(string name) => System.Array.Find(
            _root.GetComponentsInChildren<RectTransform>(true), rect => rect.name == name);

        [TestCase("walk")]
        [TestCase("write")]
        [TestCase("type")]
        [TestCase("raise")]
        [TestCase("doze")]
        [TestCase("play")]
        [TestCase("sports")]
        [TestCase("draw")]
        [TestCase("rest")]
        [TestCase("tired")]
        public void EveryActionHasItsOwnPose(string action)
        {
            Assert.That(Difference(CharacterPose.For(action, 0.4f), CharacterPose.For("idle", 0.4f)), Is.GreaterThan(3f));
        }

        [Test]
        public void ChangingActionEasesInsteadOfJumping()
        {
            _map.Step(0.5f);
            float before = _map.CurrentPose.Nod;
            _map.SetAction("rest");
            _map.Step(0.001f);
            Assert.That(Mathf.Abs(_map.CurrentPose.Nod - before), Is.LessThan(1f));
            _map.Step(1f);
            Assert.That(_map.CurrentPose.Nod, Is.EqualTo(10f).Within(0.5f));
            Assert.That(_map.CurrentPose.Eyes, Is.EqualTo(0.1f).Within(0.01f));
        }

        [Test]
        public void TurnsAroundGraduallyOnTheStreetAndWalksFacingTheWay()
        {
            _map.Teleport(Place.Outing); // 집까지 멀어서 0.35초 안에 도착하지 않아요
            _map.WalkTo(Place.Home);
            _map.Step(0.05f);
            Assert.That(_map.Yaw, Is.InRange(-134f, 17f));
            _map.Step(0.5f);
            Assert.That(_map.Yaw, Is.EqualTo(-135f));
            _map.WalkTo(Place.Outing);
            _map.Step(0.5f);
            Assert.That(_map.Yaw, Is.EqualTo(45f));
        }

        [Test]
        public void WalkingAlternatesFeetAndFacesFrontRightGoingDownTheRoad()
        {
            _map.WalkTo(Place.Outing);
            var steps = new System.Collections.Generic.HashSet<int>();
            for (int i = 0; i < 16; i++)
            {
                _map.Step(0.05f);
                steps.Add(_map.Shown2D.Step);
            }

            Assert.That(steps.Contains(1) && steps.Contains(2), Is.True);
            Assert.That(_map.Shown2D.Back, Is.False);
            Assert.That(_map.Shown2D.Left, Is.False);
        }

        [Test]
        public void FeetChangeOncePerStrideSoTheyDoNotSlide()
        {
            _map.WalkTo(Place.Outing);
            Vector2 last = _map.Position;
            int footfalls = 0;
            int previous = 0;
            float walked = 0f;
            for (int i = 0; i < 600 && _map.Walking; i++)
            {
                _map.Step(1f / 60f);
                walked += Vector2.Distance(last, _map.Position);
                last = _map.Position;
                int step = _map.Shown2D.Step;
                footfalls += step != 0 && step != previous ? 1 : 0;
                previous = step != 0 ? step : previous;
            }

            float artPerFootfall = walked * PixelScenes.Size / Mathf.Max(1, footfalls);
            Assert.That(artPerFootfall, Is.InRange(6f, 16f), "발이 한 번 바뀔 때 가는 거리(점)");
        }

        [Test]
        public void StartsWalkingSlowly()
        {
            _map.WalkTo(Place.Outing);
            Vector2 start = _map.Position;
            _map.Step(0.05f);
            float first = Vector2.Distance(start, _map.Position);
            _map.Step(0.4f);
            Vector2 cruise = _map.Position;
            _map.Step(0.05f);
            Assert.That(first, Is.LessThan(Vector2.Distance(cruise, _map.Position) * 0.7f));
        }

        [TestCase("male", "elementary", null, "kid_play")]
        [TestCase("female", "high", "science", "science_uniform_skirt")]
        [TestCase("male", "worker", null, "job_developer")]
        public void WearsTheDefaultOutfitOfTheStageAndTrack(string gender, string stage, string track, string outfit)
        {
            _map.SetLook(gender, stage, track);
            Assert.That(_map.OutfitId, Is.EqualTo(outfit));
        }

        [Test]
        public void WearsTheOutfitChosenInTheClosetWhenItFits()
        {
            var data = new NthLife.DataModels.ClosetData { coins = 500 };
            var closet = new NthLife.Characters.Closet(data);
            _map.SetPerson(new NthLife.Characters.Appearance(), closet);
            closet.Buy(Find("shop_mint_hoodie"));
            _map.Dress();
            Assert.That(_map.OutfitId, Is.EqualTo("shop_mint_hoodie"));
            closet.Equip(null);
            _map.Dress();
            Assert.That(_map.OutfitId, Is.EqualTo("kid_play"));
        }

        [Test]
        public void OldSceneFadesOutInsteadOfCutting()
        {
            _map.WalkTo(Place.Outing);
            Assert.That(_map.SceneFade, Is.EqualTo(1f));
            _map.Step(0.1f);
            Assert.That(_map.SceneFade, Is.InRange(0.1f, 0.9f));
            _map.Step(0.5f);
            Assert.That(_map.SceneFade, Is.EqualTo(0f));
        }

        // 시간대 덮개는 배경·사람·캐릭터·옛 장면 위, 말풍선·탭 말풍선 아래예요. 누름을 막지 않고, 날짜 줄(HUD)은
        // 덮개가 있는 그림 칸 밖이라 어두워지지 않아요 (달력 개편 1-4).
        [Test]
        public void NightCoverOrder()
        {
            _map.Step(0.1f);
            Image cover = Named<Image>(TownMap.CoverName);
            Transform content = cover.transform.parent;
            Assert.That(cover.raycastTarget, Is.False);
            int at = cover.transform.GetSiblingIndex();
            foreach (Transform child in content)
            {
                if (child.name == "사람" || child.name == "캐릭터" || child.name == "뒤" || child.name == "앞 장면")
                {
                    Assert.That(child.GetSiblingIndex(), Is.LessThan(at), child.name);
                }
            }

            Assert.That(Named<Transform>(TownMap.TapBubbleName).GetSiblingIndex(), Is.GreaterThan(at));
            Assert.That(Named<Transform>("말풍선").GetSiblingIndex(), Is.GreaterThan(at));
            Assert.That(Named<Transform>("날짜").IsChildOf(content), Is.False, "날짜 줄은 덮개 밖이에요");
        }

        [Test]
        public void ClockDarkensTheSceneAndTheFrame()
        {
            Image fill = Named<Transform>(TownMap.CoverName).parent.parent.GetComponent<Image>();
            _map.SetClock(12 * 60);
            Assert.That(_map.CoverColor.a, Is.Zero);
            Color dayFrame = fill.color;
            _map.SetClock(2 * 60);
            Assert.That(_map.CoverColor.a, Is.GreaterThanOrEqualTo(0.45f));
            Assert.That(fill.color.grayscale, Is.LessThan(dayFrame.grayscale), "그림 밖 빈자리도 같이 어두워져요");
        }

        // 화면은 덮개를 선형 색으로 섞어요. 그림 밖 빈자리도 같은 색이어야 밤에 세로 띠가 안 보여요 (게시판 27).
        [TestCase(2 * 60)]
        [TestCase(18 * 60)]
        [TestCase(6 * 60)]
        public void FrameMatchesTheCoveredPicture(int minutes)
        {
            _map.SetClock(minutes);
            Image fill = Named<Transform>(TownMap.CoverName).parent.parent.GetComponent<Image>();
            Color under = Named<Image>("뒤").sprite.texture.GetPixel(1, PixelScenes.Size - 2);
            Color cover = _map.CoverColor;
            Color expected = (cover.linear * cover.a + under.linear * (1f - cover.a)).gamma;
            Assert.That(fill.color.r, Is.EqualTo(expected.r).Within(0.004f));
            Assert.That(fill.color.g, Is.EqualTo(expected.g).Within(0.004f));
            Assert.That(fill.color.b, Is.EqualTo(expected.b).Within(0.004f));
        }

        // 직장의 부업은 집 책상이에요. 버튼은 그대로 [부업] 자리예요 (게시판 8).
        [Test]
        public void SideJobHappensAtTheHomeDesk()
        {
            _map.SetStage("work");
            _map.WalkTo(Place.Academy);
            _map.Step(0.01f);
            Assert.That(_map.Position, Is.EqualTo(TownMap.Stand(Place.Home)));
            Assert.That(_map.CurrentScene, Is.EqualTo("home"));
            _map.SetStage("high");
            _map.Teleport(Place.Academy);
            Assert.That(_map.CurrentScene, Is.EqualTo("academy"));
        }

        // 취업 준비와 직장의 거리에는 학교 대신 회사 건물이 있고, 장면은 사무실이에요 (게시판 8).
        [TestCase("jobprep")]
        [TestCase("work")]
        public void OfficeStandsWhereTheSchoolWas(string stage)
        {
            _map.SetStage(stage);
            _map.WalkTo(Place.Work);
            Assert.That(_map.CurrentScene, Is.EqualTo("street"));
            Assert.That(Named<Image>("뒤").sprite, Is.SameAs(PixelScenes.Find("street_work").back));
            _map.JumpTo(Place.Work);
            Assert.That(_map.CurrentScene, Is.EqualTo("company"));
            _map.JumpTo(Place.School);
            Assert.That(_map.CurrentScene, Is.EqualTo("company"), "학교 버튼 자리가 회사예요");
            _map.SetStage("high");
            _map.WalkTo(Place.Home);
            Assert.That(Named<Image>("뒤").sprite, Is.SameAs(PixelScenes.Find("street").back));
        }

        // 이사하면 짐 상자가 있는 새 집이 보이고, 나갔다 오면 상자가 없어요 (게시판 56).
        [Test]
        public void MovingShowsBoxesOnce()
        {
            _map.SetHome(HomeStage.OneRoom);
            Assert.That(_map.CurrentScene, Is.EqualTo("home_oneroom_boxes"));
            Assert.That(PeopleShown(), Is.Zero, "모르는 사람이 없어요");
            _map.JumpTo(Place.School);
            _map.JumpHome();
            Assert.That(_map.CurrentScene, Is.EqualTo("home_oneroom"));
            _map.JumpTo(Place.School);
            _map.SetHome(HomeStage.Owned);
            Assert.That(_map.CurrentScene, Is.EqualTo("school"));
            _map.JumpHome();
            Assert.That(_map.CurrentScene, Is.EqualTo("home_owned_boxes"), "밖에서 이사하면 처음 들어갈 때 보여요");
            _map.SetHome(HomeStage.Parents);
            string[] family = FamilyLooks();
            _map.Teleport(Place.Home);
            Assert.That(FamilyLooks(), Is.EqualTo(family), "이삿짐이 있어도 같은 부모님이에요");
            Assert.That(_map.CurrentScene, Is.EqualTo("home"), "이어 하기와 새 인생에는 상자가 없어요");
            Assert.That(PeopleShown(), Is.EqualTo(2), "본가에는 부모님이 있어요");
        }

        // 계절마다 잔디 색이 다르고, 겨울 외투는 바깥에서만 입어요 (게시판 31).
        [Test]
        public void SeasonChangesTheGrassAndTheCoatIsOnlyWornOutside()
        {
            string indoor = _map.Look.Key;
            _map.SetSeason(Season.Winter);
            Assert.That(_map.Look.Key, Is.EqualTo(indoor));
            _map.WalkTo(Place.Outing);
            Assert.That(_map.Look.Outer, Is.EqualTo("outer_coat"));
            Color snow = Named<Image>("뒤").sprite.texture.GetPixel(1, PixelScenes.Size - 2);
            _map.SetSeason(Season.Spring);
            Assert.That(_map.Look.Outer, Is.Null);
            Assert.That(Named<Image>("뒤").sprite.texture.GetPixel(1, PixelScenes.Size - 2), Is.Not.EqualTo(snow));
            Assert.That(PixelScenes.Find("cafe", SkyPhase.Day, Season.Winter).back,
                Is.SameAs(PixelScenes.Find("cafe").back), "잔디가 없는 방은 한 장이에요");
        }

        // 자는 동안에는 손님이 없고, 깨면 다시 있어요 (게시판 28).
        [Test]
        public void GuestsAreGoneWhileSleeping()
        {
            Assert.That(PeopleShown(), Is.GreaterThan(0));
            _map.SetSleeping(true);
            _map.Step(0.1f);
            Assert.That(PeopleShown(), Is.Zero);
            _map.SetSleeping(false);
            Assert.That(PeopleShown(), Is.GreaterThan(0));
        }

        // 밤에 자면 베개에 눕고, 생활관 침상에서는 늘 누워요. 유학 기숙사도 자면 누워요 (게시판 28).
        [Test]
        public void LiesOnThePillowAtNight()
        {
            Assert.That(_map.Lying, Is.False, "깨어 있어요");
            _map.SetSleeping(true);
            Assert.That(_map.Lying, Is.True);
            var walker = Named<RectTransform>("캐릭터");
            float middle = (walker.anchorMin.x + walker.anchorMax.x) / 2f;
            Assert.That(middle, Is.EqualTo(PixelScenes.Pillow("home").Value.x / PixelScenes.Size).Within(0.01f));
            _map.SetAway("dorm");
            Assert.That(_map.Lying, Is.True, "기숙사");
            _map.SetSleeping(false);
            _map.SetAway("barracks");
            Assert.That(_map.Lying, Is.True, "생활관");
            _map.SetAway(null);
            Assert.That(_map.Lying, Is.False);
        }

        private string[] FamilyLooks()
        {
            CharacterRig[] rigs = Named<Transform>("뒤").parent.GetComponentsInChildren<CharacterRig>();
            return System.Array.ConvertAll(System.Array.FindAll(rigs, rig => rig.transform.parent.name == "사람"),
                rig => rig.Look.Key);
        }

        private int PeopleShown()
        {
            int count = 0;
            foreach (Transform item in Named<Transform>("뒤").parent)
            {
                count += item.name == "사람" && item.gameObject.activeSelf ? 1 : 0;
            }

            return count;
        }

        // 시간대가 바뀌면 창밖 하늘 그림만 바로 바꿔요. 앞 장면 층(사람·캐릭터 위)은 쓰지 않아서 캐릭터가 깜빡이지
        // 않아요(덮개 색이 이미 부드럽게 바뀜). 거리 ↔ 실내 페이드는 그대로예요.
        [Test]
        public void PhaseChangeSwapsSkyWithoutFade()
        {
            _map.SetClock(8 * 60);
            _map.Step(1f);
            _map.SetClock(18 * 60);
            _map.Step(0f);
            Assert.That(_map.Sky, Is.EqualTo(SkyPhase.Evening));
            Assert.That(Named<Image>("뒤").sprite, Is.SameAs(PixelScenes.Find("home", SkyPhase.Evening).back));
            Assert.That(_map.SceneFade, Is.Zero, "앞 장면 페이드 없음");
            Assert.That(Named<Image>("앞 장면").gameObject.activeSelf, Is.False);
            Assert.That(Named<Transform>("캐릭터").gameObject.activeInHierarchy, Is.True);
            Assert.That(_map.CurrentScene, Is.EqualTo("home"));
            _map.WalkTo(Place.Outing);
            Assert.That(_map.SceneFade, Is.EqualTo(1f), "거리로 나갈 때는 그대로 페이드");
        }

        // 새 인생으로 옮겨 세우면 앞 인생의 밤 하늘이 남지 않고 낮 그림이에요 (최종 리뷰 Minor 9).
        [Test]
        public void TeleportResetsSky()
        {
            _map.SetClock(2 * 60);
            Assert.That(_map.Sky, Is.EqualTo(SkyPhase.Night));
            _map.Teleport(Place.Home);
            Assert.That(_map.Sky, Is.EqualTo(SkyPhase.Day));
            Assert.That(Named<Image>("뒤").sprite, Is.SameAs(PixelScenes.Find("home", SkyPhase.Day).back));
        }

        // 버튼의 "유료"·"무료"는 누르면 적용되는 칸 기준이에요. 대학 겨울 칸의 캠퍼스는 계절학기라 "유료"예요 (결정 405).
        [Test]
        public void UniversityWinterCampusPlateIsPaid()
        {
            _map.SetStage("university");
            _map.SetTargetSlot(GameCalendar.SlotsPerYear - 2);
            Assert.That(_map.PlateRole(Place.School), Is.EqualTo("무료"), "2학기 전공 공부는 무료");
            _map.SetTargetSlot(GameCalendar.WinterSlot);
            Assert.That(_map.PlateRole(Place.School), Is.EqualTo("유료"), "겨울 계절학기는 유료");
            _map.SetStage("high");
            Assert.That(_map.PlateRole(Place.School), Is.EqualTo("무료"), "고교 학교는 그대로");
        }

        // "유료"만으로는 얼마인지 몰라서, 갈 수 있는 곳의 값 범위를 적어요 (게시판 20).
        [Test]
        public void PaidPlateShowsThePriceRange()
        {
            PrototypeRulesData rules = TestData.Rules();
            var session = new SchoolLifeSession(TestData.Choices(), TestData.Schools(), rules, new FakeRandom());
            session.Start(4, "female", TestData.GeneralHigh);
            _map.SetStage("high");
            _map.SetAffordable(new TownLoop(session, rules), null);
            int[] prices = TestData.Choices().choices
                .Where(c => c.stage == "high" && Places.Of(c) == Place.Academy && c.cost.money > 0)
                .Select(c => SlotWeight.PreviewMoney(c.cost.money, session.SlotInYear)).ToArray();
            Assert.That(_map.PlateRole(Place.Academy), Is.EqualTo(UiText.PriceRange(prices.Min(), prices.Max())));
            Assert.That(_map.PlateRole(Place.School), Is.EqualTo("무료"));
        }

        [TestCase(30100, 150500, "3~15.1만원")]
        [TestCase(50100, 50100, "5만원")]
        [TestCase(5000, 20000, "0.5~2만원")]
        [TestCase(4800, 24000, "0.5~2.4만원")]
        [TestCase(100, 24000, "0.1~2.4만원")]
        [TestCase(800, 4800, "800~4,800원")]
        [TestCase(4800, 4800, "4,800원")]
        [TestCase(9980, 10020, "1만원")]
        [TestCase(23600, 24000, "2.4만원")]
        public void PriceRangeIsShort(int min, int max, string text) =>
            Assert.That(UiText.PriceRange(min, max), Is.EqualTo(text));

        // 덮개가 없는 옛 씬이어도 시계를 넘길 때 예외가 나지 않아요.
        [Test]
        public void ClockWithoutCoverDoesNotThrow()
        {
            typeof(TownMap).GetField("_cover", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(_map, null);
            Assert.DoesNotThrow(() => _map.SetClock(2 * 60));
            Assert.That(_map.CoverColor, Is.EqualTo(Color.clear));
            Assert.That(_map.Sky, Is.EqualTo(SkyPhase.Night));
        }

        private T Named<T>(string name) where T : Component
        {
            foreach (T item in _root.GetComponentsInChildren<T>(true))
            {
                if (item.name == name)
                {
                    return item;
                }
            }

            Assert.Fail($"{name} not found");
            return null;
        }

        private static NthLife.DataModels.OutfitData Find(string id)
        {
            var assets = AssetDatabase.LoadAssetAtPath<UiAssets>("Assets/_Project/Art/UI/UiAssets.asset");
            return assets.Parts.Wardrobe.Find(id);
        }

        private static float Difference(CharacterPose a, CharacterPose b)
        {
            float sum = Mathf.Abs(a.Lean - b.Lean) + Mathf.Abs(a.Nod - b.Nod) + Mathf.Abs(a.Bob - b.Bob) * 100f;
            sum += Mathf.Abs(a.Eyes - b.Eyes) * 10f + Mathf.Abs(a.Twist - b.Twist);
            return sum + Limbs(a.ArmFront, b.ArmFront) + Limbs(a.ArmBack, b.ArmBack)
                + Limbs(a.LegFront, b.LegFront) + Limbs(a.LegBack, b.LegBack);
        }

        private static float Limbs(CharacterPose.Limb a, CharacterPose.Limb b)
        {
            return Mathf.Abs(a.Swing - b.Swing) + Mathf.Abs(a.Bend - b.Bend) + Mathf.Abs(a.Out - b.Out);
        }
    }
}
