using NthLife.Characters;
using NthLife.DataModels;
using NthLife.Life;
using NUnit.Framework;
using TMPro;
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

        // 입은 채로 단계가 바뀌어 못 입게 된 옷은 "입는 중"이 아니에요 (게시판 65).
        [Test]
        public void WornOutfitThatNoLongerFitsSaysSo()
        {
            _data.owned.Add("shop_doctor");
            _closet.Equip("shop_doctor");
            OutfitData worn = Find("shop_doctor");
            Assert.That(ClosetView.ActionFor(worn, _closet, "male", "worker"), Is.EqualTo(("입는 중", false)));
            Assert.That(ClosetView.ActionFor(worn, _closet, "male", "elementary"),
                Is.EqualTo(("지금 단계에서는 못 입어요", false)));
        }

        // 지금 단계에서 못 입는 옷은 팔지 않고 언제부터 입는지 알려요 (게시판 65).
        [Test]
        public void ClothesForALaterStageAreNotSold()
        {
            _closet.Earn(1000);
            OutfitData researcher = Find("shop_researcher");
            Assert.That(ClosetView.ActionFor(researcher, _closet, "female", "high"),
                Is.EqualTo(("대학부터 입어요", false)));
            Assert.That(ClosetView.ActionFor(researcher, _closet, "female", "university"),
                Is.EqualTo(("250코인으로 사기", true)));
            OutfitData premium = Find("premium_campus");
            Assert.That(ClosetView.ActionFor(premium, _closet, "female", "elementary").enabled, Is.False);
            Assert.That(ClosetView.ActionFor(Find("shop_suit"), _closet, "female", "elementary"),
                Is.EqualTo(("중학교부터 입어요", false)));
        }

        // 회사원 판에서 옷장을 열면 기본 착장이 회사원 정장이에요 (게시판 65).
        [Test]
        public void OfficeWorkerOpensTheClosetInASuit()
        {
            using TownRig rig = TownRig.AtWork(WorkPlay.Begin(Career.Office));
            rig.Call("OpenCloset");
            var texts = rig.Get<ClosetView>("_closetView").GetComponentsInChildren<TMP_Text>(true);
            Assert.That(System.Array.Exists(texts, text => text.text == "기본 착장 · 회사원 정장"), Is.True);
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
