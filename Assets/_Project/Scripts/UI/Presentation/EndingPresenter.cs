using System;
using System.Collections.Generic;
using System.Linq;
using NthLife.Gauges;
using NthLife.Life;

namespace NthLife.UI
{
    /// <summary>
    /// 엔딩 카드·은퇴 확인·노후 카드·결과 카드에 보여 줄 값이에요 (구현계획_엔딩대물림 Task 5, 결정 439·440·494).
    /// 값은 읽기만 하고 문구는 모두 초안이에요.
    /// </summary>
    public static class EndingPresenter
    {
        /// <summary>
        /// 한 번에 채운 엔딩을 한 장에 적어요 (G4). fireButtons면 [은퇴하고 노후로]·[계속 일하기], 아니면 [더 살아 보기]예요.
        /// </summary>
        public static WorkCardData Card(IReadOnlyList<EndingKind> kinds, bool fireButtons, Action stop, Action goOn,
            Action retire)
        {
            var buttons = new List<CardButton> { Button("여기서 끝내기", stop) };
            if (fireButtons)
            {
                buttons.Add(Button("은퇴하고 노후로", retire));
            }

            buttons.Add(Button(fireButtons ? "계속 일하기" : "더 살아 보기", goOn));
            string lines = string.Join("\n", kinds.Select(k => $"{UiText.EndingName(k)} · {UiText.EndingNote(k)}"));
            return new WorkCardData { Title = "엔딩 조건을 채웠어요", Message = lines, Buttons = buttons };
        }

        /// <summary>대표의 [은퇴하기] 확인 카드예요 (결정 161·439).</summary>
        public static WorkCardData RetireConfirm(Action confirm, Action cancel)
        {
            return new WorkCardData
            {
                Title = "은퇴할까요?",
                Message = "올해 결산 때 은퇴해서 노후로 가요\n결산 전에는 [메뉴]에서 거둘 수 있어요",
                Buttons = new List<CardButton> { Button("은퇴 예약하기", confirm), Button("취소", cancel) },
            };
        }

        /// <summary>
        /// 노후 카드: 세 칸(누를 때마다 다음 일), [5년 보내기], [돈 관리], [메뉴]예요 (결정 440·488·495·496). 첫 카드가
        /// 소득 공백이면 안내 한 줄이 붙어요 (G10).
        /// </summary>
        public static WorkCardData OldAge(RetirementSession session, RetireActivity[] picks, SchoolLifeSession school,
            bool firstCard, Action<int> cycle, Action pass, Action money, Action menu)
        {
            var buttons = new List<CardButton>();
            for (var i = 0; i < picks.Length; i++)
            {
                int slot = i;
                buttons.Add(Button($"{slot + 1}칸 · {UiText.ActivityName(picks[slot])}", () => cycle(slot)));
            }

            int years = Math.Min(RetirementRules.BundleYears, RetirementRules.EndAge - school.Age);
            buttons.Add(Button($"{years}년 보내기", pass));
            buttons.Add(Button("돈 관리", money));
            buttons.Add(Button("메뉴", menu));
            string message = OldAgeMessage(session, school, firstCard);
            return new WorkCardData { Title = "노후", Message = message, Buttons = buttons };
        }

        private static string OldAgeMessage(RetirementSession session, SchoolLifeSession school, bool firstCard)
        {
            string pension = session.GapNotice ? "소득 공백" : $"연금 월 {UiText.Number(session.Pension)}원";
            string text = $"{school.Age}세 · 건강 {school.Gauges.Get(GaugeType.Health)} · "
                + $"멘탈 {school.Gauges.Get(GaugeType.Mental)}\n{UiText.Money(school.Money)} · {pension}";
            return firstCard && session.GapNotice
                ? text + $"\n{RetirementRules.PensionAge}세부터 연금이 나와요. 그 전에는 모은 돈으로 지내요"
                : text;
        }

        /// <summary>
        /// 한 묶음 결과 카드예요. 돈은 가진 돈(현금)의 변화만이고, 자녀 소식에는 나이를 적지 않아요 (묶음 끝의 나이와 달라요).
        /// </summary>
        public static WorkCardData Result(BundleReport report, Action close) => new WorkCardData
        {
            Title = $"{report.FromAge}세 → {report.ToAge}세",
            Message = string.Join("\n", ResultLines(report)),
            Buttons = new List<CardButton> { Button("확인", close) },
        };

        private static List<string> ResultLines(BundleReport report)
        {
            var lines = new List<string>(MoneyLines(report));
            lines.Add($"건강 {UiText.Signed(report.HealthChange)} · 멘탈 {UiText.Signed(report.MentalChange)}");
            if (report.Hospital)
            {
                lines.Add("입원해서 회복했어요");
            }

            lines.AddRange(report.Notes.Select(n => ChildLine(n.child, n.note)).Distinct());
            if (report.SecondZero)
            {
                lines.Add("두 번째로 쓰러져 인생이 끝나요");
            }

            return lines;
        }

        // 현금 변화, 그리고 당첨한 복권이 있으면 그 상금이에요 (결정 508).
        private static IEnumerable<string> MoneyLines(BundleReport report)
        {
            long change = report.MoneyChange;
            yield return $"현금 {(change < 0 ? "−" : "+")}{UiText.Number(Math.Abs(change))}원";
            if (report.LotteryPrize > 0)
            {
                yield return $"복권 당첨 +{UiText.Number(report.LotteryPrize)}원";
            }
        }

        private static string ChildLine(Child child, FamilyNote note) =>
            note == FamilyNote.Grandchild ? UiText.GrandchildText(child.Name) : UiText.ChildGrewText(child.Name);

        private static CardButton Button(string label, Action click) => WorkEventPresenter.Button(label, click);
    }
}
