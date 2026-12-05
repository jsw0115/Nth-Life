using NthLife.Characters;
using NthLife.DataModels;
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
