using System;
using System.Collections.Generic;

namespace NthLife.Gauges
{
    /// <summary>
    /// 게이지 9개예요 (능력치 6 + 생존 3, 결정 9, 기획서 4-2).
    /// </summary>
    public enum GaugeType
    {
        Language,
        MathScience,
        Coding,
        Art,
        Technical,
        Sports,
        Stamina,
        Mental,
        Health,
    }

    /// <summary>
    /// 게이지 묶음과 JSON 키 변환이에요.
    /// </summary>
    public static class GaugeTypes
    {
        /// <summary>
        /// 능력치 6개. 순서는 값이 같을 때 가장 높은 능력치를 고르는 순서예요 (prototype_rules의 ability_order).
        /// </summary>
        public static readonly GaugeType[] Abilities =
        {
            GaugeType.Language, GaugeType.MathScience, GaugeType.Coding,
            GaugeType.Art, GaugeType.Technical, GaugeType.Sports,
        };

        /// <summary>
        /// 생존 게이지 3개. 체력·멘탈·건강 순서예요 (sim.py의 SURV 순서).
        /// </summary>
        public static readonly GaugeType[] Survival = { GaugeType.Stamina, GaugeType.Mental, GaugeType.Health };

        private static readonly Dictionary<string, GaugeType> s_byKey = new Dictionary<string, GaugeType>
        {
            { "language", GaugeType.Language }, { "math_science", GaugeType.MathScience },
            { "coding", GaugeType.Coding }, { "art", GaugeType.Art }, { "technical", GaugeType.Technical },
            { "sports", GaugeType.Sports }, { "stamina", GaugeType.Stamina }, { "mental", GaugeType.Mental },
            { "health", GaugeType.Health },
        };

        /// <summary>
        /// JSON 키(예: math_science)를 게이지로 바꿔요.
        /// </summary>
        public static GaugeType FromKey(string key)
        {
            if (!s_byKey.TryGetValue(key, out GaugeType type))
            {
                throw new ArgumentException($"알 수 없는 게이지 키: {key}", nameof(key));
            }

            return type;
        }

        /// <summary>
        /// 능력치인지 알려 줘요.
        /// </summary>
        public static bool IsAbility(GaugeType type)
        {
            return Array.IndexOf(Abilities, type) >= 0;
        }
    }
}
