using System;
using System.Collections.Generic;
using NthLife.Core;

namespace NthLife.Life
{
    /// <summary>아이 이름 규칙과 기본 이름 30개예요 (성별 무관, 제안, 결정 473).</summary>
    public static class ChildNames
    {
        private const int MaxLength = 8;

        public static readonly IReadOnlyList<string> All = new[]
        {
            "하늘", "바다", "나무", "보람", "다온", "하람", "이든", "새봄", "아라", "가온",
            "누리", "도담", "라온", "마루", "미르", "나래", "소담", "아름", "이레", "자람",
            "푸름", "하나", "한결", "해든", "슬기", "예솔", "온유", "시온", "채움", "다솜",
        };

        /// <summary>1~8자이고 띄어쓰기가 없어야 해요. 아니면 ArgumentException이에요.</summary>
        public static void Check(string name)
        {
            if (string.IsNullOrEmpty(name) || name.Length > MaxLength || name.IndexOfAny(new[] { ' ', '\t', '　' }) >= 0)
            {
                throw new ArgumentException("이름은 띄어쓰기 없이 1~8자예요.", nameof(name));
            }
        }

        /// <summary>
        /// taken(형제와 부모 이름)을 빼고 겹치지 않게 count개를 골라요 (count가 0~남은 이름 수가 아니면 ArgumentOutOfRangeException).
        /// </summary>
        public static IReadOnlyList<string> Pick(IRandom random, int count, IEnumerable<string> taken = null)
        {
            var pool = new List<string>(All);
            if (taken != null)
            {
                pool.RemoveAll(new HashSet<string>(taken).Contains);
            }

            if (count < 0 || count > pool.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(count));
            }

            var picked = new List<string>(count);
            for (int i = 0; i < count; i++)
            {
                int index = random.Next(pool.Count);
                picked.Add(pool[index]);
                pool.RemoveAt(index);
            }

            return picked;
        }
    }
}
