using System;
using UnityEngine;

namespace NthLife.UI
{
    /// <summary>
    /// 캐릭터 그림 목록이에요. 에디터 메뉴가 Art/Characters의 PNG로 채워요.
    /// </summary>
    public sealed class CharacterSet : ScriptableObject
    {
        [SerializeField] private Entry[] _entries = new Entry[0];

        /// <summary>목록을 바꿔요.</summary>
        public void Set(Entry[] entries)
        {
            _entries = entries;
        }

        /// <summary>이름에 맞는 그림. 없으면 null.</summary>
        public Sprite Find(string key)
        {
            foreach (Entry entry in _entries)
            {
                if (entry.Key == key)
                {
                    return entry.Sprite;
                }
            }

            return null;
        }

        /// <summary>그림 이름과 Sprite 한 쌍.</summary>
        [Serializable]
        public struct Entry
        {
            [SerializeField] private string _key;
            [SerializeField] private Sprite _sprite;

            /// <summary>이름과 그림을 받아 만들어요.</summary>
            public Entry(string key, Sprite sprite)
            {
                _key = key;
                _sprite = sprite;
            }

            /// <summary>그림 이름.</summary>
            public string Key => _key;

            /// <summary>그림.</summary>
            public Sprite Sprite => _sprite;
        }
    }
}
