using System.Collections.Generic;
using NthLife.DataModels;
using NthLife.Gauges;

namespace NthLife.Life
{
    /// <summary>
    /// 고교 입시에서 갈 수 있는 학교를 알려 줘요 (결정 11, 12, 45). 회사 우대 판정은 졸업 때라 3단계예요 (결정 90).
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
        /// 조건을 모두 채운 학교 목록이에요. 일반고는 조건이 없어서 늘 들어가요.
        /// </summary>
        public List<SchoolData> Eligible(GaugeSet gauges)
        {
            var eligible = new List<SchoolData>();
            foreach (SchoolData school in _table.schools)
            {
                if (Meets(school.requires, gauges))
                {
                    eligible.Add(school);
                }
            }

            return eligible;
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

        /// <summary>
        /// 0이 아닌 조건을 모두 채웠는지 봐요.
        /// </summary>
        public static bool Meets(GaugeValues requires, GaugeSet gauges)
        {
            foreach (GaugeType type in GaugeTypes.Abilities)
            {
                int need = requires.Get(type);
                if (need > 0 && gauges.Get(type) < need)
                {
                    return false;
                }
            }

            return true;
        }
    }
}
