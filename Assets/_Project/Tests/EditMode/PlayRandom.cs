using NthLife.Core;

namespace NthLife.Tests
{
    /// <summary>
    /// 수능 [맡기기]의 놀이 점수를 65로 정해 주는 무작위예요 (91차 670). 몇 번 뽑았는지도 세요.
    /// </summary>
    public sealed class PlayRandom : IRandom
    {
        /// <summary>정수를 뽑은 횟수예요.</summary>
        public int Calls { get; private set; }

        /// <inheritdoc />
        public double NextDouble() => 0.5;

        /// <inheritdoc />
        public int Next(int maxExclusive)
        {
            Calls++;
            return 25; // 40 + 25 = 65
        }
    }
}
