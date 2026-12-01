using System;
using System.Collections.Generic;
using NthLife.Characters;
using UnityEngine;

namespace NthLife.UI.Editor
{
    /// <summary>
    /// 자홍색 단색 배경의 원화를 투명 배경 Sprite 크기로 바꾸는 계산이에요 (아트 가이드 4·5장).
    /// 픽셀 배열은 Unity처럼 아래 줄부터예요.
    /// </summary>
    public static class SpriteCutout
    {
        // 생성 모델의 배경은 키 값이 150대까지 흔들려요. 캐릭터 색(피부, 분홍)은 100 아래예요.
        private const int KeyHigh = 140;
        private const int KeyLow = 40;
        // 이보다 자홍색 기가 강하면 배경 옆이 아니어도 빼요 (좁은 틈).
        private const int KeySpill = 80;
        private const int EdgeRadius = 2;
        private const byte VisibleAlpha = 8;

        private static readonly Dictionary<string, float> s_heights = new Dictionary<string, float>
        {
            { "elementary", 0.70f }, { "middle", 0.80f }, { "high", 0.86f },
            { "university", 0.93f }, { "worker", 0.96f }, { "senior", 0.92f },
        };

        private static readonly Dictionary<string, float> s_actions = new Dictionary<string, float>
        {
            { "idle", 1f }, { "walk", 1f }, { "study", 0.85f }, { "play", 1f }, { "sports", 1f },
            { "draw", 0.9f }, { "rest", 0.75f }, { "tired", 0.9f },
        };

        /// <summary>캔버스 아래에 남기는 여백.</summary>
        public static int FootMargin(int canvasHeight) => canvasHeight / 50;

        /// <summary>자홍색 배경을 투명하게 하고 가장자리의 자홍색 기를 빼요.</summary>
        public static Color32[] RemoveKey(Color32[] pixels, int width, int height)
        {
            var result = new Color32[pixels.Length];
            for (int i = 0; i < pixels.Length; i++)
            {
                int keyness = Keyness(pixels[i]);
                if (keyness >= KeyHigh)
                {
                    continue;
                }

                bool tinted = keyness > KeySpill
                    || (keyness > KeyLow && NearBackground(pixels, width, height, i));
                result[i] = tinted ? Despill(pixels[i], keyness) : pixels[i];
            }

            return result;
        }

        /// <summary>보이는 픽셀을 둘러싼 사각형. 없으면 크기 0.</summary>
        public static RectInt OpaqueBounds(Color32[] pixels, int width, int height)
        {
            int left = width, bottom = height, right = -1, top = -1;
            for (int i = 0; i < pixels.Length; i++)
            {
                if (pixels[i].a > VisibleAlpha)
                {
                    left = Math.Min(left, i % width);
                    right = Math.Max(right, i % width);
                    bottom = Math.Min(bottom, i / width);
                    top = Math.Max(top, i / width);
                }
            }

            return right < 0 ? default : new RectInt(left, bottom, right - left + 1, top - bottom + 1);
        }

        /// <summary>캐릭터를 잘라 캔버스 아래 가운데에 정한 키로 놓아요. 너무 넓으면 폭에 맞춰 줄여요.</summary>
        public static Color32[] Normalize(
            Color32[] pixels, int width, int height, int canvasWidth, int canvasHeight, float heightRatio)
        {
            RectInt box = OpaqueBounds(pixels, width, height);
            if (box.width == 0)
            {
                throw new InvalidOperationException("캐릭터가 없는 그림이에요.");
            }

            float scale = Math.Min(canvasHeight * heightRatio / box.height, (float)canvasWidth / box.width);
            var size = new Vector2Int(Mathf.RoundToInt(box.width * scale), Mathf.RoundToInt(box.height * scale));
            var origin = new Vector2Int((canvasWidth - size.x) / 2, FootMargin(canvasHeight));
            var result = new Color32[canvasWidth * canvasHeight];
            for (int y = 0; y < size.y && origin.y + y < canvasHeight; y++)
            {
                for (int x = 0; x < size.x; x++)
                {
                    int target = (origin.y + y) * canvasWidth + origin.x + x;
                    result[target] = Sample(pixels, width, box, Area(x, y, scale, box));
                }
            }

            return result;
        }

        /// <summary>왼쪽부터 인물마다 차지하는 가로 범위 [시작, 끝). 아주 좁은 얼룩은 빼요.</summary>
        public static Vector2Int[] SplitColumns(Color32[] pixels, int width, int height)
        {
            int narrowest = Math.Max(2, width / 50);
            var runs = new List<Vector2Int>();
            int start = -1;
            for (int x = 0; x <= width; x++)
            {
                bool filled = x < width && ColumnFilled(pixels, width, height, x);
                if (filled && start < 0)
                {
                    start = x;
                }
                else if (!filled && start >= 0)
                {
                    if (x - start >= narrowest)
                    {
                        runs.Add(new Vector2Int(start, x));
                    }

                    start = -1;
                }
            }

            return runs.ToArray();
        }

