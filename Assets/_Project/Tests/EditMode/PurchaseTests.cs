using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NthLife.Characters;
using NthLife.DataModels;
using NUnit.Framework;

namespace NthLife.Tests
{
    /// <summary>
    /// 결제 상품 지급 규칙이에요: 같은 거래 번호는 한 번만, 옷장에만 넣고 코인·돈은 건드리지 않아요 (게시판 29, 결정 649).
    /// </summary>
    public sealed class PurchaseTests
    {
        private const string Suit = "outfit_premium_white_suit";

        private Wardrobe _wardrobe;
        private AccountData _account;

        [SetUp]
        public void SetUp()
        {
            _wardrobe = new Wardrobe(TestData.Outfits());
            _account = new AccountData();
        }

        [Test]
        public void SameTransactionIsGrantedOnce()
        {
            var bought = new StoreTransaction("t1", Suit);
            Assert.That(Grant(bought, 100L), Is.EqualTo(GrantResult.Granted));
            Assert.That(Grant(bought, 200L), Is.EqualTo(GrantResult.AlreadyGranted));
            Assert.That(_account.closet.owned, Is.EqualTo(new[] { "premium_white_suit" }));
            Assert.That(_account.purchases.Count, Is.EqualTo(1));
            PurchaseData record = _account.purchases[0];
            Assert.That((record.transaction_id, record.product_id, record.bought_at), Is.EqualTo(("t1", Suit, 100L)));
        }

        [TestCase("", Suit)]
        [TestCase(null, Suit)]
        [TestCase("t1", "outfit_nothing")]
        [TestCase("t1", "")]
        [TestCase("t1", null)]
        public void BadTransactionIsNotRecorded(string id, string product)
        {
            Assert.That(Grant(new StoreTransaction(id, product), 1L), Is.EqualTo(GrantResult.Rejected));
            Assert.That(_account.purchases, Is.Empty);
            Assert.That(_account.closet.owned, Is.Empty);
        }

        // 유료 상품은 옷만 줘요: 코인·환생석·입은 옷은 그대로예요 (명세서 8-4, 정정당당).
        [Test]
        public void GrantOnlyAddsTheOutfit()
        {
            _account.closet.coins = 7;
            _account.closet.equipped = "shop_mint_hoodie";
            _account.rebirth_stones = 3;
            Grant(new StoreTransaction("t1", Suit), 1L);
            Assert.That(_account.closet.coins, Is.EqualTo(7));
            Assert.That(_account.closet.equipped, Is.EqualTo("shop_mint_hoodie"));
            Assert.That(_account.rebirth_stones, Is.EqualTo(3));
        }

        [Test]
        public void RestoreGivesBackRecordedOutfitsAndCanRepeat()
        {
            Grant(new StoreTransaction("t1", Suit), 1L);
            _account.closet.owned.Clear();
            var nothing = new StoreTransaction[0];
            Assert.That(Purchases.Restore(_account, _wardrobe, nothing, 2L), Is.EqualTo(1));
            Assert.That(Purchases.Restore(_account, _wardrobe, nothing, 3L), Is.Zero);
            Assert.That(_account.closet.owned, Is.EqualTo(new[] { "premium_white_suit" }));
            Assert.That(_account.purchases.Count, Is.EqualTo(1), "복원은 내역을 늘리지 않아요");
        }

        [Test]
        public void RestoreGrantsPastStoreTransactionsOnce()
        {
            var store = new FakeStore();
            store.Buy(Suit, bought => Assert.That(bought.HasValue, Is.True));
            store.Buy("outfit_premium_campus", bought => Assert.That(bought.HasValue, Is.True));
            IReadOnlyList<StoreTransaction> past = null;
            store.Past(found => past = found);
            Assert.That(Purchases.Restore(_account, _wardrobe, past, 1L), Is.EqualTo(2));
            Assert.That(Purchases.Restore(_account, _wardrobe, past, 2L), Is.Zero);
            Assert.That(_account.purchases.Count, Is.EqualTo(2));
        }

        // 광고 제거는 옷이 아니라 계정에 표시해요. 코인·환생석은 그대로예요 (명세서 8-2, 결정 735).
        [Test]
        public void RemoveAdsMarksTheAccountOnce()
        {
            var bought = new StoreTransaction("t1", Purchases.RemoveAds);
            Assert.That(Grant(bought, 1L), Is.EqualTo(GrantResult.Granted));
            Assert.That(Grant(bought, 2L), Is.EqualTo(GrantResult.AlreadyGranted));
            Assert.That(_account.ad_removed, Is.True);
            Assert.That(_account.closet.owned, Is.Empty);
            Assert.That((_account.closet.coins, _account.rebirth_stones), Is.EqualTo((0, 0)));
            Assert.That(_account.purchases.Count, Is.EqualTo(1));
        }

