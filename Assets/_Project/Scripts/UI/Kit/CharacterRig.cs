using System;
using System.Collections.Generic;
using NthLife.Characters;
using NthLife.DataModels;
using UnityEngine;
using UnityEngine.UI;

namespace NthLife.UI
{
    /// <summary>
    /// 부품을 관절에 붙여 사람 한 명을 그려요 (결정 297). 2:3 칸을 가득 채우고 발끝이 아래 가운데예요.
    /// 관절 계산은 tools/character_parts/preview.py와 같아요.
    /// </summary>
    public sealed class CharacterRig : MonoBehaviour
    {
        private static readonly Color s_backShade = new Color(0.93f, 0.93f, 0.94f, 1f);
        private static readonly string[] s_slots =
        {
            CharacterLayers.Torso, CharacterLayers.Head, CharacterLayers.Eyes,
            CharacterLayers.LegBack, CharacterLayers.LegFront, CharacterLayers.ShoeBack, CharacterLayers.ShoeFront,
            CharacterLayers.ArmBack, CharacterLayers.ArmFront,
        };

        [SerializeField] private CharacterParts _parts;

        private readonly List<Piece> _pieces = new List<Piece>();
        private readonly Joint[] _joints = new Joint[s_slots.Length];
        private CharacterParts.StageScale _scale = new CharacterParts.StageScale();
        private CharacterPose _pose = CharacterPose.Still;
        private int _used;

        /// <summary>그릴 부품이 있는지 (부품 에셋이 없으면 false).</summary>
        public bool Dressed => _used > 0;

        /// <summary>입은 착장 이름.</summary>
        public string OutfitId { get; private set; }

