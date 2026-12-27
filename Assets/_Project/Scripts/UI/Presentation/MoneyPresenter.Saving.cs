using System.Collections.Generic;
using System.Globalization;
using NthLife.Life;

namespace NthLife.UI
{
    /// <summary>
    /// [돈] 메뉴 예금·적금 탭 줄이에요: 예금 넣기·빼기, 청년미래적금 가입·해지 (구현계획_돈메뉴 M4·M5·M6, 결정 141·354).
    /// 글자는 모두 초안이에요.
    /// </summary>
    public sealed partial class MoneyPresenter
    {
        private const string SavingNotice = "이자는 연말에 한꺼번에 들어와요 · 적금은 해지하면 기여금이 없어요\n"
            + UiText.PolicyNotice;

        private static readonly long[] s_depositSteps = { 100_000L, 1_000_000L, 10_000_000L };

        private void SavingRows(MoneyMenuData data, MoneyActions a)
        {
            long balance = _finance.Deposit.Balance;
            string rate = (FinanceRules.DepositRate * 100).ToString("0.0", CultureInfo.InvariantCulture);
            data.Rows.Add(Row($"예금 {UiText.Number(balance)}원 · 연 {rate}%", PutButtons(a)));
            data.Rows.Add(Row(string.Empty, TakeButtons(a, balance)));
            data.Rows.Add(SavingRow(a));
            if (_finance.Saving.Joined)
            {
                data.Rows.Add(Row(BonusText(_finance.Saving.Monthly)));
            }

            data.Notice = SavingNotice;
        }

        private CardButton[] PutButtons(MoneyActions a)
        {
            var buttons = new CardButton[s_depositSteps.Length];
            for (int i = 0; i < buttons.Length; i++)
            {
                long amount = s_depositSteps[i];
                string label = $"{Man(amount)} 넣기";
                buttons[i] = Gated(label, () => a.Put(amount), _school.Money >= amount);
            }

            return buttons;
        }

        private CardButton[] TakeButtons(MoneyActions a, long balance)
        {
            return new[]
            {
                WorkEventPresenter.Button($"{Man(s_depositSteps[0])} 빼기", () => a.Take(s_depositSteps[0]),
                    balance >= s_depositSteps[0]),
                WorkEventPresenter.Button($"{Man(s_depositSteps[1])} 빼기", () => a.Take(s_depositSteps[1]),
                    balance >= s_depositSteps[1]),
                WorkEventPresenter.Button("모두 빼기", () => a.Take(_finance.Deposit.Balance), balance > 0),
            };
        }

        // 들어 있으면 진행과 [해지], 아니면 안내와 월 납입액 버튼 5개 (들 수 없으면 모두 꺼져요).
        private MoneyRow SavingRow(MoneyActions a)
        {
            YouthSaving saving = _finance.Saving;
            if (saving.Joined)
            {
                string paid = UiText.Number(saving.Paid);
                string text = $"적금 {saving.MonthsPaid}/{FinanceRules.SavingMonths}달 · 넣은 돈 {paid}원";
                return Row(text, Gated("해지", () => a.Cancel()));
            }

            bool can = YouthSaving.CanJoin(_school.Age, saving.Used);
            var buttons = new List<CardButton>();
            int step = FinanceRules.SavingStep;
            for (int monthly = step; monthly <= FinanceRules.SavingMax; monthly += step)
            {
                int amount = monthly;
                buttons.Add(Gated($"월 {Man(amount)}", () => a.Join(amount), can));
            }

            return Row(JoinText(saving.Used), buttons.ToArray());
        }

        private string JoinText(bool used)
        {
            if (used)
            {
                return "청년미래적금은 한 번만 들 수 있어요";
            }

            if (_school.Age < FinanceRules.SavingMinAge)
            {
                return $"청년미래적금은 {FinanceRules.SavingMinAge}세부터 들 수 있어요 {UiText.BaseYear}";
            }

            return _school.Age > FinanceRules.SavingMaxAge
                ? $"청년미래적금은 {FinanceRules.SavingMaxAge}세까지 들 수 있어요 {UiText.BaseYear}"
                // 기간은 제도 값이고 기여금 비율은 게임이 고른 값이라(6~12% 가운데) 기준일은 기간 뒤에 붙여요.
                : $"청년미래적금 · {FinanceRules.SavingMonths}달 {UiText.BaseYear} · 만기에 기여금 "
                    + $"{FinanceRules.SavingBonusPercent}%";
        }

        private static string BonusText(int monthly)
        {
            long bonus = (long)monthly * FinanceRules.SavingMonths * FinanceRules.SavingBonusPercent / 100;
            return $"월 {UiText.Number(monthly)}원 · 만기 기여금 +{UiText.Number(bonus)}원";
        }
    }
}
