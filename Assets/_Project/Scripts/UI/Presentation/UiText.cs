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
        private const int FirstAge = 17; // 고1 (결정 314)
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

        /// <summary>
        /// 마을 아래 버튼에 적는 짧은 이름. 대학 단계에서는 학교가 "대학", 학원이 "도서관"이에요 (결정 325).
        /// </summary>
        public static string TownName(Place place, bool campus)
        {
            switch (place)
            {
                case Place.Home: return "집 쉬기";
                case Place.HomeStudy: return "집 공부";
                case Place.School: return campus ? "대학" : "학교";
                case Place.Academy: return campus ? "도서관" : "학원";
                case Place.Playground: return "밖 놀기";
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
        /// 칸 번호를 "17세 · 고1 · 2학기"로 바꿔요. 나이는 고1이 17세예요 (결정 314).
        /// </summary>
        public static string SlotTime(int slotIndex, PrototypeRulesData rules, int retakeYears = -1, int leaveYears = 0)
        {
            int year = slotIndex / rules.slots_per_year;
            return $"{YearTime(year, rules, retakeYears, leaveYears)} · {Term(slotIndex, rules)}";
        }

        /// <summary>"17세 · 고1" 모양. 휴학한 해(leaveYears)만큼 나이가 늘어요 (대학 4년 설계 4-1).</summary>
        public static string YearTime(int yearIndex, PrototypeRulesData rules, int retakeYears = -1, int leaveYears = 0)
        {
            return $"{FirstAge + yearIndex + leaveYears}세 · {Grade(yearIndex, rules, retakeYears)}";
        }

        /// <summary>
        /// "고1", "고3", 재수 해는 "재수", 그 뒤는 "대학 1학년" 모양. retakeYears를 주지 않으면(-1)
        /// 고교 뒤는 모두 재수로 읽어요 (대학이 없던 때의 동작).
        /// </summary>
        public static string Grade(int yearIndex, PrototypeRulesData rules, int retakeYears = -1)
        {
            if (yearIndex < rules.years)
            {
                return $"고{yearIndex + 1}";
            }

            int first = rules.years + retakeYears;
            return retakeYears < 0 || yearIndex < first ? "재수" : $"대학 {yearIndex - first + 1}학년";
        }

        /// <summary>"고1 · 1학기" 모양 (선택 기록).</summary>
        public static string ShortSlot(int slotIndex, PrototypeRulesData rules, int retakeYears = -1)
        {
            return $"{Grade(slotIndex / rules.slots_per_year, rules, retakeYears)} · {Term(slotIndex, rules)}";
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

        /// <summary>
        /// 마을 날짜 줄 "3월 1일 · 1학기" (하루 흐름 ★1). 칸 안 날 번호는 칸 범위 안으로 맞춰요.
        /// </summary>
        public static string SlotDate(int slotInYear, int dayInSlot)
        {
            int day = Mathf.Clamp(dayInSlot, 0, GameCalendar.DaysIn(slotInYear) - 1);
            return $"{GameCalendar.Text(slotInYear, day)} · {s_terms[slotInYear]}";
        }

        /// <summary>한 해짜리 기간의 날짜 줄 "9월 1일 · 어학연수 중" (하루 흐름 R3).</summary>
        public static string SpanDate(int dayInSpan, LeaveKind kind)
        {
            int day = Mathf.Clamp(dayInSpan, 0, SpanLoop.DaysInSpan - 1);
            return $"{SpanLoop.DateOf(day)} · {SpanName(kind)}";
        }

        /// <summary>한 해짜리 기간 이름: "휴학 중", "병역 중", "어학연수 중", "워킹홀리데이 중", "유학 중".</summary>
        public static string SpanName(LeaveKind kind)
        {
            switch (kind)
            {
                case LeaveKind.Military: return "병역 중";
                case LeaveKind.LanguageStudy: return "어학연수 중";
                case LeaveKind.WorkingHoliday: return "워킹홀리데이 중";
                case LeaveKind.StudyAbroad: return "유학 중";
                default: return "휴학 중";
            }
        }

        /// <summary>아래 한 줄 안내 "문제집 풀기 하는 중 · 37일 남음 · 다음: 학원에서 공부하기".</summary>
        public static string Doing(string title, int daysLeft, string next) =>
            During(DoingPhrase(title, null), daysLeft, next);

        /// <summary>
        /// 지금 하는 일 문구. 입원은 "입원 중", 강제 휴식(rest)은 "푹 쉬는 중", 그 밖에는 "{title} 하는 중".
        /// </summary>
        public static string DoingPhrase(string title, string categoryKey)
        {
            switch (categoryKey)
            {
                case "hospital": return "입원 중";
                case "rest": return "푹 쉬는 중";
                default: return $"{title} 하는 중";
            }
        }

        /// <summary>
        /// 방학 칸(결정 312)의 지금 하는 일 문구. 집이면 "방학 · 집에서 쉬는 중", 다른 곳이면 "방학 · {doing}".
        /// </summary>
        public static string VacationPhrase(string doing, bool atHome) =>
            atHome ? "방학 · 집에서 쉬는 중" : "방학 · " + doing;

        /// <summary>"입원 중 · 12일 남음 · 다음: 밖에서 놀기" 모양.</summary>
        public static string During(string doing, int daysLeft, string next)
        {
            string queued = string.IsNullOrEmpty(next) ? string.Empty : $" · 다음: {next}";
            return $"{doing} · {daysLeft}일 남음{queued}";
        }

        /// <summary>수업 중 말풍선 버튼 글자 "언어!" (하루 흐름 ★3).</summary>
        public static string BubbleLabel(GaugeType type) => GaugeName(type) + "!";

        /// <summary>말풍선을 눌렀을 때 떠오르는 글자 "+1 언어".</summary>
        public static string BubbleClaim(GaugeType type) => "+1 " + GaugeName(type);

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
