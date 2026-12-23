using NthLife.DataModels;

namespace NthLife.Life
{
    /// <summary>
    /// 마을에서 고르는 곳이에요 (결정 310). 아래 버튼 순서와 같아요. 집은 쉬기와 공부하기가 따로 있고,
    /// 둘 다 같은 집에서 해요. 놀러가기는 갈 때마다 놀이공원·오락실·영화관·카페 중 하나예요.
    /// </summary>
    public enum Place
    {
        Home,
        HomeStudy,
        School,
        Academy,
        Playground,
        Outing,

        /// <summary>
        /// 일하는 곳이에요 (취준 중 인턴, 취업 구현 계획 R5). 마을 버튼이 없고 학교 건물 앞에 서요.
        /// 맨 뒤에 있어야 버튼 번호(0~5)가 그대로예요.
        /// </summary>
        Work,
    }

    /// <summary>
    /// 선택지와 장소·동작·고교 계열의 대응표예요 (마을 방치 화면 설계 4·6장).
    /// </summary>
    public static class Places
    {
        /// <summary>대체 보기("집에서 쉬기")의 id.</summary>
        public const string FallbackId = "choice_fallback_rest";

        /// <summary>거리에 서 있는 건물 수 (집, 학교, 학원, 놀이터, 놀러가기).</summary>
        public const int Stops = 5;

        /// <summary>마을 아래 버튼 수. <see cref="Place.Work"/>는 버튼이 없어서 세지 않아요.</summary>
        public const int ButtonCount = 6;

        /// <summary>그 선택지를 하는 장소.</summary>
        public static Place Of(ChoiceData choice)
        {
            Place? special = SpecialPlace(choice);
            if (special.HasValue)
            {
                return special.Value;
            }

            switch (choice.category)
            {
                case "study":
                    return StudyAt(choice);
                case "arts":
                    return Has(choice, "exercise") ? Place.Playground : Place.Academy;
                default:
                    return Place.Playground;
            }
        }

        /// <summary>돈이 드는 곳인지 (집에서 공부하기, 학원, 놀러가기). 버튼에 "유료"로 보여 줘요.</summary>
        public static bool Paid(Place place)
        {
            return place == Place.HomeStudy || place == Place.Academy || place == Place.Outing;
        }

        /// <summary>
        /// 단계에 맞춰 돈이 드는 곳인지. 직장("work")의 [공부]·[부업]은 돈이 들지 않아서(부업은 돈을 벌어요)
        /// [여행]만 "유료"예요 (직장 뼈대 설계 3-2). 다른 단계는 <see cref="Paid(Place)"/>와 같아요.
        /// </summary>
        public static bool Paid(Place place, string stage)
        {
            return stage == "work" ? place == Place.Outing : Paid(place);
        }

        /// <summary>
        /// 그 칸(한 해 안 번호)에 맞춰 돈이 드는 곳인지. 대학 겨울방학 칸의 캠퍼스는 계절학기(돈이 듦)라 "유료"예요
        /// (결정 398·405). 다른 칸·단계는 <see cref="Paid(Place, string)"/>와 같아요. 칸을 모르면 -1을 넘겨요.
        /// </summary>
        public static bool Paid(Place place, string stage, int slotInYear)
        {
            return SeasonalCampus(place, stage, slotInYear) || Paid(place, stage);
        }

        /// <summary>대학 겨울방학 칸의 캠퍼스(계절학기 칸, 결정 394)인지.</summary>
        public static bool SeasonalCampus(Place place, string stage, int slotInYear)
        {
            return place == Place.School && stage == "university" && slotInYear == GameCalendar.WinterSlot;
        }

        /// <summary>
        /// 단계에 따라 마을 버튼이 가리키는 장소예요. 취준("jobprep")과 직장("work")에서는 학교 버튼이
        /// 일하는 곳이 돼요 (취업 구현 계획 R5, 직장 뼈대 설계 3-2).
        /// </summary>
        public static Place InStage(Place place, string stage)
        {
            bool atWork = stage == "jobprep" || stage == "work";
            return atWork && place == Place.School ? Place.Work : place;
        }

