using NthLife.Life;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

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

        [TestCase("walk")]
        [TestCase("study")]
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
