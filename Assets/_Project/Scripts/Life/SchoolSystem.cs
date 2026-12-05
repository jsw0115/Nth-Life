using System;
using System.Collections.Generic;
using NthLife.DataModels;
using NthLife.Gauges;

namespace NthLife.Life
{
    /// <summary>
    /// 시작 때 고를 수 있는 학교를 알려 줘요 (결정 11, 12, 314). 회사 우대 판정은 졸업 때라 3단계예요 (결정 90).
    /// </summary>
    public sealed class SchoolSystem
    {
        private readonly SchoolTable _table;

        /// <summary>
        /// 학교 데이터를 받아 만들어요.
        /// </summary>
        public SchoolSystem(SchoolTable table)
        {
            _table = table;
        }

        /// <summary>
        /// 고를 수 있는 학교 전부예요. 입학 조건은 없어요 (결정 314).
        /// </summary>
        public IReadOnlyList<SchoolData> All => _table.schools;

        /// <summary>
        /// id로 학교를 찾아요. 없으면 null이에요.
        /// </summary>
        public SchoolData Find(string id)
        {
            return Array.Find(_table.schools, school => school.id == id);
        }

        /// <summary>
        /// 회사 우대 조건이 있는 학교인지 알려 줘요 (결과 화면 안내용).
        /// </summary>
        public static bool HasPreferredCondition(SchoolData school)
        {
            foreach (GaugeType type in GaugeTypes.Abilities)
            {
                if (school.preferred_requires.Get(type) > 0)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
