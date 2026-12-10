using NthLife.Characters;
using NthLife.DataModels;
using NthLife.Life;
using NUnit.Framework;

namespace NthLife.Tests
{
    /// <summary>설정 네 가지를 누르면 뒤집히고, 놓친 야근 설정이 야근 대답으로 바뀌는지 봐요 (결정 352).</summary>
    public sealed class SettingsRulesTests
    {
        private static bool Read(SettingsData s, SettingKey key)
        {
            switch (key)
            {
                case SettingKey.Sound: return s.sound_on;
                case SettingKey.Vibration: return s.vibration_on;
                case SettingKey.Notification: return s.notification_on;
                default: return s.missed_overtime_accept;
            }
        }

        [TestCase(SettingKey.Sound)]
        [TestCase(SettingKey.Vibration)]
        [TestCase(SettingKey.Notification)]
        [TestCase(SettingKey.MissedOvertime)]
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
            Assert.IsFalse(s.missed_overtime_accept);
        }

        [Test]
        public void MissedOvertimeMaps()
        {
            var s = new SettingsData();
            Assert.AreEqual(OvertimeAnswer.Decline, SettingsRules.MissedOvertime(s), "기본은 거절이에요");

            SettingsRules.Toggle(s, SettingKey.MissedOvertime);
            Assert.AreEqual(OvertimeAnswer.Accept, SettingsRules.MissedOvertime(s));

            SettingsRules.SetMissedOvertime(s, OvertimeAnswer.Decline);
            Assert.IsFalse(s.missed_overtime_accept);

            SettingsRules.SetMissedOvertime(s, OvertimeAnswer.Accept);
            Assert.IsTrue(s.missed_overtime_accept);
        }
    }
}
