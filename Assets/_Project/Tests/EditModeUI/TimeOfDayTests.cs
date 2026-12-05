using NUnit.Framework;
using UnityEngine;

namespace NthLife.UI.Tests
{
    /// <summary>시간대별 장면 빛깔 (결정 309): 낮은 그대로, 밤은 짙은 남색, 새벽은 분홍빛, 저녁은 주황빛.</summary>
    public sealed class TimeOfDayTests
    {
        [Test]
        public void NoonIsClearAndNightIsDarkBlue()
        {
            Assert.That(TimeOfDay.Tint(12 * 60).a, Is.Zero);
            Color night = TimeOfDay.Tint(23 * 60);
            Assert.That(night.a, Is.GreaterThan(0.4f));
            Assert.That(night.b, Is.GreaterThan(night.r));
        }

        [Test]
        public void DawnIsPinkAndEveningIsOrange()
        {
            Color dawn = TimeOfDay.Tint(6 * 60);
            Color evening = TimeOfDay.Tint(18 * 60 + 30);
            Assert.That(dawn.r, Is.GreaterThan(dawn.b));
            Assert.That(dawn.b, Is.GreaterThan(evening.b), "새벽은 분홍(푸른기), 저녁은 주황");
            Assert.That(evening.r, Is.GreaterThan(evening.g));
            Assert.That(evening.g, Is.GreaterThan(evening.b));
        }

        [Test]
        public void TheFourPeriodsLookDifferentAndMidnightWrapsSmoothly()
        {
            Color[] colors =
            {
                TimeOfDay.Tint(3 * 60), TimeOfDay.Tint(6 * 60), TimeOfDay.Tint(12 * 60), TimeOfDay.Tint(18 * 60 + 30),
            };
            for (int i = 0; i < colors.Length; i++)
            {
                for (int j = i + 1; j < colors.Length; j++)
                {
                    Assert.That(colors[i], Is.Not.EqualTo(colors[j]));
                }
            }

            Assert.That(TimeOfDay.Tint(0), Is.EqualTo(TimeOfDay.Tint(24 * 60)));
            Assert.That(TimeOfDay.Tint(-60), Is.EqualTo(TimeOfDay.Tint(23 * 60)));
        }
    }
}
