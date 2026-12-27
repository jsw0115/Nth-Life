using System;
using System.Collections.Generic;
using System.Linq;
using NthLife.Characters;
using NthLife.Gauges;
using NthLife.Life;

namespace NthLife.UI
{
    /// <summary>오늘 한 일을 화면에 넘기는 값이에요. 버튼 동작이 null이면 그 버튼이 없어요.</summary>
    public sealed class DailyPageData
    {
        /// <summary>출근 도장·선택·업무 처리를 했는지.</summary>
        public bool Stamped, Choice, Work;
        /// <summary>환생석을 받았는지.</summary>
        public bool Paid;
        /// <summary>회사에 다니는지. 점심과 퇴근길 줄은 이때만 있어요.</summary>
        public bool Employed;
        /// <summary>오늘 점심·퇴근길이 남았는지.</summary>
        public bool LunchLeft, CommuteLeft;
        /// <summary>[환생석 받기]·[점심 룰렛]·[퇴근길].</summary>
        public Action Claim, Lunch, Commute;
    }

    /// <summary>
    /// 오늘의 업무 지시(SCR-27)·점심 메뉴 룰렛(POP-16)·퇴근길(SCR-28) 글자예요 (결정 226~230·751). 핸드폰에서 열어요.
    /// 문구는 제안이에요.
    /// </summary>
    public static class DailyPresenter
    {
        /// <summary>핸드폰 버튼과 화면 제목.</summary>
        public const string Title = "오늘의 업무 지시";

        private const string Dot = " · ";

        private static readonly string[] s_menus = { "김치찌개", "돈가스", "샐러드", "국밥" };
        private static readonly string[] s_stops = { "편의점", "치킨집·포장마차", "헬스장", "학원" };

        /// <summary>저장할 수 없으면(data가 null) 안내 한 줄만 있어요.</summary>
        public static PhonePage Page(DailyPageData data)
        {
            var page = new PhonePage { Title = Title };
            if (data == null)
            {
                page.Lines.Add("지금은 할 수 없어요");
                return page;
            }

            page.Lines.Add(Quest("출근 도장", data.Stamped));
            page.Lines.Add(Quest("선택 1번", data.Choice));
            page.Lines.Add(Quest("업무 처리 (회사·가게·학교 사건)", data.Work));
            page.Lines.Add(data.Paid ? $"환생석 {DailyPlan.QuestStones}개를 받았어요. 내일 새로 시작해요"
                : $"셋 다 하면 환생석 {DailyPlan.QuestStones}개를 받아요");
            AddButton(page, $"환생석 {DailyPlan.QuestStones}개 받기", data.Claim, ButtonKind.Primary);
            if (data.Employed)
            {
                AddOnce(page, "점심 룰렛", data.LunchLeft, data.Lunch);
                AddOnce(page, "퇴근길", data.CommuteLeft, data.Commute);
            }

            return page;
        }

        /// <summary>핸드폰 첫 화면에 붙일 수예요: 받을 환생석과 열 수 있는 점심·퇴근길이에요.</summary>
        public static int Count(DailyPageData data) =>
            data == null ? 0 : new[] { data.Claim, data.Lunch, data.Commute }.Count(action => action != null);

        /// <summary>점심 룰렛 카드: 메뉴 넷과 [돌리기].</summary>
        public static WorkCardData Lunch(Action spin, Action close)
        {
            IEnumerable<string> menus = s_menus.Select((menu, i) => $"{menu} {LunchEffect((LunchMenu)i)}");
            return Card("점심 메뉴 룰렛", string.Join("\n", menus) + "\n하루에 한 번 돌려요",
                WorkEventPresenter.Button("돌리기", spin), Close(close));
        }

        /// <summary>나온 점심이에요.</summary>
        public static WorkCardData LunchResult(LunchMenu menu, Action ok) =>
            Card($"오늘 점심은 {s_menus[(int)menu]}", LunchEffect(menu), WorkEventPresenter.Button("확인", ok));

