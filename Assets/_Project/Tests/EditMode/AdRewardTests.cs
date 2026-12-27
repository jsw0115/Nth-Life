using System;
using System.IO;
using System.Linq;
using NthLife.Characters;
using NthLife.DataModels;
using NUnit.Framework;

namespace NthLife.Tests
{
    /// <summary>
    /// 보상형 광고 규칙이에요: 한 번에 환생석 1개나 코인 10개, 하루 5번까지예요 (인생 초안 7장, 결정 6·735·740). 날짜는 기기 날짜예요.
    /// </summary>
    public sealed class AdRewardTests
    {
        private static readonly DateTime Today = new DateTime(2026, 12, 27);

        private AccountData _account;
        private AdRewards _ads;

        [SetUp]
        public void SetUp()
        {
            _account = new AccountData();
            _ads = new AdRewards(_account);
        }

        [Test]
        public void OneAdGivesOneStoneAndUsesOneOfFive()
        {
            Assert.That(_ads.Left(Today), Is.EqualTo(5));
            Assert.That(_ads.Claim(Today.AddHours(20)), Is.True);
            Assert.That((_account.rebirth_stones, _ads.Left(Today)), Is.EqualTo((1, 4)));
            Assert.That((_account.ads_today.date, _account.ads_today.count), Is.EqualTo(("2026-12-27", 1)));
        }

        [Test]
        public void SixthAdOfTheDayGivesNothing()
        {
            Watch(5, Today);
            Assert.That(_ads.Left(Today), Is.Zero);
            Assert.That(_ads.Claim(Today), Is.False);
            Assert.That((_account.rebirth_stones, _account.ads_today.count), Is.EqualTo((5, 5)));
        }

        // 환생석과 코인은 같은 5번을 나눠 써요 (결정 740).
        [Test]
        public void CoinsShareTheDailyFive()
        {
            Watch(4, Today);
            Assert.That(_ads.Claim(Today, AdPrize.Coins), Is.True);
            Assert.That((_account.rebirth_stones, _account.closet.coins), Is.EqualTo((4, 10)));
            Assert.That(_ads.Claim(Today, AdPrize.Coins), Is.False);
            Assert.That(_account.closet.coins, Is.EqualTo(10));
        }

        [Test]
        public void NextDayStartsOver()
        {
            Watch(5, Today);
            Assert.That(_ads.Left(Today.AddDays(1)), Is.EqualTo(5));
            Assert.That(_ads.Claim(Today.AddDays(1)), Is.True);
            Assert.That(_ads.Left(Today.AddDays(1)), Is.EqualTo(4));
        }

        // 날짜를 거꾸로 돌려 횟수를 다시 채우지 못해요 (출석 도장과 같은 방식).
        [Test]
        public void EarlierDateGivesNothing()
        {
            Watch(1, Today);
            Assert.That(_ads.Left(Today.AddDays(-1)), Is.Zero);
            Assert.That(_ads.Claim(Today.AddDays(-1)), Is.False);
            Assert.That(_account.ads_today.date, Is.EqualTo("2026-12-27"));
        }

        [TestCase("")]
        [TestCase("broken")]
        [TestCase(null)]
        public void UnreadableDateCountsAsANewDay(string saved)
        {
            _account.ads_today.date = saved;
            _account.ads_today.count = 5;
            Assert.That(_ads.Left(Today), Is.EqualTo(5));
        }

        // 가짜 광고와 가짜 로그인은 출시 빌드에 아예 없어요 (FakeStore와 같은 방식).
        [TestCase("FakeRewardAds")]
        [TestCase("FakeSignIn")]
        public void FakesAreCompiledOnlyInTheEditor(string name)
        {
            string[] lines = Lines($"Assets/_Project/Scripts/Characters/{name}.cs");
            Assert.That((lines.First(), lines.Last()), Is.EqualTo(("#if UNITY_EDITOR", "#endif")));
            Assert.That(lines.Count(line => line.StartsWith("#")), Is.EqualTo(2), "다른 갈래가 없어요");
            string[] maker = Lines("Assets/_Project/Scripts/UI/PrototypeGameController.Account.cs");
            int use = Array.FindIndex(maker, line => line.Contains($"new {name}("));
            int guard = Array.FindLastIndex(maker, use, line => line.StartsWith("#"));
            Assert.That(maker[guard], Is.EqualTo("#if UNITY_EDITOR"));
        }

        private void Watch(int times, DateTime day)
        {
            for (int i = 0; i < times; i++)
            {
                Assert.That(_ads.Claim(day), Is.True);
            }
        }

        private static string[] Lines(string path) =>
            File.ReadAllLines(path).Select(line => line.Trim()).Where(line => line.Length > 0).ToArray();
    }
}
