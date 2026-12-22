using System;
using System.Collections.Generic;
using NthLife.DataModels;

namespace NthLife.Characters
{
    /// <summary>부품 하나를 어디에 어떤 색으로 그릴지예요.</summary>
    public readonly struct CharacterLayer
    {
        /// <summary>값을 받아 만들어요.</summary>
        public CharacterLayer(string part, string color, string slot, bool back)
        {
            Part = part;
            Color = color;
            Slot = slot;
            Back = back;
        }

        /// <summary>부품 이름 (parts.json).</summary>
        public string Part { get; }

        /// <summary>곱할 색 "#RRGGBB". null이면 그린 색 그대로예요.</summary>
        public string Color { get; }

        /// <summary>붙는 관절 (CharacterLayers의 상수).</summary>
        public string Slot { get; }

        /// <summary>뒤쪽 팔·다리라 조금 어둡게 칠하는지.</summary>
        public bool Back { get; }
    }

    /// <summary>
    /// 생김새와 착장으로 부품을 그리는 순서대로 늘어놓아요 (결정 297). tools/character_parts/preview.py와 같은 규칙이에요.
    /// </summary>
    public static class CharacterLayers
    {
        /// <summary>몸통 관절.</summary>
        public const string Torso = "torso";
        /// <summary>머리 관절.</summary>
        public const string Head = "head";
        /// <summary>눈 (깜빡임).</summary>
        public const string Eyes = "eyes";
        /// <summary>뒤 다리.</summary>
        public const string LegBack = "leg_back";
        /// <summary>앞 다리.</summary>
        public const string LegFront = "leg_front";
        /// <summary>뒤 발.</summary>
        public const string ShoeBack = "shoe_back";
        /// <summary>앞 발.</summary>
        public const string ShoeFront = "shoe_front";
        /// <summary>뒤 팔.</summary>
        public const string ArmBack = "arm_back";
        /// <summary>앞 팔.</summary>
        public const string ArmFront = "arm_front";

        /// <summary>그리는 순서대로의 부품 목록.</summary>
        public static List<CharacterLayer> For(
            OutfitTable table, Appearance look, OutfitData outfit, string gender, string stage)
        {
            var draw = new Builder(table, look, outfit, stage);
            HairStyleData style = look.Style(table, gender, stage);
            draw.Add(style?.back, "hair", Head);
            draw.Prop("backpack", Torso);
            draw.Leg(LegBack, ShoeBack, true);
            draw.Leg(LegFront, ShoeFront, false);
            draw.Body();
            draw.Arm(ArmBack, true);
            draw.Face(style, look.Glasses);
            draw.Arm(ArmFront, false);
            draw.Add(outfit.held, "fixed", ArmFront);
            return draw.Layers;
        }

        private sealed class Builder
        {
            private readonly OutfitTable _table;
            private readonly Appearance _look;
            private readonly OutfitData _outfit;
            private readonly string _stage;

            public Builder(OutfitTable table, Appearance look, OutfitData outfit, string stage)
            {
                _table = table;
                _look = look;
                _outfit = outfit;
                _stage = stage;
            }

            public List<CharacterLayer> Layers { get; } = new List<CharacterLayer>();

            public void Add(string part, string channel, string slot, bool back = false)
            {
                if (!string.IsNullOrEmpty(part))
                {
                    Layers.Add(new CharacterLayer(part, Color(channel), slot, back));
                }
            }

            public void Prop(string prop, string slot)
            {
                if (Has(prop))
                {
                    Add(prop, "fixed", slot);
                }
            }

            public void Leg(string leg, string shoe, bool back)
            {
                string bottom = _outfit.bottom;
                bool skin = bottom == "shorts" || bottom == "skirt";
                Add(skin ? "leg_skin" : "leg_" + bottom, skin ? "skin" : "bottom", leg, back);
                Add(bottom == "shorts" ? "leg_shorts" : null, "bottom", leg, back);
                Add("shoe_" + _outfit.shoes, "shoes", shoe, back);
            }

            public void Body()
            {
                Add(_outfit.bottom == "skirt" ? "hips_skirt" : "hips_pants", "bottom", Torso);
                Add("neck", "skin", Torso);
                Add("top_" + _outfit.top, "top", Torso);
                Add(_outfit.top == "hoodie" ? "hoodie_strings" : null, "fixed", Torso);
                Add(string.IsNullOrEmpty(_outfit.outer) ? null : "outer_" + _outfit.outer, "outer", Torso);
                Add(string.IsNullOrEmpty(_outfit.accent) ? null : "accent_" + _outfit.accent, "accent", Torso);
                Prop("stethoscope", Torso);
                Prop("badge", Torso);
                Add(Has("backpack") ? "backpack_straps" : null, "fixed", Torso);
            }

            public void Arm(string slot, bool back)
            {
                bool longSleeve = !_outfit.short_sleeves
                    && (_outfit.top == "hoodie" || _outfit.top == "shirt" || _outfit.top == "knit");
                bool coat = _outfit.outer == "blazer" || _outfit.outer == "coat" || _outfit.outer == "cardigan";
                Add("arm_skin", "skin", slot, back);
                Add(longSleeve ? "sleeve_long" : "sleeve_short", "top", slot, back);
                Add(coat ? "sleeve_outer" : null, "outer", slot, back);
                Add("hand", "skin", slot, back);
            }

            public void Face(HairStyleData style, bool glasses)
            {
                Add("head", "skin", Head);
                Add("face", "fixed", Head);
                Add("eyes", "fixed", Eyes);
                Add("brows", "hair", Head);
                Add(style?.front, "hair", Head);
                Add(glasses || Has("glasses") ? "glasses" : null, "fixed", Head);
                // 옷에 장식 색이 있으면 베레모도 그 색이에요 (군복, 게시판 71)
                string beret = string.IsNullOrEmpty(_outfit.colors.accent) ? "fixed" : "accent";
                Add(Has("beret") ? "beret" : null, beret, Head);
            }

            private bool Has(string prop) => _outfit.props != null && Array.IndexOf(_outfit.props, prop) >= 0;

            private string Color(string channel)
            {
                switch (channel)
                {
                    case "skin":
                        return _look.SkinColor(_table);
                    case "hair":
                        return _look.HairColorOf(_table, _stage);
                    case "top":
                        return _look.TopColor(_outfit);
                    case "fixed":
                        return null;
                    default:
                        return Pick(channel) ?? _outfit.colors.top;
                }
            }

            private string Pick(string channel)
            {
                OutfitColors c = _outfit.colors;
                string color = channel == "outer" ? c.outer : channel == "bottom" ? c.bottom
                    : channel == "shoes" ? c.shoes : c.accent;
                return string.IsNullOrEmpty(color) ? null : color;
            }
        }
    }
}
