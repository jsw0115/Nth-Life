using System;
using NthLife.Gauges;

namespace NthLife.Life
{
    /// <summary>야근할 때 고르는 야식이에요 (인생 초안 3-4). 치킨 멘탈 +5, 피자 체력 +5, 컵라면 멘탈 +2·체력 +2·건강 −2.</summary>
    public enum LateSnack
    {
        /// <summary>야식을 안 먹어요.</summary>
        None,
        /// <summary>치킨.</summary>
        Chicken,
        /// <summary>피자.</summary>
        Pizza,
        /// <summary>컵라면.</summary>
        CupRamen,
    }

    /// <summary>강제 야근에 대한 대답이에요. 놓쳤을 때의 기본 대답도 이 값이에요 (구현계획_직장말풍선 E3).</summary>
    public enum OvertimeAnswer
    {
        /// <summary>거절해요.</summary>
        Decline,
        /// <summary>받아요.</summary>
        Accept,
    }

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

        /// <summary>평판 시작값이에요 (0~100). 결정 343.</summary>
        public const int StartReputation = 50;

        /// <summary>상사 호감 시작값이에요 (0~100). 결정 343.</summary>
        public const int StartBossFavor = 50;

        /// <summary>한 해에 뜨는 강제 야근 횟수예요. 인생 초안 3-4.</summary>
        public const int ForcedPerYear = 4;

        /// <summary>칼퇴 문화가 열린 뒤 한 해 강제 야근 횟수예요. 인생 초안 3-4.</summary>
        public const int ForcedAfterKaltoe = 2;

        /// <summary>한 해에 뜨는 마감 야근 횟수예요. 인생 초안 3-4.</summary>
        public const int DeadlinePerYear = 2;

        /// <summary>한 해에 뜨는 서버 장애 횟수예요 (개발자만). 인생 초안 3-7.</summary>
        public const int OutagePerYear = 2;

        /// <summary>야근 택시비(원)예요. 야근할 때마다 받아요. 인생 초안 3-4.</summary>
        public const int TaxiFare = 30000;

        /// <summary>마감 야근을 해냈을 때 받는 돈(원)이에요. 인생 초안 3-4.</summary>
        public const int DeadlineReward = 500000;

        /// <summary>탭 연타 목표 횟수예요. 제안값 (결정 341).</summary>
        public const int RushGoal = 20;

        /// <summary>탭 연타 제한 시간(초)이에요. 인생 초안 3-4.</summary>
        public const float RushSeconds = 10f;

        /// <summary>워라밸 1점으로 올리는 멘탈이에요. 결정 342.</summary>
        public const int PointMental = 10;

        /// <summary>취미 하나를 여는 데 드는 워라밸 점수예요. 결정 342.</summary>
        public const int HobbyCost = 3;

        /// <summary>칼퇴 문화가 열리는 직급 단계예요. 인생 초안 3-4.</summary>
        public const int KaltoeLevel = 3;

        /// <summary>칼퇴 문화가 열리는 누적 워라밸 점수예요. 인생 초안 3-4.</summary>
        public const int KaltoeEarned = 10;

        /// <summary>강제 야근을 받았을 때 실적 변화예요. 인생 초안 3-4.</summary>
        public const int ForcedAcceptPerformance = 3;

        /// <summary>강제 야근을 받았을 때 멘탈 변화예요. 인생 초안 3-4.</summary>
        public const int ForcedAcceptMental = -8;

        /// <summary>강제 야근을 받았을 때 상사 호감 변화예요. 제안값 (결정 343).</summary>
        public const int ForcedAcceptFavor = 2;

        /// <summary>강제 야근을 거절했을 때 상사 호감 변화예요. 인생 초안 3-4.</summary>
        public const int ForcedDeclineFavor = -5;

        /// <summary>마감 야근 성공 때 실적 변화예요. 인생 초안 3-4.</summary>
        public const int DeadlinePassPerformance = 8;

        /// <summary>마감 야근 성공 때 상사 호감 변화예요. 제안값 (결정 343).</summary>
        public const int DeadlinePassFavor = 3;

        /// <summary>마감 야근 실패 때 실적 변화예요. 인생 초안 3-4.</summary>
        public const int DeadlineFailPerformance = -5;