        /// <summary>parent를 가득 채우는 빈 사람을 만들어요.</summary>
        public static CharacterRig Create(CharacterParts parts, Transform parent)
        {
            var rect = (RectTransform)new GameObject("부품 캐릭터", typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            UiFactory.Stretch(rect, 0f);
            CharacterRig rig = rect.gameObject.AddComponent<CharacterRig>();
            rig._parts = parts;
            return rig;
        }

        /// <summary>생김새와 착장으로 부품을 고르고 색을 칠해요. 착장이 없으면 비워요.</summary>
        public void Dress(Appearance look, OutfitData outfit, string gender, string stage)
        {
            Wardrobe wardrobe = _parts != null ? _parts.Wardrobe : null;
            Adopt();
            _used = 0;
            OutfitId = outfit?.id;
            if (wardrobe != null && outfit != null && look != null)
            {
                _scale = _parts.Rig.Stage(stage);
                foreach (CharacterLayer layer in CharacterLayers.For(wardrobe.Table, look, outfit, gender, stage))
                {
                    Wear(layer);
                }
            }

            for (int i = 0; i < _pieces.Count; i++)
            {
                _pieces[i].Image.gameObject.SetActive(i < _used);
            }

            Pose(_pose);
        }

        /// <summary>그 성별·단계·계열의 기본 착장(또는 옷장에서 입은 옷)을 입혀요.</summary>
        public void DressFor(Appearance look, string gender, string stage, string track, Closet closet)
        {
            Wardrobe wardrobe = _parts != null ? _parts.Wardrobe : null;
            Dress(look, wardrobe?.Wear(gender, stage, track, closet), gender, stage);
        }

        /// <summary>관절을 움직여요.</summary>
        public void Pose(CharacterPose pose)
        {
            _pose = pose;
            if (_used == 0)
            {
                return;
            }

            Solve(pose);
            float unit = ((RectTransform)transform).rect.width / _parts.Rig.width;
            for (int i = 0; i < _used; i++)
            {
                Lay(_pieces[i], unit);
            }
        }

        private void OnRectTransformDimensionsChange() => Pose(_pose);

        // 에디터에서 화면을 만들 때 생긴 부품은 씬에 남고 목록은 남지 않아서, 다시 입힐 때 그 부품을 다시 써요.
        private void Adopt()
        {
            if (_pieces.Count > 0)
            {
                return;
            }

            foreach (Transform child in transform)
            {
                _pieces.Add(new Piece(child.GetComponent<Image>()));
            }
        }

        private void Wear(CharacterLayer layer)
        {
            CharacterParts.Part part = _parts.Find(layer.Part);
            if (part == null || part.sprite == null)
            {
                return;
            }

            if (_used == _pieces.Count)
            {
                _pieces.Add(new Piece(transform));
            }

            Piece piece = _pieces[_used++];
            piece.Main = part;
            piece.Tired = layer.Part == "face" ? _parts.Find("face_tired") : null;
            piece.Slot = Array.IndexOf(s_slots, layer.Slot);
            piece.Image.color = Tint(layer);
            piece.Image.gameObject.name = layer.Part;
        }

        private static Color Tint(CharacterLayer layer)
        {
            Color color = Color.white;
            if (!string.IsNullOrEmpty(layer.Color) && !ColorUtility.TryParseHtmlString(layer.Color, out color))
            {
                color = Color.white;
            }

            return layer.Back ? color * s_backShade : color;
        }

        private void Lay(Piece piece, float unit)
        {
            Joint joint = _joints[piece.Slot];
            CharacterParts.Part part = _pose.Tired && piece.Tired != null ? piece.Tired : piece.Main;
            RectTransform rect = piece.Image.rectTransform;
            piece.Image.sprite = part.sprite;
            rect.pivot = part.pivot;
            rect.sizeDelta = part.size * unit;
            rect.anchoredPosition = new Vector2(joint.At.x * unit, -joint.At.y * unit);
            rect.localRotation = Quaternion.Euler(0f, 0f, joint.Turn);
            rect.localScale = new Vector3(joint.Scale.x, joint.Scale.y, 1f);
        }

        // 엉덩이 → 몸통 → 다리·발·팔 → 목 → 머리 → 눈 순서로 관절 위치를 구해요.
        private void Solve(CharacterPose pose)
        {
            CharacterParts.RigData rig = _parts.Rig;
            float middle = rig.width / 2f;
            float hipY = rig.ankle - (rig.ankle - rig.hip) * _scale.legs;
            var torso = new Joint(new Vector2(middle, rig.hip), new Vector2(middle, hipY),
                new Vector2(_scale.torso, _scale.torso * pose.Breath), pose.TorsoTurn);
            _joints[0] = torso;
            Limb(-1f, pose.LegBack, pose.ArmBack, torso, hipY);
            Limb(1f, pose.LegFront, pose.ArmFront, torso, hipY);
            var neck = new Vector2(middle, rig.neck);
            var head = new Joint(neck, torso.Place(neck), Vector2.one * _scale.head, torso.Turn + pose.Head);
            _joints[1] = head;
            CharacterParts.Part eyes = _parts.Find("eyes");
            Vector2 eye = eyes != null ? eyes.joint : neck;
            _joints[2] = new Joint(eye, head.Place(eye), new Vector2(_scale.head, _scale.head * pose.Eyes), head.Turn);
        }

        private void Limb(float side, float legTurn, float armTurn, Joint torso, float hipY)
        {
            CharacterParts.RigData rig = _parts.Rig;
            float middle = rig.width / 2f;
            float body = _scale.torso;
            var hip = new Vector2(middle, rig.hip);
            var leg = new Joint(hip, new Vector2(middle + side * rig.hip_dx * body, hipY),
                new Vector2(body, _scale.legs), legTurn);
            var ankle = new Vector2(middle, rig.ankle);
            var shoulder = new Vector2(middle, rig.shoulder);
            int front = side > 0f ? 1 : 0;
            _joints[3 + front] = leg;
            _joints[5 + front] = new Joint(ankle, leg.Place(ankle), Vector2.one * body, legTurn);
            Vector2 at = torso.Place(new Vector2(middle + side * rig.shoulder_dx, rig.shoulder));
            float turn = torso.Turn + side * rig.arm_rest + armTurn;
            _joints[7 + front] = new Joint(shoulder, at, Vector2.one * body, turn);
        }

        private readonly struct Joint
        {
            public Joint(Vector2 pivot, Vector2 at, Vector2 scale, float turn)
            {
                Pivot = pivot;
                At = at;
                Scale = scale;
                Turn = turn;
            }

            public Vector2 Pivot { get; }
            public Vector2 At { get; }
            public Vector2 Scale { get; }
            public float Turn { get; }

            // 이 관절에 붙은 부품의 캔버스 점이 화면(캔버스 좌표, 아래가 +y) 어디에 오는지.
            public Vector2 Place(Vector2 point)
            {
                Vector2 local = Vector2.Scale(point - Pivot, Scale);
                float radians = Turn * Mathf.Deg2Rad;
                float cos = Mathf.Cos(radians);
                float sin = Mathf.Sin(radians);
                return At + new Vector2(local.x * cos + local.y * sin, -local.x * sin + local.y * cos);
            }
        }

        private sealed class Piece
        {
            public Piece(Transform parent)
                : this(new GameObject("부품", typeof(RectTransform), typeof(Image)).GetComponent<Image>())
            {
                Image.transform.SetParent(parent, false);
            }

            public Piece(Image image)
            {
                Image = image;
                Image.raycastTarget = false;
                RectTransform rect = Image.rectTransform;
                rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            }

            public Image Image { get; }
            public CharacterParts.Part Main { get; set; }
            public CharacterParts.Part Tired { get; set; }
            public int Slot { get; set; }
        }
    }
}
