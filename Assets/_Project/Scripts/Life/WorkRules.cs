using System;

namespace NthLife.Life
{
    /// <summary>
    /// 직장 단계의 계산 규칙이에요 (직장 뼈대 구현 계획 Task 3, 인생 초안 3-1~3-3, 결정 257).
    /// 모든 수치는 초안이고, 근거 없이 처음 정한 값은 "제안값"으로 적었어요.
    /// 금액은 Math.Round 기본값(짝수 반올림)으로 계산해 int 원으로 돌려줘요 (W9).
    /// </summary>
    public static class WorkRules
    {
        /// <summary>가장 높은 직급 단계예요 (회사원 이사, 개발자 CTO). 초안 3-1.</summary>
        public const int TopLevel = 5;

        /// <summary>정년 나이예요. 초안 3-1.</summary>
        public const int RetireAge = 60;

        /// <summary>월급날이에요 (매달 25일). 제안값.</summary>
        public const int PayDay = 25;

        /// <summary>생활비 비율(%)이에요. 월급의 70%. 결정 335 (스토리보드 P-16·TBD-009).</summary>
        public const int LivingPercent = 70;

        /// <summary>승진 합격선이에요 (점수 70 이상). 인생 초안 3-2.</summary>
        public const int PassScore = 70;

        /// <summary>평판 고정값이에요. 평판 시스템이 생기기 전까지 쓰는 제안값.</summary>
        public const int FixedReputation = 50;

        /// <summary>상사 호감 고정값이에요. 상사 호감 시스템이 생기기 전까지 쓰는 제안값.</summary>
        public const int FixedBossFavor = 50;

        /// <summary>야근 한 번의 실적 변화예요. 제안값.</summary>
        public const int OvertimePerformance = 5;

        /// <summary>여행(연차) 한 번의 실적 변화예요. 제안값.</summary>
        public const int TripPerformance = -5;

        /// <summary>빚 갚기 기본 비율(%)이에요. 연봉 대비. 제안값.</summary>
        public const int DefaultRepayPercent = 10;

        private const int BonusFloor = 60;
        private const int BonusSpan = 40;
        private const int MonthsPerYear = 12;

        // 직급 배율 1~5단계 (초안 3-1). 개발자 CTO만 3.0.
        private static readonly double[] s_multipliers = { 1.0, 1.25, 1.5, 1.9, 2.4 };
        private const double DeveloperTopMultiplier = 3.0;

        private static readonly string[] s_officeRanks = { "사원", "대리", "과장", "부장", "이사" };
        private static readonly string[] s_developerRanks = { "신입", "주니어", "시니어", "테크리드", "CTO" };

        /// <summary>직급 이름이에요. 회사원 사원·대리·과장·부장·이사, 개발자 신입·주니어·시니어·테크리드·CTO.</summary>
        public static string RankName(Career career, int level)
        {
            string[] names = career == Career.Developer ? s_developerRanks : s_officeRanks;
            return names[ClampLevel(level) - 1];
        }

        /// <summary>직급 배율이에요 (1.0/1.25/1.5/1.9/2.4, 개발자 5단계는 3.0).</summary>
        public static double PayMultiplier(Career career, int level)
        {
            int clamped = ClampLevel(level);
            if (career == Career.Developer && clamped == TopLevel)
            {
                return DeveloperTopMultiplier;
            }

            return s_multipliers[clamped - 1];
        }

        /// <summary>기본 월급에 직급 배율을 곱한 월급(원)이에요.</summary>
        public static int MonthlyPay(int basePay, Career career, int level)
        {
            return (int)Math.Round(basePay * PayMultiplier(career, level));
        }

        /// <summary>그 직급에 오르려고 일한 최소 햇수예요. 1단계는 첫 승진 햇수, 마지막 단계는 승진 없음.</summary>
        public static int MinYears(int level, int firstPromotionYears)
        {
            switch (level)
            {
                case 1: return firstPromotionYears;
                case 2: return 4;
                case 3: return 6;
                case 4: return 6;
                default: return int.MaxValue;
            }
        }

        /// <summary>월 생활비(원)예요. 월급의 70%.</summary>
        public static int LivingCost(int pay)
        {
            return (int)Math.Round(pay * LivingPercent / 100.0);
        }

        /// <summary>생활비를 뺀 실수령(원)이에요.</summary>
        public static int NetPay(int pay)
        {
            return pay - LivingCost(pay);
        }

        /// <summary>성과급(원)이에요. 월급 × (실적 − 60) ÷ 40, 실적 60 이하는 0, 최대 월급 1개월분.</summary>
        public static int Bonus(int pay, int performance)
        {
            if (performance <= BonusFloor)
            {
                return 0;
            }

            int capped = Math.Min(performance - BonusFloor, BonusSpan);
            return (int)Math.Round(pay * (double)capped / BonusSpan);
        }

        /// <summary>승진 점수예요. 실적 40% + 평판 20% + 상사 호감 20% + 시험 20% (모두 0~100).</summary>
        public static double PromotionScore(int performance, int reputation, int bossFavor, int exam)
        {
            return performance * 0.4 + reputation * 0.2 + bossFavor * 0.2 + exam * 0.2;
        }

        /// <summary>승진 합격 여부예요. 합격선 70 이상.</summary>
        public static bool Passes(double score)
        {
            return score >= PassScore;
        }

        /// <summary>직장 학습으로 늘어나는 능력치예요. S·A +3, B·C +2, D·E +1 (결정 257).</summary>
        public static int Learning(string companyGrade)
        {
            switch (companyGrade)
            {
                case "S":
                case "A":
                    return 3;
                case "B":
                case "C":
                    return 2;
                default:
                    return 1;
            }
        }

        /// <summary>퇴직금(원)이에요. 근속 1년마다 월급 1개월분.</summary>
        public static int Severance(int pay, int years)
        {
            return pay * years;
        }

        /// <summary>빚 갚기 금액(원)이에요. 연봉(월급 × 12)의 percent%.</summary>
        public static int RepayAmount(int pay, int percent)
        {
            return (int)Math.Round((double)pay * MonthsPerYear * percent / 100.0);
        }

        private static int ClampLevel(int level)
        {
            return Math.Max(1, Math.Min(TopLevel, level));
        }
    }
}
