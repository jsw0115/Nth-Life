using NthLife.Life;

namespace NthLife.UI
{
    /// <summary>[돈] 메뉴 복권 탭 줄이에요 (구현계획_돈메뉴 M15, 결정 140·153, 콘텐츠 목록 LOTTO-01).</summary>
    public sealed partial class MoneyPresenter
    {
        private const string LottoNotice = "게임 속 복권은 실제 복권과 관계없어요. 1등 당첨 확률은 100만 분의 1이에요.";

        // 첫 줄은 장 값과 이번 달 산 장 수와 [1장 사기](자동 구매는 없어요), 다음 넷은 등수·상금·확률이에요.
        private void LotteryRows(MoneyMenuData data, MoneyActions a)
        {
            LotteryBox box = _finance.Lottery;
            int minAge = FinanceRules.LotteryMinAge;
            string young = _school.Age < minAge ? $" · {minAge}세부터" : string.Empty;
            string text = $"1장 {UiText.Number(FinanceRules.TicketPrice)}원 · "
                + $"이번 달 {box.BoughtThisMonth} / {FinanceRules.TicketsPerMonth}장{young}";
            bool can = box.CanBuy(_school.Age, _school.Money);
            data.Rows.Add(Row(text, WorkEventPresenter.Button("1장 사기", () => a.Ticket(), can)));
            for (int i = 0; i < FinanceRules.RankOdds.Length; i++)
            {
                string prize = UiText.Number(FinanceRules.RankPrize[i]);
                data.Rows.Add(Row($"{i + 1}등 {prize}원 · {UiText.OneIn(FinanceRules.RankOdds[i])}"));
            }

            data.Notice = LottoNotice;
        }
    }
}
