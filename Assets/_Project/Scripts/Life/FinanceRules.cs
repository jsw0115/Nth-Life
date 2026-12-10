namespace NthLife.Life
{
    /// <summary>
    /// [돈] 메뉴의 금융 수치예요 (인생 초안 5장·5-1·5-2, 결정 141·354). 모두 초안이에요 (확인 필요).
    /// 돈 비율은 부동소수 대신 정수 퍼센트로 계산해요 (예금 3%, 기여금 6%). 아래 Rate 상수는 화면 표시용이에요.
    /// </summary>
    public static class FinanceRules
    {
        /// <summary>예금 연이율 (표시용). 계산은 DepositRatePercent로 해요.</summary>
        public const double DepositRate = 0.03;

        /// <summary>예금 연이율(%). 한 달 이자는 잔액 × 이 값 ÷ 1200이에요 (결정 371).</summary>
        public const int DepositRatePercent = 3;

        /// <summary>청년미래적금에 들 수 있는 가장 어린 나이.</summary>
        public const int SavingMinAge = 19;

        /// <summary>청년미래적금에 들 수 있는 가장 많은 나이.</summary>
        public const int SavingMaxAge = 34;

        /// <summary>적금 월 납입액의 단위(원).</summary>
        public const int SavingStep = 100_000;

        /// <summary>적금 월 납입액의 최대(원).</summary>
        public const int SavingMax = 500_000;

        /// <summary>적금 만기(달).</summary>
        public const int SavingMonths = 36;

        /// <summary>정부 기여금 비율 (표시용). 계산은 SavingBonusPercent로 해요.</summary>
        public const double SavingBonusRate = 0.06;

        /// <summary>정부 기여금 비율(%). 넣은 돈 × 이 값 ÷ 100이에요. 만기 때만 받아요.</summary>
        public const int SavingBonusPercent = 6;

        /// <summary>파이어족 목표 자산(원).</summary>
        public const long FireGoal = 500_000_000L;
    }
}
