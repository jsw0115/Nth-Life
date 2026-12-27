using System;
using System.Collections.Generic;
using NthLife.DataModels;

namespace NthLife.Life
{
    /// <summary>주거 장부가 화면에 알릴 쪽지예요. LoanPaidOff는 묶음 B가 써요 (결정 458·463·464).</summary>
    public enum HousingNote
    {
        None,
        Nag,
        SubsidyEnded,
        CreditDown,
        CreditUp,
        LoanPaidOff,
    }

    /// <summary>월말에 주거가 깎는 체력·멘탈이에요 (0이면 안 깎아요).</summary>
    public readonly struct HousingMonth
    {
        public HousingMonth(int stamina, int mental)
        {
            Stamina = stamina;
            Mental = mental;
        }

        public int Stamina { get; }

        public int Mental { get; }
    }

    /// <summary>
    /// 주거 장부예요: 사는 곳 단계, 맡긴 보증금, 청년월세 남은 달, 본가 월말 효과, 신용 등급, 쪽지 대기열, 주택·전세 대출,
    /// 집값, 산 값이에요 (결정 127·435·455~464, 인생 초안 4-2·4-3). 월세·관리비는 표시만 하고 월급에서 따로 빼지 않아요
    /// (결정 435). 대출 상환은 월급날에 가진 돈에서 내요 (생활비 70% 밖, 결정 455).
    /// </summary>
    public sealed partial class HousingLedger
    {
        // 쪽지마다 쌓을 때의 신용 등급을 같이 들어요: 보여 줄 때는 등급이 더 바뀌었을 수 있어서예요 (최종 리뷰 M-4).
        private readonly Queue<(HousingNote note, int grade)> notes = new Queue<(HousingNote, int)>();

        // 산 가구예요. 이사하거나 집을 팔아도 가져가요 (결정 231, 가져가는 것은 제안).
        private readonly List<Furniture> _interior = new List<Furniture>();

        /// <summary>그 가구가 있는지 봐요.</summary>
        public bool Has(Furniture item) => _interior.Contains(item);

        /// <summary>가구가 [집 쉬기]에 더하는 회복량(%)이에요.</summary>
        public int FurniturePercent => _interior.Count * HousingRules.FurnitureRestPercent;

        // 돈은 돈 세션이 내고, 있는지도 거기서 봐요.
        internal void Place(Furniture item) => _interior.Add(item);

        /// <summary>지금 사는 곳이에요. 처음은 본가예요.</summary>
        public HomeStage Stage { get; private set; } = HomeStage.Parents;

        /// <summary>집주인에게 맡긴 보증금(원)이에요. 옮길 때 돌려받아요.</summary>
        public long Deposit { get; private set; }

        /// <summary>
        /// 배우자가 보탠 보증금(원)이에요. 이사해도 따라다니고 나에게는 돌려주지 않아요. <see cref="Deposit"/>은 늘 내 몫이에요
        /// (결정 470).
        /// </summary>
        public long SpouseDeposit { get; private set; }

        /// <summary>청년월세 지원을 받을 수 있는 남은 달이에요 (결정 463).</summary>
        public int SubsidyLeft { get; private set; } = HousingRules.SubsidyMonths;

        /// <summary>본가에서 맞은 월말 수예요. 3의 배수마다 잔소리가 떠요 (결정 464).</summary>
        public int ParentMonths { get; private set; }

        /// <summary>"이사 안 가니?" 물음을 이미 했는지예요.</summary>
        public bool MoveAsked { get; private set; }

        /// <summary>신용 등급이에요 (결정 458).</summary>
        public CreditGrade Credit { get; } = new CreditGrade();

        /// <summary>주택 대출(내 집) 또는 전세 대출(전세)이에요. 빚이 없으면 null이에요 (H14, 결정 462).</summary>
        public HomeLoan Loan { get; private set; }

        /// <summary>집값이에요. 집이 없어도 해마다 움직여요 (H13).</summary>
        public HouseMarket House { get; private set; } = new HouseMarket();

        /// <summary>내 집을 산 값(원)이에요. 집이 없으면 0이에요.</summary>
        public long BoughtPrice { get; private set; }

        /// <summary>대출 잔액(원)이에요. 빚이 없으면 0이에요.</summary>
        public long LoanBalance => Loan != null ? Loan.Balance : 0;

        /// <summary>내 집의 값(원)이에요. 내 집이 아니면 0이에요 (순자산용).</summary>
        public long HouseValue => Stage == HomeStage.Owned ? House.Price : 0;

