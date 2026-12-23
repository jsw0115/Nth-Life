using System.Collections.Generic;
using NthLife.Characters;
using NthLife.DataModels;
using NthLife.Life;
using UnityEngine;
using UnityEngine.UI;

namespace NthLife.UI
{
    /// <summary>
    /// 도트 캐릭터 한 명을 UI에 보여 줘요 (결정 305). 부품 목록(CharacterLayers)을 PixelLook으로 풀고,
    /// 자세(CharacterPose)를 몇 칸짜리 PixelPose로 줄여서 PixelFigure로 32×44 점 그림을 그려요.
    /// 같은 모습·같은 자세는 그림 한 장을 같이 써요(캐시). 왼쪽을 볼 때는 그림을 뒤집어 보여 줘요.
    /// 화면에 그릴 때는 점 하나가 화면 픽셀 정수 칸이 되도록 크기를 맞춰서 점이 고르게 또렷해요.
    /// </summary>
    [ExecuteAlways]
    public sealed class CharacterRig : MonoBehaviour
    {
        private const int CacheLimit = 800;
        private static readonly Dictionary<string, Texture2D> s_cache = new Dictionary<string, Texture2D>();

        [System.Serializable]
        private struct SavedPart
        {
            public string part;
            public string color;
        }

        [SerializeField] private CharacterParts _parts;
        [SerializeField] private SavedPart[] _saved; // 에디터에서 만든 모습이 씬에 남아 실행 때 되살아나요
        [SerializeField] private Vector3 _scale = Vector3.one;
        [SerializeField] private string _outfitId;

        private RawImage _raw;
        private RectTransform _image;
        private PixelLook _look;
        private PixelPose _shown;
        private CharacterPose _pose = CharacterPose.Still;
        private bool _dirty;

        /// <summary>그릴 모습이 있는지 (부품 에셋이 없으면 false).</summary>
        public bool Dressed => _look != null;

        /// <summary>입은 착장 이름.</summary>
        public string OutfitId => _outfitId;

        /// <summary>지금 그리는 모습 (없으면 null). 테스트 확인용이에요.</summary>
        public PixelLook Look => _look;

        /// <summary>지금 보여 주는 도트 자세.</summary>
        public PixelPose Shown => _shown;

        /// <summary>지금 보여 주는 그림 (없으면 null).</summary>
        public Texture Image => _raw != null ? _raw.texture : null;

        /// <summary>마지막으로 준 자세.</summary>
        public CharacterPose Current => _pose;

