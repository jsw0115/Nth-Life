namespace NthLife.Life
{
    /// <summary>
    /// 노후 상수예요 (구현계획_엔딩대물림 G7~G10, 결정 160·440). 값은 모두 초안이고 오너 확인이 필요해요.
    /// </summary>
    public static class RetirementRules
    {
        /// <summary>한 묶음의 햇수. 초안 (결정 440).</summary>
        public const int BundleYears = 5;

        /// <summary>묶음마다 고르는 칸 수. 초안 (결정 495).</summary>
        public const int PickCount = 3;

        /// <summary>한 인생이 끝나는 나이. 초안 (결정 440).</summary>
        public const int EndAge = 100;

        /// <summary>연금을 받기 시작하는 나이. 초안 (결정 160).</summary>
        public const int PensionAge = 65;

        /// <summary>은퇴 직전 월급 가운데 연금 비율(%). 초안 (결정 160).</summary>
        public const int PensionPercent = 30;

        /// <summary>건강 관리: 건강 +5, 30만 원. 초안 (결정 440).</summary>
        public const int CareHealth = 5;

        /// <summary>건강 관리 비용. 초안 (결정 440).</summary>
        public const int CareCost = 300_000;

        /// <summary>취미: 멘탈 +8. 초안 (결정 440).</summary>
        public const int HobbyMental = 8;

        /// <summary>손주: 멘탈 +10, 20만 원. 초안 (결정 440).</summary>
        public const int GrandchildMental = 10;

        /// <summary>손주 비용. 초안 (결정 440).</summary>
        public const int GrandchildCost = 200_000;

        /// <summary>그 나이의 해에 줄어드는 건강: 60~79세 3, 80세부터 5. 초안 (인생 초안 6-1).</summary>
        public static int HealthDecay(int age) => age >= 80 ? 5 : age >= 60 ? 3 : 0;
    }
}
