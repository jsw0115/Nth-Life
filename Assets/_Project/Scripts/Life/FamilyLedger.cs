using System;
using NthLife.Core;
using NthLife.DataModels;

namespace NthLife.Life
{
    /// <summary>한 칸 굴린 결과예요 (묶음 B가 ChildAge·Grandchild를 더해요).</summary>
    public enum FamilyNote
    {
        None,
        Met,
        MetOffice,
        BrokeUp,
        BrokeUpOffice,
        ChildAge,
        Grandchild,
        /// <summary>헤어질 위기 (게시판 3-3-2). 아직 헤어지지 않았어요.</summary>
        Crisis,
    }

    /// <summary>
    /// 직장 시기 연애·청혼·결혼·비혼 상태예요 (구현계획_가족 Task 1, 결정 436·446·469·471). 무작위는 부르는 쪽이
    /// 넘겨요. 게이지는 건드리지 않고 상태만 바꿔요.
    /// </summary>
    public sealed partial class FamilyLedger
    {
        private static readonly double SlotMeet = SlotWeight.PerSlotChance(FamilyRules.MeetChance);
        private static readonly double SlotBreakup = SlotWeight.PerSlotChance(FamilyRules.BreakupChance);

        /// <summary>지금 관계.</summary>
        public Relation Relation { get; private set; }

        /// <summary>지금 연애가 사내 연애인지.</summary>
        public bool Office { get; private set; }

        /// <summary>지금까지 헤어진 횟수.</summary>
        public int Breakups { get; private set; }

        /// <summary>배우자 직업. 결혼하기 전에는 None이에요.</summary>
        public SpouseJob Spouse { get; private set; }

        /// <summary>청혼 카드가 떠 있는지.</summary>
        public bool ProposalDue { get; private set; }

        /// <summary>결혼 카드(신혼집 고르기)가 남았는지. 결혼했을 때만 참이에요 (결정 476).</summary>
        public bool HoneymoonDue { get; private set; }

        /// <summary>아기 계획. 나중에·둘이면 아기를 뽑지 않아요 (게시판 3-3-5).</summary>
        public BabyPlan Plan { get; private set; }

        /// <summary>결혼 뒤 아기 계획 카드가 남았는지.</summary>
        public bool PlanDue { get; private set; }

        /// <summary>식구가 넷이 돼서 "집이 좁아졌어요" 카드가 남았는지 (게시판 3-3-7).</summary>
        public bool HomeDue { get; private set; }

        /// <summary>결혼했고 그 나이에 아이를 더 낳을 수 있는지예요. 아기 계획을 묻는 조건이에요.</summary>
        public bool CanHaveChild(int age) => Relation == Relation.Married && _children.Count < FamilyRules.MaxChildren
            && age <= FamilyRules.BirthMaxAge;

        /// <summary>아기 계획을 골라요. 결혼 뒤 카드도 끝나요.</summary>
        public void Choose(BabyPlan plan) => (Plan, PlanDue) = (plan, false);

        /// <summary>집 카드를 끝내요.</summary>
        public void CloseHomeCard() => HomeDue = false;

        /// <summary>대학에서 이어받아요 (F3). 연애 중이면 사외 연애로 시작해요.</summary>
        public void TakeOver(bool dating, int breakups)
        {
            Relation = dating ? Relation.Dating : Relation.Single;
            Breakups = breakups;
            Office = false;
        }

