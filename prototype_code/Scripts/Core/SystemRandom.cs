using System;

namespace NthLife.Core
{
    /// <summary>
    /// System.Random을 쓰는 실제 무작위 수예요. 같은 시드라도 Python과 수열이 달라요 (기술 설계 6장).
    /// </summary>
    public sealed class SystemRandom : IRandom
    {
        private readonly Random _random;

        /// <summary>
        /// 시드를 받아 만들어요.
        /// </summary>
        public SystemRandom(int seed)
        {
            _random = new Random(seed);
        }

        /// <inheritdoc />
        public double NextDouble()
        {
            return _random.NextDouble();
        }

        /// <inheritdoc />
        public int Next(int maxExclusive)
        {
            return _random.Next(maxExclusive);
        }
    }
}
