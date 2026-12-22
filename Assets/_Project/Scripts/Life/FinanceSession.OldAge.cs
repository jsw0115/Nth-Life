using System;

namespace NthLife.Life
{
    /// <summary>노후에 고르는 생활비 단계와 자녀 도움, 남은 빚이에요 (게시판 77). life.finance에 저장해요.</summary>
    public sealed partial class FinanceSession
    {
        /// <summary>생활비 단계예요 (RetirementRules.SpendingPercents의 차례). 0은 예전과 같은 100%예요.</summary>
        public int SpendingLevel { get; private set; }

        /// <summary>자녀가 이미 한 번 도와줬는지예요.</summary>
        public bool ChildHelped { get; private set; }

        /// <summary>생활비 대출이나 주택·전세 대출이 남았는지예요. 학자금은 은퇴 뒤에 갚을 길이 없어서 빼요 (게시판 77).</summary>
        public bool HasDebt => LivingLoan.IsOpen || Housing.LoanBalance > 0;

        /// <summary>생활비 단계를 골라요. 표에 없는 단계면 ArgumentOutOfRangeException이에요.</summary>
        public void SetSpending(int level)
        {
            if (!ValidSpending(level))
            {
                throw new ArgumentOutOfRangeException(nameof(level));
            }

            SpendingLevel = level;
        }

        /// <summary>자녀 도움을 받아요. 한 번뿐이라 또 부르면 InvalidOperationException이에요.</summary>
        public void TakeChildHelp()
        {
            if (ChildHelped)
            {
                throw new InvalidOperationException("자녀는 한 번만 도와줘요.");
            }

            ChildHelped = true;
            _school.AddMoney(RetirementRules.ChildHelp);
        }

        private static bool ValidSpending(int level) => level >= 0 && level < RetirementRules.SpendingPercents.Length;
    }
}
