using NthLife.Core;

namespace NthLife.Tests
{
    /// <summary>
    /// 언제나 같은 값을 돌려주는 가짜 무작위 수예요. 다 쓰는 일이 없어요 (<see cref="FakeRandom"/>은 다 쓰면 0이에요).
    /// </summary>
    public sealed class ConstantRandom : IRandom
    {
        private readonly double _value;

        /// <summary>NextDouble이 늘 돌려줄 값을 받아요.</summary>
        public ConstantRandom(double value)
        {
            _value = value;
        }

        /// <inheritdoc />
        public double NextDouble() => _value;

        /// <inheritdoc />
        public int Next(int maxExclusive) => 0;
    }
}
