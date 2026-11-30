using UnityEngine;

namespace NthLife.UI
{
    /// <summary>
    /// 화면 최상위 패널을 Screen.safeArea에 맞춰요 (UI/UX 설계 4장).
    /// safeArea는 픽셀 단위이고 원점은 왼쪽 아래예요 (출처 U-SA).
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class SafeAreaFitter : MonoBehaviour
    {
        private Rect _applied;

        private void Awake()
        {
            Apply();
        }

        private void Update()
        {
            if (Screen.safeArea != _applied)
            {
                Apply();
            }
        }

        private void Apply()
        {
            Rect area = Screen.safeArea;
            _applied = area;
            if (Screen.width <= 0 || Screen.height <= 0)
            {
                return;
            }

            var rect = (RectTransform)transform;
            var size = new Vector2(Screen.width, Screen.height);
            rect.anchorMin = area.position / size;
            rect.anchorMax = (area.position + area.size) / size;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
