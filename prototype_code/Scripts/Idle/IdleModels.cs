namespace NthLife.Idle
{
    /// <summary>방치로 얻은 돈과 실적.</summary>
    public readonly struct IdleReward
    {
        /// <summary>돈과 실적을 받아 만들어요.</summary>
        public IdleReward(long money, long performance)
        {
            Money = money;
            Performance = performance;
        }

        /// <summary>돈(원).</summary>
        public long Money { get; }

        /// <summary>실적.</summary>
        public long Performance { get; }

        /// <summary>두 값이 같은지.</summary>
        public override bool Equals(object obj) =>
            obj is IdleReward other && other.Money == Money && other.Performance == Performance;

        /// <inheritdoc />
        public override int GetHashCode() => (Money, Performance).GetHashCode();

        /// <inheritdoc />
        public override string ToString() => $"({Money}, {Performance})";
    }

    /// <summary>초당 생산량이에요 (기술 설계 2단계 5장). 수치는 만들 때 정해요 (TBD-006).</summary>
    public readonly struct IdleRate
    {
        /// <summary>초당 돈과 실적을 받아 만들어요.</summary>
        public IdleRate(long moneyPerSecond, long performancePerSecond)
        {
            MoneyPerSecond = moneyPerSecond;
            PerformancePerSecond = performancePerSecond;
        }

        /// <summary>초당 돈.</summary>
        public long MoneyPerSecond { get; }

        /// <summary>초당 실적.</summary>
        public long PerformancePerSecond { get; }

        /// <summary>밀리초 동안 얻는 양 (소수점 아래는 버려요).</summary>
        public IdleReward Earn(long millis) =>
            new IdleReward(MoneyPerSecond * millis / 1000, PerformancePerSecond * millis / 1000);
    }

    /// <summary>세이브에 들어가는 시간 값이에요 (저장 설계 4-1).</summary>
    public sealed class IdleState
    {
        /// <summary>진행과 방치 수입을 이미 계산한 마지막 시각 (서버 시간, 밀리초).</summary>
        public long SettledUntil { get; set; }

        /// <summary>오프라인 보상을 보류 중인지.</summary>
        public bool OfflinePending { get; set; }
    }
}
