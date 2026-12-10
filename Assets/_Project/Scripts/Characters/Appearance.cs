using System;
using NthLife.Core;
using NthLife.DataModels;

namespace NthLife.Characters
{
    /// <summary>
    /// 사람마다 다른 생김새예요: 피부색, 머리 모양·색, 안경, 윗옷 색 고르기 (결정 297).
    /// 번호로 들고 있어 한 인생 동안 같은 모습이에요. 노년 단계에서는 노년 머리로 바뀌어요.
    /// </summary>
    public sealed class Appearance
    {
        /// <summary>안경을 쓸 확률 (초안).</summary>
        public const double GlassesChance = 0.2;

        /// <summary>skins 번호.</summary>
        public int Skin { get; set; }

        /// <summary>머리 모양 이름.</summary>
        public string Hair { get; set; }

        /// <summary>hair_colors·senior_hair_colors 번호.</summary>
        public int HairColor { get; set; }

        /// <summary>착장의 top_choices 번호.</summary>
        public int Top { get; set; }

        /// <summary>안경을 쓰는지 (착장에 안경이 있으면 그것도 써요).</summary>
        public bool Glasses { get; set; }

        /// <summary>그 성별이 고를 수 있는 젊은 머리 가운데 하나로 무작위 생김새를 만들어요.</summary>
        public static Appearance Roll(OutfitTable table, string gender, IRandom random)
        {
            HairStyleData[] styles = Array.FindAll(table.hairstyles, style => !style.senior && Allows(style, gender));
            return new Appearance
            {
                Skin = random.Next(Math.Max(1, table.skins.Length)),
                Hair = styles.Length > 0 ? styles[random.Next(styles.Length)].id : null,
                HairColor = random.Next(Math.Max(1, table.hair_colors.Length)),
                Top = random.Next(4),
                Glasses = random.NextDouble() < GlassesChance,
            };
        }

        /// <summary>생김새를 저장 칸에 담아요 (구현계획_저장 Task 3a). 머리 모양이 없으면 빈 글자예요.</summary>
        public LookSaveData ToSave()
        {
            return new LookSaveData
            {
                skin = Skin, hair = Hair ?? string.Empty, hair_color = HairColor, top = Top, glasses = Glasses,
            };
        }

        /// <summary>
        /// 저장 칸으로 생김새를 되살려요. 번호는 0 이상이어야 해요(목록 길이로 나눠 쓰니 어느 표에도 맞아요). 아니면
        /// ArgumentException이에요 (S9).
        /// </summary>
        public static Appearance From(LookSaveData data)
        {
            if (data == null)
            {
                throw new ArgumentNullException(nameof(data));
            }

            if (data.skin < 0 || data.hair_color < 0 || data.top < 0)
            {
                throw new ArgumentException("겉모습 세이브의 번호가 음수예요.", nameof(data));
            }

            return new Appearance
            {
                Skin = data.skin,
                Hair = string.IsNullOrEmpty(data.hair) ? null : data.hair,
                HairColor = data.hair_color,
                Top = data.top,
                Glasses = data.glasses,
            };
        }

        /// <summary>피부색.</summary>
        public string SkinColor(OutfitTable table) => Pick(table.skins, Skin);

        /// <summary>머리 색. 노년 단계는 흰머리 색이에요.</summary>
        public string HairColorOf(OutfitTable table, string stage)
        {
            return Pick(stage == "senior" ? table.senior_hair_colors : table.hair_colors, HairColor);
        }

        /// <summary>머리 모양. 노년 단계는 그 성별의 노년 머리예요.</summary>
        public HairStyleData Style(OutfitTable table, string gender, string stage)
        {
            HairStyleData own = Array.Find(table.hairstyles, style => style.id == Hair);
            if (stage != "senior")
            {
                return own ?? Array.Find(table.hairstyles, style => !style.senior && Allows(style, gender));
            }

            return Array.Find(table.hairstyles, style => style.senior && Allows(style, gender)) ?? own;
        }

        /// <summary>윗옷 색. 착장에 고를 색이 있으면 그중 하나예요.</summary>
        public string TopColor(OutfitData outfit)
        {
            return outfit.top_choices != null && outfit.top_choices.Length > 0
                ? Pick(outfit.top_choices, Top)
                : outfit.colors.top;
        }

        private static bool Allows(HairStyleData style, string gender)
        {
            return style.genders == null || style.genders.Length == 0 || Array.IndexOf(style.genders, gender) >= 0;
        }

        private static string Pick(string[] list, int index)
        {
            return list == null || list.Length == 0 ? null : list[Math.Abs(index) % list.Length];
        }
    }
}