        /// <summary>퇴근길 카드: 이동 수단, 들를 곳 넷, [바로 집으로].</summary>
        public static WorkCardData Commute(WorkSession work, long money, Action<CommuteStop> pick, Action home)
        {
            var buttons = new List<CardButton>();
            for (int i = 0; i < s_stops.Length; i++)
            {
                var stop = (CommuteStop)i;
                CardButton button = WorkEventPresenter.Button(
                    $"{s_stops[i]} {CommuteRules.CostOf(stop) / 10_000}만 원{Dot}{StopEffect(stop)}", () => pick(stop));
                button.Enabled = work.CanStopBy(stop);
                buttons.Add(button);
            }

            buttons.Add(Close(home, "바로 집으로"));
            string way = UiText.CommuteName(work.Commute);
            string note = work.ExamBoost > 0
                ? $"\n학원 점수 {Signed(work.ExamBoost)}점은 다음 승진 시험에 더해요" : string.Empty;
            return Card("퇴근길", $"오늘은 {way}로 퇴근해요{Dot}지금 돈 {UiText.Won(money)}\n하루에 한 곳만 들러요{note}",
                buttons.ToArray());
        }

        /// <summary>들른 곳의 효과와 퇴근길에 생긴 일이에요. 상사 전화면 [전화 받기]로 야근 카드가 떠요.</summary>
        public static WorkCardData CommuteResult(CommuteStop stop, CommuteEvent met, Action ok)
        {
            string happened = met switch
            {
                CommuteEvent.PackedTrain => $"\n지하철을 탔더니 지옥철이에요{Dot}멘탈 {Signed(-CommuteRules.EventMental)}",
                CommuteEvent.Sunset => $"\n노을을 보며 걸었어요{Dot}멘탈 {Signed(CommuteRules.EventMental)}",
                CommuteEvent.BossCall => "\n상사에게서 전화가 왔어요",
                _ => string.Empty,
            };
            return Card($"{s_stops[(int)stop]}에 들렀어요", StopEffect(stop) + happened,
                WorkEventPresenter.Button(met == CommuteEvent.BossCall ? "전화 받기" : "확인", ok));
        }

        /// <summary>퀘스트 환생석을 받은 카드예요.</summary>
        public static WorkCardData Claimed(int stones, Action ok) =>
            Card($"환생석 {DailyPlan.QuestStones}개를 받았어요", $"지금 환생석 {stones}개",
                WorkEventPresenter.Button("확인", ok));

        private static string LunchEffect(LunchMenu menu) => menu switch
        {
            LunchMenu.KimchiStew => Part(GaugeType.Stamina, CommuteRules.LunchBody),
            LunchMenu.PorkCutlet => $"실적 {Signed(CommuteRules.LunchPerformance)}",
            LunchMenu.Salad => Part(GaugeType.Health, CommuteRules.LunchBody),
            _ => Part(GaugeType.Mental, CommuteRules.LunchBody),
        };

        private static string StopEffect(CommuteStop stop)
        {
            if (stop == CommuteStop.Academy)
            {
                return $"다음 승진 시험 {Signed(CommuteRules.AcademyExam)}점";
            }

            (int stamina, int mental, int health) = CommuteRules.BodyOf(stop);
            var parts = new[]
            {
                (GaugeType.Stamina, stamina), (GaugeType.Mental, mental), (GaugeType.Health, health),
            };
            return string.Join(Dot, parts.Where(p => p.Item2 != 0).Select(p => Part(p.Item1, p.Item2)));
        }

        private static string Part(GaugeType type, int value) => $"{UiText.GaugeName(type)} {Signed(value)}";

        private static string Signed(int value) => UiText.Signed(value);

        private static string Quest(string name, bool done) => name + Dot + (done ? "했어요" : "아직이에요");

        private static void AddOnce(PhonePage page, string name, bool left, Action open)
        {
            if (open == null)
            {
                page.Lines.Add(name + Dot + (left ? "지금은 갈 수 없어요" : "오늘은 했어요"));
                return;
            }

            AddButton(page, name, open, ButtonKind.Secondary);
        }

        private static void AddButton(PhonePage page, string label, Action click, ButtonKind kind)
        {
            if (click != null)
            {
                page.Button(label, click, kind);
            }
        }

        private static CardButton Close(Action close, string label = "닫기") =>
            new CardButton { Label = label, Click = close, Kind = ButtonKind.Secondary };

        private static WorkCardData Card(string title, string message, params CardButton[] buttons) =>
            new WorkCardData { Title = title, Message = message, Buttons = buttons.ToList() };
    }
}
