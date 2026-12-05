using NthLife.UI.Editor;
using NUnit.Framework;
using UnityEngine;

namespace NthLife.UI.Tests
{
    /// <summary>
    /// 자홍색 배경을 지우고 발끝을 아래 가운데에 맞춰요 (아트 가이드 4·5장).
    /// </summary>
    public sealed class SpriteCutoutTests
    {
        private static readonly Color32 Magenta = new Color32(255, 0, 255, 255);
        private static readonly Color32 Ink = new Color32(59, 47, 42, 255);
        private static readonly Color32 Pink = new Color32(255, 120, 180, 255);

        private static Color32[] Canvas(int width, int height, RectInt body, Color32 color)
        {
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    pixels[y * width + x] = body.Contains(new Vector2Int(x, y)) ? color : Magenta;
                }
            }

            return pixels;
        }

        [Test]
        public void BackgroundAndEnclosedHolesBecomeTransparent()
        {
            Color32[] pixels = Canvas(20, 20, new RectInt(4, 4, 12, 12), Ink);
            pixels[10 * 20 + 10] = Magenta;
            Color32[] result = SpriteCutout.RemoveKey(pixels, 20, 20);
            Assert.That(result[0].a, Is.EqualTo(0));
            Assert.That(result[10 * 20 + 10].a, Is.EqualTo(0));
            Assert.That(result[5 * 20 + 5], Is.EqualTo(Ink));
        }

        // 생성 모델이 준 배경은 자홍색이 고르지 않아요 (실제 그림에서 잰 값).
        [Test]
        public void UnevenGeneratedBackgroundIsRemoved()
        {
            Color32[] pixels = Canvas(20, 20, new RectInt(8, 8, 4, 4), Ink);
            pixels[0] = new Color32(249, 63, 241, 255);
            pixels[19] = new Color32(240, 70, 224, 255);
            Color32[] result = SpriteCutout.RemoveKey(pixels, 20, 20);
            Assert.That(SpriteCutout.OpaqueBounds(result, 20, 20), Is.EqualTo(new RectInt(8, 8, 4, 4)));
        }

        [Test]
        public void BlendedEdgeLosesMagentaTint()
        {
            Color32[] pixels = Canvas(20, 20, new RectInt(4, 4, 12, 12), Ink);
            pixels[10 * 20 + 3] = new Color32(157, 24, 148, 255);
            Color32 edge = SpriteCutout.RemoveKey(pixels, 20, 20)[10 * 20 + 3];
            Assert.That(edge.a, Is.GreaterThan(0).And.LessThan(255));
            Assert.That(Mathf.Min(edge.r, edge.b) - edge.g, Is.LessThanOrEqualTo(1));
        }

        // 다리 사이처럼 좁은 틈은 완전한 배경색 없이 어두운 자홍색만 남아요.
        [Test]
        public void NarrowGapTintIsRemovedWithoutNearbyBackground()
        {
            Color32[] pixels = Canvas(20, 20, new RectInt(2, 2, 16, 16), Ink);
            pixels[10 * 20 + 10] = new Color32(140, 20, 130, 255);
            Color32 gap = SpriteCutout.RemoveKey(pixels, 20, 20)[10 * 20 + 10];
            Assert.That(Mathf.Min(gap.r, gap.b) - gap.g, Is.LessThanOrEqualTo(1));
            Assert.That(gap.a, Is.LessThan(255));
        }

        [Test]
        public void PinkInsideTheCharacterIsKept()
        {
            Color32[] pixels = Canvas(20, 20, new RectInt(2, 2, 16, 16), Ink);
            pixels[10 * 20 + 10] = Pink;
            Assert.That(SpriteCutout.RemoveKey(pixels, 20, 20)[10 * 20 + 10], Is.EqualTo(Pink));
        }

        [Test]
        public void NormalizePlacesFeetAtBottomCenterWithTargetHeight()
        {
            Color32[] pixels = SpriteCutout.RemoveKey(Canvas(40, 40, new RectInt(2, 20, 10, 20), Ink), 40, 40);
            Color32[] result = SpriteCutout.Normalize(pixels, 40, 40, 100, 200, 0.5f);
            RectInt box = SpriteCutout.OpaqueBounds(result, 100, 200);
            Assert.That(box.yMin, Is.EqualTo(SpriteCutout.FootMargin(200)));
            Assert.That(box.height, Is.EqualTo(100).Within(1));
            Assert.That(box.width, Is.EqualTo(50).Within(1));
            Assert.That(box.center.x, Is.EqualTo(50f).Within(1f));
        }

        [Test]
        public void NormalizeShrinksWideCharacterToFitTheCanvas()
        {
            Color32[] pixels = SpriteCutout.RemoveKey(Canvas(40, 40, new RectInt(0, 10, 40, 10), Ink), 40, 40);
            Color32[] result = SpriteCutout.Normalize(pixels, 40, 40, 50, 100, 0.9f);
            Assert.That(SpriteCutout.OpaqueBounds(result, 50, 100).width, Is.LessThanOrEqualTo(50));
        }

        [Test]
        public void EmptyImageThrows()
        {
            Color32[] pixels = SpriteCutout.RemoveKey(Canvas(10, 10, new RectInt(0, 0, 0, 0), Ink), 10, 10);
            Assert.That(() => SpriteCutout.Normalize(pixels, 10, 10, 20, 30, 0.5f),
                Throws.InvalidOperationException);
        }

        private static Color32[] TwoFigures()
        {
            Color32[] pixels = Canvas(60, 20, new RectInt(5, 2, 10, 16), Ink);
            for (int y = 2; y < 10; y++)
            {
                for (int x = 35; x < 50; x++)
                {
                    pixels[y * 60 + x] = Ink;
                }
            }

            pixels[10 * 60 + 25] = Ink;
            return SpriteCutout.RemoveKey(pixels, 60, 20);
        }

        [Test]
        public void SheetSplitsIntoFiguresLeftToRightAndIgnoresSpecks()
        {
            Assert.That(SpriteCutout.SplitColumns(TwoFigures(), 60, 20),
                Is.EqualTo(new[] { new Vector2Int(5, 15), new Vector2Int(35, 50) }));
        }

        [Test]
        public void IsolateKeepsOnlyTheChosenColumns()
        {
            Color32[] result = SpriteCutout.Isolate(TwoFigures(), 60, new Vector2Int(35, 50));
            Assert.That(SpriteCutout.OpaqueBounds(result, 60, 20), Is.EqualTo(new RectInt(35, 2, 15, 8)));
        }

        [Test]
        public void SheetNameListsOneKeyPerFigure()
        {
            Assert.That(SpriteCutout.SheetKeys("female_elementary+middle+high"),
                Is.EqualTo(new[] { "female_elementary", "female_middle", "female_high" }));
            Assert.That(SpriteCutout.SheetKeys("male_senior"), Is.EqualTo(new[] { "male_senior" }));
        }

        [Test]
        public void ActionSheetListsTwoFrames()
        {
            Assert.That(SpriteCutout.SheetKeys("male_elementary_walk"),
                Is.EqualTo(new[] { "male_elementary_walk_1", "male_elementary_walk_2" }));
            Assert.That(SpriteCutout.SheetKeys("female_high_science_study"),
                Is.EqualTo(new[] { "female_high_science_study_1", "female_high_science_study_2" }));
        }

        [TestCase("male_elementary_walk_1", 0.70f)]
        [TestCase("female_middle_rest_2", 0.60f)]
        public void SittingActionsAreShorter(string key, float expected)
        {
            Assert.That(SpriteCutout.HeightRatio(key), Is.EqualTo(expected).Within(0.001f));
        }

        [TestCase("male_elementary_dance")]
        [TestCase("male_elementary_dance_walk_x")]
        [TestCase("anchor_male_v1")]
        [TestCase("male_elementary+baby")]
        [TestCase("male")]
        public void UnknownSheetNameListsNothing(string name)
        {
            Assert.That(SpriteCutout.SheetKeys(name), Is.Empty);
        }

        [TestCase("male_elementary", 0.70f)]
        [TestCase("female_senior", 0.92f)]
        public void HeightRatioFollowsTheArtGuide(string key, float expected)
        {
            Assert.That(SpriteCutout.HeightRatio(key), Is.EqualTo(expected).Within(0.001f));
        }

        [TestCase("male_baby")]
        [TestCase("notes")]
        public void UnknownFileNameHasNoRatio(string key)
        {
            Assert.That(SpriteCutout.HeightRatio(key), Is.EqualTo(0f));
        }
    }
}
