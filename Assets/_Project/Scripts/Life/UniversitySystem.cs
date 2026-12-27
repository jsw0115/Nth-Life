using System;
using System.Collections.Generic;
using System.Linq;
using NthLife.Core;
using NthLife.DataModels;

namespace NthLife.Life
{
    /// <summary>
    /// 대학 지원 범위와 합격률을 계산해요 (결정 254·268, 결정 316). 화면과 무관한 순수 계산이에요.
    /// </summary>
    public sealed class UniversitySystem
    {
        /// <summary>같은 등급 합격률 (%).</summary>
        public const int SameGradeOdds = 60;
        /// <summary>아래 등급(내 등급보다 낮은 대학) 합격률 (%).</summary>
        public const int LowerGradeOdds = 85;
        /// <summary>한 등급 위 대학 합격률 (%).</summary>
        public const int UpperGradeOdds = 25;
        /// <summary>전문대 합격률 (%).</summary>
        public const int JuniorOdds = 85;
        /// <summary>합격률의 아래·위 한계 (%, 결정 253).</summary>
        public const int MinOdds = 1;
        /// <summary>합격률의 위 한계 (%).</summary>
        public const int MaxOdds = 95;

        private readonly UniversityTable _table;

        /// <summary>
        /// 대학 데이터를 받아 만들어요.
        /// </summary>
        public UniversitySystem(UniversityTable table)
        {
            _table = table;
        }

        /// <summary>2년제 전문대 (모두에게 열려 있어요).</summary>
        public UniversityData JuniorCollege => _table.universities.First(u => u.junior);

        /// <summary>
        /// 내 수능 등급으로 지원할 수 있는 4년제 대학을 돌려줘요. 내 등급 이하와 한 등급 위예요 (결정 254).
        /// </summary>
        public IReadOnlyList<UniversityData> Applicable(string myGrade)
        {
            int mine = Rank(myGrade);
            return _table.universities.Where(u => !u.junior && Rank(u.grade) >= mine - 1).ToList();
        }

        /// <summary>
        /// 합격률(%)을 돌려줘요. 기본 합격률에 대입 가산과 답 보정을 더하고 1~95로 잘라요 (결정 253·254·316).
        /// 한 등급보다 더 높은 대학은 지원할 수 없어서 예외를 던져요.
        /// </summary>
        public static int Odds(string myGrade, UniversityData target, int bonusPercent, int answerAdjust)
        {
            int odds = BaseOdds(myGrade, target) + bonusPercent + answerAdjust;
            return Math.Max(MinOdds, Math.Min(MaxOdds, odds));
        }

        /// <summary>가산과 답 보정을 더하기 전의 기본 합격률(%)이에요 (결정 254·268).</summary>
        public static int BaseOdds(string myGrade, UniversityData target) =>
            target.junior ? JuniorOdds : BaseOdds(Rank(myGrade), Rank(target.grade));

        /// <summary>
        /// 학교의 대입 가산을 돌려줘요. 학교의 계열이 지원 전공의 계열과 같을 때만 더해요 (결정 316).
        /// 학교가 null(자퇴)이면 0이에요 (결정 717).
        /// </summary>
        public static int Bonus(SchoolData school, MajorData major)
        {
            bool same = school != null && !string.IsNullOrEmpty(school.college_bonus.track)
                && school.college_bonus.track == major.track;
            return same ? school.college_bonus.percent : 0;
        }

        /// <summary>
        /// 합격 여부를 무작위로 정해요. 학과 면접이 끝나면 답 보정까지 더한 합격률로 불러요 (설계 4-4).
        /// </summary>
        public static bool Admit(int odds, IRandom random)
        {
            return random.NextDouble() * 100 < odds;
        }

        private static int BaseOdds(int mine, int target)
        {
            if (target > mine)
            {
                return LowerGradeOdds;
            }

            if (target == mine)
            {
                return SameGradeOdds;
            }

            if (target == mine - 1)
            {
                return UpperGradeOdds;
            }

            throw new ArgumentException("두 등급 이상 높은 대학에는 지원할 수 없어요.");
        }

        private static int Rank(string grade)
        {
            int rank = Array.IndexOf(SuneungRules.Grades, grade);
            if (rank < 0)
            {
                throw new ArgumentException("알 수 없는 등급이에요: " + grade);
            }

            return rank;
        }
    }
}
