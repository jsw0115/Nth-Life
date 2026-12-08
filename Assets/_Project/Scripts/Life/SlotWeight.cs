using System;

namespace NthLife.Life
{
    /// <summary>
    /// 칸 하나의 값(장소 효과·비용·용돈·자연 감소)을 그 칸의 날수에 비례해 나눠요 (결정 390). 한 칸의 몫은
    /// 값 × 날수 × 3 / 365이고, 0 쪽으로 자른 나머지는 carry에 남겨 다음 칸에 더해요. 한 해 4칸의 날수 합이
    /// 365일이라, 같은 값을 한 해 동안 쓰면 몫의 합은 정확히 3 × 값(칸 3개였던 때의 한 해 합계)이에요.
    /// </summary>
    public static class SlotWeight
    {
        /// <summary>한 해 합계를 맞추는 옛 칸 수 (한 해 3칸).</summary>
        public const int BaseSlots = 3;

        /// <summary>몫의 분모 (한 해 날수).</summary>
        public const int Denominator = GameCalendar.DaysInYear;

        /// <summary>그 칸 몫의 분자: 날수 × 3. 분모는 365예요.</summary>
        public static int Numerator(int slotInYear) => GameCalendar.DaysIn(slotInYear) * BaseSlots;

        /// <summary>
        /// 그 칸의 몫을 돌려줘요. (값 × 분자 + carry)를 365로 나눠 0 쪽으로 자르고, 나머지를 carry에 남겨요.
        /// carry는 늘 −364~364예요.
        /// </summary>
        public static int Apply(int value, int slotInYear, ref int carry)
        {
            long total = (long)value * Numerator(slotInYear) + carry;
            carry = (int)(total % Denominator);
            return (int)(total / Denominator);
        }

        /// <summary>화면에 보여 줄 그 칸의 몫이에요. carry 없이 반올림해요 (돈 검사에도 써요).</summary>
        public static int Preview(int value, int slotInYear)
        {
            return (int)Math.Round((double)value * Numerator(slotInYear) / Denominator, MidpointRounding.AwayFromZero);
        }
    }
}
