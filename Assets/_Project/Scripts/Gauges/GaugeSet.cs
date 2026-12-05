namespace NthLife.Gauges
{
    /// <summary>
    /// 게이지 9개의 값이에요.
    /// </summary>
    public sealed class GaugeSet
    {
        private readonly int[] _values = new int[9];
        private readonly int[] _caps = new int[9];

        /// <summary>
        /// 능력치와 생존 게이지 시작값으로 만들어요.
        /// </summary>
        public GaugeSet(int startAbility, int startSurvival)
        {
            foreach (GaugeType type in GaugeTypes.Abilities)
            {
                Set(type, startAbility);
            }

            foreach (GaugeType type in GaugeTypes.Survival)
            {
                Set(type, startSurvival);
            }
        }

        /// <summary>값을 돌려줘요.</summary>
        public int Get(GaugeType type)
        {
            return _values[(int)type];
        }

        /// <summary>값을 정해요.</summary>
        public void Set(GaugeType type, int value)
        {
            _values[(int)type] = value;
        }

        /// <summary>값을 더해요.</summary>
        public void Add(GaugeType type, int amount)
        {
            _values[(int)type] += amount;
        }

        /// <summary>
        /// 지금 가장 높은 능력치예요. 값이 같으면 Abilities 순서에서 앞의 것이에요 (기술 설계 6장).
        /// </summary>
        public GaugeType HighestAbility()
        {
            GaugeType best = GaugeTypes.Abilities[0];
            foreach (GaugeType type in GaugeTypes.Abilities)
            {
                if (Get(type) > Get(best))
                {
                    best = type;
                }
            }

            return best;
        }

        /// <summary>
        /// 생존 게이지 중 가장 낮은 값이에요.
        /// </summary>
        public int LowestSurvival()
        {
            int lowest = Get(GaugeTypes.Survival[0]);
            foreach (GaugeType type in GaugeTypes.Survival)
            {
                if (Get(type) < lowest)
                {
                    lowest = Get(type);
                }
            }

            return lowest;
        }

        /// <summary>
        /// 능력치는 min~max, 생존 게이지는 max를 넘지 않게 맞춰요 (게임 흐름 4-2 8번).
        /// </summary>
        public void Clamp(int min, int max)
        {
            foreach (GaugeType type in GaugeTypes.Abilities)
            {
                Set(type, System.Math.Max(min, System.Math.Min(Cap(type, max), Get(type))));
            }

            foreach (GaugeType type in GaugeTypes.Survival)
            {
                Set(type, System.Math.Min(Cap(type, max), Get(type)));
            }
        }

        /// <summary>
        /// 그 게이지만 상한을 올려요 (병역 뒤 체력 최대치 +10, 대학 4년 설계 4-4). Clamp가 이 값을 존중하고,
        /// 기본 상한보다 낮은 값은 무시해요.
        /// </summary>
        public void SetMax(GaugeType type, int max)
        {
            _caps[(int)type] = max;
        }

        /// <summary>그 게이지의 지금 상한이에요 (기본 상한과 올린 상한 중 큰 값).</summary>
        public int MaxOf(GaugeType type, int defaultMax) => Cap(type, defaultMax);

        private int Cap(GaugeType type, int defaultMax) => System.Math.Max(defaultMax, _caps[(int)type]);
    }
}
