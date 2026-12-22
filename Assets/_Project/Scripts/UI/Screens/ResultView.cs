using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NthLife.UI
{
    /// <summary>
    /// SCR-04 선택 결과: 바뀐 게이지(전 → 후, +/−)와 이번 칸 용돈·자연 감소 (화면 명세 6장).
    /// </summary>
    public sealed class ResultView : ScreenView
    {
        private static readonly TextAlignmentOptions s_center = TextAlignmentOptions.Center;

        private const float ValueMinFontSize = 6f; // 앞뒤 값 글자가 줄어드는 가장 작은 크기 (시안 단위, 초안, 게시판 24)
        private const float TagPadding = 8f; // 바뀐 만큼 꼬리표의 가로 안쪽 여백 (시안 단위)

        [SerializeField] private HudBar _hud;
        [SerializeField] private RectTransform _body;
        [SerializeField] private ClayButton _confirm;

        /// <summary>[확인]을 눌렀을 때.</summary>
        public event Action Confirmed;

        /// <summary>
        /// 값을 보여 줘요. 결과 카드는 매번 새로 만들어요.
        /// </summary>
        public void Bind(ResultScreenData data)
        {
            _hud.Show(data.Hud);
            Clear(_body);
            ClayBox card = Ui.Box(_body, "결과 카드", new BoxStyle(UiTheme.Surface, UiTheme.Ink, 20, 2, 4));
            Ui.Column(card, 14, 20, 18).childAlignment = TextAnchor.UpperCenter;
            ScreenParts.CategoryTile(Ui, Ui.Centered(card.Rect, 0), data.CategoryKey, 72f);
            Ui.Text(card.Rect, data.Title, TextStyle.Heading(26).Aligned(s_center));
            BuildChanges(card.Rect, data);
            Ui.Text(card.Rect, data.Footnote, TextStyle.Body(11, UiTheme.Muted).Aligned(s_center));
            if (!string.IsNullOrEmpty(data.Notice))
            {
                Notice(card.Rect, data.Notice);
            }
        }

        /// <inheritdoc />
        protected override void Build(UiFactory ui)
        {
            RectTransform column = ScreenColumn(ui);
            _hud = HudBar.Create(ui, column);
            ui.Spacer(column);
            _body = ui.ColumnNode(column, "Body", 0);
            ui.Spacer(column);
            _confirm = ui.ActionButton(column, "확인", ButtonKind.Primary, "check");
        }

        /// <inheritdoc />
        protected override void Wire()
        {
            _confirm.OnClick(() => Confirmed?.Invoke());
        }

        private void BuildChanges(Transform card, ResultScreenData data)
        {
            ClayBox box = Ui.Box(card, "바뀐 값", BoxStyle.Flat(UiTheme.Background, 14));
            Ui.Column(box, 8, 12, 14);
            if (data.Changes.Count == 0)
            {
                Ui.Text(box.Rect, "바뀐 게이지가 없어요", TextStyle.Body(13, UiTheme.SubInk).Aligned(s_center));
            }

            foreach (ChangeLine change in data.Changes)
            {
                ChangeRow(box.Rect, change);
            }
        }

        private void ChangeRow(Transform parent, ChangeLine change)
        {
            RectTransform row = Ui.RowNode(parent, change.Name, 8);
            TextMeshProUGUI name = UiFactory.NoWrap(Ui.Text(row, change.Name, TextStyle.Body(14, UiTheme.Ink)));
            KeepWidth(name, name, 0f);
            Ui.Spacer(row);
            string values = change.Before.Length > 0 ? $"{change.Before} → {change.After}" : string.Empty;
            TextMeshProUGUI value = Ui.Text(row, values, TextStyle.Strong(14, UiTheme.Ink));
            UiFactory.ShrinkToFit(UiFactory.NoWrap(value), ValueMinFontSize); // 억 단위 돈도 한 줄이에요 (게시판 24)
            bool up = change.Delta > 0;
            Color fill = up ? UiTheme.GoodSoft : UiTheme.DangerSoft;
            ClayBox tag = Ui.Box(row, "Delta", BoxStyle.Flat(fill, 8));
            Ui.Row(tag, 0, 2, TagPadding);
            TextStyle style = TextStyle.Strong(13, up ? UiTheme.Good : UiTheme.DangerInk);
            KeepWidth(tag, UiFactory.NoWrap(Ui.Text(tag.Rect, change.DeltaText, style)), TagPadding * 2f);
        }

        // 줄이 모자라면 앞뒤 값 글자만 줄고, 이름과 바뀐 만큼은 제 폭을 지켜요.
        private static void KeepWidth(Component cell, TMP_Text text, float padding)
        {
            float width = text.preferredWidth + UiFactory.Px(padding);
            cell.gameObject.AddComponent<LayoutElement>().minWidth = width;
        }

        private void Notice(Transform parent, string message)
        {
            ClayBox box = Ui.Box(parent, "Notice", BoxStyle.Flat(UiTheme.DangerSoft, 10));
            Ui.Row(box, 0, 6, 10).childAlignment = TextAnchor.MiddleCenter;
            Ui.Text(box.Rect, message, TextStyle.Strong(12, UiTheme.DangerInk).Aligned(s_center));
        }
    }
}
