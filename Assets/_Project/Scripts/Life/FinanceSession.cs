using System;
using System.Collections.Generic;
using NthLife.Core;

namespace NthLife.Life
{
    /// <summary>[돈] 메뉴가 띄우는 소식이에요. 한 번에 하나씩 꺼내요.</summary>
    public enum FinanceNews
    {
        /// <summary>소식이 없어요.</summary>
        None,

        /// <summary>주가 폭락 (결정 143).</summary>
        Crash,

        /// <summary>청년미래적금 만기 (결정 141·354).</summary>
        SavingMatured,

        /// <summary>복권 1등 (결정 140).</summary>
        LotteryFirst,

        /// <summary>복권 2등 (결정 140).</summary>
        LotterySecond,
    }

    /// <summary>
    /// 연말 정산 카드에 보여 줄 돈 이야기예요. 예금 이자, 주식 변동, 적금 진행이에요 (결정 141·143·371).
    /// </summary>
    public sealed class FinanceYearEnd
    {
        /// <summary>올해 쌓인 예금 이자(원).</summary>
        public long Interest { get; set; }

        /// <summary>이자를 더한 뒤 예금 잔액(원).</summary>
        public long DepositBalance { get; set; }

        /// <summary>주식을 갖고 있는지.</summary>
        public bool HasStocks { get; set; }

        /// <summary>가진 주식의 올해 변동률 (0.05는 +5%).</summary>
        public double StockChange { get; set; }

        /// <summary>결산 뒤 가진 주식의 값(원).</summary>
        public long StockValue { get; set; }

        /// <summary>청년미래적금에 들어 있는지.</summary>
        public bool SavingJoined { get; set; }

        /// <summary>적금을 넣은 달 수.</summary>
        public int SavingMonths { get; set; }

        /// <summary>적금으로 지금까지 넣은 돈(원).</summary>
        public long SavingPaid { get; set; }
    }

    /// <summary>
    /// 돈을 옮기는 세션이에요: 예금·청년미래적금·주식·복권·신문 (결정 140·141·143·354). 돈은 모두
    /// SchoolLifeSession.AddMoney로만 움직여요. 안 되는 일(돈 모자람, 한도 참)은 false나 0을 돌려주고
    /// 아무것도 바꾸지 않아요. 월급날·월말·연말 일은 FinanceSession.Month.cs에 있어요. 값은 초안이에요.
    /// </summary>
    public sealed partial class FinanceSession
    {
        private readonly SchoolLifeSession _school;
        private readonly IRandom _random;
        private readonly Queue<FinanceNews> _news = new Queue<FinanceNews>();

        /// <summary>세션을 만들고 첫 해를 계획해요 (무작위 21번, M19).</summary>
        public FinanceSession(SchoolLifeSession school, IRandom random) : this(school, random, true)
        {
        }

        // plan이 false면 첫 해를 계획하지 않아요 (저장한 판을 되살릴 때, 무작위를 뽑지 않아요).
        private FinanceSession(SchoolLifeSession school, IRandom random, bool plan)
        {
            _school = school ?? throw new ArgumentNullException(nameof(school));
            _random = random ?? throw new ArgumentNullException(nameof(random));
            Deposit = new SavingsAccount();
            Saving = new YouthSaving();
            Market = new StockMarket();
            Lottery = new LotteryBox();
            Housing = new HousingLedger();
            LivingLoan = new LivingLoan();
            Family = new FamilyLedger();
            if (plan)
            {
                Market.PlanYear(_random);
            }
        }

        /// <summary>예금 통장.</summary>
        public SavingsAccount Deposit { get; }

        /// <summary>청년미래적금.</summary>
        public YouthSaving Saving { get; }

        /// <summary>주식 시장.</summary>
        public StockMarket Market { get; }

        /// <summary>행운 복권.</summary>
        public LotteryBox Lottery { get; }

        /// <summary>주거 장부: 사는 곳, 보증금, 청년월세, 신용 등급 (결정 127·435·455~464).</summary>
        public HousingLedger Housing { get; }

        /// <summary>생활비 대출 장부: 노후·월급날에 모자란 돈을 빌려요 (결정 534). 장부를 통째로 바꾸는 건 되살릴 때예요 (Restore).</summary>
        public LivingLoan LivingLoan { get; private set; }

