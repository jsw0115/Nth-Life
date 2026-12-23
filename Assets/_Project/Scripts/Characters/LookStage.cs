using NthLife.Life;

namespace NthLife.Characters
{
    /// <summary>
    /// 나이와 직업에 맞는 겉모습 단계와 계열이에요 (게시판 31·65). 마을과 옷장이 이 값 하나로 기본 옷을 골라요.
    /// 세션 단계("high", "university", "jobprep", "work")와 옷 단계(outfits.json의 stages)는 이름이 달라서 여기서 바꿔요.
    /// </summary>
    public static class LookStage
    {
        /// <summary>학교에도 직장에도 안 다닐 때 입는 사복 계열이에요 (재수, 취업 준비, 재취업).</summary>
        public const string Casual = "casual";

        /// <summary>
        /// 옷 단계와 계열을 정해요. 은퇴가 먼저예요: 은퇴한 뒤에도 세션 단계는 "work"예요. schoolOver는 고교 3년이 끝났는지예요
        /// (재수 해와 진학하지 않은 해는 세션 단계가 "high"인 채라서 따로 받아요).
        /// </summary>
        public static (string Stage, string Track) Of(
            string sessionStage, bool schoolOver, bool retired, string schoolId, string majorId, Career career)
        {
            if (retired)
            {
                return ("senior", null);
            }

            switch (sessionStage)
            {
                case "work":
                    return ("worker", career == Career.Office ? "office" : "developer");
                case "high" when !schoolOver:
                    return ("high", Places.TrackOf(schoolId));
                case "university":
                    return ("university", TrackOfMajor(majorId));
                default:
                    return ("university", Casual);
            }
        }

        /// <summary>전공 id의 옷 계열이에요. 전공이 없으면 사복이에요.</summary>
        public static string TrackOfMajor(string majorId)
        {
            switch (majorId)
            {
                case "major_engineering":
                    return "engineering";
                case "major_natural_science":
                    return "science";
                case "major_humanities":
                    return "humanities";
                case "major_arts":
                    return "arts";
                default:
                    return Casual;
            }
        }
    }
}
