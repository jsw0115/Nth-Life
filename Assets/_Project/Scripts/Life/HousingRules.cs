using System;

namespace NthLife.Life
{
    /// <summary>사는 곳의 단계예요. 차례는 HousingRules의 표(MonthlyCost 등)와 같아요 (결정 456·457, 인생 초안 4-3).</summary>
    public enum HomeStage
    {
        Parents,
        OneRoom,
        Officetel,
        Jeonse,
        Owned,
    }

    /// <summary>집에 놓는 가구예요 (결정 231). 저장이 이 번호를 써요: 차례를 바꾸지 않아요.</summary>
    public enum Furniture
    {
        /// <summary>침대.</summary>
        Bed,
        /// <summary>소파.</summary>
        Sofa,
        /// <summary>조명.</summary>
        Lamp,
    }

    /// <summary>
    /// 신용 등급과 주거의 상수예요. 값은 모두 초안이에요 (WU-07, 결정 455~464, 인생 초안 4-2·4-3,
    /// [구현계획_주거](docs/구현계획_주거.md)).
    /// </summary>
    public static class HousingRules
    {
        /// <summary>처음 신용 등급이에요. 1이 가장 좋고 5가 가장 나빠요 (인생 초안 4-2, 결정 458, 초안).</summary>
        public const int StartGrade = 3;

        /// <summary>가장 좋은 등급이에요 (인생 초안 4-2, 초안).</summary>
        public const int BestGrade = 1;

        /// <summary>가장 나쁜 등급이에요 (인생 초안 4-2, 초안).</summary>
        public const int WorstGrade = 5;

        /// <summary>이만큼 연속으로 제때 갚으면 등급이 한 칸 올라요 (달, 결정 458, 인생 초안 4-2, 초안).</summary>
        public const int OnTimeMonths = 12;

        /// <summary>주택·전세 대출의 바탕 금리예요 (연, 인생 초안 4-2, 결정 462, 초안).</summary>
        public const double BaseRate = 0.04;

        /// <summary>
        /// 등급(1~5)별로 바탕 금리에 더하는 값이에요: 0 / 0.5 / 1.0 / 2.0 / 4.0%p (인생 초안 4-2, 초안).
        /// </summary>
        public static readonly double[] GradeAdd = { 0, 0.005, 0.010, 0.020, 0.040 };

        /// <summary>
        /// 등급별 금리예요 (바탕 금리 + 가산). 1~5 밖이면 ArgumentOutOfRangeException이에요
        /// (결정 462, 인생 초안 4-2, 초안).
        /// </summary>
        public static double RateFor(int grade)
        {
            if (grade < BestGrade || grade > WorstGrade)
            {
                throw new ArgumentOutOfRangeException(nameof(grade), grade, "신용 등급은 1~5예요.");
            }

            return BaseRate + GradeAdd[grade - 1];
        }

        /// <summary>
        /// 주거 단계별 한 달 집값(원)이에요. 표시용이고 생활비 안이라 따로 빼지 않아요 (결정 455, 인생 초안 4-3, 초안).
        /// 본가 0, 원룸 월세 50만, 오피스텔 월세 80만, 전세 관리비 15만, 내 집 관리비 20만. 차례는 HomeStage예요.
        /// </summary>
        public static readonly int[] MonthlyCost = { 0, 500000, 800000, 150000, 200000 };

        /// <summary>
        /// 주거 단계별 보증금(원)이에요: 원룸 0, 오피스텔 1,000만, 전세 2억. 들어갈 때 맡기고 나갈 때 돌려받아요
        /// (결정 457, 인생 초안 4-3, 오피스텔 값은 초안). 차례는 HomeStage예요.
        /// </summary>
        public static readonly long[] Deposit = { 0, 0, 10_000_000L, 200_000_000L, 0 };

        /// <summary>
        /// 주거 단계별 [집 쉬기] 회복량 가산(%)이에요: 본가·원룸 0, 오피스텔 5, 전세 10, 내 집 15
        /// (결정 456, 초안). 차례는 HomeStage예요.
        /// </summary>
        public static readonly int[] RestBonusPercent = { 0, 0, 5, 10, 15 };

        /// <summary>가구 값(원)이에요: 침대 100만, 소파 50만, 조명 20만 (결정 231). 차례는 Furniture예요.</summary>
        public static readonly long[] FurniturePrice = { 1_000_000L, 500_000L, 200_000L };