        // 묶음은 적힌 만큼만 주고, 같은 거래는 한 번만 줘요 (결정 739).
        [TestCase("stones_30", 30, 0)]
        [TestCase("stones_100", 100, 0)]
        [TestCase("stones_300", 300, 0)]
        [TestCase("coins_100", 0, 100)]
        [TestCase("coins_330", 0, 330)]
        [TestCase("coins_1000", 0, 1000)]
        public void PackGivesItsAmountOnce(string product, int stones, int coins)
        {
            var bought = new StoreTransaction("t1", product);
            Assert.That(Grant(bought, 1L), Is.EqualTo(GrantResult.Granted));
            Assert.That(Grant(bought, 2L), Is.EqualTo(GrantResult.AlreadyGranted));
            Assert.That((_account.rebirth_stones, _account.closet.coins), Is.EqualTo((stones, coins)));
            Assert.That(Grant(new StoreTransaction("t2", product), 3L), Is.EqualTo(GrantResult.Granted), "또 살 수 있어요");
            Assert.That((_account.rebirth_stones, _account.closet.coins), Is.EqualTo((stones * 2, coins * 2)));
        }

        [Test]
        public void SixPacksAreListedOnce()
        {
            Assert.That(CurrencyPacks.All.Select(pack => pack.Product), Is.EqualTo(new[]
                { "stones_30", "stones_100", "stones_300", "coins_100", "coins_330", "coins_1000" }));
            Assert.That(CurrencyPacks.All.Select(pack => pack.Name), Is.EqualTo(new[]
                { "환생석 30개", "환생석 100개", "환생석 300개", "코인 100개", "코인 330개", "코인 1,000개" }));
            Assert.That(CurrencyPacks.Find("remove_ads"), Is.Null);
            Assert.That(CurrencyPacks.Find(null), Is.Null);
        }

        // 쓰면 없어지는 상품이라 복원으로 다시 받지 못해요. 계정을 지운 뒤에도 같아요.
        [Test]
        public void RestoreNeverGivesPacksAgain()
        {
            Grant(new StoreTransaction("t1", "stones_30"), 1L);
            _account.rebirth_stones = 0;
            var past = new[] { new StoreTransaction("t1", "stones_30"), new StoreTransaction("t2", "coins_100") };
            Assert.That(Purchases.Restore(_account, _wardrobe, past, 2L), Is.Zero);
            Assert.That((_account.rebirth_stones, _account.closet.coins), Is.EqualTo((0, 0)));
            Assert.That(_account.purchases.Count, Is.EqualTo(1));
        }

        [Test]
        public void RestoreBringsBackRemoveAds()
        {
            Grant(new StoreTransaction("t1", Purchases.RemoveAds), 1L);
            _account.ad_removed = false;
            var nothing = new StoreTransaction[0];
            Assert.That(Purchases.Restore(_account, _wardrobe, nothing, 2L), Is.EqualTo(1));
            Assert.That(_account.ad_removed, Is.True);
            Assert.That(Purchases.Restore(_account, _wardrobe, nothing, 3L), Is.Zero);
        }

        // 기록에 있는 상품이 데이터에서 사라져도 복원이 죽지 않아요.
        [Test]
        public void RestoreSkipsProductsTheDataNoLongerHas()
        {
            _account.purchases.Add(new PurchaseData { transaction_id = "old", product_id = "gone", bought_at = 1L });
            Assert.That(Purchases.Restore(_account, _wardrobe, new StoreTransaction[0], 2L), Is.Zero);
            Assert.That(_account.closet.owned, Is.Empty);
        }

        // 가짜 결제는 출시 빌드에 아예 없어야 해요: 파일 전체와 만드는 곳이 정확히 에디터 전용이에요.
        [Test]
        public void FakeStoreIsCompiledOnlyInTheEditor()
        {
            string[] store = Lines("Assets/_Project/Scripts/Characters/FakeStore.cs");
            Assert.That((store.First(), store.Last()), Is.EqualTo(("#if UNITY_EDITOR", "#endif")));
            Assert.That(store.Count(line => line.StartsWith("#")), Is.EqualTo(2), "다른 갈래가 없어요");
            string[] maker = Lines("Assets/_Project/Scripts/UI/PrototypeGameController.Store.cs");
            int use = Array.FindIndex(maker, line => line.Contains("new FakeStore("));
            int guard = Array.FindLastIndex(maker, use, line => line.StartsWith("#"));
            Assert.That(maker[guard], Is.EqualTo("#if UNITY_EDITOR"));
        }

        private static string[] Lines(string path) =>
            File.ReadAllLines(path).Select(line => line.Trim()).Where(line => line.Length > 0).ToArray();

        private GrantResult Grant(StoreTransaction transaction, long at) =>
            Purchases.Grant(_account, _wardrobe, transaction, at);
    }
}
