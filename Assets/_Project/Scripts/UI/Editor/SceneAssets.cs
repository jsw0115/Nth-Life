using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace NthLife.UI.Editor
{
    /// <summary>
    /// 장면 그림(거리, 집, 학교, 학원, 놀이터, 회사)을 만들어요. 원본은 tools/figma_screens/scenes.json이고
    /// Figma 플러그인도 같은 파일을 써요. 좌표를 화면에서 쓰는 비율(아래가 0)로 바꿔 에셋에 담아요.
    /// </summary>
    public static class SceneAssets
    {
        private const string Folder = "Assets/_Project/Art/UI/Scenes";
        private const string SetPath = "Assets/_Project/Art/UI/Scenes.asset";
        private const int Scale = 3;

        private static string SourcePath =>
            Path.Combine(Application.dataPath, "..", "tools", "figma_screens", "scenes.json");

        /// <summary>scenes.json으로 PNG와 장면 목록 에셋을 만들어요.</summary>
        public static SceneSet BuildSet()
        {
            var source = JsonUtility.FromJson<Source>(File.ReadAllText(SourcePath));
            Directory.CreateDirectory(Folder);
            SceneSet set = AssetDatabase.LoadAssetAtPath<SceneSet>(SetPath);
            if (set == null)
            {
                set = ScriptableObject.CreateInstance<SceneSet>();
                AssetDatabase.CreateAsset(set, SetPath);
            }

            set.Set(Array.ConvertAll(source.scenes, scene => Build(source, scene)));
            EditorUtility.SetDirty(set);
            return set;
        }

        private static SceneSet.Scene Build(Source source, SceneSource scene)
        {
            var size = new Vector2(source.width, source.height);
            return new SceneSet.Scene
            {
                name = scene.name,
                back = Draw(source, scene.back, scene.name + "_back"),
                front = Draw(source, scene.front, scene.name + "_front"),
                spot = Point(scene.spot[0], scene.spot[1], size),
                height = scene.height / size.y,
                people = Array.ConvertAll(scene.people, person => new SceneSet.Person
                {
                    who = person.who,
                    spot = Point(person.x, person.y, size),
                    height = person.height / size.y,
                    speed = person.speed / size.x,
                }),
            };
        }

        private static Vector2 Point(float x, float y, Vector2 size) => new Vector2(x / size.x, 1f - y / size.y);

        private static Sprite Draw(Source source, VectorRaster.Shape[] shapes, string name)
        {
            Color32[] pixels = VectorRaster.Render(shapes, source.width, source.height, Scale, 0f, null);
            return VectorRaster.SaveSprite(
                $"{Folder}/{name}.png", pixels, source.width * Scale, source.height * Scale);
        }

        [Serializable]
        private sealed class Source
        {
            public int width;
            public int height;
            public SceneSource[] scenes;
        }

        [Serializable]
        private sealed class SceneSource
        {
            public string name;
            public VectorRaster.Shape[] back;
            public VectorRaster.Shape[] front;
            public float[] spot;
            public float height;
            public PersonSource[] people;
        }

        [Serializable]
        private sealed class PersonSource
        {
            public string who;
            public float x;
            public float y;
            public float height;
            public float speed;
        }
    }
}
