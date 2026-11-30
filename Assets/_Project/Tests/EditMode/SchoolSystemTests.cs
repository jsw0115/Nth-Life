using System.Collections.Generic;
using NUnit.Framework;
using NthLife.DataModels;
using NthLife.Gauges;
using NthLife.Life;

namespace NthLife.Tests
{
    /// <summary>
    /// 기술 설계 7-2 "고교 입시".
    /// </summary>
    public sealed class SchoolSystemTests
    {
        [TestCase(79, false)]
        [TestCase(80, true)]
        public void ScienceHighNeeds80(int mathScience, bool expected)
        {
            var system = new SchoolSystem(TestData.Schools());
            var gauges = new GaugeSet(10, 80);
            gauges.Set(GaugeType.MathScience, mathScience);
            List<SchoolData> eligible = system.Eligible(gauges);
            Assert.That(eligible.Exists(school => school.id == "school_science_high"), Is.EqualTo(expected));
            Assert.That(eligible.Exists(school => school.id == "school_general_high"), Is.True);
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
