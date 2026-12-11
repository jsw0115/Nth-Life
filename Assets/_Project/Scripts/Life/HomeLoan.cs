using System;

namespace NthLife.Life
{
    /// <summary>
    /// 주택·전세 대출이에요. 금리는 빌릴 때 신용 등급으로 정하고 그 뒤 바뀌지 않아요. 주택 대출은 원리금 균등 360달,
    /// 전세 대출은 이자만 내요. 못 갚은 달은 이자만 잔액에 더하고 남은 달은 그대로예요 (H14, 결정 462, 인생 초안 4-2, 초안).
    /// </summary>
    public sealed class HomeLoan
    {
        private HomeLoan(long principal, double rate, int months, bool interestOnly)
        {
            Balance = principal;
            Rate = rate;
            MonthsLeft = months;
            InterestOnly = interestOnly;
            Monthly = interestOnly ? InterestOf(principal, rate) : MonthlyPayment(principal, rate, months);
        }

        /// <summary>남은 빚(원)이에요.</summary>
        public long Balance { get; private set; }

        /// <summary>연 금리예요.</summary>
        public double Rate { get; }

        /// <summary>남은 상환 달 수예요. 전세 대출은 기한이 없어 0이에요.</summary>
        public int MonthsLeft { get; private set; }

        /// <summary>빌릴 때 정한 월 상환액(원)이에요. 전세 대출은 처음 이자예요.</summary>
        public long Monthly { get; }

        /// <summary>true면 이자만 내요 (전세 대출).</summary>
        public bool InterestOnly { get; }

        /// <summary>이번 달 낼 돈(원)이에요. 마지막 달은 남은 빚 전부예요.</summary>
        public long Due
        {
            get
            {
                if (Balance == 0)
                {
                    return 0;
                }

                long interest = InterestOf(Balance, Rate);
                if (InterestOnly)
                {
                    return interest;
                }

                long all = Balance + interest;
                return MonthsLeft <= 1 ? all : Math.Min(Monthly, all);
            }
        }

        /// <summary>원리금 균등 월 상환액(원)이에요: 원 단위 반올림 (인생 초안 8장).</summary>
        public static long MonthlyPayment(long principal, double rate, int months)
        {
            double r = rate / 12;
            double pay = principal * r / (1 - Math.Pow(1 + r, -months));
            return (long)Math.Round(pay, MidpointRounding.AwayFromZero);
        }

        /// <summary>주택 대출을 만들어요: 360달 원리금 균등, 금리는 등급으로 정해요.</summary>
        public static HomeLoan Mortgage(long principal, int grade)
        {
            return new HomeLoan(principal, HousingRules.RateFor(grade), HousingRules.LoanMonths, false);
        }

        /// <summary>전세 대출을 만들어요: 이자만 내고 금리는 등급으로 정해요.</summary>
        public static HomeLoan Jeonse(long principal, int grade)
        {
            return new HomeLoan(principal, HousingRules.RateFor(grade), 0, true);
        }

        /// <summary>이번 달 낼 돈을 제때 냈어요. 이자를 뺀 만큼 빚이 줄고 남은 달이 하나 줄어요.</summary>
        public void Pay()
        {
            if (Balance == 0)
            {
                return;
            }

            long principalPart = InterestOnly ? 0 : Due - InterestOf(Balance, Rate);
            Balance -= principalPart;
            if (!InterestOnly)
            {
                MonthsLeft = Balance == 0 ? 0 : MonthsLeft - 1;
            }
        }

        /// <summary>이번 달을 못 냈어요. 이자만 빚에 더하고 남은 달은 그대로예요.</summary>
        public void Miss()
        {
            Balance += InterestOf(Balance, Rate);
        }

        /// <summary>amount만큼 먼저 갚아요. 빚보다 많으면 빚만큼만 갚고, 실제로 갚은 돈을 돌려줘요.</summary>
        public long PayOff(long amount)
        {
            long paid = Math.Max(0, Math.Min(amount, Balance));
            Balance -= paid;
            if (Balance == 0 && !InterestOnly)
            {
                MonthsLeft = 0;
            }

            return paid;
        }

        private static long InterestOf(long balance, double rate)
        {
            return (long)Math.Round(balance * (rate / 12), MidpointRounding.AwayFromZero);
        }
    }
}