        /// <summary>
        /// 그 단계로 옮길 수 있는지예요. 같은 단계, 내 집(사야만 해요), 내 집에서 나가기(팔아야 해요)는 안 되고,
        /// 가진 돈에 돌려받을 보증금을 더하고 전세 대출을 갚은 뒤 새 보증금이 되어야 해요. 전세로 가면 모자란 만큼을
        /// 새 보증금의 70%까지 빌려요 (결정 462).
        /// </summary>
        public bool CanMoveTo(HomeStage to, long money)
        {
            if (to == Stage || to == HomeStage.Owned || Stage == HomeStage.Owned)
            {
                return false;
            }

            long shortage = Shortage(to, money);
            return shortage <= 0
                || (to == HomeStage.Jeonse && shortage <= MyNeed(to) * HousingRules.JeonseLoanPercent / 100);
        }

        /// <summary>그 단계로 옮길 때 보증금에서 모자라는 돈(원)이에요. 모자라지 않으면 0 이하예요.</summary>
        public long Shortage(HomeStage to, long money) => MyNeed(to) - (money + Deposit - LoanBalance);

        /// <summary>그 단계 보증금 가운데 내가 낼 몫(원)이에요. 배우자가 보탠 돈만큼 줄어요 (결정 470).</summary>
        public long MyNeed(HomeStage to)
        {
            return Math.Max(0, HousingRules.Deposit[(int)to] - SpouseDeposit);
        }

        /// <summary>신혼 이사를 할 수 있는지예요. 본가·원룸·오피스텔에서만 한 칸 위로 가요 (결정 470).</summary>
        public bool CanHoneymoon => Stage != HomeStage.Jeonse && Stage != HomeStage.Owned;

        /// <summary>
        /// 신혼 이사예요: 한 칸 위로 옮기고 모자란 보증금은 배우자가 보태요. 내 보증금과 돈은 그대로예요 (결정 470).
        /// 못 하면 InvalidOperationException이에요.
        /// </summary>
        public void HoneymoonMove()
        {
            if (!CanHoneymoon)
            {
                throw new InvalidOperationException($"{Stage}에서는 신혼 이사를 못 해요.");
            }

            HomeStage to = Stage + 1;
            SpouseDeposit = Math.Max(SpouseDeposit, HousingRules.Deposit[(int)to] - Deposit);
            Stage = to;
        }

        /// <summary>
        /// 옮겨요. 돌려받은 보증금으로 전세 대출을 갚고 새 보증금을 낸 뒤 가진 돈에 더할 돈(원, 모자라 빌린 만큼은 더해져요)을
        /// 돌려줘요. 못 옮기면 상태를 그대로 두고 InvalidOperationException이에요.
        /// </summary>
        public long MoveTo(HomeStage to, long money)
        {
            if (!CanMoveTo(to, money))
            {
                throw new InvalidOperationException($"{Stage}에서 {to}로 옮길 수 없어요.");
            }

            long newDeposit = MyNeed(to);
            long afterRepay = money + Deposit - LoanBalance;
            long borrow = Math.Max(0, newDeposit - afterRepay);
            long change = Deposit - LoanBalance - newDeposit + borrow;
            Loan = borrow > 0 ? HomeLoan.Jeonse(borrow, Credit.Grade) : null;
            Stage = to;
            Deposit = newDeposit;
            return change;
        }

        /// <summary>
        /// 집을 사요: 맡긴 보증금을 돌려받고 전세 대출을 갚은 뒤 계약금(집값 − 대출)을 내고 주택 대출(loan)을 받아요. 가진 돈에
        /// 더할 돈(원, 보통 음수)을 돌려줘요. 살 수 있는지는 부르는 쪽이 봐요. rateCut은 등급 금리에서 뺄 값이에요(신생아 특례).
        /// </summary>
        public long BuyHome(long price, long loan, double rateCut = 0)
        {
            long change = Deposit - LoanBalance - (price - loan);
            Loan = HomeLoan.Mortgage(loan, Credit.Grade, rateCut);
            BoughtPrice = price;
            Stage = HomeStage.Owned;
            Deposit = 0;
            return change;
        }

        /// <summary>집을 팔아요: 대출과 산 값을 지우고 원룸으로 옮겨요. 돈은 부르는 쪽이 셈해요 (H15).</summary>
        public void SellHome()
        {
            Loan = null;
            BoughtPrice = 0;
            Stage = HomeStage.OneRoom;
        }

