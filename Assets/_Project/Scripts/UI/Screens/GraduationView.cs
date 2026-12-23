using TMPro;
using UnityEngine;

namespace NthLife.UI
{
    /// <summary>
    /// 대학 졸업 화면이에요 (대학 4년 설계 4-6). 대학·전공·휴학·학자금 대출·연애를 보여 주고, 병역이 남은 남성에게는
    /// [병역 가기]도 보여 줘요. [졸업하기]는 병역 전에도 눌러요 (취업 구현 계획 R3).
    /// </summary>
    public sealed class GraduationView : ScreenView
    {
        private static readonly TextAlignmentOptions s_center = TextAlignmentOptions.Center;

        [SerializeField] private HudBar _hud;
        [SerializeField] private TextMeshProUGUI _title;
        [SerializeField] private RectTransform _lines;
        [SerializeField] private TextMeshProUGUI _military;
        [SerializeField] private ClayButton _serve;
        [SerializeField] private ClayButton _finish;

        /// <summary>
        /// 값을 보여 줘요. 버튼 동작은 데이터 안의 Action이에요.
        /// </summary>
        public void Bind(GraduationScreenData data)
        {
            _hud.Show(data.Hud);
            _title.text = data.Title;
            Clear(_lines);
            ScreenParts.Celebrate(Ui, _lines, data.Dress);
            foreach (string line in data.Lines)
            {
                Ui.Text(_lines, line, TextStyle.Body(14, UiTheme.SubInk).Aligned(s_center));
            }

            _military.text = data.MilitaryText;
            _military.gameObject.SetActive(data.NeedsMilitary);
            _serve.gameObject.SetActive(data.NeedsMilitary);
            _serve.SetLabel(data.ServeLabel);
            _serve.OnClick(() => data.Serve());
            _finish.SetLabel(data.FinishLabel);
            _finish.SetInteractable(data.CanFinish);
            _finish.OnClick(() => data.Finish());
        }

        /// <inheritdoc />
        protected override void Build(UiFactory ui)
        {
            RectTransform column = ScreenColumn(ui);
            _hud = HudBar.Create(ui, column);
            ui.Spacer(column);
            ClayBox card = ui.Box(column, "졸업 카드", new BoxStyle(UiTheme.Surface, UiTheme.Ink, 20, 2, 4));
            ui.Column(card, 6, 20, 16).childAlignment = TextAnchor.UpperCenter;
            _title = ui.Text(card.Rect, string.Empty, TextStyle.Heading(26).Aligned(s_center));
            _lines = ui.ColumnNode(card.Rect, "Lines", 4);
            _military = ui.Text(card.Rect, string.Empty, TextStyle.Strong(13, UiTheme.DangerInk).Aligned(s_center));
            ui.Spacer(column);
            _serve = ui.ActionButton(column, string.Empty, ButtonKind.Secondary);
            _finish = ui.ActionButton(column, string.Empty, ButtonKind.Primary, "school");
        }

        /// <inheritdoc />
        protected override void Wire()
        {
        }
    }
}
