using System;
using TMPro;
using UnityEngine;

namespace NthLife.UI
{
    /// <summary>
    /// 입학 결과: 합격한 대학과 전공(또는 진학 안 함) (수능·대학 입학 설계 4-1).
    /// </summary>
    public sealed class EnrollResultView : ScreenView
    {
        private static readonly TextAlignmentOptions s_center = TextAlignmentOptions.Center;

        [SerializeField] private HudBar _hud;
        [SerializeField] private TextMeshProUGUI _headline;
        [SerializeField] private TextMeshProUGUI _title;
        [SerializeField] private RectTransform _lines;
        [SerializeField] private ClayButton _next;

        /// <summary>[다음]을 눌렀을 때.</summary>
        public event Action NextPressed;

        /// <summary>
        /// 값을 보여 줘요.
        /// </summary>
        public void Bind(EnrollResultScreenData data)
        {
            _hud.Show(data.Hud);
            _headline.text = data.Headline;
            _title.text = data.Title;
            _next.SetLabel("다음"); // 게시판 16
            Clear(_lines);
            ScreenParts.Celebrate(Ui, _lines, data.Dress);
            foreach (string line in data.Lines)
            {
                Ui.Text(_lines, line, TextStyle.Body(13, UiTheme.SubInk).Aligned(s_center));
            }
        }

        /// <inheritdoc />
        protected override void Build(UiFactory ui)
        {
            RectTransform column = ScreenColumn(ui);
            _hud = HudBar.Create(ui, column);
            ui.Spacer(column);
            ClayBox card = ui.Box(column, "입학 카드", new BoxStyle(UiTheme.Surface, UiTheme.Ink, 20, 2, 4));
            ui.Column(card, 6, 20, 16).childAlignment = TextAnchor.UpperCenter;
            _headline = ui.Text(card.Rect, string.Empty, TextStyle.Strong(14, UiTheme.Primary).Aligned(s_center));
            _title = ui.Text(card.Rect, string.Empty, TextStyle.Heading(26).Aligned(s_center));
            _lines = ui.ColumnNode(card.Rect, "Lines", 2);
            ui.Spacer(column);
            _next = ui.ActionButton(column, "다음", ButtonKind.Primary, "school");
        }

        /// <inheritdoc />
        protected override void Wire()
        {
            _next.OnClick(() => NextPressed?.Invoke());
        }
    }
}
