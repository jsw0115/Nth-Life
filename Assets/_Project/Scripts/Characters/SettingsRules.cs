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
        /// <summary>놓친 강제 야근의 기본 대답 (결정 352).</summary>
        MissedOvertime,
        /// <summary>글자 크기 보통·크게 (게시판 37).</summary>
        TextSize,
    }

    /// <summary>
    /// 설정 값을 뒤집고 읽는 규칙이에요. 값은 <see cref="SettingsData"/> 한 곳에만 두고, 화면 두 곳(설정·야근 카드)이
    /// 같은 값을 봐요. 놓친 강제 야근의 기본 대답은 결정 352, 어른 코인은 결정 359 (<see cref="LifeCoins"/>)예요.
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
                case SettingKey.MissedOvertime:
                    s.missed_overtime_accept = !s.missed_overtime_accept;
                    break;
                case SettingKey.TextSize:
                    s.large_text = !s.large_text;
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(key));
            }
        }

        /// <summary>그 항목이 켜져 있는지예요 (놓친 야근은 받기, 글자 크기는 크게).</summary>
        public static bool IsOn(SettingsData s, SettingKey key)
        {
            switch (key)
            {
                case SettingKey.Sound: return s.sound_on;
                case SettingKey.Vibration: return s.vibration_on;
                case SettingKey.Notification: return s.notification_on;
                case SettingKey.MissedOvertime: return s.missed_overtime_accept;
                case SettingKey.TextSize: return s.large_text;
                default: throw new ArgumentOutOfRangeException(nameof(key));
            }
        }

        /// <summary>놓친 강제 야근에 쓸 대답이에요. 기본은 거절이에요 (결정 352).</summary>
        public static OvertimeAnswer MissedOvertime(SettingsData s)
        {
            return s.missed_overtime_accept ? OvertimeAnswer.Accept : OvertimeAnswer.Decline;
        }

        /// <summary>놓친 강제 야근의 대답을 정해요.</summary>
        public static void SetMissedOvertime(SettingsData s, OvertimeAnswer answer)
        {
            s.missed_overtime_accept = answer == OvertimeAnswer.Accept;
        }
    }
}
