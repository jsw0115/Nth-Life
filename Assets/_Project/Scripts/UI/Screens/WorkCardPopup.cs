using System;
using TMPro;
using UnityEngine;

namespace NthLife.UI
{
    /// <summary>
    /// 직장 사건 카드 팝업이에요. 제목·안내 글자·버튼 8개(남는 것은 숨김)·맨 아래 작은 줄이에요
    /// (구현계획_직장말풍선 Task 4, 결정 351). 야근 요청·야식·마감·장애·워라밸 카드가 이 팝업 하나를 써요.
    /// 새로 그린 뒤 잠깐은 버튼을 받지 않아요. 탭 연타나 [받기]를 빠르게 누르던 손가락이 다음 카드(야식)를 고르지 않게요.
    /// </summary>
    public sealed class WorkCardPopup : PopupView
    {
        // 버튼 글자 크기예요. 가장 긴 야식 버튼("컵라면 · 멘탈 +2 · 체력 +2 · 건강 −2")이 한 줄에 들어가게 기본(20)보다 작아요.
        private const float ButtonTextSize = 17f;

        private static readonly TextAlignmentOptions s_center = TextAlignmentOptions.Center;

        [SerializeField] private TextMeshProUGUI _title;
        [SerializeField] private TextMeshProUGUI _message;
        [SerializeField] private ClayButton[] _buttons;
        [SerializeField] private ClayButton _footer;

        /// <summary>
        /// 값을 보여 줘요. 버튼은 필요한 만큼만 보이고, 맨 아래 줄은 글자가 있을 때만 보여요.
        /// </summary>
        public void Bind(WorkCardData data)
        {
            LockInput();
            _title.text = data.Title;
            _message.text = data.Message;
            for (int i = 0; i < _buttons.Length; i++)
            {
                BindButton(_buttons[i], i < data.Buttons.Count ? data.Buttons[i] : null);
            }

            bool hasFooter = !string.IsNullOrEmpty(data.Footer);
            _footer.gameObject.SetActive(hasFooter);
            _footer.SetLabel(data.Footer);
            _footer.OnClick(Unlocked(data.FooterTap));
        }

        /// <inheritdoc />
        protected override void Build(UiFactory ui)
        {
            RectTransform modal = ModalColumn(ui);
            _title = ui.Text(modal, string.Empty, TextStyle.Heading(26).Aligned(s_center));
            _message = ui.Text(modal, string.Empty, TextStyle.Body(14, UiTheme.SubInk).Aligned(s_center));
            _buttons = new ClayButton[WorkCardData.MaxButtons];
            for (int i = 0; i < _buttons.Length; i++)
            {
                _buttons[i] = ui.ActionButton(modal, "버튼", ButtonKind.Primary);
                _buttons[i].GetComponentInChildren<TextMeshProUGUI>().fontSize = UiFactory.Px(ButtonTextSize);
            }

            _footer = ui.ActionButton(modal, string.Empty, ButtonKind.Secondary);
            UiFactory.Size(_footer, -1f, 40f);
        }

        /// <inheritdoc />
        protected override void Wire()
        {
        }

        // 보일 때(Show)도 다시 잠가요.
        private void OnEnable() => LockInput();

        private void BindButton(ClayButton button, CardButton data)
        {
            button.gameObject.SetActive(data != null);
            if (data == null)
            {
                return;
            }

            button.SetLabel(data.Label);
            button.SetInteractable(data.Enabled);
            button.OnClick(Unlocked(data.Click));
        }
    }
}
