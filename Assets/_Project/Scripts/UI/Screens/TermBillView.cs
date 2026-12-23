using System;
using TMPro;
using UnityEngine;

namespace NthLife.UI
{
    /// <summary>
    /// 학기가 시작될 때 등록금을 내는 화면이에요 (대학 4년 설계 4-4). 등록금, 국가장학금, 낼 돈을 보여 주고,
    /// 대출이나 현금으로 내고, 생활비 대출을 더 받을지 골라요.
    /// </summary>
    public sealed class TermBillView : ScreenView
    {
        [SerializeField] private HudBar _hud;
        [SerializeField] private TextMeshProUGUI _title;
        [SerializeField] private RectTransform _lines;
        [SerializeField] private TextMeshProUGUI _notice;
        [SerializeField] private TextMeshProUGUI _livingState;
        [SerializeField] private ClayButton _living;
        [SerializeField] private ClayButton _loan;
        [SerializeField] private ClayButton _cash;
        private bool _takeLiving;
        private string _loanNote = string.Empty;

        /// <summary>
        /// 값을 보여 줘요. 생활비 대출 토글은 꺼진 채로 시작해요.
        /// </summary>
        public void Bind(TermBillScreenData data)
        {
            _hud.Show(data.Hud);
            _title.text = data.Title;
            Clear(_lines);
            foreach (BillLine line in data.Lines)
            {
                Row(line);
            }

            _notice.text = data.CashNotice;
            _notice.gameObject.SetActive(!string.IsNullOrEmpty(data.CashNotice));
            _takeLiving = false;
            _loanNote = data.LoanNote;
            ShowLiving();
            _living.SetLabel(data.LivingLabel);
            _living.OnClick(() =>
            {
                _takeLiving = !_takeLiving;
                _living.SetLabel(_takeLiving ? data.LivingOffLabel : data.LivingLabel);
                ShowLiving();
            });
            BindPayment(data);
        }

        // 현금이 넉넉하면 현금이 주요(위) 버튼이에요. 모자라면 대출이 주요이고, 가진 돈이 있으면 섞어 낼 수 있어요 (게시판 21).
        private void BindPayment(TermBillScreenData data)
        {
            bool cashFirst = data.CashOk;
            Payment(_loan, cashFirst ? data.CashLabel : data.LoanLabel, () => data.Settle(!cashFirst, _takeLiving));
            _cash.gameObject.SetActive(!string.IsNullOrEmpty(data.LoanLabel)); // 낼 돈이 없으면 버튼 하나예요
            if (cashFirst)
            {
                Payment(_cash, data.LoanLabel, () => data.Settle(true, _takeLiving));
                return;
            }

            bool mix = !string.IsNullOrEmpty(data.MixLabel);
            Payment(_cash, mix ? data.MixLabel : data.CashLabel, () => data.Mix(_takeLiving));
            _cash.SetInteractable(mix);
        }

        private static void Payment(ClayButton button, string label, Action pay)
        {
            button.SetLabel(label);
            button.SetInteractable(true);
            button.OnClick(pay);
        }

        /// <inheritdoc />
        protected override void Build(UiFactory ui)
        {
            RectTransform column = ScreenColumn(ui);
            _hud = HudBar.Create(ui, column);
            _title = ui.Text(column, string.Empty, TextStyle.Heading(24));
            ClayBox card = ui.Card(column, "등록금", 8);
            ScreenParts.CardHeader(ui, card.Rect, "이번 학기");
            _lines = ui.ColumnNode(card.Rect, "Lines", 6);
            _notice = ui.Text(column, string.Empty, TextStyle.Strong(12, UiTheme.DangerInk));
            _livingState = ui.Text(column, string.Empty, TextStyle.Body(11, UiTheme.Muted));
            _living = ui.ActionButton(column, string.Empty, ButtonKind.Secondary);
            ui.Spacer(column);
            _loan = ui.ActionButton(column, string.Empty, ButtonKind.Primary, "check");
            _cash = ui.ActionButton(column, string.Empty, ButtonKind.Secondary);
        }

        /// <inheritdoc />
        protected override void Wire()
        {
        }

        private void ShowLiving()
        {
            string living = _takeLiving ? "지금: 생활비 대출을 받아요" : "지금: 생활비 대출을 받지 않아요";
            _livingState.text = _loanNote.Length > 0 ? $"{living}\n{_loanNote}" : living;
        }

        private void Row(BillLine line)
        {
            RectTransform row = Ui.RowNode(_lines, line.Name, 6);
            Ui.Text(row, line.Name, TextStyle.Body(14, UiTheme.SubInk));
            Ui.Spacer(row);
            Ui.Text(row, line.Text, TextStyle.Strong(15, UiTheme.Ink));
        }
    }
}
