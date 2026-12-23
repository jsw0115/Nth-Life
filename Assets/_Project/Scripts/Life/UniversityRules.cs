using System;
using NthLife.DataModels;

namespace NthLife.Life
{
    /// <summary>
    /// 대학 4년의 규칙 값이에요 (대학 4년 설계 4장, 구현 계획 "전체 제약"). 모두 초안이고, 근거 자료가 없는 값은
    /// "제안값"으로 적었어요. 규칙 값은 JSON이 아니라 이 상수예요 (구현 계획 R6).
    /// </summary>
    public static class UniversityRules
    {
        /// <summary>4년제 학년 수.</summary>
        public const int CollegeYears = 4;

        /// <summary>전문대 학년 수.</summary>
        public const int JuniorYears = 2;

        /// <summary>학기 등록금(원).</summary>
        public const int TuitionPerTerm = 3500000;

        /// <summary>대학생 용돈은 고등학생의 몇 배인지예요 (결정 660).</summary>
        public const int AllowanceFactor = 2;

        /// <summary>학기당 받을 수 있는 생활비 대출 상한(원).</summary>
        public const int LivingLoanPerTerm = 2000000;

        /// <summary>학자금 대출 금리(연). 이자는 갚는 시점(취업 설계)에서 써요 (구현 계획 R4).</summary>
        public const double LoanRate = 0.017;

        /// <summary>휴학 최대 횟수 (결정 324).</summary>
        public const int MaxLeaves = 2;

        /// <summary>병역 봉급(원).</summary>
        public const int MilitaryPay = 13050000;

        /// <summary>병역을 마치면 오르는 체력 최대치.</summary>
        public const int MilitaryStaminaMax = 10;

        /// <summary>어학연수: 언어 +30.</summary>
        public const int LanguageStudyGain = 30;

        /// <summary>어학연수 비용(원).</summary>
        public const int LanguageStudyCost = 10000000;

        /// <summary>워킹홀리데이: 언어 +10.</summary>
        public const int WorkingHolidayGain = 10;

        /// <summary>워킹홀리데이로 번 돈(원).</summary>
        public const int WorkingHolidayPay = 13050000;

        /// <summary>유학: 언어 +40. 제안값 (TBD-005, 오너 확인 필요).</summary>
        public const int StudyAbroadGain = 40;

        /// <summary>유학 비용(원). 제안값 (TBD-005, 오너 확인 필요).</summary>
        public const int StudyAbroadCost = 20000000;

        /// <summary>알바 1년 휴학으로 번 돈(원). 초안 (게시판 23, 91차 668).</summary>
        public const int PartTimeYearPay = 13050000;

        /// <summary>학점 점수: 전공 공부 A, 다른 공부 B, 그 밖 C예요. 초안 (게시판 22, 91차 668).</summary>
        public const int GradeAPoints = 4;
        public const int GradeBPoints = 3;
        public const int GradeCPoints = 2;

        /// <summary>졸업 학점: 학기 평균이 3.5 이상이면 A, 2.5 이상이면 B예요. 초안 (게시판 22).</summary>
        public const double GradeACut = 3.5;
        public const double GradeBCut = 2.5;

        /// <summary>A를 받은 다음 학기의 성적 장학금(원). 초안 (게시판 22).</summary>
        public const int MeritScholarship = 500000;

        /// <summary>한 학기의 학점 점수예요. choice가 null이면 쉬었거나 입원한 학기예요.</summary>
        public static int TermPoints(ChoiceData choice) =>
            choice?.id == "choice_univ_major_reading" ? GradeAPoints
            : choice?.category == "study" ? GradeBPoints
            : GradeCPoints;

        /// <summary>학점 점수 평균의 글자예요.</summary>
        public static char GradeLetter(double average) =>
            average >= GradeACut ? 'A' : average >= GradeBCut ? 'B' : 'C';

        /// <summary>알바 1년 휴학의 체력 변화. 제안값.</summary>
        public const int PartTimeYearStamina = -15;

        /// <summary>
        /// 연애를 시작할 확률. 한 해 3칸이던 때 칸마다 한 번 굴리던 값이에요(결정 327 R5). 한 해 4칸에서는
        /// SlotWeight.PerSlotChance로 1 − (1 − p)^(3/4)(약 7.6%)로 바꿔 칸마다 굴려서 한 해 확률을 같게 해요 (결정 406).
        /// 제안값 (TBD-008, 오너 확인 필요).
        /// </summary>
        public const double MeetChance = 0.10;

        /// <summary>
        /// 연애 중 이별할 확률. MeetChance와 같이 3칸 달력의 칸마다 값이고, 4칸에서는 PerSlotChance로 바꿔 써요 (결정 406).
        /// 제안값 (TBD-008, 오너 확인 필요).
        /// </summary>
        public const double BreakupChance = 0.10;

