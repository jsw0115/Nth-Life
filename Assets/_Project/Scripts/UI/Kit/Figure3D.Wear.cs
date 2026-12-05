using NthLife.Characters;
using UnityEngine;

namespace NthLife.UI
{
    // 옷: CharacterLayers.For가 정한 부품 목록(부품 이름 + 색)을 3D 모양으로 바꿔 관절에 붙여요 (결정 302).
    public sealed partial class Figure3D
    {
        private Color _skin = Color.white;
        private Color _top = Color.white;
        private float _frontZ;

        /// <summary>부품 하나를 입혀요. 그리는 순서(머리 뒤쪽 → 다리 → 몸 → 팔 → 얼굴)대로 불러야 해요.</summary>
        public void Add(CharacterLayer layer)
        {
            string part = layer.Part;
            int side = layer.Slot.EndsWith("front") ? 1 : 0;
            Color color = Hex(layer.Color, DefaultColor(part));
            if (part.StartsWith("leg_") || part.StartsWith("shoe_"))
            {
                Leg(part, side, color);
            }
            else if (part == "arm_skin" || part == "hand" || part.StartsWith("sleeve_"))
            {
                Arm(part, side, color);
            }
            else if (part == "laptop" || part == "book")
            {
                Held(part, color);
            }
            else if (!AddFace(part, color))
            {
                Body(part, color);
            }
        }

        // 색이 정해지지 않은 부품(소품)의 기본 색.
        private static string DefaultColor(string part)
        {
            switch (part)
            {
                case "backpack": return "#2F7F86";
                case "backpack_straps": return "#245E64";
                case "badge": return "#E9EEF2";
                case "stethoscope": return "#343A44";
                case "hoodie_strings": return "#F2EFE8";
                case "beret": return "#8E3B3B";
                case "glasses": return "#3B2F2A";
                case "laptop": return "#AEB5BD";
                case "book": return "#8C6A4A";
                default: return "#FFFFFF";
            }
        }

        private void Leg(string part, int side, Color color)
        {
            float thigh = ThighLength * _legs;
            float shin = ShinLength * _legs;
            switch (part)
            {
                case "leg_skin":
                    Tube("허벅지", _hip[side], thigh, 0.115f, color);
                    Tube("종아리", _knee[side], shin, 0.105f, color);
                    break;
                case "leg_pants":
                case "leg_jeans":
                    Tube("바지 허벅지", _hip[side], thigh, 0.14f, color);
                    Tube("바지 종아리", _knee[side], shin, 0.13f, color);
                    break;
                case "leg_shorts":
                    Tube("반바지", _hip[side], thigh * 0.66f, 0.148f, color);
                    break;
                default:
                    Shoe(part == "shoe_sneaker", side, color);
                    break;
            }
        }

        // 신발: 발목 아래 둥근 발 + 운동화는 밑창. 발끝이 +z(앞)예요.
        private void Shoe(bool sneaker, int side, Color color)
        {
            float ankle = -ShinLength * _legs;
            float width = sneaker ? 0.14f : 0.128f;
            Piece("신발", FigureMeshes.Sphere, _knee[side], new Vector3(0f, ankle - 0.03f, 0.05f),
                new Vector3(width, 0.09f, 0.22f), color);
            if (sneaker)
            {
                Piece("밑창", FigureMeshes.Box, _knee[side], new Vector3(0f, ankle - 0.062f, 0.052f),
                    new Vector3(width + 0.006f, 0.024f, 0.228f), Color.Lerp(color, Color.white, 0.7f));
            }
        }

        private void Arm(string part, int side, Color color)
        {
            float upper = UpperArm * _torso;
            float fore = ForeArm * _torso;
            switch (part)
            {
                case "arm_skin":
                    Tube("위팔", _shoulder[side], upper, 0.1f, color);
                    Tube("아래팔", _elbow[side], fore, 0.094f, color);
                    break;
                case "hand":
                    Piece("손", FigureMeshes.Sphere, _elbow[side], new Vector3(0f, -fore - 0.012f, 0f),
                        Vector3.one * 0.105f, color);
                    break;
                case "sleeve_short":
                    Tube("짧은 소매", _shoulder[side], upper * 0.7f, 0.122f, color);
                    break;
                default:
                    float d = part == "sleeve_outer" ? 0.134f : 0.122f;
                    Tube("소매", _shoulder[side], upper, d, color);
                    Tube("소매 끝", _elbow[side], fore * 0.9f, d - 0.006f, color);
                    break;
            }
        }

