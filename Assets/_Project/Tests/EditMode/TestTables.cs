using NthLife.DataModels;

namespace NthLife.Tests
{
    /// <summary>
    /// 규칙 테스트용 작은 선택지 표예요. 고교·대학 단계에 계열별로 한 개씩 있어요.
    /// </summary>
    public static class TestTables
    {
        /// <summary>
        /// 모든 보기가 같은 비용과 효과를 가진 표를 만들어요.
        /// </summary>
        public static ChoiceTable Uniform(int cost, GaugeValues effects)
        {
            var table = new ChoiceTable { choices = new ChoiceData[6] };
            string[] stages = { "high", "university" };
            string[] categories = { "study", "play", "arts" };
            string[] tendencies = { "diligent", "free", "" };
            int index = 0;
            foreach (string stage in stages)
            {
                for (var i = 0; i < categories.Length; i++)
                {
                    table.choices[index++] = new ChoiceData
                    {
                        id = $"test_{stage}_{categories[i]}", category = categories[i], stage = stage,
                        title = categories[i], tendency = tendencies[i], effects = effects,
                        cost = new CostData { money = cost },
                    };
                }
            }

            return table;
        }
    }
}
