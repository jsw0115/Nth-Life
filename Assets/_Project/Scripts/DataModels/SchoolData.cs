using System;

namespace NthLife.DataModels
{
    /// <summary>
    /// 학교 시트(schools) 한 행이에요 (프로토타입 명세 10-2).
    /// </summary>
    [Serializable]
    public sealed class SchoolData
    {
        /// <summary>고유 이름.</summary>
        public string id;
        /// <summary>화면 이름.</summary>
        public string name;
        /// <summary>입학 조건. 0인 게이지는 조건이 없어요.</summary>
        public GaugeValues requires = new GaugeValues();
        /// <summary>회사 우대 조건 (취업학교, 판정은 졸업 때).</summary>
        public GaugeValues preferred_requires = new GaugeValues();
        /// <summary>시작 보너스 (결정 314). 고른 학교의 특기 능력치에 더해요. 없으면 0.</summary>
        public GaugeValues start_bonus = new GaugeValues();
        /// <summary>결과 화면 문구.</summary>
        public string bonus_text;
    }

    /// <summary>
    /// schools.json 최상위예요.
    /// </summary>
    [Serializable]
    public sealed class SchoolTable
    {
        /// <summary>학교 목록.</summary>
        public SchoolData[] schools = new SchoolData[0];
    }
}
