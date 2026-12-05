using NthLife.Gauges;

namespace NthLife.Idle
{
    /// <summary>
    /// 켜 둔 동안의 방치 수입이에요 (결정 135). 서버 시간이 없어도 실행 시간으로 쌓아요.
    /// </summary>
    public static class IdleEngine
    {
        /// <summary>
        /// 흐른 실행 시간만큼 수입을 더하고 settled_until도 같은 만큼 옮겨요. 1년 게이지가 차 있으면 수입은 0이에요.
        /// </summary>
        public static IdleReward Run(IdleState state, AgeClock clock, IdleRate rate, long elapsedMillis)
        {
            long productive = clock.Advance(elapsedMillis);
            state.SettledUntil += elapsedMillis;
            return rate.Earn(productive);
        }
    }

    /// <summary>
    /// 꺼 둔 동안의 정산이에요 (저장 설계 6장 3~5번).
    /// </summary>
    public static class OfflineSettlement
    {
        private static readonly IdleReward None = new IdleReward(0, 0);

        /// <summary>
        /// 서버 시간이 없으면(null) 보류해요. 있으면 settled_until부터 지금까지를 정산하고, 보상은 상한까지만 줘요.
        /// 꺼 둔 시간은 1년 게이지에도 더해요 (결정 245).
        /// </summary>
        public static IdleReward Settle(
            IdleState state, AgeClock clock, IdleRate rate, long? serverNowMillis, long capMillis)
        {
            if (serverNowMillis == null)
            {
                state.OfflinePending = true;
                return None;
            }

            long elapsed = serverNowMillis.Value - state.SettledUntil;
            state.OfflinePending = false;
            if (elapsed <= 0)
            {
                return None;
            }

            clock.Advance(elapsed);
            state.SettledUntil = serverNowMillis.Value;
            return rate.Earn(System.Math.Min(elapsed, capMillis));
        }

        /// <summary>오프라인 동안 생존 게이지가 바닥 값 아래로 내려가지 않게 올려요 (명세서 5-2).</summary>
        public static void ApplySurvivalFloor(GaugeSet gauges, int floor)
        {
            foreach (GaugeType type in GaugeTypes.Survival)
            {
                if (gauges.Get(type) < floor)
                {
                    gauges.Set(type, floor);
                }
            }
        }
    }
}
