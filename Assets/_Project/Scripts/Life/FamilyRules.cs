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

    /// <summary>배우자 직업이에요 (결정 436). 결혼할 때 능력 보너스에만 써요 (배우자 수입은 없어요, 결정 13·30).</summary>
    public enum SpouseJob
    {
        None,
        Developer,
        Office,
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

        /// <summary>자녀가 결혼하는 나이. 초안 (결정 447).</summary>
        public const int ChildMarryAge = 30;

        /// <summary>자녀가 결혼할 확률. 초안 (결정 447).</summary>
        public const double ChildMarryChance = 0.50;
    }
}
