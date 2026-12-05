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
        /// <summary>입학금(원). 시작 돈에서 한 번 내요 (결정 316). 0이면 무료.</summary>
        public int tuition;
        /// <summary>해마다 쌓이는 능력치 상승률 (결정 316).</summary>
        public GrowthData growth = new GrowthData();
        /// <summary>대학 합격률 가산. 대학 시스템이 생기면 쓰고, 지금은 글자로만 보여요.</summary>
        public CollegeBonusData college_bonus = new CollegeBonusData();
        /// <summary>결과 화면 문구.</summary>
        public string bonus_text;
    }

    /// <summary>
    /// 학교의 능력치 상승률이에요. 고1은 rate, 고2는 2×rate, 고3은 3×rate만큼 얻는 양이 늘어요.
    /// </summary>
    [Serializable]
    public sealed class GrowthData
    {
        /// <summary>한 해마다 쌓이는 비율 (0.02 = 2%).</summary>
        public double rate;
        /// <summary>상승률이 붙는 능력치 이름들.</summary>
        public string[] abilities = new string[0];
    }

    /// <summary>
    /// 대학 합격률 가산이에요.
    /// </summary>
    [Serializable]
    public sealed class CollegeBonusData
    {
        /// <summary>계열: science, humanities, arts. 없으면 빈 글자.</summary>
        public string track;
        /// <summary>합격률 가산(%p).</summary>
        public int percent;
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
