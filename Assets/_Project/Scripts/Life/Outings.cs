using System.Collections.Generic;
using NthLife.DataModels;

namespace NthLife.Life
{
    /// <summary>
    /// 놀러가기에서 하는 일 8개 (놀이공원·영화관·오락실·카페, 초등·중등) 초안이에요 (결정 311).
    /// 돈과 효과는 오너 확인 전 초안이라 choices.json 대신 여기에 두고, 확정되면 데이터 파일로 옮겨요.
    /// 계열 "outing"은 보기 3개 뽑기(공부·놀기·예체능)에 나오지 않아 장소 칸에서만 뽑혀요.
    /// 초등학생은 효과는 같게 두고 돈만 절반이에요.
    /// </summary>
    public static class Outings
    {
        private static readonly string[] s_venues = { "amusement", "cinema", "arcade", "cafe" };
        private static readonly string[] s_titles = { "놀이공원", "영화관", "오락실", "카페" };
        private static readonly int[] s_costs = { 50000, 20000, 15000, 10000 };
        private static readonly int[] s_mental = { 24, 18, 16, 14 };

        /// <summary>단계(초등·중등)별 놀러가기 선택지 4개씩.</summary>
        public static List<ChoiceData> Drafts()
        {
            var list = new List<ChoiceData>();
            AddStage(list, "elementary", "elem", 8, 13, 2);
            AddStage(list, "middle", "mid", 14, 16, 1);
            return list;
        }

        private static void AddStage(List<ChoiceData> list, string stage, string tag, int minAge, int maxAge, int cut)
        {
            for (int i = 0; i < s_venues.Length; i++)
            {
                var data = new ChoiceData
                {
                    id = $"choice_{tag}_outing_{s_venues[i]}",
                    category = "outing",
                    stage = stage,
                    slot = "any",
                    title = s_titles[i],
                    tendency = "free",
                    weight = 1,
                };
                data.cost.money = s_costs[i] / cut;
                data.effects.mental = s_mental[i];
                data.conditions.min_age = minAge;
                data.conditions.max_age = maxAge;
                list.Add(data);
            }
        }
    }
}
