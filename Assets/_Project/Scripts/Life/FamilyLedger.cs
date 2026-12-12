using System;
using NthLife.Core;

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
    }

    /// <summary>
    /// 직장 시기 연애·청혼·결혼·비혼 상태예요 (구현계획_가족 Task 1, 결정 436·446·469·471). 무작위는 부르는 쪽이
    /// 넘겨요. 게이지는 건드리지 않고 상태만 바꿔요.
    /// </summary>
    public sealed class FamilyLedger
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

        /// <summary>대학에서 이어받아요 (F3). 연애 중이면 사외 연애로 시작해요.</summary>
        public void TakeOver(bool dating, int breakups)
        {
            Relation = dating ? Relation.Dating : Relation.Single;
            Breakups = breakups;
            Office = false;
        }

        /// <summary>
        /// 한 칸 굴려요 (F2). 미혼이면 만남(만나면 사내 여부 한 번 더), 연애 중이면 이별만 판정해요. 결혼·비혼이면
        /// 굴리지 않아요.
        /// </summary>
        public FamilyNote RollSlot(IRandom random)
        {
            switch (Relation)
            {
                case Relation.Single:
                    return RollMeet(random);
                case Relation.Dating:
                    return RollBreakup(random);
                default:
                    return FamilyNote.None;
            }
        }

        private FamilyNote RollMeet(IRandom random)
        {
            if (random.NextDouble() >= SlotMeet)
            {
                return FamilyNote.None;
            }

            Relation = Relation.Dating;
            Office = random.NextDouble() < FamilyRules.OfficeShare;
            return Office ? FamilyNote.MetOffice : FamilyNote.Met;
        }

        private FamilyNote RollBreakup(IRandom random)
        {
            if (random.NextDouble() >= SlotBreakup)
            {
                return FamilyNote.None;
            }

            bool wasOffice = Office;
            Relation = Relation.Single;
            Office = false;
            ProposalDue = false;
            Breakups++;
            return wasOffice ? FamilyNote.BrokeUpOffice : FamilyNote.BrokeUp;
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
    }
}
