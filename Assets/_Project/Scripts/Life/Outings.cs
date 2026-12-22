using System.Collections.Generic;
using NthLife.DataModels;

namespace NthLife.Life
{
    /// <summary>
    /// 놀러가기에서 하는 일 4개 (놀이공원·영화관·오락실·카페) 초안이에요 (결정 311, 고교 3년만 남음 결정 314).
    /// 돈과 효과는 오너 확인 전 초안이라 choices.json 대신 여기에 두고, 확정되면 데이터 파일로 옮겨요.
    /// 계열 "outing"은 보기 3개 뽑기(공부·놀기·예체능)에 나오지 않아 장소 칸에서만 뽑혀요.
    /// </summary>
    public static class Outings
    {
        private static readonly string[] s_venues = { "amusement", "cinema", "arcade", "cafe" };
        private static readonly string[] s_titles = { "놀이공원", "영화관", "오락실", "카페" };
        private static readonly int[] s_costs = { 50000, 20000, 15000, 10000 };
        private static readonly int[] s_mental = { 24, 18, 16, 14 };

        /// <summary>직장 여행(연차)의 멘탈 효과. 4곳 모두 같아요 (직장 뼈대 설계 3-2, 제안값).</summary>
        private const int WorkMental = 15;

        /// <summary>놀러가기에서 가는 곳의 이름인지 ("카페").</summary>
        public static bool IsVenueTitle(string title) => System.Array.IndexOf(s_titles, title) >= 0;

        /// <summary>고교(17~19세) 놀러가기 선택지 4개.</summary>
        public static List<ChoiceData> Drafts() => Drafts("high");

        /// <summary>
        /// 단계("high" 17~19세, "university" 19~22세, "jobprep"·"work" 19~60세)의 놀러가기 선택지 4개. 대학 id는
        /// choice_univ_outing_*, 취준 id는 choice_job_outing_*이라 서로 겹치지 않아요 (대학 4년 설계 4-2, 취업 구현 계획 R8).
        /// 취준 값은 대학 것과 같아요. 직장("work", 19~60세)은 id가 choice_work_outing_*이고 멘탈은 모두 +15예요
        /// (직장 뼈대 설계 3-2, 인생 초안 3-5 연차 여행 멘탈 +15. 제안값).
        /// </summary>
        public static List<ChoiceData> Drafts(string stage)
        {
            var list = new List<ChoiceData>();
            for (int i = 0; i < s_venues.Length; i++)
            {
                var data = new ChoiceData
                {
                    id = $"choice_{IdPart(stage)}_outing_{s_venues[i]}",
                    category = "outing",
                    stage = stage,
                    slot = "any",
                    title = s_titles[i],
                    tendency = "free",
                    weight = 1,
                };
                data.cost.money = s_costs[i];
                data.effects.mental = stage == "work" ? WorkMental : s_mental[i];
                data.conditions.min_age = stage == "high" ? 17 : 19;
                data.conditions.max_age = stage == "high" ? 19 : stage == "university" ? 22 : 60; // 60은 정년 (결정 147)
                list.Add(data);
            }

            return list;
        }

        private static string IdPart(string stage)
        {
            switch (stage)
            {
                case "university":
                    return "univ";
                case "jobprep":
                    return "job";
                case "work":
                    return "work";
                default:
                    return "high";
            }
        }
    }
}
