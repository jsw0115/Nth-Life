using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace NthLife.UI
{
    /// <summary>
    /// SCR-03 선택: 계열마다 1개씩 보기 카드 3장 (+ 집에서 쉬기, + 강제 휴식) (화면 명세 5장).
    /// 카드를 누르면 바로 고른 것으로 처리해요.
    /// </summary>
    public sealed class ChoiceView : ScreenView
    {
        [SerializeField] private HudBar _hud;
        [SerializeField] private ClayBox[] _pills;
        [SerializeField] private TextMeshProUGUI[] _pillTexts;
        [SerializeField] private RectTransform _cards;

        /// <summary>
        /// 값과 카드를 보여 줘요.
        /// </summary>
        public void Bind(ChoiceScreenData data)
        {
            _hud.Show(data.Hud);
            ScreenParts.SetHeading(_cards.parent, data.Title, data.Subtitle);
            ShowPills(data.Survival);
            Clear(_cards);
            foreach (ChoiceCardData card in data.Cards)
            {
                ScreenParts.ChoiceCard(Ui, _cards, card);
            }

            if (data.Footnote.Length > 0)
            {
                Ui.Text(_cards, data.Footnote, TextStyle.Body(11, UiTheme.Muted).Aligned(TextAlignmentOptions.Center));
            }
        }

        /// <inheritdoc />
        protected override void Build(UiFactory ui)
        {
            RectTransform column = ScreenColumn(ui);
            _hud = HudBar.Create(ui, column);
            ScreenParts.Heading(ui, column, "이번 학기엔 뭘 할까?", "계열마다 하나씩, 셋 중 하나를 골라요");
            BuildPills(ui, column);
            _cards = ui.ColumnNode(column, "Cards", 10);
            ui.Spacer(column);
        }

        /// <inheritdoc />
        protected override void Wire()
        {
        }

        private void BuildPills(UiFactory ui, Transform parent)
        {
            RectTransform row = ui.RowNode(parent, "생존 요약", 6);
            _pills = new ClayBox[3];
            _pillTexts = new TextMeshProUGUI[3];
            for (int i = 0; i < _pills.Length; i++)
            {
                _pills[i] = ui.Box(row, "Pill", BoxStyle.Outline(UiTheme.Surface, UiTheme.Ink, 10));
                UiFactory.EqualWidth(_pills[i]);
                ui.Row(_pills[i], 0, 6, 8).childAlignment = TextAnchor.MiddleCenter;
                _pillTexts[i] = ui.Text(_pills[i].Rect, string.Empty, TextStyle.Strong(12, UiTheme.Ink));
            }
        }

        private void ShowPills(List<GaugeLine> lines)
        {
            for (int i = 0; i < _pills.Length && i < lines.Count; i++)
            {
                GaugeLine line = lines[i];
                bool warn = line.Warning;
                _pills[i].SetColors(warn ? UiTheme.DangerSoft : UiTheme.Surface, warn ? UiTheme.Danger : UiTheme.Line);
                _pillTexts[i].text = warn ? $"{line.Name} {line.Value} 경고" : $"{line.Name} {line.Value}";
                _pillTexts[i].color = warn ? UiTheme.DangerInk : UiTheme.Ink;
            }
        }
    }
}
