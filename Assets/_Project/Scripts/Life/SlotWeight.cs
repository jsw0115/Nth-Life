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

        /// <summary>
        /// 칸마다 한 번 굴리는 확률을 한 해 4칸에 맞춰 바꿔요 (결정 406). perOldSlot은 한 해 3칸이던 때 칸마다의 확률
        /// p이고, 돌려주는 값은 1 − (1 − p)^(3/4)예요. 한 해 4번 굴려도 한 해에 한 번 이상 일어날 확률이 3칸 때와 같아요
        /// (10% → 약 7.6%).
        /// </summary>
        public static double PerSlotChance(double perOldSlot)
        {
            return 1.0 - Math.Pow(1.0 - perOldSlot, (double)BaseSlots / GameCalendar.SlotsPerYear);
        }

        /// <summary>날수로 나눈 돈의 단위(원, 초안)예요 (게시판 39, D-01).</summary>
        public const int MoneyUnit = 100;

        private const int MoneyDenominator = Denominator * MoneyUnit;

        /// <summary>돈의 몫이에요. MoneyUnit 단위로 자르고 버린 몫은 carry로 넘겨서 한 해 합계는 그대로예요.</summary>
        public static int ApplyMoney(int value, int slotInYear, ref int carry)
        {
            long total = (long)value * Numerator(slotInYear) + carry;
            carry = (int)(total % MoneyDenominator);
            return (int)(total / MoneyDenominator) * MoneyUnit;
        }

        /// <summary>ApplyMoney의 몫이 넘지 않는 값이에요. 비용을 낼 수 있는지 볼 때 써요.</summary>
        public static int CeilingMoney(int value, int slotInYear)
        {
            long scaled = (long)value * Numerator(slotInYear);
            long units = scaled >= 0 ? (scaled + MoneyDenominator - 1) / MoneyDenominator : scaled / MoneyDenominator;
            return (int)units * MoneyUnit;
        }

        /// <summary>화면에 보여 줄 돈의 몫이에요. carry 없이 MoneyUnit 단위로 반올림해요.</summary>
        public static int PreviewMoney(int value, int slotInYear)
        {
            double units = (double)value * Numerator(slotInYear) / MoneyDenominator;
            return (int)Math.Round(units, MidpointRounding.AwayFromZero) * MoneyUnit;
        }

        /// <summary>화면에 보여 줄 그 칸의 몫이에요. carry 없이 반올림해요 (돈 검사는 Ceiling).</summary>
        public static int Preview(int value, int slotInYear)
        {
            return (int)Math.Round((double)value * Numerator(slotInYear) / Denominator, MidpointRounding.AwayFromZero);
        }
    }
}
