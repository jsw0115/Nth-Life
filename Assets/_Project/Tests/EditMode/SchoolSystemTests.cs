using System.Collections.Generic;
using NUnit.Framework;
using NthLife.DataModels;
using NthLife.Gauges;
using NthLife.Life;

namespace NthLife.Tests
{
    /// <summary>
    /// 시작 때 학교 고르기 (결정 314, 입학 조건 없음).
    /// </summary>
    public sealed class SchoolSystemTests
    {
        [Test]
        public void AllSixSchoolsAreOpenWithoutRequirements()
        {
            var system = new SchoolSystem(TestData.Schools());
            Assert.That(system.All.Count, Is.EqualTo(6));
            foreach (SchoolData school in system.All)
            {
                foreach (GaugeType type in GaugeTypes.Abilities)
                {
                    Assert.That(school.requires.Get(type), Is.EqualTo(0), school.id);
                }
            }
        }

        [Test]
        public void FindReturnsSchoolOrNull()
        {
            var system = new SchoolSystem(TestData.Schools());
            Assert.That(system.Find("school_gifted_high").tuition, Is.EqualTo(3000000));
            Assert.That(system.Find("school_nowhere"), Is.Null);
        }

        // 결정 316 표 (초안): 입학금, 연도마다 쌓이는 상승률, 대학 합격률 가산
        [TestCase("school_general_high", 0, 0.01, "", 0)]
        [TestCase("school_science_high", 1500000, 0.02, "science", 3)]
        [TestCase("school_gifted_high", 3000000, 0.02, "science", 5)]
        [TestCase("school_foreign_language_high", 1500000, 0.02, "humanities", 3)]
        [TestCase("school_arts_high", 2000000, 0.01, "arts", 3)]
        [TestCase("school_vocational_high", 0, 0.02, "", 0)]
        public void SchoolTableMatchesDecision316(string id, int tuition, double rate, string track, int percent)
        {
            SchoolData school = new SchoolSystem(TestData.Schools()).Find(id);
            Assert.That(school.tuition, Is.EqualTo(tuition));
            Assert.That(school.growth.rate, Is.EqualTo(rate).Within(1e-9));
            Assert.That(school.college_bonus.track ?? string.Empty, Is.EqualTo(track));
            Assert.That(school.college_bonus.percent, Is.EqualTo(percent));
        }

        [Test]
        public void GiftedGrowsAllLearningAbilitiesAndArtsGrowsArtAndSports()
        {
            var system = new SchoolSystem(TestData.Schools());
            Assert.That(system.Find("school_gifted_high").growth.abilities,
                Is.EquivalentTo(new[] { "language", "math_science", "coding", "technical" }));
            Assert.That(system.Find("school_arts_high").growth.abilities, Is.EquivalentTo(new[] { "art", "sports" }));
            Assert.That(system.Find(TestData.GeneralHigh).growth.abilities.Length, Is.EqualTo(6));
        }

        [TestCase(0, "school_science_high", false)]
        [TestCase(1, "school_science_high", true)]
        [TestCase(2, "school_arts_high", true)]
        [TestCase(2, "school_gifted_high", false)]
        [TestCase(3, "school_gifted_high", true)]
        [TestCase(0, "school_general_high", true)]
        [TestCase(0, "school_vocational_high", true)]
        public void TuitionComesOutOfTheStartMoney(int tier, string id, bool affordable)
        {
            SchoolData school = new SchoolSystem(TestData.Schools()).Find(id);
            Assert.That(SchoolSystem.CanAfford(TestData.Rules(), school, tier), Is.EqualTo(affordable));
        }

        [Test]
        public void VocationalHasPreferredCondition()
        {
            SchoolData[] schools = TestData.Schools().schools;
            SchoolData vocational = System.Array.Find(schools, school => school.id == "school_vocational_high");
            Assert.That(SchoolSystem.HasPreferredCondition(vocational), Is.True);
        }
    }
}
