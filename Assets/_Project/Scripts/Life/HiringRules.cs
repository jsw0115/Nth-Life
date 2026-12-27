using System;
using System.Collections.Generic;

namespace NthLife.Life
{
    /// <summary>진로예요 (취업 설계 4-1).</summary>
    public enum Career
    {
        Developer,
        Office,
        /// <summary>연구원이에요 (게시판 13). 저장은 번호라 새 값은 맨 끝에만 더해요.</summary>
        Researcher,
        Civil,

        /// <summary>자영업이에요 (게시판 13). 월급·직급 대신 가게를 꾸려요 (<see cref="ShopSession"/>).</summary>
        Shop,
    }

    /// <summary>학력이에요 (취업 설계 6-1).</summary>
    public enum Education
    {
        HighSchool,
        JuniorCollege,
        University,
    }

    /// <summary>합격률을 계산할 때 쓰는 지원자의 스펙이에요 (구현 계획 Task 3).</summary>
    public sealed class HireProfile
    {
        public Career Career;
        public Education Education;

        /// <summary>대학 등급 S~E. 대학을 안 갔거나 전문대면 null이에요.</summary>
        public string UniversityGrade;

        public bool MajorMatch;

        /// <summary>취업학교 우대 (결정 90, 구현 계획 R15).</summary>
        public bool VocationalPreferred;

        public int Ability;
        public int CareerYears;
        public bool Intern;
        /// <summary>알바 1년 휴학을 했는지 (게시판 23).</summary>
        public bool PartTimeYear;
        /// <summary>대학 졸업 학점이 A인지 (게시판 22).</summary>
        public bool GradeA;
        public int Certificates;
        public bool InterviewStudy;
        public bool Suit;
        public int PracticeLevel;
    }

    /// <summary>면접 답변을 센 값이에요 (지식 문제 맞음·틀림, 성향 문제 맞음·틀림).</summary>
    public sealed class AnswerTally
    {
        public int KnownRight;
        public int KnownWrong;
        public int StyleMatch;
        public int StyleMiss;
    }

    /// <summary>
    /// 합격률과 신입 월급을 계산하는 순수 함수 모음이에요. 값 근거는 고교 초안 6장, 면접 설계 2·3·5장,
    /// 인생전체 2-4예요. 반올림은 짝수 반올림이라 sim_high.py·life_calc.py의 Python round와 같아요 (구현 계획 R14).
    /// </summary>
    public static class HiringRules
    {
        /// <summary>취업학교 우대 (결정 90).</summary>
        public const int VocationalPreferred = 10;

        /// <summary>취업학교 우대를 받는 기술 값 (결정 90).</summary>
        public const int VocationalTechnicalMin = 70;

        public const int MajorMatchBonus = 5;
        public const int CareerPerYear = 2;
        public const int CareerMax = 10;
        public const int InternCareer = 2;

        /// <summary>알바 1년 휴학의 경력 보정. 초안 (게시판 23, 91차 668).</summary>
        public const int PartTimeYearCareer = 2;

        /// <summary>졸업 학점 A의 합격률 보정. 초안 (게시판 22, 91차 668).</summary>
        public const int GradeABonus = 2;
        public const int CertificateEach = 3;
        public const int CertificateMax = 9;

        /// <summary>면접 스터디 보정. 제안값 (TBD-005, 확인 필요).</summary>
        public const int InterviewStudyBonus = 2;

        /// <summary>정장 보정. 제안값 (TBD-005, 확인 필요).</summary>
        public const int SuitBonus = 1;

        /// <summary>
        /// 그 취준 보기 한 번이 더하는 합격률(%p)이에요. 합격률과 관계없는 보기는 0이에요 (게시판 73).
        /// 인턴은 경력 보정 상한(CareerMax)까지만 올라요: 경력 5년부터는 0이에요.
        /// </summary>
        public static int ChoiceBonus(string choiceId, int careerYears)
        {
            switch (choiceId)
            {
                case JobPrepRules.InterviewStudyId: return InterviewStudyBonus;
                case JobPrepRules.SuitId: return SuitBonus;
                case JobPrepRules.InternId:
                    return CareerBonus(careerYears, true) - CareerBonus(careerYears, false);
                default: return 0;
            }
        }

