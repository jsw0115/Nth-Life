using System;
using UnityEngine;

namespace NthLife.UI.Editor
{
    /// <summary>
    /// tools/figma_screens의 도형 JSON을 PNG 픽셀로 그려요. 좌표는 위에서 아래예요.
    /// 도형 가장자리까지의 거리로 점의 덮는 정도를 정해 부드럽게 그려요.
    /// </summary>
    public static class VectorRaster
    {
        /// <summary>도형 하나. rect는 [x,y,w,h], circle은 [x,y,r], poly는 점 좌표들이에요. stroke·ink는 없어도 돼요.</summary>
        [Serializable]
        public sealed class Shape
        {
            public string kind;
            public string fill;
            public float alpha;
            public float[] points;
            public float stroke; // 0보다 크면 이 도형만의 테두리 굵기 (캐릭터 부품)
            public string ink;
        }

        /// <summary>투명 바탕에 도형을 차례로 그려요. stroke가 0보다 크면 ink 색 테두리를 더해요.</summary>
        public static Color32[] Render(Shape[] shapes, int width, int height, int scale, float stroke, string ink)
        {
            var pixels = new Color[width * scale * height * scale];
            Color line = stroke > 0f ? Parse(ink) : Color.clear;
            foreach (Shape shape in shapes)
            {
                bool own = shape.stroke > 0f;
                Color edge = own ? Parse(shape.ink) : line;
                float half = (own ? shape.stroke : stroke) / 2f;
                Paint(pixels, new Vector2Int(width * scale, height * scale), scale, shape, half, edge);
            }

            return Array.ConvertAll(pixels, color => (Color32)color);
        }

        private static void Paint(
            Color[] pixels, Vector2Int size, int scale, Shape shape, float half, Color line)
        {
            float[] points = Outline(shape);
            Rect box = Bounds(shape.kind, points, half + 1f);
            Color fill = Parse(shape.fill);
            float alpha = shape.alpha > 0f ? shape.alpha : 1f;
            for (int row = Math.Max(0, (int)(box.yMin * scale)); row < Math.Min(size.y, box.yMax * scale); row++)
            {
                for (int x = Math.Max(0, (int)(box.xMin * scale)); x < Math.Min(size.x, box.xMax * scale); x++)
                {
                    var point = new Vector2((x + 0.5f) / scale, (row + 0.5f) / scale);
                    float distance = Distance(shape.kind, points, point);
                    float cover = Mathf.Clamp01(0.5f - (distance - half) * scale);
                    if (cover <= 0f)
                    {
                        continue;
                    }

                    float edge = half > 0f ? Mathf.Clamp01(0.5f + (distance + half) * scale) : 0f;
                    Color color = Color.Lerp(fill, line, edge);
                    int index = (size.y - 1 - row) * size.x + x;
                    pixels[index] = Over(pixels[index], color, cover * alpha);
                }
            }
        }

        private static Color Over(Color under, Color color, float alpha)
        {
            float total = alpha + under.a * (1f - alpha);
            Color mixed = (color * alpha + under * (under.a * (1f - alpha))) / total;
            mixed.a = total;
            return mixed;
        }

        private static float[] Outline(Shape shape)
        {
            float[] p = shape.points;
            return shape.kind == "rect"
                ? new[] { p[0], p[1], p[0] + p[2], p[1], p[0] + p[2], p[1] + p[3], p[0], p[1] + p[3] }
                : p;
        }

        private static Rect Bounds(string kind, float[] p, float pad)
        {
            if (kind == "circle")
            {
                float reach = p[2] + pad;
                return new Rect(p[0] - reach, p[1] - reach, reach * 2f, reach * 2f);
            }

            Vector2 min = new Vector2(p[0], p[1]), max = min;
            for (int i = 2; i < p.Length; i += 2)
            {
                min = Vector2.Min(min, new Vector2(p[i], p[i + 1]));
                max = Vector2.Max(max, new Vector2(p[i], p[i + 1]));
            }

            return Rect.MinMaxRect(min.x - pad, min.y - pad, max.x + pad, max.y + pad);
        }

        // 도형 가장자리까지의 거리. 안쪽이면 음수예요.
        private static float Distance(string kind, float[] p, Vector2 point)
        {
            if (kind == "circle")
            {
                return Vector2.Distance(point, new Vector2(p[0], p[1])) - p[2];
            }

            float nearest = float.MaxValue;
            bool inside = false;
            for (int i = 0, j = p.Length - 2; i < p.Length; j = i, i += 2)
            {
                var a = new Vector2(p[j], p[j + 1]);
                var b = new Vector2(p[i], p[i + 1]);
                Vector2 edge = b - a;
                float t = Mathf.Clamp01(Vector2.Dot(point - a, edge) / edge.sqrMagnitude);
                nearest = Mathf.Min(nearest, Vector2.Distance(point, a + edge * t));
                if (a.y > point.y != b.y > point.y && point.x < a.x + edge.x * (point.y - a.y) / edge.y)
                {
                    inside = !inside;
                }
            }

            return inside ? -nearest : nearest;
        }

        private static Color Parse(string hex)
        {
            if (!ColorUtility.TryParseHtmlString(hex, out Color color))
            {
                throw new FormatException("색 값이 잘못됐어요: " + hex);
            }

            return color;
        }

        /// <summary>픽셀을 PNG로 저장하고 Sprite로 가져와요.</summary>
        public static Sprite SaveSprite(string path, Color32[] pixels, int width, int height)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.SetPixels32(pixels);
            System.IO.File.WriteAllBytes(path, texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
            UnityEditor.AssetDatabase.ImportAsset(path);
            var importer = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(path);
            importer.textureType = UnityEditor.TextureImporterType.Sprite;
            importer.spriteImportMode = UnityEditor.SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
            return UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}