        /// <summary>
        /// 월급날 대출 상환이에요. 이번 달 낼 돈(<c>Due</c>)이 가진 돈(money) 이하면 내고 등급 연속을 쌓고, 모자라면 못 낸 달로
        /// 쳐서 이자만 빚에 더하고 등급을 내려요 (돈은 그대로). 다 갚으면 빚을 지우고 쪽지를 쌓아요. 낸 돈(원)을 돌려줘요
        /// (H5·H14, 결정 458·462).
        /// </summary>
        public long RepayMonth(long money)
        {
            if (Loan == null)
            {
                return 0;
            }

            long due = Loan.Due;
            bool paid = due <= money;
            NoteCredit(Advance(paid));
            if (Loan.Balance == 0)
            {
                Loan = null;
                Note(HousingNote.LoanPaidOff);
            }

            return paid ? due : 0;
        }

        // 이번 달을 낸 달 또는 못 낸 달로 치고 신용이 바뀐 일을 돌려줘요.
        private CreditChange Advance(bool paid)
        {
            if (paid)
            {
                Loan.Pay();
                return Credit.PaidOnTime();
            }

            Loan.Miss();
            return Credit.Missed();
        }

        /// <summary>신용 등급이 바뀐 일을 쪽지로 쌓아요 (안 바뀌었으면 쌓지 않아요).</summary>
        public void NoteCredit(CreditChange change)
        {
            switch (change)
            {
                case CreditChange.Down: Note(HousingNote.CreditDown); break;
                case CreditChange.Up: Note(HousingNote.CreditUp); break;
            }
        }

        /// <summary>화면에 알릴 쪽지가 쌓여 있는지예요.</summary>
        public bool HasNotes => notes.Count > 0;

        /// <summary>이사 물음을 했다고 적어요.</summary>
        public void AskMove()
        {
            MoveAsked = true;
        }

        /// <summary>
        /// 월급날 청년월세 지원금(원)이에요. 원룸·오피스텔에 19~34세이고 남은 달이 있으면 한 달치를 주고
        /// 남은 달을 줄여요. 0이 되는 날 SubsidyEnded 쪽지를 쌓아요 (결정 127·463).
        /// </summary>
        public int Subsidy(int age)
        {
            bool rented = Stage == HomeStage.OneRoom || Stage == HomeStage.Officetel;
            bool inAge = age >= HousingRules.SubsidyMinAge && age <= HousingRules.SubsidyMaxAge;
            if (!rented || !inAge || SubsidyLeft <= 0)
            {
                return 0;
            }

            SubsidyLeft--;
            if (SubsidyLeft == 0)
            {
                Note(HousingNote.SubsidyEnded);
            }

            return HousingRules.SubsidyMonthly;
        }

        /// <summary>
        /// 월말 효과예요. 본가면 체력이 줄고, 본가 월말 3번마다 멘탈이 줄며 Nag 쪽지가 쌓여요 (결정 464).
        /// </summary>
        public HousingMonth MonthEnd()
        {
            if (Stage != HomeStage.Parents)
            {
                return new HousingMonth(0, 0);
            }

            ParentMonths++;
            bool nag = ParentMonths % HousingRules.NagEveryMonths == 0;
            if (nag)
            {
                Note(HousingNote.Nag);
            }

            return new HousingMonth(HousingRules.ParentsStaminaPerMonth, nag ? HousingRules.NagMental : 0);
        }

        /// <summary>쪽지를 대기열 뒤에 쌓아요. None은 쌓지 않아요.</summary>
        public void Note(HousingNote note)
        {
            if (note != HousingNote.None)
            {
                notes.Enqueue((note, Credit.Grade));
            }
        }

        /// <summary>다음에 꺼낼 쪽지를 꺼내지 않고 봐요. 없으면 None이에요.</summary>
        public HousingNote PeekNote()
        {
            return notes.Count > 0 ? notes.Peek().note : HousingNote.None;
        }

        /// <summary>다음에 꺼낼 쪽지를 쌓을 때의 신용 등급이에요. 쪽지가 없으면 지금 등급이에요 (최종 리뷰 M-4).</summary>
        public int PeekGrade()
        {
            return notes.Count > 0 ? notes.Peek().grade : Credit.Grade;
        }

        /// <summary>쌓인 쪽지를 먼저 쌓은 차례로 하나 꺼내요. 없으면 None이에요.</summary>
        public HousingNote TakeNote()
        {
            return notes.Count > 0 ? notes.Dequeue().note : HousingNote.None;
        }
    }
}