        /// <summary>연애를 시작하면 멘탈 +10. 제안값.</summary>
        public const int MetPartnerMental = 10;

        /// <summary>이별하면 멘탈 −15. 제안값 (결정 33의 이별 값 재사용).</summary>
        public const int BreakupMental = -15;

        /// <summary>겨울방학 계절학기 보기의 id (결정 394). 캠퍼스 보기는 겨울에 이것 하나뿐이에요.</summary>
        public const string SeasonalTermId = "choice_univ_seasonal";

        /// <summary>계절학기 보기의 화면 이름.</summary>
        public const string SeasonalTitle = "계절학기";

        /// <summary>
        /// 계절학기 비용(원). 학기 기준 값이고 칸 날수에 비례해 내요 (결정 390). 현금에서 내고 장학금·대출은 없어요.
        /// 제안값 (결정 398, 오너 확인 Q9 A).
        /// </summary>
        public const int SeasonalCost = 1750000;

        private const string Grades = "SABCDE";

        // 형편 0~4단계 국가장학금(연, 원). 학기당 절반이에요.
        private static readonly int[] s_scholarshipPerYear = { 6000000, 4400000, 3600000, 1000000, 0 };

        // 등급 S·A·B·C·D·E의 전공 공부 효과 (결정 256): 전공 능력치 / 멘탈 손실.
        private static readonly int[] s_majorGain = { 6, 5, 4, 4, 3, 3 };
        private static readonly int[] s_mentalLoss = { 4, 4, 3, 3, 2, 2 };

        /// <summary>휴학의 이름이에요. 면접관이 기록을 물을 때 써요 (게시판 10).</summary>
        public static string LeaveName(LeaveKind kind)
        {
            return kind switch
            {
                LeaveKind.Military => "병역",
                LeaveKind.LanguageStudy => "어학연수",
                LeaveKind.WorkingHoliday => "워킹홀리데이",
                LeaveKind.StudyAbroad => "유학",
                _ => "알바 1년",
            };
        }

        /// <summary>
        /// 형편(0~4)의 학기당 국가장학금(원).
        /// </summary>
        public static int ScholarshipPerTerm(int wealthTier)
        {
            if (wealthTier < 0 || wealthTier >= s_scholarshipPerYear.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(wealthTier), "형편은 0~4단계예요.");
            }

            return s_scholarshipPerYear[wealthTier] / 2;
        }

        // 국가장학금을 빼고 남은 등록금 가운데 집에서 내 주는 비율(%)이에요. 형편 1~5단계 순서예요 (결정 659).
        private static readonly int[] s_familyPercent = { 0, 0, 20, 50, 100 };

        /// <summary>집에서 내 주는 등록금(원)이에요 (게시판 21, 결정 659). rest는 장학금을 뺀 남은 등록금이에요.</summary>
        public static int FamilyHelp(int wealthTier, int rest) =>
            (int)((long)rest * s_familyPercent[wealthTier] / 100);

        /// <summary>
        /// 입학한 대학·전공에 맞춘 전공 공부 보기를 만들어요 (구현 계획 R8). 전문대는 등급 E와 같아요.
        /// 장소는 학교(Places의 "reading"), 가중치 2는 전공 공부가 자주 나오게 하는 제안값이에요.
        /// </summary>
        public static ChoiceData MajorStudy(UniversityData university, MajorData major)
        {
            int index = Math.Max(0, Grades.IndexOf(university.junior ? 'E' : university.grade[0]));
            var data = new ChoiceData
            {
                id = "choice_univ_major_reading",
                category = "study",
                stage = "university",
                slot = "any",
                title = "전공 공부",
                tendency = "diligent",
                weight = 2,
            };
            data.effects.mental = -s_mentalLoss[index];
            AddMajorAbility(data.effects, major.id, s_majorGain[index]);
            data.conditions.min_age = 19;
            data.conditions.max_age = 22;
            return data;
        }

        /// <summary>
        /// 겨울방학(대학만 캠퍼스가 열려요) 계절학기 보기를 만들어요 (결정 394·398~400). 효과는 전공 공부와 같고(Q11 A)
        /// 장소는 학교예요. 졸업 칸·학기 청구는 바꾸지 않아요 (Q10 A).
        /// </summary>
        public static ChoiceData SeasonalTerm(UniversityData university, MajorData major)
        {
            ChoiceData data = MajorStudy(university, major);
            data.id = SeasonalTermId;
            data.title = SeasonalTitle;
            data.cost.money = SeasonalCost;
            return data;
        }

        private static void AddMajorAbility(GaugeValues effects, string majorId, int gain)
        {
            switch (majorId)
            {
                case "major_engineering": effects.coding = gain; break;
                case "major_natural_science": effects.math_science = gain; break;
                case "major_humanities": effects.language = gain; break;
                default: effects.art = gain; break;
            }
        }
    }
}
