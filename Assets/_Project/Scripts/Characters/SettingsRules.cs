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
                default:
                    throw new ArgumentOutOfRangeException(nameof(key));
            }
        }
    }
}
