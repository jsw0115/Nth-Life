using System;

namespace NthLife.Life
{
    /// <summary>
    /// 학자금 대출 장부예요. 받은 금액만 쌓고 이자는 계산하지 않아요 (구현 계획 R4, TBD-007).
    /// 갚는 일은 취업 뒤 설계에서 해요 (결정 321).
    /// </summary>
    public sealed class LoanLedger
    {
        /// <summary>지금까지 받은 학자금(원).</summary>
        public int Borrowed { get; private set; }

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
        }
    }
}