        /// <summary>
        /// 한 칸 굴려요 (F2). 미혼이면 만남(만나면 사내 여부 한 번 더), 연애 중이면 이별만 판정해요. 결혼·비혼이면
        /// 굴리지 않아요. atWork가 거짓(사직한 뒤 취준 해)이면 사내 연애가 없어요: 만나면 사외이고 사내 굴림을 하지 않으며,
        /// 사내 연애가 끝나도 그냥 이별이에요 (결정 475). hold면 이별이 뽑혀도 바꾸지 않고 Crisis를 돌려줘요 (게시판 3-3-2).
        /// </summary>
        public FamilyNote RollSlot(IRandom random, bool atWork = true, bool hold = false, double breakupFactor = 1.0)
        {
            switch (Relation)
            {
                case Relation.Single:
                    return RollMeet(random, atWork);
                case Relation.Dating:
                    if (random.NextDouble() >= SlotBreakup * breakupFactor)
                    {
                        return FamilyNote.None;
                    }

                    return hold ? FamilyNote.Crisis : BreakUp(atWork);
                default:
                    return FamilyNote.None;
            }
        }

        private FamilyNote RollMeet(IRandom random, bool atWork)
        {
            if (random.NextDouble() >= SlotMeet)
            {
                return FamilyNote.None;
            }

            Relation = Relation.Dating;
            Office = atWork && random.NextDouble() < FamilyRules.OfficeShare;
            return Office ? FamilyNote.MetOffice : FamilyNote.Met;
        }

        /// <summary>헤어져요. 연애 중에만 돼요. 일하는 중의 사내 연애면 BrokeUpOffice예요.</summary>
        public FamilyNote BreakUp(bool atWork)
        {
            bool wasOffice = Office;
            Decline();
            Breakups++;
            return wasOffice && atWork ? FamilyNote.BrokeUpOffice : FamilyNote.BrokeUp;
        }

        /// <summary>[괜찮아요] (게시판 3-3-1): 사귀지 않은 것으로 해요. 이별로 세지 않아요. 연애 중에만 돼요.</summary>
        public void Decline()
        {
            if (Relation != Relation.Dating)
            {
                throw new InvalidOperationException("연애 중일 때만 헤어질 수 있어요.");
            }

            Relation = Relation.Single;
            Office = false;
            ProposalDue = false;
        }

        /// <summary>
        /// 청혼 카드를 굴려요 (F5). 연애 중이고 26~34세이고 카드가 아직 없을 때만 뽑아요. 사내 연애는 확률이 1.5배예요.
        /// </summary>
        public bool RollProposal(int age, IRandom random)
        {
            if (Relation != Relation.Dating || ProposalDue
                || age < FamilyRules.ProposalMinAge || age > FamilyRules.ProposalMaxAge)
            {
                return false;
            }

            double chance = FamilyRules.ProposalChance * (Office ? FamilyRules.OfficeProposalFactor : 1.0);
            ProposalDue = random.NextDouble() < chance;
            return ProposalDue;
        }

        /// <summary>
        /// 청혼을 받아요 (F6). 연애 중에만 되고, 배우자 직업은 사내면 내 진로에 맞추고 아니면 반반으로 굴려요.
        /// </summary>
        public void Marry(Career myCareer, IRandom random)
        {
            if (Relation != Relation.Dating)
            {
                throw new InvalidOperationException("연애 중일 때만 결혼할 수 있어요.");
            }

            bool developer = Office
                ? myCareer == Career.Developer
                : random.NextDouble() < FamilyRules.OutsideSpouseDeveloperShare;
            Spouse = developer ? SpouseJob.Developer : SpouseJob.Office;
            Relation = Relation.Married;
            Office = false;
            ProposalDue = false;
            PlanDue = true;
        }

        /// <summary>결혼 카드(신혼집 고르기)가 남았다고 적거나 지워요. 결혼 전에 켜면 InvalidOperationException이에요 (결정 476).</summary>
        public void SetHoneymoonDue(bool due)
        {
            if (due && Relation != Relation.Married)
            {
                throw new InvalidOperationException("결혼했을 때만 신혼집 카드가 남아요.");
            }

            HoneymoonDue = due;
        }

        /// <summary>[아직은]. 카드를 닫고 연애는 그대로예요 (결정 469).</summary>
        public void Postpone()
        {
            ProposalDue = false;
        }

