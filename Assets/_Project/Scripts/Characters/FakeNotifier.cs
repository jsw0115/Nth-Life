#if UNITY_EDITOR
using System;

namespace NthLife.Characters
{
    /// <summary>
    /// 에디터와 시험에서만 쓰는 가짜 알림이에요. 실제로는 아무것도 보내지 않고 예약만 기억해요. 파일 전체가 에디터
    /// 전용이라 출시 빌드에는 이 클래스가 없어요.
    /// </summary>
    public sealed class FakeNotifier : INotifier
    {
        /// <summary>예약한 첫 시각. 예약이 없으면 null이에요.</summary>
        public DateTime? First { get; private set; }

        /// <inheritdoc />
        public void ScheduleDaily(DateTime first) => First = first;

        /// <inheritdoc />
        public void Cancel() => First = null;

        /// <summary>그 날짜에 알림이 가는 시각이에요. 안 가면 null이에요.</summary>
        public DateTime? FireOn(DateTime date)
        {
            if (First == null || date.Date < First.Value.Date)
            {
                return null;
            }

            return date.Date + First.Value.TimeOfDay;
        }
    }
}
#endif
