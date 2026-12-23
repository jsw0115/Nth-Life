using NUnit.Framework;
using NthLife.Life;

namespace NthLife.Tests
{
    /// <summary>엔딩 조건·순서·장부예요 (구현계획_엔딩대물림 Task 1, 결정 23·121·122·145·146·159·448). 값은 모두 초안이에요.</summary>
    public sealed class EndingTests
    {
        // 기본값은 어느 엔딩도 안 채운 50세 회사원이에요.
        private static EndingFacts Facts(
            Career career = Career.Office, WorkTrack track = WorkTrack.None, int level = 1, int age = 50,
            long netWorth = 0, long investGain = 0, bool retired = false)
        {
            return new EndingFacts(career, track, level, age, netWorth, investGain, retired);
        }

        private static EndingFacts Everything()
        {
            return Facts(Career.Developer, WorkTrack.Management, 6, 45, 5_000_000_000L, 2_500_000_000L, true);
        }

        [Test]
        public void CtoAndCeoNeedDeveloperTrack()
        {
            CollectionAssert.AreEqual(
                new[] { EndingKind.Cto }, EndingRules.Met(Facts(Career.Developer, WorkTrack.Tech, 5)));
            CollectionAssert.AreEqual(
                new[] { EndingKind.Ceo }, EndingRules.Met(Facts(Career.Developer, WorkTrack.Management, 6)));
            CollectionAssert.IsEmpty(EndingRules.Met(Facts(Career.Office, WorkTrack.None, 5)));
            CollectionAssert.IsEmpty(EndingRules.Met(Facts(Career.Developer, WorkTrack.Management, 5)));
            CollectionAssert.IsEmpty(EndingRules.Met(Facts(Career.Developer, WorkTrack.Tech, 4)));
        }

        [Test]
        public void FireBounds()
        {
            CollectionAssert.AreEqual(
                new[] { EndingKind.Fire }, EndingRules.Met(Facts(age: 45, netWorth: 500_000_000L)));
            CollectionAssert.IsEmpty(EndingRules.Met(Facts(age: 46, netWorth: 500_000_000L)));
            CollectionAssert.IsEmpty(EndingRules.Met(Facts(age: 45, netWorth: 499_999_999L)));
        }

        [Test]
        public void InvestGodNeedsHalfFromInvesting()
        {
            CollectionAssert.AreEqual(
                new[] { EndingKind.InvestGod },
                EndingRules.Met(Facts(netWorth: 5_000_000_000L, investGain: 2_500_000_000L)));
            CollectionAssert.IsEmpty(EndingRules.Met(Facts(netWorth: 5_000_000_000L, investGain: 2_499_999_999L)));
            CollectionAssert.IsEmpty(EndingRules.Met(Facts(netWorth: 4_999_999_999L, investGain: 4_999_999_999L)));
            // 절반은 목표 50억이 아니라 지금 순자산의 절반이에요.
            CollectionAssert.IsEmpty(EndingRules.Met(Facts(netWorth: 6_000_000_000L, investGain: 2_999_999_999L)));
        }

        [Test]
        public void OrderIsPriority()
        {
            CollectionAssert.AreEqual(
                new[] { EndingKind.InvestGod, EndingKind.Ceo, EndingKind.Fire, EndingKind.FullRetirement },
                EndingRules.Met(Everything()));
        }

        [Test]
        public void AskedOnce()
        {
            var ledger = new EndingLedger();
            Assert.IsNull(ledger.Best());
            CollectionAssert.AreEqual(EndingRules.Met(Everything()), ledger.NewlyMet(Everything()));
            CollectionAssert.IsEmpty(ledger.Filled, "답하기 전에는 적지 않아요");

            ledger.Record(new[] { EndingKind.Fire });
            ledger.Record(ledger.NewlyMet(Everything()));
            ledger.Record(new[] { EndingKind.Fire });

            var all = new[] { EndingKind.InvestGod, EndingKind.Ceo, EndingKind.Fire, EndingKind.FullRetirement };
            CollectionAssert.IsEmpty(ledger.NewlyMet(Everything()));
            CollectionAssert.IsEmpty(ledger.NewlyMet(Facts()));
            CollectionAssert.AreEqual(all, ledger.Filled, "순자산이 줄어도 그대로고, 우선순위 차례예요");
            Assert.AreEqual(EndingKind.InvestGod, ledger.Best());
        }

        [Test]
        public void HappyOld()
        {
            Assert.IsTrue(EndingRules.IsHappyOld(100, 50, 50, false));
            Assert.IsFalse(EndingRules.IsHappyOld(99, 50, 50, false));
            Assert.IsFalse(EndingRules.IsHappyOld(100, 49, 50, false));
            Assert.IsFalse(EndingRules.IsHappyOld(100, 50, 49, false));
            Assert.IsFalse(EndingRules.IsHappyOld(100, 50, 50, true), "빚이 남으면 못 받아요 (게시판 77)");
        }
    }
}
