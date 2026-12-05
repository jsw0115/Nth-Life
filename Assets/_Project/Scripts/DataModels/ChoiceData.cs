using System;

namespace NthLife.DataModels
{
    /// <summary>
    /// 선택지 시트(choices) 한 행이에요 (프로토타입 명세 10-1).
    /// </summary>
    [Serializable]
    public sealed class ChoiceData
    {
        /// <summary>고유 이름.</summary>
        public string id;
        /// <summary>계열: study, play, arts.</summary>
        public string category;
        /// <summary>학교 단계: high (결정 314).</summary>
        public string stage;
        /// <summary>나오는 슬롯.</summary>
        public string slot;
        /// <summary>화면 이름.</summary>
        public string title;
        /// <summary>드는 돈.</summary>
        public CostData cost = new CostData();
        /// <summary>벌어 오는 돈(원). 알바 같은 선택지만 있고 없으면 0.</summary>
        public int earn_money;
        /// <summary>게이지 변화.</summary>
        public GaugeValues effects = new GaugeValues();
        /// <summary>성향 이동: diligent, free, 빈칸.</summary>
        public string tendency;
        /// <summary>보기로 나올 가중치.</summary>
        public double weight = 1;
        /// <summary>나오는 나이.</summary>
        public ConditionsData conditions = new ConditionsData();
    }

    /// <summary>
    /// 선택지 비용이에요.
    /// </summary>
    [Serializable]
    public sealed class CostData
    {
        /// <summary>돈(원).</summary>
        public int money;
    }

    /// <summary>
    /// 선택지가 나오는 나이 조건이에요.
    /// </summary>
    [Serializable]
    public sealed class ConditionsData
    {
        /// <summary>가장 어린 나이.</summary>
        public int min_age;
        /// <summary>가장 많은 나이.</summary>
        public int max_age;
    }

    /// <summary>
    /// choices.json 최상위예요. JsonUtility는 배열을 바로 받지 못해서 클래스로 감싸요.
    /// </summary>
    [Serializable]
    public sealed class ChoiceTable
    {
        /// <summary>선택지 목록.</summary>
        public ChoiceData[] choices = new ChoiceData[0];
    }
}
