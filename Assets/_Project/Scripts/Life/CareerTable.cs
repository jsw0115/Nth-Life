using System;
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
        };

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
