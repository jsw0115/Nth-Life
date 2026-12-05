using System;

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
