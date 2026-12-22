using System;
using NthLife.Gauges;

namespace NthLife.Life
{
    /// <summary>
    /// 하루가 지날 때 돈이 하는 일이에요. 월급날에는 적금 납입과 신문값, 월말에는 예금 이자 쌓기·그래프 한 칸·
    /// 복권 추첨이에요. 연말에는 이자 지급 → 주식 확정 → 다음 해 계획 순서예요 (결정 140·141·143·371).
    /// </summary>
    public sealed partial class FinanceSession
    {
        /// <summary>
        /// 방금 지난 PassDay가 넣어 준 청년월세 지원금이에요 (없었으면 0). 월급날 돈 칩 글자에 함께 보여 주려고 남겨요
        /// (결정 463, 최종 리뷰 M-2). 저장하지 않아요: 다음 PassDay가 새로 정해요.
        /// </summary>
        public int PaydaySubsidy { get; private set; }

        /// <summary>
        /// 방금 지난 PassDay가 넣어 준 부모급여 합계예요 (없었으면 0). 자녀마다 그날 칸의 나이로 0세 100만, 1세 50만이고
        /// 생활비를 떼지 않아요 (결정 437·480, 2026년 기준). 저장하지 않아요 (꺼 둔 동안 요약 줄용).
        /// </summary>
        public int PaydayParentBenefit { get; private set; }

        /// <summary>방금 지난 PassDay가 낸 대출 상환액이에요 (못 갚았거나 대출이 없으면 0). 저장하지 않아요 (꺼 둔 동안 요약 줄용).</summary>
        public long PaydayRepaid { get; private set; }

        /// <summary>
        /// 방금 지난 PassDay(또는 취준 해 월급날)가 낸 생활비 대출 납입액이에요 (못 냈거나 대출이 없으면 0). 월급 글자와
        /// 꺼 둔 동안 요약 줄에 보여 줘요 (결정 544). 저장하지 않아요.
        /// </summary>
        public long PaydayLivingRepaid { get; private set; }

        /// <summary>
        /// 하루를 보내요. 월급날이면 대출 상환 → 생활비 대출 → 청년월세 지원 → 부모급여 → 적금 납입 → 신문값을 내고, 월말이면 본가 체력·멘탈 → 예금 이자 쌓기 →
        /// 그래프 한 칸 → 복권 추첨 순서예요. 생활비 대출 마감 달에만 생활비 대출이 대출 상환보다 먼저예요 (결정 545). 복권을 추첨했으면 그 결과를, 아니면 null을 돌려줘요.
        /// 노후(retired)에는 본가 월말 효과가 없고 본가 월 수도 늘지 않아요 (결정 502).
        /// </summary>
        public LotteryResult PassDay(int slotInYear, int dayInSlot, bool payday, bool retired = false)
        {
            PaydaySubsidy = 0;
            PaydayRepaid = 0;
            PaydayLivingRepaid = 0;
            PaydayParentBenefit = 0;
            if (payday)
            {
                Payday();
            }

            if (!GameCalendar.IsMonthEnd(slotInYear, dayInSlot))
            {
                return null;
            }

            if (!retired)
            {
                HousingMonthEnd();
            }

            return CloseMonth();
        }

        /// <summary>
        /// 직장 월급날(월급을 더한 뒤)에 주택·전세 상환과 생활비 대출 납입을 다 내기에 모자란 돈이에요. 0이면 낼 수 있어요.
        /// 0보다 크면 부르는 쪽이 PassDay 앞에서 날을 멈추고 대출 카드를 띄워요 (결정 536, L13). 적금은 넣지 않아요(결정 539).
        /// 끝난 판과 생활비 대출 마감 달은 0이에요: 마지막 납입(남은 빚 전부)을 빌려 갚으면 새 60달로 마감을 피해서예요 (L8·L9).
        /// </summary>
        public long PaydayShort
        {
            get
            {
                if (_school.IsEarlyEnded || (LivingLoan.IsOpen && LivingLoan.DueMonths <= 1))
                {
                    return 0;
                }

                long due = (Housing.Loan?.Due ?? 0) + LivingLoan.Due;
                return due == 0 ? 0 : Math.Max(0, due - _school.Money); // 낼 게 없으면 돈이 마이너스여도 카드는 없어요
            }
        }