        /// <summary>가구 하나마다 [집 쉬기]에 더하는 회복량(%)이에요 (결정 231).</summary>
        public const int FurnitureRestPercent = 5;

        /// <summary>본가에 살면 달마다 체력이 깎이는 양이에요 (결정 456·464, 인생 초안 4-3, 초안).</summary>
        public const int ParentsStaminaPerMonth = -1;

        /// <summary>본가에서 맞는 월말 몇 번마다 잔소리가 떠요 (결정 464, 초안).</summary>
        public const int NagEveryMonths = 3;

        /// <summary>본가 잔소리가 깎는 멘탈이에요 (결정 464, 초안).</summary>
        public const int NagMental = -2;

        /// <summary>청년월세 지원을 받는 가장 어린 나이예요 (결정 463, 결정 127, 초안).</summary>
        public const int SubsidyMinAge = 19;

        /// <summary>청년월세 지원을 받는 가장 많은 나이예요 (결정 463, 결정 127, 초안).</summary>
        public const int SubsidyMaxAge = 34;

        /// <summary>청년월세 지원 월 지급액(원)이에요 (결정 463, 결정 127, 초안).</summary>
        public const int SubsidyMonthly = 200000;

        /// <summary>청년월세 지원은 한 판에 이만큼(달)까지예요 (결정 463, 초안).</summary>
        public const int SubsidyMonths = 24;

        /// <summary>집을 살 때 빌리는 몫(%)이에요. 나머지 30%는 계약금이에요 (인생 초안 4-2, 결정 460, 초안).</summary>
        public const int LoanPercent = 70;

        /// <summary>주택 대출 상환 기간(달)이에요. 30년이에요 (인생 초안 4-2, 초안).</summary>
        public const int LoanMonths = 360;

        /// <summary>전세 보증금에서 빌리는 몫(%)이에요. 이자만 내요 (결정 462, 초안).</summary>
        public const int JeonseLoanPercent = 70;

        /// <summary>집값이 처음 시작하는 값(원)이에요 (결정 460, 인생 초안 4-2, 초안).</summary>
        public const long HouseStartPrice = 500_000_000L;

        /// <summary>집값이 한 해에 가장 크게 떨어지는 비율이에요 (결정 461, 인생 초안 5장, 초안).</summary>
        public const double HouseLow = -0.05;

        /// <summary>집값 변동에서 가장 흔한 비율이에요 (삼각 분포의 꼭짓점, 결정 461, 초안).</summary>
        public const double HouseMode = 0.03;

        /// <summary>집값이 한 해에 가장 크게 오르는 비율이에요 (결정 461, 인생 초안 5장, 초안).</summary>
        public const double HouseHigh = 0.08;

        /// <summary>집을 팔 때 차익에 붙는 세금 비율(%)이에요 (인생 초안 4-2, 초안).</summary>
        public const int SaleTaxPercent = 20;

        /// <summary>
        /// [집 쉬기]처럼 늘어나는 몫(gain)에 percent%를 더할 때, slotInYear번째 칸에 얹는 덤이에요. 한 칸마다 gain에 퍼센트를
        /// 곱해 버리면 gain이 작을 때(체력 15의 5%는 0.75) 덤이 통째로 사라져서, 한 해 합이 3 × gain × percent / 100(버림)이
        /// 되도록 칸마다 나눠요. 덤의 누적은 한 해 날수 비례예요 (결정 456, 초안, 구현계획_주거 Task 3 수정 1).
        /// gain이 0 이하거나 percent가 0 이하면 0이에요.
        /// </summary>
        public static int RecoveryExtra(int gain, int percent, int slotInYear)
        {
            if (gain <= 0 || percent <= 0)
            {
                return 0;
            }

            return RecoveryCumulative(gain, percent, slotInYear + 1) - RecoveryCumulative(gain, percent, slotInYear);
        }

        // 앞 slots칸까지 쌓인 덤: 3 × gain × percent × (지난 날수) / (100 × 365)를 버린 값이에요.
        private static int RecoveryCumulative(int gain, int percent, int slots)
        {
            int days = 0;
            for (int i = 0; i < slots; i++)
            {
                days += GameCalendar.DaysIn(i);
            }

            long scaled = (long)gain * percent * SlotWeight.BaseSlots * days;
            return (int)(scaled / (100L * GameCalendar.DaysInYear));
        }
    }
}
