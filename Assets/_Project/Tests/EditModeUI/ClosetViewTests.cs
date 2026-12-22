using TMPro;
using System.Linq;
using NthLife.Characters;
using NthLife.DataModels;
using NthLife.Life;
using NthLife.Tests;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace NthLife.UI.Tests
{
    /// <summary>
    /// 옷장 아래 버튼이 고른 옷의 상태(기본·결제·가진 옷·코인)에 맞고, 화면이 부드럽게 나타나요 (결정 299, 301).
    /// </summary>
    public sealed class ClosetViewTests
    {
        private Wardrobe _wardrobe;
        private ClosetData _data;
        private Closet _closet;

        [SetUp]
        public void SetUp()
        {
            var parts = AssetDatabase.LoadAssetAtPath<CharacterParts>("Assets/_Project/Art/UI/CharacterParts.asset");
            _wardrobe = parts.Wardrobe;
            _data = new ClosetData { coins = 100 };
            _closet = new Closet(_data);
        }

        [Test]
        public void DefaultOutfitCanBeWornAgain()
        {
            Assert.That(ClosetView.ActionFor(null, _closet, "male", "high"), Is.EqualTo(("기본 착장을 입는 중", false)));
            _data.owned.Add("shop_mint_hoodie");
            _closet.Equip("shop_mint_hoodie");
            Assert.That(ClosetView.ActionFor(null, _closet, "male", "high").Item2, Is.True);
        }

        [Test]
        public void CoinPriceDecidesWhetherItCanBeBought()
        {
            (string label, bool enabled) cheap = ClosetView.ActionFor(Find("shop_mint_hoodie"), _closet, "male", "high");
            (string label, bool enabled) dear = ClosetView.ActionFor(Find("shop_doctor"), _closet, "male", "high");
            Assert.That(cheap, Is.EqualTo(("80코인으로 사기", true)));
            Assert.That(dear.enabled, Is.False);
            Assert.That(dear.label, Does.Contain("100/300"));
        }

        [Test]
        public void PaidItemsWaitForTheStore()
        {
            _data.coins = 99999;
            (string label, bool enabled) paid = ClosetView.ActionFor(Find("premium_campus"), _closet, "female", "high");
            Assert.That(paid.enabled, Is.False);
            Assert.That(paid.label, Does.Contain("결제 준비 중"));
        }

        [Test]
        public void OwnedOutfitThatDoesNotFitCannotBeWornYet()
        {
            _data.owned.Add("shop_doctor");
            (string label, bool enabled) kid = ClosetView.ActionFor(Find("shop_doctor"), _closet, "male", "elementary");
            Assert.That(kid.enabled, Is.False);
            Assert.That(ClosetView.ActionFor(Find("shop_doctor"), _closet, "male", "worker"), Is.EqualTo(("입기", true)));
        }

        // 다른 옷을 미리 봐도 목록 첫 칸은 늘 기본 착장 그림이에요 (게시판 26).
        [Test]
        public void FirstTileKeepsTheDefaultOutfitWhilePreviewing()
        {
            var assets = AssetDatabase.LoadAssetAtPath<UiAssets>("Assets/_Project/Art/UI/UiAssets.asset");
            var root = new GameObject("root", typeof(RectTransform), typeof(Canvas));
            try
            {
                ClosetView view = new GameObject("옷장", typeof(RectTransform)).AddComponent<ClosetView>();
                view.transform.SetParent(root.transform, false);
                view.EnsureBuilt(new UiFactory(assets));
                string track = Places.TrackOf(TestData.GeneralHigh);
                view.Open(_closet, new Appearance(), "female", "high", track);
                view.Select("shop_mint_hoodie");
                CharacterRig[] figures = view.GetComponentsInChildren<CharacterRig>(); // 미리 보기, 첫 칸, ...
                Assert.That(figures[0].OutfitId, Is.EqualTo("shop_mint_hoodie"));
                Assert.That(figures[1].OutfitId, Is.EqualTo(_wardrobe.DefaultFor("female", "high", track).id));
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        // 살 길이 아직 없는 결제 옷은 목록에서 숨겨요 (임시).
        [Test]
        public void PaidOutfitsAreHiddenUntilTheStoreExists()
        {
            var assets = AssetDatabase.LoadAssetAtPath<UiAssets>("Assets/_Project/Art/UI/UiAssets.asset");
            var root = new GameObject("root", typeof(RectTransform), typeof(Canvas));
            try
            {
                ClosetView view = new GameObject("옷장", typeof(RectTransform)).AddComponent<ClosetView>();
                view.transform.SetParent(root.transform, false);
                view.EnsureBuilt(new UiFactory(assets));
                view.Open(_closet, new Appearance(), "female", "high", Places.TrackOf(TestData.GeneralHigh));
                string shown = string.Concat(view.GetComponentsInChildren<TMP_Text>().Select(t => t.text));
                Assert.That(shown, Does.Not.Contain("결제 상품").And.Not.Contain("로드맵"));
                Assert.That(ClosetView.ActionFor(Find("premium_campus"), _closet, "female", "high").label,
                    Does.Not.Contain("로드맵"));
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void ScreensRiseInQuicklyThenSettle()
        {
            Assert.That(ScreenView.EnterAt(0f), Is.EqualTo(new Vector2(0f, 1f)));
            Vector2 half = ScreenView.EnterAt(ScreenView.EnterSeconds / 2f);
            Assert.That(half.x, Is.GreaterThan(0.8f));
            Assert.That(ScreenView.EnterAt(ScreenView.EnterSeconds), Is.EqualTo(new Vector2(1f, 0f)));
        }

        private OutfitData Find(string id) => _wardrobe.Find(id);
    }
}
