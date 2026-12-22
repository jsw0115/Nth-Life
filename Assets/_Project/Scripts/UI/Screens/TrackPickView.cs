using System;
using UnityEngine;

namespace NthLife.UI
{
    /// <summary>
    /// 졸업 뒤 첫 화면: 진로 성향 고르기. 수능 선택과목을 고르는 자리예요 (수능·대학 입학 설계 4-3).
    /// </summary>
    public sealed class TrackPickView : ScreenView
    {
        [SerializeField] private HudBar _hud;
        [SerializeField] private RectTransform _list;

        /// <summary>
        /// 값을 보여 줘요.
        /// </summary>
        public void Bind(TrackPickScreenData data)
        {
            _hud.Show(data.Hud);
            ScreenParts.SetHeading(_list.parent, data.Title, data.Subtitle);
            Clear(_list);
            foreach (TrackCardData track in data.Tracks)
            {
                Card(track);
            }
        }

        /// <inheritdoc />
        protected override void Build(UiFactory ui)
        {
            RectTransform column = ScreenColumn(ui);
            _hud = HudBar.Create(ui, column);
            ScreenParts.Heading(ui, column, "고3 겨울 · 수능을 준비해요", "어느 쪽으로 준비할지 골라요");
            _list = ui.ColumnNode(column, "Tracks", 10);
            ui.Spacer(column);
        }

        /// <inheritdoc />
        protected override void Wire()
        {
        }

        private void Card(TrackCardData data)
        {
            ClayBox card = Ui.Box(_list, data.Name, BoxStyle.Card(UiTheme.Surface));
            Ui.Row(card, 12, 14, 14);
            RectTransform info = Ui.ColumnNode(card.Rect, "Info", 2);
            UiFactory.Flex(info, 1f, 0f);
            Ui.Text(info, data.Name, TextStyle.Heading(22));
            Ui.Text(info, data.Description, TextStyle.Body(12, UiTheme.Muted));
            if (data.Recommended)
            {
                Ui.Tag(card.Rect, "추천", UiTheme.GoodSoft, UiTheme.Good);
            }

            Action pick = data.Pick;
            Ui.Pressable(card).onClick.AddListener(() => pick());
        }
    }
}
