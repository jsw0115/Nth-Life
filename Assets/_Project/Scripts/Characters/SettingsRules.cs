using System;
using NthLife.DataModels;
using NthLife.Life;

namespace NthLife.Characters
{
    /// <summary>어른 메뉴 설정 카드에서 바꾸는 항목이에요.</summary>
    public enum SettingKey
    {
        /// <summary>소리.</summary>
        Sound,
        /// <summary>진동.</summary>
        Vibration,
        /// <summary>알림.</summary>
        Notification,
        /// <summary>글자 크기 보통·크게 (게시판 37).</summary>
        TextSize,
    }

    /// <summary>
    /// 설정 값을 뒤집고 읽는 규칙이에요. 값은 <see cref="SettingsData"/> 한 곳에만 둬요. 어른 코인은 결정 359
    /// (<see cref="LifeCoins"/>)예요.
    /// </summary>
    public static class SettingsRules
    {
        /// <summary>키 하나를 반대로 바꿔요.</summary>
        public static void Toggle(SettingsData s, SettingKey key)
        {
            switch (key)
            {
                case SettingKey.Sound:
                    s.sound_on = !s.sound_on;
                    break;
                case SettingKey.Vibration:
                    s.vibration_on = !s.vibration_on;
                    break;
                case SettingKey.Notification:
                    s.notification_on = !s.notification_on;
                    break;
                case SettingKey.TextSize:
                    s.large_text = !s.large_text;
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(key));
            }
        }

        /// <summary>그 항목이 켜져 있는지예요 (글자 크기는 크게).</summary>
        public static bool IsOn(SettingsData s, SettingKey key)
        {
            switch (key)
            {
                case SettingKey.Sound: return s.sound_on;
                case SettingKey.Vibration: return s.vibration_on;
                case SettingKey.Notification: return s.notification_on;
                case SettingKey.TextSize: return s.large_text;
                default: throw new ArgumentOutOfRangeException(nameof(key));
            }
        }
    }
}
