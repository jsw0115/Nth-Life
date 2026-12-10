using System;
using NthLife.DataModels;

namespace NthLife.Life
{
    /// <summary>
    /// 학자금 대출 장부예요. 받은 금액(Borrowed), 남은 빚(Balance), 갚은 금액(Repaid)을 따로 세요.
    /// 이자와 상환을 부르는 곳은 직장 설계에서 만들어요 (구현 계획 R4·R18, 결정 321, TBD-007).
    /// </summary>
    public sealed class LoanLedger
    {
        /// <summary>지금까지 받은 학자금(원). 이자·상환과 상관없이 받은 합이에요.</summary>
        public int Borrowed { get; private set; }

        /// <summary>남은 빚(원). 받은 금액 + 이자 − 갚은 금액이에요.</summary>
        public int Balance { get; private set; }

        /// <summary>지금까지 갚은 금액(원).</summary>
        public int Repaid { get; private set; }

        /// <summary>대출 금리(연).</summary>
        public double Rate => UniversityRules.LoanRate;

        /// <summary>장부를 저장 칸에 담아요 (구현계획_저장 Task 3a). 직장은 같은 객체를 받으니 한 번만 담아요.</summary>
        public LoanSaveData ToSave()
        {
            return new LoanSaveData { borrowed = Borrowed, balance = Balance, repaid = Repaid };
        }

        /// <summary>
        /// 저장한 장부 값으로 되살려요. 아직 쓰지 않은 장부에만 되고(아니면 InvalidOperationException), 음수는
        /// ArgumentException이에요 (S9). 이자·상환을 다시 계산하지 않고 세 값만 넣어요.
        /// </summary>
        public void Restore(LoanSaveData data)
        {
            if (data == null)
            {
                throw new ArgumentNullException(nameof(data));
            }

            if (Borrowed != 0 || Balance != 0 || Repaid != 0)
            {
                throw new InvalidOperationException("이미 쓴 장부에는 되살릴 수 없어요.");
            }

            if (data.borrowed < 0 || data.balance < 0 || data.repaid < 0)
            {
                throw new ArgumentException("대출 세이브의 값이 음수예요.", nameof(data));
            }

            Borrowed = data.borrowed;
            Balance = data.balance;
            Repaid = data.repaid;
        }

        /// <summary>
        /// 학자금을 더 받아요. 음수는 받을 수 없어요.
        /// </summary>
        public void Borrow(int amount)
        {
            if (amount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount), "빌리는 금액은 0 이상이어야 해요.");
            }

            Borrowed += amount;
            Balance += amount;
        }

        /// <summary>
        /// 빚을 갚고 실제로 낸 금액을 돌려줘요. 남은 빚보다 크면 남은 빚만 갚아요.
        /// </summary>
        public int Repay(int amount)
        {
            if (amount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount), "갚는 금액은 0 이상이어야 해요.");
            }

            int paid = Math.Min(amount, Balance);
            Balance -= paid;
            Repaid += paid;
            return paid;
        }

        /// <summary>
        /// 남은 빚에 이자(원 미만 짝수 반올림)를 더하고, 더한 이자를 돌려줘요.
        /// </summary>
        public int AddInterest(double rate)
        {
            if (rate < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(rate), "이율은 0 이상이어야 해요.");
            }

            int interest = (int)Math.Round(Balance * rate);
            Balance += interest;
            return interest;
        }
    }
}