        /// <summary>parent를 가득 채우는 빈 사람을 만들어요. 그림은 칸 아래 가운데에 정수 배로 서요.</summary>
        public static CharacterRig Create(CharacterParts parts, Transform parent)
        {
            var rect = (RectTransform)new GameObject("도트 캐릭터", typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            UiFactory.Stretch(rect, 0f);
            CharacterRig rig = rect.gameObject.AddComponent<CharacterRig>();
            rig._parts = parts;
            rig.Raw();
            return rig;
        }

        /// <summary>생김새와 착장으로 모습을 만들어요. 착장이 없으면 비워요.</summary>
        public void Dress(Appearance look, OutfitData outfit, string gender, string stage)
        {
            Clear();
            _outfitId = outfit?.id;
            Wardrobe wardrobe = _parts != null ? _parts.Wardrobe : null;
            if (wardrobe != null && outfit != null && look != null)
            {
                var saved = new System.Collections.Generic.List<SavedPart>();
                foreach (CharacterLayer layer in CharacterLayers.For(wardrobe.Table, look, outfit, gender, stage))
                {
                    saved.Add(new SavedPart { part = layer.Part, color = layer.Color });
                }

                CharacterParts.StageScale scale = _parts.Rig.Stage(stage);
                _saved = saved.ToArray();
                _scale = new Vector3(scale.legs, scale.torso, scale.head);
                Restore();
            }

            Pose(_pose);
        }

        /// <summary>이미 만든 모습을 그대로 입어요. 씬에는 남지 않아요 (사건 카드의 상사, 게시판 47).</summary>
        public void Wear(PixelLook look)
        {
            Clear();
            _outfitId = null;
            _look = look;
            Pose(_pose);
        }

        /// <summary>그 성별·단계·계열의 그 계절 기본 착장(또는 옷장에서 입은 옷)을 입혀요.</summary>
        public void DressFor(Appearance look, string gender, string stage, string track, Closet closet,
            Season season = Season.Spring, bool onBreak = false)
        {
            Wardrobe wardrobe = _parts != null ? _parts.Wardrobe : null;
            Dress(look, wardrobe?.Wear(gender, stage, track, closet, season, onBreak), gender, stage);
        }

        /// <summary>자세를 바꿔요. 그림이 바뀌는 자세일 때만 새 그림을 가져와요.</summary>
        public void Pose(CharacterPose pose)
        {
            _pose = pose;
            if (_look == null)
            {
                return;
            }

            RawImage raw = Raw();
            var next = new PixelPose(pose);
            if (next.Key != _shown.Key || raw.texture == null)
            {
                raw.texture = Picture(_look, next);
            }

            _shown = next;
            raw.uvRect = next.Left ? new Rect(1f, 0f, -1f, 1f) : new Rect(0f, 0f, 1f, 1f);
            raw.color = Color.white;
            _dirty = true;
        }

        private void OnEnable()
        {
            _dirty = true;
            if (_look == null && _saved != null && _saved.Length > 0)
            {
                Restore();
                Pose(_pose);
            }
        }

        private void Restore()
        {
            var parts = new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<string, string>>();
            foreach (SavedPart saved in _saved)
            {
                parts.Add(new System.Collections.Generic.KeyValuePair<string, string>(saved.part, saved.color));
            }

            _look = PixelLook.From(parts, _scale);
        }

        private void OnRectTransformDimensionsChange() => _dirty = true;

        private void LateUpdate()
        {
            if (_dirty)
            {
                _dirty = false;
                Fit();
            }
        }

        // 점 하나가 화면 픽셀 정수 칸이 되게 그림 크기를 정해요 (최소 1배).
        private void Fit()
        {
            Raw();
            Rect box = ((RectTransform)transform).rect;
            Canvas canvas = GetComponentInParent<Canvas>();
            float scale = canvas != null ? canvas.scaleFactor : 1f;
            float fit = Mathf.Min(box.width / PixelFigure.Width, box.height / PixelFigure.Height) * scale;
            int k = Mathf.Max(1, Mathf.FloorToInt(fit + 0.01f));
            _image.sizeDelta = new Vector2(PixelFigure.Width, PixelFigure.Height) * (k / scale);
        }

        private static Texture2D Picture(PixelLook look, PixelPose pose)
        {
            string key = look.Key + "|" + pose.Key;
            if (s_cache.TryGetValue(key, out Texture2D hit) && hit != null)
            {
                return hit;
            }

            if (s_cache.Count > CacheLimit)
            {
                DropUnused();
            }

            Texture2D texture = PixelFigure.Draw(look, pose).ToTexture("도트 캐릭터");
            s_cache[key] = texture;
            return texture;
        }

        // 보관함이 차면 지금 화면에 안 쓰는 그림을 지워요. 그림은 HideAndDontSave라 목록에서만 빼면 메모리에 계속 남고,
        // 쓰는 중인 그림까지 지우면 자세를 한 번만 잡는 옷장 칸이 하얗게 비어요 (게시판 28).
        private static void DropUnused()
        {
            var used = new HashSet<Texture>();
            foreach (CharacterRig rig in Resources.FindObjectsOfTypeAll<CharacterRig>())
            {
                used.Add(rig.Image);
            }

            foreach (string key in new List<string>(s_cache.Keys))
            {
                if (s_cache[key] == null || !used.Contains(s_cache[key]))
                {
                    DestroyImmediate(s_cache[key]);
                    s_cache.Remove(key);
                }
            }
        }

        private RawImage Raw()
        {
            if (_raw == null)
            {
                Transform found = transform.Find("그림");
                _image = found != null
                    ? (RectTransform)found
                    : (RectTransform)new GameObject("그림", typeof(RectTransform)).transform;
                _image.SetParent(transform, false);
                _image.anchorMin = _image.anchorMax = new Vector2(0.5f, 0f);
                _image.pivot = new Vector2(0.5f, 0f);
                _image.anchoredPosition = Vector2.zero;
                _raw = _image.GetComponent<RawImage>();
                if (_raw == null)
                {
                    _raw = _image.gameObject.AddComponent<RawImage>();
                }

                _raw.raycastTarget = false;
                _raw.color = Color.clear;
            }

            return _raw;
        }

        private void Clear()
        {
            _look = null;
            _saved = null;
            _shown = default;
            RawImage raw = Raw();
            raw.texture = null;
            raw.color = Color.clear;
        }
    }
}
