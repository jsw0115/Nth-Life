using System;
using NthLife.DataModels;

namespace NthLife.Life
{
    /// <summary>
    /// 예금 통장이에요. 이자는 달마다 월말 잔액 × 3% ÷ 12(원 아래 버림)를 쌓아 두었다가, 연말에 잔액에 더해요
    /// (결정 371, 인생 초안 5장). 쌓인 이자에는 이자가 붙지 않아요.
    /// </summary>
    public sealed class SavingsAccount
    {
        /// <summary>통장에 있는 돈(원).</summary>
        public long Balance { get; private set; }

        /// <summary>올해 쌓인, 아직 잔액에 더하지 않은 이자(원).</summary>
        public long Accrued { get; private set; }

        /// <summary>돈을 넣어요. 0원 이하면 ArgumentOutOfRangeException이에요.</summary>
        public void Put(long amount)
        {
            if (amount <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount), amount, "넣는 돈은 0원보다 커야 해요");
            }

            Balance += amount;
        }

        /// <summary>돈을 빼요. 0원 이하거나 잔액보다 많으면 ArgumentOutOfRangeException이에요.</summary>
        public void Take(long amount)
        {
            if (amount <= 0 || amount > Balance)
            {
                throw new ArgumentOutOfRangeException(nameof(amount), amount, "빼는 돈은 1원 이상, 잔액 이하여야 해요");
            }

            Balance -= amount;
        }

        /// <summary>월말 정산: 지금 잔액으로 한 달 이자(잔액 × 3 ÷ 1200, 버림)를 쌓아요.</summary>
        public void CloseMonth()
        {
            Accrued += Balance * FinanceRules.DepositRatePercent / 1200;
        }

        /// <summary>연말 지급: 쌓인 이자를 잔액에 더하고, 더한 이자를 돌려줘요.</summary>
        public long PayInterest()
        {
            long paid = Accrued;
            Balance += paid;
            Accrued = 0;
            return paid;
        }

        /// <summary>통장 상태를 저장 칸에 담아요 (구현계획_저장 Task 4b).</summary>
        public DepositSaveData ToSave() => new DepositSaveData { balance = Balance, accrued = Accrued };

        /// <summary>
        /// 저장한 상태로 되살려요. 음수면 ArgumentException이고 그때는 아무것도 바꾸지 않아요 (S9).
        /// </summary>
        public void Restore(DepositSaveData data)
        {
            if (data == null)
            {
                throw new ArgumentNullException(nameof(data));
            }

            if (data.balance < 0 || data.accrued < 0)
            {
                throw new ArgumentException("예금 세이브의 잔액·이자가 맞지 않아요.", nameof(data));
            }

            Balance = data.balance;
            Accrued = data.accrued;
        }
    }
}
