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
            : this(principal, rate, months, interestOnly ? InterestOf(principal, rate)
                : MonthlyPayment(principal, rate, months), interestOnly)
        {
        }

        private HomeLoan(long balance, double rate, int monthsLeft, long monthly, bool interestOnly)
        {
            Balance = balance;
            Rate = rate;
            MonthsLeft = monthsLeft;
            Monthly = monthly;
            InterestOnly = interestOnly;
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

        /// <summary>주택 대출을 만들어요: 360달 원리금 균등, 금리는 등급으로 정하고 rateCut(신생아 특례)만큼 낮춰요.</summary>
        public static HomeLoan Mortgage(long principal, int grade, double rateCut = 0)
        {
            return new HomeLoan(principal, HousingRules.RateFor(grade) - rateCut, HousingRules.LoanMonths, false);
        }

        /// <summary>전세 대출을 만들어요: 이자만 내고 금리는 등급으로 정해요.</summary>
        public static HomeLoan Jeonse(long principal, int grade)
        {
            return new HomeLoan(principal, HousingRules.RateFor(grade), 0, true);
        }

        /// <summary>
        /// 저장한 값으로 대출을 되살려요. 빚·월 상환액이 음수이거나, 남은 달이 0~360 밖이거나, 금리가 0~1 밖이면
        /// ArgumentException이에요 (S9). 값을 초안 상수와 맞춰 보지는 않아요: 초안을 고쳐도 저장한 판이 버려지지 않아요.
        /// </summary>
        public static HomeLoan Restore(long balance, double rate, int monthsLeft, long monthly, bool interestOnly)
        {
            bool valid = balance >= 0 && monthly >= 0 && rate >= 0 && rate <= 1
                && monthsLeft >= 0 && monthsLeft <= HousingRules.LoanMonths;
            if (!valid)
            {
                throw new ArgumentException("대출 세이브의 빚·금리·남은 달·월 상환액이 맞지 않아요.");
            }

            return new HomeLoan(balance, rate, monthsLeft, monthly, interestOnly);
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