        /// <summary>회사원 연습 한 단계당 보정. 제안값 (TBD-005, 확인 필요).</summary>
        public const int OfficePracticeBonus = 1;

        /// <summary>개발자 연습 한 단계당 코딩 테스트 점수. 제안값 (TBD-005, 확인 필요).</summary>
        public const int PracticeCodingScore = 5;

        public const int KnowledgeRight = 4;
        public const int KnowledgeWrong = -3;
        public const int StyleMatch = 3;
        public const int StyleMiss = -2;
        public const int MinRate = 1;
        public const int MaxRate = 95;
        public const int CodingQuestions = 10;
        public const int CodingPointsEach = 10;

        /// <summary>시험 한 번에 쓸 수 있는 보기 지우기의 가장 큰 수 (게시판 9).</summary>
        public const int MaxHelps = 3;

        /// <summary>보기 지우기 한 번마다 필요한 진로 능력치: 30·60·90에 1·2·3번. 초안 (게시판 9).</summary>
        public const int AbilityPerHelp = 30;

        /// <summary>고졸이 S·A에 지원하려면 필요한 경력 (설계 6-1, 결정 156).</summary>
        public const int HighSchoolTransferYears = 3;

        /// <summary>한 시즌에 지원할 수 있는 회사 수. 제안값 (TBD-003, 확인 필요).</summary>
        public const int MaxApplicationsPerSeason = 6;

        /// <summary>2027 최저임금 시급(원), 인생전체 2-4.</summary>
        public const int MinWageHourly = 10700;

        /// <summary>월 근로시간. 확인 필요: 공식 원문 (인생전체 9장 #9).</summary>
        public const int MonthlyHours = 209;

        private const string Grades = "SABCDE";
        private const double AdjustFactor = 0.2;
        private const int AdjustCenter = 50;
        private const int NoUniversity = -10;

        private static readonly int[] s_baseRate = { 5, 15, 30, 50, 70, 85 };
        private static readonly int[] s_universityBonus = { 15, 10, 5, 0, -5, -10 };
        private static readonly int[] s_options = { 5, 4, 4, 3, 3, 2 };
        private static readonly int[] s_questions = { 5, 5, 4, 4, 3, 3 };
        private static readonly double[] s_multiplier = { 2.0, 1.7, 1.4, 1.2, 1.05, 1.0 };
        private static readonly double[] s_payBonus = { 0.20, 0.15, 0.12, 0.10, 0.07, 0.05 };

        private static readonly string[][] s_knowledge =
        {
            new[] { "hard", "hard", "hard", "hard" },
            new[] { "hard", "hard", "normal", "normal" },
            new[] { "normal", "normal", "normal" },
            new[] { "normal", "normal", "easy" },
            new[] { "easy", "easy" },
            new[] { "easy", "easy" },
        };

        /// <summary>회사 등급의 기본 합격률(%).</summary>
        public static int BaseRate(string grade) => s_baseRate[IndexOf(grade)];

        /// <summary>대학 등급 보정. 대학에 안 갔으면(null) −10이에요.</summary>
        public static int UniversityBonus(string universityGrade) =>
            universityGrade == null ? NoUniversity : s_universityBonus[IndexOf(universityGrade)];

        /// <summary>능력치(코딩 점수)를 합격률 보정으로 바꿔요. 50이 0, 5당 1이고 짝수 반올림이에요.</summary>
        public static int Adjust(int value) => (int)Math.Round((value - AdjustCenter) * AdjustFactor);

        /// <summary>합격률을 1~95로 잘라요.</summary>
        public static int Clamp(int rate) => Math.Max(MinRate, Math.Min(MaxRate, rate));

        /// <summary>코딩 테스트 점수에 연습 효과를 더해요. 100을 넘지 않아요.</summary>
        public static int CodingScore(int rawScore, int practiceLevel) =>
            Math.Min(100, rawScore + PracticeCodingScore * practiceLevel);

