using System;
using System.Collections.Generic;
using System.Linq;

namespace NthLife.Life
{
    /// <summary>노후에 돈이 모자랄 칸 앞에서 내놓는 생활비 대출이에요. 카드에 보여 주고 받으면 이 금액을 빌려요 (결정 534).</summary>
    public sealed class LoanOffer
    {
        /// <summary>빌릴 돈(원)이에요.</summary>
        public long Amount { get; set; }

        /// <summary>마감까지 달 수예요. 새 대출은 60, 이미 있으면 합쳐서 남은 달 그대로예요 (L8).</summary>
        public int Months { get; set; }

        /// <summary>연 금리예요. 새 대출은 지금 신용 등급, 이미 있으면 처음 금리예요.</summary>
        public double Rate { get; set; }

        /// <summary>받은 뒤의 월 납입액(원)이에요.</summary>
        public long Monthly { get; set; }
    }

    /// <summary>
    /// 칸 앞 판정과 대출 금액이에요 (구현계획_노후생활비 L7·L10). 앞으로의 월급날을 칸 날수로 세요: 칸은 122·62·122·59일이라
    /// 월급날이 4·2·4·2번이에요. 이자·주가는 현금을 바꾸지 않고, 주택 상환·적금·신문은 모자라면 빠지지 않아 현금을 0 아래로
    /// 밀지 않아서 빼고 어림해요. 어림이 낙관이어도 마이너스를 허용하고(L5) 다음 칸 앞에서 다시 봐요.
    /// </summary>
    public sealed partial class RetirementSession
    {
        // 그 나이의 월 연금이에요. 65세 전에는 0이에요.
        private int PensionAt(int age) =>
            age < RetirementRules.PensionAge ? 0 : (int)((long)_lastPay * RetirementRules.PensionPercent / 100);

        // 이 칸 월급날에 돈이 0 아래로 내려가면 대출을 내놓아요. 금액은 앞으로 60번 월급날의 (생활비 − 연금) 합에서 가진 돈을
        // 뺀 값(L7)과 이 칸의 부족분 중 큰 값이에요: 기존 대출 납입 때문에만 모자라도 카드가 떠요 (결정 535).
        // 마감 달 월급날이 이 칸에 끼면 카드가 없어요: 빌려도 그 돈이 마감에 같이 갚혀 마감 달을 못 넘겨요 (결정 543).
        // 그 월급날에 모자라면 여기서 바로 빚으로 끝나고(null), 낼 수 있으면 그 칸은 카드 없이 보내요: 마감 뒤에 모자란
        // 달은 다음 칸 앞에서 새 60달 대출로 다시 봐요 (L5).
        private LoanOffer Offer()
        {
            var (low, deadline) = SlotLow();
            if (deadline == Deadline.Short)
            {
                _school.EndByDebt();
                return null;
            }

            if (low >= 0 || deadline == Deadline.Paid)
            {
                return null;
            }

            long gap = Paydays().Take(LivingLoan.Months).Sum(p => Living - PensionAt(p.age));
            return Quote(Math.Max(gap - _school.Money, -low));
        }

        // 이 칸에 마감 달 월급날이 끼는지, 끼면 그날 낼 수 있는지예요.
        private enum Deadline
        {
            None,
            Paid,
            Short,
        }

        // 이 칸 월급날마다 연금 − 생활비 − 그날 대출 납입을 쌓아 가장 낮았던 돈이에요. 대출은 장부를 복사해 낸 것으로 치고
        // 납입을 그날 것으로 세요: 마감 달의 남은 빚 전부는 그날 한 번만 내요.
        private (long low, Deadline deadline) SlotLow()
        {
            LivingLoan loan = _finance.LivingLoan;
            LivingLoan ledger =
                LivingLoan.Restore(loan.Balance, loan.Rate, loan.DueMonths, loan.Monthly, loan.Defaulted);
            long money = _school.Money;
            long low = money;
            var deadline = Deadline.None;
            foreach (var (_, age) in Paydays().TakeWhile(p => p.thisSlot))
            {
                bool last = ledger.IsOpen && ledger.DueMonths <= 1;
                money += PensionAt(age) - Living - ledger.Due;
                deadline = last ? (money < 0 ? Deadline.Short : Deadline.Paid) : deadline;
                ledger.Pay();
                low = Math.Min(low, money);
            }

            return (low, deadline);
        }

        // 이 칸부터 100세 전까지의 월급날마다 (이 칸인지, 그날 나이)예요. 칸 위치가 0으로 돌면 한 살 늘어요.
        private IEnumerable<(bool thisSlot, int age)> Paydays()
        {
            int slot = _school.SlotInYear;
            int age = _school.Age;
            for (var first = true; age < RetirementRules.EndAge; first = false)
            {
                int count = Enumerable.Range(0, GameCalendar.DaysIn(slot))
                    .Count(day => GameCalendar.Date(slot, day).day == WorkRules.PayDay);
                for (var i = 0; i < count; i++)
                {
                    yield return (first, age);
                }

                slot = (slot + 1) % GameCalendar.SlotsPerYear;
                age += slot == 0 ? 1 : 0;
            }
        }

        // 받았을 때의 조건을 장부를 바꾸지 않고 미리 계산해요. LivingLoan.Borrow와 같은 규칙이에요 (L6·L8).
        private LoanOffer Quote(long amount)
        {
            LivingLoan loan = _finance.LivingLoan;
            double rate = loan.IsOpen ? loan.Rate : HousingRules.RateFor(_finance.Housing.Credit.Grade);
            int months = loan.IsOpen ? Math.Max(1, loan.DueMonths) : LivingLoan.Months;
            long monthly = HomeLoan.MonthlyPayment(loan.Balance + amount, rate, months);
            return new LoanOffer { Amount = amount, Months = months, Rate = rate, Monthly = monthly };
        }
    }
}
