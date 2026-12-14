using System;
using NthLife.DataModels;
using NthLife.Gauges;
using NthLife.Life;
using NUnit.Framework;

namespace NthLife.Tests
{
    /// <summary>다음 인생의 형편·재능·자녀예요 (구현계획_엔딩대물림 Task 7, G15). 값은 모두 초안이에요.</summary>
    public sealed class NextLifeTests
    {
        // 유산 형편 번호 2(3단계 집), 자녀 둘이에요.
        private static LegacyData Legacy(int tier = 2, bool withChildren = true)
        {
            var legacy = new LegacyData { pending = true, tier = tier };
            if (withChildren)
            {
                legacy.children.Add(new HeirData { name = "별", sex = "female" });
                legacy.children.Add(new HeirData { name = "솔", sex = "male" });
            }

            return legacy;
        }

        private static SchoolLifeSession NewSession()
        {
            ChoiceTable table = TestTables.Uniform(0, new GaugeValues());
            return new SchoolLifeSession(table, TestData.Schools(), TestData.Rules(), new FakeRandom());
        }

        [Test]
        public void DefaultTierIsLegacy()
        {
            var next = new NextLife(Legacy(), 0);
            Assert.That(next.Tier, Is.EqualTo(2));
            Assert.That(next.Cost, Is.EqualTo(0));
            Assert.That(next.Talents, Is.Empty);
        }

        [TestCase(0, 0)]
        [TestCase(1, 0)]
        [TestCase(2, 0)]
        [TestCase(3, 20)]
        [TestCase(4, 40)]
        public void TierFreeUpToLegacy(int tier, int cost)
        {
            var next = new NextLife(Legacy(), 40);
            Assert.That(next.PickTier(tier), Is.True);
            Assert.That(next.Tier, Is.EqualTo(tier));
            Assert.That(next.Cost, Is.EqualTo(cost));
        }

        [TestCase(-1)]
        [TestCase(5)]
        public void TierOutOfRangeChangesNothing(int tier)
        {
            var next = new NextLife(Legacy(), 1000);
            Assert.That(next.PickTier(tier), Is.False);
            Assert.That(next.Tier, Is.EqualTo(2));
        }

        [Test]
        public void TalentOncePerCard()
        {
            var next = new NextLife(Legacy(), 100);
            Assert.That(next.ToggleTalent(GaugeType.Coding), Is.True);
            Assert.That(next.Talents, Is.EqualTo(new[] { GaugeType.Coding }));
            Assert.That(next.Cost, Is.EqualTo(10));
            Assert.That(next.ToggleTalent(GaugeType.Coding), Is.True);
            Assert.That(next.Talents, Is.Empty);
            Assert.That(next.Cost, Is.EqualTo(0));
        }

        [TestCase(GaugeType.Stamina)]
        [TestCase(GaugeType.Mental)]
        [TestCase(GaugeType.Health)]
        public void SurvivalGaugeIsNoTalent(GaugeType type)
        {
            var next = new NextLife(Legacy(), 100);
            Assert.That(next.ToggleTalent(type), Is.False);
            Assert.That(next.Talents, Is.Empty);
        }

        [Test]
        public void NotEnoughStones()
        {
            var next = new NextLife(Legacy(), 29);
            Assert.That(next.PickTier(4), Is.False);
            Assert.That(next.Tier, Is.EqualTo(2));
            Assert.That(next.PickTier(3), Is.True);
            Assert.That(next.ToggleTalent(GaugeType.Art), Is.False);
            Assert.That(next.Talents, Is.Empty);
            Assert.That(next.Cost, Is.EqualTo(20));
        }

        [Test]
        public void HeirKeepsSexAndName()
        {
            var next = new NextLife(Legacy(), 0);
            Assert.That(next.Heir.name, Is.EqualTo("별"));
            Assert.That(next.Heir.sex, Is.EqualTo("female"));
            next.PickHeir(1);
            Assert.That(next.Heir.name, Is.EqualTo("솔"));
            Assert.That(next.Heir.sex, Is.EqualTo("male"));
        }

        [TestCase(null)]
        [TestCase(-1)]
        [TestCase(2)]
        public void BadHeirThrows(int? index)
        {
            var next = new NextLife(Legacy(), 0);
            Assert.That(() => next.PickHeir(index), Throws.InstanceOf<ArgumentException>());
            Assert.That(next.Heir.name, Is.EqualTo("별"));
        }

        [Test]
        public void NoChildNewCharacter()
        {
            var next = new NextLife(Legacy(withChildren: false), 0);
            Assert.That(next.Heir, Is.Null);
            next.PickHeir(null);
            Assert.That(next.Heir, Is.Null);
            Assert.That(() => next.PickHeir(0), Throws.InstanceOf<ArgumentException>());
        }

        [Test]
        public void StartAddsTalents()
        {
            SchoolLifeSession plain = NewSession();
            plain.Start(2, "male", TestData.GeneralHigh);
            SchoolLifeSession gifted = NewSession();
            gifted.Start(2, "male", TestData.GeneralHigh, new[] { GaugeType.Language, GaugeType.Sports });

            foreach (GaugeType type in Enum.GetValues(typeof(GaugeType)))
            {
                bool picked = type == GaugeType.Language || type == GaugeType.Sports;
                int bonus = picked ? LegacyRules.TalentBonus : 0;
                Assert.That(gifted.Gauges.Get(type), Is.EqualTo(plain.Gauges.Get(type) + bonus), type.ToString());
            }
        }

        [TestCase(GaugeType.Coding, GaugeType.Coding)]
        [TestCase(GaugeType.Coding, GaugeType.Health)]
        public void BadTalentsStartNothing(GaugeType first, GaugeType second)
        {
            SchoolLifeSession session = NewSession();
            Assert.That(
                () => session.Start(2, "male", TestData.GeneralHigh, new[] { first, second }),
                Throws.ArgumentException);
            Assert.That(session.EnrolledSchoolId, Is.Null);
            Assert.That(session.Gender, Is.Null);
            Assert.That(session.Money, Is.EqualTo(0L));
        }

        [Test]
        public void CommitSpendsStonesAndKeepsLegacy()
        {
            var account = new AccountData { rebirth_stones = 35, legacy = Legacy() };
            var next = new NextLife(account.legacy, account.rebirth_stones);
            next.PickTier(3);
            next.ToggleTalent(GaugeType.Art);

            next.Commit(account);

            Assert.That(account.rebirth_stones, Is.EqualTo(5));
            Assert.That(account.legacy.pending, Is.False);
            Assert.That(account.legacy.tier, Is.EqualTo(2));
            Assert.That(account.legacy.children.Count, Is.EqualTo(2));
        }

        [Test]
        public void CommitTwiceThrows()
        {
            var account = new AccountData { rebirth_stones = 100, legacy = Legacy() };
            var next = new NextLife(account.legacy, account.rebirth_stones);
            next.PickTier(3);
            next.Commit(account);

            Assert.That(() => next.Commit(account), Throws.InvalidOperationException);
            Assert.That(account.rebirth_stones, Is.EqualTo(80));
        }

        [Test]
        public void CommitShortOfStonesChangesNothing()
        {
            var account = new AccountData { rebirth_stones = 19, legacy = Legacy() };
            var next = new NextLife(account.legacy, 100);
            next.PickTier(3);

            Assert.That(() => next.Commit(account), Throws.InvalidOperationException);
            Assert.That(account.rebirth_stones, Is.EqualTo(19));
            Assert.That(account.legacy.pending, Is.True);
        }
    }
}
