namespace NthLife.Life
{
    /// <summary>가족 관계예요: 미혼, 연애 중, 결혼, 비혼 (결정 436·469).</summary>
    public enum Relation
    {
        Single,
        Dating,
        Married,
        Unmarried,
    }

    /// <summary>아기 계획이에요 (게시판 3-3-5). 저장이 숫자라 끝에만 더해요. 안 고르면 지금 규칙대로예요.</summary>
    public enum BabyPlan
    {
        Unset,
        Want,
        Later,
        TwoOnly,
    }

    /// <summary>배우자 직업이에요 (결정 436). 결혼할 때 능력 보너스에만 써요 (배우자 수입은 없어요, 결정 13·30).</summary>
    public enum SpouseJob
    {
        None,
        Developer,
        Office,
        /// <summary>연구원이에요 (게시판 13). 저장은 번호라 새 값은 맨 끝에만 더해요.</summary>
        Researcher,
        Civil,
    }

    /// <summary>
    /// 직장 시기 가족 상수예요 (구현계획_가족 Task 1). 값은 모두 초안이고 오너 확인이 필요해요.
    /// </summary>
    public static class FamilyRules
    {
        /// <summary>만날 확률. 대학과 같은 값(3칸 달력의 칸마다 값)이고 칸당은 SlotWeight.PerSlotChance로 바꿔요 (결정 406).</summary>
        public const double MeetChance = UniversityRules.MeetChance;

        /// <summary>이별할 확률. 대학과 같은 값이고 칸당은 SlotWeight.PerSlotChance로 바꿔요 (결정 406).</summary>
        public const double BreakupChance = UniversityRules.BreakupChance;

        /// <summary>연애를 시작하면 멘탈 +10. 초안 (인생 초안 4-6).</summary>
        public const int MetMental = 10;

        /// <summary>이별하면 멘탈 −15. 초안 (결정 471, 인생 초안 4-6).</summary>
        public const int BreakupMental = -15;

        /// <summary>청혼이 나오는 가장 어린 나이. 초안 (결정 446).</summary>
        public const int ProposalMinAge = 26;

        /// <summary>청혼이 나오는 가장 많은 나이. 초안 (결정 446).</summary>
        public const int ProposalMaxAge = 34;

        /// <summary>내가 청혼할 수 있는 나이. 초안 (게시판 3-3-3, E-13).</summary>
        public const int MyProposalMinAge = 26;

        /// <summary>내가 청혼할 수 있는 가장 많은 나이. 초안 (E-13).</summary>
        public const int MyProposalMaxAge = 45;

        /// <summary>내 청혼을 받아들일 확률. 초안 (게시판 3-3-3).</summary>
        public const double MyProposalAccept = 0.7;

        /// <summary>청혼이 나올 확률 (한 해 한 번). 초안 (결정 446).</summary>
        public const double ProposalChance = 0.40;

        /// <summary>연애가 사내 연애일 비율. 초안 (결정 471).</summary>
        public const double OfficeShare = 0.5;

        /// <summary>사외 연애로 결혼할 때 배우자가 개발자일 확률. 초안, 제안 (구현계획_가족 F6).</summary>
        public const double OutsideSpouseDeveloperShare = 0.5;

        /// <summary>사내 연애의 청혼 확률 배수 (0.40 × 1.5 = 60%). 초안 (결정 471).</summary>
        public const double OfficeProposalFactor = 1.5;

        /// <summary>사내 연애가 깨지면 다음 한 칸 성과 −10%. 초안 (결정 471, 인생 초안 4-6).</summary>
        public const int OfficeBreakupPerformancePercent = -10;

        /// <summary>둘이 살기로 하면 쉬기 회복이 더 늘어요. 초안 (게시판 3-3-5).</summary>
        public const int TwoOnlyRestPercent = 10;

        /// <summary>휴식 보너스 +20%. 초안 (인생 초안 4-4).</summary>
        public const int RestBonusPercent = 20;

        /// <summary>배우자 직업 능력 보너스 (개발자면 코딩, 사무직이면 언어). 초안 (인생 초안 4-4).</summary>
        public const int SpouseAbility = 5;

        /// <summary>비혼이면 취미 해금 비용 −1. 초안 (인생 초안 4-4).</summary>
        public const int UnmarriedHobbyCostCut = 1;

        /// <summary>비혼이면 해마다 연말 정산에 멘탈 +8. 초안 (결정 474).</summary>
        public const int UnmarriedYearlyMental = 8;

        /// <summary>출산이 나오는 가장 어린 나이. 초안 (결정 446).</summary>
        public const int BirthMinAge = 28;

        /// <summary>출산이 나오는 가장 많은 나이. 초안 (결정 446).</summary>
        public const int BirthMaxAge = 38;

        /// <summary>출산 확률 (한 해 한 번). 초안 (결정 446).</summary>
        public const double BirthChance = 0.35;

        /// <summary>자녀 수 상한. 초안 (결정 446).</summary>
        public const int MaxChildren = 3;

        /// <summary>생일에 친구가 놀러 오는 나이예요: 이 나이부터 (초안. 0~1살은 아기예요).</summary>
        public const int FriendFromAge = 2;

        /// <summary>이 나이가 되면 생일 친구가 안 와요: 자녀가 집에 없어요 (초안).</summary>
        public const int FriendBelowAge = 20;

        /// <summary>자녀가 결혼하는 나이. 초안 (결정 447).</summary>
        public const int ChildMarryAge = 30;

        /// <summary>자녀가 결혼할 확률. 초안 (결정 447).</summary>
        public const double ChildMarryChance = 0.50;

        /// <summary>첫째 첫만남이용권. 2026년 기준, 확인 필요 (결정 437, 인생 초안 4-5).</summary>
        public const int FirstMeetFirst = 2_000_000;

        /// <summary>둘째 이후 첫만남이용권. 2026년 기준, 확인 필요 (결정 437, 인생 초안 4-5).</summary>
        public const int FirstMeetMore = 3_000_000;

        /// <summary>부모급여 0세 월 금액. 2026년 기준, 확인 필요 (결정 437, 480).</summary>
        public const int ParentBenefitAge0 = 1_000_000;

        /// <summary>부모급여 1세 월 금액. 2026년 기준, 확인 필요 (결정 437, 480).</summary>
        public const int ParentBenefitAge1 = 500_000;

        /// <summary>육아휴직 급여 상한: 1~3달, 4~6달, 7달부터. 2026년 기준, 확인 필요 (결정 437).</summary>
        public static readonly int[] LeaveCaps = { 2_500_000, 2_000_000, 1_600_000 };

        /// <summary>육아휴직 보기 [없음]과 1·2·4칸(1학기 칸부터면 [4개월][6개월][1년]). 초안 (결정 472·486).</summary>
        public static readonly int[] LeaveSlots = { 0, 1, 2, 4 };

        /// <summary>신생아가 있으면 주택담보대출 금리가 줄어요 (−1.0%p). 초안 (인생 초안 4-2).</summary>
        public const double NewbornRateCut = 0.01;

        /// <summary>막내가 이 나이가 되기 전까지 신생아로 쳐요. 초안 (결정 480).</summary>
        public const int NewbornMaxAge = 2;

        /// <summary>자녀 나이 장면이 나오는 나이. 초안 (결정 480).</summary>
        public static readonly int[] ChildCutAges = { 8, 17, 20 };
    }
}