        // 노트북·책은 앞쪽 손에 들려요.
        private void Held(string part, Color color)
        {
            bool laptop = part == "laptop";
            Vector3 size = laptop ? new Vector3(0.024f, 0.2f, 0.27f) : new Vector3(0.048f, 0.2f, 0.15f);
            Piece(part, FigureMeshes.Box, _elbow[1], new Vector3(0.01f, -ForeArm * _torso - 0.06f, 0.1f), size, color);
        }

        private void Body(string part, Color color)
        {
            if (part == "hips_pants")
            {
                Piece("엉덩이", FigureMeshes.Sphere, _pelvis, new Vector3(0f, 0.01f, 0f),
                    new Vector3(0.345f * _torso, 0.21f, 0.235f * _torso), color);
            }
            else if (part == "hips_skirt")
            {
                Piece("치마", FigureMeshes.Frustum(1f, 0.6f), _pelvis, new Vector3(0f, -0.13f, 0f),
                    new Vector3(0.46f * _torso, 0.2f, 0.34f * _torso), color);
            }
            else if (part == "neck")
            {
                Piece("목", FigureMeshes.Pill, _spine, new Vector3(0f, TorsoLength - 0.03f, 0f),
                    new Vector3(0.072f, 0.09f, 0.072f), color);
            }
            else
            {
                Clothes(part, color);
            }
        }

        private void Clothes(string part, Color color)
        {
            if (part.StartsWith("top_"))
            {
                Top(part, color);
            }
            else if (part.StartsWith("outer_"))
            {
                Outer(part, color);
            }
            else if (part.StartsWith("accent_"))
            {
                Accent(part, color);
            }
            else
            {
                Prop(part, color);
            }
        }

        private void Top(string part, Color color)
        {
            _top = color;
            _frontZ = 0.115f * _torso;
            float bulk = part == "top_knit" ? 1.06f : 1f;
            Piece("윗옷", FigureMeshes.Torso, _spine, Vector3.zero,
                new Vector3(0.36f * _torso * bulk, TorsoLength, 0.23f * _torso * bulk), color);
            if (part == "top_hoodie")
            {
                Piece("모자", FigureMeshes.Sphere, _spine, new Vector3(0f, TorsoLength - 0.01f, -0.09f * _torso),
                    new Vector3(0.28f * _torso, 0.15f, 0.17f), color);
                Piece("주머니", FigureMeshes.Box, _spine, new Vector3(0f, TorsoLength * 0.2f, _frontZ),
                    new Vector3(0.2f * _torso, 0.09f, 0.02f), Color.Lerp(color, Color.black, 0.12f));
            }
            else if (part == "top_shirt")
            {
                Piece("옷깃", FigureMeshes.Sphere, _spine, new Vector3(0f, TorsoLength - 0.012f, 0.075f * _torso),
                    new Vector3(0.15f, 0.04f, 0.05f), Color.Lerp(color, Color.white, 0.75f));
            }
        }

        private void Outer(string part, Color color)
        {
            if (part == "outer_apron")
            {
                Piece("앞치마", FigureMeshes.Box, _spine, new Vector3(0f, TorsoLength * 0.1f - 0.08f, _frontZ + 0.012f),
                    new Vector3(0.25f * _torso, 0.42f, 0.026f), color);
                return;
            }

            float below = part == "outer_coat" ? 0.17f : part == "outer_cardigan" ? 0.08f : 0.05f;
            float width = part == "outer_vest" ? 0.385f : part == "outer_coat" ? 0.44f : 0.40f;
            float height = below + TorsoLength * 0.97f;
            Piece("겉옷", FigureMeshes.Frustum(1f, 0.94f), _spine, new Vector3(0f, -below, 0f),
                new Vector3(width * _torso, height, (width - 0.13f) * _torso), color);
            _frontZ = (width - 0.13f) * _torso * 0.5f;
            Piece("앞섶", FigureMeshes.Box, _spine, new Vector3(0f, (TorsoLength * 0.97f - below) / 2f, _frontZ + 0.002f),
                new Vector3(0.075f * _torso, height * 0.92f, 0.014f), _top);
        }

