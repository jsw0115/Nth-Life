using System;

namespace NthLife.DataModels
{
    /// <summary>
    /// 대학 시트 한 행이에요 (수능·대학 입학 설계 4-4). 이름은 모두 가상이에요.
    /// </summary>
    [Serializable]
    public sealed class UniversityData
    {
        /// <summary>고유 이름.</summary>
        public string id;
        /// <summary>화면 이름.</summary>
        public string name;
        /// <summary>대학 등급 "S"~"E". 전문대도 가장 가까운 등급을 적지만 junior로 따로 다뤄요.</summary>
        public string grade;
        /// <summary>2년제 전문대인지 (결정 124).</summary>
        public bool junior;
    }

    /// <summary>
    /// 전공 한 행이에요. track은 대입 가산이 같은 계열인지 가르는 값이에요 (결정 316).
    /// </summary>
    [Serializable]
    public sealed class MajorData
    {
        /// <summary>고유 이름.</summary>
        public string id;
        /// <summary>화면 이름.</summary>
        public string name;
        /// <summary>계열 "science", "humanities", "arts".</summary>
        public string track;
    }

    /// <summary>
    /// universities.json 최상위예요.
    /// </summary>
    [Serializable]
    public sealed class UniversityTable
    {
        /// <summary>대학 목록 (S~E급 6곳과 전문대 1곳).</summary>
        public UniversityData[] universities = new UniversityData[0];
        /// <summary>전공 목록 (결정 91).</summary>
        public MajorData[] majors = new MajorData[0];
    }
}
