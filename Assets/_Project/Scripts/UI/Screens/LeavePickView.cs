using TMPro;
using UnityEngine;

namespace NthLife.UI
{
    /// <summary>
    /// 한 해가 시작될 때 휴학할지 고르는 화면이에요 (대학 4년 설계 4-3). 병역, 어학연수, 워킹홀리데이, 유학, 알바 1년 가운데
    /// 지금 고를 수 있는 것만 나와요.
    /// </summary>
    public sealed class LeavePickView : ScreenView
    {
        [SerializeField] private HudBar _hud;
        [SerializeField] private TextMeshProUGUI _title;
        [SerializeField] private RectTransform _list;
        [SerializeField] private ClayButton _decline;

        /// <summary>
        /// 값을 보여 줘요. 버튼 동작은 데이터 안의 Action이에요.
        /// </summary>
        public void Bind(LeaveScreenData data)
        {
            _hud.Show(data.Hud);
            _title.text = data.Title;
            Clear(_list);
            foreach (LeaveOptionData option in data.Options)
            {
                Card(option);
            }

            _decline.SetLabel(data.DeclineLabel);
            _decline.OnClick(() => data.Decline());
        }

        /// <inheritdoc />
        protected override void Build(UiFactory ui)
        {
            RectTransform column = ScreenColumn(ui);
            _hud = HudBar.Create(ui, column);
            _title = ui.Text(column, string.Empty, TextStyle.Heading(24));
            ui.Text(column, "휴학은 최대 2번까지예요", TextStyle.Body(12, UiTheme.Muted));
            _list = ScreenParts.ScrollList(ui, column);
            _decline = ui.ActionButton(column, string.Empty, ButtonKind.Secondary);
        }

        /// <inheritdoc />
        protected override void Wire()
        {
        }

        private void Card(LeaveOptionData data)
        {
            ClayBox card = Ui.Box(_list, data.Kind.ToString(), BoxStyle.Card(UiTheme.Surface));
            Ui.Row(card, 8, 12, 12);
            TextMeshProUGUI label = Ui.Text(card.Rect, data.Label, TextStyle.Strong(14, UiTheme.Ink));
            UiFactory.Flex(label, 1f, 0f);
            System.Action pick = data.Pick;
            Ui.Pressable(card).onClick.AddListener(() => pick());
        }
    }
}
