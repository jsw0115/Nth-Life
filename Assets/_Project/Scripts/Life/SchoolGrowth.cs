using System;
using System.Collections.Generic;
using NthLife.DataModels;
using NthLife.Gauges;

namespace NthLife.Life
{
    /// <summary>
    /// 학교가 주는 능력치 상승률이에요 (결정 316). 선택으로 오른 능력치에 해마다 쌓이는 비율만큼을 더해요
    /// (고1 rate, 고2 2×rate, 고3 3×rate). 정수 게이지라 모자란 소수는 모아 두었다가 1이 되면 더해요.
    /// </summary>
    public sealed class SchoolGrowth
    {
        private readonly Dictionary<GaugeType, double> _carry = new Dictionary<GaugeType, double>();
        private GrowthData _growth = new GrowthData();

        /// <summary>
        /// 학교를 정하고 모아 둔 소수를 지워요.
        /// </summary>
        public void Reset(SchoolData school)
        {
            _growth = school.growth;
            _carry.Clear();
        }

        /// <summary>
        /// 선택 전 능력치를 기억해요.
        /// </summary>
        public static int[] Snapshot(GaugeSet gauges)
        {
            var values = new int[GaugeTypes.Abilities.Length];
            for (int i = 0; i < values.Length; i++)
            {
                values[i] = gauges.Get(GaugeTypes.Abilities[i]);
            }

            return values;
        }

        /// <summary>
        /// 선택으로 오른 능력치(before와 비교)에 상승률만큼을 더해요. yearIndex는 0부터 센 학년이에요.
        /// </summary>
        public void Apply(GaugeSet gauges, int[] before, int yearIndex)
        {
            for (int i = 0; i < before.Length; i++)
            {
                GaugeType type = GaugeTypes.Abilities[i];
                int gain = gauges.Get(type) - before[i];
                if (gain <= 0 || !Grows(type))
                {
                    continue;
                }

                double total = (_carry.TryGetValue(type, out double kept) ? kept : 0.0)
                    + (gain * _growth.rate * (yearIndex + 1));
                int whole = (int)Math.Floor(total);
                _carry[type] = total - whole;
                gauges.Add(type, whole);
            }
        }

        /// <summary>모아 둔 소수를 GaugeType 차례 배열로 돌려줘요 (판 저장, 없는 게이지는 0).</summary>
        public double[] CarryArray()
        {
            var values = new double[Enum.GetValues(typeof(GaugeType)).Length];
            foreach (KeyValuePair<GaugeType, double> pair in _carry)
            {
                values[(int)pair.Key] = pair.Value;
            }

            return values;
        }

        /// <summary>저장한 소수 이월로 되돌려요. 길이가 맞지 않으면 ArgumentException이에요. Reset 뒤에 불러요.</summary>
        public void RestoreCarry(double[] carry)
        {
            if (carry == null || carry.Length != Enum.GetValues(typeof(GaugeType)).Length)
            {
                throw new ArgumentException("성장 이월 배열은 게이지 수 길이예요.", nameof(carry));
            }

            _carry.Clear();
            for (int i = 0; i < carry.Length; i++)
            {
                if (carry[i] != 0.0)
                {
                    _carry[(GaugeType)i] = carry[i];
                }
            }
        }

        private bool Grows(GaugeType type)
        {
            foreach (string key in _growth.abilities)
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
