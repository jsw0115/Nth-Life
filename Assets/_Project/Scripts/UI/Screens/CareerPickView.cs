using System;
using TMPro;
using UnityEngine;

namespace NthLife.UI
{
    /// <summary>
    /// SCR-35 진로 고르기: 취준 해를 시작할 때 개발자·회사원 가운데 골라요. 남성 미필이면 해 시작에서만
    /// [병역 가기]가 보여요 (취업 설계 4-3, 구현 계획 R2).
    /// </summary>
    public sealed class CareerPickView : ScreenView
    {
        [SerializeField] private HudBar _hud;
        [SerializeField] private TextMeshProUGUI _title;
        [SerializeField] private RectTransform _list;
        [SerializeField] private ClayButton _serve;

        /// <summary>값을 보여 줘요. 버튼 동작은 데이터 안의 Action이에요.</summary>
        public void Bind(CareerPickScreenData data)
        {
            _hud.Show(data.Hud);
            _title.text = data.Title;
            Clear(_list);
            foreach (CareerOptionData option in data.Options)
            {
                Card(option);
            }

            foreach (string line in data.Locked)
            {
                LockedCard(line);
            }

            _serve.gameObject.SetActive(data.CanServe);
            _serve.SetLabel(data.ServeLabel);
            _serve.OnClick(() => data.Serve());
        }

        /// <inheritdoc />
        protected override void Build(UiFactory ui)
        {
            RectTransform column = ScreenColumn(ui);
            _hud = HudBar.Create(ui, column);
            _title = ui.Text(column, string.Empty, TextStyle.Heading(24));
            ui.Text(column, "진로는 해마다 다시 고를 수 있어요", TextStyle.Body(12, UiTheme.Muted));
            _list = ui.ColumnNode(column, "Careers", 10);
            ui.Spacer(column);
            _serve = ui.ActionButton(column, string.Empty, ButtonKind.Secondary);
        }

        /// <inheritdoc />
        protected override void Wire()
        {
        }

        // 못 고르는 직업은 누를 수 없는 흐린 줄이에요.
        private void LockedCard(string line)
        {
            ClayBox card = Ui.Box(_list, "Locked", BoxStyle.Card(UiTheme.Surface));
            Ui.Row(card, 8, 14, 8);
            TextMeshProUGUI label = Ui.Text(card.Rect, line, TextStyle.Body(14, UiTheme.Muted));
            UiFactory.Flex(label, 1f, 0f);
        }

        private void Card(CareerOptionData data)
        {
            ClayBox card = Ui.Box(_list, data.Career.ToString(), BoxStyle.Card(UiTheme.Surface));
            Ui.Row(card, 8, 14, 14);
            TextMeshProUGUI label = Ui.Text(card.Rect, data.Label, TextStyle.Heading(18));
            UiFactory.Flex(label, 1f, 0f);
            Action pick = data.Pick;
            Ui.Pressable(card).onClick.AddListener(() => pick());
        }
    }
}
