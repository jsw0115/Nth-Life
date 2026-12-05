using System.Globalization;
using NthLife.DataModels;
using NthLife.Gauges;
using NthLife.Life;
using UnityEngine;

namespace NthLife.UI
{
    /// <summary>
    /// 화면에 쓰는 이름과 숫자 모양이에요. 문구는 프로토타입 제안 문구예요 (결정 115).
    /// </summary>
    public static class UiText
    {
        private const int FirstAge = 8;
        private static readonly string[] s_terms = { "1학기", "여름방학", "2학기" };

        /// <summary>하려는 일의 이름 (마을 아래 버튼 6개와 같아요, 결정 310).</summary>
        public static string PlaceName(Place place)
        {
            switch (place)
            {
                case Place.Home: return "집에서 쉬기";
                case Place.HomeStudy: return "집에서 공부하기";
                case Place.School: return "학교에서 공부하기";
                case Place.Academy: return "학원에서 공부하기";
                case Place.Playground: return "밖에서 놀기";
                default: return "놀러가기";
            }
        }

        /// <summary>게이지 이름 (결정 9, 기획서 4-2).</summary>
        public static string GaugeName(GaugeType type)
        {
            switch (type)
            {
                case GaugeType.Language: return "언어";
                case GaugeType.MathScience: return "수리·과학";
                case GaugeType.Coding: return "코딩";
                case GaugeType.Art: return "미술";
                case GaugeType.Technical: return "기술";
                case GaugeType.Sports: return "운동";
                case GaugeType.Stamina: return "체력";
                case GaugeType.Mental: return "멘탈";
                default: return "건강";
            }
        }

        /// <summary>계열 이름. rest는 강제 휴식, hospital은 입원이에요.</summary>
        public static string Category(string key)
        {
            switch (key)
            {
                case "study": return "공부";
                case "play": return "놀기";
                case "arts": return "예체능";
                case "hospital": return "입원";
                default: return "휴식";
            }
        }

        /// <summary>계열 그림 자리 글자 한 자.</summary>
        public static string CategoryLetter(string key)
        {
            switch (key)
            {
                case "study": return "공";
                case "play": return "놀";
                case "arts": return "예";
                case "hospital": return "병";
                default: return "쉼";
            }
        }

        /// <summary>
        /// 계열 색: 그림 칸, 꼬리표 바탕, 꼬리표 글자.
        /// </summary>
        public static void CategoryColors(string key, out Color tile, out Color tagFill, out Color tagInk)
        {
            switch (key)
            {
                case "study": Set(0x8EC9FF, 0xDDEFFF, 0x2E6DA8, out tile, out tagFill, out tagInk); break;
                case "play": Set(0xFFD45C, 0xFFF3C4, 0x8A5D00, out tile, out tagFill, out tagInk); break;
                case "arts": Set(0xFFB3C7, 0xFFE1EA, 0xB23A63, out tile, out tagFill, out tagInk); break;
                case "hospital": Set(0xA8E6CF, 0xDDF5E8, 0x1E7A4C, out tile, out tagFill, out tagInk); break;
                default: Set(0xFF9C9C, 0xFFE1E1, 0xC62828, out tile, out tagFill, out tagInk); break;
            }
        }

        /// <summary>
        /// 칸 번호를 "14세 · 중2 · 2학기"로 바꿔요. 나이는 초1이 8세예요 (화면 명세 4장 나이 8~16).
        /// </summary>
        public static string SlotTime(int slotIndex, PrototypeRulesData rules)
        {
            int year = slotIndex / rules.slots_per_year;
            return $"{YearTime(year, rules)} · {Term(slotIndex, rules)}";
        }

        /// <summary>"14세 · 중2" 모양.</summary>
        public static string YearTime(int yearIndex, PrototypeRulesData rules)
        {
            return $"{FirstAge + yearIndex}세 · {Grade(yearIndex, rules)}";
        }

        /// <summary>"초3", "중1" 모양.</summary>
        public static string Grade(int yearIndex, PrototypeRulesData rules)
        {
            int elementary = rules.elementary_years;
            return yearIndex < elementary ? $"초{yearIndex + 1}" : $"중{yearIndex - elementary + 1}";
        }

        /// <summary>"초1 · 1학기" 모양 (선택 기록).</summary>
        public static string ShortSlot(int slotIndex, PrototypeRulesData rules)
        {
            return $"{Grade(slotIndex / rules.slots_per_year, rules)} · {Term(slotIndex, rules)}";
        }

        /// <summary>+3, −3, 0 (빼기는 U+2212).</summary>
        public static string Signed(int value)
        {
            return value > 0 ? "+" + value : value < 0 ? "−" + (-value) : "0";
        }

        /// <summary>비용: "150,000원", 0이면 "무료".</summary>
        public static string Won(int value)
        {
            return value == 0 ? "무료" : Number(value) + "원";
        }

        /// <summary>가진 돈 칩: "₩ 152,000".</summary>
        public static string Money(int value) => "₩ " + Number(value);

        /// <summary>천 단위 쉼표.</summary>
        public static string Number(int value) => value.ToString("N0", CultureInfo.InvariantCulture);

        /// <summary>"형편 3단계" (형편 0~4를 1~5단계로).</summary>
        public static string Tier(int tier) => $"형편 {tier + 1}단계";

        /// <summary>"12분 34초".</summary>
        public static string PlayTime(float seconds)
        {
            int total = Mathf.Max(0, Mathf.RoundToInt(seconds));
            return $"{total / 60}분 {total % 60}초";
        }

        private static string Term(int slotIndex, PrototypeRulesData rules)
        {
            return s_terms[slotIndex % rules.slots_per_year % s_terms.Length];
        }

        private static void Set(int a, int b, int c, out Color tile, out Color tagFill, out Color tagInk)
        {
            tile = UiTheme.Hex(a);
            tagFill = UiTheme.Hex(b);
            tagInk = UiTheme.Hex(c);
        }
    }
}
