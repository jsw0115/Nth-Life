using NthLife.DataModels;

namespace NthLife.Life
{
    /// <summary>마을의 장소.</summary>
    public enum Place
    {
        Home,
        School,
        Playground,
        Academy,
        Company,
    }

    /// <summary>
    /// 선택지와 장소·동작·고교 계열의 대응표예요 (마을 방치 화면 설계 4·6장).
    /// </summary>
    public static class Places
    {
        /// <summary>대체 보기("집에서 쉬기")의 id.</summary>
        public const string FallbackId = "choice_fallback_rest";

        /// <summary>그 선택지를 하는 장소.</summary>
        public static Place Of(ChoiceData choice)
        {
            if (choice.category == "study")
            {
                return Place.School;
            }

            if (choice.category == "arts")
            {
                return Place.Academy;
            }

            bool home = Has(choice, "rest_at_home") || Has(choice, "raise_pet") || choice.id == FallbackId;
            return home ? Place.Home : Place.Playground;
        }

        /// <summary>장소에서 보여 줄 동작 이름.</summary>
        public static string ActionFor(Place place, ChoiceData pick)
        {
            switch (place)
            {
                case Place.School:
                    return "study";
                case Place.Playground:
                    return "play";
                case Place.Academy:
                    return pick != null && (Has(pick, "art") || Has(pick, "draw")) ? "draw" : "sports";
                case Place.Home:
                    return "rest";
                default:
                    return "idle";
            }
        }

        /// <summary>학교 id의 그림 계열 ("school_science_high" → "science"). 모르면 null.</summary>
        public static string TrackOf(string schoolId)
        {
            switch (schoolId)
            {
                case "school_general_high":
                    return "general";
                case "school_science_high":
                    return "science";
                case "school_foreign_language_high":
                    return "foreign";
                case "school_arts_high":
                    return "arts";
                case "school_vocational_high":
                    return "vocational";
                default:
                    return null;
            }
        }

        private static bool Has(ChoiceData choice, string word) => choice.id != null && choice.id.Contains(word);
    }
}
