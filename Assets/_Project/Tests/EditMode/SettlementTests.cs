using System;
using NthLife.DataModels;
using NthLife.Life;
using NUnit.Framework;

namespace NthLife.Tests
{
    /// <summary>인생 정산과 유산이에요 (구현계획_엔딩대물림 Task 6, G12·G13). 값은 모두 초안이에요.</summary>
    public sealed class SettlementTests
    {
        // 기본값은 3단계 집에서 시작해 60세에 마친, 채운 엔딩이 없는 인생이에요.
        private static SettlementInput Life(params EndingKind[] filled)
        {
            return new SettlementInput { Filled = filled, Age = 60, Health = 80, Mental = 80, StartTier = 2 };
        }

        private static SettlementResult Settle(SettlementInput input) => Settlement.Apply(new AccountData(), input);

        [TestCase(-1L, 0)]
        [TestCase(99_999_999L, 0)]
        [TestCase(100_000_000L, 1)]
        [TestCase(299_999_999L, 1)]
        [TestCase(300_000_000L, 2)]
        [TestCase(700_000_000L, 3)]
        [TestCase(1_499_999_999L, 3)]
        [TestCase(1_500_000_000L, 4)]
        public void TierBoundaries(long netWorth, int tier)
        {
            Assert.AreEqual(tier, LegacyRules.TierOf(netWorth));
        }

        [Test]
        public void AlbumIsBestBadgesAreAll()
        {
            var account = new AccountData();
            SettlementInput input = Life(EndingKind.FullRetirement, EndingKind.Cto, EndingKind.FullRetirement);
            input.Name = "하늘";
            input.Rank = "부장";
            input.Family = "배우자, 자녀 2";
            input.NetWorth = 300_000_000L;
            input.PlaySeconds = 1234;
            input.Children = new[] { new Child("별", Sex.Girl, 8), new Child("솔", Sex.Boy, 12) };

            SettlementResult result = Settlement.Apply(account, input);

            Assert.AreEqual(EndingKind.Cto, result.Album);
            CollectionAssert.AreEqual(new[] { EndingKind.Cto, EndingKind.FullRetirement }, result.Badges);
            CollectionAssert.AreEqual(new[] { "Cto", "FullRetirement" }, account.badges);
            Assert.AreEqual(20, result.Stones);
            Assert.AreEqual(20, account.rebirth_stones);
            AssertAlbum(account);
            AssertLegacy(account);
        }

        private static void AssertAlbum(AccountData account)
        {
            Assert.AreEqual(1, account.life_album.Count);
            AlbumEntry entry = account.life_album[0];
            Assert.AreEqual("Cto", entry.ending);
            Assert.AreEqual("하늘", entry.name);
            Assert.AreEqual(60, entry.age);
            Assert.AreEqual("부장", entry.rank);
            Assert.AreEqual(300_000_000L, entry.net_worth);
            Assert.AreEqual("배우자, 자녀 2", entry.family);
            Assert.AreEqual(1234, entry.play_seconds);
        }

        private static void AssertLegacy(AccountData account)
        {
            Assert.IsTrue(account.legacy.pending);
            Assert.AreEqual(2, account.legacy.tier);
            Assert.AreEqual(2, account.legacy.children.Count);
            Assert.AreEqual("별", account.legacy.children[0].name);
            Assert.AreEqual("female", account.legacy.children[0].sex);
            Assert.AreEqual("솔", account.legacy.children[1].name);
            Assert.AreEqual("male", account.legacy.children[1].sex);
        }

        [Test]
        public void HappyOldOnlyAt100()
        {
            SettlementInput input = Life();
            input.Age = 99;
            CollectionAssert.IsEmpty(Settle(input).Badges);

            input.Age = 100;
            CollectionAssert.AreEqual(new[] { EndingKind.HappyOld }, Settle(input).Badges);

            input.Filled = new[] { EndingKind.HappyOld };
            CollectionAssert.AreEqual(new[] { EndingKind.HappyOld }, Settle(input).Badges, "두 번 적지 않아요");

            input.Filled = Array.Empty<EndingKind>();
            input.Mental = 49;
            CollectionAssert.IsEmpty(Settle(input).Badges);

            input.Mental = 80;
            input.Health = 49;
            CollectionAssert.IsEmpty(Settle(input).Badges);
        }

        // 빚이 남았으면 장부에 적혀 넘어와도 행복한 노후를 못 받아요 (게시판 77).
        [Test]
        public void DebtBlocksHappyOld()
        {
            SettlementInput input = Life(EndingKind.HappyOld);
            input.Age = 100;
            input.InDebt = true;
            CollectionAssert.IsEmpty(Settle(input).Badges);

            input.InDebt = false;
            CollectionAssert.AreEqual(new[] { EndingKind.HappyOld }, Settle(input).Badges);
        }

        [Test]
        public void ThrowLeavesAccountUnchanged()
        {
            var account = new AccountData();
            var serializer = new TestSaveSerializer();
            string before = serializer.ToJson(new SaveData { account = account });
            SettlementInput input = Life(EndingKind.Fire);
            input.Children = null;

            Assert.Catch(() => Settlement.Apply(account, input));
            Assert.AreEqual(before, serializer.ToJson(new SaveData { account = account }));
        }

