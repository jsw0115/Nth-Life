using System;
using System.Collections.Generic;
using NthLife.Core;
using NthLife.DataModels;
using NthLife.Gauges;

namespace NthLife.Life
{
    /// <summary>
    /// 돈 세션의 가족 이음이에요: 한 칸 굴림, 청혼, 결혼·비혼 효과, 신혼 이사, 쉬기 덤 합치기 (결정 436·456·469~471·474,
    /// 인생 초안 4-4, 구현계획_가족 Task 2). 무작위는 부르는 쪽이 넘겨요. 값은 모두 초안이에요.
    /// </summary>
    public sealed partial class FinanceSession
    {
        /// <summary>
        /// 한 칸 굴려요. 만나면 멘탈 +10, 헤어지면 멘탈 −15를 바로 적용하고 쪽지를 돌려줘요. 사내 이별이면 부르는 쪽이
        /// <see cref="WorkSession.OfficeBreakup"/>을 불러요 (결정 471). atWork가 거짓(취준 해)이면 사내 연애가 없어요 (결정 475).
        /// </summary>
        public FamilyNote RollFamilySlot(
            IRandom random, bool atWork = true, bool hold = false, double breakupFactor = 1.0)
        {
            FamilyNote note = Family.RollSlot(random, atWork, hold, breakupFactor);
            bool met = note == FamilyNote.Met || note == FamilyNote.MetOffice;
            bool broke = note == FamilyNote.BrokeUp || note == FamilyNote.BrokeUpOffice;
            if (met || broke)
            {
                _school.AddGauge(GaugeType.Mental, met ? FamilyRules.MetMental : FamilyRules.BreakupMental);
            }

            return note;
        }

        /// <summary>헤어져요 (위기 결판, 게시판 3-3-2). 사내 이별이면 부르는 쪽이 OfficeBreakup을 불러요.</summary>
        public FamilyNote BreakUp(bool atWork)
        {
            FamilyNote note = Family.BreakUp(atWork);
            _school.AddGauge(GaugeType.Mental, FamilyRules.BreakupMental);
            return note;
        }

        /// <summary>[괜찮아요]: 사귀지 않고, 만났을 때 오른 멘탈을 되돌려요 (게시판 3-3-1).</summary>
        public void DeclinePartner(int gained)
        {
            Family.Decline();
            _school.AddGauge(GaugeType.Mental, -gained);
        }

        /// <summary>올해 청혼 카드를 굴려요 (지금 나이로). 떴으면 true예요.</summary>
        public bool RollProposal(IRandom random) => Family.RollProposal(_school.Age, random);

        /// <summary>
        /// 청혼을 받아들여요. 배우자 직업에 따라 능력치 +5(배우자 직업의 진로 능력치)를 받고 쉬기 덤이 합쳐져요.
        /// 신혼 이사를 할 수 있으면 결혼 카드(신혼집 고르기)가 남았다고 적어요 (결정 476).
        /// </summary>
        public void Marry(WorkSession work, IRandom random)
        {
            Family.Marry(work?.Career ?? Career.Shop, random); // 가게 주인은 직장이 없어요
            _school.AddGauge(CareerTable.SpouseAbility(Family.Spouse), FamilyRules.SpouseAbility);
            ApplyRestBonus();
            Family.SetHoneymoonDue(CanHoneymoonMove);
        }

        /// <summary>[아직은]. 카드를 닫아요 (결정 469).</summary>
        public void Postpone() => Family.Postpone();

        /// <summary>[비혼으로 살기]. 취미가 한 점 싸지고 쉬기 덤이 합쳐져요 (인생 초안 4-4, 결정 469).</summary>
        public void StayUnmarried(WorkSession work)
        {
            Family.StayUnmarried();
            if (work != null)
            {
                work.HobbyCostCut = FamilyRules.UnmarriedHobbyCostCut;
            }

            ApplyRestBonus();
        }

        /// <summary>신혼 이사를 할 수 있는지: 결혼했고 본가·원룸·오피스텔이에요 (결정 470).</summary>
        public bool CanHoneymoonMove => Family.Relation == Relation.Married && Housing.CanHoneymoon;

