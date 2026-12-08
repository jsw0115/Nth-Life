using NUnit.Framework;
using UnityEngine;

namespace NthLife.UI.Tests
{
    /// <summary>
    /// 시간대별 장면 빛깔 (결정 309, 389): 낮은 그대로, 밤은 짙은 남색, 새벽은 분홍빛, 저녁은 주황빛이고
    /// 시각 사이는 부드럽게 이어져요. 시간대 경계는 새벽 05~07, 낮 07~17, 저녁 17~20, 밤 20~05시예요.
    /// </summary>
    public sealed class TimeOfDayTests
    {
        [Test]
        public void NoonIsClear()
        {
            Assert.That(TimeOfDay.Tint(12 * 60).a, Is.Zero);
        }

        [Test]
        public void MidnightIsDark()
        {
            Color night = TimeOfDay.Tint(2 * 60);
            Assert.That(night.a, Is.GreaterThanOrEqualTo(0.45f));
            Assert.That(night.b, Is.GreaterThan(night.r), "짙은 남색");
        }

        [Test]
        public void TintIsSmooth()
        {
            for (int minutes = 0; minutes < 24 * 60; minutes += 10)
            {
                float step = Mathf.Abs(TimeOfDay.Tint(minutes + 10).a - TimeOfDay.Tint(minutes).a);
                Assert.That(step, Is.LessThanOrEqualTo(0.1f), $"{minutes}분");
            }
        }

        [TestCase(0, SkyPhase.Night)]
        [TestCase(5 * 60 - 1, SkyPhase.Night)]
        [TestCase(5 * 60, SkyPhase.Dawn)]
        [TestCase(7 * 60 - 1, SkyPhase.Dawn)]
        [TestCase(7 * 60, SkyPhase.Day)]
        [TestCase(17 * 60 - 1, SkyPhase.Day)]
        [TestCase(17 * 60, SkyPhase.Evening)]
        [TestCase(20 * 60 - 1, SkyPhase.Evening)]
        [TestCase(20 * 60, SkyPhase.Night)]
        [TestCase(24 * 60 - 1, SkyPhase.Night)]
        [TestCase(24 * 60 + 6 * 60, SkyPhase.Dawn)]
        [TestCase(-60, SkyPhase.Night)]
        public void PhaseBoundaries(int minutes, SkyPhase phase)
        {
            Assert.That(TimeOfDay.PhaseOf(minutes), Is.EqualTo(phase));
        }

        [Test]
        public void PhaseNames()
        {
            Assert.That(TimeOfDay.PhaseName(SkyPhase.Day), Is.EqualTo("낮"));
            Assert.That(TimeOfDay.PhaseName(SkyPhase.Evening), Is.EqualTo("저녁"));
            Assert.That(TimeOfDay.PhaseName(SkyPhase.Night), Is.EqualTo("밤"));
            Assert.That(TimeOfDay.PhaseName(SkyPhase.Dawn), Is.EqualTo("새벽"));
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