        /// <summary>표시 합격률 (회사 고르기 화면). 코딩 테스트 점수가 없으면 개발자도 0을 더해요.</summary>
        public static int ShownRate(HireProfile p, string companyGrade, int? codingScore)
        {
            var rate = 0;
            foreach (int part in RateParts(p, companyGrade, codingScore))
            {
                rate += part;
            }

            return Clamp(rate);
        }

        /// <summary>
        /// 표시 합격률의 항목별 값이에요 (게시판 12). 순서: 기본, 대학, 취업학교, 능력, 경력, 자격증, 코딩, 전공,
        /// 면접 스터디, 정장, 회사원 연습 (뒤의 셋은 이 구현에서 새로 더한 제안값), 학점.
        /// </summary>
        public static int[] RateParts(HireProfile p, string companyGrade, int? codingScore)
        {
            CareerInfo career = CareerTable.Of(p.Career);
            bool fixedRate = career.FixedRate > 0; // 공채는 기본 합격률이 같고 대학을 안 봐요 (결정 654)
            bool scored = career.CodingTest && career.PassLine == 0 && codingScore.HasValue;
            return new[]
            {
                fixedRate ? career.FixedRate : BaseRate(companyGrade),
                fixedRate ? 0 : UniversityBonus(p.UniversityGrade),
                p.VocationalPreferred ? VocationalPreferred : 0, Adjust(p.Ability),
                CareerBonus(p.CareerYears, p.Intern, p.PartTimeYear),
                Math.Min(p.Certificates * CertificateEach, CertificateMax),
                scored ? Adjust(codingScore.Value) : 0,
                p.MajorMatch ? MajorMatchBonus : 0, p.InterviewStudy ? InterviewStudyBonus : 0,
                p.Suit ? SuitBonus : 0, p.PracticeLevel * career.PracticeRate, p.GradeA ? GradeABonus : 0,
            };
        }

        /// <summary>지식 문제가 합격률을 바꾸는 값(%p)이에요: 맞으면 +4, 틀리면 −3 (결정 253).</summary>
        public static int KnowledgeAdjust(AnswerTally tally) =>
            tally.KnownRight * KnowledgeRight + tally.KnownWrong * KnowledgeWrong;

        /// <summary>최종 합격률 = 표시 합격률 + 지식 문제 + 성향 문제.</summary>
        public static int FinalRate(int shownRate, AnswerTally tally)
        {
            int rate = shownRate + KnowledgeAdjust(tally);
            return Clamp(rate + tally.StyleMatch * StyleMatch + tally.StyleMiss * StyleMiss);
        }

        /// <summary>코딩 테스트·면접 보기 수 (결정 263).</summary>
        public static int OptionCount(string grade) => s_options[IndexOf(grade)];

        /// <summary>
        /// 시험 한 번에 쓸 수 있는 보기 지우기 수예요. 게임에서 키운 진로 능력치로만 정해요 (결정 581, 게시판 9).
        /// </summary>
        public static int HelpCount(int ability) => Math.Max(0, Math.Min(MaxHelps, ability / AbilityPerHelp));

        /// <summary>면접 문항 수 (결정 251·652). 성향 문제 1개를 포함하고, 그 자리는 내 기록 질문(게시판 10)이 맡아요.</summary>
        public static int InterviewQuestions(string grade) => s_questions[IndexOf(grade)];

        /// <summary>면접 지식 문제의 난이도 목록. 길이는 면접 문항 수 − 1이에요 (면접 설계 2장).</summary>
        public static IReadOnlyList<string> KnowledgeDifficulties(string grade) => s_knowledge[IndexOf(grade)];

        /// <summary>
        /// 대학 학과 면접의 난이도 목록이에요 (면접 설계 2장). 등급은 지원한 대학의 등급이고, 전공 문제만 나와서 성향 문제 자리도
        /// 전공 문제예요. 그 자리의 난이도는 S 어려움, A·B 보통, C~E 쉬움이에요.
        /// </summary>
        public static IReadOnlyList<string> MajorDifficulties(string grade)
        {
            int index = IndexOf(grade);
            string last = index == 0 ? "hard" : index < 3 ? "normal" : "easy";
            return new List<string>(s_knowledge[index]) { last };
        }

