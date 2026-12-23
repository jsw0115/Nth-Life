using System;
using TMPro;
using UnityEngine;

namespace NthLife.UI
{
    /// <summary>
    /// SCR-36 회사 고르기: 회사 6곳의 이름·종류, 소개 힌트, 표시 합격률. 성향 이름은 보이지 않아요(결정 134).
    /// 못 고르는 회사는 흐리게 하고 이유를 적어요 (고졸 첫 취업 S·A, 이번 시즌에 지원함, 결정 93·156).
    /// </summary>
    public sealed class CompanyPickView : ScreenView
    {
        [SerializeField] private HudBar _hud;
        [SerializeField] private TextMeshProUGUI _title;
        [SerializeField] private RectTransform _list;
        [SerializeField] private ClayButton _next;

        /// <summary>값을 보여 줘요. 버튼 동작은 데이터 안의 Action이에요.</summary>
        public void Bind(CompanyPickScreenData data)
        {
            _hud.Show(data.Hud);
            _title.text = data.Title;
            Clear(_list);
            Suit(data);
            foreach (CompanyCardData card in data.Cards)
            {
                Card(card);
            }

            _next.SetLabel(data.NextLabel);
            _next.OnClick(() => data.NextYear());
        }

        /// <inheritdoc />
        protected override void Build(UiFactory ui)
        {
            RectTransform column = ScreenColumn(ui);
            _hud = HudBar.Create(ui, column);
            _title = ui.Text(column, string.Empty, TextStyle.Heading(24));
            _list = ScreenParts.ScrollList(ui, column);
            _next = ui.ActionButton(column, string.Empty, ButtonKind.Secondary);
        }

        /// <inheritdoc />
        protected override void Wire()
        {
        }

        // [정장 사기]는 회사 목록 맨 위에 둬요 (게시판 11). 살 수 없으면 흐려요.
        private void Suit(CompanyPickScreenData data)
        {
            ClayBox card = Ui.Box(_list, "정장", BoxStyle.Card(UiTheme.Surface));
            Ui.Column(card, 2, 10, 12);
            Ui.Text(card.Rect, data.SuitLabel, TextStyle.Strong(14, UiTheme.Primary));
            if (data.CanBuySuit)
            {
                Action buy = data.BuySuit;
                Ui.Pressable(card).onClick.AddListener(() => buy());
                return;
            }

            card.gameObject.AddComponent<CanvasGroup>().alpha = 0.5f;
        }

        private void Card(CompanyCardData data)
        {
            ClayBox card = Ui.Box(_list, data.Grade, BoxStyle.Card(UiTheme.Surface));
            Ui.Column(card, 2, 10, 12);
            RectTransform top = Ui.RowNode(card.Rect, "Top", 6);
            TextMeshProUGUI line = Ui.Text(top, data.Line, TextStyle.Heading(16));
            UiFactory.EqualWidth(line); // 긴 이름(… 연구소)은 줄을 바꾸고 합격률은 잘리지 않아요 (게시판 13)
            UiFactory.NoWrap(Ui.Text(top, data.RateText, TextStyle.Strong(13, UiTheme.Primary)));
            Ui.Text(card.Rect, data.Hint, TextStyle.Body(12, UiTheme.SubInk));
            Ui.Text(card.Rect, data.PayText, TextStyle.Strong(12, UiTheme.Ink));
            Ui.Text(card.Rect, data.RateDetail, TextStyle.Body(11, UiTheme.Muted));
            if (data.Open)
            {
                Action apply = data.Apply;
                Ui.Pressable(card).onClick.AddListener(() => apply());
                return;
            }

            Ui.Text(card.Rect, data.Notice, TextStyle.Strong(11, UiTheme.DangerInk));
            card.gameObject.AddComponent<CanvasGroup>().alpha = 0.5f;
        }
    }
}