        /// <summary>정한 가로 범위 밖을 투명하게 해요.</summary>
        public static Color32[] Isolate(Color32[] pixels, int width, Vector2Int columns)
        {
            var result = new Color32[pixels.Length];
            for (int i = 0; i < pixels.Length; i++)
            {
                int x = i % width;
                result[i] = x >= columns.x && x < columns.y ? pixels[i] : default;
            }

            return result;
        }

        /// <summary>
        /// 파일 이름의 그림 이름들. "female_elementary+middle+high"는 세 개, 동작 시트
        /// "female_high_science_study"는 "_1", "_2" 두 개예요. 모르는 이름이면 빈 목록이에요.
        /// </summary>
        public static string[] SheetKeys(string fileName)
        {
            string[] parts = fileName.Split('_');
            string[] keys = Array.Empty<string>();
            if (parts.Length == 2)
            {
                keys = Array.ConvertAll(parts[1].Split('+'), stage => parts[0] + "_" + stage);
            }
            else if (parts.Length > 2)
            {
                keys = new[] { fileName + "_1", fileName + "_2" };
            }

            return Array.TrueForAll(keys, key => HeightRatio(key) > 0f) ? keys : Array.Empty<string>();
        }

        /// <summary>그림 이름("female_middle", "female_middle_rest_1")의 키 비율. 모르는 이름이면 0.</summary>
        public static float HeightRatio(string key)
        {
            string[] parts = key.Split('_');
            if (parts.Length < 2 || CharacterKeys.For(parts[0], parts[1]) == null
                || !s_heights.TryGetValue(parts[1], out float ratio))
            {
                return 0f;
            }

            return parts.Length == 2 ? ratio : ratio * ActionRatio(parts);
        }

        // 동작 그림은 "성별_단계[_계열]_동작_번호"예요. 앉거나 숙인 동작은 작게 놓아요.
        // shortcut: 동작마다 고정 비율, 프레임마다 키가 크게 다른 그림이 나오면 시트 공통 배율로 바꿔요.
        private static float ActionRatio(string[] parts)
        {
            bool framed = parts.Length <= 5 && (parts[parts.Length - 1] == "1" || parts[parts.Length - 1] == "2");
            return framed && s_actions.TryGetValue(parts[parts.Length - 2], out float ratio) ? ratio : 0f;
        }

        private static bool ColumnFilled(Color32[] pixels, int width, int height, int x)
        {
            for (int y = 0; y < height; y++)
            {
                if (pixels[y * width + x].a > VisibleAlpha)
                {
                    return true;
                }
            }

            return false;
        }

        private static int Keyness(Color32 color) => Math.Min(color.r, color.b) - color.g;

        private static bool NearBackground(Color32[] pixels, int width, int height, int index)
        {
            int cx = index % width, cy = index / width;
            for (int y = Math.Max(0, cy - EdgeRadius); y <= Math.Min(height - 1, cy + EdgeRadius); y++)
            {
                for (int x = Math.Max(0, cx - EdgeRadius); x <= Math.Min(width - 1, cx + EdgeRadius); x++)
                {
                    if (Keyness(pixels[y * width + x]) >= KeyHigh)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private static Color32 Despill(Color32 color, int keyness)
        {
            var alpha = (byte)(color.a * (255 - keyness) / 255);
            return new Color32((byte)(color.r - keyness), color.g, (byte)(color.b - keyness), alpha);
        }

        // 캔버스의 한 점이 덮는 원본 영역이에요 (적어도 1픽셀).
        private static RectInt Area(int x, int y, float scale, RectInt box)
        {
            int left = Math.Min(box.width - 1, (int)(x / scale));
            int bottom = Math.Min(box.height - 1, (int)(y / scale));
            int right = Math.Max(left + 1, Math.Min(box.width, Mathf.CeilToInt((x + 1) / scale)));
            int top = Math.Max(bottom + 1, Math.Min(box.height, Mathf.CeilToInt((y + 1) / scale)));
            return new RectInt(box.x + left, box.y + bottom, right - left, top - bottom);
        }

        // 투명한 점의 색이 섞이지 않게 알파를 곱해 평균을 내요.
        private static Color32 Sample(Color32[] pixels, int width, RectInt box, RectInt area)
        {
            long r = 0, g = 0, b = 0, a = 0;
            for (int y = area.yMin; y < area.yMax; y++)
            {
                for (int x = area.xMin; x < area.xMax; x++)
                {
                    Color32 color = pixels[y * width + x];
                    r += color.r * color.a;
                    g += color.g * color.a;
                    b += color.b * color.a;
                    a += color.a;
                }
            }

            return a == 0 ? default : new Color32(
                (byte)(r / a), (byte)(g / a), (byte)(b / a), (byte)(a / (area.width * area.height)));
        }
    }
}
