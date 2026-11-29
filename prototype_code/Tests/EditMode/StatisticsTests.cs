using NUnit.Framework;
using NthLife.Core;
using NthLife.DataModels;
using NthLife.Gauges;
using NthLife.Life;

namespace NthLife.Tests
{
    /// <summary>
    /// 기술 설계 7-3 통계 테스트: 학교마다 집안 형편마다 4,000판, 수치 초안 8장과 ±3%p 안 (결정 101).
    /// </summary>
    [Category("Statistics")]
    public sealed class StatisticsTests
    {
        private const int Plays = 4000;
        private const double Tolerance = 3.0;

        // 프로토타입_수치초안.md 8장 (sim.py params_draft_v2.json 출력, 2026-11-29)
        private static readonly object[] s_cases =
        {
            new object[] { "school_science_high", new[] { 65, 71, 73, 74, 79 } },
            new object[] { "school_foreign_language_high", new[] { 65, 72, 75, 76, 80 } },
            new object[] { "school_arts_high", new[] { 73, 76, 81, 80, 78 } },
            new object[] { "school_vocational_high", new[] { 70, 70, 69, 70, 71 } },
        };

        [TestCaseSource(nameof(s_cases))]
        public void AdmissionRateMatchesDraft(string schoolId, int[] expected)
        {
            SchoolData school = System.Array.Find(TestData.Schools().schools, s => s.id == schoolId);
            GaugeType target = TargetOf(school);
            int need = school.requires.Get(target);
            for (var tier = 0; tier < expected.Length; tier++)
            {
                var random = new SystemRandom(StableSeed(schoolId) + tier);
                var session = new SchoolLifeSession(TestData.Choices(), TestData.Schools(), TestData.Rules(), random);
                int passed = 0;
                for (var i = 0; i < Plays; i++)
                {
                    passed += SimStrategy.Play(session, tier, target, need) ? 1 : 0;
                }

                double rate = passed * 100.0 / Plays;
                TestContext.WriteLine($"{schoolId} 형편{tier + 1}: {rate:F1}% (수치 초안 {expected[tier]}%)");
                Assert.That(rate, Is.EqualTo(expected[tier]).Within(Tolerance), $"{schoolId} 형편{tier + 1}");
            }
        }

        /// <summary>
        /// string.GetHashCode는 실행마다 바뀔 수 있어서, 글자 코드를 더해 늘 같은 시드를 만들어요.
        /// </summary>
        private static int StableSeed(string text)
        {
            int seed = 17;
            foreach (char letter in text)
            {
                seed = (seed * 31) + letter;
            }

            return seed;
        }

                private static GaugeType TargetOf(SchoolData school)
        {
            foreach (GaugeType type in GaugeTypes.Abilities)
            {
                if (school.requires.Get(type) > 0)
                {
                    return type;
                }
            }

            throw new System.ArgumentException("입학 조건이 없는 학교예요.");
        }
    }
}
