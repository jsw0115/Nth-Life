using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NthLife.UI
{
    /// <summary>
    /// 게이지 한 줄: 이름 + 막대 + 숫자(0~100). 경고면 빨간색 + "경고" 글자 (화면 명세 2장, UI/UX 설계 7장).
    /// </summary>
    public sealed class GaugeBar : MonoBehaviour
    {
        private const float LabelMinFontSize = 7f; // 게이지 이름이 줄어드는 가장 작은 크기 (시안 단위, 초안, 결정 704)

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
            FitLabel(warning);
        }

        /// <summary>글자 크기를 바꾼 뒤 경고 꼬리표 폭을 다시 맞춰요 (결정 704).</summary>
        public void Refit() => FitLabel(_warnTag.activeSelf);

        // 이름("체력 최대 110")은 좁으면 줄여 한 줄이고 경고 꼬리표는 안 줄어요. 저장된 씬에도 걸리게 보여 줄 때 맞춰요
        // (결정 704).
        private void FitLabel(bool warning)
        {
            UiFactory.ShrinkToFit(UiFactory.NoWrap(_label), LabelMinFontSize);
            if (warning)
            {
                TMP_Text tag = _warnTag.GetComponentInChildren<TMP_Text>(true);
                float width = tag.preferredWidth + _warnTag.GetComponent<LayoutGroup>().padding.horizontal;
                UiFactory.Size(_warnTag.transform, width / UiTheme.Unit, -1f);
            }
        }
    }
}
