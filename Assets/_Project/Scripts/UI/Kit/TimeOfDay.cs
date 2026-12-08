using UnityEngine;

namespace NthLife.UI
{
    /// <summary>시간대 (결정 309 경계): 새벽 05~07, 낮 07~17, 저녁 17~20, 밤 20~05시.</summary>
    public enum SkyPhase
    {
        Day,
        Evening,
        Night,
        Dawn,
    }

    /// <summary>
    /// 시간대마다 장면에 덧씌우는 빛깔이에요 (결정 309, 한 달 = 하루는 결정 389). 밤에는 짙은 남색, 새벽에는 분홍빛,
    /// 낮에는 그대로, 저녁에는 주황빛이고 시각 사이는 부드럽게 이어져요. 값은 초안이에요.
    /// </summary>
    public static class TimeOfDay
    {
        /// <summary>정오(분). 마을 구경처럼 시계가 없는 화면은 낮으로 보여요.</summary>
        public const int NoonMinutes = 12 * 60;

        private const int MinutesPerDay = 24 * 60;
        private const int DawnStart = 5 * 60;
        private const int DayStart = 7 * 60;
        private const int EveningStart = 17 * 60;
        private const int NightStart = 20 * 60;

        private static readonly int[] s_minutes =
        {
            0, 5 * 60, 6 * 60, 7 * 60 + 30, 16 * 60 + 30, 18 * 60 + 30, 20 * 60 + 30, 22 * 60, 24 * 60,
        };

        private static readonly Color[] s_colors =
        {
            new Color(0.07f, 0.09f, 0.34f, 0.52f), // 한밤
            new Color(0.07f, 0.09f, 0.34f, 0.52f), // 새벽 전
            new Color(0.98f, 0.52f, 0.58f, 0.30f), // 새벽 분홍빛
            new Color(1f, 0.92f, 0.7f, 0f), // 아침 해가 뜬 뒤
            new Color(1f, 0.82f, 0.5f, 0f), // 오후
            new Color(1f, 0.52f, 0.22f, 0.28f), // 저녁 노을
            new Color(0.12f, 0.12f, 0.4f, 0.46f), // 해 진 뒤
            new Color(0.07f, 0.09f, 0.34f, 0.52f), // 취침 시각
            new Color(0.07f, 0.09f, 0.34f, 0.52f), // 자정
        };

        /// <summary>그 시각(분, 0시부터)에 장면 위에 덮을 색이에요. 알파 0이면 덮지 않아요.</summary>
        public static Color Tint(int minutes)
        {
            int day = Wrap(minutes);
            for (int i = 1; i < s_minutes.Length; i++)
            {
                if (day <= s_minutes[i])
                {
                    float t = Mathf.InverseLerp(s_minutes[i - 1], s_minutes[i], day);
                    return Color.Lerp(s_colors[i - 1], s_colors[i], t);
                }
            }

            return s_colors[s_colors.Length - 1];
        }

        /// <summary>그 시각(분)의 시간대예요. 24시간을 넘거나 음수여도 하루 안으로 돌려 봐요.</summary>
        public static SkyPhase PhaseOf(int minutes)
        {
            int day = Wrap(minutes);
            if (day >= DawnStart && day < DayStart)
            {
                return SkyPhase.Dawn;
            }

            if (day >= DayStart && day < EveningStart)
            {
                return SkyPhase.Day;
            }

            return day >= EveningStart && day < NightStart ? SkyPhase.Evening : SkyPhase.Night;
        }

        /// <summary>날짜 줄에 쓰는 시간대 이름: "낮", "저녁", "밤", "새벽" (결정 396).</summary>
        public static string PhaseName(SkyPhase phase)
        {
            switch (phase)
            {
                case SkyPhase.Evening: return "저녁";
                case SkyPhase.Night: return "밤";
                case SkyPhase.Dawn: return "새벽";
                default: return "낮";
            }
        }

        private static int Wrap(int minutes) => ((minutes % MinutesPerDay) + MinutesPerDay) % MinutesPerDay;
    }
}
