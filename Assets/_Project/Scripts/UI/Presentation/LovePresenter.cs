using System;
using System.Collections.Generic;
using NthLife.Life;
using UnityEngine;

namespace NthLife.UI
{
    /// <summary>
    /// 연애 카드예요 (게시판 5·3-3-1~3, 설계 13장): 만남, 헤어질 위기, 데이트, 청혼하기. 카드만 만들고 하는 일은 컨트롤러가 넣어요.
    /// 문구는 초안이에요.
    /// </summary>
    public static class LovePresenter
    {
        public static WorkCardData Meet(string name, string place, Texture2D face, Action keep, Action no) =>
            new WorkCardData
            {
                Title = "새 인연",
                Message = $"{place}에서 {UiText.With(name)} 가까워졌어요\n사귀면 멘탈이 올라요",
                Face = face,
                Buttons = new List<CardButton> { Button("만나 보기", keep), Button("괜찮아요", no) },
            };

        public static WorkCardData Crisis(string name, Texture2D face, Action time, Action gift, Action leave) =>
            new WorkCardData
            {
                Title = "요즘 서운해 보여요",
                Message = $"{UiText.Subject(name)} 서운해해요\n시간을 내거나 선물을 하면 대개 마음이 풀려요\n다음 칸에 결정돼요",
                Face = face,
                Buttons = new List<CardButton>
                    { Button("시간 내기", time), Button("선물하기", gift), Button("그대로 두기", leave) },
            };

        public static WorkCardData Date(string name, Texture2D face, Action play, Action gift, Action busy) =>
            new WorkCardData
            {
                Title = "데이트",
                Message = $"{UiText.Subject(name)} 같이 놀자고 해요",
                Face = face,
                Buttons = new List<CardButton>
                    { Button("같이 놀기", play), Button("선물하기", gift), Button("바쁘다고 하기", busy) },
            };

        public static WorkCardData ProposalPlace(string name, Texture2D face, Action<string> pick, Action stop) =>
            new WorkCardData
            {
                Title = "청혼하기",
                Message = $"{name}에게 어디에서 마음을 전할까요?",
                Face = face,
                Buttons = new List<CardButton>
                {
                    Button("집에서", () => pick("home")), Button("놀이공원에서", () => pick("amusement")),
                    Button("카페에서", () => pick("cafe")), Button("다음에 할게요", stop),
                },
            };

        public static WorkCardData Rejected(string name, Texture2D face, Action close) => new WorkCardData
        {
            Title = "아직은 아니래요",
            Message = $"{UiText.Subject(name)} 조금 더 만나 보고 싶대요\n한 해 뒤에 다시 청혼할 수 있어요",
            Face = face,
            Buttons = new List<CardButton> { Button("알겠어요", close) },
        };

        /// <summary>
        /// 아기 계획 카드 (게시판 3-3-5). 결혼 뒤 한 번, 그 뒤로는 [가족] 메뉴에서 떠요. 아이가 있으면 "둘이 살래요"가 없어요.
        /// </summary>
        public static WorkCardData Plan(BabyPlan current, Action<BabyPlan> pick, Action close, bool hasChild = false)
        {
            var buttons = new List<CardButton>
            {
                Button("갖고 싶어요", () => pick(BabyPlan.Want)), Button("나중에", () => pick(BabyPlan.Later)),
            };
            if (!hasChild)
            {
                buttons.Add(Button("둘이 살래요", () => pick(BabyPlan.TwoOnly)));
            }

            buttons.Add(Button("닫기", close));
            string rest = hasChild ? string.Empty : $"둘이 살면 쉬기 회복 +{FamilyRules.TwoOnlyRestPercent}%예요\n";
            return new WorkCardData { Title = "아기 계획", Message = $"{rest}지금: {PlanName(current)}", Buttons = buttons };
        }

        private static string PlanName(BabyPlan plan) => plan == BabyPlan.Want ? "갖고 싶어요"
            : plan == BabyPlan.Later ? "나중에" : plan == BabyPlan.TwoOnly ? "둘이 살래요" : "아직 안 골랐어요";

        private static CardButton Button(string label, Action click) => WorkEventPresenter.Button(label, click);
    }
}
