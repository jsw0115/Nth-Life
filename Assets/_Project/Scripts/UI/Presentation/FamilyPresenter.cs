using System;
using System.Collections.Generic;
using NthLife.Gauges;
using NthLife.Life;

namespace NthLife.UI
{
    /// <summary>
    /// 직장 시기 청혼·결혼·연애 카드와 [가족] 메뉴에 보여 줄 값을 만들어요 (구현계획_가족 Task 3, 결정 436·469~471,
    /// 인생 초안 4-4). 값을 읽기만 해요. 카드 제목과 안내 문장은 제안 문구예요.
    /// </summary>
    public static class FamilyPresenter
    {
        private static readonly string s_marryReward =
            $"결혼하면 쉬기 회복 +{FamilyRules.RestBonusPercent}% · 신혼집 · 배우자 보너스";

        private static readonly string s_singleReward =
            $"비혼이면 쉬기 회복 +{FamilyRules.RestBonusPercent}% · 취미 해금 −{FamilyRules.UnmarriedHobbyCostCut}"
            + " · 해마다 취미 덤";

        /// <summary>청혼 카드: [결혼하기][아직은][비혼으로 살기]. 두 길의 보상을 함께 보여 줘요 (결정 469).</summary>
        public static WorkCardData ProposalCard(bool office, Action marry, Action later, Action unmarried)
        {
            string who = office ? "사내 연애 상대가 청혼했어요" : "연애 상대가 청혼했어요";
            return new WorkCardData
            {
                Title = "프러포즈",
                Message = $"{who}\n{s_marryReward}\n{s_singleReward}",
                Buttons = new List<CardButton>
                {
                    Button("결혼하기", marry), Button("아직은", later), Button("비혼으로 살기", unmarried),
                },
            };
        }

        /// <summary>
        /// 결혼 카드: 배우자 직업과 능력 보너스. 신혼집으로 옮길 수 있으면 [신혼집으로 옮기기][지금 집에 살기], 아니면
        /// [확인]만 있어요 (결정 470).
        /// </summary>
        public static WorkCardData WeddingCard(SpouseJob spouse, bool canMove, Action move, Action skip)
        {
            GaugeType gauge = spouse == SpouseJob.Developer ? GaugeType.Coding : GaugeType.Language;
            string message = $"배우자 · {UiText.SpouseJobName(spouse)} · "
                + $"{UiText.GaugeName(gauge)} {UiText.Signed(FamilyRules.SpouseAbility)}";
            var buttons = new List<CardButton>();
            if (canMove)
            {
                message += "\n한 단계 위 집으로 옮길 수 있어요\n모자란 보증금은 배우자가 보태요";
                buttons.Add(Button("신혼집으로 옮기기", move));
                buttons.Add(Button("지금 집에 살기", skip));
            }
            else
            {
                buttons.Add(Button("확인", skip));
            }

            return new WorkCardData { Title = "결혼했어요!", Message = message, Buttons = buttons };
        }

        /// <summary>연애 쪽지 카드: 만났을 때와 헤어졌을 때 한 줄과 [확인]이에요 (결정 436·471).</summary>
        public static WorkCardData LoveCard(FamilyNote note, Action ok = null)
        {
            bool met = note == FamilyNote.Met || note == FamilyNote.MetOffice;
            return new WorkCardData
            {
                Title = met ? "연애" : "이별",
                Message = UiText.FamilyNoteText(note),
                Buttons = new List<CardButton> { Button("확인", ok) },
            };
        }

        /// <summary>
        /// [비혼으로 살기] 확인 카드: [비혼으로 살기][취소]예요. 되돌릴 수 없어서 청혼 카드와 [가족] 메뉴 모두 이 카드를
        /// 거쳐요 (결정 478). 문장은 제안 문구예요.
        /// </summary>
        public static WorkCardData UnmarriedConfirm(Action confirm, Action cancel)
        {
            return new WorkCardData
            {
                Title = "비혼",
                Message = "비혼으로 살까요?\n이번 생에서는 되돌릴 수 없어요 (결혼·자녀 없음)",
                Buttons = new List<CardButton> { Button("비혼으로 살기", confirm), Button("취소", cancel) },
            };
        }

        /// <summary>
        /// [가족] 메뉴 카드: 나이와 관계, 미혼이나 연애 중이면 결혼·비혼 보상 두 줄과 [비혼으로 살기], [닫기]예요
        /// (결정 469, 화면 명세 11-6).
        /// </summary>
        public static WorkCardData FamilyMenu(FamilyLedger family, int age, Action stayUnmarried, Action close)
        {
            string message = $"{age}세 · {UiText.RelationText(family)}";
            var buttons = new List<CardButton>();
            if (family.Relation == Relation.Single || family.Relation == Relation.Dating)
            {
                message += $"\n{s_marryReward}\n{s_singleReward}";
                buttons.Add(Button("비혼으로 살기", stayUnmarried));
            }

            buttons.Add(Button("닫기", close));
            return new WorkCardData { Title = "가족", Message = message, Buttons = buttons };
        }

        private static CardButton Button(string label, Action click) => WorkEventPresenter.Button(label, click);
    }
}
