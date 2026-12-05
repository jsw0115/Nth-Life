using System;
using NthLife.Characters;
using NthLife.DataModels;
using UnityEngine;

namespace NthLife.UI
{
    /// <summary>
    /// 캐릭터 부품 그림과 관절 위치, 착장 표예요 (결정 297). 에디터 메뉴가 tools/character_parts/parts.json으로 채워요.
    /// </summary>
    public sealed class CharacterParts : ScriptableObject
    {
        [SerializeField] private Part[] _parts = new Part[0];
        [SerializeField] private RigData _rig = new RigData();
        [SerializeField] private TextAsset _outfits;
        [SerializeField] private Material _toon;

        [NonSerialized] private Wardrobe _wardrobe;

        /// <summary>관절 위치와 단계별 비율.</summary>
        public RigData Rig => _rig;

        /// <summary>3D 캐릭터를 칠하는 툰 재질 (NthLife/Toon 셰이더). 없으면 캐릭터를 못 그려요 (결정 302).</summary>
        public Material Toon => _toon;

        /// <summary>착장 표. outfits.json이 없으면 null이에요.</summary>
        public Wardrobe Wardrobe
        {
            get
            {
                if (_wardrobe == null && _outfits != null)
                {
                    _wardrobe = new Wardrobe(JsonUtility.FromJson<OutfitTable>(_outfits.text));
                }

                return _wardrobe;
            }
        }

        /// <summary>에디터에서 값을 채워요.</summary>
        public void Set(Part[] parts, RigData rig, TextAsset outfits, Material toon)
        {
            _toon = toon;
            _parts = parts;
            _rig = rig;
            _outfits = outfits;
            _wardrobe = null;
        }

        /// <summary>이름이 같은 부품. 없으면 null.</summary>
        public Part Find(string name) => Array.Find(_parts, part => part.name == name);

        /// <summary>
        /// 부품 한 개. joint는 관절의 캔버스 좌표(위가 0), pivot은 그림 안의 관절 위치(0~1, 아래가 0),
        /// size는 그림 크기(캔버스 단위)예요.
        /// </summary>
        [Serializable]
        public sealed class Part
        {
            public string name;
            public Sprite sprite;
            public Vector2 joint;
            public Vector2 pivot;
            public Vector2 size;
        }

        /// <summary>parts.json의 rig. 좌표는 120×180 캔버스, 위가 0이에요.</summary>
        [Serializable]
        public sealed class RigData
        {
            public float width = 120f;
            public float height = 180f;
            public float ankle;
            public float hip;
            public float hip_dx;
            public float shoulder;
            public float shoulder_dx;
            public float neck;
            public float arm_rest;
            public StageScale[] stages = new StageScale[0];

            /// <summary>단계의 다리·몸·머리 비율. 모르는 단계면 어른 비율이에요.</summary>
            public StageScale Stage(string name)
            {
                return Array.Find(stages, stage => stage.name == name)
                    ?? Array.Find(stages, stage => stage.name == "worker") ?? new StageScale();
            }
        }

        /// <summary>단계별 비율 (어린 단계일수록 다리가 짧고 머리가 커요).</summary>
        [Serializable]
        public sealed class StageScale
        {
            public string name;
            public float legs = 1f;
            public float torso = 1f;
            public float head = 1f;
        }
    }
}