        /// <summary>마감 야근 실패 때 평판 변화예요. 제안값 (결정 343).</summary>
        public const int DeadlineFailReputation = -3;

        /// <summary>서버 장애를 대응했을 때 실적 변화예요. 인생 초안 3-7.</summary>
        public const int OutageFixPerformance = 3;

        /// <summary>서버 장애를 대응했을 때 평판 변화예요. 제안값 (결정 343).</summary>
        public const int OutageFixReputation = 2;

        /// <summary>서버 장애를 놓쳤을 때 실적 변화예요. 인생 초안 3-7.</summary>
        public const int OutageMissPerformance = -5;

        /// <summary>서버 장애를 놓쳤을 때 멘탈 변화예요. 인생 초안 3-7.</summary>
        public const int OutageMissMental = -5;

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

        /// <summary>승진 시험 난이도예요. 오를 단계 2·3 easy, 4 normal, 5·6 hard (제안값, 결정 259).</summary>
        public static string ExamDifficulty(int targetLevel)
        {
            return targetLevel <= 3 ? "easy" : targetLevel == 4 ? "normal" : "hard";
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

        /// <summary>칼퇴 문화가 열릴 때인지: 직급 3단계 이상이고 누적 워라밸 점수가 10 이상이에요.</summary>
        public static bool KaltoeReady(int level, int earned)
        {
            return level >= KaltoeLevel && earned >= KaltoeEarned;
        }

        /// <summary>한 해의 강제 야근 횟수예요. 칼퇴 문화가 열렸으면 2번, 아니면 4번.</summary>
        public static int ForcedCount(bool kaltoe)
        {
            return kaltoe ? ForcedAfterKaltoe : ForcedPerYear;
        }

        /// <summary>
        /// 생존 게이지(체력·멘탈·건강) 하나에 amount를 더해요. 내릴 때는 0 밑으로 내려가지 않고(이미 음수면 그 값 밑으로
        /// 내려가지 않아요), 올릴 때는 그 게이지 상한에서 멈춰요(이미 넘었으면 그 값 위로 오르지 않아요).
        /// 그 게이지만 바꾸고 다른 게이지는 자르지 않아요 (칸 도중에 쌓이는 값을 건드리지 않게, ClaimBubble과 같아요).
        /// 범위를 벗어난 값을 자르는 일과 0이 된 뒤의 조기 종료 판정은 칸 끝의 기존 규칙대로예요.
        /// </summary>
        public static void AddSurvival(SchoolLifeSession school, GaugeType type, int amount)
        {
            int before = school.Gauges.Get(type);
            int low = Math.Min(before, 0);
            int high = Math.Max(before, school.MaxOf(type));
            school.Gauges.Add(type, Math.Max(low, Math.Min(high, before + amount)) - before);
        }

        /// <summary>
        /// 야식 효과를 게이지에 더해요 (인생 초안 3-4). mental은 같은 때 멘탈에 더할 다른 변화(강제 야근 받기 −8)예요.
        /// 게이지마다 합친 값을 AddSurvival 한 번으로 더해서, 0에서 자른 뒤에 야식을 더하지 않아요 (멘탈 3 + 받기·치킨 → 0).
        /// </summary>
        public static void ApplySnack(SchoolLifeSession school, LateSnack snack, int mental = 0)
        {
            foreach (GaugeType type in GaugeTypes.Survival)
            {
                int change = SnackChange(snack, type) + (type == GaugeType.Mental ? mental : 0);
                if (change != 0)
                {
                    AddSurvival(school, type, change);
                }
            }
        }

        /// <summary>야식 하나가 그 생존 게이지에 더하는 값이에요: 치킨 멘탈 +5, 피자 체력 +5, 컵라면 멘탈 +2·체력 +2·건강 −2.</summary>
        public static int SnackChange(LateSnack snack, GaugeType type)
        {
            switch (snack)
            {
                case LateSnack.Chicken:
                    return type == GaugeType.Mental ? 5 : 0;
                case LateSnack.Pizza:
                    return type == GaugeType.Stamina ? 5 : 0;
                case LateSnack.CupRamen:
                    return GaugeTypes.IsAbility(type) ? 0 : type == GaugeType.Health ? -2 : 2;
                default:
                    return 0;
            }
        }

        private static int ClampLevel(int level)
        {
            return Math.Max(1, Math.Min(TopLevel, level));
        }
    }
}
