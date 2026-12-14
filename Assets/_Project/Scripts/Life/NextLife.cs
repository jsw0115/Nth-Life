using System;
using System.Collections.Generic;
using NthLife.DataModels;
using NthLife.Gauges;

namespace NthLife.Life
{
    /// <summary>
    /// 다음 인생의 형편·자녀·재능 카드를 골라요 (결정 240·443·490, 구현계획_엔딩대물림 G15). 무작위 없이 고른 대로예요.
    /// </summary>
    public sealed class NextLife
    {
        private readonly LegacyData _legacy;
        private readonly int _stones;
        private readonly List<GaugeType> _talents = new List<GaugeType>();

        /// <summary>유산과 가진 환생석으로 만들어요. 형편은 유산 단계, 자녀가 있으면 첫째를 골라 둬요.</summary>
        public NextLife(LegacyData legacy, int stones)
        {
            _legacy = legacy ?? throw new ArgumentNullException(nameof(legacy));
            _stones = stones;
            Tier = legacy.tier;
            Heir = legacy.children.Count > 0 ? legacy.children[0] : null;
        }

        /// <summary>고르기 전에 가진 환생석이에요.</summary>
        public int Stones => _stones;

        /// <summary>고른 형편 번호 (0~4).</summary>
        public int Tier { get; private set; }

        /// <summary>이어받을 자녀. null이면 새 캐릭터예요.</summary>
        public HeirData Heir { get; private set; }

        /// <summary>고른 재능 카드예요. 카드마다 한 장이에요.</summary>
        public IReadOnlyList<GaugeType> Talents => _talents;

        /// <summary>지금 고른 것에 드는 환생석이에요.</summary>
        public int Cost => CostOf(Tier, _talents.Count);

        /// <summary>형편을 골라요. 범위 밖이거나 환생석이 모자라면 아무것도 바꾸지 않고 false예요.</summary>
        public bool PickTier(int tier)
        {
            if (tier < 0 || tier >= LegacyRules.TierCost.Length || CostOf(tier, _talents.Count) > _stones)
            {
                return false;
            }

            Tier = tier;
            return true;
        }

        /// <summary>자녀를 골라요. 자녀가 있으면 꼭 한 명이고, 없으면 null만 돼요. 아니면 예외예요.</summary>
        public void PickHeir(int? index)
        {
            int count = _legacy.children.Count;
            bool valid = index.HasValue ? index.Value >= 0 && index.Value < count : count == 0;
            if (!valid)
            {
                throw new ArgumentOutOfRangeException(nameof(index), index, "이어받을 수 없는 자녀예요.");
            }

            Heir = index.HasValue ? _legacy.children[index.Value] : null;
        }

        /// <summary>재능 카드를 넣거나 빼요. 능력치가 아니거나 환생석이 모자라면 아무것도 바꾸지 않고 false예요.</summary>
        public bool ToggleTalent(GaugeType type)
        {
            if (_talents.Remove(type))
            {
                return true;
            }

            if (!GaugeTypes.IsAbility(type) || CostOf(Tier, _talents.Count + 1) > _stones)
            {
                return false;
            }

            _talents.Add(type);
            return true;
        }

        /// <summary>
        /// 환생석을 빼고 유산의 대기를 풀어요. 형편과 자녀는 남겨요. 이미 풀렸거나 환생석이 모자라면 아무것도 바꾸지 않고
        /// InvalidOperationException이에요.
        /// </summary>
        public void Commit(AccountData account)
        {
            if (!account.legacy.pending || account.rebirth_stones < Cost)
            {
                throw new InvalidOperationException("다음 인생을 정할 수 없어요.");
            }

            account.rebirth_stones -= Cost;
            account.legacy.pending = false;
        }

        // 유산 단계 이하는 무료, 위는 그 단계 값 전부예요 (결정 490).
        private int CostOf(int tier, int talents) =>
            (tier > _legacy.tier ? LegacyRules.TierCost[tier] : 0) + talents * LegacyRules.TalentCost;
    }
}
