using System;
using TMPro;
using UnityEngine;

namespace NthLife.UI
{
    /// <summary>
    /// 수능 결과: 영역 4개, 점수, 등급과 정정당당 문구 (화면 명세 SCR-12).
    /// </summary>
    public sealed class ExamResultView : ScreenView
    {
        private static readonly TextAlignmentOptions s_center = TextAlignmentOptions.Center;

        [SerializeField] private HudBar _hud;
        [SerializeField] private TextMeshProUGUI _notice;
        [SerializeField] private TextMeshProUGUI _track;
        [SerializeField] private TextMeshProUGUI _grade;
        [SerializeField] private TextMeshProUGUI _score;
        [SerializeField] private TextMeshProUGUI _cuts;
        [SerializeField] private TextMeshProUGUI _practical;
        [SerializeField] private TextMeshProUGUI _growth;
        [SerializeField] private TextMeshProUGUI _rival;
        [SerializeField] private RectTransform _areas;
        [SerializeField] private ClayButton _next;

        /// <summary>[전공·대학 고르기]를 눌렀을 때.</summary>
        public event Action NextPressed;

        /// <summary>
        /// 값을 보여 줘요.
        /// </summary>
        public void Bind(ExamResultScreenData data)
        {
            _hud.Show(data.Hud);
            _notice.text = data.Notice;
            _track.text = $"{data.TrackName} 준비";
            _grade.text = data.Grade;
            _score.text = data.ScoreText;
            _cuts.text = data.CutText;
            ShowLine(_practical, data.PracticalText);
            ShowLine(_growth, data.GrowthText);
            ShowLine(_rival, data.RivalText);
            Clear(_areas);
            foreach (ExamAreaLine area in data.Areas)
            {
                AreaRow(area);
            }
        }

        /// <inheritdoc />
        protected override void Build(UiFactory ui)
        {
            RectTransform column = ScreenColumn(ui);
            _hud = HudBar.Create(ui, column);
            ScreenParts.Heading(ui, column, "수능 결과", string.Empty);
            BuildGrade(ui, column);
            _practical = ui.Text(column, string.Empty, TextStyle.Strong(12, UiTheme.Primary).Aligned(s_center));
            _growth = ui.Text(column, string.Empty, TextStyle.Strong(12, UiTheme.SubInk).Aligned(s_center));
            _rival = ui.Text(column, string.Empty, TextStyle.Strong(12, UiTheme.SubInk).Aligned(s_center));
            ClayBox card = ui.Card(column, "영역", 6);
            ScreenParts.CardHeader(ui, card.Rect, "영역별 점수");
            _areas = ui.ColumnNode(card.Rect, "Areas", 6);
            _notice = ui.Text(column, string.Empty, TextStyle.Body(11, UiTheme.Muted));
            ui.Spacer(column);
            _next = ui.ActionButton(column, "전공·대학 고르기", ButtonKind.Primary, "school");
        }

        /// <inheritdoc />
        protected override void Wire()
        {
            _next.OnClick(() => NextPressed?.Invoke());
        }

        private void BuildGrade(UiFactory ui, Transform parent)
        {
            ClayBox card = ui.Box(parent, "등급 카드", new BoxStyle(UiTheme.Surface, UiTheme.Ink, 20, 2, 4));
            ui.Column(card, 2, 14, 16).childAlignment = TextAnchor.UpperCenter;
            _track = ui.Text(card.Rect, string.Empty, TextStyle.Strong(12, UiTheme.Primary).Aligned(s_center));
            _grade = ui.Text(card.Rect, string.Empty, TextStyle.Heading(44).Aligned(s_center));
            _score = ui.Text(card.Rect, string.Empty, TextStyle.Body(12, UiTheme.SubInk).Aligned(s_center));
            _cuts = ui.Text(card.Rect, string.Empty, TextStyle.Body(11, UiTheme.Muted).Aligned(s_center));
        }

        private static void ShowLine(TextMeshProUGUI line, string text)
        {
            line.text = text;
            line.gameObject.SetActive(text.Length > 0);
        }

        private void AreaRow(ExamAreaLine area)
        {
            RectTransform row = Ui.RowNode(_areas, area.Name, 8);
            Ui.Text(row, area.Name, TextStyle.Strong(14, UiTheme.Ink));
            Ui.Text(row, area.Weight, TextStyle.Body(11, UiTheme.Muted));
            Ui.Spacer(row);
            Ui.Text(row, area.Score.ToString(), TextStyle.Strong(16, UiTheme.Ink));
        }
    }
}