        /// <summary>가족 장부: 연애·청혼·결혼·비혼 (결정 436·446·469·471).</summary>
        public FamilyLedger Family { get; }

        /// <summary>신문을 보고 있는지 (월급날 30,000원).</summary>
        public bool Newspaper { get; private set; }

        /// <summary>
        /// 올해 신문값을 월급날에 한 번이라도 냈는지. 낸 뒤부터 그해 힌트를 보여 줘요. 해가 바뀌면(Settle) 다시 false예요
        /// (결정 424).
        /// </summary>
        public bool NewspaperPaid { get; private set; }

        /// <summary>가장 최근 적금 만기로 받은 금액(원).</summary>
        public long LastPayout { get; private set; }

        /// <summary>예금에 넣어요. 가진 돈보다 많거나 0원 이하면 false예요.</summary>
        public bool PutDeposit(long amount)
        {
            if (amount <= 0 || amount > _school.Money)
            {
                return false;
            }

            _school.AddMoney(-amount);
            Deposit.Put(amount);
            return true;
        }

        /// <summary>생활비 대출을 받아요: 장부에 빚을 더하고 같은 돈을 가진 돈에 넣어요. 금리는 지금 신용 등급이에요 (결정 534).</summary>
        public void BorrowLiving(long amount)
        {
            LivingLoan.Borrow(amount, Housing.Credit.Grade);
            _school.AddMoney(amount);
        }

        /// <summary>생활비 대출을 먼저 갚아요. 가진 돈과 빚 중 작은 만큼만 갚고, 실제로 갚은 돈을 돌려줘요.</summary>
        public long PayOffLivingLoan(long amount)
        {
            long paid = LivingLoan.PayOff(Math.Min(amount, _school.Money));
            _school.AddMoney(-paid);
            return paid;
        }

        /// <summary>예금에서 빼요. 잔액보다 많거나 0원 이하면 false예요.</summary>
        public bool TakeDeposit(long amount)
        {
            if (amount <= 0 || amount > Deposit.Balance)
            {
                return false;
            }

            Deposit.Take(amount);
            _school.AddMoney(amount);
            return true;
        }

        /// <summary>청년미래적금에 들어요. 나이·이전 가입·금액 단위가 안 맞으면 false예요.</summary>
        public bool JoinSaving(int monthly)
        {
            bool valid = monthly > 0 && monthly <= FinanceRules.SavingMax && monthly % FinanceRules.SavingStep == 0;
            if (!valid || Saving.Joined || !YouthSaving.CanJoin(_school.Age, Saving.Used))
            {
                return false;
            }

            Saving.Join(_school.Age, monthly);
            return true;
        }

        /// <summary>적금을 해지해요. 넣은 돈만 돌려받고 기여금은 없어요. 받은 돈을 돌려줘요 (안 들었으면 0).</summary>
        public long CancelSaving()
        {
            if (!Saving.Joined)
            {
                return 0;
            }

            long back = Saving.Cancel();
            _school.AddMoney(back);
            return back;
        }

        /// <summary>돈(budget)과 가진 돈 가운데 작은 만큼으로 주식을 사요. 쓴 돈을 돌려줘요 (못 사면 0).</summary>
        public long BuyStock(int i, long budget)
        {
            if (!ValidStock(i))
            {
                return 0;
            }

            long spent = Market.Buy(i, Math.Min(budget, _school.Money));
            _school.AddMoney(-spent);
            return spent;
        }

        /// <summary>shares주를 팔아요. 받은 돈을 돌려줘요 (못 팔면 0).</summary>
        public long SellStock(int i, int shares)
        {
            if (!ValidStock(i))
            {
                return 0;
            }

            long received = Market.Sell(i, shares);
            _school.AddMoney(received);
            return received;
        }

        /// <summary>가진 주식을 모두 팔아요. 받은 돈을 돌려줘요.</summary>
        public long SellAllStocks()
        {
            long received = Market.SellAll();
            _school.AddMoney(received);
            return received;
        }

        /// <summary>깨서 쓸 수 있는 돈이에요: 예금 잔액과 주식의 지금 값이에요. 적금은 안 깨요 (결정 702).</summary>
        public long Reserve => Deposit.Balance + Market.Value;

