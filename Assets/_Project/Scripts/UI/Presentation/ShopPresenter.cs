using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using NthLife.Gauges;
using NthLife.Life;

namespace NthLife.UI
{
    /// <summary>자영업 카드 글자예요 (게시판 13, 결정 655). 직장 카드 창을 같이 써요. 글자는 제안이에요.</summary>
    public static class ShopPresenter
    {
        private static readonly string[] s_kinds = { "분식집", "카페", "공방" };
        private static readonly string[] s_stages = { "작은 가게", "단골집", "2호점", "브랜드" };

        private static readonly string[] s_spots = { "상가", "골목", "역세권" }; // ShopSpot 차례예요

        public static string KindName(ShopKind kind) => s_kinds[(int)kind];

        public static string SpotName(ShopSpot spot) => s_spots[(int)spot];

        public static string StageName(ShopBooks books) => s_stages[books.Stage];

        public static WorkCardData Pick(long money, Action<ShopKind> open, Action nextYear)
        {
            var buttons = new List<CardButton>();
            var lines = new List<string> { $"가진 돈 {Money(money)}", "창업 자금의 20%를 내고 나머지는 5년 동안 갚아요" };
            foreach (ShopKind kind in (ShopKind[])Enum.GetValues(typeof(ShopKind)))
            {
                ShopKind picked = kind;
                lines.Add($"{KindName(kind)} · 내 돈 {Money(ShopRules.OwnCost(kind))}");
                bool affordable = money >= ShopRules.OwnCost(kind);
                buttons.Add(WorkEventPresenter.Button(KindName(kind), () => open(picked), affordable));
            }

            return new WorkCardData
            {
                Title = "어떤 가게를 열까요?", Message = string.Join("\n", lines), Buttons = buttons,
                Footer = "다음 해로", FooterTap = nextYear,
            };
        }

        /// <summary>가게 종류를 고른 다음의 자리 고르기 카드예요 (결정 701, Ruling R7).</summary>
        public static WorkCardData Spot(Action<ShopSpot> open, Action back)
        {
            var buttons = new List<CardButton>();
            var lines = new List<string>();
            foreach (ShopSpot spot in new[] { ShopSpot.Alley, ShopSpot.Commercial, ShopSpot.Station })
            {
                ShopSpot picked = spot;
                (double sales, double rent) = ShopRules.SpotOf(spot);
                lines.Add($"{SpotName(spot)} · 매출 {Times(sales)}배, 월세 {Times(rent)}배");
                buttons.Add(WorkEventPresenter.Button(SpotName(spot), () => open(picked)));
            }

            return new WorkCardData
            {
                Title = "어디에 열까요?", Message = string.Join("\n", lines), Buttons = buttons,
                Footer = "다시 고를게요", FooterTap = back,
            };
        }

        private static string Times(double value) => value.ToString("0.##", CultureInfo.InvariantCulture);

        /// <summary>
        /// 가게로 가진 돈이 실제 늘거나 준 만큼(cash, 돈 칩과 같아요)이에요. 돈이 안 움직였으면 가게 빚의 증감(debt)을 보여요.
        /// 둘 다 0이면 비어요.
        /// </summary>
        public static string ChangeLine(long cash, long debt)
        {
            long value = cash != 0 ? cash : debt;
            if (value == 0)
            {
                return string.Empty;
            }

            return (cash != 0 ? "가게 " : "가게 빚 ") + (value < 0 ? "−₩" : "+₩") + UiText.Number(Math.Abs(value));
        }

        /// <summary>
        /// 월급날 글자예요: <see cref="ChangeLine"/>, 아랫줄은 직장 월급날 글자(salaryText)에서 월급 뒤에 붙는 주택·생활비
        /// 대출과 부모급여예요. 움직인 것이 없으면 비어요.
        /// </summary>
        public static string PayText(long cash, long debt, string salaryText)
        {
            string pay = ChangeLine(cash, debt);
            string bills = salaryText.Substring(UiText.PayFloat(0).Length).TrimStart(' ', '·');
            return pay.Length > 0 && bills.Length > 0 ? pay + "\n" + bills : pay + bills;
        }

        /// <summary>가게를 넓혔을 때의 소식 줄이에요. 값이 없으면 돈은 안 적어요 (결정 704).</summary>
        public static string ExpandLine(ShopBooks books, int cost) =>
            $"가게를 넓혔어요 ({StageName(books)})" + (cost > 0 ? $" −₩{UiText.Number(cost)}" : string.Empty);

        /// <summary>가게 때문에 예금·주식을 깼을 때의 소식 줄이에요 (결정 702).</summary>
        public static string ReserveLine(long amount) => $"예금·주식 ₩{UiText.Number(amount)}으로 메웠어요";

        /// <summary>마무리 화면의 가게 줄이에요.</summary>
        public static string Summary(ShopSession shop) =>
            $"{KindName(shop.Books.Kind)} {StageName(shop.Books)} · 장사 {shop.Books.Years.Count}년";

