using System.Collections.Generic;
using NUnit.Framework;
using NthLife.Core;

namespace NthLife.Tests
{
    /// <summary>
    /// 가중치가 다른 후보에서 누적 가중치로 뽑는지 확인해요 (기술 설계 6장).
    /// </summary>
    public sealed class WeightedPickerTests
    {
        private static readonly List<string> s_items = new List<string> { "a", "b" };

        [TestCase(0.0, "a")]
        [TestCase(0.2, "a")]
        [TestCase(0.25, "b")]
        [TestCase(0.99, "b")]
        public void PicksByCumulativeWeight(double roll, string expected)
        {
            // 가중치 a=1, b=3. 뽑은 수 × 4가 1보다 작으면 a예요.
            string picked = WeightedPicker.Pick(s_items, item => item == "a" ? 1.0 : 3.0, new FakeRandom(roll));
            Assert.That(picked, Is.EqualTo(expected));
        }
    }
}
