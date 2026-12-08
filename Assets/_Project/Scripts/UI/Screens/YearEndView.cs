using TMPro;
using UnityEngine;

namespace NthLife.UI
{
    /// <summary>
    /// 직장 연말 결산 카드: 성과급, 승진, 직장 학습, 학자금, 한 해 돈 줄과 학자금 상환 비율 [5%][10%][20%], [확인]
    /// (직장 뼈대 설계 3-5). 학자금 빚이 없으면 상환 비율 버튼은 감춰요.
    /// </summary>
    public sealed class YearEndView : ScreenView
    {
        private static readonly int[] s_percents = { 5, 10, 20 };
        private static readonly TextAlignmentOptions s_center = TextAlignmentOptions.Center;

        [SerializeField] private HudBar _hud;
        [SerializeField] private TextMeshProUGUI _title;
        [SerializeField] private RectTransform _lines;
        [SerializeField] private RectTransform _repay;
        [SerializeField] private ClayButton[] _repayButtons;
        [SerializeField] private ClayButton _confirm;

        /// <summary>값을 보여 줘요. 버튼 동작은 데이터 안의 Action이에요.</summary>
        public void Bind(YearEndScreenData data)
        {
            _hud.Show(data.Hud);
            _title.text = data.Title;
            Clear(_lines);
            foreach (string line in data.Lines)
            {
                Ui.Text(_lines, line, TextStyle.Body(14, UiTheme.Ink).Aligned(s_center));
            }

            _repay.gameObject.SetActive(data.ShowRepay);
            for (int i = 0; i < s_percents.Length; i++)
            {
                BindRepay(_repayButtons[i], s_percents[i], data);
            }

            _confirm.SetLabel("확인");
            _confirm.OnClick(() => data.Confirm());
        }

        /// <summary>상환 비율 버튼 글자 ("10%", 고른 것은 "✓ 10%").</summary>
        public static string RepayLabel(int percent, int chosen) => percent == chosen ? $"✓ {percent}%" : $"{percent}%";

        /// <inheritdoc />
        protected override void Build(UiFactory ui)
        {
            RectTransform column = ScreenColumn(ui);
            _hud = HudBar.Create(ui, column);
            ui.Spacer(column);
            ClayBox card = ui.Box(column, "결산 카드", new BoxStyle(UiTheme.Surface, UiTheme.Ink, 20, 2, 4));
            ui.Column(card, 6, 20, 16).childAlignment = TextAnchor.UpperCenter;
            _title = ui.Text(card.Rect, string.Empty, TextStyle.Heading(26).Aligned(s_center));
            _lines = ui.ColumnNode(card.Rect, "Lines", 6);
            _repay = ui.ColumnNode(column, "상환 비율", 6);
            ui.Text(_repay, "학자금은 연봉의 몇 %를 갚을까요?", TextStyle.Body(12, UiTheme.Muted).Aligned(s_center));
            RectTransform row = ui.RowNode(_repay, "Percents", 8);
            _repayButtons = new ClayButton[s_percents.Length];
            for (int i = 0; i < _repayButtons.Length; i++)
            {
                _repayButtons[i] = ui.ActionButton(row, string.Empty, ButtonKind.Secondary);
                UiFactory.Flex(_repayButtons[i], 1f, 0f);
            }

            ui.Spacer(column);
            _confirm = ui.ActionButton(column, string.Empty, ButtonKind.Primary, "check");
        }

        /// <inheritdoc />
        protected override void Wire()
        {
        }

        private static void BindRepay(ClayButton button, int percent, YearEndScreenData data)
        {
            button.SetLabel(RepayLabel(percent, data.RepayPercent));
            button.OnClick(() => data.PickRepay(percent));
        }
    }
}
