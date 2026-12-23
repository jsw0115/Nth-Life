using System;
using System.Collections.Generic;
using NthLife.DataModels;
using NthLife.Life;

namespace NthLife.Characters
{
    /// <summary>
    /// 착장 목록이에요. 단계·계열마다 기본 착장을 고르고, 옷장에서 입은 옷이 맞으면 그 옷을 입혀요 (결정 298).
    /// </summary>
    public sealed class Wardrobe
    {
        private const string WinterCoat = "#8A6B4F"; // 겉옷이 없는 기본 착장의 겨울 외투 색 (초안, 게시판 31)

        /// <summary>outfits.json을 받아 만들어요.</summary>
        public Wardrobe(OutfitTable table)
        {
            Table = table ?? throw new ArgumentNullException(nameof(table));
        }

        /// <summary>원본 표.</summary>
        public OutfitTable Table { get; }

        /// <summary>코인 가게와 결제 상품 (목록 순서대로).</summary>
        public IEnumerable<OutfitData> Shop
        {
            get
            {
                foreach (OutfitData outfit in Table.outfits)
                {
                    if (!IsDefault(outfit))
                    {
                        yield return outfit;
                    }
                }
            }
        }

        /// <summary>결제 상품 (목록 순서대로).</summary>
        public IEnumerable<OutfitData> Products => Array.FindAll(Table.outfits, IsPaid);

        /// <summary>그 상품 이름의 옷. 없으면 null.</summary>
        public OutfitData FindProduct(string product)
        {
            return string.IsNullOrEmpty(product) ? null
                : Array.Find(Table.outfits, outfit => outfit.product == product);
        }

        /// <summary>가격도 상품 이름도 없으면 기본 착장이에요.</summary>
        public static bool IsDefault(OutfitData outfit) => outfit.price <= 0 && string.IsNullOrEmpty(outfit.product);

        /// <summary>결제 상품인지 (코인으로 살 수 없음).</summary>
        public static bool IsPaid(OutfitData outfit) => !string.IsNullOrEmpty(outfit.product);

        /// <summary>그 성별·단계가 입을 수 있는 옷인지. 목록이 비면 모두 돼요.</summary>
        public static bool Fits(OutfitData outfit, string gender, string stage)
        {
            return Allows(outfit.stages, stage) && Allows(outfit.genders, gender);
        }

        /// <summary>이름이 같은 착장. 없으면 null.</summary>
        public OutfitData Find(string id)
        {
            return string.IsNullOrEmpty(id) ? null : Array.Find(Table.outfits, outfit => outfit.id == id);
        }

        /// <summary>"단계:계열" 기본 착장, 없으면 "단계" 기본 착장. 둘 다 없으면 null.</summary>
        public OutfitData DefaultFor(string gender, string stage, string track, bool onBreak = false)
        {
            // 방학에는 중·고등학생이 교복 대신 사복이에요 (게시판 31).
            if (onBreak && (stage == "middle" || stage == "high"))
            {
                return FindDefault(gender, "university", "university:casual");
            }

            OutfitData exact = string.IsNullOrEmpty(track) ? null : FindDefault(gender, stage, stage + ":" + track);
            return exact ?? FindDefault(gender, stage, stage);
        }

        /// <summary>입은 옷이 가진 옷이고 지금 맞으면 그 옷, 아니면 그 계절의 기본 착장이에요.</summary>
        public OutfitData Wear(
            string gender, string stage, string track, Closet closet, Season season = Season.Spring,
            bool onBreak = false)
        {
            OutfitData chosen = closet != null && closet.Owns(closet.Equipped) ? Find(closet.Equipped) : null;
            return chosen != null && Fits(chosen, gender, stage) ? chosen
                : InSeason(DefaultFor(gender, stage, track, onBreak), season);
        }

        /// <summary>
        /// 기본 착장을 그 계절에 맞게 바꾼 옷이에요 (게시판 31). 여름에는 겉옷을 벗고 반소매, 겨울에는 외투예요. 앞치마와 가운은 일할 때
        /// 입는 옷이라 그대로 입어요. 이름(id)은 같고 봄·가을은 원래 옷이에요. 착장이 null이면 null이에요.
        /// </summary>
        public static OutfitData InSeason(OutfitData outfit, Season season)
        {
            bool workwear = outfit?.outer == "apron" || outfit?.outer == "coat";
            if (outfit == null || workwear || season == Season.Spring || season == Season.Autumn)
            {
                return outfit;
            }

            return season == Season.Summer ? Summer(outfit) : Winter(outfit);
        }

        private static OutfitData Summer(OutfitData outfit)
        {
            OutfitData light = Copy(outfit);
            light.outer = string.Empty;
            light.top = outfit.top == "shirt" ? "shirt" : "tee";
            light.short_sleeves = true;
            return light;
        }

        private static OutfitData Winter(OutfitData outfit)
        {
            OutfitData warm = Copy(outfit);
            warm.outer = "coat";
            warm.colors.outer = string.IsNullOrEmpty(outfit.colors.outer) ? WinterCoat : outfit.colors.outer;
            warm.bottom = outfit.bottom == "shorts" ? "pants" : outfit.bottom;
            return warm;
        }

        private static OutfitData Copy(OutfitData o)
        {
            OutfitColors c = o.colors;
            return new OutfitData
            {
                id = o.id, name = o.name, top = o.top, bottom = o.bottom, shoes = o.shoes, accent = o.accent,
                held = o.held, props = o.props, top_choices = o.top_choices, stages = o.stages, genders = o.genders,
                defaults = o.defaults, price = o.price, product = o.product,
                colors = new OutfitColors
                {
                    top = c.top, outer = c.outer, bottom = c.bottom, shoes = c.shoes, accent = c.accent,
                },
            };
        }

        private OutfitData FindDefault(string gender, string stage, string key)
        {
            foreach (OutfitData outfit in Table.outfits)
            {
                if (Array.IndexOf(outfit.defaults, key) >= 0 && Fits(outfit, gender, stage))
                {
                    return outfit;
                }
            }

            return null;
        }

        private static bool Allows(string[] list, string value)
        {
            return list == null || list.Length == 0 || Array.IndexOf(list, value) >= 0;
        }
    }
}
