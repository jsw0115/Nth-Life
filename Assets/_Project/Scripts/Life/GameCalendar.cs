using System;

namespace NthLife.Life
{
    /// <summary>
    /// 마을에 보여 주는 달력이에요. 한 해는 3월 1일부터 다음 해 2월 28일까지 365일이고, 칸 3개가 하루씩 차례로
    /// 지나가요: 1학기(3/1~6/30) 122일, 여름방학(7/1~8/31) 62일, 2학기(9/1~2/28) 181일. 하루는 0.25초예요.
    /// 값은 초안이에요 (해당 학기 안에서도 하루하루 지나가도록 다시 짜는 중, 확인 필요).
    /// </summary>
    public static class GameCalendar
    {
        /// <summary>한 해의 날수.</summary>
        public const int DaysInYear = 365;

        /// <summary>하루가 지나가는 데 걸리는 시간(초).</summary>
        public const float DaySeconds = 0.25f;

        private const int SlotsPerYear = 3;
        private const int FirstMonth = 3;

        // 3월부터 다음 해 2월까지 달마다 날수 (2월은 28일로 고정해요).
        private static readonly int[] MonthDays = { 31, 30, 31, 30, 31, 31, 30, 31, 30, 31, 31, 28 };

        // 칸마다 첫 날이 한 해 안에서 몇 번째 날인지 (0부터). 1학기 0, 여름방학 122, 2학기 184.
        private static readonly int[] SlotStart = { 0, 122, 184 };

        private static readonly int[] SlotDays = { 122, 62, 181 };

        /// <summary>칸 하나의 날수. 0칸 122일, 1칸 62일, 2칸 181일.</summary>
        public static int DaysIn(int slotInYear)
        {
            CheckSlot(slotInYear);
            return SlotDays[slotInYear];
        }

        /// <summary>칸 안의 dayInSlot번째 날(0부터)의 달과 일.</summary>
        public static (int month, int day) Date(int slotInYear, int dayInSlot)
        {
            CheckSlot(slotInYear);
            if (dayInSlot < 0 || dayInSlot >= SlotDays[slotInYear])
            {
                throw new ArgumentOutOfRangeException(nameof(dayInSlot), dayInSlot, "칸 안의 날 번호가 범위를 벗어났어요");
            }

            int remaining = SlotStart[slotInYear] + dayInSlot;
            int monthIndex = 0;
            while (remaining >= MonthDays[monthIndex])
            {
                remaining -= MonthDays[monthIndex];
                monthIndex++;
            }

            return ((monthIndex + FirstMonth - 1) % 12 + 1, remaining + 1);
        }

        /// <summary>칸 안의 dayInSlot번째 날(0부터)이 한 해 안에서 몇 번째 날인지(0~364). 앞 칸들의 날수를 더해요.</summary>
        public static int DayOfYear(int slotInYear, int dayInSlot)
        {
            CheckSlot(slotInYear);
            if (dayInSlot < 0 || dayInSlot >= SlotDays[slotInYear])
            {
                throw new ArgumentOutOfRangeException(nameof(dayInSlot), dayInSlot, "칸 안의 날 번호가 범위를 벗어났어요");
            }

            return SlotStart[slotInYear] + dayInSlot;
        }

        /// <summary>"3월 1일" 모양.</summary>
        public static string Text(int slotInYear, int dayInSlot)
        {
            (int month, int day) = Date(slotInYear, dayInSlot);
            return $"{month}월 {day}일";
        }

        /// <summary>칸 하나가 지나가는 데 걸리는 시간(초).</summary>
        public static float SlotSeconds(int slotInYear)
        {
            return DaysIn(slotInYear) * DaySeconds;
        }

        private static void CheckSlot(int slotInYear)
        {
            if (slotInYear < 0 || slotInYear >= SlotsPerYear)
            {
                throw new ArgumentOutOfRangeException(nameof(slotInYear), slotInYear, "칸 번호는 0~2예요");
            }
        }
    }
}
