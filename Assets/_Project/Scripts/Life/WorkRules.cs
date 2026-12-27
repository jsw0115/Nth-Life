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

    /// <summary>
    /// 개발자의 승진 트랙이에요 (인생 초안 3-1, 결정 23·31·125). 회사원은 항상 None이고, 개발자는 3단계 시니어가 된 직후 기술·관리를 골라요.
    /// 고르기 전(1~3단계)도 None이에요. 기술 트랙은 5단계 CTO까지, 관리 트랙은 6단계 대표까지예요.
    /// </summary>
    public enum WorkTrack
    {
        /// <summary>트랙이 없어요 (회사원, 또는 개발자 1~3단계).</summary>
        None,
        /// <summary>기술 트랙이에요. 4 테크리드 · 5 CTO.</summary>
        Tech,
        /// <summary>관리 트랙이에요. 4 팀장 · 5 본부장 · 6 대표.</summary>
        Management,
    }

    /// <summary>개발자의 스택 카드 종류예요 (인생 초안 3-6, 결정 138). 종류마다 최대 3장이에요.</summary>
    public enum StackKind
    {
        /// <summary>언어.</summary>
        Language,
        /// <summary>프레임워크.</summary>
        Framework,
        /// <summary>클라우드.</summary>
        Cloud,
    }

    /// <summary>개발자 앱의 상태예요 (인생 초안 3-6, 결정 138). 한 판에 앱은 1개예요.</summary>
    public enum AppState
    {
        /// <summary>앱을 안 만들었어요.</summary>
        None,
        /// <summary>만드는 중이에요.</summary>
        Building,
        /// <summary>출시했고 대박이에요. 매달 월급날에 앱 수입이 들어와요.</summary>
        Hit,
        /// <summary>출시했고 쪽박이에요.</summary>
        Flop,
    }

    /// <summary>번아웃 단계예요 (결정 346·401). 멘탈이 30 미만인 칸이 이어진 수(streak)로 정해요.</summary>
    public enum BurnoutStage
    {
        /// <summary>멀쩡해요 (0칸).</summary>
        Normal,
        /// <summary>피곤해요 (1칸).</summary>
        Tired,
        /// <summary>지쳤어요 (2~3칸).</summary>
        Exhausted,
        /// <summary>번아웃이에요 (4칸 이상). 휴직으로 이어져요.</summary>
        Burnout,
    }

    /// <summary>휴직이 예약된 까닭이에요 (결정 238·346).</summary>
    public enum LeaveCause
    {
        /// <summary>휴직이 아니에요.</summary>
        None,
        /// <summary>체력·멘탈·건강이 0이 되어 입원했어요.</summary>
        Collapse,
        /// <summary>번아웃으로 쉬어요.</summary>
        Burnout,
    }

    /// <summary>출퇴근 이동 수단이에요. 직급이 오르면 바뀌어요 (결정 230, 콘텐츠 목록 3-1 제안).</summary>
    public enum Commute
    {
        /// <summary>도보 (1단계).</summary>
        Walk,
        /// <summary>버스 (2단계).</summary>
        Bus,
        /// <summary>지하철 (3단계).</summary>
        Subway,
        /// <summary>자차 (4단계 이상).</summary>
        Car,
    }

    /// <summary>주말 출근 때 쓰는 아이템이에요 (인생 초안 3-5). 커피 체력 +5, 영양제 체력 +10, 휴식권 멘탈 +10.</summary>
    public enum WeekendItem
    {
        /// <summary>커피.</summary>
        Coffee,
        /// <summary>영양제.</summary>
        Vitamin,
        /// <summary>휴식권.</summary>
        RestTicket,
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

        /// <summary>관리 트랙의 가장 높은 직급 단계예요 (대표). 인생 초안 3-1, 결정 23·31·125.</summary>
        public const int ManagementTopLevel = 6;

        /// <summary>특급승진 점수선이에요 (78.0 이상이면 확정, 초안). 결정 661.</summary>
        public const int SpecialScore = 78;

        /// <summary>독기 보너스 비율(%)이에요. 승진에서 누락된 다음 결산의 실적 × 1.2. 결정 361.</summary>
        public const int GritPercent = 20;

        /// <summary>승진 시험 문항 수예요. 10문항 × 10점. 결정 259·263.</summary>
        public const int ExamQuestions = 10;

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

        /// <summary>해마다 쌓이는 기술 부채예요 (0~100). 연말 결산 때 더해요. 인생 초안 3-6, 결정 138.</summary>
        public const int DebtPerYear = 10;

        /// <summary>기술 부채의 위쪽 끝이에요. 인생 초안 3-6, 결정 138.</summary>
        public const int DebtMax = 100;

        /// <summary>리팩토링 한 칸으로 줄이는 기술 부채예요 (0에서 멈춰요). 인생 초안 3-6, 결정 138.</summary>
        public const int RefactorDebt = 30;

        /// <summary>그해 처음 리팩토링하면 받는 다음 해 실적 보너스의 위쪽 끝이에요. 인생 초안 3-6, 결정 138.</summary>
        public const int RefactorBonusMax = 5;

        /// <summary>스택 카드 종류마다 가질 수 있는 최대 장수예요. 인생 초안 3-6, 결정 138.</summary>
        public const int StackPerKind = 3;

        /// <summary>서버 증설 카드가 뜨는 직급 단계예요 (개발자만). 인생 초안 3-7, 결정 138.</summary>
        public const int ServerLevel = 4;

        /// <summary>서버를 증설한 뒤 한 해 서버 장애 횟수예요. 인생 초안 3-7, 결정 138.</summary>
        public const int OutageExpanded = 1;

        /// <summary>블로그 한 번으로 오르는 평판이에요. 인생 초안 3-6, 결정 138.</summary>
        public const int BlogReputation = 2;

        /// <summary>앱을 출시하는 데 필요한 점수예요. 앱 칸 하나가 한 해 3점이라 2년이에요. 인생 초안 3-6, 결정 138.</summary>
        public const int AppSlots = 6;

        /// <summary>앱이 대박 날 확률(%)이에요. 출시 때 한 번 굴려요. 인생 초안 3-6, 결정 138.</summary>
        public const int AppChancePercent = 20;

        /// <summary>대박 앱이 월급날마다 벌어 주는 돈(원)이에요. 한 번에 오가는 금액이라 int예요. 인생 초안 3-6, 결정 138.</summary>
        public const int AppMonthly = 300000;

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

        /// <summary>강제 야근을 직접 거절했을 때 워라밸 포인트예요. 초안 (게시판 48, E-05).</summary>
        public const int DeclinedOvertimePoints = 2;

        /// <summary>연말에 정리한 강제 야근 하나의 워라밸 포인트예요. 초안 (게시판 48, E-05).</summary>
        public const int ClearedOvertimePoints = 1;

        /// <summary>동료의 부탁을 갚을 때 드는 멘탈이에요 (초안, 게시판 74).</summary>
        public const int FavorMental = -5;

        /// <summary>장애의 [원인까지 찾기]에 드는 멘탈이에요 (초안, 게시판 47).</summary>
        public const int RootCauseMental = -3;

        /// <summary>[원인까지 찾기]가 줄이는 기술 부채예요 (초안, 게시판 47).</summary>
        public const int RootCauseDebt = 5;

        /// <summary>
        /// 사건을 마치고 얻는 이로운 값이에요. 업무함에서 늦게 하면 절반이고 소수는 버려요. 초안 (게시판 48, D-04·E-02).
        /// </summary>
        public static int Gain(int value, bool late) => late ? value / 2 : value;

        /// <summary>값의 percent%예요. 소수는 버려요.</summary>
        public static int Share(int value, int percent) => value * percent / 100;

        /// <summary>야근 한 번의 실적 변화예요. 제안값.</summary>
        public const int OvertimePerformance = 5;

        /// <summary>여행(연차) 한 번의 실적 변화예요. 제안값.</summary>
        public const int TripPerformance = -5;

        /// <summary>연차는 한 번에 3일이에요 (결정 750).</summary>
        public const int DaysPerUse = 3;

        /// <summary>한 해에 연차를 쓰는 횟수예요. 3일씩 5번이라 15일이에요 (결정 750, 인생 초안 3-5).</summary>
        public const int DaysOffPerYear = 5;

        /// <summary>빚 갚기 기본 비율(%)이에요. 연봉 대비. 제안값.</summary>
        public const int DefaultRepayPercent = 10;

        /// <summary>학자금 상환 비율로 고를 수 있는 값인지예요 (5·10·20%).</summary>
        public static bool IsRepayPercent(int percent) => percent == 5 || percent == 10 || percent == 20;

        /// <summary>번아웃으로 세는 멘탈 기준이에요. 이 값 미만인 칸이 이어지면 번아웃이에요. 결정 346·401.</summary>
        public const int BurnoutMental = 30;

        /// <summary>번아웃이 되는, 멘탈이 기준 미만인 칸 수예요. 결정 346·401.</summary>
        public const int BurnoutSlots = 4;

        /// <summary>이직 때 두 번 연속 누락한 승진 횟수 조건이에요. 인생 초안 3-2.</summary>
        public const int TransferMisses = 2;

        /// <summary>이직하려면 있어야 하는 전체 근속(결산을 마친 햇수, 지금 회사 근속이 아님) 최소값이에요. C7, 결정 156.</summary>
        public const int TransferMinYears = 1;

        /// <summary>월급 협상으로 오르는 비율(%)이에요. 인생 초안 2-4.</summary>
        public const int NegotiationPercent = 5;

        /// <summary>정년 퇴직금을 온전히 받는 한 회사 근속 햇수예요. 제안값 (결정 345).</summary>
        public const int TenureYears = 10;

        /// <summary>주말 출근 한 번에 오르는 성과예요. 인생 초안 3-5.</summary>
        public const int WeekendPerformance = 2;

        /// <summary>주말 출근 한 번에 받는 토큰이에요. 인생 초안 3-5.</summary>
        public const int WeekendTokens = 1;

        /// <summary>커피 한 잔의 토큰 값이에요. 인생 초안 3-5.</summary>
        public const int CoffeeCost = 1;

        /// <summary>커피로 오르는 체력이에요. 인생 초안 3-5.</summary>
        public const int CoffeeStamina = 5;

        /// <summary>영양제의 토큰 값이에요. 인생 초안 3-5.</summary>
        public const int VitaminCost = 2;

        /// <summary>영양제로 오르는 체력이에요. 인생 초안 3-5.</summary>
        public const int VitaminStamina = 10;

        /// <summary>휴식권의 토큰 값이에요. 인생 초안 3-5.</summary>
        public const int RestTicketCost = 3;

        /// <summary>휴식권으로 오르는 멘탈이에요. 인생 초안 3-5.</summary>
        public const int RestTicketMental = 10;

        public const int BonusFloor = 60;
        private const int BonusSpan = 40;
        private const int MonthsPerYear = 12;

        /// <summary>
        /// 그 직군·트랙에서 가장 높은 직급 단계예요. 개발자 관리 트랙만 6, 나머지는 5 (인생 초안 3-1, 결정 23·31·125).
        /// </summary>
        public static int TopLevelOf(Career career, WorkTrack track)
        {
            return RankTable(career, track).Length;
        }

        /// <summary>
        /// 직급 이름이에요. 회사원 사원·대리·과장·부장·이사, 개발자 신입·주니어·시니어 다음
        /// 기술 트랙 테크리드·CTO, 관리 트랙 팀장·본부장·대표.
        /// </summary>
        public static string RankName(Career career, WorkTrack track, int level)
        {
            string[] names = RankTable(career, track);
            return names[ClampLevel(career, track, level) - 1];
        }

        /// <summary>트랙 없이 부르는 예전 판이에요 (WorkTrack.None으로 넘겨요).</summary>
        public static string RankName(Career career, int level)
        {
            return RankName(career, WorkTrack.None, level);
        }

        /// <summary>
        /// 직급 배율이에요 (1.0/1.25/1.5/1.9, 5단계는 회사원 2.4·기술 CTO 3.0·관리 본부장 2.4, 관리 6단계 대표 3.0).
        /// </summary>
        public static double PayMultiplier(Career career, WorkTrack track, int level)
        {
            double[] table = MultiplierTable(career, track);
            return table[ClampLevel(career, track, level) - 1];
        }

        /// <summary>트랙 없이 부르는 예전 판이에요 (WorkTrack.None으로 넘겨요).</summary>
        public static double PayMultiplier(Career career, int level)
        {
            return PayMultiplier(career, WorkTrack.None, level);
        }

        /// <summary>
        /// 기본 월급에 직급 배율을 곱한 월급(원)이에요. 한 번에 오가는 금액이라 int예요 (구현계획_직장후속 F2).
        /// years는 근속이에요. 해마다 오르는 직업(공무원)만 더해져요 (결정 654).
        /// </summary>
        public static int MonthlyPay(int basePay, Career career, WorkTrack track, int level, int years = 0)
        {
            double raise = 1 + CareerTable.Of(career).YearlyRaise * years;
            return (int)Math.Round(basePay * PayMultiplier(career, track, level) * raise);
        }

        /// <summary>트랙 없이 부르는 예전 판이에요 (WorkTrack.None으로 넘겨요).</summary>
        public static int MonthlyPay(int basePay, Career career, int level)
        {
            return MonthlyPay(basePay, career, WorkTrack.None, level);
        }

        /// <summary>그 직급에 오르려고 일한 최소 햇수예요. 1단계는 첫 승진 햇수, 5단계(본부장→대표)는 4년, 6단계는 승진 없음.</summary>
        public static int MinYears(int level, int firstPromotionYears)
        {
            switch (level)
            {
                case 1: return firstPromotionYears;
                case 2: return 4;
                case 3: return 6;
                case 4: return 6;
                case 5: return 4; // 본부장 → 대표 (관리 트랙만 닿아요). 인생 초안 3-1, 결정 23·31·125.
                default: return int.MaxValue;
            }
        }

        /// <summary>진로마다의 최소 햇수예요. 첫 승진이 늦는 학력은 직급 표가 따로인 직업에서도 그만큼 늦어요.</summary>
        public static int MinYears(Career career, int level, int firstPromotionYears)
        {
            int[] stay = CareerTable.Of(career).StayYears;
            if (stay == null)
            {
                return MinYears(level, firstPromotionYears);
            }

            int late = firstPromotionYears - HiringRules.FirstPromotionYears(Education.University); // 결정 123
            return level > stay.Length ? int.MaxValue : stay[level - 1] + (level == 1 ? late : 0);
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

        /// <summary>
        /// 승진 점수예요. 실적 40% + 평판 20% + 상사 호감 20% + 시험 20% (모두 0~100, 인생 초안 3-2).
        /// 소수 오차 없이 비교하려고 정수 합 실적×4 + 평판×2 + 호감×2 + 시험×2(P4)를 10으로 나눠요 (69.6, 70.0 정확).
        /// </summary>
        public static double PromotionScore(int performance, int reputation, int bossFavor, int exam)
        {
            int sum = performance * 4 + reputation * 2 + bossFavor * 2 + exam * 2;
            return sum / 10.0;
        }

        /// <summary>승진 합격 여부예요. 합격선 70.0 이상 (인생 초안 3-2).</summary>
        public static bool Passes(double score)
        {
            return score >= PassScore;
        }

        /// <summary>특급승진 조건이에요. 78.0 이상이면 학력과 상관없이 돼요 (결정 661).</summary>
        public static bool SpecialPasses(double score)
        {
            return score >= SpecialScore;
        }

        /// <summary>독기를 얹은 실적이에요. 실적 × 12 ÷ 10을 버림하고 100에서 잘라요 (결정 361, 구현계획_승진시험 Q1).</summary>
        public static int WithGrit(int performance)
        {
            return Math.Min(100, performance * (100 + GritPercent) / 100);
        }

        /// <summary>기술 부채가 깎는 실적이에요. 부채 10마다 −2, 나머지는 버려요 (인생 초안 3-6, 결정 138).</summary>
        public static int DebtPenalty(int debt)
        {
            return -2 * (debt / 10);
        }

        /// <summary>
        /// 한 해의 서버 장애 횟수예요. 회사원 0, 개발자 2, 서버를 증설한 개발자 1 (인생 초안 3-7, 결정 138).
        /// </summary>
        public static int OutageCount(Career career, bool expanded)
        {
            int outages = CareerTable.Of(career).Outages;
            return expanded && outages > 0 ? OutageExpanded : outages;
        }

        /// <summary>앱이 대박인지예요. roll(0 이상 1 미만) × 100이 20 미만이면 대박 (인생 초안 3-6, 결정 138).</summary>
        public static bool AppHits(double roll)
        {
            return roll * 100 < AppChancePercent;
        }

        /// <summary>서버 증설 카드를 보여 줄지예요. 개발자가 4단계 이상일 때만이에요 (인생 초안 3-7, 결정 138).</summary>
        public static bool ServersOffered(Career career, int level)
        {
            return career == Career.Developer && level >= ServerLevel;
        }

        /// <summary>직급 단계의 이동 수단이에요. 1 도보, 2 버스, 3 지하철, 4 이상 자차 (결정 230, 콘텐츠 목록 3-1 제안).</summary>
        public static Commute CommuteOf(int level)
        {
            switch (level)
            {
                case 1: return Commute.Walk;
                case 2: return Commute.Bus;
                case 3: return Commute.Subway;
                default: return level < 1 ? Commute.Walk : Commute.Car;
            }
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

        /// <summary>멘탈 30 미만이 이어진 칸 수로 본 번아웃 단계예요. 0 멀쩡, 1 피곤, 2·3 지침, 4 이상 번아웃 (결정 346).</summary>
        public static BurnoutStage StageOf(int streak)
        {
            if (streak >= BurnoutSlots)
            {
                return BurnoutStage.Burnout;
            }

            return streak >= 2 ? BurnoutStage.Exhausted : streak == 1 ? BurnoutStage.Tired : BurnoutStage.Normal;
        }

        /// <summary>협상한 월급(원)이에요. 기본 월급 × 1.05 (인생 초안 2-4).</summary>
        public static int Negotiated(int basePay)
        {
            return (int)Math.Round((long)basePay * (100 + NegotiationPercent) / 100.0); // long으로 곱해 넘치지 않아요
        }

        /// <summary>그 회사 근속이 정년 퇴직금을 온전히 받을 만큼인지예요 (10년 이상, 결정 345).</summary>
        public static bool FullTenure(int companyYears)
        {
            return companyYears >= TenureYears;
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

        private static string[] RankTable(Career career, WorkTrack track)
        {
            CareerInfo info = CareerTable.Of(career);
            return track == WorkTrack.Management && info.ManagementRanks != null ? info.ManagementRanks : info.Ranks;
        }

        /// <summary>
        /// 주말(토·일)인지 봐요. 기기 날짜의 요일만 보고 공휴일은 따지지 않아요 (결정 358, 인생 초안 3-5).
        /// </summary>
        public static bool IsWeekend(DateTime day)
        {
            return day.DayOfWeek == DayOfWeek.Saturday || day.DayOfWeek == DayOfWeek.Sunday;
        }

        /// <summary>
        /// 주말 아이템의 토큰 값이에요 (인생 초안 3-5).
        /// </summary>
        public static int Cost(WeekendItem item)
        {
            switch (item)
            {
                case WeekendItem.Coffee:
                    return CoffeeCost;
                case WeekendItem.Vitamin:
                    return VitaminCost;
                default:
                    return RestTicketCost;
            }
        }

        private static double[] MultiplierTable(Career career, WorkTrack track)
        {
            CareerInfo info = CareerTable.Of(career);
            return track == WorkTrack.Management && info.ManagementPay != null ? info.ManagementPay : info.Pay;
        }

        private static int ClampLevel(Career career, WorkTrack track, int level)
        {
            return Math.Max(1, Math.Min(TopLevelOf(career, track), level));
        }
    }
}
