using System;
using NthLife.DataModels;
using NthLife.Gauges;

namespace NthLife.Life
{
    /// <summary>
    /// 효과에 성향·재능 배율을 곱해 게이지에 더해요 (게임 흐름 4-3, sim.py apply()).
    /// </summary>
    public sealed class EffectApplier
    {
        private readonly PrototypeRulesData _rules;

        /// <summary>
        /// 규칙 데이터를 받아 만들어요.
        /// </summary>
        public EffectApplier(PrototypeRulesData rules)
        {
            _rules = rules;
        }

        /// <summary>
        /// "지금 가장 높은 능력치"를 먼저 적용하고 나머지 게이지를 더해요.
        /// 지금 데이터에서 highest_ability는 멘탈과만 함께 나와서 순서가 결과를 바꾸지 않아요.
        /// </summary>
        public void Apply(GaugeSet gauges, GaugeValues effects, Tendency tendency)
        {
            if (effects.highest_ability != 0)
            {
                GaugeType top = gauges.HighestAbility();
                gauges.Add(top, Scaled(top, effects.highest_ability, tendency));
            }

            foreach (GaugeType type in (GaugeType[])Enum.GetValues(typeof(GaugeType)))
            {
                int value = effects.Get(type);
                if (value != 0)
                {
                    gauges.Add(type, Scaled(type, value, tendency));
                }
            }
        }

        /// <summary>
        /// value × 배율을 반올림해요. Math.Round는 Python round와 같은 짝수 쪽 반올림이에요 (기술 설계 6장).
        /// </summary>
        public int Scaled(GaugeType type, int value, Tendency tendency)
        {
            double multiplier = GaugeTypes.IsAbility(type)
                ? AbilityMultiplier(type, value, tendency)
                : MentalMultiplier(type, value, tendency);
            return (int)Math.Round(value * multiplier);
        }

        private double AbilityMultiplier(GaugeType type, int value, Tendency tendency)
        {
            double multiplier = 1.0;
            if (value <= 0)
            {
                return multiplier;
            }

            int threshold = _rules.tendency_threshold;
            if (tendency.IsDiligent(threshold) && Contains(_rules.diligent_abilities, type))
            {
                multiplier *= _rules.diligent_ability_multiplier;
            }

            if (tendency.IsFree(threshold))
            {
                multiplier *= _rules.free_ability_multiplier;
            }

            return multiplier * TalentMultiplier(type, tendency);
        }

        private double TalentMultiplier(GaugeType type, Tendency tendency)
        {
            bool talented = tendency.TalentCount >= _rules.talent_threshold;
            return talented && Contains(_rules.talent_abilities, type) ? _rules.talent_ability_multiplier : 1.0;
        }

        private double MentalMultiplier(GaugeType type, int value, Tendency tendency)
        {
            double multiplier = 1.0;
            if (type != GaugeType.Mental)
            {
                return multiplier;
            }

            int threshold = _rules.tendency_threshold;
            if (value < 0 && tendency.IsDiligent(threshold))
            {
                multiplier *= _rules.diligent_mental_loss_multiplier;
            }

            if (value > 0 && tendency.IsFree(threshold))
            {
                multiplier *= _rules.free_mental_gain_multiplier;
            }

            return multiplier;
        }

        private static bool Contains(string[] keys, GaugeType type)
        {
            foreach (string key in keys)
            {
                if (GaugeTypes.FromKey(key) == type)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
