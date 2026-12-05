using System;
using UnityEngine;

namespace NthLife.UI
{
    /// <summary>
    /// 장면 목록이에요. 에디터 메뉴가 scenes.json으로 채워요. 위치와 키는 장면 안의 비율(아래가 0)이에요.
    /// </summary>
    public sealed class SceneSet : ScriptableObject
    {
        [SerializeField] private Scene[] _scenes = new Scene[0];

        /// <summary>목록을 바꿔요.</summary>
        public void Set(Scene[] scenes)
        {
            _scenes = scenes;
        }

        /// <summary>이름에 맞는 장면. 없으면 null.</summary>
        public Scene Find(string name) => Array.Find(_scenes, scene => scene.name == name);

        /// <summary>장면 하나: 뒤 그림, 캐릭터 앞에 놓는 그림, 주인공 자리, 함께 있는 사람들.</summary>
        [Serializable]
        public sealed class Scene
        {
            public string name;
            public Sprite back;
            public Sprite front;
            public Vector2 spot;
            public float height;
            public Person[] people;
        }

        /// <summary>장면의 사람. speed가 0이 아니면 옆으로 지나가요.</summary>
        [Serializable]
        public sealed class Person
        {
            public string who;
            public Vector2 spot;
            public float height;
            public float speed;
        }
    }
}