        private void Accent(string part, Color color)
        {
            float z = _frontZ + 0.012f;
            if (part == "accent_tie")
            {
                Piece("넥타이", FigureMeshes.Box, _spine, new Vector3(0f, TorsoLength * 0.58f, z),
                    new Vector3(0.05f, 0.12f, 0.016f), color);
                Piece("매듭", FigureMeshes.Sphere, _spine, new Vector3(0f, TorsoLength * 0.88f, z),
                    new Vector3(0.05f, 0.042f, 0.03f), color);
            }
            else
            {
                Piece("리본", FigureMeshes.Sphere, _spine, new Vector3(-0.045f, TorsoLength * 0.9f, z),
                    new Vector3(0.07f, 0.05f, 0.03f), color);
                Piece("리본", FigureMeshes.Sphere, _spine, new Vector3(0.045f, TorsoLength * 0.9f, z),
                    new Vector3(0.07f, 0.05f, 0.03f), color);
            }
        }

        private void Prop(string part, Color color)
        {
            switch (part)
            {
                case "stethoscope":
                    Stethoscope(color);
                    break;
                case "badge":
                    Piece("사원증", FigureMeshes.Box, _spine, new Vector3(0.07f, TorsoLength * 0.42f, _frontZ + 0.012f),
                        new Vector3(0.07f, 0.095f, 0.014f), color);
                    break;
                case "backpack":
                    Piece("가방", FigureMeshes.Box, _spine, new Vector3(0f, TorsoLength * 0.46f, -0.11f * _torso - 0.07f),
                        new Vector3(0.3f * _torso, 0.34f * _torso, 0.15f), color);
                    break;
                case "backpack_straps":
                    Strap(-0.09f * _torso, FigureMeshes.Box, new Vector3(0.035f, 0.32f * _torso, 0.026f), 0.5f, color);
                    Strap(0.09f * _torso, FigureMeshes.Box, new Vector3(0.035f, 0.32f * _torso, 0.026f), 0.5f, color);
                    break;
                case "hoodie_strings":
                    Strap(-0.035f, FigureMeshes.Pill, new Vector3(0.016f, 0.1f, 0.016f), 0.62f, color);
                    Strap(0.035f, FigureMeshes.Pill, new Vector3(0.016f, 0.1f, 0.016f), 0.62f, color);
                    break;
            }
        }

        private void Stethoscope(Color color)
        {
            Piece("청진기 줄", FigureMeshes.Torus(0.03f), _spine,
                new Vector3(0f, TorsoLength * 0.62f, _frontZ - 0.03f),
                new Vector3(0.27f * _torso, 0.24f, 0.27f * _torso), color);
            Piece("청진기 판", FigureMeshes.Sphere, _spine,
                new Vector3(0f, TorsoLength * 0.62f - 0.12f, _frontZ + 0.012f),
                new Vector3(0.05f, 0.05f, 0.025f), Color.Lerp(color, Color.white, 0.6f));
        }

        // 앞가슴에 붙는 가는 조각 (가방 멜빵, 후드 끈). height는 윗몸 길이에 대한 높이 비율이에요.
        private void Strap(float x, Mesh mesh, Vector3 size, float height, Color color)
        {
            Piece("끈", mesh, _spine, new Vector3(x, TorsoLength * height, _frontZ + 0.004f), size, color);
        }

        // 관절에서 아래로 늘어진 알약. 위쪽이 관절보다 조금 올라와서 이음매가 안 보여요.
        private Transform Tube(string name, Transform joint, float length, float diameter, Color color)
        {
            return Piece(name, FigureMeshes.Pill, joint, new Vector3(0f, -length, 0f),
                new Vector3(diameter, length + 0.012f, diameter), color);
        }
    }
}
