using System.Collections.Generic;
using System.Text;
using NthLife.Characters;
using UnityEngine;

namespace NthLife.UI
{
    /// <summary>
    /// 도트 캐릭터 한 명의 겉모습이에요 (결정 305). CharacterLayers가 정한 부품 목록(부품 이름 + 색)을
    /// 그릴 때 쓰기 편한 값으로 풀어 두어요. Key가 같으면 같은 그림이라 그림을 다시 쓸 수 있어요.
    /// </summary>
    public sealed class PixelLook
    {
        private static readonly Color32 s_ink = new Color32(0x2B, 0x1F, 0x1D, 255);

        public Color32 Skin = new Color32(0xF1, 0xCB, 0xAF, 255);
        public Color32 Hair = s_ink;
        public Color32 HairBack = s_ink;
        public Color32 Brow = s_ink;
        public string HairStyle;
        public string HairBackStyle;
        public string Leg;
        public Color32 LegColor;
        public string Shoe;
        public Color32 ShoeColor;
        public string Sleeve;
        public Color32 SleeveColor;
        public string Top;
        public Color32 TopColor;
        public bool Skirt;
        public Color32 SkirtColor;
        public string Outer;
        public Color32 OuterColor;
        public string Accent;
        public Color32 AccentColor;
        public bool Glasses;
        public bool Beret;
        public Color32 GlassesColor;
        public Color32 BeretColor;
        public readonly Dictionary<string, Color32> Props = new Dictionary<string, Color32>();

        /// <summary>단계 몸 비율 (다리, 몸통, 머리).</summary>
        public Vector3 Scale = Vector3.one;

        /// <summary>같은 그림인지 비교하는 이름.</summary>
        public string Key { get; private set; }

        /// <summary>부품 목록과 단계 비율로 만들어요.</summary>
        public static PixelLook From(IEnumerable<CharacterLayer> layers, CharacterParts.StageScale scale)
        {
            var parts = new List<KeyValuePair<string, string>>();
            foreach (CharacterLayer layer in layers)
            {
                parts.Add(new KeyValuePair<string, string>(layer.Part, layer.Color));
            }

            return From(parts, new Vector3(scale.legs, scale.torso, scale.head));
        }

        /// <summary>(부품 이름, 색) 쌍과 비율로 만들어요. 저장해 둔 모습을 되살릴 때도 써요.</summary>
        public static PixelLook From(IEnumerable<KeyValuePair<string, string>> parts, Vector3 scale)
        {
            var look = new PixelLook { Scale = scale };
            var key = new StringBuilder();
            foreach (KeyValuePair<string, string> part in parts)
            {
                look.Take(part.Key, PixelCanvas.Hex(part.Value, DefaultColor(part.Key)));
                key.Append(part.Key).Append(part.Value).Append(';');
            }

            look.Key = key.Append(scale.x).Append(scale.y).Append(scale.z).ToString();
            return look;
        }

        /// <summary>그 부품이 있는지 (소품: backpack, badge, stethoscope, laptop, book, hoodie_strings 등).</summary>
        public bool Has(string prop) => Props.ContainsKey(prop);

        private void Take(string part, Color32 color)
        {
            if (part == "head")
            {
                Skin = color;
            }
            else if (part.StartsWith("hairback"))
            {
                HairBackStyle = part;
                HairBack = color;
            }
            else if (part.StartsWith("hair"))
            {
                HairStyle = part;
                Hair = color;
            }
            else if (!TakeFace(part, color) && !TakeClothes(part, color))
            {
                Props[part] = color;
            }
        }

        private bool TakeFace(string part, Color32 color)
        {
            switch (part)
            {
                case "brows":
                    Brow = color;
                    return true;
                case "glasses":
                    Glasses = true;
                    GlassesColor = color;
                    return true;
                case "beret":
                    Beret = true;
                    BeretColor = color;
                    return true;
                default:
                    return part == "eyes" || part == "face" || part == "face_tired" || part == "neck";
            }
        }

        private bool TakeClothes(string part, Color32 color)
        {
            if (part.StartsWith("leg_"))
            {
                Leg = part;
                LegColor = color;
            }
            else if (part.StartsWith("shoe_"))
            {
                Shoe = part;
                ShoeColor = color;
            }
            else if (part.StartsWith("sleeve_"))
            {
                Sleeve = part;
                SleeveColor = color;
            }
            else
            {
                return TakeBody(part, color);
            }

            return true;
        }

        private bool TakeBody(string part, Color32 color)
        {
            if (part.StartsWith("top_"))
            {
                Top = part;
                TopColor = color;
            }
            else if (part == "hips_skirt")
            {
                Skirt = true;
                SkirtColor = color;
            }
            else if (part.StartsWith("outer_"))
            {
                Outer = part;
                OuterColor = color;
            }
            else if (part.StartsWith("accent_"))
            {
                Accent = part;
                AccentColor = color;
            }
            else
            {
                return part == "arm_skin" || part == "hand" || part == "hips_pants";
            }

            return true;
        }

        // 색이 정해지지 않은 부품(소품)의 기본 색.
        private static Color32 DefaultColor(string part)
        {
            switch (part)
            {
                case "backpack": return PixelCanvas.Rgb(0x2F7F86);
                case "backpack_straps": return PixelCanvas.Rgb(0x245E64);
                case "badge": return PixelCanvas.Rgb(0xE9EEF2);
                case "stethoscope": return PixelCanvas.Rgb(0x343A44);
                case "hoodie_strings": return PixelCanvas.Rgb(0xF2EFE8);
                case "beret": return PixelCanvas.Rgb(0x8E3B3B);
                case "glasses": return PixelCanvas.Rgb(0x3B2F2A);
                case "laptop": return PixelCanvas.Rgb(0xAEB5BD);
                case "book": return PixelCanvas.Rgb(0x8C6A4A);
                default: return PixelCanvas.Rgb(0xFFFFFF);
            }
        }
    }
}
