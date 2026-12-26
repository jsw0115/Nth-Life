using NthLife.DataModels;

namespace NthLife.Life
{
    /// <summary>
    /// 고교 자퇴·검정고시의 값이에요 (결정 710~717). 수치는 모두 초안이에요.
    /// </summary>
    public static class DropoutRules
    {
        /// <summary>자퇴를 예약할 수 있는 학년 수예요. 고1·고2에만 돼요 (결정 711, 구현계획 R3. 초안).</summary>
        public const int ReserveYears = 2;

        /// <summary>검정고시 합격선: 언어 + 수리·과학의 합이에요 (결정 713, 평균 40. 초안).</summary>
        public const int PassSum = 80;

        /// <summary>자퇴생 알바의 벌이(원)예요. 다른 보기처럼 칸 날수에 비례해요 (결정 712, 초안).</summary>
        public const int PartTimePay = 412800;

        /// <summary>자퇴생 알바의 체력 변화예요 (결정 712, 초안).</summary>
        public const int PartTimeStamina = -6;

        /// <summary>자퇴생 알바 보기의 id.</summary>
        public const string PartTimeId = "choice_dropout_part_time";

        /// <summary>자퇴한 판에만 더하는 알바 보기예요 (choices.json에는 없어요, 결정 320의 예외).</summary>
        public static ChoiceData PartTime() => new ChoiceData
        {
            id = PartTimeId,
            category = "play",
            stage = "high",
            title = "알바",
            tendency = "free",
            earn_money = PartTimePay,
            effects = new GaugeValues { stamina = PartTimeStamina },
        };
    }
}
