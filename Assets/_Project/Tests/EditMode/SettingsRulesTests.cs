using NthLife.Characters;
using NthLife.DataModels;
using NthLife.Life;
using NUnit.Framework;

namespace NthLife.Tests
{
    /// <summary>설정 세 가지를 누르면 뒤집혀요. 놓친 야근 설정은 없앴어요 (결정 580, D-06).</summary>
    public sealed class SettingsRulesTests
    {
        private static bool Read(SettingsData s, SettingKey key)
        {
            switch (key)
            {
                case SettingKey.Sound: return s.sound_on;
                case SettingKey.Vibration: return s.vibration_on;
                default: return s.notification_on;
            }
        }

        [TestCase(SettingKey.Sound)]
        [TestCase(SettingKey.Vibration)]
        [TestCase(SettingKey.Notification)]
        public void ToggleFlips(SettingKey key)
        {
            var s = new SettingsData();
            bool first = Read(s, key);

            SettingsRules.Toggle(s, key);
            Assert.AreEqual(!first, Read(s, key), "한 번 누르면 반대예요");

            SettingsRules.Toggle(s, key);
            Assert.AreEqual(first, Read(s, key), "두 번 누르면 처음 값이에요");
        }

        [Test]
        public void ToggleRejectsAnUnknownKey()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(
                () => SettingsRules.Toggle(new SettingsData(), (SettingKey)99));
        }

        [Test]
        public void ToggleChangesOnlyItsOwnKey()
        {
            var s = new SettingsData();

            SettingsRules.Toggle(s, SettingKey.Sound);

            Assert.IsFalse(s.sound_on);
            Assert.IsTrue(s.vibration_on);
            Assert.IsTrue(s.notification_on);
        }
    }
}