        /// <summary>
        /// 월급날 대출 카드의 조건이에요(PaydayShort가 0보다 클 때만). 장부를 복사해 PassPaydayWithLoan과 같은 차례(이번 달 납입 →
        /// 합치기)로 계산해서 받은 뒤 장부와 같아요.
        /// </summary>
        public LoanOffer PaydayOffer()
        {
            long amount = PaydayShort;
            LivingLoan copy = LivingLoan.Restore(LivingLoan.Balance, LivingLoan.Rate, LivingLoan.DueMonths,
                LivingLoan.Monthly, LivingLoan.Defaulted);
            copy.Pay();
            copy.Borrow(amount, Housing.Credit.Grade);
            return new LoanOffer { Amount = amount, Months = copy.DueMonths, Rate = copy.Rate, Monthly = copy.Monthly };
        }

        /// <summary>
        /// [대출 받기]: 모자란 만큼 받아 멈췄던 월급날을 보내요. 받은 돈으로 이 달 상환·납입을 다 내고(못 낸 달 없음), 장부에는 납입
        /// 뒤에 합쳐요: 먼저 합치면 늘어난 월 납입을 이 달 또 못 내요. 새 돈의 첫 납입은 다음 월급날이고 마감은 그대로예요 (L7·L8).
        /// 금리 등급은 상환 전 것이라 카드(PaydayOffer)와 같아요.
        /// </summary>
        public void PassPaydayWithLoan(int slotInYear, int dayInSlot)
        {
            long amount = PaydayShort;
            int grade = Housing.Credit.Grade;
            _school.AddMoney(amount);
            PassDay(slotInYear, dayInSlot, true);
            if (amount > 0)
            {
                LivingLoan.Borrow(amount, grade);
            }
        }

        /// <summary>
        /// 사직한 취준 해의 월급날(25일)이에요: 생활비 대출 납입만 내요. 주택·전세 상환, 청년월세, 부모급여, 적금, 신문은 전처럼
        /// 멈춰요. 모자라면 카드 없이 이자만 붙고 남은 달이 줄며, 마감을 넘기면 빚으로 끝나요 (결정 548). 요약 줄용 값은 0으로 비워요.
        /// </summary>
        public void PassLivingLoanPayday()
        {
            PaydaySubsidy = 0;
            PaydayRepaid = 0;
            PaydayLivingRepaid = 0;
            PaydayParentBenefit = 0;
            PayLivingLoan();
        }

        // 월급날 차례: 주택·전세 대출 상환 → 생활비 대출 납입 → 청년월세 → 부모급여 → 적금 → 신문 (결정 480·534, R10).
        // 생활비 대출 마감 달에는 앞의 둘이 바뀌어요 (결정 545).
        private void Payday()
        {
            PayLoans();
            PaydaySubsidy = Housing.Subsidy(_school.Age);
            _school.AddMoney(PaydaySubsidy);
            PaydayParentBenefit = ParentBenefit();
            _school.AddMoney(PaydayParentBenefit);
            PaySaving();
            PayNewspaper();
        }

        // 마감 달에 주택 상환이 먼저면 마지막 납입이 모자라 인생이 끝날 수 있어요. 납입이 DueMonths를 바꾸니 먼저 판정해요.
        private void PayLoans()
        {
            bool lastMonth = LivingLoan.IsOpen && LivingLoan.DueMonths <= 1;
            if (lastMonth)
            {
                PayLivingLoan();
            }

            PaydayRepaid = Housing.RepayMonth(_school.Money); // 갚을 돈을 먼저 (H5)
            _school.AddMoney(-PaydayRepaid);
            if (!lastMonth)
            {
                PayLivingLoan();
            }
        }

        // 생활비 대출 월 납입이에요. 모자라면 이자만 빚에 붙어요. 이 납입으로 마감을 넘기면(Defaulted가 막 서면) 그 자리에서
        // 인생이 끝나요 (결정 534, L9). Pay가 Due를 다시 계산하므로 낼 돈을 먼저 잡아요.
        private void PayLivingLoan()
        {
            long due = LivingLoan.Due;
            bool defaulted = LivingLoan.Defaulted;
            if (due > 0 && _school.Money >= due)
            {
                _school.AddMoney(-due);
                PaydayLivingRepaid = due;
                LivingLoan.Pay();
            }
            else
            {
                LivingLoan.Miss();
            }

            if (!defaulted && LivingLoan.Defaulted)
            {
                _school.EndByDebt();
            }
        }

        // 자녀마다 그날 칸(SlotsDone)의 나이로 정한 부모급여의 합이에요.
        private int ParentBenefit()
        {
            int sum = 0;
            foreach (Child child in Family.Children)
            {
                sum += child.Benefit(_school.SlotsDone);
            }

            return sum;
        }

