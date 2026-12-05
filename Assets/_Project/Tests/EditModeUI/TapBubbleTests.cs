using System.Linq;
using NthLife.Life;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace NthLife.UI.Tests
{
    /// <summary>
    /// 수업 중 말풍선(흰 둥근 말풍선 + 도트 음표 + 이름표 띠): 튀어나오기, 흔들림, 수명 깜빡임, 누르기, 숨김
    /// (하루 흐름 구현 계획 Task 5b).
    /// </summary>
    public sealed class TapBubbleTests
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

        [Test]
        public void PopsInFromSmallAndSettlesAtFullSize()
        {
            TapBubble bubble = Build();
            bubble.Show("언어!", 4f);
            Assert.That(bubble.Shown, Is.True);
            Assert.That(bubble.Scale, Is.LessThan(0.9f), "막 나타날 때는 작아요");
            bubble.Step(0.5f);
            Assert.That(bubble.Scale, Is.EqualTo(1f).Within(0.001f));
            Assert.That(bubble.Alpha, Is.EqualTo(1f));
            Assert.That(bubble.Label, Is.EqualTo("언어!"));
        }

        [Test]
        public void BobsUpAndDownWhileShown()
        {
            TapBubble bubble = Build();
            bubble.Show("언어!", 4f);
            var heights = new System.Collections.Generic.HashSet<float>();
            for (int i = 0; i < 10; i++)
            {
                bubble.Step(0.1f);
                heights.Add(Mathf.Round(bubble.Bob * 100f));
            }

            Assert.That(heights.Count, Is.GreaterThan(2));
        }

        [Test]
        public void BlinksOnlyInTheLastSecond()
        {
            TapBubble bubble = Build();
            bubble.Show("언어!", 3f);
            for (int i = 0; i < 8; i++)
            {
                bubble.Step(0.07f);
                Assert.That(bubble.Alpha, Is.EqualTo(1f), "수명이 넉넉하면 깜빡이지 않아요");
            }

            var alphas = new System.Collections.Generic.HashSet<float>();
            for (int i = 0; i < 8; i++)
            {
                bubble.Show("언어!", 0.9f - i * 0.07f);
                bubble.Step(0.07f);
                alphas.Add(bubble.Alpha);
            }

            Assert.That(alphas, Does.Contain(1f));
            Assert.That(alphas.Min(), Is.LessThan(0.6f), "1초 이하면 흐려졌다 돌아와요");
        }

        [Test]
        public void PressGrowsThenDisappearsAndFiresOnce()
        {
            TapBubble bubble = Build();
            int taps = 0;
            bubble.Wire(() => taps++);
            bubble.Show("언어!", 4f);
            bubble.Step(0.5f);
            Button button = bubble.GetComponentsInChildren<Button>(true).First();
            button.onClick.Invoke();
            button.onClick.Invoke();
            Assert.That(taps, Is.EqualTo(1), "한 번만 받아요");
            bubble.Hide();
            Assert.That(bubble.Shown, Is.True, "누른 뒤 커졌다 사라지는 동안은 남아 있어요");
            bubble.Step(0.08f);
            Assert.That(bubble.Scale, Is.GreaterThan(1f));
            bubble.Step(0.5f);
            Assert.That(bubble.Shown, Is.False);
        }

        [Test]
        public void HideWithoutPressVanishesAtOnce()
        {
            TapBubble bubble = Build();
            bubble.Show("언어!", 4f);
            bubble.Hide();
            Assert.That(bubble.Shown, Is.False);
            bubble.Show(null, 0f);
            Assert.That(bubble.Shown, Is.False);
        }

        [Test]
        public void TouchAreaIsAtLeast44PointsAndArtIsDrawn()
        {
            TapBubble bubble = Build();
            var rect = (RectTransform)bubble.transform;
            Assert.That(rect.sizeDelta.x, Is.GreaterThanOrEqualTo(UiFactory.Px(44f)));
            Assert.That(rect.sizeDelta.y, Is.GreaterThanOrEqualTo(UiFactory.Px(44f)));
            Image icon = bubble.GetComponentsInChildren<Image>(true).First(i => i.name == "말풍선 그림");
            Assert.That(icon.sprite, Is.Not.Null, "흰 말풍선과 음표는 도트로 그려요");
            Assert.That(bubble.GetComponentsInChildren<TMP_Text>(true).Length, Is.EqualTo(1), "이름표 띠 글자");
        }

        [Test]
        public void BubbleArtIsAWhiteRoundBalloonWithATailAndANote()
        {
            Sprite sprite = PixelIcons.NoteBubble();
            Texture2D tex = sprite.texture;
            Color32 middleTop = tex.GetPixel(tex.width / 2, tex.height - 3);
            Assert.That(middleTop.r, Is.EqualTo(255), "위쪽 안은 흰 바탕");
            Assert.That(tex.GetPixel(0, tex.height - 1).a, Is.EqualTo(0f), "둥글어서 모서리는 비어요");
            Assert.That(tex.GetPixel(tex.width / 2, 0).a, Is.GreaterThan(0f), "아래 가운데로 꼬리가 나와요");
            bool hasNote = false;
            for (int x = 0; x < tex.width; x++)
            {
                for (int y = 0; y < tex.height; y++)
                {
                    Color c = tex.GetPixel(x, y);
                    hasNote |= c.a > 0.9f && c.r > 0.7f && c.g < 0.5f;
                }
            }

            Assert.That(hasNote, Is.True, "붉은 음표가 있어요");
        }

        [TestCase(0f, 10f, -100f, 100f, 0f)]
        [TestCase(-95f, 10f, -100f, 100f, -90f)]
        [TestCase(95f, 10f, -100f, 100f, 90f)]
        [TestCase(50f, 30f, -20f, 20f, 0f)]
        public void KeepInsideHoldsTheBubbleOnScreen(float at, float half, float min, float max, float expected)
        {
            Assert.That(TapBubble.KeepInside(at, half, min, max), Is.EqualTo(expected));
        }

        [Test]
        public void MapBubbleUsesThePixelBalloon()
        {
            _root = new GameObject("root", typeof(RectTransform));
            TownMap map = TownMap.Create(Factory(), _root.transform);
            map.SetLook("male", "high", null);
            map.Teleport(Place.School);
            map.Wire();
            map.SetTapBubble("언어!", 4f);
            map.Step(0.5f);
            Assert.That(map.GetComponentInChildren<TapBubble>(true).Shown, Is.True);
            Assert.That(map.TapBubbleLabel, Is.EqualTo("언어!"));
        }

        [Test]
        public void ActiveSpeedIsHighlighted()
        {
            _root = new GameObject("root", typeof(RectTransform), typeof(Canvas));
            var go = new GameObject("GradeView", typeof(RectTransform));
            go.transform.SetParent(_root.transform, false);
            GradeView view = go.AddComponent<GradeView>();
            view.EnsureBuilt(Factory());
            view.SetSpeed(1);
            Assert.That(view.SpeedLabel, Is.EqualTo("1x"));
            Assert.That(view.SpeedHighlighted, Is.False);
            view.SetSpeed(2);
            Assert.That(view.SpeedLabel, Is.EqualTo("2x"));
            Assert.That(view.SpeedHighlighted, Is.True);
            view.SetSpeed(4);
            Assert.That(view.SpeedLabel, Is.EqualTo("4x"));
            Assert.That(view.SpeedHighlighted, Is.True);
        }

        private static UiFactory Factory()
        {
            return new UiFactory(AssetDatabase.LoadAssetAtPath<UiAssets>("Assets/_Project/Art/UI/UiAssets.asset"));
        }

        private TapBubble Build()
        {
            _root = new GameObject("root", typeof(RectTransform));
            return TapBubble.Create(Factory(), (RectTransform)_root.transform);
        }
    }
}
