using UnityEngine;
using UnityEngine.UI;

namespace NthLife.UI
{
    /// <summary>배경에 떠 있는 조각의 종류.</summary>
    public enum FloaterKind
    {
        /// <summary>크고 옅은 색 얼룩. 천천히 맴돌아요.</summary>
        Blob,

        /// <summary>비눗방울. 위로 올라가며 흔들려요.</summary>
        Bubble,

        /// <summary>하트. 위로 올라가며 기울어져요.</summary>
        Heart,

        /// <summary>반짝이. 제자리에서 깜빡여요.</summary>
        Sparkle,
    }

    /// <summary>조각 하나의 값 묶음이에요. 위치(X, Y)는 화면 크기에 대한 비율(0~1)이에요.</summary>
    public struct FloaterSpec
    {
        public FloaterKind Kind;
        public float X;
        public float Y;
        public float Speed;
        public float SwaySpeed;
        public float Sway;
        public float Phase;
        public float Tilt;
        public float Alpha;
        public float Size;
        public Color Tint;
    }

    /// <summary>
    /// 배경에 떠다니는 조각 하나예요. 위치와 모양을 시간(clock)에서 바로 계산해서 오차가 쌓이지 않아요.
    /// </summary>
    public sealed class Floater
    {
        private readonly FloaterSpec _spec;
        private readonly Image _image;
        private readonly RectTransform _rect;

        /// <summary>
        /// 이미지를 왼쪽 아래 기준 위치로 맞추고 크기를 정해요.
        /// </summary>
        public Floater(FloaterSpec spec, Image image)
        {
            _spec = spec;
            _image = image;
            _image.raycastTarget = false;
            _rect = (RectTransform)image.transform;
            _rect.anchorMin = Vector2.zero;
            _rect.anchorMax = Vector2.zero;
            _rect.pivot = new Vector2(0.5f, 0.5f);
            _rect.sizeDelta = new Vector2(spec.Size, spec.Size);
        }

        /// <summary>
        /// clock(초)와 배경 크기(area)에 맞춰 위치·크기·투명도를 바꿔요.
        /// </summary>
        public void Tick(float clock, Vector2 area)
        {
            switch (_spec.Kind)
            {
                case FloaterKind.Blob:
                    Wander(clock, area);
                    break;
                case FloaterKind.Sparkle:
                    Twinkle(clock, area);
                    break;
                default:
                    Rise(clock, area);
                    break;
            }
        }

        private void Wander(float clock, Vector2 area)
        {
            float x = Mathf.Sin(clock * _spec.Speed + _spec.Phase);
            float y = Mathf.Cos(clock * _spec.SwaySpeed + _spec.Phase * 1.7f);
            _rect.anchoredPosition = new Vector2(_spec.X * area.x, _spec.Y * area.y) + new Vector2(x, y) * _spec.Sway;
            Apply(_spec.Alpha, 1f + 0.06f * Mathf.Sin(clock * _spec.Speed * 1.3f + _spec.Phase), 0f);
        }

        // 아래에서 위로 올라가다 끝에서 사라지고 다시 아래에서 나타나요.
        private void Rise(float clock, Vector2 area)
        {
            float progress = Mathf.Repeat(_spec.Y + clock * _spec.Speed, 1f);
            float wave = Mathf.Sin(clock * _spec.SwaySpeed + _spec.Phase);
            float y = Mathf.Lerp(-_spec.Size, area.y + _spec.Size, progress);
            _rect.anchoredPosition = new Vector2(_spec.X * area.x + wave * _spec.Sway, y);
            float fade = Mathf.Clamp01(Mathf.Sin(progress * Mathf.PI) * 3f);
            Apply(_spec.Alpha * fade, 1f + 0.06f * Mathf.Sin(clock * 2f + _spec.Phase), wave * _spec.Tilt);
        }

        private void Twinkle(float clock, Vector2 area)
        {
            float wave = 0.5f + 0.5f * Mathf.Sin(clock * _spec.Speed + _spec.Phase);
            wave *= wave;
            _rect.anchoredPosition = new Vector2(_spec.X * area.x, _spec.Y * area.y);
            float tilt = Mathf.Sin(clock * _spec.SwaySpeed + _spec.Phase) * _spec.Tilt;
            Apply(_spec.Alpha * (0.1f + 0.9f * wave), 0.5f + 0.7f * wave, tilt);
        }

        private void Apply(float alpha, float scale, float degrees)
        {
            _image.color = new Color(_spec.Tint.r, _spec.Tint.g, _spec.Tint.b, alpha);
            _rect.localScale = new Vector3(scale, scale, 1f);
            _rect.localRotation = Quaternion.Euler(0f, 0f, degrees);
        }
    }
}
