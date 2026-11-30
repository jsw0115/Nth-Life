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
        /// 이름, 값, 색, 경고를 보여 줘요.
        /// </summary>
        public void Show(string name, int value, Color color, bool warning)
        {
            Color ink = warning ? UiTheme.DangerInk : UiTheme.Ink;
            _label.text = name;
            _label.color = ink;
            _value.text = value.ToString();
            _value.color = ink;
            _warnTag.SetActive(warning);
            _fillImage.color = warning ? UiTheme.Danger : color;
            _fill.gameObject.SetActive(value > 0);
            _fill.anchorMax = new Vector2(Mathf.Clamp01(value / 100f), 1f);
        }
    }
}
