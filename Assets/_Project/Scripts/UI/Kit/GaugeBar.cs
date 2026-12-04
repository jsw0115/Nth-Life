using TMPro;
using UnityEngine;

namespace NthLife.UI
{
    /// <summary>
    /// 게이지 한 줄: 이름 + 막대 + 숫자(0~100). 경고면 빨간색 + "경고" 글자 (화면 명세 2장, UI/UX 설계 7장).
    /// </summary>
    public sealed class GaugeBar : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI _label;
        [SerializeField] private GameObject _warnTag;
        [SerializeField] private RectTransform _fill;
        [SerializeField] private UnityEngine.UI.Image _fillImage;
        [SerializeField] private TextMeshProUGUI _value;

        private float _shown;
        private float _target;
        private string _valueText = "0";
        private bool _primed;

        /// <summary>
        /// 만들 때 한 번 불러요.
        /// </summary>
        public void Init(TextMeshProUGUI label, GameObject warnTag, RectTransform fill, TextMeshProUGUI value)
        {
            _label = label;
            _warnTag = warnTag;
            _fill = fill;
            _fillImage = fill.GetComponent<UnityEngine.UI.Image>();
            _value = value;
        }

        /// <summary>
        /// 이름, 값, 색, 경고를 보여 줘요. 처음 한 번은 바로, 그다음부터는 막대와 숫자가 부드럽게 따라가요.
        /// </summary>
        public void Show(string name, int value, Color color, bool warning)
        {
            Color ink = warning ? UiTheme.DangerInk : UiTheme.Ink;
            _label.text = name;
            _label.color = ink;
            _value.color = ink;
            _warnTag.SetActive(warning);
            _fillImage.color = warning ? UiTheme.Danger : color;
            _target = Mathf.Clamp01(value / 100f);
            _valueText = value.ToString();
            if (!_primed || !Application.isPlaying)
            {
                _shown = _target;
                _primed = true;
            }

            Render();
            enabled = true;
        }

        private void Update()
        {
            _shown = Mathf.Lerp(_shown, _target, 1f - Mathf.Exp(-9f * Time.unscaledDeltaTime));
            if (Mathf.Abs(_shown - _target) < 0.0005f)
            {
                _shown = _target;
                enabled = false;
            }

            Render();
        }

        // 움직이는 동안은 막대 위치에 맞춘 숫자를, 멈추면 받은 값 그대로를 보여 줘요.
        private void Render()
        {
            bool settled = Mathf.Approximately(_shown, _target);
            _fill.gameObject.SetActive(Mathf.Max(_shown, _target) > 0f);
            _fill.anchorMax = new Vector2(_shown, 1f);
            _value.text = settled ? _valueText : Mathf.RoundToInt(_shown * 100f).ToString();
        }
    }
}