        /// <summary>
        /// 예금, 그다음 주식 순으로 깨서 need만큼 가진 돈을 마련하고, 마련한 돈을 돌려줘요 (결정 702). 주식은 한 주 단위라
        /// 조금 더 받을 수 있고, 다 깨도 모자라면 있는 만큼만이에요.
        /// </summary>
        public long Raise(long need)
        {
            long raised = Math.Max(0, Math.Min(need, Deposit.Balance));
            TakeDeposit(raised);
            for (int i = 0; i < FinanceRules.StockCount && raised < need; i++)
            {
                long price = Market.Price(i);
                long shares = Math.Min((need - raised + price - 1) / price, Market.Shares(i));
                raised += SellStock(i, (int)shares);
            }

            return raised;
        }

        /// <summary>복권을 한 장 사요. 나이·한도·돈이 안 되면 false예요 (결정 140·153).</summary>
        public bool BuyTicket()
        {
            if (!Lottery.CanBuy(_school.Age, _school.Money))
            {
                return false;
            }

            Lottery.Buy();
            _school.AddMoney(-FinanceRules.TicketPrice);
            return true;
        }

        /// <summary>신문을 켜거나 꺼요 (월급날 30,000원).</summary>
        public void SetNewspaper(bool on) => Newspaper = on;

        /// <summary>쌓인 소식을 하나 꺼내요. 꺼내면 빠지고, 없으면 None이에요.</summary>
        public FinanceNews TakeNews() => _news.Count > 0 ? _news.Dequeue() : FinanceNews.None;

        /// <summary>
        /// 순자산: 가진 돈 + 예금 + 적금 넣은 돈 + 주식 값 + 맡긴 보증금 + 내 집값 - 주택·전세 대출 - 생활비 대출 - 학자금 잔액
        /// (인생 초안 4-2, 결정 462).
        /// </summary>
        public long NetWorth(long loanBalance)
        {
            long assets = _school.Money + Deposit.Balance + Saving.Paid + Market.Value + Housing.Deposit;
            return assets + Housing.HouseValue - Housing.LoanBalance - LivingLoan.Balance - loanBalance;
        }

        /// <summary>
        /// 그 단계로 이사해요. 가진 돈과 돌려받을 보증금(전세 대출을 갚은 뒤)으로 새 보증금을 못 내면 false이고 아무것도 안
        /// 바꿔요. 전세로 가면 모자란 만큼 보증금 70%까지 빌려요. 옮기면 돈과 보증금을 맞바꾸고 [집 쉬기] 회복 배율을 그 단계
        /// 값으로 바꿔요 (결정 456·457·462).
        /// </summary>
        public bool MoveHome(HomeStage to)
        {
            if (!Housing.CanMoveTo(to, _school.Money))
            {
                return false;
            }

            _school.AddMoney(Housing.MoveTo(to, _school.Money));
            ApplyRestBonus();
            return true;
        }

        /// <summary>주거 쪽지를 하나 꺼내요. 꺼내면 빠지고, 없으면 None이에요.</summary>
        public HousingNote TakeHousingNote() => Housing.TakeNote();

        /// <summary>
        /// 연말 결산 뒤 학자금이 신용에 미치는 일이에요: 덜 갚았으면 한 칸 내리고, 다 갚았으면(이번에 갚은 돈이 있을 때) 한 칸
        /// 올려요. 바뀌면 쪽지를 쌓아요 (결정 458).
        /// </summary>
        public void StudentLoanSettled(YearEndReport report)
        {
            if (report == null)
            {
                throw new ArgumentNullException(nameof(report));
            }

            CreditChange change = CreditChange.None;
            if (report.RepayShort)
            {
                change = Housing.Credit.StudentLoanShort();
            }
            else if (report.LoanLeft == 0 && report.Repaid > 0)
            {
                change = Housing.Credit.StudentLoanCleared();
            }

            Housing.NoteCredit(change);
        }

        /// <summary>파이어족 목표(5억)까지 얼마나 왔는지 (0~1, 결정 354).</summary>
        public double FireProgress(long loanBalance)
        {
            double progress = (double)NetWorth(loanBalance) / FinanceRules.FireGoal;
            return Math.Max(0.0, Math.Min(1.0, progress));
        }

        private static bool ValidStock(int i) => i >= 0 && i < FinanceRules.StockCount;
    }
}
