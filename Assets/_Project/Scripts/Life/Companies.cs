using System;
using System.Collections.Generic;

namespace NthLife.Life
{
    /// <summary>회사 한 곳이에요 (콘텐츠 목록 2-1). 이름은 모두 가상이에요 (결정 198·200).</summary>
    public sealed class Company
    {
        public string Grade;
        public string Name;

        /// <summary>회사 종류 (제안).</summary>
        public string Kind;

        /// <summary>회사 소개 힌트 문구 (제안). 화면에는 성향 이름 대신 이 문구만 보여 줘요 (결정 134).</summary>
        public string Hint;

        /// <summary>좋아하는 성향: cooperation, challenge, stability.</summary>
        public string Style;
    }

    /// <summary>회사 6곳 목록이에요 (S~E 순서).</summary>
    public static class Companies
    {
        private static readonly Company[] s_all =
        {
            Make("S", "큰별그룹", "대기업", "우리는 함께 일하는 법을 가장 중요하게 여겨요.", "cooperation"),
            Make("A", "반짝랩스", "성장한 스타트업", "어제보다 빠르게. 실패해도 다시 해 봐요.", "challenge"),
            Make("B", "든든공단", "공기업", "정해진 절차로, 오래 믿을 수 있는 일을 해요.", "stability"),
            Make("C", "다솜테크", "중견기업", "팀이 같이 크는 회사예요.", "cooperation"),
            Make("D", "꿈틀소프트", "작은 스타트업", "작지만 새로운 걸 먼저 해 봐요.", "challenge"),
            Make("E", "골목상사", "작은 회사", "급하지 않게, 꾸준히 일해요.", "stability"),
        };

        /// <summary>회사 6곳. 등급 순서(S~E)예요.</summary>
        public static IReadOnlyList<Company> All => s_all;

        /// <summary>그 진로가 지원한 곳이에요. 공무원은 등급과 상관없이 한 곳이에요 (게시판 13).</summary>
        public static Company For(Career career, string grade) => CareerTable.Of(career).Employer ?? Of(grade);

        /// <summary>등급으로 회사를 찾아요. 모르는 등급은 예외예요.</summary>
        public static Company Of(string grade)
        {
            foreach (Company company in s_all)
            {
                if (company.Grade == grade)
                {
                    return company;
                }
            }

            throw new ArgumentException("없는 회사 등급이에요: " + grade, nameof(grade));
        }

        private static Company Make(string grade, string name, string kind, string hint, string style)
        {
            return new Company { Grade = grade, Name = name, Kind = kind, Hint = hint, Style = style };
        }
    }
}
