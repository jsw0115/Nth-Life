using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace NthLife.UI.Editor
{
    /// <summary>
    /// 캐릭터 부품(tools/character_parts/parts.json, make_parts.py가 만듦)을 PNG로 그리고 부품 에셋을 만들어요
    /// (결정 297). 부품마다 그림이 있는 곳만 잘라 두고, 관절 위치를 함께 적어요.
    /// </summary>
    public static class CharacterPartAssets
    {
        private const string Folder = "Assets/_Project/Art/Characters/Parts";
        private const string SetPath = "Assets/_Project/Art/UI/CharacterParts.asset";
        private const string OutfitsPath = "Assets/_Project/Data/Outfits/outfits.json";
        private const string ToonPath = "Assets/_Project/Art/UI/CharacterToon.mat";
        private const int Scale = 4;
        private const int Pad = 2;

        private static string SourcePath =>
            Path.Combine(Application.dataPath, "..", "tools", "character_parts", "parts.json");

        /// <summary>parts.json으로 PNG와 부품 에셋을 만들어요.</summary>
        [MenuItem("NthLife/캐릭터 부품 만들기")]
        public static CharacterParts BuildSet()
        {
            var source = JsonUtility.FromJson<Source>(File.ReadAllText(SourcePath));
            source.rig.width = source.width;
            source.rig.height = source.height;
            Directory.CreateDirectory(Folder);
            CharacterParts set = AssetDatabase.LoadAssetAtPath<CharacterParts>(SetPath);
            if (set == null)
            {
                set = ScriptableObject.CreateInstance<CharacterParts>();
                AssetDatabase.CreateAsset(set, SetPath);
            }

            CharacterParts.Part[] parts = Array.ConvertAll(source.parts, part => Draw(source, part));
            set.Set(Array.FindAll(parts, part => part != null), source.rig,
                AssetDatabase.LoadAssetAtPath<TextAsset>(OutfitsPath), Toon());
            EditorUtility.SetDirty(set);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Character] 부품 {parts.Length}개를 {Folder}에 그렸어요.");
            return set;
        }

        // 3D 캐릭터를 칠하는 재질 (결정 302). 셰이더가 바뀌면 다시 연결해요.
        private static Material Toon()
        {
            Shader shader = Shader.Find("NthLife/Toon");
            var material = AssetDatabase.LoadAssetAtPath<Material>(ToonPath);
            if (material == null && shader != null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, ToonPath);
            }
            else if (material != null && shader != null)
            {
                // 셰이더 기본값(그림자 색, 외곽선 두께)이 바뀌어도 반영되게 새로 만든 값으로 덮어써요.
                material.shader = shader;
                var fresh = new Material(shader);
                material.CopyPropertiesFromMaterial(fresh);
                UnityEngine.Object.DestroyImmediate(fresh);
            }

            return material;
        }

        private static CharacterParts.Part Draw(Source source, PartSource part)
        {
            int width = source.width * Scale;
            int height = source.height * Scale;
            Color32[] pixels = VectorRaster.Render(part.shapes, source.width, source.height, Scale, 0f, null);
            RectInt box = Bounds(pixels, width, height);
            if (box.width <= 0)
            {
                Debug.LogWarning("[Character] 빈 부품이에요: " + part.name);
                return null;
            }

            string path = $"{Folder}/{part.name}.png";
            Sprite sprite = VectorRaster.SaveSprite(path, Crop(pixels, width, box), box.width, box.height);
            var joint = new Vector2(part.pivot[0], part.pivot[1]);
            var pixel = new Vector2(joint.x * Scale, (source.height - joint.y) * Scale);
            return new CharacterParts.Part
            {
                name = part.name,
                sprite = sprite,
                joint = joint,
                pivot = new Vector2((pixel.x - box.x) / box.width, (pixel.y - box.y) / box.height),
                size = new Vector2(box.width, box.height) / Scale,
            };
        }

        // 알파가 있는 픽셀을 감싸는 상자 (픽셀 행 0이 아래). 가장자리 번짐을 위해 조금 넓혀요.
        private static RectInt Bounds(Color32[] pixels, int width, int height)
        {
            (Vector2Int min, Vector2Int max) = Extent(pixels, width);
            if (max.x < 0)
            {
                return new RectInt(0, 0, 0, 0);
            }

            Vector2Int from = Vector2Int.Max(Vector2Int.zero, min - Vector2Int.one * Pad);
            Vector2Int to = Vector2Int.Min(new Vector2Int(width, height), max + Vector2Int.one * (Pad + 1));
            return new RectInt(from, to - from);
        }

        private static (Vector2Int min, Vector2Int max) Extent(Color32[] pixels, int width)
        {
            var min = new Vector2Int(int.MaxValue, int.MaxValue);
            var max = new Vector2Int(-1, -1);
            for (int i = 0; i < pixels.Length; i++)
            {
                if (pixels[i].a > 0)
                {
                    var point = new Vector2Int(i % width, i / width);
                    min = Vector2Int.Min(min, point);
                    max = Vector2Int.Max(max, point);
                }
            }

            return (min, max);
        }

        private static Color32[] Crop(Color32[] pixels, int width, RectInt box)
        {
            var cropped = new Color32[box.width * box.height];
            for (int y = 0; y < box.height; y++)
            {
                Array.Copy(pixels, (box.y + y) * width + box.x, cropped, y * box.width, box.width);
            }

            return cropped;
        }

        [Serializable]
        private sealed class Source
        {
            public int width;
            public int height;
            public CharacterParts.RigData rig;
            public PartSource[] parts;
        }

        [Serializable]
        private sealed class PartSource
        {
            public string name;
            public float[] pivot;
            public VectorRaster.Shape[] shapes;
        }
    }
}
