using System;
using System.Collections.Generic;
using NthLife.Gauges;

namespace NthLife.Life
{
    /// <summary>
    /// 직업 하나의 값이에요 (게시판 13). "개발자가 아니면 회사원"으로 보던 값을 직업마다 한 줄로 모아요. 새 직업은 <see cref="Career"/>
    /// 맨 끝에 값을 더하고 표에 한 줄을 더해요. 모든 수치는 초안이에요.
    /// </summary>
    public sealed class CareerInfo
    {
        /// <summary>진로 값이에요.</summary>
        public Career Career;

        /// <summary>화면 이름이에요.</summary>
        public string Name;

        /// <summary>문제 은행과 성향 문항이 쓰는 영어 이름이에요.</summary>
        public string Key;

        /// <summary>전문대·대졸의 진로 능력치예요. 고졸은 모두 기술이에요 (결정 110).</summary>
        public GaugeType Ability;

        /// <summary>전공 일치로 치는 4년제 전공 id예요 (결정 111).</summary>
        public string Major;

        /// <summary>취업 준비의 연습 보기 이름 둘이에요.</summary>
        public string[] Practice;

        /// <summary>면접 앞에 필기 시험(코딩 테스트)을 보는지예요.</summary>
        public bool CodingTest;

        /// <summary>연습 한 단계가 합격률에 더하는 %p예요.</summary>
        public int PracticeRate;

        /// <summary>입사 기록의 첫 직급이에요 (인생전체 3-1).</summary>
        public string FirstRank = "사원";

        /// <summary>직급 이름과 월급 배율이에요 (인생 초안 3-1).</summary>
        public string[] Ranks;

        public double[] Pay;

        /// <summary>관리 트랙의 직급 이름과 배율이에요. 트랙이 없는 직업은 null이에요 (결정 23·31·125).</summary>
        public string[] ManagementRanks;

        public double[] ManagementPay;

        /// <summary>한 해의 서버 장애 횟수예요.</summary>
        public int Outages;

        /// <summary>직장에서 입는 옷 계열이에요 (outfits.json의 worker:*).</summary>
        public string Outfit;

        /// <summary>이 직업의 배우자예요.</summary>
        public SpouseJob Spouse;

        /// <summary>4년제 대학을 졸업해야 고를 수 있는지예요 (결정 653).</summary>
        public bool FourYearOnly;

        /// <summary>못 고를 때 보여 주는 여는 조건이에요.</summary>
        public string Condition = string.Empty;

        /// <summary>회사 이름 뒤에 붙는 일터 이름이에요 (" 연구소").</summary>
        public string Workplace = string.Empty;

        /// <summary>낮에 보이는 사무실 장면이에요. 맨 위 직급은 모두 대표실이에요 (결정 598).</summary>
        public string Scene = "company";

        /// <summary>트랙 없는 직업의 맨 위 직급 엔딩이에요. 없으면 null이에요 (결정 656).</summary>
        public EndingKind? Peak;

        // 아래는 공무원처럼 규칙이 다른 직업만 바꿔요. 기본값은 지금까지의 규칙 그대로예요 (게시판 13, 결정 654).

        /// <summary>필기 합격선이에요. 0이면 필기 점수가 합격률에 더해지고, 아니면 합격선을 넘어야 면접을 봐요.</summary>
        public int PassLine;

        /// <summary>면접 기본 합격률(%)이에요. 0이면 회사 등급을 따르고, 있으면 대학 보정이 없어요.</summary>
        public int FixedRate;

        /// <summary>첫 월급의 최저임금 월 환산 배율이에요. 0이면 회사·대학 등급을 따라요.</summary>
        public double PayStart;

        /// <summary>근속 한 해마다 첫 직급 월급에 더해지는 비율이에요 (단리).</summary>
        public double YearlyRaise;

        /// <summary>직급마다 승진에 필요한 햇수예요. null이면 <see cref="WorkRules.MinYears(int, int)"/>예요.</summary>
        public int[] StayYears;

        /// <summary>강제 야근을 받았을 때 멘탈 변화예요.</summary>
        public int OvertimeMental = WorkRules.ForcedAcceptMental;

        /// <summary>회사 고르기 대신 지원하는 곳이에요. 있으면 이직이 없어요.</summary>
        public Company Employer;

        /// <summary>맨 위 직급의 방 이름과, 맨 위 직급이 된 사람의 상사예요.</summary>
        public string TopRoom = "대표실";

        public string TopBoss = "대표";
    }

