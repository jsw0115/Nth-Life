using System;
using System.Collections.Generic;
using NthLife.Gauges;
using NthLife.Life;
using UnityEngine;

namespace NthLife.UI
{
    /// <summary>
    /// 직장 시기 청혼·결혼·연애·아기 소식·이름·육아휴직 카드와 [가족] 메뉴에 보여 줄 값을 만들어요 (구현계획_가족 Task 3·8,
    /// 결정 436·469~473, 인생 초안 4-4·4-5). 값을 읽기만 해요. 카드 제목과 안내 문장은 제안 문구예요.
    /// </summary>
    public static class FamilyPresenter
    {
        private static readonly string s_marryReward =
            $"결혼하면 쉬기 회복 +{FamilyRules.RestBonusPercent}% · 신혼집 · 배우자 보너스";

        private static readonly string s_singleReward =
            $"비혼이면 쉬기 회복 +{FamilyRules.RestBonusPercent}% · 취미 해금 −{FamilyRules.UnmarriedHobbyCostCut}"
            + " · 해마다 취미 덤";

        /// <summary>청혼 카드: [결혼하기][아직은][비혼으로 살기]. 두 길의 보상을 함께 보여 줘요 (결정 469).</summary>
        public static WorkCardData ProposalCard(
            bool office, Action marry, Action later, Action unmarried, string name = null)
        {
            string who = string.IsNullOrEmpty(name) ? "연애 상대가" : UiText.Subject(name);
            who = (office ? "사내 연애 중인 " : string.Empty) + who + " 청혼했어요";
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
        public static WorkCardData WeddingCard(
            SpouseJob spouse, bool canMove, Action move, Action skip, Texture2D picture = null)
        {
            GaugeType gauge = CareerTable.SpouseAbility(spouse);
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

            return new WorkCardData
            {
                Title = "결혼했어요!", Message = message, Buttons = buttons, Picture = picture,
            };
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
        /// [가족] 메뉴 카드: 나이와 관계(상대 이름), 미혼이나 연애 중이면 결혼·비혼 보상 두 줄, 미혼이면 [비혼으로 살기],
        /// [닫기]예요 (결정 469, 화면 명세 11-6, 게시판 5: 연애 중에는 [비혼으로 살기]를 숨겨요). propose가 있으면
        /// [청혼하기]가 있어요 (게시판 3-3-3). 자녀가 있으면 자녀마다
        /// "첫째 하늘(딸) 3세"와 부모급여 줄(2026년 기준), 육아휴직
        /// 중이면 남은 칸 줄이 붙어요 (결정 437·472·480). slotsDone은 지금 칸 수, leaveLeft는 남은 육아 칸이에요.
        /// </summary>
        public static WorkCardData FamilyMenu(FamilyLedger family, int age, Action stayUnmarried, Action close,
            int slotsDone = 0, int leaveLeft = 0, string partner = null, Action propose = null, Action plan = null)
        {
            string with = string.IsNullOrEmpty(partner) ? string.Empty : $" · {partner}";
            string message = $"{age}세 · {UiText.RelationText(family)}{with}" + ChildLines(family, slotsDone);
            if (leaveLeft > 0)
            {
                message += $"\n육아휴직 남은 {leaveLeft}칸";
            }

            if (family.Relation == Relation.Single || family.Relation == Relation.Dating)
            {
                message += $"\n{s_marryReward}\n{s_singleReward}";
            }

            List<CardButton> buttons = MenuButtons(family, stayUnmarried, close, propose, plan);
            return new WorkCardData { Title = "가족", Message = message, Buttons = buttons };
        }

        private static List<CardButton> MenuButtons(
            FamilyLedger family, Action stayUnmarried, Action close, Action propose, Action plan)
        {
            var buttons = new List<CardButton>();
            if (plan != null)
            {
                buttons.Add(Button("아기 계획", plan));
            }

            if (propose != null)
            {
                buttons.Add(Button("청혼하기", propose));
            }

            if (family.Relation == Relation.Single)
            {
                buttons.Add(Button("비혼으로 살기", stayUnmarried));
            }

            buttons.Add(Button("닫기", close));
            return buttons;
        }

        /// <summary>아기 소식 카드: [아이를 맞이하기][지금은 아니에요]예요 (결정 446). 문장은 제안 문구예요.</summary>
        public static WorkCardData BirthCard(
            Action accept, Action decline, int children = 0, Texture2D picture = null)
        {
            string who = children < s_ordinals.Length ? s_ordinals[children] + "가" : "아기가";
            return new WorkCardData
            {
                Title = "아기 소식",
                Message = $"{who} 찾아왔어요\n맞이하면 첫만남이용권을 받아요 {BaseYear}\n{UiText.PolicyNotice}",
                Picture = picture,
                Buttons = new List<CardButton> { Button("아이를 맞이하기", accept), Button("지금은 아니에요", decline) },
            };
        }

        /// <summary>이름 짓기 카드: 이름 버튼과 [다시 뽑기]예요. 안내에 성별을 알려요 (결정 473).</summary>
        public static WorkCardData NameCard(IReadOnlyList<string> names, Sex sex, Action<string> pick, Action reroll)
        {
            var buttons = new List<CardButton>();
            foreach (string name in names)
            {
                buttons.Add(Button(name, () => pick(name)));
            }

            buttons.Add(Button("다시 뽑기", reroll));
            string child = sex == Sex.Girl ? "딸" : "아들";
            return new WorkCardData { Title = "이름 짓기", Message = $"{child}이에요\n이름을 골라 주세요", Buttons = buttons };
        }

        /// <summary>
        /// 육아휴직 카드: [쓰지 않기]와 1·2·4칸 버튼이 보기 번호 0~3으로 pick을 불러요. 칸 버튼 글자는 startSlot(휴직이
        /// 시작할 해 안 칸)부터 덮는 실제 달 수예요: 보통 [4개월][6개월][1년] (결정 486). 안내는 첫 달 급여 상한(월급보다
        /// 많지 않게)과 육아 칸에는 회복·실적·직장 사건이 없다는 것이에요 (결정 472, 2026년 기준).
        /// </summary>
        public static WorkCardData LeaveCard(int salary, int startSlot, Action<int> pick)
        {
            var buttons = new List<CardButton> { Button("쓰지 않기", () => pick(0)) };
            for (int i = 1; i < FamilyRules.LeaveSlots.Length; i++)
            {
                int option = i;
                int months = ParentalLeave.Months(startSlot, ParentalLeave.Slots(i));
                buttons.Add(Button(MonthsLabel(months), () => pick(option)));
            }

            string pay = UiText.Number(ParentalLeave.MonthlyPay(salary, 1));
            string message = $"쉬는 동안 월급 대신 휴직 급여를 받아요\n월 최대 {pay}원 {BaseYear}\n"
                + "육아휴직 동안에는 회복·실적·직장 사건이 없어요\n" + UiText.PolicyNotice;
            return new WorkCardData { Title = "육아휴직", Message = message, Buttons = buttons };
        }

        /// <summary>"집이 좁아졌어요" 카드 (게시판 3-3-7): 더 넓은 집으로 옮기거나 지금 집에 살아요.</summary>
        public static WorkCardData CrowdedHomeCard(
            string moveLabel, string cost, bool canMove, Action move, Action stay) =>
            new WorkCardData
            {
                Title = "집이 좁아졌어요",
                Message = $"식구가 넷이 됐어요\n{cost}",
                Buttons = new List<CardButton>
                {
                    new CardButton { Label = moveLabel, Click = move, Enabled = canMove },
                    Button("지금 집에 살기", stay),
                },
            };

        private const string BaseYear = "(2026년 기준)";

        private static string MonthsLabel(int months) => months % 12 == 0 ? $"{months / 12}년" : $"{months}개월";

        private static readonly string[] s_ordinals = { "첫째", "둘째", "셋째" };

        // 자녀마다 한 줄, 그리고 부모급여 줄이에요 (자녀가 없으면 빈 글자). 지원금은 지금 칸 나이로 셈해요 (결정 480).
        private static string ChildLines(FamilyLedger family, int slotsDone)
        {
            string lines = string.Empty;
            int benefit = 0;
            for (int i = 0; i < family.Children.Count; i++)
            {
                Child child = family.Children[i];
                string sex = child.Sex == Sex.Girl ? "딸" : "아들";
                lines += $"\n{s_ordinals[i]} {child.Name}({sex}) {child.AgeAt(slotsDone)}세";
                benefit += child.Benefit(slotsDone);
            }

            if (family.Children.Count == 0)
            {
                return lines;
            }

            string money = benefit > 0 ? $"월 {UiText.Number(benefit)}원" : "끝";
            return lines + $"\n부모급여 {money} {BaseYear}";
        }

        private static CardButton Button(string label, Action click) => WorkEventPresenter.Button(label, click);
    }
}
