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
                notes.Enqueue(note);
            }
        }

        /// <summary>다음에 꺼낼 쪽지를 꺼내지 않고 봐요. 없으면 None이에요.</summary>
        public HousingNote PeekNote()
        {
            return notes.Count > 0 ? notes.Peek() : HousingNote.None;
        }

        /// <summary>쌓인 쪽지를 먼저 쌓은 차례로 하나 꺼내요. 없으면 None이에요.</summary>
        public HousingNote TakeNote()
        {
            return notes.Count > 0 ? notes.Dequeue() : HousingNote.None;
        }

        /// <summary>장부를 저장 칸에 담아요 (<c>has_housing</c>은 참, 구현계획_주거 Task 5). 신용은 <see cref="Credit"/>이 따로 담아요.</summary>
        public HousingSaveData ToSave()
        {
            var data = new HousingSaveData
            {
                has_housing = true,
                stage = (int)Stage,
                deposit = Deposit,
                subsidy_left = SubsidyLeft,
                parent_months = ParentMonths,
                move_asked = MoveAsked,
            };
            foreach (HousingNote note in notes)
            {
                data.notes.Add((int)note);
            }

            return data;
        }

        /// <summary>
        /// 저장한 값으로 되살려요. 처음 그대로인 장부에만 되고(아니면 InvalidOperationException), 값이 맞지 않으면
        /// ArgumentException이고 그때는 아무것도 바꾸지 않아요: 단계·등급·연속·쪽지 종류가 범위 밖이거나, 청년월세 남은 달이
        /// 0~24 밖이거나, 음수가 있을 때예요 (S9). 보증금은 낸 만큼이 진실이라 0 이상이면 받아요: 초안 값(HousingRules.Deposit)을
        /// 고쳐도 저장한 판이 버려지지 않아요 (최종 리뷰 M-1).
        /// </summary>
        public void Restore(HousingSaveData housing, CreditSaveData credit)
        {
            if (housing == null)
            {
                throw new ArgumentNullException(nameof(housing));
            }

            EnsureFresh();
            HousingNote[] queued = Check(housing);
            CreditGrade.Check(credit);
            Credit.Restore(credit);
            Stage = (HomeStage)housing.stage;
            Deposit = housing.deposit;
            SubsidyLeft = housing.subsidy_left;
            ParentMonths = housing.parent_months;
            MoveAsked = housing.move_asked;
            Array.ForEach(queued, notes.Enqueue);
        }

        private void EnsureFresh()
        {
            if (Stage != HomeStage.Parents || Deposit != 0 || SubsidyLeft != HousingRules.SubsidyMonths
                || ParentMonths != 0 || MoveAsked || notes.Count != 0)
            {
                throw new InvalidOperationException("이미 쓴 장부에는 되살릴 수 없어요.");
            }
        }

        // 값이 맞는지 보고 쪽지를 종류로 바꿔요.
        private static HousingNote[] Check(HousingSaveData data)
        {
            bool stage = Enum.IsDefined(typeof(HomeStage), data.stage);
            if (!data.has_housing || !stage || data.notes == null || data.deposit < 0
                || data.subsidy_left < 0 || data.subsidy_left > HousingRules.SubsidyMonths || data.parent_months < 0)
            {
                throw new ArgumentException("주거 세이브가 없거나 단계·보증금·청년월세·본가 달 값이 맞지 않아요.", nameof(data));
            }

            return data.notes.ConvertAll(ToNote).ToArray();
        }

        private static HousingNote ToNote(int kind)
        {
            if (kind == (int)HousingNote.None || !Enum.IsDefined(typeof(HousingNote), kind))
            {
                throw new ArgumentException("주거 쪽지 종류가 맞지 않아요.");
            }

            return (HousingNote)kind;
        }
    }
}
