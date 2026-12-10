using System;
using NthLife.DataModels;

namespace NthLife.Life
{
    /// <summary>
    /// 청년미래적금이에요: 19~34세, 평생 한 번, 월 10만~50만원(10만원 단위), 36달 납입, 만기 때 넣은 돈의 6%를
    /// 기여금으로 받고 중간에 해지하면 넣은 돈만 돌려받아요 (인생 초안 5-1, 결정 141·354). 값은 초안이에요.
    /// </summary>
    public sealed class YouthSaving
    {
        /// <summary>지금 들어 있는지.</summary>
        public bool Joined { get; private set; }

        /// <summary>한 번이라도 들었는지 (만기든 해지든 다시 못 들어요).</summary>
        public bool Used { get; private set; }

        /// <summary>월 납입액(원). 들어 있을 때만 뜻이 있어요.</summary>
        public int Monthly { get; private set; }

        /// <summary>납입한 달 수.</summary>
        public int MonthsPaid { get; private set; }

        /// <summary>지금까지 넣은 돈(원).</summary>
        public long Paid { get; private set; }

        /// <summary>만기 때 받을 기여금(원): 넣은 돈 × 6 ÷ 100.</summary>
        public long Bonus => Paid * FinanceRules.SavingBonusPercent / 100;

        /// <summary>나이와 이전 가입 기록으로 들 수 있는지.</summary>
        public static bool CanJoin(int age, bool used)
        {
            return !used && age >= FinanceRules.SavingMinAge && age <= FinanceRules.SavingMaxAge;
        }

        /// <summary>가입해요. 조건 밖이면 InvalidOperationException, 금액이 단위 밖이면 ArgumentException이에요.</summary>
        public void Join(int age, int monthly)
        {
            if (Joined || !CanJoin(age, Used))
            {
                throw new InvalidOperationException("청년미래적금에 들 수 없어요");
            }

            if (monthly <= 0 || monthly > FinanceRules.SavingMax || monthly % FinanceRules.SavingStep != 0)
            {
                throw new ArgumentException("월 납입액은 10만~50만원, 10만원 단위예요", nameof(monthly));
            }

            Joined = true;
            Used = true;
            Monthly = monthly;
            MonthsPaid = 0;
            Paid = 0;
        }

        /// <summary>한 달 납입을 기록해요. 만기(36번째)면 true예요.</summary>
        public bool Pay()
        {
            if (!Joined)
            {
                throw new InvalidOperationException("들어 있지 않아요");
            }

            MonthsPaid++;
            Paid += Monthly;
            return MonthsPaid >= FinanceRules.SavingMonths;
        }

        /// <summary>만기 지급: 넣은 돈 + 기여금을 돌려주고 끝내요.</summary>
        public long Payout()
        {
            long total = Paid + Bonus;
            End();
            return total;
        }

        /// <summary>해지: 넣은 돈만 돌려주고(기여금 없음) 끝내요. 다시 들 수 없어요.</summary>
        public long Cancel()
        {
            long total = Paid;
            End();
            return total;
        }

        /// <summary>적금 상태를 저장 칸에 담아요 (구현계획_저장 Task 4b).</summary>
        public SavingSaveData ToSave() => new SavingSaveData
        {
            joined = Joined,
            used = Used,
            monthly = Monthly,
            months_paid = MonthsPaid,
            paid = Paid,
        };

        /// <summary>
        /// 저장한 상태로 되살려요. 들어 있는데 가입 기록·월 납입액·납입 달·넣은 돈이 서로 안 맞거나, 안 들어 있는데 값이 남아
        /// 있으면 ArgumentException이고 그때는 아무것도 바꾸지 않아요 (S9).
        /// </summary>
        public void Restore(SavingSaveData data)
        {
            if (data == null)
            {
                throw new ArgumentNullException(nameof(data));
            }

            if (!IsConsistent(data))
            {
                throw new ArgumentException("적금 세이브의 가입·납입 값이 맞지 않아요.", nameof(data));
            }

            Joined = data.joined;
            Used = data.used;
            Monthly = data.monthly;
            MonthsPaid = data.months_paid;
            Paid = data.paid;
        }

        // 가입 중이면 평생 한 번 들었다는 기록(used)이 있고 납입은 만기(36번째)에 이르기 전이에요. 끝나면 값이 모두 0이에요.
        private static bool IsConsistent(SavingSaveData data)
        {
            if (!data.joined)
            {
                return data.monthly == 0 && data.months_paid == 0 && data.paid == 0;
            }

            bool unit = data.monthly > 0 && data.monthly <= FinanceRules.SavingMax
                && data.monthly % FinanceRules.SavingStep == 0;
            bool months = data.months_paid >= 0 && data.months_paid < FinanceRules.SavingMonths;
            return data.used && unit && months && data.paid == (long)data.monthly * data.months_paid;
        }

        private void End()
        {
            if (!Joined)
            {
                throw new InvalidOperationException("들어 있지 않아요");
            }

            Joined = false;
            Monthly = 0;
            MonthsPaid = 0;
            Paid = 0;
        }
    }
}
