using System;

namespace NthLife.Life
{
    /// <summary>계절이에요. 잔디 색과 기본 옷이 바뀌어요 (게시판 31).</summary>
    public enum Season
    {
        Spring,
        Summer,
        Autumn,
        Winter,
    }

    /// <summary>
    /// 마을에 보여 주는 달력이에요. 한 해는 3월 1일부터 다음 해 2월 28일까지 365일이고, 칸 4개가 하루씩 차례로
    /// 지나가요: 1학기(3/1~6/30) 122일, 여름방학(7/1~8/31) 62일, 2학기(9/1~12/31) 122일, 겨울방학(1/1~2/28) 59일.
    /// 1배속 한 해는 300초, 하루는 300/365초예요 (결정 385·387·393·722). 값은 초안이에요 (확인 필요).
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
        public const float YearSeconds = 300f;

        /// <summary>하루가 지나가는 데 걸리는 시간(초). 한 해 300초를 365일로 나눈 값이에요.</summary>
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

        /// <summary>그 달(1~12)의 계절. 3~5월 봄, 6~8월 여름, 9~11월 가을, 12~2월 겨울이에요 (게시판 31).</summary>
        public static Season SeasonOf(int month) => (Season)((month + 9) % 12 / 3);

        /// <summary>한 해 안의 dayOfYear번째 날(0~364)의 달과 일.</summary>
        public static (int month, int day) DateOfYear(int dayOfYear)
        {
            (int monthIndex, int dayInMonth) = MonthOf(dayOfYear);
            return ((monthIndex + FirstMonth - 1) % 12 + 1, dayInMonth + 1);
        }

        // 한 해 안의 날(0~364)이 3월부터 센 몇 번째 달(0부터)의 몇 번째 날(0부터)인지.
        private static (int monthIndex, int dayInMonth) MonthOf(int dayOfYear)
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

            return (monthIndex, remaining);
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

        /// <summary>칸 안의 날이 3월부터 센 몇 번째 달인지 (3월 0 ~ 2월 11). 월말 정산에 써요.</summary>
        public static int MonthIndex(int slotInYear, int dayInSlot)
        {
            return MonthOf(DayOfYear(slotInYear, dayInSlot)).monthIndex;
        }

        /// <summary>칸 안의 날이 그 달의 마지막 날인지 (3/31, 4/30 … 2/28). 한 해에 12번이에요.</summary>
        public static bool IsMonthEnd(int slotInYear, int dayInSlot)
        {
            (int monthIndex, int dayInMonth) = MonthOf(DayOfYear(slotInYear, dayInSlot));
            return dayInMonth == MonthDays[monthIndex] - 1;
        }

        /// <summary>달마다 밤인 마지막 날수 (결정 392, 달력 Q3 A). 값은 초안이에요.</summary>
        public const int NightDays = 7;

        /// <summary>깨어 있는 날의 시작 시각(분). 07:00.</summary>
        public const int WakeMinutes = 420;

        /// <summary>잠드는 시각(분). 22:00.</summary>
        public const int BedMinutes = 1320;

        private const int MinutesPerDay = 1440;

        /// <summary>
        /// 한 해 안의 dayOfYear번째 날(0~364)이 밤인지: 달의 마지막 NightDays일이에요 (결정 388·392). 밤에는 효과를
        /// 쌓지 않고 말풍선도 굴리지 않아요. 날짜는 멈추지 않아요.
        /// </summary>
        public static bool IsNight(int dayOfYear)
        {
            (int monthIndex, int dayInMonth) = MonthOf(dayOfYear);
            return dayInMonth >= MonthDays[monthIndex] - NightDays;
        }

        /// <summary>
        /// 그날 dayProgress(0~1)만큼 지난 때의 시계(분, 0~1439). 한 달이 하루 한 바퀴예요 (결정 389): 깨어 있는 날에
        /// 07:00 → 22:00, 밤 7일에 22:00 → 다음 날 07:00을 고르게 나눠요. 달 첫날 0에 420, 달 끝에 다시 420이에요.
        /// </summary>
        public static int ClockMinutes(int dayOfYear, float dayProgress)
        {
            (int monthIndex, int dayInMonth) = MonthOf(dayOfYear);
            double p = Math.Max(0.0, Math.Min(1.0, dayProgress));
            int awake = MonthDays[monthIndex] - NightDays;
            const double dayLength = BedMinutes - WakeMinutes;
            const double nightLength = MinutesPerDay + WakeMinutes - BedMinutes;
            double minutes = dayInMonth < awake
                ? WakeMinutes + dayLength * (dayInMonth + p) / awake
                : BedMinutes + nightLength * (dayInMonth - awake + p) / NightDays;
            return (int)Math.Floor(minutes + 1e-9) % MinutesPerDay;
        }

        /// <summary>칸 하나의 깨어 있는 날수. 0칸 94일, 1칸 48일, 2칸 94일, 3칸 45일.</summary>
        public static int AwakeDaysIn(int slotInYear)
        {
            CheckSlot(slotInYear);
            return AwakeBefore(SlotStart[slotInYear] + SlotDays[slotInYear]) - AwakeBefore(SlotStart[slotInYear]);
        }

        /// <summary>한 해의 깨어 있는 날수 (281일).</summary>
        public static int AwakeDaysInYear => AwakeBefore(DaysInYear);

        /// <summary>칸 안의 dayInSlot번째 날(0부터) 앞에 그 칸의 깨어 있는 날이 며칠 있는지.</summary>
        public static int AwakeIndex(int slotInYear, int dayInSlot)
        {
            int dayOfYear = DayOfYear(slotInYear, dayInSlot);
            return AwakeBefore(dayOfYear) - AwakeBefore(SlotStart[slotInYear]);
        }

        /// <summary>한 해 안의 dayOfYear번째 날(0~364) 앞에 깨어 있는 날이 며칠 있는지 (휴학·병역 같은 한 해 기간용).</summary>
        public static int AwakeIndexOfYear(int dayOfYear)
        {
            MonthOf(dayOfYear);
            return AwakeBefore(dayOfYear);
        }

        // 한 해의 처음부터 dayOfYear번째 날 앞까지(0~365)의 깨어 있는 날 수.
        private static int AwakeBefore(int dayOfYear)
        {
            int count = 0;
            int monthIndex = 0;
            while (dayOfYear > 0)
            {
                int days = Math.Min(dayOfYear, MonthDays[monthIndex]);
                count += Math.Min(days, MonthDays[monthIndex] - NightDays);
                dayOfYear -= days;
                monthIndex++;
            }

            return count;
        }

        /// <summary>"3월 1일" 모양.</summary>
        public static string Text(int slotInYear, int dayInSlot) => Text(DayOfYear(slotInYear, dayInSlot));

        /// <summary>한 해 안의 dayOfYear번째 날(0~364)의 "3월 1일" 모양.</summary>
        public static string Text(int dayOfYear)
        {
            (int month, int day) = DateOfYear(dayOfYear);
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
