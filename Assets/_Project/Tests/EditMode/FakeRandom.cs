using System.Collections.Generic;
using NthLife.Core;

namespace NthLife.Tests
{
    /// <summary>
    /// 정해진 값을 차례로 돌려주는 가짜 무작위 수예요. 값을 다 쓰면 0을 돌려줘요.
    /// </summary>
    public sealed class FakeRandom : IRandom
    {
        private readonly Queue<double> _values;

        /// <summary>
        /// 돌려줄 값들을 받아 만들어요.
        /// </summary>
        public FakeRandom(params double[] values)
        {
            _values = new Queue<double>(values);
        }

        /// <summary>아직 쓰지 않은 값의 수.</summary>
        public int Remaining => _values.Count;

        /// <inheritdoc />
        public double NextDouble()
        {
            return _values.Count > 0 ? _values.Dequeue() : 0.0;
        }

        /// <inheritdoc />
        public int Next(int maxExclusive)
        {
            return 0;
        }
    }
}
