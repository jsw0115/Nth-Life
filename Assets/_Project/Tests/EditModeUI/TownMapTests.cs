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
            _map.WalkTo(Place.Company);
            Assert.That(_map.CurrentScene, Is.EqualTo("street"));
            for (int i = 0; i < 40; i++)
            {
                _map.Step(0.25f);
            }

            Assert.That(_map.CurrentScene, Is.EqualTo("company"));
        }

        [TestCase("street")]
        [TestCase("home")]
        [TestCase("school")]
        [TestCase("playground")]
        [TestCase("academy")]
        [TestCase("company")]
        public void EverySceneIsBuilt(string name)
        {
            var assets = AssetDatabase.LoadAssetAtPath<UiAssets>("Assets/_Project/Art/UI/UiAssets.asset");
            Assert.That(assets.Scenes.Find(name).back, Is.Not.Null);
        }

        [TestCase("walk")]
        [TestCase("study")]
        [TestCase("play")]
        [TestCase("sports")]
        [TestCase("draw")]
        [TestCase("rest")]
        [TestCase("tired")]
        public void EveryActionMovesDifferentlyFromBreathing(string action)
        {
            Vector3 motion = TownMap.Motion(action, 0.4f);
            Assert.That((motion - TownMap.Motion("idle", 0.4f)).magnitude, Is.GreaterThan(0.05f));
        }

        [Test]
        public void ChangingActionEasesInsteadOfJumping()
        {
            _map.Step(0.5f);
            float before = Body().localEulerAngles.z;
            _map.SetAction("rest");
            _map.Step(0.001f);
            Assert.That(Mathf.Abs(Mathf.DeltaAngle(before, Body().localEulerAngles.z)), Is.LessThan(1f));
            _map.Step(1f);
            float rest = TownMap.Motion("rest", 1.501f).y;
            Assert.That(Mathf.Abs(Mathf.DeltaAngle(rest, Body().localEulerAngles.z)), Is.LessThan(0.5f));
        }

        [Test]
        public void TurnsAroundGraduallyOnTheStreet()
        {
            _map.Teleport(Place.Company); // 집까지 멀어서 0.35초 안에 도착하지 않아요
            _map.WalkTo(Place.Home);
            _map.Step(0.05f);
            Assert.That(Body().localScale.x, Is.InRange(-0.99f, 0.99f));
            _map.Step(0.3f);
            Assert.That(Body().localScale.x, Is.EqualTo(-1f));
        }

        [Test]
        public void StartsWalkingSlowly()
        {
            _map.WalkTo(Place.Company);
            Vector2 start = _map.Position;
            _map.Step(0.05f);
            float first = Vector2.Distance(start, _map.Position);
            _map.Step(0.4f);
            Vector2 cruise = _map.Position;
            _map.Step(0.05f);
            Assert.That(first, Is.LessThan(Vector2.Distance(cruise, _map.Position) * 0.7f));
        }

        // 캐릭터("캐릭터") 아래 "몸"이 자세를 받는 곳이에요.
        private RectTransform Body()
        {
            foreach (RectTransform rect in _root.GetComponentsInChildren<RectTransform>(true))
            {
                if (rect.name == "몸" && rect.parent.name == "캐릭터")
                {
                    return rect;
                }
            }

            throw new AssertionException("캐릭터 몸을 찾지 못했어요");
        }
    }
}
