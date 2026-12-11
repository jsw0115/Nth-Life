using System;
using NthLife.Gauges;

namespace NthLife.DataModels
{
    /// <summary>
    /// 게이지 변화량이나 입학 조건이에요. JSON 키와 이름이 같아야 해서 snake_case 필드를 써요 (결정 85).
    /// JSON에 없는 필드는 0으로 남아요.
    /// </summary>
    [Serializable]
    public sealed class GaugeValues
    {
        /// <summary>언어.</summary>
        public int language;
        /// <summary>수리·과학.</summary>
        public int math_science;
        /// <summary>코딩.</summary>
        public int coding;
        /// <summary>미술.</summary>
        public int art;
        /// <summary>기술.</summary>
        public int technical;
        /// <summary>운동.</summary>
        public int sports;
        /// <summary>체력.</summary>
        public int stamina;
        /// <summary>멘탈.</summary>
        public int mental;
        /// <summary>건강.</summary>
        public int health;
        /// <summary>지금 가장 높은 능력치에 더할 값.</summary>
        public int highest_ability;

        /// <summary>값을 그대로 옮긴 새 객체를 돌려줘요. 원본은 안 바꾸고 일부만 고쳐 쓸 때 써요.</summary>
        public GaugeValues Copy() => (GaugeValues)MemberwiseClone();

        /// <summary>
        /// 게이지 하나의 값을 돌려줘요.
        /// </summary>
        public int Get(GaugeType type)
        {
            switch (type)
            {
                case GaugeType.Language: return language;
                case GaugeType.MathScience: return math_science;
                case GaugeType.Coding: return coding;
                case GaugeType.Art: return art;
                case GaugeType.Technical: return technical;
                case GaugeType.Sports: return sports;
                case GaugeType.Stamina: return stamina;
                case GaugeType.Mental: return mental;
                default: return health;
            }
        }
    }
}
