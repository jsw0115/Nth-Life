using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace NthLife.UI.Editor
{
    /// <summary>
    /// 원화(art_source/characters)를 게임용 PNG로 가공하고 캐릭터 그림 목록을 만들어요 (아트 가이드 4·5장).
    /// </summary>
    public static class CharacterAssets
    {
        private const string SpriteFolder = "Assets/_Project/Art/Characters";
        private const string SetPath = "Assets/_Project/Art/UI/Characters.asset";
        private const int CanvasWidth = 512;
        private const int CanvasHeight = 768;

        private static string SourceFolder => Path.Combine(Application.dataPath, "..", "art_source", "characters");

        /// <summary>
        /// 이름이 "성별_단계"(여러 단계는 "성별_단계+단계+단계")인 원화를 모두 가공해요.
        /// </summary>
        [MenuItem("NthLife/캐릭터 원화 가공")]
        public static void ProcessSources()
        {
            if (!Directory.Exists(SourceFolder))
            {
                Debug.LogError("[Character] 원화 폴더가 없어요: art_source/characters");
                return;
            }

            Directory.CreateDirectory(SpriteFolder);
            int count = 0;
            foreach (string path in Directory.GetFiles(SourceFolder, "*.png"))
            {
                count += Process(path);
            }

            Debug.Log($"[Character] 게임용 그림 {count}장을 {SpriteFolder}에 만들었어요.");
        }

        /// <summary>
        /// 게임용 PNG로 그림 목록 에셋을 만들거나 고쳐요.
        /// </summary>
        public static CharacterSet BuildSet()
        {
            CharacterSet set = AssetDatabase.LoadAssetAtPath<CharacterSet>(SetPath);
            if (set == null)
            {
                set = ScriptableObject.CreateInstance<CharacterSet>();
                AssetDatabase.CreateAsset(set, SetPath);
            }

            set.Set(Entries());
            EditorUtility.SetDirty(set);
            return set;
        }

        private static CharacterSet.Entry[] Entries()
        {
            var entries = new List<CharacterSet.Entry>();
            string[] files = Directory.Exists(SpriteFolder)
                ? Directory.GetFiles(SpriteFolder, "*.png")
                : Array.Empty<string>();
            Array.Sort(files, StringComparer.Ordinal);
            foreach (string file in files)
            {
                string path = file.Replace('\\', '/');
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sprite != null)
                {
                    entries.Add(new CharacterSet.Entry(Path.GetFileNameWithoutExtension(path), sprite));
                }
            }

            return entries.ToArray();
        }

        // 원화 한 장에서 만든 게임용 PNG 수를 돌려줘요. 여러 단계를 나란히 그린 원화는 인물마다 나눠요.
        private static int Process(string sourcePath)
        {
            string name = Path.GetFileNameWithoutExtension(sourcePath);
            string[] keys = SpriteCutout.SheetKeys(name);
            if (keys.Length == 0)
            {
                Debug.Log($"[Character] 건너뜀 (이름이 성별_단계가 아니에요): {name}");
                return 0;
            }

            Color32[] cut = Cut(File.ReadAllBytes(sourcePath), name, out Vector2Int size);
            if (cut == null)
            {
                return 0;
            }

            Color32[][] figures = Figures(cut, size, keys.Length, name);
            for (int i = 0; i < figures.Length; i++)
            {
                Save(keys[i], figures[i], size);
            }

            return figures.Length;
        }

        private static Color32[][] Figures(Color32[] cut, Vector2Int size, int count, string name)
        {
            if (count == 1)
            {
                return new[] { cut };
            }

            Vector2Int[] columns = SpriteCutout.SplitColumns(cut, size.x, size.y);
            if (columns.Length != count)
            {
                Debug.LogError($"[Character] 인물 {count}명을 기대했지만 {columns.Length}덩어리예요: {name}");
                return Array.Empty<Color32[]>();
            }

            return Array.ConvertAll(columns, column => SpriteCutout.Isolate(cut, size.x, column));
        }

        private static void Save(string key, Color32[] pixels, Vector2Int size)
        {
            Color32[] result = SpriteCutout.Normalize(
                pixels, size.x, size.y, CanvasWidth, CanvasHeight, SpriteCutout.HeightRatio(key));
            string target = $"{SpriteFolder}/{key}.png";
            File.WriteAllBytes(target, Encode(result));
            Import(target);
        }

        private static Color32[] Cut(byte[] bytes, string name, out Vector2Int size)
        {
            var source = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                source.LoadImage(bytes);
                size = new Vector2Int(source.width, source.height);
                Color32[] cut = SpriteCutout.RemoveKey(source.GetPixels32(), size.x, size.y);
                RectInt box = SpriteCutout.OpaqueBounds(cut, size.x, size.y);
                if (box.width == 0 || (box.width == size.x && box.height == size.y))
                {
                    Debug.LogError($"[Character] 자홍색 배경을 확인해 주세요: {name}");
                    return null;
                }

                return cut;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(source);
            }
        }

        private static byte[] Encode(Color32[] pixels)
        {
            var texture = new Texture2D(CanvasWidth, CanvasHeight, TextureFormat.RGBA32, false);
            texture.SetPixels32(pixels);
            byte[] png = texture.EncodeToPNG();
            UnityEngine.Object.DestroyImmediate(texture);
            return png;
        }

        internal static void Import(string path)
        {
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.BottomCenter;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
        }
    }
}
