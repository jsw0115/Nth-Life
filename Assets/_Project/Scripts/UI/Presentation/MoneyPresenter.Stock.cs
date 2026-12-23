using System.Collections.Generic;
using NthLife.Life;

namespace NthLife.UI
{
    /// <summary>
    /// [돈] 메뉴 주식 탭 줄이에요: 업종 5줄(기업 버튼 2개씩), 고른 기업과 그래프, 사고팔기, 경제 신문 = 8줄
    /// (구현계획_돈메뉴 M7·M8·M12·M13, SB-11-2). 글자는 모두 초안이에요.
    /// </summary>
    public sealed partial class MoneyPresenter
    {
        private const int SectorCount = 5;

        private static readonly long[] s_buySteps = { 100_000L, 1_000_000L, 10_000_000L };

        private void StockRows(MoneyMenuData data, MoneyActions a)
        {
            for (int sector = 0; sector < SectorCount; sector++)
            {
                data.Rows.Add(SectorRow((StockSector)sector, a));
            }

            data.Rows.Add(SelectedRow());
            data.Rows.Add(TradeRow(a));
            data.Rows.Add(NewspaperRow(a));
            data.Notice = StockNotice;
        }

        private MoneyRow SectorRow(StockSector sector, MoneyActions a)
        {
            var buttons = new List<CardButton>();
            for (int i = 0; i < _finance.Market.Stocks.Count; i++)
            {
                if (_finance.Market.Stocks[i].Sector == sector)
                {
                    buttons.Add(StockButton(i, a));
                }
            }

            MoneyRow row = Row(UiText.SectorName(sector), buttons.ToArray());
            row.Inline = true;
            return row;
        }

        // "반짝랩스 10,500원 ▲5% · 3주" (안 가진 기업은 주 수 없이).
        private CardButton StockButton(int i, MoneyActions a)
        {
            StockMarket market = _finance.Market;
            long price = market.Price(i);
            string change = UiText.Change(price, market.StartPrice(i));
            string label = $"{market.Stocks[i].Name} {UiText.Number(price)}원 {change}";
            if (market.Shares(i) > 0)
            {
                label += $" · {UiText.Number(market.Shares(i))}주";
            }

            // 고른 기업은 컨트롤러가 Guarded 안에서 바꿔요 (둘이 어긋나지 않게).
            CardButton button = WorkEventPresenter.Button(label, () => a.Select(i));
            button.Selected = i == SelectedStock;
            return button;
        }

        // 고른 기업의 지금 가격·가진 주·평가액 글자와 달말 가격 그래프 (처음 가격부터 지금 달까지).
        private MoneyRow SelectedRow()
        {
            StockMarket market = _finance.Market;
            int i = SelectedStock;
            long price = market.Price(i);
            var bars = new long[market.Month + 1];
            for (int month = 0; month < bars.Length; month++)
            {
                bars[month] = market.PriceAt(i, month);
            }

            string text = $"{market.Stocks[i].Name} {UiText.Number(price)}원 · {UiText.Number(market.Shares(i))}주 · "
                + $"평가 {UiText.Number(market.Shares(i) * price)}원";
            if (bars.Length < 2)
            {
                return new MoneyRow { Text = text + "\n그래프는 다음 달부터 나와요" }; // 막대 하나는 안 보여요 (게시판 57)
            }

            return new MoneyRow { Text = text, Bars = bars };
        }

        // [10만][100만][1,000만 사기] 1주도 못 사면 꺼짐, [절반 팔기][모두 팔기] 가진 주가 없으면 꺼짐 (M13).
        private MoneyRow TradeRow(MoneyActions a)
        {
            long price = _finance.Market.Price(SelectedStock);
            var buttons = new List<CardButton>();
            foreach (long step in s_buySteps)
            {
                long amount = step;
                bool can = System.Math.Min(amount, _school.Money) >= price;
                buttons.Add(Gated($"{Man(amount)} 사기", () => a.Buy(amount), can));
            }

            bool held = _finance.Market.Shares(SelectedStock) > 0;
            buttons.Add(WorkEventPresenter.Button("절반 팔기", () => a.SellHalfOrAll(false), held));
            buttons.Add(WorkEventPresenter.Button("모두 팔기", () => a.SellHalfOrAll(true), held));
            return Row(string.Empty, buttons.ToArray());
        }

        // 신문값을 낸 해에는 올해 힌트(HINT-01 모양), 켰지만 아직 안 냈으면 배달 안내, 끄면 소개. 힌트는 60%만 맞아요
        // (M12, 결정 424: 켜기만 해서 공짜로 보지 못하게 월급날에 한 번 낸 뒤부터 보여 줘요).
        private MoneyRow NewspaperRow(MoneyActions a)
        {
            bool on = _finance.Newspaper;
            string text = on ? NewspaperText() : $"경제 신문 · 월 {UiText.Number(FinanceRules.NewspaperFee)}원 · 업종 힌트를 줘요";
            return Row(text, Gated(on ? "구독 끊기" : "구독하기", () => a.Newspaper(!on)));
        }

        private string NewspaperText() => _finance.NewspaperPaid ? HintText() : "다음 월급날부터 신문이 와요"; // 제안

        private string HintText()
        {
            StockHint hint = _finance.Market.Hint;
            string mood = hint.Up ? "밝게" : "어둡게";
            return $"전문가들은 내년 {UiText.SectorName(hint.Sector)} 업종을 {mood} 보고 있어요. (항상 맞지는 않아요)";
        }
    }
}
