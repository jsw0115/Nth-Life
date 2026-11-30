using UnityEngine;
using UnityEngine.UI;

namespace NthLife.UI
{
    /// <summary>
    /// 두꺼운 테두리 + 딱딱한 그림자 상자예요 (시안의 카드 모양). 테두리 이미지 위에 안쪽 바탕을 겹쳐 그려요.
    /// </summary>
    public sealed class ClayBox : MonoBehaviour
    {
        [SerializeField] private Image _line;
        [SerializeField] private Image _fill;
        [SerializeField] private Shadow _shadow;

        /// <summary>상자 RectTransform.</summary>
        public RectTransform Rect => (RectTransform)transform;

        /// <summary>테두리 이미지 (버튼의 눌림 영역으로도 씀).</summary>
        public Image Line => _line;

        /// <summary>안쪽 바탕 이미지.</summary>
        public Image Fill => _fill;

        /// <summary>
        /// 만들 때 한 번 불러요.
        /// </summary>
        public void Init(Image line, Image fill, Shadow shadow)
        {
            _line = line;
            _fill = fill;
            _shadow = shadow;
        }

        /// <summary>
        /// 바탕과 테두리 색을 바꿔요.
        /// </summary>
        public void SetColors(Color fill, Color line)
        {
            _fill.color = fill;
            _line.color = line;
        }

        /// <summary>
        /// 그림자를 켜거나 꺼요.
        /// </summary>
        public void SetShadow(bool visible)
        {
            if (_shadow != null)
            {
                _shadow.enabled = visible;
            }
        }
    }
}
