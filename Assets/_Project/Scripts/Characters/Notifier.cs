using System;
using NthLife.DataModels;

namespace NthLife.Characters
{
    /// <summary>
    /// 앱 알림 창구예요. 지금은 에디터·시험의 가짜 알림(<c>FakeNotifier</c>)뿐이에요. 알림 패키지를 넣을 때 이 창구를
    /// 만들어 넣어요 (결정 625). 시각은 모두 기기 지역 시각이에요.
    /// </summary>
    public interface INotifier
    {
        /// <summary>
        /// first에 처음 보내고 그 뒤 날마다 같은 시각에 보내요. 앱을 며칠 안 켜도 이어져야 해요. 앞의 예약은 바꿔요.
        /// </summary>
        void ScheduleDaily(DateTime first);

        /// <summary>예약을 모두 지워요.</summary>
        void Cancel();
    }

    /// <summary>
    /// 알림 규칙이에요. 저녁 7시에, 그날 한 번도 들어오지 않았을 때만 하루 한 번 보내요 (결정 625, 752).
    /// </summary>
    public static class NotificationRules
    {
        /// <summary>알림을 보내는 시 (결정 752).</summary>
        public const int Hour = 19;

        /// <summary>
        /// today에 들어온 사람에게 처음 보낼 시각이에요. 오늘은 이미 들어왔으니 7시 전이든 뒤든 내일이에요.
        /// </summary>
        public static DateTime FirstAfterVisit(DateTime today) => today.Date.AddDays(1).AddHours(Hour);

        /// <summary>
        /// 앱 안에 있을 때 불러서 예약을 새로 해요. 알림을 껐으면 지워요. 켤 때, 돌아올 때, 나갈 때, 설정을 바꿀 때,
        /// 켜 둔 채 날짜가 바뀔 때 불러야 그날 알림이 가지 않아요.
        /// </summary>
        public static void Refresh(INotifier notifier, SettingsData settings, DateTime today)
        {
            if (!SettingsRules.IsOn(settings, SettingKey.Notification))
            {
                notifier.Cancel();
                return;
            }

            notifier.ScheduleDaily(FirstAfterVisit(today));
        }
    }
}
