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
        public void AllFiveSchoolsAreOpenWithoutRequirements()
        {
            var system = new SchoolSystem(TestData.Schools());
            Assert.That(system.All.Count, Is.EqualTo(5));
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
            Assert.That(system.Find("school_arts_high").start_bonus.art, Is.EqualTo(20));
            Assert.That(system.Find("school_nowhere"), Is.Null);
        }

        [Test]
        public void StartBonusIsOnlyForTheSpecialty()
        {
            var system = new SchoolSystem(TestData.Schools());
            Assert.That(system.Find("school_science_high").start_bonus.math_science, Is.EqualTo(20));
            Assert.That(system.Find("school_foreign_language_high").start_bonus.language, Is.EqualTo(20));
            Assert.That(system.Find("school_vocational_high").start_bonus.technical, Is.EqualTo(20));
            foreach (GaugeType type in GaugeTypes.Abilities)
            {
                Assert.That(system.Find(TestData.GeneralHigh).start_bonus.Get(type), Is.EqualTo(0));
            }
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
