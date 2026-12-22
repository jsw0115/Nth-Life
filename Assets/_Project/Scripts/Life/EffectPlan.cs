using System;
using NthLife.Gauges;

namespace NthLife.Life
{
    /// <summary>
    /// 한 기간(칸, 휴학·병역 한 해)에 쌓을 게이지·돈 변화의 합이에요. 날마다 몫을 나눠 더하면 마지막 날에 합이
    /// 정확히 이 값이 돼요 (하루 흐름 구현 계획 ★2). 범위 자르기는 하지 않아요.
    /// </summary>
    public sealed class EffectPlan
    {
        private static readonly GaugeType[] Types = (GaugeType[])Enum.GetValues(typeof(GaugeType));

        private readonly int[] _gauges = new int[Types.Length];

        /// <summary>돈 변화(원).</summary>
        public int Money { get; }

        private EffectPlan(int[] gauges, int money)
        {
            Array.Copy(gauges, _gauges, _gauges.Length);
            Money = money;
        }

        /// <summary>돈만 바뀌는 계획 (병역 한 해 등).</summary>
        public static EffectPlan Of(int money) => new EffectPlan(new int[Types.Length], money);

        /// <summary>게이지 하나와 돈이 바뀌는 계획 (어학연수 언어 +30 등).</summary>
        public static EffectPlan Of(GaugeType type, int amount, int money)
        {
            var gauges = new int[Types.Length];
            gauges[(int)type] = amount;
            return new EffectPlan(gauges, money);
        }

        /// <summary>Weighed에 줄 나머지 배열의 길이: 게이지 9개(GaugeType 순서) + 돈(끝).</summary>
        public static int CarrySize => Types.Length + 1;

        /// <summary>
        /// 칸 하나의 값으로 만든 계획을 그 칸의 날수에 비례해 나눠요 (결정 390). 게이지와 돈마다 SlotWeight.Apply를 쓰고
        /// 나머지는 carry(길이 CarrySize, 끝은 돈)에 남겨 다음 칸으로 넘겨요.
        /// </summary>
        public EffectPlan Weighed(int slotInYear, int[] carry)
        {
            if (carry == null || carry.Length != CarrySize)
            {
                throw new ArgumentException("나머지 배열은 게이지 수 + 1 길이예요.", nameof(carry));
            }

            var gauges = new int[Types.Length];
            for (int i = 0; i < gauges.Length; i++)
            {
                gauges[i] = SlotWeight.Apply(_gauges[i], slotInYear, ref carry[i]);
            }

            return new EffectPlan(gauges, SlotWeight.ApplyMoney(Money, slotInYear, ref carry[Types.Length]));
        }

        /// <summary>게이지 9개(GaugeType 순서)와 돈(끝)을 길이 CarrySize 배열로 돌려줘요 (판 저장).</summary>
        public int[] ToArray()
        {
            var values = new int[CarrySize];
            Array.Copy(_gauges, values, _gauges.Length);
            values[Types.Length] = Money;
            return values;
        }

        /// <summary>ToArray로 만든 배열에서 되살려요. 길이가 CarrySize가 아니면 ArgumentException이에요.</summary>
        public static EffectPlan FromArray(int[] values)
        {
            if (values == null || values.Length != CarrySize)
            {
                throw new ArgumentException("쌓는 효과 배열은 게이지 수 + 1 길이예요.", nameof(values));
            }

            var gauges = new int[Types.Length];
            Array.Copy(values, gauges, gauges.Length);
            return new EffectPlan(gauges, values[Types.Length]);
        }

        /// <summary>그 게이지의 변화에 amount를 더한 새 계획이에요 (원래 계획은 안 바꿔요).</summary>
        public EffectPlan Plus(GaugeType type, int amount)
        {
            var gauges = (int[])_gauges.Clone();
            gauges[(int)type] += amount;
            return new EffectPlan(gauges, Money);
        }

        /// <summary>게이지를 하나라도 바꾸는지.</summary>
        public bool ChangesGauges => Array.Exists(_gauges, value => value != 0);

        /// <summary>그 게이지의 변화 합.</summary>
        public int Gauge(GaugeType type) => _gauges[(int)type];

        /// <summary>게이지 9개 값을 GaugeType 순서로 적어 둬요.</summary>
        public static int[] Snapshot(GaugeSet gauges)
        {
            var values = new int[Types.Length];
            foreach (GaugeType type in Types)
            {
                values[(int)type] = gauges.Get(type);
            }

            return values;
        }

        /// <summary>적어 둔 값으로 게이지를 되돌려요.</summary>
        public static void Restore(GaugeSet gauges, int[] values)
        {
            foreach (GaugeType type in Types)
            {
                gauges.Set(type, values[(int)type]);
            }
        }

        /// <summary>before에서 지금 게이지까지의 변화와 돈 변화로 만들어요.</summary>
        public static EffectPlan Between(int[] before, GaugeSet after, int money)
        {
            var deltas = new int[Types.Length];
            foreach (GaugeType type in Types)
            {
                deltas[(int)type] = after.Get(type) - before[(int)type];
            }

            return new EffectPlan(deltas, money);
        }

        /// <summary>
        /// days일 가운데 dayIndex번째 날(0부터)까지 쌓인 몫. total × (dayIndex+1) / days를 정수로 나눠(0 쪽으로 버림)
        /// 어느 날에도 total을 넘지 않고, 마지막 날에 total이 돼요. dayIndex가 0보다 작으면 0이에요.
        /// </summary>
        public static int Cumulative(int total, int dayIndex, int days)
        {
            if (days <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(days), days, "날수는 1 이상이에요");
            }

            int done = Math.Max(0, Math.Min(days, dayIndex + 1));
            return (int)((long)total * done / days);
        }

        /// <summary>fromDay 다음 날부터 toDay까지(0부터) 쌓을 몫을 게이지에 더하고 돈 몫을 돌려줘요.</summary>
        public int AddDays(GaugeSet gauges, int fromDay, int toDay, int days)
        {
            foreach (GaugeType type in Types)
            {
                int total = _gauges[(int)type];
                gauges.Add(type, Cumulative(total, toDay, days) - Cumulative(total, fromDay, days));
            }

            return Cumulative(Money, toDay, days) - Cumulative(Money, fromDay, days);
        }
    }
}
