using System;

namespace NthLife.DataModels
{
    /// <summary>
    /// prototype_rules.json이에요 (프로토타입 명세 10-4). 값은 프로토타입 수치 초안 2~7장과 같아요.
    /// </summary>
    [Serializable]
    public sealed class PrototypeRulesData
    {
        /// <summary>게이지 최솟값.</summary>
        public int gauge_min;
        /// <summary>게이지 최댓값.</summary>
        public int gauge_max;
        /// <summary>학년 수.</summary>
        public int years;
        /// <summary>초등 학년 수.</summary>
        public int elementary_years;
        /// <summary>1년 선택 수.</summary>
        public int slots_per_year;
        /// <summary>능력치 시작값.</summary>
        public int start_ability;
        /// <summary>생존 게이지 시작값.</summary>
        public int start_survival;
        /// <summary>시작 돈 (형편 단계별 목록이 없을 때만 써요).</summary>
        public int start_money;
        /// <summary>집안 형편 1~5단계의 시작 돈(원). 입학금을 여기서 내요 (결정 316).</summary>
        public int[] start_money_by_tier = new int[0];
        /// <summary>칸마다 자연 감소.</summary>
        public GaugeValues decay_per_slot = new GaugeValues();
        /// <summary>집안 형편 1~5단계의 칸마다 용돈.</summary>
        public int[] allowance_per_slot = new int[0];
        /// <summary>강제 휴식이 나오는 기준.</summary>
        public int warning_threshold;
        /// <summary>강제 휴식 효과.</summary>
        public GaugeValues forced_rest = new GaugeValues();
        /// <summary>입원 회복량.</summary>
        public GaugeValues hospital = new GaugeValues();
        /// <summary>돈이 모자랄 때의 보기 ("집에서 쉬기").</summary>
        public FallbackChoiceData fallback_choice = new FallbackChoiceData();
        /// <summary>성향이 움직이는 단계.</summary>
        public string tendency_stage;
        /// <summary>성향 효과 기준.</summary>
        public int tendency_threshold;
        /// <summary>모범생 배율이 붙는 능력치.</summary>
        public string[] diligent_abilities = new string[0];
        /// <summary>모범생 능력치 배율.</summary>
        public double diligent_ability_multiplier;
        /// <summary>모범생 멘탈 감소 배율.</summary>
        public double diligent_mental_loss_multiplier;
        /// <summary>자유로운 영혼 능력치 배율.</summary>
        public double free_ability_multiplier;
        /// <summary>자유로운 영혼 멘탈 회복 배율.</summary>
        public double free_mental_gain_multiplier;
        /// <summary>재능을 세는 계열.</summary>
        public string talent_category;
        /// <summary>재능 기준 횟수.</summary>
        public int talent_threshold;
        /// <summary>재능 배율이 붙는 능력치.</summary>
        public string[] talent_abilities = new string[0];
        /// <summary>재능 배율.</summary>
        public double talent_ability_multiplier;
        /// <summary>가장 높은 능력치를 고를 때의 순서.</summary>
        public string[] ability_order = new string[0];
        /// <summary>조기 종료가 되는 0 횟수.</summary>
        public int zero_limit;
    }

    /// <summary>
    /// 돈이 모자랄 때 고르는 보기예요.
    /// </summary>
    [Serializable]
    public sealed class FallbackChoiceData
    {
        /// <summary>화면 이름.</summary>
        public string title;
        /// <summary>계열.</summary>
        public string category;
        /// <summary>성향 이동.</summary>
        public string tendency;
        /// <summary>효과.</summary>
        public GaugeValues effects = new GaugeValues();
    }
}
