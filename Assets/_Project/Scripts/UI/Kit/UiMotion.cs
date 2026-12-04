using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace NthLife.UI
{
    /// <summary>
    /// 화면 움직임에 쓰는 이징 함수와 짧은 코루틴이에요 (제안, 수치는 초안).
    /// 시간은 Time.timeScale과 상관없이 흘러요 (unscaled).
    /// </summary>
    public static class UiMotion
    {
        /// <summary>화면이 나타나는 시간(초).</summary>
        public const float EnterSeconds = 0.28f;

        /// <summary>카드 하나가 톡 튀어나오는 시간(초).</summary>
        public const float PopSeconds = 0.34f;

        /// <summary>카드가 차례로 나올 때 카드 사이 간격(초).</summary>
        public const float PopStagger = 0.045f;

        private const float Overshoot = 1.70158f;

        /// <summary>처음엔 빠르고 끝에서 부드럽게 멈춰요.</summary>
        public static float OutCubic(float x)
        {
            float inverse = 1f - Mathf.Clamp01(x);
            return 1f - inverse * inverse * inverse;
        }

        /// <summary>목표를 살짝 넘었다가 돌아와요 (톡 튀는 느낌).</summary>
        public static float OutBack(float x)
        {
            float k = Mathf.Clamp01(x) - 1f;
            return 1f + (Overshoot + 1f) * k * k * k + Overshoot * k * k;
        }

        /// <summary>양 끝이 부드러운 오고 가기 (숨쉬기, 흔들림).</summary>
        public static float InOutSine(float x)
        {
            return -(Mathf.Cos(Mathf.PI * Mathf.Clamp01(x)) - 1f) / 2f;
        }

        /// <summary>
        /// 투명에서 불투명으로, 아래에서 제자리로 올라와요. 코루틴을 시작한 그 프레임에 첫 값이 들어가서 깜빡이지 않아요.
        /// </summary>
        public static IEnumerator Enter(CanvasGroup group, RectTransform rect, float duration, float rise)
        {
            for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
            {
                float k = OutCubic(t / duration);
                group.alpha = k;
                rect.anchoredPosition = new Vector2(0f, -rise * (1f - k));
                yield return null;
            }

            group.alpha = 1f;
            rect.anchoredPosition = Vector2.zero;
        }

        /// <summary>
        /// 칸들이 차례로 작았다가 커지며 나타나요. 크기만 바꾸니 배치에는 영향이 없어요.
        /// </summary>
        public static IEnumerator Pop(IList<RectTransform> items, float stagger, float duration, float fromScale)
        {
            float total = stagger * items.Count + duration;
            for (float t = 0f; t < total; t += Time.unscaledDeltaTime)
            {
                for (int i = 0; i < items.Count; i++)
                {
                    SetScale(items[i], Mathf.LerpUnclamped(fromScale, 1f, OutBack((t - i * stagger) / duration)));
                }

                yield return null;
            }

            for (int i = 0; i < items.Count; i++)
            {
                SetScale(items[i], 1f);
            }
        }

        private static void SetScale(RectTransform item, float scale)
        {
            // 도중에 지워진 칸(동적으로 만든 카드)은 건너뛰어요.
            if (item != null)
            {
                item.localScale = new Vector3(scale, scale, 1f);
            }
        }
    }
}
