using System.Collections.Generic;
using UnityEngine;

namespace NthLife.UI
{
    /// <summary>
    /// 도트 그림을 한 점씩 찍는 작은 캔버스예요 (결정 305). 점은 Color32 한 칸이고 y는 아래로 늘어요(위가 0).
    /// 도형은 안티앨리어싱 없이 점 중심이 도형 안이면 찍어서 늘 또렷한 도트가 돼요.
    /// 캐릭터(PixelFigure)와 마을 방(PixelScenes)이 모두 이걸로 그려요.
    /// </summary>
    public sealed class PixelCanvas
    {
        private readonly Color32[] _px;

        /// <summary>가로 점 수.</summary>
        public int Width { get; }

        /// <summary>세로 점 수.</summary>
        public int Height { get; }

        public PixelCanvas(int width, int height)
        {
            Width = width;
            Height = height;
            _px = new Color32[width * height];
        }

        /// <summary>"#RRGGBB"를 색으로 (틀리면 fallback).</summary>
        public static Color32 Hex(string hex, Color32 fallback)
        {
            Color parsed = default;
            bool ok = !string.IsNullOrEmpty(hex) && ColorUtility.TryParseHtmlString(hex, out parsed);
            return ok ? (Color32)parsed : fallback;
        }

        /// <summary>0xRRGGBB를 색으로.</summary>
        public static Color32 Rgb(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);

        /// <summary>밝기를 곱해요 (1보다 작으면 어둡게). 도트의 그림자색·하이라이트색을 만들 때 써요.</summary>
        public static Color32 Shade(Color32 c, float factor)
        {
            return new Color32(Mul(c.r, factor), Mul(c.g, factor), Mul(c.b, factor), c.a);
        }

        /// <summary>두 색 사이 (t=0이면 a).</summary>
        public static Color32 Mix(Color32 a, Color32 b, float t)
        {
            return Color32.Lerp(a, b, t);
        }

        /// <summary>점 하나의 색. 범위 밖이면 투명이에요.</summary>
        public Color32 Get(int x, int y) => InRange(x, y) ? _px[y * Width + x] : default;

        /// <summary>점 하나를 찍어요. 범위 밖은 무시해요.</summary>
        public void Set(int x, int y, Color32 c)
        {
            if (InRange(x, y))
            {
                _px[y * Width + x] = c;
            }
        }

        /// <summary>네모를 채워요 (x, y는 왼쪽 위).</summary>
        public void Rect(int x, int y, int w, int h, Color32 c)
        {
            for (int j = 0; j < h; j++)
            {
                for (int i = 0; i < w; i++)
                {
                    Set(x + i, y + j, c);
                }
            }
        }

        /// <summary>타원을 채워요. 중심 (cx, cy)와 반지름은 점 단위(실수)예요.</summary>
        public void Ellipse(float cx, float cy, float rx, float ry, Color32 c)
        {
            for (int y = Mathf.FloorToInt(cy - ry); y <= Mathf.CeilToInt(cy + ry); y++)
            {
                for (int x = Mathf.FloorToInt(cx - rx); x <= Mathf.CeilToInt(cx + rx); x++)
                {
                    float dx = (x + 0.5f - cx) / rx;
                    float dy = (y + 0.5f - cy) / ry;
                    if (dx * dx + dy * dy <= 1f)
                    {
                        Set(x, y, c);
                    }
                }
            }
        }

        /// <summary>다각형을 채워요 (홀짝 규칙, 점 중심 기준). 마름모·평행사변형 같은 등각 면을 그릴 때 써요.</summary>
        public void Poly(IList<Vector2> points, Color32 c)
        {
            float top = float.MaxValue;
            float bottom = float.MinValue;
            foreach (Vector2 p in points)
            {
                top = Mathf.Min(top, p.y);
                bottom = Mathf.Max(bottom, p.y);
            }

            var cuts = new List<float>();
            for (int y = Mathf.FloorToInt(top); y <= Mathf.CeilToInt(bottom); y++)
            {
                Crossings(points, y + 0.5f, cuts);
                for (int k = 0; k + 1 < cuts.Count; k += 2)
                {
                    for (int x = Mathf.RoundToInt(cuts[k]); x < Mathf.RoundToInt(cuts[k + 1]); x++)
                    {
                        Set(x, y, c);
                    }
                }
            }
        }

