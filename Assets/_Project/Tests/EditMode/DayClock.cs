using NthLife.Life;

namespace NthLife.Tests
{
    /// <summary>
    /// 테스트용 하루 시계예요. TownLoop·SpanLoop의 Tick은 한 번에 MaxStep(0.25초)까지만 흐르는데, 하루는
    /// GameCalendar.DaySeconds(약 0.66초)라서 한 번 Tick으로 한 날이 지나지 않아요. 여기서는 그 한 번이
    /// 꼭 하루가 되도록 배속을 잠깐 바꿔요. 말풍선 같은 실제 시간은 Tick과 똑같이 MaxStep만 흘러요.
    /// </summary>
    public static class DayClock
    {
        /// <summary>한 번의 Tick(최대 MaxStep)에 날이 여러 날 넘어가는 배속 (테스트용).</summary>
        public const float HighSpeed = 12f;

        /// <summary>HighSpeed에서 Tick 한 번에 지나가는 날수 (MaxStep × 배속 ÷ 하루).</summary>
        public static readonly int DaysPerHighSpeedTick = (int)(TownLoop.MaxStep * HighSpeed / GameCalendar.DaySeconds);

        private const float Margin = 1.0001f;

        /// <summary>하루를 지나요. 칸의 마지막 날이 지나 칸을 끝냈으면 true.</summary>
        public static bool TickDay(this TownLoop loop)
        {
            float saved = loop.Speed;
            loop.Speed = SpeedForNextDay(loop.DayIndex, loop.Elapsed);
            bool done = loop.Tick(TownLoop.MaxStep);
            loop.Speed = saved;
            return done;
        }

        /// <summary>하루를 지나요. 기간이 끝났으면 true (끝난 뒤에는 늘 false).</summary>
        public static bool TickDay(this SpanLoop span)
        {
            float saved = span.Speed;
            span.Speed = SpeedForNextDay(span.DayIndex, span.Elapsed);
            bool done = span.Tick(TownLoop.MaxStep);
            span.Speed = saved;
            return done;
        }

        // 지금 쌓인 시간에서 다음 날 경계를 막 넘는 배속 (남은 시간 ÷ 한 번에 흐르는 시간).
        private static float SpeedForNextDay(int dayIndex, float elapsed)
        {
            float remaining = (dayIndex + 1) * GameCalendar.DaySeconds - elapsed;
            return System.Math.Max(remaining, 1e-3f) / TownLoop.MaxStep * Margin;
        }
    }
}
