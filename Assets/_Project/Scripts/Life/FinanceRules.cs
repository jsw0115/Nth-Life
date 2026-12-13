namespace NthLife.Life
{
    /// <summary>
    /// [돈] 메뉴의 금융 수치예요 (인생 초안 5장·5-1·5-2, 결정 128·141·143·242·243·354·372). 모두 초안이에요 (확인 필요).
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

        /// <summary>파이어족 목표 자산(원). 초안 (결정 121).</summary>
        public const long FireGoal = 500_000_000L;

        /// <summary>가상 기업 수 (결정 128, 인생 초안 5장).</summary>
        public const int StockCount = 10;

        /// <summary>처음 주가(원). 제안값이에요.</summary>
        public const int StartPrice = 10_000;

        /// <summary>주가가 내려갈 수 있는 가장 낮은 값(원). 제안값이에요.</summary>
        public const int MinPrice = 100;

        /// <summary>기업 한 해 변동의 아래 끝. 위아래 끝 사이를 고르게 뽑아요 (결정 143, 제안값).</summary>
        public const double YearLow = -0.30;

        /// <summary>기업 한 해 변동의 위 끝.</summary>
        public const double YearHigh = 0.40;

        /// <summary>달말 가격이 직선에서 흔들리는 폭: 직선 가격 × (1 ± 이 값)을 고르게 뽑아요 (결정 423, 제안값).</summary>
        public const double MonthWobble = 0.10;

        /// <summary>업종 뉴스 변동 폭. -10%~+10%를 고르게 뽑아요.</summary>
        public const double NewsRange = 0.10;

        /// <summary>한 해가 폭락일 확률 (7년에 한 번쯤).</summary>
        public const double CrashChance = 1.0 / 7;

        /// <summary>폭락 해 모든 기업의 목표 변동.</summary>
        public const double CrashDrop = -0.35;

        /// <summary>폭락 다음 해 모든 기업 목표에 더하는 변동 (결정 372).</summary>
        public const double RecoveryBoost = 0.20;

        /// <summary>폭락 뒤 이 값만큼의 해 동안 RecoveryBoost를 더해요 (결정 372).</summary>
        public const int RecoveryYears = 2;

        /// <summary>소문이 나쁜 소식일 확률. 아니면 좋은 소식이에요 (결정 242).</summary>
        public const double RumorDownChance = 0.8;

        /// <summary>소문 기업의 목표 변동 (나쁜 소식은 -, 좋은 소식은 +).</summary>
        public const double RumorMove = 0.30;

        /// <summary>내 회사 성과가 이 값 이상이면 연말 가격에 EmployerMove를 더해요.</summary>
        public const int EmployerHigh = 70;

        /// <summary>내 회사 성과가 이 값 미만이면 연말 가격에서 EmployerMove를 빼요.</summary>
        public const int EmployerLow = 40;

        /// <summary>내 회사 성과에 따른 연말 가격 변동.</summary>
        public const double EmployerMove = 0.03;

        /// <summary>신문 구독료(월, 원) (결정 243).</summary>
        public const int NewspaperFee = 30_000;

        /// <summary>신문 힌트가 맞을 확률 (결정 243).</summary>
        public const double NewspaperHit = 0.6;

        /// <summary>행운 복권 한 장 값(원) (결정 140·153, 인생 초안 5-2).</summary>
        public const int TicketPrice = 10_000;

        /// <summary>한 달에 살 수 있는 복권 수.</summary>
        public const int TicketsPerMonth = 5;

        /// <summary>복권을 살 수 있는 가장 어린 나이.</summary>
        public const int LotteryMinAge = 20;

        /// <summary>복권 1~4등 당첨 확률 (인생 초안 5-2). 한 장마다 한 번만 뽑아요. 초안이에요.</summary>
        public static readonly double[] RankOdds = { 1e-6, 1.0 / 50000, 1.0 / 500, 0.1 };

        /// <summary>복권 1~4등 상금(원). RankOdds와 같은 순서예요. 초안이에요.</summary>
        public static readonly long[] RankPrize = { 1_000_000_000L, 20_000_000L, 500_000L, 10_000L };
    }
}