        /// <summary>[비혼으로 살기]. 미혼이나 연애 중에서만 되고, 연애는 끝나요 (결정 469).</summary>
        public void StayUnmarried()
        {
            if (Relation != Relation.Single && Relation != Relation.Dating)
            {
                throw new InvalidOperationException("미혼이거나 연애 중일 때만 비혼으로 살 수 있어요.");
            }

            Relation = Relation.Unmarried;
            Office = false;
            ProposalDue = false;
        }

        /// <summary>장부를 저장 칸에 담아요 (<c>has_family</c>는 참, 구현계획_가족 Task 4).</summary>
        public FamilySaveData ToSave()
        {
            var data = new FamilySaveData
            {
                has_family = true,
                relation = (int)Relation,
                office = Office,
                breakups = Breakups,
                spouse = (int)Spouse,
                proposal_due = ProposalDue,
                honeymoon_due = HoneymoonDue,
                baby_plan = (int)Plan,
                plan_due = PlanDue,
                home_due = HomeDue,
            };
            ChildrenToSave(data);
            return data;
        }

        /// <summary>
        /// 저장한 값으로 되살려요. 처음 그대로인 장부에만 되고(아니면 InvalidOperationException), 값이 맞지 않으면
        /// ArgumentException이고 그때는 아무것도 바꾸지 않아요: 관계·배우자 종류가 범위 밖이거나, 이별이 음수이거나,
        /// 결혼과 배우자가 어긋나거나, 연애 중이 아닌데 사내 연애·청혼 카드가 있거나, 결혼 전인데 신혼집 카드가 있을 때예요.
        /// 자녀 값은 slotsDone(지금 칸 수)과 맞춰 봐요: 4명 이상, 태어난 칸이 음수이거나 지금보다 뒤, 이름 규칙 위반 등이에요.
        /// </summary>
        public void Restore(FamilySaveData data, int slotsDone = int.MaxValue)
        {
            if (data == null)
            {
                throw new ArgumentNullException(nameof(data));
            }

            if (Relation != Relation.Single || Office || Breakups != 0 || Spouse != SpouseJob.None || ProposalDue
                || HoneymoonDue || _children.Count != 0 || BirthDue || LeaveDue)
            {
                throw new InvalidOperationException("이미 쓴 장부에는 되살릴 수 없어요.");
            }

            Check(data, slotsDone);
            RestoreChildren(data);
            Relation = (Relation)data.relation;
            Office = data.office;
            Breakups = data.breakups;
            Spouse = (SpouseJob)data.spouse;
            ProposalDue = data.proposal_due;
            HoneymoonDue = data.honeymoon_due;
            RestorePlans(data);
        }

        // 결혼 뒤 새 칸은 이상해도 판을 버리지 않고 기본값으로 읽어요.
        private void RestorePlans(FamilySaveData data)
        {
            Plan = Enum.IsDefined(typeof(BabyPlan), data.baby_plan) ? (BabyPlan)data.baby_plan : BabyPlan.Unset;
            PlanDue = data.plan_due && Relation == Relation.Married;
            HomeDue = data.home_due && Relation == Relation.Married;
        }

        private static void Check(FamilySaveData data, int slotsDone)
        {
            bool known = Enum.IsDefined(typeof(Relation), data.relation)
                && Enum.IsDefined(typeof(SpouseJob), data.spouse);
            bool valid = data.has_family && known && data.breakups >= 0;
            var relation = (Relation)data.relation;
            valid = valid && (relation == Relation.Married) == (data.spouse != (int)SpouseJob.None)
                && (relation == Relation.Dating || (!data.office && !data.proposal_due))
                && (relation == Relation.Married || !data.honeymoon_due);
            if (!valid)
            {
                throw new ArgumentException("가족 세이브가 없거나 관계·배우자·이별·사내 연애·청혼 값이 맞지 않아요.", nameof(data));
            }

            CheckChildren(data, slotsDone);
        }
    }
}