        // 월말 본가 효과: 체력·멘탈을 깎아요 (결정 464). 값은 이미 음수예요.
        private void HousingMonthEnd()
        {
            HousingMonth month = Housing.MonthEnd();
            if (month.Stamina != 0)
            {
                _school.AddGauge(GaugeType.Stamina, month.Stamina);
            }

            if (month.Mental != 0)
            {
                _school.AddGauge(GaugeType.Mental, month.Mental);
            }
        }

        /// <summary>올해를 마칠 때 모습을 미리 봐요. 아무것도 바꾸지 않아요.</summary>
        public FinanceYearEnd Preview(string companyName, int performance)
        {
            int employer = Market.EmployerIndex(companyName);
            double change = Market.PreviewYear(employer, performance);
            long before = 0;
            for (int i = 0; i < Market.Stocks.Count; i++)
            {
                before += Market.Shares(i) * Market.StartPrice(i);
            }

            long value = (long)Math.Round(before * (1 + change), MidpointRounding.AwayFromZero);
            return YearEnd(Deposit.Accrued, Deposit.Balance + Deposit.Accrued, change, value);
        }

        /// <summary>
        /// 연말 결산이에요. 예금 이자를 잔액에 더하고, 주식 가격을 확정하고, 다음 해를 계획해요
        /// (무작위 21번), 마지막으로 집값을 한 번 움직여요 (22번째, H13). 정산 카드에 보여 줄 값을 돌려줘요.
        /// </summary>
        public FinanceYearEnd Settle(string companyName, int performance)
        {
            int employer = Market.EmployerIndex(companyName);
            long interest = Deposit.PayInterest();
            double change = Market.SettleYear(employer, performance);
            var end = YearEnd(interest, Deposit.Balance, change, Market.Value);
            Market.PlanYear(_random);
            Housing.House.Roll(_random);
            NewspaperPaid = false;
            return end;
        }

        private FinanceYearEnd YearEnd(long interest, long balance, double change, long value)
        {
            return new FinanceYearEnd
            {
                Interest = interest,
                DepositBalance = balance,
                HasStocks = HasStocks(),
                StockChange = change,
                StockValue = value,
                SavingJoined = Saving.Joined,
                SavingMonths = Saving.MonthsPaid,
                SavingPaid = Saving.Paid,
            };
        }

        /// <summary>주식을 한 주라도 갖고 있는지.</summary>
        public bool HasStocks()
        {
            for (int i = 0; i < Market.Stocks.Count; i++)
            {
                if (Market.Shares(i) > 0)
                {
                    return true;
                }
            }

            return false;
        }

        // 월급날 적금 납입. 돈이 모자라면 이번 달은 건너뛰어요. 만기(36번째)면 바로 받아요.
        private void PaySaving()
        {
            if (!Saving.Joined || _school.Money < Saving.Monthly)
            {
                return;
            }

            _school.AddMoney(-Saving.Monthly);
            if (!Saving.Pay())
            {
                return;
            }

            LastPayout = Saving.Payout();
            _school.AddMoney(LastPayout);
            _news.Enqueue(FinanceNews.SavingMatured);
        }

        // 월급날 신문값. 돈이 모자라면 신문을 끊어요. 낸 해에는 그해 힌트를 볼 수 있어요 (결정 424).
        private void PayNewspaper()
        {
            if (!Newspaper)
            {
                return;
            }

            if (_school.Money < FinanceRules.NewspaperFee)
            {
                Newspaper = false;
                return;
            }

            _school.AddMoney(-FinanceRules.NewspaperFee);
            NewspaperPaid = true;
        }

        private LotteryResult CloseMonth()
        {
            Deposit.CloseMonth();
            Market.CloseMonth(_random);
            if (Market.CrashYear && Market.Month == 1)
            {
                _news.Enqueue(FinanceNews.Crash);
            }

            return DrawLottery();
        }

        private LotteryResult DrawLottery()
        {
            LotteryResult result = Lottery.Draw(_random);
            if (result == null)
            {
                return null;
            }

            _school.AddMoney(result.Prize);
            if (result.BestRank == 1)
            {
                _news.Enqueue(FinanceNews.LotteryFirst);
            }
            else if (result.BestRank == 2)
            {
                _news.Enqueue(FinanceNews.LotterySecond);
            }

            return result;
        }
    }
}