        /// <summary>한 점 두께의 선을 그어요.</summary>
        public void Line(int x0, int y0, int x1, int y1, Color32 c)
        {
            int dx = Mathf.Abs(x1 - x0);
            int dy = -Mathf.Abs(y1 - y0);
            int sx = x0 < x1 ? 1 : -1;
            int sy = y0 < y1 ? 1 : -1;
            int err = dx + dy;
            while (true)
            {
                Set(x0, y0, c);
                if (x0 == x1 && y0 == y1)
                {
                    return;
                }

                int e2 = 2 * err;
                if (e2 >= dy)
                {
                    err += dy;
                    x0 += sx;
                }

                if (e2 <= dx)
                {
                    err += dx;
                    y0 += sy;
                }
            }
        }

        /// <summary>
        /// 그림 둘레에 한 점 외곽선을 둘러요. 색은 닿은 점의 색을 진하게 한 색이라
        /// 머리카락 둘레는 짙은 갈색, 옷 둘레는 옷색의 진한 색이 돼요 (도트 그림의 "선택 외곽선").
        /// </summary>
        public void Outline(float darkness)
        {
            var edge = new List<(int, int, Color32)>();
            for (int y = -1; y <= Height; y++)
            {
                for (int x = -1; x <= Width; x++)
                {
                    if (Get(x, y).a == 0 && Neighbour(x, y, out Color32 near))
                    {
                        edge.Add((x, y, Shade(near, darkness)));
                    }
                }
            }

            foreach ((int x, int y, Color32 c) in edge)
            {
                Set(x, y, c);
            }
        }

        /// <summary>가로로 뒤집은 복사본을 돌려줘요.</summary>
        public PixelCanvas Mirrored()
        {
            var copy = new PixelCanvas(Width, Height);
            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    copy.Set(Width - 1 - x, y, Get(x, y));
                }
            }

            return copy;
        }

        /// <summary>
        /// 점 필터 Texture2D로 바꿔요. 위가 0인 캔버스를 Unity 좌표(아래가 0)로 뒤집고,
        /// 확대해도 번지지 않게 Point 필터와 Clamp를 써요.
        /// </summary>
        public Texture2D ToTexture(string name)
        {
            var texture = new Texture2D(Width, Height, TextureFormat.RGBA32, false)
            {
                name = name,
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave,
            };
            var rows = new Color32[_px.Length];
            for (int y = 0; y < Height; y++)
            {
                System.Array.Copy(_px, y * Width, rows, (Height - 1 - y) * Width, Width);
            }

            texture.SetPixels32(rows);
            texture.Apply(false, false);
            return texture;
        }

        private bool InRange(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height;

        private bool Neighbour(int x, int y, out Color32 color)
        {
            color = Get(x, y - 1);
            if (color.a > 0)
            {
                return true;
            }

            color = Get(x - 1, y);
            if (color.a > 0)
            {
                return true;
            }

            color = Get(x + 1, y);
            if (color.a > 0)
            {
                return true;
            }

            color = Get(x, y + 1);
            return color.a > 0;
        }

        private static void Crossings(IList<Vector2> points, float y, List<float> cuts)
        {
            cuts.Clear();
            for (int i = 0; i < points.Count; i++)
            {
                Vector2 a = points[i];
                Vector2 b = points[(i + 1) % points.Count];
                if ((a.y <= y && b.y > y) || (b.y <= y && a.y > y))
                {
                    cuts.Add(a.x + (y - a.y) / (b.y - a.y) * (b.x - a.x));
                }
            }

            cuts.Sort();
        }

        private static byte Mul(byte value, float factor)
        {
            return (byte)Mathf.Clamp(Mathf.RoundToInt(value * factor), 0, 255);
        }
    }
}