        /// <summary>
        /// 신혼 이사: 한 칸 위로 옮겨요. 모자란 보증금은 배우자가 보태서 내 돈은 그대로예요. 못 하면 false예요 (결정 470).
        /// 어느 쪽이든 결혼 카드는 끝나요 (결정 476).
        /// </summary>
        public bool HoneymoonMove()
        {
            Family.SetHoneymoonDue(false);
            if (!CanHoneymoonMove)
            {
                return false;
            }

            Housing.HoneymoonMove();
            ApplyRestBonus();
            return true;
        }

        /// <summary>연말 정산에서 비혼이면 멘탈 +8을 받고 그 값을 돌려줘요. 아니면 0이에요 (결정 474).</summary>
        public int YearEndHobby()
        {
            if (Family.Relation != Relation.Unmarried)
            {
                return 0;
            }

            _school.AddGauge(GaugeType.Mental, FamilyRules.UnmarriedYearlyMental);
            return FamilyRules.UnmarriedYearlyMental;
        }

        /// <summary>출산을 굴려요 (지금 나이로, F5·결정 446). 출산 카드가 떴으면 true예요.</summary>
        public bool RollBirth(IRandom random) => Family.RollBirth(_school.Age, random);

        /// <summary>
        /// 아이를 맞이해요: 태어난 칸은 지금 칸(SlotsDone)이고, 첫만남이용권(첫째 200만, 그 뒤 300만, 2026년 기준)을 가진
        /// 돈에 더하고 그 금액을 돌려줘요 (결정 437). 이름이 틀리면 ArgumentException이에요.
        /// </summary>
        public int AcceptBirth(string name)
        {
            int voucher = Family.AddChild(name, _school.SlotsDone);
            ApplyRestBonus(); // 출산 카드 전에 "둘이 살래요"를 골랐어도 덤이 빠져요
            _school.AddMoney(voucher);
            return voucher;
        }

        /// <summary>[이번엔 넘어가기]. 출산 카드를 닫아요.</summary>
        public void DeclineBirth() => Family.DeclineBirth();

        /// <summary>
        /// 칸이 끝날 때 불러요: 자녀 나이 장면(8·17·20세)과 30세 결혼 굴림 쪽지를 모두 돌려줘요 (결정 447·480).
        /// </summary>
        public IReadOnlyList<(Child child, FamilyNote note)> PassChildSlot(IRandom random) =>
            Family.PassSlot(_school.SlotsDone, random);

        /// <summary>가족 장부를 되살려요. 자녀의 태어난 칸을 지금 칸 수와 맞춰 봐요 (<see cref="FamilyLedger.Restore"/>).</summary>
        public void RestoreFamily(FamilySaveData data) => Family.Restore(data, _school.SlotsDone);

        /// <summary>
        /// 팀 의자가 더하는 [집 쉬기] 덤(%)이에요. 0이면 의자가 없어요 (결정 561~564, 초안). 저장하지 않아요: 일하는 팀에서
        /// 나오는 값이라, 불러온 뒤 컨트롤러가 <see cref="SetTeamRestPercent"/>로 다시 넣어요.
        /// </summary>
        public int TeamRestPercent { get; private set; }

        /// <summary>팀 의자의 쉬기 덤을 바꾸고 바로 합쳐서 넣어요. 이직·사직이나 의자를 비울 때는 0이에요.</summary>
        public void SetTeamRestPercent(int percent)
        {
            if (percent < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(percent), percent, "의자 쉬기 덤은 0 이상이에요");
            }

            TeamRestPercent = percent;
            ApplyRestBonus();
        }

        /// <summary>
        /// [집 쉬기] 덤을 맞춰요: 사는 곳 덤 + 가구 덤 + 결혼·비혼이면 20% (F8) + 팀 의자 덤. 한 해 칸에 나누는 일은 기존 그대로예요
        /// (결정 231·456·467).
        /// </summary>
        public void ApplyRestBonus()
        {
            bool family = Family.Relation == Relation.Married || Family.Relation == Relation.Unmarried;
            int home = HousingRules.RestBonusPercent[(int)Housing.Stage] + Housing.FurniturePercent;
            bool twoOnly = Family.Relation == Relation.Married && Family.Plan == BabyPlan.TwoOnly
                && Family.Children.Count == 0; // 아이를 낳은 뒤에는 둘이 사는 게 아니에요
            int total = home + (family ? FamilyRules.RestBonusPercent : 0) + TeamRestPercent
                + (twoOnly ? FamilyRules.TwoOnlyRestPercent : 0);
            _school.SetRecoveryBonus(WorkSession.RestId, total);
        }
    }
}
