using System;

namespace NthLife.Life
{
    /// <summary>
    /// 마을에 보여 주는 하루 시계예요 (결정 308). 한 해가 하루예요: 아침 7시에 일어나 한 해의 칸 3개를
    /// 지나 밤 10시(미성년자 취침 시간)가 되면 잠을 자고 다음 해 아침이 와요. 칸 하나가 5시간이에요.
    /// 값은 초안이에요. 어른의 취침 시간은 정하지 않았어요 (확인 필요).
    /// </summary>
    public static class GameClock
    {
        /// <summary>일어나는 시각 (분, 0시부터). 07:00.</summary>
        public const int WakeMinutes = 7 * 60;

        /// <summary>미성년자가 자야 하는 시각 (분, 0시부터). 22:00 (결정 308).</summary>
        public const int MinorBedtimeMinutes = 22 * 60;

        private const int DayMinutes = 24 * 60;

        /// <summary>깨어 있는 시간(분). 한 해의 칸들이 이 시간을 나눠 써요.</summary>
        public const int AwakeMinutes = MinorBedtimeMinutes - WakeMinutes;

        /// <summary>자는 시간(분). 22:00부터 다음 날 07:00까지.</summary>
        public const int SleepMinutes = DayMinutes - AwakeMinutes;

        /// <summary>깨어 있는 동안의 시각 (분). slotInYear칸째에서 progress(0~1)만큼 지났어요.</summary>
        public static int Awake(int slotInYear, float progress, int slotsPerYear)
        {
            float place = Math.Max(0, Math.Min(slotsPerYear, slotInYear + Math.Max(0f, Math.Min(1f, progress))));
            return WakeMinutes + (int)(AwakeMinutes * place / slotsPerYear);
        }

        /// <summary>자는 동안의 시각 (분). progress 0이면 취침 시각, 1이면 다음 날 일어나는 시각이에요.</summary>
        public static int Asleep(float progress)
        {
            float done = Math.Max(0f, Math.Min(1f, progress));
            return (MinorBedtimeMinutes + (int)(SleepMinutes * done)) % DayMinutes;
        }

        /// <summary>"07:00" 모양.</summary>
        public static string Text(int minutes)
        {
            int day = ((minutes % DayMinutes) + DayMinutes) % DayMinutes;
            return $"{day / 60:00}:{day % 60:00}";
        }

        /// <summary>시간대 이름: 새벽(05~07시), 낮(07~17시), 저녁(17~20시), 밤(20~05시).</summary>
        public static string PhaseName(int minutes)
        {
            int day = ((minutes % DayMinutes) + DayMinutes) % DayMinutes;
            if (day >= 5 * 60 && day < 7 * 60)
            {
                return "새벽";
            }

            if (day >= 7 * 60 && day < 17 * 60)
            {
                return "낮";
            }

            return day >= 17 * 60 && day < 20 * 60 ? "저녁" : "밤";
        }

        /// <summary>해가 진 뒤(저녁 6시부터 아침 6시 전까지)인지.</summary>
        public static bool IsDark(int minutes)
        {
            int day = ((minutes % DayMinutes) + DayMinutes) % DayMinutes;
            return day >= 18 * 60 || day < 6 * 60;
        }
    }
}
