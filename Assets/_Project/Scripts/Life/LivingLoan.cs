using System;
using NthLife.DataModels;

namespace NthLife.Life
{
    /// <summary>
    /// 생활비 대출 장부 한 장이에요. 마감은 처음 받은 날부터 5년(60달)이고 달마다 원리금 균등으로 내요.
    /// 금리는 처음 빌릴 때 신용 등급으로 정하고 그 뒤 바뀌지 않아요. 못 낸 달은 이자만 빚에 더하고 월 납입액은 그대로예요.
    /// 마감 달이 끝났는데 빚이 남으면 Defaulted예요: 이 클래스는 알리기만 하고, 인생을 끝내는 일은 부르는 쪽이 해요
    /// (결정 534, 구현계획_노후생활비 L6~L9).
    /// </summary>
    public sealed class LivingLoan
    {
        /// <summary>마감까지 달 수예요: 5년, 월 60번 균등 납입 (결정 534, 초안).</summary>
        public const int Months = 60;

        public LivingLoan()
        {
        }

        private LivingLoan(long balance, double rate, int dueMonths, long monthly, bool defaulted)
        {
            Balance = balance;
            Rate = rate;
            DueMonths = dueMonths;
            Monthly = monthly;
            Defaulted = defaulted;
        }

        /// <summary>남은 빚(원)이에요.</summary>
        public long Balance { get; private set; }

        /// <summary>마감까지 남은 달 수예요. 처음 60이고 월급날마다 하나씩 줄어요 (냈든 못 냈든).</summary>
        public int DueMonths { get; private set; }

        /// <summary>월 납입액(원)이에요. 빌릴 때마다 남은 달 수로 다시 계산해요.</summary>
        public long Monthly { get; private set; }

        /// <summary>연 금리예요. 처음 빌릴 때 신용 등급으로 정해요.</summary>
        public double Rate { get; private set; }

        /// <summary>true면 갚을 빚이 남아 있어요.</summary>
        public bool IsOpen => Balance > 0;

        /// <summary>마감 달이 끝났는데 빚이 남았어요. 한 번 true가 되면 그대로예요 (새로 빌리면 다시 시작해요).</summary>
        public bool Defaulted { get; private set; }

        /// <summary>이번 달 낼 돈(원)이에요. 마지막 달은 남은 빚 전부와 그 달 이자예요.</summary>
        public long Due
        {
            get
            {
                if (!IsOpen)
                {
                    return 0;
                }

                long all = Balance + InterestOf(Balance, Rate);
                return DueMonths <= 1 ? all : Math.Min(Monthly, all);
            }
        }

        /// <summary>저장 칸에 담아요 (빚(balance)이 0이면 대출 없음).</summary>
        public LivingLoanSaveData ToSave()
        {
            return new LivingLoanSaveData
            {
                balance = Balance, rate = Rate, due_months = DueMonths, monthly = Monthly, defaulted = Defaulted,
            };
        }

        /// <summary>
        /// 저장한 값으로 장부를 되살려요. 빚·월 납입액이 음수이거나, 남은 달이 0~60 밖이거나, 금리가 0~1 밖이면
        /// ArgumentException이에요 (S9). 빚이 남은 장부는 게임이 만들 수 없는 값도 막아요: 금리가 0이거나, 남은 달이 0인데
        /// Defaulted가 아니면 안 돼요. 거꾸로 Defaulted인데 남은 달이 있어도 안 돼요: 마감 종료가 영영 서지 않아요 (Borrow는
        /// 닫힌 장부의 Defaulted를 지워서 게임은 못 만들어요). 금리는 늘 4% 이상이고 남은 달 0은 마감을 넘겼을 때만이에요
        /// (결정 534). 월 납입액 0은
        /// 막지 않아요: 아주 작은 빚(수십 원 아래)은 월 납입이 0으로 반올림돼서 생길 수 있어요. 빚이 없는 장부(balance 0)의
        /// 남은 월 납입·Defaulted도 막지 않아요 (PayOff 뒤 그대로 남아요). 값을 초안 상수와 맞춰 보지는 않아요.
        /// </summary>
        public static LivingLoan Restore(long balance, double rate, int dueMonths, long monthly, bool defaulted)
        {
            bool valid = balance >= 0 && monthly >= 0 && rate >= 0 && rate <= 1
                && dueMonths >= 0 && dueMonths <= Months
                && (balance == 0 || (rate > 0 && (defaulted ? dueMonths == 0 : dueMonths > 0)));
            if (!valid)
            {
                throw new ArgumentException("생활비 대출 세이브의 빚·금리·남은 달·월 납입액이 맞지 않아요.");
            }

            return new LivingLoan(balance, rate, dueMonths, monthly, defaulted);
        }

        /// <summary>
        /// amount를 빌려요. 처음이면 금리와 60달 마감을 정하고, 이미 빚이 있으면 금액만 더하고 마감·금리는 그대로예요
        /// (신용 등급이 1~5 밖이거나 amount가 0 이하면 ArgumentOutOfRangeException).
        /// </summary>
        public void Borrow(long amount, int creditGrade)
        {
            if (amount <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount), amount, "빌리는 돈은 0보다 커야 해요.");
            }

            double rate = HousingRules.RateFor(creditGrade);
            if (!IsOpen)
            {
                // shortcut: 더 빌릴 때 금리는 처음 것을 그대로 써요(제안). 등급이 달라져도 섞지 않아요. 가중 평균이 필요하면 그때 바꿔요.
                Rate = rate;
                DueMonths = Months;
                Defaulted = false;
            }

            Balance += amount;
            // 마감이 지난(DueMonths 0) 빚도 0으로 나누지 않게 한 달로 계산해요.
            Monthly = HomeLoan.MonthlyPayment(Balance, Rate, Math.Max(1, DueMonths));
        }

        /// <summary>이번 달 낼 돈을 제때 냈어요. 이자를 뺀 만큼 빚이 줄고 남은 달이 하나 줄어요.</summary>
        public void Pay()
        {
            if (!IsOpen)
            {
                return;
            }

            Balance -= Due - InterestOf(Balance, Rate);
            CountDown();
        }

        /// <summary>이번 달을 못 냈어요. 이자만 빚에 더하고 월 납입액은 그대로, 남은 달은 하나 줄어요.</summary>
        public void Miss()
        {
            if (!IsOpen)
            {
                return;
            }

            Balance += InterestOf(Balance, Rate);
            CountDown();
        }

        /// <summary>amount만큼 먼저 갚아요. 빚보다 많으면 빚만큼만 갚고, 실제로 갚은 돈을 돌려줘요.</summary>
        public long PayOff(long amount)
        {
            long paid = Math.Max(0, Math.Min(amount, Balance));
            Balance -= paid;
            if (!IsOpen)
            {
                DueMonths = 0;
            }

            return paid;
        }

        private void CountDown()
        {
            DueMonths = IsOpen ? Math.Max(0, DueMonths - 1) : 0;
            if (IsOpen && DueMonths == 0)
            {
                Defaulted = true;
            }
        }

        private static long InterestOf(long balance, double rate)
        {
            return (long)Math.Round(balance * (rate / 12), MidpointRounding.AwayFromZero);
        }
    }
}
