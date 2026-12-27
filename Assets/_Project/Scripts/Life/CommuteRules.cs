using System;

namespace NthLife.Life
{
    /// <summary>점심 메뉴예요 (결정 227).</summary>
    public enum LunchMenu
    {
        /// <summary>김치찌개: 체력 +5.</summary>
        KimchiStew,
        /// <summary>돈가스: 실적 +2.</summary>
        PorkCutlet,
        /// <summary>샐러드: 건강 +5.</summary>
        Salad,
        /// <summary>국밥: 멘탈 +5.</summary>
        RiceSoup,
    }

    /// <summary>퇴근길에 들르는 곳이에요 (결정 229).</summary>
    public enum CommuteStop
    {
        /// <summary>편의점.</summary>
        Store,
        /// <summary>치킨집·포장마차.</summary>
        Pub,
        /// <summary>헬스장.</summary>
        Gym,
        /// <summary>학원.</summary>
        Academy,
    }

    /// <summary>퇴근길에 생기는 일이에요 (결정 229·751).</summary>
    public enum CommuteEvent
    {
        /// <summary>아무 일도 없어요.</summary>
        None,
        /// <summary>지옥철: 멘탈 −3.</summary>
        PackedTrain,
        /// <summary>상사 전화: 야근해 달라는 카드가 떠요.</summary>
        BossCall,
        /// <summary>노을: 멘탈 +3.</summary>
        Sunset,
    }

    /// <summary>점심 룰렛과 퇴근길의 값이에요 (인생 초안 7-1, 결정 227·229·751). 값은 모두 초안이에요.</summary>
    public static class CommuteRules
    {
        /// <summary>점심 버프: 체력·건강·멘탈.</summary>
        public const int LunchBody = 5;

        /// <summary>돈가스의 실적.</summary>
        public const int LunchPerformance = 2;

        /// <summary>학원에 들르면 다음 승진 시험에 더하는 점수.</summary>
        public const int AcademyExam = 5;

        /// <summary>지옥철(−)과 노을(+)이 바꾸는 멘탈.</summary>
        public const int EventMental = 3;

        /// <summary>일마다 생길 확률, % (결정 751).</summary>
        public const int EventPercent = 10;

        private static readonly int[] s_costs = { 10_000, 30_000, 20_000, 100_000 };

        /// <summary>들르는 값 (원).</summary>
        public static int CostOf(CommuteStop stop) => s_costs[(int)stop];

        /// <summary>0 이상 1 미만의 굴림으로 생기는 일을 정해요. 하루에 많아야 하나예요.</summary>
        public static CommuteEvent EventOf(double roll)
        {
            switch ((int)(roll * 100) / EventPercent)
            {
                case 0: return CommuteEvent.PackedTrain;
                case 1: return CommuteEvent.BossCall;
                case 2: return CommuteEvent.Sunset;
                default: return CommuteEvent.None;
            }
        }

        /// <summary>들른 곳이 체력·멘탈·건강에 주는 값이에요. 학원은 시험 점수만 올려서 모두 0이에요.</summary>
        public static (int stamina, int mental, int health) BodyOf(CommuteStop stop)
        {
            switch (stop)
            {
                case CommuteStop.Store: return (5, 0, 0);
                case CommuteStop.Pub: return (0, 8, 0);
                case CommuteStop.Gym: return (-3, 0, 5);
                case CommuteStop.Academy: return (0, 0, 0);
                default: throw new ArgumentOutOfRangeException(nameof(stop), stop, "모르는 곳이에요.");
            }
        }
    }
}
