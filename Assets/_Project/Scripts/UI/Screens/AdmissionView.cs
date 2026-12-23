using TMPro;
using UnityEngine;

namespace NthLife.UI
{
    /// <summary>
    /// SCR-05 학교 고르기: 학교 카드 5개. 입학 조건은 없고 시작 보너스만 보여 줘요 (결정 314).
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

            if (data.Back != null) // 목록 안에 만들어서 다음 Bind의 Clear가 지워요
            {
                Ui.ActionButton(_list, "돌아가기", ButtonKind.Secondary).OnClick(data.Back);
            }
        }

        /// <inheritdoc />
        protected override void Build(UiFactory ui)
        {
            RectTransform column = ScreenColumn(ui);
            _hud = HudBar.Create(ui, column);
            ScreenParts.Heading(ui, column, "어느 고등학교로 갈까?", "시험은 없어요. 입학금과 해마다 오르는 능력치가 달라요");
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
            TMP_Text state = Ui.Tag(tagRow, data.State, fill, ok ? UiTheme.Good : UiTheme.DangerInk);
            // 긴 보너스 글이 있어도 "입학 가능"이 잘리지 않게 오른쪽 칸은 꼬리표보다 좁아지지 않아요 (결정 650).
            int padding = state.transform.parent.GetComponent<UnityEngine.UI.LayoutGroup>().padding.horizontal;
            right.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().minWidth = state.preferredWidth + padding;
        }
    }
}
