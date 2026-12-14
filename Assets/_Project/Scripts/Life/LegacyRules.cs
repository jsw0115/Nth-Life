namespace NthLife.Life
{
    /// <summary>
    /// 정산·유산·다음 인생 상수예요 (구현계획_엔딩대물림 G12·G13·G15). 값은 모두 초안이에요.
    /// </summary>
    public static class LegacyRules
    {
        /// <summary>재능 카드 한 장의 환생석이에요. 초안, 결정 240, 인생 초안 7장.</summary>
        public const int TalentCost = 10;

        /// <summary>재능 카드가 올려 주는 능력치예요. 초안, 결정 240.</summary>
        public const int TalentBonus = 20;

        /// <summary>계정이 처음 받는 뱃지의 환생석이에요. 초안, 결정 6, 인생 초안 7장.</summary>
        public const int FirstBadge = 10;

        /// <summary>이미 있는 뱃지의 환생석이에요. 초안, 결정 6, 인생 초안 7장.</summary>
        public const int AgainBadge = 2;

        /// <summary>환생석을 더 주는 시작 형편 번호(가장 낮은 집)예요. 초안, 결정 24, 인생 초안 7장.</summary>
        public const int PoorStartTier = 0;

        /// <summary>가장 낮은 집에서 시작해 조기 종료 없이 마치면 환생석에 곱해요. 초안, 결정 24, 인생 초안 7장.</summary>
        public const int PoorStartFactor = 2;

        /// <summary>형편 번호별 환생석 값이에요. 유산 단계 이하는 무료예요. 초안, 결정 240·490.</summary>
        public static readonly int[] TierCost = { 0, 5, 10, 20, 40 };

        // 2~5단계 집이 되는 순자산(원)이에요. 임시 값, 결정 239·442 (D-20 열림). 이 값은 여기에만 둬요.
        private static readonly long[] s_tierFrom = { 100_000_000L, 300_000_000L, 700_000_000L, 1_500_000_000L };

        /// <summary>남긴 순자산으로 정하는 다음 형편 번호예요 (0~4).</summary>
        public static int TierOf(long netWorth)
        {
            int tier = 0;
            while (tier < s_tierFrom.Length && netWorth >= s_tierFrom[tier])
            {
                tier++;
            }

            return tier;
        }
    }
}
