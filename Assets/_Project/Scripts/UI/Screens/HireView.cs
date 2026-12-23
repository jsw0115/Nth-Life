using TMPro;
using UnityEngine;

namespace NthLife.UI
{
    /// <summary>
    /// SCR-37 입사: 회사 이름, 직급, 월급, 입사 나이, 학자금 대출 잔액과 [출근하기] (취업 설계 4-5).
    /// </summary>
    public sealed class HireView : ScreenView
    {
        private static readonly TextAlignmentOptions s_center = TextAlignmentOptions.Center;

        [SerializeField] private HudBar _hud;
        [SerializeField] private TextMeshProUGUI _title;
        [SerializeField] private RectTransform _lines;
        [SerializeField] private ClayButton _start;

        /// <summary>값을 보여 줘요. 버튼 동작은 데이터 안의 Action이에요.</summary>
        public void Bind(HireScreenData data)
        {
            _hud.Show(data.Hud);
            _title.text = data.Title;
            Clear(_lines);
            ScreenParts.Celebrate(Ui, _lines, data.Dress);
            for (int i = 0; i < data.Lines.Count; i++)
            {
                TextStyle style = i == 0 ? TextStyle.Heading(20) : TextStyle.Body(14, UiTheme.SubInk);
                Ui.Text(_lines, data.Lines[i], style.Aligned(s_center));
            }

            _start.SetLabel(data.StartLabel);
            _start.OnClick(() => data.Start());
        }

        /// <inheritdoc />
        protected override void Build(UiFactory ui)
        {
            RectTransform column = ScreenColumn(ui);
            _hud = HudBar.Create(ui, column);
            ui.Spacer(column);
            ClayBox card = ui.Box(column, "입사 카드", new BoxStyle(UiTheme.Surface, UiTheme.Ink, 20, 2, 4));
            ui.Column(card, 6, 20, 16).childAlignment = TextAnchor.UpperCenter;
            _title = ui.Text(card.Rect, string.Empty, TextStyle.Heading(26).Aligned(s_center));
            _lines = ui.ColumnNode(card.Rect, "Lines", 4);
            ui.Spacer(column);
            _start = ui.ActionButton(column, string.Empty, ButtonKind.Primary, "company");
        }

        /// <inheritdoc />
        protected override void Wire()
        {
        }
    }
}
