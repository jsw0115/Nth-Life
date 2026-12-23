using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NthLife.UI
{
    /// <summary>
    /// 연애를 시작하거나 헤어졌을 때 뜨는 안내 팝업이에요 (대학 4년 설계 4-7, 결정 323). 휴학 안내와
    /// POP-20 병역 확인(버튼 "병역 가기")도 같은 모양을 써요.
    /// </summary>
    public sealed class FamilyEventPopup : PopupView
    {
        private static readonly TextAlignmentOptions s_center = TextAlignmentOptions.Center;

        [SerializeField] private TextMeshProUGUI _title;
        [SerializeField] private TextMeshProUGUI _message;
        [SerializeField] private RawImage _face;
        [SerializeField] private ClayButton _confirm;

        /// <summary>버튼([확인], POP-20은 [병역 가기])을 눌렀을 때.</summary>
        public event Action Confirmed;

        /// <summary>
        /// 값을 보여 줘요.
        /// </summary>
        public void Bind(FamilyPopupData data)
        {
            _title.text = data.Title;
            _message.text = data.Message;
            BindFace(_face, data.Face);
            _confirm.SetLabel(data.ButtonLabel);
        }

        /// <inheritdoc />
        protected override void Build(UiFactory ui)
        {
            RectTransform modal = ModalColumn(ui);
            _title = ui.Text(modal, string.Empty, TextStyle.Heading(26).Aligned(s_center));
            _face = BuildFace(ui, modal);
            _message = ui.Text(modal, string.Empty, TextStyle.Body(14, UiTheme.SubInk).Aligned(s_center));
            _confirm = ui.ActionButton(modal, "확인", ButtonKind.Primary, "check");
        }

        /// <inheritdoc />
        protected override void Wire()
        {
            _confirm.OnClick(() => Confirmed?.Invoke());
        }
    }
}