        [Test]
        public void RetiredSecondZeroKeepsBadges()
        {
            // 장부에 행복한 노후가 적혀 넘어와도 두 번째 0이면 못 받아요.
            SettlementInput input = Life(EndingKind.Fire, EndingKind.FullRetirement, EndingKind.HappyOld);
            input.Age = 100;
            input.Retired = true;
            input.SecondZero = true;

            SettlementResult result = Settle(input);

            CollectionAssert.AreEqual(new[] { EndingKind.Fire, EndingKind.FullRetirement }, result.Badges);
            Assert.AreEqual(EndingKind.Fire, result.Album);
        }

        [Test]
        public void EarlyEndBadgeOnly()
        {
            SettlementInput input = Life();
            input.Age = 100;
            input.StartTier = 0;
            input.EarlyEnded = true;

            SettlementResult result = Settle(input);

            CollectionAssert.AreEqual(new[] { EndingKind.EarlyEnd }, result.Badges);
            Assert.AreEqual(EndingKind.EarlyEnd, result.Album);
            Assert.AreEqual(10, result.Stones);
            Assert.IsFalse(result.Doubled);
        }

        [Test]
        public void FirstTenThenTwo()
        {
            var account = new AccountData();
            account.badges.Add("Fire");
            account.rebirth_stones = 5;

            SettlementResult first = Settlement.Apply(account, Life(EndingKind.Fire, EndingKind.Cto));
            account.legacy.pending = false;
            SettlementResult again = Settlement.Apply(account, Life(EndingKind.Fire, EndingKind.Cto));

            Assert.AreEqual(12, first.Stones);
            Assert.AreEqual(4, again.Stones);
            Assert.AreEqual(21, account.rebirth_stones);
            CollectionAssert.AreEqual(new[] { "Fire", "Cto" }, account.badges);
            Assert.AreEqual(2, account.life_album.Count);
        }

        [Test]
        public void PoorStartDoubles()
        {
            SettlementInput input = Life(EndingKind.FullRetirement);
            input.StartTier = 0;

            SettlementResult retired = Settle(input);
            Assert.AreEqual(20, retired.Stones);
            Assert.IsTrue(retired.Doubled);

            // 조기 종료면 뱃지 두 개(정년퇴직, 조기 종료)를 그대로 세요.
            input.EarlyEnded = true;
            SettlementResult early = Settle(input);
            Assert.AreEqual(20, early.Stones);
            Assert.IsFalse(early.Doubled);
        }

        [Test]
        public void RetiredSecondZeroDoesNotDouble()
        {
            // 두 번째 0으로 끝난 판은 가난한 출발이어도 두 배를 못 받아요 (결정 551).
            SettlementInput normal = Life(EndingKind.FullRetirement);
            normal.StartTier = 1;
            normal.SecondZero = true;
            SettlementInput poor = Life(EndingKind.FullRetirement);
            poor.StartTier = 0;
            poor.SecondZero = true;

            SettlementResult expected = Settle(normal);
            SettlementResult result = Settle(poor);

            Assert.IsFalse(result.Doubled);
            CollectionAssert.AreEqual(expected.Badges, result.Badges);
            Assert.AreEqual(expected.Stones, result.Stones);
        }

        [Test]
        public void NoEndingNoStones()
        {
            var account = new AccountData();
            SettlementInput input = Life();
            input.StartTier = 0;
            input.NetWorth = -50_000_000L;

            SettlementResult result = Settlement.Apply(account, input);

            Assert.IsNull(result.Album);
            CollectionAssert.IsEmpty(result.Badges);
            Assert.AreEqual(0, result.Stones);
            Assert.IsFalse(result.Doubled);
            Assert.AreEqual("", account.life_album[0].ending);
            Assert.AreEqual(0L, account.life_album[0].net_worth);
            Assert.IsTrue(account.legacy.pending);
            Assert.AreEqual(0, account.legacy.tier);
        }

        [Test]
        public void SettleTwiceThrows()
        {
            var account = new AccountData();
            Settlement.Apply(account, Life(EndingKind.Fire));
            var serializer = new TestSaveSerializer();
            string before = serializer.ToJson(new SaveData { account = account });

            SettlementInput second = Life(EndingKind.Cto);
            second.NetWorth = 2_000_000_000L;
            second.Children = new[] { new Child("별", Sex.Girl, 8) };

            Assert.Throws<InvalidOperationException>(() => Settlement.Apply(account, second));
            Assert.AreEqual(before, serializer.ToJson(new SaveData { account = account }));
        }

        [Test]
        public void OldAccountHasEmptyAlbum()
        {
            SaveData old = new TestSaveSerializer().FromJson("{\"account\":{\"rebirth_stones\":3}}");

            Assert.AreEqual(3, old.account.rebirth_stones);
            CollectionAssert.IsEmpty(old.account.badges);
            CollectionAssert.IsEmpty(old.account.life_album);
            Assert.IsFalse(old.account.legacy.pending);
            CollectionAssert.IsEmpty(old.account.legacy.children);
        }
    }
}
