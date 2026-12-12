using System;

namespace NthLife.Life
{
    /// <summary>육아휴직 급여와 기간이에요 (구현계획_가족 Task 6, 결정 437·472). 값은 2026년 기준 초안이에요.</summary>
    public static class ParentalLeave
    {
        private const int CapStepMonths = 3;

        /// <summary>월 급여 = min(상한, 월급). 1~3달 250만, 4~6달 200만, 7달부터 160만. monthIndex는 1부터예요.</summary>
        public static int MonthlyPay(int salary, int monthIndex)
        {
            if (monthIndex < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(monthIndex));
            }

            int step = Math.Min((monthIndex - 1) / CapStepMonths, FamilyRules.LeaveCaps.Length - 1);
            return Math.Min(FamilyRules.LeaveCaps[step], salary);
        }

        /// <summary>
        /// startSlot(해 안 칸 번호)부터 slots칸이 덮는 달 수예요. 칸마다 월급날 수(4·2·4·2)라 1학기 칸부터 1·2·4칸은
        /// 4·6·12달이에요 (결정 486).
        /// </summary>
        public static int Months(int startSlot, int slots)
        {
            int months = 0;
            for (int i = 0; i < slots; i++)
            {
                int slot = (startSlot + i) % GameCalendar.SlotsPerYear;
                int last = GameCalendar.DaysIn(slot) - 1;
                months += GameCalendar.MonthIndex(slot, last) - GameCalendar.MonthIndex(slot, 0) + 1;
            }

            return months;
        }

        /// <summary>보기 번호(0 없음, 1·2·3)가 쓰는 칸 수(1·2·4)예요. 버튼 글자는 Months로 셈해요 (결정 486).</summary>
        public static int Slots(int option)
        {
            if (option < 0 || option >= FamilyRules.LeaveSlots.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(option));
            }

            return FamilyRules.LeaveSlots[option];
        }
    }
}
