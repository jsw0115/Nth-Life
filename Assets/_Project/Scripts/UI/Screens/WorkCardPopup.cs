using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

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

        // 새로 그린 뒤 버튼을 받지 않는 시간(초, 실제 시간). 제안값 (구현계획_직장말풍선 최종 리뷰 Important 2).
        private const float InputLockSeconds = 0.4f;

        private static readonly TextAlignmentOptions s_center = TextAlignmentOptions.Center;

        [SerializeField] private TextMeshProUGUI _title;
        [SerializeField] private TextMeshProUGUI _message;
        [SerializeField] private RawImage _face;
        [SerializeField] private ClayButton[] _buttons;
        [SerializeField] private ClayButton _footer;

        private float _boundAt = float.NegativeInfinity;

        /// <summary>지금 시각(초)을 주는 시계예요. 기본은 <see cref="Time.unscaledTime"/>이고, 테스트가 바꿔 끼워요.</summary>
        public Func<float> Clock { get; set; } = () => Time.unscaledTime;

        /// <summary>마지막으로 그리거나 보인 뒤 0.4초가 안 지나 버튼을 무시하는 중인지.</summary>
        public bool InputLocked => Clock() - _boundAt < InputLockSeconds;

        /// <summary>
        /// 값을 보여 줘요. 버튼은 필요한 만큼만 보이고, 맨 아래 줄은 글자가 있을 때만 보여요.
        /// </summary>
        public void Bind(WorkCardData data)
        {
            _boundAt = Clock();
            _title.text = data.Title;
            _message.text = data.Message;
            BindFace(data.Face);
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
            _face = BuildFace(ui, modal);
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

        // 그림의 위쪽(머리와 어깨)만 잘라 보여요.
        private static RawImage BuildFace(UiFactory ui, Transform modal)
        {
            RectTransform frame = ui.Node(modal, "Face");
            UiFactory.Size(frame, -1f, 52f);
            RectTransform picture = ui.Node(frame, "Picture");
            picture.sizeDelta = new Vector2(UiFactory.Px(64f), UiFactory.Px(52f));
            var image = picture.gameObject.AddComponent<RawImage>();
            image.uvRect = new Rect(0f, 0.36f, 1f, 0.59f);
            image.raycastTarget = false;
            return image;
        }

        // shortcut: 이 변경 전에 저장된 씬에는 얼굴 칸이 없어요. 씬을 다시 만들면 보여요.
        private void BindFace(Texture2D face)
        {
            if (_face == null)
            {
                return;
            }

            _face.texture = face;
            _face.transform.parent.gameObject.SetActive(face != null);
        }

        /// <inheritdoc />
        protected override void Wire()
        {
        }

        // 보일 때(Show)도 다시 잠가요.
        private void OnEnable() => _boundAt = Clock();

        // 잠겨 있지 않을 때만 할 일을 불러요.
        private Action Unlocked(Action action)
        {
            return () =>
            {
                if (!InputLocked)
                {
                    action?.Invoke();
                }
            };
        }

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