        /// <summary>회사 특화 문제 난이도 (면접 설계 2장).</summary>
        public static string CompanyDifficulty(string grade)
        {
            int index = IndexOf(grade);
            return index < 2 ? "hard" : index < 4 ? "normal" : "easy";
        }

        /// <summary>코딩 테스트 난이도. 회사 난이도와 같아요 (구현 계획 R11, 확인 필요).</summary>
        public static string CodingDifficulty(string grade) => CompanyDifficulty(grade);

        /// <summary>고졸은 경력이 3년 미만이면 S·A에 지원할 수 없어요 (설계 6-1, 결정 156).</summary>
        public static bool LockedForFirstJob(Education education, string grade, int careerYears)
        {
            return education == Education.HighSchool && IndexOf(grade) < 2 && careerYears < HighSchoolTransferYears;
        }

        /// <summary>회사 등급의 월급 배율.</summary>
        public static double CompanyMultiplier(string grade) => s_multiplier[IndexOf(grade)];

        /// <summary>대학 등급별 월급 가산 (결정 255). 전문대·고졸은 0이에요.</summary>
        public static double UniversityPayBonus(Education education, string universityGrade)
        {
            return education == Education.University ? s_payBonus[IndexOf(universityGrade)] : 0;
        }

        /// <summary>신입 월급(원). life_calc.py와 같은 곱셈 순서예요.</summary>
        public static int StartingPay(string companyGrade, Education education, string universityGrade)
        {
            double bonus = UniversityPayBonus(education, universityGrade);
            double pay = (double)MinWageHourly * MonthlyHours * CompanyMultiplier(companyGrade) * (1 + bonus);
            return (int)Math.Round(pay);
        }

        /// <summary>그 직업의 첫 월급이에요. 공무원은 회사·대학 등급과 상관없이 같아요 (결정 654).</summary>
        public static int StartingPay(Career career, string companyGrade, Education education, string universityGrade)
        {
            double start = CareerTable.Of(career).PayStart;
            return start > 0 ? (int)Math.Round(MinWageHourly * MonthlyHours * start)
                : StartingPay(companyGrade, education, universityGrade);
        }

        /// <summary>첫 승진(1→2단계)까지 걸리는 해 (결정 123).</summary>
        public static int FirstPromotionYears(Education education)
        {
            return education == Education.University ? 4 : education == Education.JuniorCollege ? 5 : 6;
        }

        // 경력 보정: 경력 연수 × 2 + 인턴 2, 최대 10 (구현 계획 R17).
        // shortcut: ChoiceBonus의 인턴 표시는 알바 휴학 경력을 안 봐서 상한(10) 근처에서만 2 크게 보여요.
        private static int CareerBonus(int years, bool intern, bool partTime = false) =>
            Math.Min(years * CareerPerYear + (intern ? InternCareer : 0) + (partTime ? PartTimeYearCareer : 0),
                CareerMax);

        /// <summary>
        /// 이직 제안이 오는 회사 등급이에요 (게시판 49): 지금보다 한 등급 위예요. 맨 위(S)이거나 고졸이라 아직 지원할 수 없으면
        /// 한 등급 아래예요. 뽑지 않고 정해서 제안 카드와 면접이 같아요.
        /// </summary>
        public static string OfferedGrade(string currentGrade, Education education, int careerYears)
        {
            int at = IndexOf(currentGrade);
            bool up = at > 0 && !LockedForFirstJob(education, Grades[at - 1].ToString(), careerYears);
            return Grades[up ? at - 1 : at + 1].ToString();
        }

        private static int IndexOf(string grade)
        {
            int index = grade != null && grade.Length == 1 ? Grades.IndexOf(grade[0]) : -1;
            if (index < 0)
            {
                throw new ArgumentException("등급은 S, A, B, C, D, E 중 하나예요: " + grade, nameof(grade));
            }

            return index;
        }
    }
}
