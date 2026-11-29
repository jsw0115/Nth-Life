using System;
using System.Collections.Generic;

namespace NthLife.Core
{
    /// <summary>
    /// 가중치에 따라 하나를 뽑아요 (결정 52, 기술 설계 6장).
    /// </summary>
    public static class WeightedPicker
    {
        /// <summary>
        /// 가중치를 앞에서부터 더한 누적값이 뽑은 수보다 처음 커지는 후보를 골라요.
        /// </summary>
        public static T Pick<T>(IReadOnlyList<T> items, Func<T, double> weightOf, IRandom random)
        {
            if (items.Count == 0)
            {
                throw new ArgumentException("후보가 없어요.", nameof(items));
            }

            double roll = random.NextDouble() * TotalWeight(items, weightOf);
            double cumulative = 0;
            foreach (T item in items)
            {
                cumulative += weightOf(item);
                if (roll < cumulative)
                {
                    return item;
                }
            }

            return items[items.Count - 1];
        }

        private static double TotalWeight<T>(IReadOnlyList<T> items, Func<T, double> weightOf)
        {
            double total = 0;
            foreach (T item in items)
            {
                total += weightOf(item);
            }

            return total;
        }
    }
}
