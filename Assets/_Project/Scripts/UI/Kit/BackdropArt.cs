using System;
using UnityEngine;

namespace NthLife.UI
{
    /// <summary>
    /// 움직이는 배경에 쓰는 그림을 코드로 구워요 (그림 파일 없이, 제안).
    /// 모양 함수의 좌표 x, y는 -1~1이고 y가 위쪽이에요. 값은 그 점의 투명도(0~1)예요.
    /// </summary>
    public static class BackdropArt
    {
        private const int Samples = 2;
        private const float DotRadius = 0.28f;
        private const float GradientSplit = 0.55f;

        /// <summary>
        /// 모양 함수로 흰색 + 투명도 텍스처를 구워요. 한 픽셀을 2×2로 나눠 평균을 내서 가장자리가 부드러워요.
        /// </summary>
        public static Texture2D Bake(string name, int size, Func<float, float, float> alphaAt, TextureWrapMode wrap)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.name = name;
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = wrap;
            var pixels = new Color32[size * size];
            for (int i = 0; i < pixels.Length; i++)
            {
                float alpha = Coverage(alphaAt, i % size, i / size, size);
                pixels[i] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Clamp01(alpha) * 255f));
            }

            texture.SetPixels32(pixels);
            texture.Apply(false);
            return texture;
        }

        /// <summary>
        /// 위·가운데·아래 세 색을 세로로 이어요. 가운데는 위에서 55% 지점이에요.
        /// </summary>
        public static Texture2D Gradient(Color top, Color middle, Color bottom, int rows)
        {
            var texture = new Texture2D(2, rows, TextureFormat.RGBA32, false);
            texture.name = "Backdrop Gradient";
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color[2 * rows];
            for (int row = 0; row < rows; row++)
            {
                float fromTop = 1f - row / (float)(rows - 1);
                pixels[row * 2] = pixels[row * 2 + 1] = GradientAt(fromTop, top, middle, bottom);
            }

            texture.SetPixels(pixels);
            texture.Apply(false);
            return texture;
        }

        /// <summary>
        /// 텍스처를 스프라이트로 감싸요 (중심 기준, 100픽셀 = 1유닛).
        /// </summary>
        public static Sprite ToSprite(Texture2D texture)
        {
            var rect = new Rect(0f, 0f, texture.width, texture.height);
            return Sprite.Create(texture, rect, new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
        }

        /// <summary>가운데가 진하고 가장자리로 부드럽게 사라지는 둥근 빛.</summary>
        public static float Soft(float x, float y)
        {
            float r = Mathf.Sqrt(x * x + y * y);
            return r >= 1f ? 0f : Mathf.SmoothStep(1f, 0f, r);
        }

        /// <summary>테두리가 진하고 속이 비치는 비눗방울 (왼쪽 위에 반짝임).</summary>
        public static float Bubble(float x, float y)
        {
            float r = Mathf.Sqrt(x * x + y * y);
            if (r > 1f)
            {
                return 0f;
            }

            float rim = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.72f, 1f, r));
            float gloss = Mathf.Sqrt((x + 0.38f) * (x + 0.38f) + (y - 0.4f) * (y - 0.4f));
            float shine = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.05f, 0.2f, gloss));
            return Mathf.Max(Mathf.Lerp(0.2f, 0.8f, rim), shine * 0.95f);
        }

        /// <summary>하트 (끝이 아래). 식은 (x²+y²-1)³ - x²y³ ≤ 0이고, 그림이 -1~1에 들어오게 늘렸어요.</summary>
        public static float Heart(float x, float y)
        {
            float hx = x * 1.2f;
            float hy = y * 1.15f + 0.13f;
            float a = hx * hx + hy * hy - 1f;
            return a * a * a - hx * hx * hy * hy * hy <= 0f ? 1f : 0f;
        }

        /// <summary>네 갈래 반짝이 별. 식은 |x|^0.55 + |y|^0.55 ≤ 1이고, 가운데에 옅은 빛을 더해요.</summary>
        public static float Sparkle(float x, float y)
        {
            bool inside = Mathf.Pow(Mathf.Abs(x), 0.55f) + Mathf.Pow(Mathf.Abs(y), 0.55f) <= 1f;
            return Mathf.Max(inside ? 1f : 0f, Soft(x, y) * 0.3f);
        }

        /// <summary>
        /// 점무늬 한 장. 가운데와 네 모서리에 점이 있어서 이어 붙이면 엇갈린 물방울 무늬가 돼요.
        /// </summary>
        public static float Dots(float x, float y)
        {
            float center = Mathf.Sqrt(x * x + y * y);
            float cx = 1f - Mathf.Abs(x);
            float cy = 1f - Mathf.Abs(y);
            float corner = Mathf.Sqrt(cx * cx + cy * cy);
            return Mathf.Min(center, corner) <= DotRadius ? 1f : 0f;
        }

        /// <summary>가장자리를 살짝 어둡게 하는 틀 (최대 22%).</summary>
        public static float Vignette(float x, float y)
        {
            float r = Mathf.Sqrt(x * x + y * y) / 1.4142f;
            return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.55f, 1f, r)) * 0.22f;
        }

        private static float Coverage(Func<float, float, float> alphaAt, int px, int py, int size)
        {
            float sum = 0f;
            for (int sy = 0; sy < Samples; sy++)
            {
                for (int sx = 0; sx < Samples; sx++)
                {
                    float x = (px + (sx + 0.5f) / Samples) / size * 2f - 1f;
                    float y = (py + (sy + 0.5f) / Samples) / size * 2f - 1f;
                    sum += alphaAt(x, y);
                }
            }

            return sum / (Samples * Samples);
        }

        private static Color GradientAt(float fromTop, Color top, Color middle, Color bottom)
        {
            if (fromTop < GradientSplit)
            {
                return Color.Lerp(top, middle, Mathf.SmoothStep(0f, 1f, fromTop / GradientSplit));
            }

            float t = (fromTop - GradientSplit) / (1f - GradientSplit);
            return Color.Lerp(middle, bottom, Mathf.SmoothStep(0f, 1f, t));
        }
    }
}
