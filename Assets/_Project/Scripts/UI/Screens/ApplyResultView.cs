using TMPro;
using UnityEngine;

namespace NthLife.UI
{
    /// <summary>
    /// 지원 결과 화면: 코딩 테스트 결과(점수, 합격률 변화, [면접 보기]·[다른 회사 고르기])와 면접 결과(합격·불합격,
    /// 최종 합격률, [다음])가 같이 써요 (취업 설계 4-4).
    /// </summary>
    public sealed class ApplyResultView : ScreenView
    {
        private static readonly TextAlignmentOptions s_center = TextAlignmentOptions.Center;

        [SerializeField] private HudBar _hud;
        [SerializeField] private TextMeshProUGUI _headline;
        [SerializeField] private TextMeshProUGUI _title;
        [SerializeField] private RectTransform _lines;
        [SerializeField] private ClayButton _primary;
        [SerializeField] private ClayButton _secondary;

        /// <summary>값을 보여 줘요. 보조 버튼 글자가 비면 보조 버튼을 감춰요.</summary>
        public void Bind(ApplyResultScreenData data)
        {
            LockInput(); // 시험의 [다음]을 두 번 눌러도 결과를 지나치지 않게요 (게시판 9)
            _hud.Show(data.Hud);
            _headline.text = data.Headline;
            _title.text = data.Title;
            Clear(_lines);
            foreach (string line in data.Lines)
            {
                Ui.Text(_lines, line, TextStyle.Strong(15, UiTheme.SubInk).Aligned(s_center));
            }

            _primary.SetLabel(data.PrimaryLabel);
            _primary.OnClick(Unlocked(data.Primary));
            _secondary.gameObject.SetActive(!string.IsNullOrEmpty(data.SecondaryLabel));
            _secondary.SetLabel(data.SecondaryLabel);
            _secondary.OnClick(Unlocked(data.Secondary));
        }

        /// <inheritdoc />
        protected override void Build(UiFactory ui)
        {
            RectTransform column = ScreenColumn(ui);
            _hud = HudBar.Create(ui, column);
            ui.Spacer(column);
            ClayBox card = ui.Box(column, "결과 카드", new BoxStyle(UiTheme.Surface, UiTheme.Ink, 20, 2, 4));
            ui.Column(card, 6, 20, 16).childAlignment = TextAnchor.UpperCenter;
            _headline = ui.Text(card.Rect, string.Empty, TextStyle.Strong(14, UiTheme.Primary).Aligned(s_center));
            _title = ui.Text(card.Rect, string.Empty, TextStyle.Heading(26).Aligned(s_center));
            _lines = ui.ColumnNode(card.Rect, "Lines", 2);
            ui.Spacer(column);
            _primary = ui.ActionButton(column, string.Empty, ButtonKind.Primary, "company");
            _secondary = ui.ActionButton(column, string.Empty, ButtonKind.Secondary);
        }

        /// <inheritdoc />
        protected override void Wire()
        {
        }
    }
}
