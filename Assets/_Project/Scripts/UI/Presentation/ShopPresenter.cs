using System;
using System.Collections.Generic;
using NthLife.Life;

namespace NthLife.UI
{
    /// <summary>자영업 카드 글자예요 (게시판 13, 결정 655). 직장 카드 창을 같이 써요. 글자는 제안이에요.</summary>
    public static class ShopPresenter
    {
        private static readonly string[] s_kinds = { "분식집", "카페", "공방" };
        private static readonly string[] s_stages = { "작은 가게", "단골집", "2호점", "브랜드" };

        public static string KindName(ShopKind kind) => s_kinds[(int)kind];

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

        public static string ProfitLine(long profit) =>
            profit < 0 ? $"가게 적자 {Money(-profit)}" : $"가게 순이익 {Money(profit)}";

        /// <summary>
        /// 월급날 글자예요: 순이익에서 생활비와 창업 대출을 뺀 실제 증감, 아랫줄은 직장 월급날 글자(salaryText)에서 월급 뒤에
        /// 붙는 주택·생활비 대출과 부모급여예요. 움직인 것이 없으면 비어요.
        /// </summary>
        public static string PayText(ShopMonth month, string salaryText)
        {
            long change = month.Profit - month.Living - month.Installment;
            string pay = change == 0 ? string.Empty
                : (change < 0 ? "가게 −₩" : "가게 +₩") + UiText.Number(Math.Abs(change));
            string bills = salaryText.Substring(UiText.PayFloat(0).Length).TrimStart(' ', '·');
            return pay.Length > 0 && bills.Length > 0 ? pay + "\n" + bills : pay + bills;
        }

        public static string ExpandLine(ShopBooks books, int cost) =>
            $"가게를 넓혔어요 ({StageName(books)}) −₩{UiText.Number(cost)}";

        /// <summary>마무리 화면의 가게 줄이에요.</summary>
        public static string Summary(ShopSession shop) =>
            $"{KindName(shop.Books.Kind)} {StageName(shop.Books)} · 장사 {shop.Books.Years.Count}년";

        public static WorkCardData YearEnd(ShopSession shop, Action confirm) =>
            Card("올해 장사 결산", YearLines(shop), WorkEventPresenter.Button("확인", confirm));

        private static List<string> YearLines(ShopSession shop)
        {
            var lines = new List<string>
            {
                $"{KindName(shop.Books.Kind)} · {StageName(shop.Books)}",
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

        public static WorkCardData Age(ShopSession shop, Action keep, Action sell) => Card("60세가 됐어요",
            new List<string> { "가게를 계속할까요?", $"넘기면 {Money(shop.SalePrice)}을 받고 은퇴해요" },
            WorkEventPresenter.Button("계속하기", keep), WorkEventPresenter.Button("가게 넘기기", sell));

        public static WorkCardData Loss(ShopSession shop, Action keep, Action close) => Card("여섯 달 이어 적자예요",
            new List<string> { $"가게 빚 {Money(shop.Debt)}", "접으면 창업 자금의 30%를 돌려받고 " + AfterClosing(shop) },
            WorkEventPresenter.Button("더 버티기", keep), WorkEventPresenter.Button("가게 접기", close));

        private static string AfterClosing(ShopSession shop) => shop.ClosingRetires ? "은퇴해요" : "다시 취업을 준비해요";

        private static WorkCardData Card(string title, List<string> lines, params CardButton[] buttons) =>
            new WorkCardData
            {
                Title = title, Message = string.Join("\n", lines), Buttons = new List<CardButton>(buttons),
            };

        private static string Money(long won) => UiText.Number(won) + "원";
    }
}
