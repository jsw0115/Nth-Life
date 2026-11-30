using TMPro;
using UnityEngine;

namespace NthLife.UI
{
    /// <summary>
    /// SCR-05 고교 입시: 학교 카드 5개. 조건을 못 채운 학교는 흐리게, 부족한 값과 함께 (화면 명세 9장).
    /// </summary>
    public sealed class AdmissionView : ScreenView
    {
        [SerializeField] private HudBar _hud;
        [SerializeField] private RectTransform _list;

        /// <summary>
        /// 학교 카드를 보여 줘요.
        /// </summary>
        public void Bind(AdmissionScreenData data)
        {
            _hud.Show(data.Hud);
            Clear(_list);
            foreach (SchoolCardData school in data.Schools)
            {
                SchoolCard(school);
            }
        }

        /// <inheritdoc />
        protected override void Build(UiFactory ui)
        {
            RectTransform column = ScreenColumn(ui);
            _hud = HudBar.Create(ui, column);
            ScreenParts.Heading(ui, column, "어느 고등학교로 갈까?", "시험은 없어요. 능력치가 조건을 넘으면 갈 수 있어요");
            _list = ui.ColumnNode(column, "Schools", 10);
            ui.Spacer(column);
        }

        /// <inheritdoc />
        protected override void Wire()
        {
        }

        private void SchoolCard(SchoolCardData data)
        {
            bool ok = data.Eligible;
            BoxStyle style = ok ? BoxStyle.Card(UiTheme.Surface)
                : new BoxStyle(UiTheme.Hex(0xF4ECE2), UiTheme.DisabledLine, 16, 2, 0);
            ClayBox card = Ui.Box(_list, data.Name, style);
            Ui.Row(card, 12, 10, 12);
            RectTransform info = Ui.ColumnNode(card.Rect, "Info", 2);
            UiFactory.Flex(info, 1f, 0f);
            Ui.Text(info, data.Name, TextStyle.Heading(19).Colored(ok ? UiTheme.Ink : UiTheme.DisabledInk));
            Ui.Text(info, data.Bonus, TextStyle.Body(11, UiTheme.Muted));
            RightColumn(card.Rect, data);
            if (ok)
            {
                Ui.Pressable(card).onClick.AddListener(() => data.Pick());
            }
        }

        private void RightColumn(Transform card, SchoolCardData data)
        {
            bool ok = data.Eligible;
            RectTransform right = Ui.ColumnNode(card, "Right", 3);
            TextStyle condition = TextStyle.Strong(12, ok ? UiTheme.Ink : UiTheme.DangerInk);
            Ui.Text(right, data.Condition, condition.Aligned(TextAlignmentOptions.Right));
            RectTransform tagRow = Ui.RowNode(right, "StateRow", 0);
            tagRow.GetComponent<UnityEngine.UI.HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleRight;
            Color fill = ok ? UiTheme.GoodSoft : UiTheme.DangerSoft;
            Ui.Tag(tagRow, data.State, fill, ok ? UiTheme.Good : UiTheme.DangerInk);
        }
    }
}
