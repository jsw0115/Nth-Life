using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NthLife.UI
{
    /// <summary>
    /// 누르면 살짝 작아지고, 떼면 통통 튀며 제자리로 돌아와요 (스프링). 비활성 버튼은 반응하지 않아요.
    /// 수치(0.94배, 강성 520, 감쇠 16)는 초안이에요.
    /// </summary>
    public sealed class PressFeedback : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        private const float PressedScale = 0.94f;
        private const float Stiffness = 520f;
        private const float Damping = 16f;
        private const float Rest = 0.0005f;
        private const float MaxStep = 1f / 30f;

        private Button _button;
        private float _scale = 1f;
        private float _target = 1f;
        private float _velocity;

        /// <inheritdoc />
        public void OnPointerDown(PointerEventData eventData)
        {
            if (_button == null || _button.interactable)
            {
                _target = PressedScale;
            }
        }

        /// <inheritdoc />
        public void OnPointerUp(PointerEventData eventData)
        {
            _target = 1f;
        }

        /// <inheritdoc />
        public void OnPointerExit(PointerEventData eventData)
        {
            _target = 1f;
        }

        private void Awake()
        {
            _button = GetComponent<Button>();
        }

        private void OnDisable()
        {
            _scale = 1f;
            _target = 1f;
            _velocity = 0f;
            transform.localScale = Vector3.one;
        }

        private void Update()
        {
            if (Mathf.Abs(_scale - _target) < Rest && Mathf.Abs(_velocity) < Rest)
            {
                return;
            }

            float step = Mathf.Min(Time.unscaledDeltaTime, MaxStep);
            _velocity += (_target - _scale) * Stiffness * step;
            _velocity -= _velocity * Mathf.Min(1f, Damping * step);
            _scale += _velocity * step;
            transform.localScale = new Vector3(_scale, _scale, 1f);
        }
    }
}
