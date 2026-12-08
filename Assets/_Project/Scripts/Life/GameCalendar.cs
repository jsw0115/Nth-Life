using System;

namespace NthLife.Life
{
    /// <summary>
    /// 마을에 보여 주는 달력이에요. 한 해는 3월 1일부터 다음 해 2월 28일까지 365일이고, 칸 4개가 하루씩 차례로
    /// 지나가요: 1학기(3/1~6/30) 122일, 여름방학(7/1~8/31) 62일, 2학기(9/1~12/31) 122일, 겨울방학(1/1~2/28) 59일.
    /// 1배속 한 해는 240초, 하루는 240/365초예요 (결정 385·387·393). 값은 초안이에요 (확인 필요).
    /// </summary>
    public static class GameCalendar
    {
        /// <summary>한 해의 칸 수 (1학기, 여름방학, 2학기, 겨울방학).</summary>
        public const int SlotsPerYear = 4;

        /// <summary>여름방학 칸의 해 안 번호 (결정 312).</summary>
        public const int SummerSlot = 1;

        /// <summary>겨울방학 칸의 해 안 번호 (결정 387).</summary>
        public const int WinterSlot = 3;

        /// <summary>한 해의 날수.</summary>
        public const int DaysInYear = 365;

        /// <summary>1배속으로 한 해가 지나가는 데 걸리는 시간(초).</summary>
        public const float YearSeconds = 240f;

        /// <summary>하루가 지나가는 데 걸리는 시간(초). 한 해 240초를 365일로 나눈 값이에요.</summary>
        public const float DaySeconds = YearSeconds / DaysInYear;

        private const int FirstMonth = 3;

        // 3월부터 다음 해 2월까지 달마다 날수 (2월은 28일로 고정해요).
        private static readonly int[] MonthDays = { 31, 30, 31, 30, 31, 31, 30, 31, 30, 31, 31, 28 };

        // 칸마다 첫 날이 한 해 안에서 몇 번째 날인지 (0부터). 1학기 0, 여름방학 122, 2학기 184, 겨울방학 306.
        private static readonly int[] SlotStart = { 0, 122, 184, 306 };

        private static readonly int[] SlotDays = { 122, 62, 122, 59 };

        /// <summary>칸 하나의 날수. 0칸 122일, 1칸 62일, 2칸 122일, 3칸 59일.</summary>
        public static int DaysIn(int slotInYear)
        {
            CheckSlot(slotInYear);
            return SlotDays[slotInYear];
        }

        /// <summary>
        /// 그 칸이 방학(여름방학 1칸, 겨울방학 3칸)인지. 이름표예요: 학교가 쉬는지는 단계마다 달라서
        /// SchoolLifeSession.SchoolClosedIn이 정해요 (결정 394).
        /// </summary>
        public static bool IsVacationSlot(int slotInYear)
        {
            CheckSlot(slotInYear);
            return slotInYear == SummerSlot || slotInYear == WinterSlot;
        }

        /// <summary>칸 안의 dayInSlot번째 날(0부터)의 달과 일.</summary>
        public static (int month, int day) Date(int slotInYear, int dayInSlot)
        {
            CheckSlot(slotInYear);
            if (dayInSlot < 0 || dayInSlot >= SlotDays[slotInYear])
            {
                throw new ArgumentOutOfRangeException(nameof(dayInSlot), dayInSlot, "칸 안의 날 번호가 범위를 벗어났어요");
            }

            return DateOfYear(SlotStart[slotInYear] + dayInSlot);
        }

        /// <summary>한 해 안의 dayOfYear번째 날(0~364)의 달과 일.</summary>
        public static (int month, int day) DateOfYear(int dayOfYear)
        {
            if (dayOfYear < 0 || dayOfYear >= DaysInYear)
            {
                throw new ArgumentOutOfRangeException(nameof(dayOfYear), dayOfYear, "한 해 안의 날 번호가 범위를 벗어났어요");
            }

            int remaining = dayOfYear;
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
                throw new ArgumentOutOfRangeException(nameof(slotInYear), slotInYear, "칸 번호는 0~3이에요");
            }
        }
    }
}
