using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace NthLife.UI.Editor
{
    /// <summary>
    /// 버튼 그림을 만들어요. 원본은 tools/figma_screens/icons.json이고 Figma 플러그인도 같은 도형을 써요.
    /// </summary>
    public static class IconAssets
    {
        private const string Folder = "Assets/_Project/Art/UI/Icons";
        private const string SetPath = "Assets/_Project/Art/UI/Icons.asset";
        private const int Scale = 4;

        private static string SourcePath =>
            Path.Combine(Application.dataPath, "..", "tools", "figma_screens", "icons.json");

        /// <summary>icons.json으로 PNG와 그림 목록 에셋을 만들어요.</summary>
        public static CharacterSet BuildSet()
        {
            var source = JsonUtility.FromJson<Source>(File.ReadAllText(SourcePath));
            Directory.CreateDirectory(Folder);
            var entries = new List<CharacterSet.Entry>();
            foreach (Icon icon in source.icons)
            {
                entries.Add(new CharacterSet.Entry(icon.name, Save(source, icon)));
            }

            CharacterSet set = AssetDatabase.LoadAssetAtPath<CharacterSet>(SetPath);
            if (set == null)
            {
                set = ScriptableObject.CreateInstance<CharacterSet>();
                AssetDatabase.CreateAsset(set, SetPath);
            }

            set.Set(entries.ToArray());
            EditorUtility.SetDirty(set);
            return set;
        }

        private static Sprite Save(Source source, Icon icon)
        {
            Color32[] pixels = VectorRaster.Render(
                icon.shapes, source.width, source.height, Scale, source.stroke, source.ink);
            return VectorRaster.SaveSprite(
                $"{Folder}/{icon.name}.png", pixels, source.width * Scale, source.height * Scale);
        }

        [Serializable]
        private sealed class Source
        {
            public int width;
            public int height;
            public string ink;
            public float stroke;
            public Icon[] icons;
        }

        [Serializable]
        private sealed class Icon
        {
            public string name;
            public VectorRaster.Shape[] shapes;
        }
    }
}