        /// <summary>그 장소가 서 있는 거리 건물 번호 (집 둘은 같은 집 앞이에요).</summary>
        public static int StopOf(Place place)
        {
            switch (place)
            {
                case Place.Home:
                case Place.HomeStudy:
                    return 0;
                case Place.School:
                case Place.Work:
                    return 1;
                case Place.Academy:
                    return 2;
                case Place.Playground:
                    return 3;
                default:
                    return 4;
            }
        }

        /// <summary>장소에서 보여 줄 동작 이름.</summary>
        public static string ActionFor(Place place, ChoiceData pick)
        {
            switch (place)
            {
                case Place.School:
                    return "write";
                case Place.Work:
                    return "type";
                case Place.HomeStudy:
                    return DeskAction(pick);
                case Place.Playground:
                case Place.Outing:
                    return "play";
                case Place.Academy:
                    return AcademyAction(pick);
                case Place.Home:
                    return "rest";
                default:
                    return "idle";
            }
        }

        /// <summary>
        /// 그 장소에 들어갔을 때 보이는 장면 이름. 놀러가기는 뽑힌 선택지가 가는 곳을 정해요
        /// (놀이공원 amusement, 오락실 arcade, 영화관 cinema, 카페 cafe).
        /// </summary>
        public static string SceneOf(Place place, ChoiceData pick)
        {
            switch (place)
            {
                case Place.School:
                    return "school";
                case Place.Work: // 회사와 인턴 (게시판 8)
                    return "company";
                case Place.Academy:
                    return "academy";
                case Place.Playground:
                    return "playground";
                case Place.Outing:
                    return VenueOf(pick);
                default:
                    return "home";
            }
        }

        /// <summary>놀러가기로 뽑은 선택지가 가는 곳의 장면 이름. 뽑기 전이면 놀이공원이에요.</summary>
        public static string VenueOf(ChoiceData pick)
        {
            if (pick == null || pick.id == null)
            {
                return "amusement";
            }

            foreach (string venue in new[] { "amusement", "arcade", "cinema" })
            {
                if (pick.id.Contains(venue))
                {
                    return venue;
                }
            }

            return "cafe";
        }

        private static Place? SpecialPlace(ChoiceData choice)
        {
            if (choice.id == FallbackId || Has(choice, "rest_at_home"))
            {
                return Place.Home;
            }

            if (choice.category == "outing" || Has(choice, "raise_pet") || Has(choice, "suit"))
            {
                return Place.Outing;
            }

            if (Has(choice, "intern") || Has(choice, "overtime"))
            {
                return Place.Work;
            }

            // 직장 부업 (직장 뼈대 설계 3-2), 직장 취미 (구현계획_직장말풍선 E11)
            return Has(choice, "side_job") ? Place.Academy
                : Has(choice, "choice_work_hobby_") ? Place.Playground : (Place?)null;
        }

        private static Place StudyAt(ChoiceData choice)
        {
            if (Has(choice, "reading") || choice.id == UniversityRules.SeasonalTermId)
            {
                return Place.School;
            }

            bool home = Has(choice, "workbook") || Has(choice, "certificate") || Has(choice, "prep")
                || Has(choice, "choice_work_study") // 직장 공부 (직장 뼈대 설계 3-2)
                || (Has(choice, "choice_job_") && Has(choice, "practice"));
            return home ? Place.HomeStudy : Place.Academy;
        }

        // 코딩과 부업은 타자를, 그 밖의 책상 공부는 필기를 해요 (게시판 3).
        private static string DeskAction(ChoiceData pick) =>
            pick != null && (Has(pick, "coding") || Has(pick, "side_job")) ? "type" : "write";

        private static string AcademyAction(ChoiceData pick)
        {
            if (pick == null || pick.category == "study" || Has(pick, "side_job")) // 부업은 책상 앞이에요 (게시판 8)
            {
                return DeskAction(pick);
            }

            return Has(pick, "art") || Has(pick, "draw") ? "draw" : "sports";
        }

        /// <summary>학교 id의 그림 계열 ("school_science_high" → "science"). 모르면 null.</summary>
        public static string TrackOf(string schoolId)
        {
            switch (schoolId)
            {
                case "school_general_high":
                    return "general";
                case "school_science_high":
                case "school_gifted_high":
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
