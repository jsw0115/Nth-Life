namespace NthLife.Gauges
{
    /// <summary>
    /// 생존 게이지 0 판정 결과예요.
    /// </summary>
    public enum ZeroResult
    {
        None,
        Hospital,
        EarlyEnd,
    }

    /// <summary>
    /// 생존 게이지 0 판정을 맡아요 (결정 7, 37).
    /// </summary>
    public sealed class GaugeSystem
    {
        private const int MinGauge = 0;

        /// <summary>
        /// 조기 종료가 되는 0 횟수예요.
        /// </summary>
        private readonly int _zeroLimit;

        /// <summary>
        /// 조기 종료 기준 횟수를 받아 만들어요.
        /// </summary>
        public GaugeSystem(int zeroLimit)
        {
            _zeroLimit = zeroLimit;
        }

        /// <summary>
        /// 지금까지 생존 게이지가 0이 된 횟수예요.
        /// </summary>
        public int ZeroCount { get; private set; }

        /// <summary>
        /// 저장한 0 횟수로 되돌려요 (판 저장). 안 남기면 켤 때마다 목숨이 늘어요 (구현계획_저장 표). 음수는 받지 않아요.
        /// </summary>
        public void RestoreZeroCount(int count)
        {
            if (count < 0)
            {
                throw new System.ArgumentOutOfRangeException(nameof(count), count, "0 횟수는 0 이상이에요");
            }

            ZeroCount = count;
        }

        /// <summary>
        /// 생존 게이지마다 따로 0을 세요. 한 칸에서 둘이 0이면 바로 조기 종료예요.
        /// </summary>
        public ZeroResult CheckZeros(GaugeSet gauges)
        {
            ZeroResult result = ZeroResult.None;
            foreach (GaugeType type in GaugeTypes.Survival)
            {
                if (gauges.Get(type) > MinGauge)
                {
                    continue;
                }

                gauges.Set(type, MinGauge);
                ZeroCount++;
                result = ZeroCount >= _zeroLimit ? ZeroResult.EarlyEnd : ZeroResult.Hospital;
                if (result == ZeroResult.EarlyEnd)
                {
                    return result;
                }
            }

            return result;
        }
    }
}