    /// <summary>직업 표예요. 줄 순서는 <see cref="Career"/> 값 순서예요.</summary>
    public static class CareerTable
    {
        private static readonly CareerInfo[] s_all =
        {
            new CareerInfo
            {
                Career = Career.Developer, Name = "개발자", Key = "developer", Ability = GaugeType.Coding,
                Major = "major_engineering", Practice = new[] { "코딩 테스트 연습", "포트폴리오 만들기" },
                CodingTest = true, Outages = WorkRules.OutagePerYear, Outfit = "developer",
                Spouse = SpouseJob.Developer,
                Ranks = new[] { "신입", "주니어", "시니어", "테크리드", "CTO" }, Pay = new[] { 1.0, 1.25, 1.5, 1.9, 3.0 },
                ManagementRanks = new[] { "신입", "주니어", "시니어", "팀장", "본부장", "대표" },
                ManagementPay = new[] { 1.0, 1.25, 1.5, 1.9, 2.4, 3.0 },
            },
            new CareerInfo
            {
                Career = Career.Office, Name = "회사원", Key = "office", Ability = GaugeType.Language,
                Major = "major_humanities", Practice = new[] { "업무 상식 공부", "문서·발표 연습" },
                PracticeRate = HiringRules.OfficePracticeBonus, Outfit = "office", Spouse = SpouseJob.Office,
                Ranks = new[] { "사원", "대리", "과장", "부장", "이사" }, Pay = new[] { 1.0, 1.25, 1.5, 1.9, 2.4 },
            },
            new CareerInfo // 초안, 결정 653 (인생전체 수치 초안 8-1장 B안). 첫 월급은 회사원과 같은 식이에요.
            {
                Career = Career.Researcher, Name = "연구원", Key = "researcher", Ability = GaugeType.MathScience,
                Major = "major_natural_science", Practice = new[] { "논문 읽기", "실험 보고서 쓰기" },
                PracticeRate = HiringRules.OfficePracticeBonus, Outfit = "researcher", Spouse = SpouseJob.Researcher,
                FourYearOnly = true, Condition = "4년제 대학을 졸업하면 열려요", Workplace = " 연구소",
                Scene = "lab", Peak = EndingKind.LabDirector, FirstRank = "연구원",
                Ranks = new[] { "연구원", "선임", "책임", "수석", "연구소장" }, Pay = new[] { 1.0, 1.3, 1.6, 2.0, 2.6 },
                TopRoom = "소장실",
            },
            new CareerInfo // 초안, 결정 654 (인생전체 수치 초안 8-1장 B안·가안)
            {
                Career = Career.Civil, Name = "공무원", Key = "civil", Ability = GaugeType.Language,
                Major = "major_humanities", Practice = new[] { "행정 지식 공부", "공채 모의고사" },
                CodingTest = true, PassLine = 70, FixedRate = 60, PayStart = 1.05, YearlyRaise = 0.015,
                StayYears = new[] { 5, 5, 6, 8 }, OvertimeMental = -4,
                Outfit = "office", Spouse = SpouseJob.Civil, Scene = "gov_office", Peak = EndingKind.Bureau,
                FirstRank = "9급", TopRoom = "국장실", TopBoss = "장관",
                Employer = new Company
                {
                    Grade = "C", Name = "정부청사", Kind = "공개채용", Style = "stability",
                    Hint = "필기 70점 이상이면 면접을 봐요.",
                },
                Ranks = new[] { "9급", "7급", "6급", "5급", "국장" }, Pay = new[] { 1.0, 1.2, 1.4, 1.7, 2.1 },
            },
            new CareerInfo // 초안, 결정 655. 월급·승진이 없어요. 직급 이름은 가게 단계이고 장사는 ShopSession이 해요.
            {
                Career = Career.Shop, Name = "자영업", Key = "shop", Ability = GaugeType.Technical,
                Major = string.Empty, Practice = new[] { "장사 공부", "가게 자리 보기" }, Outfit = "office",
                Spouse = SpouseJob.Office, Scene = "shop", Peak = EndingKind.LocalBrand, FirstRank = "작은 가게",
                Ranks = new[] { "작은 가게", "단골집", "2호점", "브랜드" }, Pay = new[] { 1.0, 1.0, 1.0, 1.0 },
            },
        };

        /// <summary>표의 모든 줄이에요 (<see cref="Career"/> 값 순서).</summary>
        public static IReadOnlyList<CareerInfo> All => s_all;

        /// <summary>그 직업의 배우자가 +5를 주는 능력치예요 (구현계획_가족 Task 3).</summary>
        public static GaugeType SpouseAbility(SpouseJob job) => Array.Find(s_all, c => c.Spouse == job).Ability;

        /// <summary>진로의 표 줄이에요. 모르는 값은 예외예요.</summary>
        public static CareerInfo Of(Career career)
        {
            int index = (int)career;
            if (index < 0 || index >= s_all.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(career), career, "표에 없는 진로예요.");
            }

            return s_all[index];
        }
    }
}
