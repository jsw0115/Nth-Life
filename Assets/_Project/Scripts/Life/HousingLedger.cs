using System;
using System.Collections.Generic;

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
    /// 주거 장부예요: 사는 곳 단계, 맡긴 보증금, 청년월세 남은 달, 본가 월말 효과, 신용 등급, 쪽지 대기열이에요
    /// (결정 127·435·455~464, 인생 초안 4-3). 집값은 표시만 하고 월급에서 따로 빼지 않아요 (결정 435).
    /// </summary>
    public sealed class HousingLedger
    {
        private readonly Queue<HousingNote> notes = new Queue<HousingNote>();

        /// <summary>지금 사는 곳이에요. 처음은 본가예요.</summary>
        public HomeStage Stage { get; private set; } = HomeStage.Parents;

        /// <summary>집주인에게 맡긴 보증금(원)이에요. 옮길 때 돌려받아요.</summary>
        public long Deposit { get; private set; }

        /// <summary>청년월세 지원을 받을 수 있는 남은 달이에요 (결정 463).</summary>
        public int SubsidyLeft { get; private set; } = HousingRules.SubsidyMonths;

        /// <summary>본가에서 맞은 월말 수예요. 3의 배수마다 잔소리가 떠요 (결정 464).</summary>
        public int ParentMonths { get; private set; }

        /// <summary>"이사 안 가니?" 물음을 이미 했는지예요.</summary>
        public bool MoveAsked { get; private set; }

        /// <summary>신용 등급이에요 (결정 458).</summary>
        public CreditGrade Credit { get; } = new CreditGrade();

        /// <summary>
        /// 그 단계로 옮길 수 있는지예요. 같은 단계와 내 집(사야만 해요)은 안 되고,
        /// 가진 돈에 돌려받을 보증금을 더해 새 보증금이 되어야 해요.
        /// </summary>
        public bool CanMoveTo(HomeStage to, long money)
        {
            if (to == Stage || to == HomeStage.Owned)
            {
                return false;
            }

            return money + Deposit >= HousingRules.Deposit[(int)to];
        }

        /// <summary>
        /// 옮겨요. 돌려받은 보증금에서 새 보증금을 뺀 돈(원)을 돌려줘요. 못 옮기면 상태를 그대로 두고
        /// InvalidOperationException이에요.
        /// </summary>
        public long MoveTo(HomeStage to, long money)
        {
            if (!CanMoveTo(to, money))
            {
                throw new InvalidOperationException($"{Stage}에서 {to}로 옮길 수 없어요.");
            }

            long newDeposit = HousingRules.Deposit[(int)to];
            long change = Deposit - newDeposit;
            Stage = to;
            Deposit = newDeposit;
            return change;
        }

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
                notes.Enqueue(note);
            }
        }

        /// <summary>쌓인 쪽지를 먼저 쌓은 차례로 하나 꺼내요. 없으면 None이에요.</summary>
        public HousingNote TakeNote()
        {
            return notes.Count > 0 ? notes.Dequeue() : HousingNote.None;
        }
    }
}
