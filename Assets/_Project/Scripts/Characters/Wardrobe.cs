using System;
using System.Collections.Generic;
using NthLife.DataModels;

namespace NthLife.Characters
{
    /// <summary>
    /// 착장 목록이에요. 단계·계열마다 기본 착장을 고르고, 옷장에서 입은 옷이 맞으면 그 옷을 입혀요 (결정 298).
    /// </summary>
    public sealed class Wardrobe
    {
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
        public OutfitData DefaultFor(string gender, string stage, string track)
        {
            OutfitData exact = string.IsNullOrEmpty(track) ? null : FindDefault(gender, stage, stage + ":" + track);
            return exact ?? FindDefault(gender, stage, stage);
        }

        /// <summary>입은 옷이 가진 옷이고 지금 맞으면 그 옷, 아니면 기본 착장이에요.</summary>
        public OutfitData Wear(string gender, string stage, string track, Closet closet)
        {
            OutfitData chosen = closet != null && closet.Owns(closet.Equipped) ? Find(closet.Equipped) : null;
            return chosen != null && Fits(chosen, gender, stage) ? chosen : DefaultFor(gender, stage, track);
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
