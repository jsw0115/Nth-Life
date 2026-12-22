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
    /// 칸 앞 판정과 대출 금액이에요 (구현계획_노후생활비 L7·L10, 구현계획_노후생활비후속 C2·C3). 앞으로의 월급날을 칸 날수로
    /// 세요: 칸은 122·62·122·59일이라 월급날이 4·2·4·2번이에요. 이 칸은 게임의 월급날 차례를 복사 장부로 흉내 내서
    /// 어림해요: 주택·전세 상환과 생활비 대출 납입은 넣고, 적금·신문은 낼 수 있을 때만 빼요. 이자·주가는 현금을 바꾸지 않고
    /// 청년월세·부모급여는 노후에 없어서 빼요. 어림이 낙관이어도 마이너스를 허용하고(L5) 다음 칸 앞에서 다시 봐요.
    /// </summary>
    public sealed partial class RetirementSession
    {
        // 카드 금액을 늘려 가는 횟수의 상한이에요 (C3). 남은 달이 칸 월급날 수보다 겨우 많으면 한 번에 조금씩만 줄어서예요.
        // shortcut: 상한에 닿으면 모자란 채로 카드를 줘서(받은 칸에 Miss 가능) 현실적인 값은 약 100번이면 맞고(가장 느려도 한 번에
        // 0.8배쯤 줄어요), 상한에 닿는 경우가 나오면 금액을 닫힌 식으로 풀어요.
        private const int MaxCoverSteps = 1000;

        // 그 나이의 월 연금이에요. 65세 전에는 0이에요.
        private int PensionAt(int age) =>
            age < RetirementRules.PensionAge ? 0 : (int)((long)_lastPay * RetirementRules.PensionPercent / 100);

        // 월급날 한 번의 연금 − 생활비예요. 실제 차감(PayPensionAndLiving)과 어림이 모두 이 식을 써요 (게시판 77).
        private long NetAt(int age, int level) => PensionAt(age) - LivingAt(level);

        /// <summary>돈이 모자랄 때 도와줄 어른 자녀예요. 없거나 이미 한 번 도와줬으면 null이에요 (게시판 77).</summary>
        public Child Helper => _finance.ChildHelped ? null
            : _finance.Family.Children.FirstOrDefault(c => c.AgeAt(_school.SlotsDone) >= RetirementRules.HelperAge);

        /// <summary>지금 단계로 살 때 돈이 떨어지는 나이예요.</summary>
        public int? RunOutAge(IReadOnlyList<RetireActivity> picks) => RunOutAge(picks, SpendingLevel);

        /// <summary>
        /// 그 단계로 살며 해마다 picks를 할 때 돈이 처음 모자라는(대출 카드가 뜨는) 나이예요. 100세까지 안 떨어지면 null이에요.
        /// 칸 앞 어림과 같은 지갑으로 세고 아무것도 바꾸지 않아요. 예금·주식은 현금이 아니라서 안 세요 (게시판 77).
        /// </summary>
        public int? RunOutAge(IReadOnlyList<RetireActivity> picks, int level)
        {
            var purse = new Purse(_finance, Borrowed(0), _school.Money);
            int year = _school.Age;
            foreach (var (_, age) in Paydays())
            {
                for (; year < age; year++)
                {
                    purse.PayYear(picks);
                }

                if (purse.Payday(NetAt(age, level)) < 0)
                {
                    return age;
                }
            }

            return null;
        }

        // 이 칸 월급날에 돈이 0 아래로 내려가면 대출을 내놓아요. 금액은 앞으로 60번 월급날의 (생활비 − 연금) 합에서 가진 돈을
        // 뺀 값(L7)과 이 칸의 부족분 중 큰 값에서 시작해요(Cover): 기존 대출 납입이나 주택 상환 때문에만 모자라도 카드가 떠요
        // (결정 535·547). 마감 달 월급날이 이 칸에 끼면 카드가 없고 아무것도 바꾸지 않아요: 빌려도 그 돈이 마감에 같이 갚혀
        // 마감 달을 못 넘겨요 (결정 543). 인생은 직장처럼 실제 그 월급날에 낼 수 있는지 봐서 끝나요 (PayLivingLoan). 마감 뒤에
        // 모자란 달은 다음 칸 앞에서 새 60달 대출로 다시 봐요 (L5).
        private LoanOffer Offer()
        {
            LivingLoan loan = _finance.LivingLoan;
            if (loan.IsOpen && loan.DueMonths <= SlotPaydays().Count())
            {
                return null;
            }

            long low = SlotLow(Borrowed(0), _school.Money);
            if (low >= 0)
            {
                return null;
            }

            long gap = Paydays().Take(LivingLoan.Months).Sum(p => -NetAt(p.age, SpendingLevel));
            return Cover(Math.Max(gap - _school.Money, -low));
        }

        // 그 금액을 빌린 복사 장부로 이 칸을 다시 어림해서 아직 0 아래면 모자란 만큼 더해요 (C3): 합치면 월 납입이 늘어서예요.
        // 남은 달이 칸 월급날 수보다 많아서(Offer의 조기 반환) 더할 때마다 모자람이 줄어요. 카드 조건은 빌린 장부에서 읽어서
        // BorrowLiving과 같아요.
        private LoanOffer Cover(long amount)
        {
            for (var step = 0; ; step++)
            {
                LivingLoan ledger = Borrowed(amount);
                var offer = new LoanOffer
                {
                    Amount = amount, Months = ledger.DueMonths, Rate = ledger.Rate, Monthly = ledger.Monthly,
                };
                long low = SlotLow(ledger, _school.Money + amount);
                if (low >= 0 || step >= MaxCoverSteps)
                {
                    return offer;
                }

                amount -= low;
            }
        }

        // 지금 생활비 대출 장부를 복사해 amount를 빌린 장부예요 (0이면 복사만). BorrowLiving처럼 지금 신용 등급이에요.
        private LivingLoan Borrowed(long amount)
        {
            LivingLoan loan = _finance.LivingLoan;
            LivingLoan copy = LivingLoan.Restore(loan.Balance, loan.Rate, loan.DueMonths, loan.Monthly, loan.Defaulted);
            if (amount > 0)
            {
                copy.Borrow(amount, _finance.Housing.Credit.Grade);
            }

            return copy;
        }

        // 이 칸의 월급날마다 그날 나이예요.
        private IEnumerable<int> SlotPaydays() => Paydays().TakeWhile(p => p.thisSlot).Select(p => p.age);

        // 이 칸 월급날마다 지갑을 흘려서 가장 낮았던 돈이에요 (C2). ledger는 내는 대로 바뀌어요. 마감 달은 이 칸에
        // 없어서(Offer의 조기 반환) 마감 달의 차례(결정 545)는 흉내 내지 않아요.
        private long SlotLow(LivingLoan ledger, long money)
        {
            var purse = new Purse(_finance, ledger, money);
            return SlotPaydays().Aggregate(
                money, (low, age) => Math.Min(low, purse.Payday(NetAt(age, SpendingLevel))));
        }

        // 복사 장부로 월급날을 흘려 보는 지갑이에요. 상환·납입은 모자라도 낸 것으로 쳐서 모자람이 0 아래로 보여요. 적금(만기
        // 전)·신문은 낼 수 있을 때만 빼서 다음 월급날의 여유만 줄이고, 못 낸 신문은 그 뒤로 꺼져요 (PaySaving·PayNewspaper).
        private sealed class Purse
        {
            private readonly HomeLoan _home;
            private readonly LivingLoan _ledger;
            private readonly int _saving;
            private int _savingLeft;
            private bool _paper;
            private long _money;

            public Purse(FinanceSession finance, LivingLoan ledger, long money)
            {
                _home = CopyHomeLoan(finance.Housing.Loan);
                _ledger = ledger;
                _saving = finance.Saving.Monthly;
                _savingLeft = finance.Saving.Joined ? FinanceRules.SavingMonths - finance.Saving.MonthsPaid : 0;
                _paper = finance.Newspaper;
                _money = money;
            }

            // 월급날 한 번: 연금 − 생활비 → 주택·전세 상환 → 생활비 대출 납입 → 적금 → 신문. 납입까지 마친 돈을 돌려줘요.
            public long Payday(long net)
            {
                _money += net - Repay(_home) - Repay(_ledger);
                long left = _money;
                bool save = _savingLeft > 0 && _money >= _saving;
                _money -= save ? _saving : 0;
                _savingLeft -= save ? 1 : 0;
                _paper &= _money >= FinanceRules.NewspaperFee;
                _money -= _paper ? FinanceRules.NewspaperFee : 0;
                return left;
            }

            // 해 끝: 고른 일 가운데 낼 수 있는 것만 내요 (Buy와 같아요).
            public void PayYear(IEnumerable<RetireActivity> picks)
            {
                foreach (int cost in picks.Select(CostOf))
                {
                    _money -= _money >= cost ? cost : 0;
                }
            }
        }

        // 주택·전세 대출 장부를 복사해요. 없으면 null이에요.
        private static HomeLoan CopyHomeLoan(HomeLoan loan) => loan == null
            ? null
            : HomeLoan.Restore(loan.Balance, loan.Rate, loan.MonthsLeft, loan.Monthly, loan.InterestOnly);

        // 이번 달 낼 돈을 내요(복사 장부라 돈은 보지 않아요). 낸 돈을 돌려줘요.
        private static long Repay(HomeLoan loan)
        {
            long due = loan?.Due ?? 0;
            loan?.Pay();
            return due;
        }

        private static long Repay(LivingLoan loan)
        {
            long due = loan.Due;
            loan.Pay();
            return due;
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
    }
}
