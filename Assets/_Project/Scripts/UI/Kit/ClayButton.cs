using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NthLife.UI
{
    /// <summary>
    /// 버튼 종류예요 (Figma 컴포넌트 Button의 주요/보조/비활성).
    /// </summary>
    public enum ButtonKind
    {
        Primary,
        Secondary,
        /// <summary>되돌리기 어려운 일 (빨간 글자와 테두리, 게시판 35).</summary>
        Danger,
    }

    /// <summary>
    /// 시안 모양의 버튼이에요. 비활성일 때는 회색으로 바꾸고 눌리지 않아요.
    /// </summary>
    public sealed class ClayButton : MonoBehaviour
    {
        [SerializeField] private ClayBox _box;
        [SerializeField] private Button _button;
        [SerializeField] private TextMeshProUGUI _label;
        [SerializeField] private ButtonKind _kind;

        /// <summary>
        /// 만들 때 한 번 불러요.
        /// </summary>
        public void Init(ClayBox box, Button button, TextMeshProUGUI label, ButtonKind kind)
        {
            _box = box;
            _button = button;
            _label = label;
            _kind = kind;
            SetInteractable(true);
        }

        /// <summary>
        /// 글자를 바꿔요.
        /// </summary>
        public void SetLabel(string text)
        {
            _label.text = text;
        }

        /// <summary>종류(색)를 바꿔요 (게시판 35·37).</summary>
        public void SetKind(ButtonKind kind)
        {
            _kind = kind;
            SetInteractable(_button.interactable);
        }

        /// <summary>
        /// 누를 수 있는지 정하고 모양을 바꿔요.
        /// </summary>
        public void SetInteractable(bool interactable)
        {
            _button.interactable = interactable;
            Color fill = _kind == ButtonKind.Primary ? UiTheme.Primary : UiTheme.Surface;
            Color line = _kind == ButtonKind.Danger ? UiTheme.Danger : UiTheme.Line;
            _box.SetColors(interactable ? fill : UiTheme.Disabled, interactable ? line : UiTheme.DisabledLine);
            _box.SetShadow(interactable);
            Color ink = _kind == ButtonKind.Primary ? Color.white
                : _kind == ButtonKind.Danger ? UiTheme.Danger : UiTheme.Ink;
            _label.color = interactable ? ink : UiTheme.DisabledInk;
        }

        /// <summary>
        /// 눌렀을 때 할 일을 정해요. 전에 정한 일은 지워요.
        /// </summary>
        public void OnClick(Action action)
        {
            _button.onClick.RemoveAllListeners();
            _button.onClick.AddListener(() =>
            {
                SoundPlayer.Play(SfxId.Tap);
                action();
            });
        }
    }
}