        /// <summary>
        /// 한 해 결산 카드예요. 학자금이 남았으면 상환 비율 버튼이 붙어요 (93차 결정 687). enlist가 있으면 [입대하기]가 붙고,
        /// confirm이 null이면 [확인] 없이 입대만 해요 (결정 697). [확인]이 함께 있으면 [입대하기]는 흰 버튼이에요 (결정 707).
        /// </summary>
        public static WorkCardData YearEnd(
            ShopSession shop, Action<int> pickRepay, Action confirm, Action enlist = null)
        {
            List<string> lines = YearLines(shop);
            var buttons = new List<CardButton>();
            AddRepay(shop, pickRepay, lines, buttons);
            if (confirm != null)
            {
                buttons.Add(WorkEventPresenter.Button("확인", confirm));
            }

            if (enlist != null)
            {
                string forced = confirm == null ? "이제 입대를 미룰 수 없어요 · " : string.Empty;
                lines.Add($"{forced}병역 해에는 흑자의 {ShopRules.ServicePercent}%만 받아요");
                CardButton serve = WorkEventPresenter.Button("입대하기", enlist);
                serve.Kind = confirm == null ? ButtonKind.Primary : ButtonKind.Secondary;
                buttons.Add(serve);
            }

            return Card("올해 장사 결산", lines, buttons.ToArray());
        }

        private static void AddRepay(
            ShopSession shop, Action<int> pickRepay, List<string> lines, List<CardButton> buttons)
        {
            if (shop.StudentLoan.Balance <= 0)
            {
                return;
            }

            YearEndReport student = shop.PreviewStudentLoan();
            lines.Add($"학자금 상환 {Money(student.Repaid)} · 남은 {Money(student.LoanLeft)}");
            foreach (int percent in new[] { 5, 10, 20 })
            {
                int picked = percent;
                string label = "상환 " + YearEndView.RepayLabel(percent, shop.RepayPercent);
                buttons.Add(WorkEventPresenter.Button(label, () => pickRepay(picked)));
            }
        }

        private static List<string> YearLines(ShopSession shop)
        {
            var lines = new List<string>
            {
                $"{KindName(shop.Books.Kind)} · {StageName(shop.Books)} · {SpotName(shop.Books.Spot)}",
                $"올해 순이익 {Money(shop.Books.YearProfit)}",
                $"남은 창업 대출 {Money(shop.Startup.Balance)}",
            };
            if (shop.Debt > 0)
            {
                lines.Add($"가게 빚 {Money(shop.Debt)}");
            }

            if (shop.State == ShopState.Closed)
            {
                lines.Add("가게 문을 닫았어요"); // 빚으로 닫히면 따로 뜨는 카드가 없어요
            }

            return lines;
        }

        public static WorkCardData Loss(ShopSession shop, Action keep, Action close) => Card("여섯 달 이어 적자예요",
            new List<string> { $"가게 빚 {Money(shop.Debt)}", "접으면 창업 자금의 30%를 돌려받고 " + AfterClosing(shop) },
            WorkEventPresenter.Button("더 버티기", keep), WorkEventPresenter.Button("가게 접기", close));

        private static string AfterClosing(ShopSession shop) => shop.ClosingRetires ? "은퇴해요" : "다시 취업을 준비해요";

        /// <summary>
        /// 가게 업무함 사건 카드예요 (결정 699·700). later가 있으면 업무함에서 늦게 연 카드라 이로운 값이 절반이고 [나중에]가
        /// 있어요. 돈이 모자라면 [뽑기]가 닫혀요. 글자는 제안이에요.
        /// </summary>
        public static WorkCardData Event(
            WorkEventKind kind, ShopSession shop, Action take, Action pass, Action later = null)
        {
            (int money, GaugeType gauge, int change) = shop.Offer(kind, later != null);
            (string news, string label) = EventWords(kind);
            string cash = (money > 0 ? "+₩" : "−₩") + UiText.Number(Math.Abs(money));
            string message = $"{news}\n{label}: {cash} · {UiText.GaugeName(gauge)} {UiText.Signed(change)}";
            bool can = shop.CanHandle(kind);
            return WorkEventPresenter.EventCard(kind, message, later,
                WorkEventPresenter.Button(can ? label : label + " 불가 · 돈 부족", take, can),
                WorkEventPresenter.Button("넘기기", pass));
        }

        private static (string news, string label) EventWords(WorkEventKind kind)
        {
            switch (kind)
            {
                case WorkEventKind.GroupGuests: return ("단체 손님이 예약하고 싶대요", "받기");
                case WorkEventKind.SupplyPrice: return ("재료값이 올랐어요", "새 거래처 찾기");
                default: return ("아르바이트를 하고 싶다는 사람이 왔어요", "뽑기");
            }
        }

        /// <summary>
        /// 가게 업무함 카드예요 (직장 업무함과 같아요). 해가 끝났으면 [모두 정리], 해 중간이면 [닫기]예요. 한 해에 6건뿐이라 다
        /// 보여요.
        /// </summary>
        public static WorkCardData Inbox(
            WorkInbox inbox, bool yearEnd, Action<InboxItem> open, Action clear, Action close)
        {
            List<CardButton> buttons = inbox.Items
                .Select(item => WorkEventPresenter.Button(UiText.InboxItemLabel(item), () => open(item))).ToList();
            buttons.Add(yearEnd
                ? WorkEventPresenter.Button("모두 정리", clear) : WorkEventPresenter.Button("닫기", close));
            var lines = new List<string> { "늦게 해도 돼요. 보상만 절반이고 벌점은 없어요" };
            return Card(yearEnd ? "올해 남은 일" : "업무함", lines, buttons.ToArray());
        }

        private static WorkCardData Card(string title, List<string> lines, params CardButton[] buttons) =>
            new WorkCardData
            {
                Title = title, Message = string.Join("\n", lines), Buttons = new List<CardButton>(buttons),
            };

        private static string Money(long won) => UiText.Number(won) + "원";
    }
}
