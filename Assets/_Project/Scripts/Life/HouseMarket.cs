using System;
using NthLife.Core;

namespace NthLife.Life
{
    /// <summary>
    /// 집값이에요. 해마다 삼각 분포(−5%, 가장 흔한 값 +3%, +8%)로 움직여 평균 +2%예요
    /// (결정 460·461, 인생 초안 4-2·5장, 초안).
    /// </summary>
    public sealed class HouseMarket
    {
        /// <summary>처음 집값(5억)으로 만들어요.</summary>
        public HouseMarket() : this(HousingRules.HouseStartPrice)
        {
        }

        /// <summary>그 집값(원)으로 만들어요 (저장한 판을 되살릴 때). 0 이하면 ArgumentException이에요.</summary>
        public HouseMarket(long price)
        {
            if (price <= 0)
            {
                throw new ArgumentException("집값은 0보다 커야 해요.", nameof(price));
            }

            Price = price;
        }

        /// <summary>지금 집값(원)이에요. 처음은 5억이에요.</summary>
        public long Price { get; private set; }

        /// <summary>
        /// 0 이상 1 이하 수 r를 삼각 분포의 변동률로 바꿔요(역함수). 0이면 −5%, 8/13이면 +3%, 1이면 +8%예요.
        /// </summary>
        public static double Change(double r)
        {
            double low = HousingRules.HouseLow;
            double mode = HousingRules.HouseMode;
            double high = HousingRules.HouseHigh;
            if (r < (mode - low) / (high - low))
            {
                return low + Math.Sqrt(r * (high - low) * (mode - low));
            }

            return high - Math.Sqrt((1 - r) * (high - low) * (high - mode));
        }

        /// <summary>한 해 지났어요. 무작위 한 번으로 집값을 바꾸고(원 단위 반올림) 변동률을 돌려줘요 (H13).</summary>
        public double Roll(IRandom random)
        {
            double change = Change(random.NextDouble());
            Price = (long)Math.Round(Price * (1 + change), MidpointRounding.AwayFromZero);
            return change;
        }

        /// <summary>집 팔 때 세금(원)이에요. 차익(집값 − 산 값)의 20%이고 손해면 0이에요 (인생 초안 4-2, 초안).</summary>
        public static long SaleTax(long price, long bought)
        {
            long gain = price - bought;
            return gain > 0 ? gain * HousingRules.SaleTaxPercent / 100 : 0;
        }
    }
}
