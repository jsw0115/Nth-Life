using System;
using System.Globalization;
using System.Linq;
using NthLife.Characters;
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
        private static readonly string[] s_terms = { "1학기", "여름방학", "2학기", "겨울방학" };

        /// <summary>제도 안내예요 (기획서 14장, 결정 733). 어느 화면에서든 한 문장이 한 줄에 들어가요.</summary>
        public const string PolicyNotice = "게임 속 제도는 실제와 다를 수 있어요.\n실제 신청은 공식 기관에서 확인하세요.";

        /// <summary>밤에 집에서 자는 캐릭터의 말풍선 (결정 388, 제안 문구).</summary>
        public const string Snore = "쿨쿨";

        /// <summary>
        /// 자는 동안의 상태 줄 앞부분. "자는 중 · N일 남음"으로 써요. 문구는 오너가 고른 것이에요 (결정 403).
        /// </summary>
        public const string SleepingPhrase = "자는 중";

        /// <summary>밤에 아래 버튼 위 안내. 자는 동안에도 다음 칸 예약은 받아요 (결정 388, 제안 문구).</summary>
        public const string SleepHint = "잘 시간이에요 · 다음 칸 예약은 돼요";

        /// <summary>위험해 시간이 멈춘 마을의 빨간 안내 띠 (게시판 17).</summary>
        public const string PausedHint = "시간이 멈췄어요 · 쉴 곳을 골라 주세요";

        /// <summary>게이지가 멈춤 기준에 가까울 때의 안내 (게시판 54). next는 고르는 칸 이름이에요 (없으면 지금 칸, 게시판 19).</summary>
        public static string LowGaugeHint(GaugeType type, int stopBelow, string next = "") => next.Length > 0
            ? $"다음: {next} · {GaugeName(type)}이 {stopBelow} 아래면 멈춰요"
            : $"{GaugeName(type)}이 낮아요 · {stopBelow} 아래면 시간이 멈춰요";

        /// <summary>이미 멈춤 기준 아래인데 시작한 칸이라 흐르는 때의 안내예요: 다음 칸이 멈추지 않게 쉬라고 해요 (게시판 19·54).</summary>
        public static string RestNextHint(string term) => $"다음: {term}에는 쉴 곳을 골라 주세요";

        /// <summary>이름 고르기 카드 제목 (게시판 18).</summary>
        public const string NameCardTitle = "이름을 골라 주세요";

        /// <summary>처음 나오는 말을 그때 한 번 풀어 주는 말풍선이에요 (게시판 18, 문구는 제안).</summary>
        public const string ChoiceWord = "올해 선택은 해마다 한 번 직접 골라요";
        public const string TendencyWord = "성향은 고른 것을 따라 기울어요";
        public const string CoinWord = "코인은 옷장에서 옷을 살 때 써요";
        public const string StoneWord = "환생석은 다음 인생을 고를 때 써요";

        /// <summary>첫 월급 때 돈 메뉴 입구를 알려 줘요 (게시판 57, 문구는 제안).</summary>
        public const string MoneyEntryWord = "월급이 들어왔어요 · 돈을 누르면 관리해요";

        /// <summary>옷을 산 뒤의 축하 글자예요 (게시판 66, 문구는 제안).</summary>
        public const string ClosetCheer = "새 옷이에요! 잘 어울려요";

        /// <summary>옷장에 적는 코인 버는 법 (게시판 30).</summary>
        public const string CoinWays = "코인은 해마다, 졸업·취업·승진·결혼 때 받아요";

        /// <summary>진행 중인 칸에서는 장소 버튼이 다음 칸 얘기예요 (게시판 19).</summary>
        public static string NextSlotHint(string term) => $"다음: {term}에 갈 곳을 골라 주세요";

        /// <summary>학교·대학 칸 이름: "1학기", "여름방학". 직장은 <see cref="WorkTerm"/>이에요.</summary>
        public static string TermName(int slotInYear) => s_terms[slotInYear % s_terms.Length];

        /// <summary>진행 중에 다음 칸의 방학 학교를 눌렀을 때 (게시판 19).</summary>
        public static string ClosedNext(string term) => $"다음은 {term}이라 학교가 쉬어요";

        /// <summary>진행 중에 다음 칸에 돈이 모자란 곳을 눌렀을 때 (게시판 19).</summary>
        public static string NoMoneyNext(string term) => $"다음 {term}에 쓸 돈이 모자라요";

        /// <summary>
        /// 설정 카드 버튼 글자 ("소리: 켜짐", 구현계획_어른메뉴 Task 3).
        /// </summary>
        public static string SettingLabel(SettingKey key, SettingsData s)
        {
            switch (key)
            {
                case SettingKey.Sound: return "소리: " + OnOff(s.sound_on);
                case SettingKey.Vibration: return "진동: " + OnOff(s.vibration_on);
                case SettingKey.Notification: return "알림: " + OnOff(s.notification_on);
                case SettingKey.TextSize: return "글자 크기: " + (s.large_text ? "크게" : "보통");
                default: throw new ArgumentOutOfRangeException(nameof(key));
            }
        }

        private static string OnOff(bool on) => on ? "켜짐" : "꺼짐";

        /// <summary>
        /// 마을 아래 버튼에 적는 짧은 이름. 대학 단계에서는 학교가 "대학", 학원이 "도서관"이에요 (결정 325).
        /// </summary>
        public static string TownName(Place place, bool campus) => TownName(place, campus ? "university" : "high");

        /// <summary>
        /// 단계("high", "university", "jobprep")에 맞는 마을 버튼 이름. 대학은 학교가 "대학", 학원이 "도서관"(결정 325),
        /// 취준은 학교 버튼이 "회사", 학원이 "도서관"이에요 (취업 구현 계획 R5). 자퇴는 학교가 "도서관", 학원은 그대로예요.
        /// </summary>
        public static string TownName(Place place, string stage)
        {
            if (stage == "work")
            {
                return WorkTownName(place);
            }

            switch (place)
            {
                case Place.Home: return "집 쉬기";
                case Place.HomeStudy: return "집 공부";
                case Place.School: return SchoolName(stage);
                case Place.Academy: return stage == "high" || stage == "retake" || stage == "dropout" ? "학원" : "도서관";
                case Place.Playground: return "밖 놀기";
                case Place.Work: return "회사";
                default: return "놀러가기";
            }
        }

        private static string SchoolName(string stage)
        {
            switch (stage)
            {
                case "jobprep": return "회사";
                case "university": return "대학";
                case "retake": return "재수 학원";
                case "dropout": return "도서관";
                default: return "학교";
            }
        }

        // 직장 단계의 버튼 이름 (직장 뼈대 설계 3-2). 장소와 버튼의 짝은 그대로이고 이름만 바뀌어요.
        private static string WorkTownName(Place place)
        {
            switch (place)
            {
                case Place.Home: return "집 쉬기";
                case Place.HomeStudy: return "공부";
                case Place.School: return "더 일하기"; // 출근은 자동이라 이 버튼은 야근이에요 (게시판 49)
                case Place.Work: return "더 일하기";
                case Place.Academy: return "부업";
                case Place.Playground: return "워라밸";
                default: return "여행";
            }
        }

        /// <summary>진로 이름: "개발자", "회사원".</summary>
        public static string CareerName(Career career) => CareerTable.Of(career).Name;

        /// <summary>
        /// 쉬는 장소 버튼의 설명: 방학(여름방학, 고교의 겨울방학)의 학교는 "방학", 이 단계에 할 일이 없는 곳은 "쉬어요"
        /// (결정 312·394).
        /// </summary>
        public static string ClosedRole(bool vacation) => vacation ? "방학" : "쉬어요";

        /// <summary>직장 [취미] 버튼의 설명 ("워라밸 3점"). 제안 (구현계획_직장말풍선 최종 리뷰).</summary>
        public static string LifePointsNote(int points) => $"{points}점";

        /// <summary>쉬는 장소를 눌렀을 때 말풍선 글자.</summary>
        public static string ClosedTap(bool vacation) =>
            vacation ? "방학이라 학교는 쉬어요" : "지금은 여기서 할 일이 없어 쉬어요";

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

        /// <summary>번아웃 휴직 칸의 계열이에요 (게시판 83-1). 판 저장에 이 글자가 남으니 바꾸지 않아요.</summary>
        public const string LeaveKey = "leave";

        /// <summary>직장에서 놀러가는 칸의 갈래예요. 버튼·예약처럼 "여행"이라고 해요 (게시판 62).</summary>
        public const string TripKey = "trip";

        /// <summary>
        /// 돈을 버는 보기의 갈래예요 (근로장학·알바·인턴, 게시판 20). 데이터의 category는 뽑기에 쓰여서 화면에서만 바꿔요.
        /// 판 저장(result_category)에 이 글자가 남으니 바꾸지 않아요.
        /// </summary>
        public const string PaidKey = "paid";

        /// <summary>화면에 보이는 보기의 갈래예요. 버는 돈이 있으면 "일"이고, 그 밖에는 데이터의 category예요.</summary>
        public static string CategoryOf(ChoiceData choice) => choice.earn_money > 0 ? PaidKey : choice.category;

        /// <summary>계열 이름. rest는 강제 휴식, hospital은 입원, leave는 번아웃 휴직이에요.</summary>
        public static string Category(string key)
        {
            switch (key)
            {
                case "study": return "공부";
                case "play": return "놀기";
                case "arts": return "예체능";
                case PaidKey: return "일";
                case "hospital": return "입원";
                case LeaveKey: return "휴직";
                default: return "휴식";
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
                case PaidKey: Set(0xC9B79C, 0xF1E8DA, 0x6B4F2A, out tile, out tagFill, out tagInk); break;
                case LeaveKey:
                case "hospital": Set(0xA8E6CF, 0xDDF5E8, 0x1E7A4C, out tile, out tagFill, out tagInk); break;
                default: Set(0xFF9C9C, 0xFFE1E1, 0xC62828, out tile, out tagFill, out tagInk); break;
            }
        }

        /// <summary>
        /// 칸 번호를 "17세 · 고1 · 2학기"로 바꿔요. 나이는 고1이 17세예요 (결정 314).
        /// </summary>
        /// <remarks>universityYears를 주면(0 이상) 대학 뒤 해를 "취업 준비 N년차"로 읽어요.</remarks>
        public static string SlotTime(int slotIndex, PrototypeRulesData rules, int retakeYears = -1, int leaveYears = 0,
            int universityYears = -1)
        {
            int year = slotIndex / rules.slots_per_year;
            return $"{YearTime(year, rules, retakeYears, leaveYears, universityYears)} · {Term(slotIndex, rules)}";
        }

        /// <summary>
        /// "17세 · 고1" 모양. 칸 없이 지난 해(휴학·병역, leaveYears)만큼 나이가 늘어요 (대학 4년 설계 4-1, 취업 R20).
        /// 나이 계산은 SchoolLifeSession.Age와 같아요.
        /// </summary>
        public static string YearTime(int yearIndex, PrototypeRulesData rules, int retakeYears = -1, int leaveYears = 0,
            int universityYears = -1)
        {
            int age = SchoolLifeSession.FirstAge + yearIndex + leaveYears;
            return $"{age}세 · {GradeOf(yearIndex, rules, retakeYears, universityYears)}";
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

        /// <summary>
        /// 고교·재수·대학 뒤 해는 "취업 준비 1년차" 모양. 대학을 안 다녔으면 universityYears는 0이에요.
        /// 그 앞 해는 3인자 Grade와 같아요.
        /// </summary>
        public static string Grade(int yearIndex, PrototypeRulesData rules, int retakeYears, int universityYears)
        {
            int prepStart = rules.years + retakeYears + universityYears;
            return yearIndex >= prepStart
                ? $"취업 준비 {yearIndex - prepStart + 1}년차"
                : Grade(yearIndex, rules, retakeYears);
        }

        /// <summary>
        /// "고1 · 1학기" 모양 (선택 기록). universityYears를 주면 취준 해도 읽어요. workStartSlot(직장 시작 칸,
        /// 없으면 -1)을 주면 그 칸부터는 "직장 1년차 · 상반기" 모양이에요.
        /// </summary>
        public static string ShortSlot(int slotIndex, PrototypeRulesData rules, int retakeYears = -1,
            int universityYears = -1, int workStartSlot = -1)
        {
            if (workStartSlot >= 0 && slotIndex >= workStartSlot)
            {
                int year = (slotIndex - workStartSlot) / rules.slots_per_year + 1;
                return $"직장 {year}년차 · {WorkTerm(slotIndex % rules.slots_per_year)}";
            }

            string grade = GradeOf(slotIndex / rules.slots_per_year, rules, retakeYears, universityYears);
            return $"{grade} · {Term(slotIndex, rules)}";
        }

        // universityYears나 retakeYears를 모르면(음수) 예전처럼 3인자 Grade로 읽어요.
        private static string GradeOf(int yearIndex, PrototypeRulesData rules, int retakeYears, int universityYears)
        {
            bool known = universityYears >= 0 && retakeYears >= 0;
            return known ? Grade(yearIndex, rules, retakeYears, universityYears) : Grade(yearIndex, rules, retakeYears);
        }

        private static readonly string[] s_workTerms = { "상반기", "여름", "하반기", "겨울" };

        /// <summary>직장 칸 이름: "상반기", "여름", "하반기", "겨울" (직장 뼈대 구현 계획 W8). 칸 번호는 해 안의 순서예요.</summary>
        public static string WorkTerm(int slotInYear) => s_workTerms[slotInYear % s_workTerms.Length];

        private static readonly string[] s_commutes = { "도보", "버스", "지하철", "자차" };

        /// <summary>이동 수단 이름: "도보", "버스", "지하철", "자차" (결정 230). 직장 단계 형편 칩에 보여요.</summary>
        public static string CommuteName(Commute commute) => s_commutes[(int)commute];

        /// <summary>직장 단계 형편 칩: "도보 출근" (게시판 60).</summary>
        public static string CommuteChip(Commute commute) => CommuteName(commute) + " 출근";

        private static readonly string[] s_burnouts = { "정상", "피곤", "지침", "번아웃" };

        /// <summary>번아웃 단계 이름: "정상", "피곤", "지침", "번아웃" (결정 346, 구현계획_이직휴직 C3, 제안 문구).</summary>
        public static string BurnoutName(BurnoutStage stage) => s_burnouts[(int)stage];

        private static readonly string[] s_dayNames =
        {
            "일요일", "월요일", "화요일", "수요일", "목요일", "금요일", "토요일",
        };

        /// <summary>요일 이름: "월요일"…"일요일" (구현계획_주말출근 Task 3, 제안 문구).</summary>
        public static string DayName(DayOfWeek day) => s_dayNames[(int)day];

        /// <summary>
        /// 주말 출근이 막힌 까닭 글자예요. 막히지 않았으면 빈 글자예요 (구현계획_주말출근 Task 3, 결정 376, 제안 문구).
        /// </summary>
        public static string WeekendBlockText(WeekendBlock block)
        {
            switch (block)
            {
                case WeekendBlock.NotWeekend:
                    return "토·일에만 출근할 수 있어요";
                case WeekendBlock.DoneToday:
                    return "오늘은 이미 출근했어요";
                case WeekendBlock.OnLeave:
                    return "휴직 중이에요";
                case WeekendBlock.NotWorking:
                    return "지금은 회사에 다니지 않아요";
                default:
                    return string.Empty;
            }
        }

        /// <summary>
        /// 주말 수당 교환 버튼 글자예요: "커피 (수당 1) 체력 +5" (인생 초안 3-5, 결정 133·421, 제안 문구).
        /// 휴식권은 버튼 한 줄에 들어가게 "주말"을 뺐어요 (결정 421).
        /// </summary>
        public static string WeekendItemLabel(WeekendItem item)
        {
            string cost = $"(수당 {WorkRules.Cost(item)})";
            switch (item)
            {
                case WeekendItem.Coffee:
                    return $"커피 {cost} 체력 {Signed(WorkRules.CoffeeStamina)}";
                case WeekendItem.Vitamin:
                    return $"영양제 {cost} 체력 {Signed(WorkRules.VitaminStamina)}";
                default:
                    return $"휴식권 {cost} 번아웃 {Signed(-1)} · 멘탈 {Signed(WorkRules.RestTicketMental)}";
            }
        }

        /// <summary>사직서에 적힌 까닭이에요: 맡긴 일이 있었는지, 부서가 있었는지에 따라 세 가지예요 (게시판 74).</summary>
        public static string ResignReason(TeamMember member)
        {
            if (member.Delegated > 0)
            {
                return $"\"맡기신 일 {member.Delegated}건까지 하다 지쳤어요\"";
            }

            return member.Dept == Dept.None
                ? "\"부서도 없이 자리만 지키기 힘들어요\""
                : $"\"{DeptName(member.Dept)} 일만 계속하려니 지쳤어요\"";
        }

        /// <summary>팀원 부서 이름: 없음·기획·개발·영업 (구현계획_팀부서장비, 결정 563).</summary>
        public static string DeptName(Dept dept)
        {
            switch (dept)
            {
                case Dept.Planning: return "기획";
                case Dept.Dev: return "개발";
                case Dept.Sales: return "영업";
                default: return "없음";
            }
        }

        /// <summary>팀 장비 이름 (결정 564). 버튼에는 이 이름을, 안내 줄에는 줄여 쓴 "의자"(brief)를 써요.</summary>
        public static string EquipmentName(Equipment equipment, bool brief = false)
        {
            switch (equipment)
            {
                case Equipment.Monitor: return "듀얼 모니터";
                case Equipment.Chair: return brief ? "의자" : "인체공학 의자";
                default: return "커피머신";
            }
        }

        /// <summary>주말에 출근한 직후 캐릭터 위에 띄우는 글자예요: "주말 출근 · 실적 +2 · 수당 +1" (제안 문구).</summary>
        public static string WeekendWorked()
        {
            return $"주말 출근 · 실적 {Signed(WorkRules.WeekendPerformance)} · 수당 {Signed(WorkRules.WeekendTokens)}";
        }

        /// <summary>회사 카드 제목 "다솜테크 C급".</summary>
        public static string CompanyTitle(string company, string grade) => $"{company} {grade}급";

        private static readonly string[] s_stackNames = { "언어", "프레임워크", "클라우드" };

        /// <summary>스택 카드 종류 이름: "언어", "프레임워크", "클라우드" (결정 138).</summary>
        public static string StackName(StackKind kind) => s_stackNames[(int)kind];

        /// <summary>
        /// 개발자가 칸을 마친 결과 알림 글자 ("리팩토링 · 기술 부채 −30"). 캐릭터 위에 떠요 (구현계획_개발자특화 D10).
        /// 알림이 없으면 빈 글자예요. 문구는 모두 제안이에요.
        /// </summary>
        public static string WorkNewsText(WorkNews news, WorkSession work)
        {
            switch (news)
            {
                case WorkNews.Refactored: return RefactorNews(work.LastDebtCut);
                case WorkNews.StackCard:
                    return $"스택 카드 +1 · {StackName(work.LastStack)} "
                        + $"{work.StackCount(work.LastStack)}/{WorkRules.StackPerKind}";
                case WorkNews.StackFull: return "스택 카드를 다 모았어요";
                case WorkNews.Blog: return $"블로그 · 평판 {Signed(WorkRules.BlogReputation)}";
                case WorkNews.AppProgress: return $"앱 만드는 중 {work.AppProgress}/{WorkRules.AppSlots}";
                case WorkNews.AppHit: return $"앱 대박! 매달 +{Won(WorkRules.AppMonthly)}";
                case WorkNews.AppFlop: return "앱 출시… 반응이 없어요";
                default: return string.Empty;
            }
        }

        /// <summary>
        /// 칸 끝에 캐릭터 위로 띄우는 글자: 윗줄 효과 글자, 아랫줄 개발자 소식 (결정 410). 한쪽이 비면 다른 쪽 한 줄만이에요.
        /// 한 줄로 붙이면 글자 칸 폭(360×640에서 452px)을 넘어요.
        /// </summary>
        public static string SlotFloat(string effects, string news)
        {
            if (string.IsNullOrEmpty(news))
            {
                return effects ?? string.Empty;
            }

            return string.IsNullOrEmpty(effects) ? news : effects + "\n" + news;
        }

        // 리팩토링 알림은 실제로 줄어든 부채예요 (부채 10이었으면 −10). 부채가 0이었으면 부채 말 없이 "리팩토링"만이에요
        // (WU-04 최종 리뷰 Minor 1).
        private static string RefactorNews(int cut) => cut > 0 ? $"리팩토링 · 기술 부채 {Signed(-cut)}" : "리팩토링";

        /// <summary>직장 단계의 칩 줄 시간 글자 "34세 · 과장 · 상반기".</summary>
        public static string WorkTime(int age, string rank, int slotInYear) =>
            $"{age}세 · {rank} · {WorkTerm(slotInYear)}";

        /// <summary>은퇴한 판의 시간 칩: "65세 · 은퇴" (결정 522).</summary>
        public static string RetiredTime(int age) => $"{age}세 · 은퇴";

        /// <summary>칩 줄 아래 칭호 줄 글자: "★ 칼퇴의 신". 칭호가 비면 빈 글자예요 (결정 427, "★ " 꾸밈은 제안).</summary>
        public static string TitleLine(string title) => string.IsNullOrEmpty(title) ? string.Empty : "★ " + title;

        /// <summary>+3, −3, 0 (빼기는 U+2212).</summary>
        public static string Signed(int value)
        {
            return value > 0 ? "+" + value : value < 0 ? "−" + (-value) : "0";
        }

        /// <summary>합격률이 오른 만큼: "+2%p" (게시판 73).</summary>
        public static string PercentPoint(int value) => Signed(value) + "%p";

        /// <summary>재수 학원비가 모자라 혼자 공부할 때 이름 앞에 붙여요 (결정 729).</summary>
        public const string SelfStudy = "독학 · ";

        /// <summary>비용: "150,000원", 0이면 "무료".</summary>
        public static string Won(long value)
        {
            return value == 0 ? "무료" : Number(value) + "원";
        }

        /// <summary>가진 돈 칩: "₩ 152,000". 1억 이상은 "₩ 24억 9,000만"처럼 줄이고 만 원 아래는 버려요 (결정 365).</summary>
        public static string Money(long value)
        {
            if (value < 100_000_000L)
            {
                return "₩ " + Number(value);
            }

            long man = value % 100_000_000L / 10_000L;
            return "₩ " + Number(value / 100_000_000L) + "억" + (man > 0 ? " " + Number(man) + "만" : string.Empty);
        }

        /// <summary>
        /// 억 단위 글자: "1.4억", "5억", "1,000억". 소수 한 자리까지 내리고(올리지 않아요) ".0"은 떼요. 음수는 0억이에요
        /// (구현계획_돈메뉴 M3, 소수 한 자리는 제안).
        /// </summary>
        public static string Eok(long value)
        {
            long tenths = Math.Max(0L, value) / 10_000_000L;
            string whole = Number(tenths / 10);
            return tenths % 10 == 0 ? whole + "억" : $"{whole}.{tenths % 10}억";
        }

        /// <summary>
        /// 큰 돈을 짧게: "1,000만", "2억", "1억 5,000만". 만 원 아래는 버려요 ([집] 탭 보증금 글자, 구현계획_주거 H10, 제안).
        /// </summary>
        public static string ManEok(long value)
        {
            long eok = value / 100_000_000L;
            long man = value % 100_000_000L / 10_000L;
            string manText = Number(man) + "만";
            if (eok == 0)
            {
                return manText;
            }

            return Number(eok) + "억" + (man > 0 ? " " + manText : string.Empty);
        }

        /// <summary>주가 변동 글자: "▲5%", "▼35%", 같으면 "0%" (처음 가격 대비, 반올림, 구현계획_돈메뉴 M8·13 제안).</summary>
        public static string Change(long price, long start)
        {
            int percent = (int)Math.Round((price - start) * 100.0 / start, MidpointRounding.AwayFromZero);
            return percent > 0 ? $"▲{percent}%" : percent < 0 ? $"▼{-percent}%" : "0%";
        }

        /// <summary>확률 글자: 1e-6은 "100만 분의 1", 1/50000은 "5만 분의 1", 0.1은 "10분의 1".</summary>
        public static string OneIn(double odds)
        {
            long n = (long)Math.Round(1.0 / odds);
            return n >= 10_000 && n % 10_000 == 0 ? $"{Number(n / 10_000)}만 분의 1" : $"{Number(n)}분의 1";
        }

        /// <summary>업종 이름 (결정 128, 구현계획_돈메뉴 M7).</summary>
        public static string SectorName(StockSector sector)
        {
            switch (sector)
            {
                case StockSector.It: return "IT";
                case StockSector.Chip: return "반도체";
                case StockSector.Food: return "식품";
                case StockSector.Finance: return "금융";
                default: return "건설";
            }
        }

        /// <summary>월급날 돈 칩에서 떠오르는 글자: "+₩2,400,000". 한 번에 받는 금액이라 int예요 (계획 F2).</summary>
        public static string PayFloat(int net) => "+₩" + Number(net);

        /// <summary>
        /// 청년월세 지원금(결정 463)도 들어온 월급날 글자: "+₩2,400,000 · 청년월세 +₩200,000". 지원금이 0이면 월급 글자와
        /// 같아요 (최종 리뷰 M-2).
        /// </summary>
        public static string PayFloat(int net, int subsidy) =>
            subsidy > 0 ? PayFloat(net) + " · 청년월세 " + PayFloat(subsidy) : PayFloat(net);

        /// <summary>
        /// 대출이 있는 월급날 글자: "+₩900,000 · 대출 −₩1,878,876". 전세 대출(이자만 내요)은 "대출 이자", 낼 돈이 모자라 못 냈으면
        /// "대출 못 냈어요"예요 (최종 리뷰 B I-1, 글자는 제안). 청년월세와 대출은 함께 나올 일이 없지만 둘 다 있어도 이어 붙여요.
        /// 생활비 대출을 낸 달이면 맨 뒤에 " · 생활비 대출 −₩N"이 따로 붙어요 (결정 544).
        /// </summary>
        public static string PayFloat(int net, int subsidy, long repaid, bool interestOnly, bool missed,
            long livingRepaid = 0)
        {
            string text = PayFloat(net, subsidy);
            if (repaid > 0)
            {
                text += (interestOnly ? " · 대출 이자 −₩" : " · 대출 −₩") + Number(repaid);
            }
            else if (missed)
            {
                text += " · 대출 못 냈어요";
            }

            return text + (livingRepaid > 0 ? " · " + LivingFloat(livingRepaid) : string.Empty);
        }

        /// <summary>
        /// 생활비 대출 납입 글자: "생활비 대출 −₩300,000". 월급 글자에는 " · "로 이어 붙이고, 월급이 없는 취준 해 월급날에는
        /// 이 글자만 떠요 (결정 544, 글자는 제안).
        /// </summary>
        public static string LivingFloat(long repaid) => "생활비 대출 −₩" + Number(repaid);

        /// <summary>
        /// 월급날 글자 전체: <see cref="PayFloat(int,int,long,bool,bool,long)"/> 뒤에 부모급여를 이어요. 월급 말고 세 마디가 더
        /// 있으면(월급 · 주택 · 생활비 대출 · 부모급여) 한 줄이 360×640을 넘쳐서, 생활비 대출부터 둘째 줄로 내려요
        /// (결정 558, MISMATCH-102). 마디가 셋 이하면 한 줄 그대로예요. 청년월세와 대출은 함께 나올 일이 없다고 보고
        /// 주택 쪽을 한 마디로 세요 (둘이 함께면 첫 줄이 길어져요).
        /// </summary>
        public static string PayDayFloat(int net, int subsidy, long repaid, bool interestOnly, bool missed,
            long livingRepaid, int benefit)
        {
            string first = PayFloat(net, subsidy, repaid, interestOnly, missed);
            bool four = livingRepaid > 0 && benefit > 0 && (subsidy > 0 || repaid > 0 || missed);
            return four
                ? first + "\n" + LivingFloat(livingRepaid) + BenefitFloat(benefit)
                : PayFloat(net, subsidy, repaid, interestOnly, missed, livingRepaid) + BenefitFloat(benefit);
        }

        /// <summary>
        /// 복권 추첨 때 돈 칩에서 떠오르는 글자 (구현계획_돈메뉴 M16): 꽝은 "복권 꽝", 3·4등은 "복권 4등 +₩10,000". 1·2등은
        /// 카드가 떠서 글자가 없어요. 산 장이 없으면(null) 빈 글자예요. 글자는 제안이에요.
        /// </summary>
        public static string LotteryFloat(LotteryResult result)
        {
            if (result == null || result.Tickets == 0 || (result.BestRank >= 1 && result.BestRank <= 2))
            {
                return string.Empty;
            }

            return result.BestRank == 0 ? "복권 꽝" : $"복권 {result.BestRank}등 +₩{Number(result.Prize)}";
        }

        /// <summary>
        /// 출석 도장을 찍었을 때 떠오르는 글자: "출근 도장 · 환생석 +1 (3일째)". 직장 전에는 "등교 도장"이고,
        /// 학교를 마쳤는데 일하지 않으면(취준·은퇴, afterSchool) "출석 도장"이에요 (게시판 83-7).
        /// 7일째 보너스 날은 "+4"예요 (결정 6, 358). 글자는 제안이에요.
        /// </summary>
        public static string AttendanceFloat(AttendanceResult r, bool working, bool afterSchool = false)
        {
            string stamp = working ? "출근 도장" : afterSchool ? "출석 도장" : "등교 도장";
            return $"{stamp} · 환생석 +{r.Stones} ({r.Streak}일째)";
        }

        /// <summary>업적을 받았을 때 떠오르는 글자: "업적 · 첫 월급 · 환생석 +1" (결정 32). 글자는 제안이에요.</summary>
        public static string AchievementFloat(AchievementRow row) => $"업적 · {row.Name} · 환생석 +{row.Stones}";

        /// <summary>천 단위 쉼표.</summary>
        public static string Number(long value) => value.ToString("N0", CultureInfo.InvariantCulture);

        private static readonly string[] s_homes = { "알뜰한 집", "소박한 집", "포근한 집", "여유로운 집", "넉넉한 집" };

        /// <summary>
        /// 장소 값 범위예요 (게시판 20). 단위는 큰 값을 따라 하나만 써서 좁은 버튼에 들어가요: "0.5~2.4만원", 둘 다 1만 원
        /// 아래면 "800~4,800원"이에요. 적힌 값이 같으면 하나만 써요.
        /// </summary>
        public static string PriceRange(int min, int max)
        {
            bool inMan = max >= Man;
            string low = inMan ? InMan(Math.Max(min, Man / 10)) : Number(min); // "0만"이 되지 않게 0.1만부터예요
            string high = inMan ? InMan(max) : Number(max);
            return (low == high ? high : $"{low}~{high}") + (inMan ? "만원" : "원");
        }

        private const int Man = 10000;

        private static string InMan(int value) =>
            (value / (double)Man).ToString("0.#", CultureInfo.InvariantCulture);

        /// <summary>"포근한 집" (형편 0~4의 이름, 결정 331). 번호는 화면에 보이지 않아요.</summary>
        public static string Tier(int tier) => s_homes[tier];

        /// <summary>
        /// 꺼 둔 시간 글자: "2시간 5분", "1시간", "5분", "40초". 1분이 넘으면 초는 버리고, 1분 아래만 초로 써요
        /// (구현계획_오프라인 Task 3, 자릿수는 제안).
        /// </summary>
        public static string Duration(long millis)
        {
            long seconds = Math.Max(0L, millis) / 1000L;
            long hours = seconds / 3600L;
            long minutes = seconds % 3600L / 60L;
            if (hours > 0)
            {
                return minutes > 0 ? $"{hours}시간 {minutes}분" : $"{hours}시간";
            }

            return minutes > 0 ? $"{minutes}분" : $"{seconds}초";
        }

        /// <summary>
        /// 꺼 둔 진행이 멈춘 까닭 한 줄이에요 (O5). 시간을 다 쓴 경우는 따로 알릴 일이 없어서 빈 글자예요.
        /// 가족 사건 같은 팝업은 제안 문구예요.
        /// </summary>
        public static string OfflineStopText(OfflineStop stop, string name = "")
        {
            switch (stop)
            {
                case OfflineStop.StageStep:
                    return name.Length > 0 ? $"{name}에서 멈췄어요" : "할 일이 기다리고 있어요";
                case OfflineStop.NeedsChoice: return "고를 차례예요";
                case OfflineStop.Hospital: return (name.Length > 0 ? name : "입원") + "했어요"; // 게시판 83-1
                case OfflineStop.Popup: return "확인할 일이 기다리고 있어요";
                case OfflineStop.SpanEnded: return "기간이 끝났어요";
                default: return string.Empty;
            }
        }

        /// <summary>꺼 둔 진행이 멈춘 직장 화면 이름이에요 (게시판 79).</summary>
        public static string StageName(WorkStep step)
        {
            switch (step)
            {
                case WorkStep.Ending: return "엔딩";
                case WorkStep.OldAge: return "노후 계획";
                case WorkStep.Inbox: return "업무함 정리";
                case WorkStep.Exam: return "승진 시험";
                case WorkStep.Track: return "트랙 선택";
                case WorkStep.Servers: return "서버 증설";
                case WorkStep.TransferOffer: return "이직 제안";
                case WorkStep.YearEnd: return "연말 결산";
                default: return string.Empty;
            }
        }

        /// <summary>꺼 둔 진행이 멈춘 취업·대학 화면 이름이에요 (게시판 79).</summary>
        public static string StageName(ShopStep step)
        {
            switch (step)
            {
                case ShopStep.Inbox: return "업무함 정리";
                case ShopStep.YearEnd: return "장사 결산";
                case ShopStep.Ending: return "엔딩";
                case ShopStep.OldAge: return "노후 계획";
                case ShopStep.LossCard: return "적자 대책";
                default: return string.Empty;
            }
        }

        public static string StageName(JobStep job, CampusStep campus)
        {
            switch (job)
            {
                case JobStep.PickCareer: return "진로 고르기";
                case JobStep.OpenSeason:
                case JobStep.CompanyPick: return "회사 지원";
                case JobStep.Join: return "입사";
                case JobStep.ShopPick: return "가게 고르기";
                default:
                    return campus == CampusStep.TermBill ? "등록금"
                        : campus == CampusStep.LeaveOffer ? "휴학 정하기" : string.Empty;
            }
        }

        /// <summary>"12분 34초".</summary>
        public static string PlayTime(float seconds)
        {
            int total = Mathf.Max(0, Mathf.RoundToInt(seconds));
            return $"{total / 60}분 {total % 60}초";
        }

        /// <summary>
        /// 마을 날짜 줄 "3월 12일 · 1학기 · 저녁" (하루 흐름 ★1, 결정 396). 칸 안 날 번호는 칸 범위 안으로 맞춰요.
        /// </summary>
        public static string SlotDate(int slotInYear, int dayInSlot, SkyPhase phase)
        {
            int day = Mathf.Clamp(dayInSlot, 0, GameCalendar.DaysIn(slotInYear) - 1);
            return WithPhase($"{GameCalendar.Text(slotInYear, day)} · {s_terms[slotInYear]}", phase);
        }

        /// <summary>
        /// 직장 단계의 마을 날짜 줄 "7월 25일 · 여름 · 밤" (직장 뼈대 설계 3-1, 결정 396). 칸 안 날 번호는 칸 범위 안으로 맞춰요.
        /// </summary>
        public static string WorkDate(int slotInYear, int dayInSlot, SkyPhase phase)
        {
            int day = Mathf.Clamp(dayInSlot, 0, GameCalendar.DaysIn(slotInYear) - 1);
            return WithPhase($"{GameCalendar.Text(slotInYear, day)} · {WorkTerm(slotInYear)}", phase);
        }

        /// <summary>한 해짜리 기간의 날짜 줄 "9월 1일 · 어학연수 중 · 낮" (하루 흐름 R3, 결정 396).</summary>
        public static string SpanDate(int dayInSpan, LeaveKind kind, SkyPhase phase)
        {
            int day = Mathf.Clamp(dayInSpan, 0, SpanLoop.DaysInSpan - 1);
            return WithPhase($"{SpanLoop.DateOf(day)} · {SpanName(kind)}", phase);
        }

        private static string WithPhase(string date, SkyPhase phase) => $"{date} · {TimeOfDay.PhaseName(phase)}";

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

        /// <summary>아래 한 줄 안내 "문제집 풀기 하는 중 · 37일 남음". 예약한 다음 일은 초록 띠가 알려 줘요 (게시판 63).</summary>
        public static string Doing(string title, int daysLeft) => During(DoingPhrase(title, null), daysLeft);

        /// <summary>
        /// 지금 하는 일 문구. 입원은 "입원 중", 번아웃 휴직은 "휴직 중", 강제 휴식(rest)은 "푹 쉬는 중",
        /// 놀러가는 곳은 "{title}에서 노는 중", 육아 칸은 "육아 중", 계절학기는 "계절학기 듣는 중", "-기"로 끝나는 일은
        /// "-는 중", 그 밖에는 "{title} 하는 중".
        /// </summary>
        public static string DoingPhrase(string title, string categoryKey)
        {
            switch (categoryKey)
            {
                case "hospital": return "입원 중";
                case LeaveKey: return "휴직 중";
                case "rest": return "푹 쉬는 중";
                case ParentingKey: return "육아 중";
                case TripKey: return $"{title} 여행 중";
                default: return TitlePhrase(title);
            }
        }

        private static string TitlePhrase(string title)
        {
            if (Outings.IsVenueTitle(title))
            {
                return $"{title}에서 노는 중";
            }

            return title == UniversityRules.SeasonalTitle ? $"{title} 듣는 중" : Verb(title);
        }

        // "집에서 쉬기 하는 중"은 어색해요 (게시판 시뮬레이터 확인). "-기"를 떼고 "-는 중", ㄹ 받침은 떨어져요 (놀기 → 노는 중).
        private static string Verb(string title)
        {
            if (title == null || title.Length < 2 || title[title.Length - 1] != '기')
            {
                return $"{title} 하는 중";
            }

            char stem = title[title.Length - 2];
            bool rieul = stem >= '가' && stem <= '힣' && (stem - '가') % 28 == 8;
            return $"{title.Substring(0, title.Length - 2)}{(char)(rieul ? stem - 8 : stem)}는 중";
        }

        /// <summary>
        /// 방학 칸(여름방학·겨울방학, 결정 312·387)의 지금 하는 일 문구. 집이면 "방학 · 집에서 쉬는 중", 다른 곳이면 "방학 · {doing}".
        /// </summary>
        public static string VacationPhrase(string doing, bool atHome) =>
            atHome ? "방학 · 집에서 쉬는 중" : "방학 · " + doing;

        /// <summary>방학 칸 문구를 장소로 골라요. 회사(Place.Work)는 방학이 없어 doing 그대로예요 (취업 R5).</summary>
        public static string VacationPhrase(string doing, Place place) =>
            place == Place.Work ? doing : VacationPhrase(doing, place == Place.Home);

        /// <summary>
        /// 칸의 지금 하는 일 문구. 방학 칸이면 방학 문구를 쓰지만, 직장(working)에는 방학이 없어 doing 그대로예요.
        /// </summary>
        public static string SlotPhrase(string doing, Place place, bool vacation, bool working) =>
            vacation && !working ? VacationPhrase(doing, place) : doing;

        /// <summary>
        /// "입원 중 · 12일 남음" 모양. 마디(" · "로 나뉜 덩어리)는 줄바꿈 금지(TMP nobr)라
        /// "남음"처럼 낱말 한가운데서 줄이 갈라지지 않아요 (결정 526·574). 아래 안내 줄 말고는 쓰지 않아요.
        /// </summary>
        public static string During(string doing, int daysLeft) => NoBreak($"{doing} · {daysLeft}일 남음");

        /// <summary>" · "로 나뉜 마디마다 줄바꿈 금지(TMP nobr)를 씌워요. 마디 사이 " · "에서는 줄이 바뀔 수 있어요.</summary>
        public static string NoBreak(string text) => "<nobr>" + text.Replace(" · ", "</nobr> <nobr>· ") + "</nobr>";

        /// <summary>수업 중 말풍선 버튼 글자 "언어!" (하루 흐름 ★3).</summary>
        public static string BubbleLabel(GaugeType type) => GaugeName(type) + "!";

        /// <summary>말풍선을 눌렀을 때 떠오르는 글자 "+1 언어".</summary>
        public static string BubbleClaim(GaugeType type) => "+1 " + GaugeName(type);

        /// <summary>직장 사건 말풍선에 쓰는 글자 (구현계획_직장말풍선 Task 4).</summary>
        public static string WorkEventLabel(WorkEventKind kind)
        {
            switch (kind)
            {
                case WorkEventKind.ForcedOvertime: return "야근 요청!";
                case WorkEventKind.DeadlineOvertime: return "마감 임박!";
                case WorkEventKind.StockRumor: return "급등 소문!"; // 구현계획_돈메뉴 M10
                case WorkEventKind.TeamResignation: return "사직서 도착!"; // 구현계획_팀부서장비 T7
                case WorkEventKind.ColleagueFavor: return "동료의 부탁!"; // 게시판 74
                case WorkEventKind.GroupGuests: return "단체 손님!"; // 결정 700
                case WorkEventKind.SupplyPrice: return "재료값 오름!";
                case WorkEventKind.PartTimer: return "알바 지원!";
                default: return "서버 장애!";
            }
        }

        /// <summary>업무함에서 쓰는 일 이름이에요 ("야근 요청").</summary>
        public static string WorkEventName(WorkEventKind kind) => WorkEventLabel(kind).TrimEnd('!');

        /// <summary>업무함 버튼 글자 ("3월 4일 · 야근 요청"). 날짜를 모르는 예전 세이브의 일은 이름만이에요.</summary>
        public static string InboxItemLabel(InboxItem item) => item.Day == WorkEvents.UnknownDay
            ? WorkEventName(item.Kind) : $"{GameCalendar.Text(item.Day)} · {WorkEventName(item.Kind)}";

        /// <summary>
        /// 사건을 놓쳤을 때 떠오르는 글자 ("업무함 +1 · 야근 요청", 결정 580). 소문은 업무함에 넣지 않아요 (M10). 문구는 제안이에요.
        /// </summary>
        public static string WorkEventMissed(WorkEventKind kind) =>
            kind == WorkEventKind.StockRumor ? "소문은 흘려들었어요" : "업무함 +1 · " + WorkEventName(kind);

        /// <summary>사는 곳 이름 (구현계획_주거 H1·H10, 글자는 제안).</summary>
        public static string HomeStageName(HomeStage stage)
        {
            switch (stage)
            {
                case HomeStage.Parents: return "본가";
                case HomeStage.OneRoom: return "원룸 월세";
                case HomeStage.Officetel: return "오피스텔";
                case HomeStage.Jeonse: return "전세";
                default: return "내 집";
            }
        }

        /// <summary>가구 이름이에요 (결정 231).</summary>
        public static string FurnitureName(Furniture item) =>
            item == Furniture.Bed ? "침대" : item == Furniture.Sofa ? "소파" : "조명";

        /// <summary>
        /// 사는 곳의 효과 글자: 본가는 "체력 −1/달", 쉬기 회복이 있으면 "쉬기 회복 +5%", 없으면 빈 글자예요
        /// (결정 456·464, 구현계획_주거 H10).
        /// </summary>
        public static string HomeEffect(HomeStage stage)
        {
            if (stage == HomeStage.Parents)
            {
                return $"체력 {Signed(HousingRules.ParentsStaminaPerMonth)}/달";
            }

            int bonus = HousingRules.RestBonusPercent[(int)stage];
            return bonus > 0 ? $"쉬기 회복 {Signed(bonus)}%" : string.Empty;
        }

        /// <summary>
        /// 돈 칩 글자 하나에 이어 붙이는 주거 쪽지 글자 수의 위 한계예요. 이보다 길어지면 나머지는 다음 글자로 미뤄요
        /// (가장 작은 화면에 한 줄로 들어가는 길이, ScreenFitTests.HousingFloatFits, 최종 리뷰 M-6).
        /// </summary>
        public const int NoteFloatChars = 36;

        /// <summary>주거 쪽지를 돈 칩에 띄울 글자로 바꿔요. grade는 바뀐 뒤 신용 등급이에요 (구현계획_주거 H12, 글자는 제안).</summary>
        public static string HousingNoteText(HousingNote note, int grade)
        {
            switch (note)
            {
                case HousingNote.Nag: return $"부모님 잔소리… 멘탈 {Signed(HousingRules.NagMental)}";
                case HousingNote.SubsidyEnded: return "청년월세 지원이 끝났어요";
                case HousingNote.CreditDown: return $"신용 {grade}등급으로 내려갔어요";
                case HousingNote.CreditUp: return $"신용 {grade}등급으로 올랐어요";
                case HousingNote.LoanPaidOff: return "대출을 다 갚았어요";
                default: return string.Empty;
            }
        }

        /// <summary>배우자 직업 이름이에요 ("개발자", "회사원"). 결혼 전이면 빈 글자예요 (구현계획_가족 Task 3, 글자는 제안).</summary>
        public static string SpouseJobName(SpouseJob job)
        {
            foreach (CareerInfo info in CareerTable.All)
            {
                if (info.Spouse == job)
                {
                    return info.Name;
                }
            }

            return string.Empty;
        }

        /// <summary>[가족] 메뉴 첫 줄의 관계 글자예요 (구현계획_가족 Task 3, 글자는 제안).</summary>
        public static string RelationText(FamilyLedger family)
        {
            switch (family.Relation)
            {
                case Relation.Dating: return family.Office ? "연애 중 · 사내 연애" : "연애 중";
                case Relation.Married: return $"결혼 · 배우자 {SpouseJobName(family.Spouse)}";
                case Relation.Unmarried: return "비혼";
                default: return "혼자예요";
            }
        }

        /// <summary>연애 쪽지 카드 글자예요 (결정 436·471, 인생 초안 4-6). 쪽지가 없으면 빈 글자예요.</summary>
        public static string FamilyNoteText(FamilyNote note)
        {
            string met = $"멘탈 {Signed(FamilyRules.MetMental)}";
            string broke = $"멘탈 {Signed(FamilyRules.BreakupMental)}";
            switch (note)
            {
                case FamilyNote.Met: return $"연애를 시작했어요 · {met}";
                case FamilyNote.MetOffice: return $"사내 연애를 시작했어요 · {met}";
                case FamilyNote.BrokeUp: return $"헤어졌어요 · {broke}";
                case FamilyNote.BrokeUpOffice:
                    return $"헤어졌어요 · {broke} · 다음 석 달 실적 {Signed(FamilyRules.OfficeBreakupPerformancePercent)}%";
                default: return string.Empty;
            }
        }

        /// <summary>
        /// 자녀 나이 장면(8·17·20세)의 돈 칩 글자예요: "하늘이 초등학교에 들어갔어요" (결정 480, 구현계획_가족 F10, 글자는
        /// 제안). 그 밖의 나이는 "하늘이 N세가 됐어요"예요.
        /// </summary>
        public static string ChildAgeText(string name, int age)
        {
            switch (age)
            {
                case 8: return $"{Subject(name)} 초등학교에 들어갔어요";
                case 17: return $"{Subject(name)} 고등학생이 됐어요";
                case 20: return $"{Subject(name)} 스무 살이 됐어요";
                default: return $"{Subject(name)} {age}세가 됐어요";
            }
        }

        /// <summary>헤어질 위기에 붙잡았어요 (게시판 3-3-2).</summary>
        public static string CrisisHeldText(string name) => $"{name}님과 다시 가까워졌어요";

        /// <summary>답하지 않은 만남은 사귀는 중이 돼요 (E-08).</summary>
        public static string MetKeptText(string name) => $"{name}님과 사귀고 있어요";

        /// <summary>자녀가 30세에 결혼해 손주 이벤트가 열린 돈 칩 글자예요 (결정 447, 구현계획_가족 F18, 글자는 제안).</summary>
        public static string GrandchildText(string name) => $"{Subject(name)} 결혼했어요 · 손주 이벤트가 열렸어요";

        /// <summary>노후 묶음 동안의 자녀 소식이에요. 나이를 적지 않아요.</summary>
        public static string ChildGrewText(string name) => $"{Subject(name)} 인생의 새 단계에 들어섰어요";

        /// <summary>어른 자녀가 노후에 한 번 보태 주는 돈이에요 (게시판 77).</summary>
        public static string ChildHelpText(string name) =>
            $"{Subject(name)} {Number(RetirementRules.ChildHelp)}원을 보태 줘요";

        private static readonly string[] s_endings =
        {
            "투자의 신", "대표", "CTO", "연구소장", "국장", "우리 동네 브랜드", "파이어족", "정년퇴직", "행복한 노후", "조기 종료",
        };

        // 엔딩마다 설명 한 줄이에요 (s_endings 차례). 행복한 노후·조기 종료는 카드 없이 정산해요.
        private static readonly string[] s_endingNotes =
        {
            "투자로 큰 부를 이뤘어요", "회사의 대표가 됐어요", "기술 책임자가 됐어요", "연구소를 이끌게 됐어요",
            "나랏일을 이끄는 국장이 됐어요", "동네에서 모르는 사람이 없는 가게가 됐어요",
            "일찍 은퇴할 돈을 모았어요", "한 회사에서 정년을 맞았어요", "건강하고 평온하게 노후를 보냈어요", "인생이 일찍 끝났어요",
        };

        private static readonly string[] s_activities = { "건강 관리", "취미", "손주", "집 쉬기" };

        /// <summary>엔딩 이름 (결정 8·31·147).</summary>
        public static string EndingName(EndingKind kind) => s_endings[(int)kind];

        /// <summary>엔딩 카드의 설명 한 줄.</summary>
        public static string EndingNote(EndingKind kind) => s_endingNotes[(int)kind];

        /// <summary>마무리 화면의 정산 줄이에요: 받은 뱃지와 환생석 (구현계획_엔딩대물림 G12).</summary>
        public static string SettlementLines(SettlementResult result)
        {
            string badges = result.Badges.Count > 0 ? string.Join(", ", result.Badges.Select(EndingName)) : "없음";
            string doubled = result.Doubled ? $" (가장 낮은 집이라 {LegacyRules.PoorStartFactor}배)" : string.Empty;
            return $"받은 뱃지 · {badges}\n환생석 +{result.Stones}{doubled}";
        }

        /// <summary>앨범의 가족 글자예요 (글자는 제안).</summary>
        public static string AlbumFamily(Relation relation, int children)
        {
            string text = relation == Relation.Married ? "결혼" : relation == Relation.Unmarried ? "비혼"
                : relation == Relation.Dating ? "연애 중" : "미혼";
            return children > 0 ? $"{text} · 자녀 {children}명" : text;
        }

        /// <summary>앨범 한 칸이에요: 이름·나이·엔딩, 직급·순자산·가족·플레이 시간.</summary>
        public static string AlbumText(AlbumEntry entry)
        {
            bool ended = Enum.TryParse(entry.ending, out EndingKind kind);
            string rank = string.IsNullOrEmpty(entry.rank) ? "직급 없음" : entry.rank;
            string ending = ended ? EndingName(kind) : "평범한 삶";
            string rankPart = rank == ending ? string.Empty : rank + " · "; // "대표" 엔딩은 직급과 같은 말이에요 (게시판 83-8)
            return $"{entry.name} · {entry.age}세 · {ending}\n"
                + $"{rankPart}{Money(entry.net_worth)} · {entry.family} · {PlayTime(entry.play_seconds)}";
        }

        /// <summary>노후 카드의 일 이름 (결정 440).</summary>
        public static string ActivityName(RetireActivity activity) => s_activities[(int)activity];

        /// <summary>월급날 글자 뒤에 붙는 부모급여예요: " · 부모급여 +₩1,000,000". 0이면 빈 글자예요 (결정 437).</summary>
        public static string BenefitFloat(int benefit) => benefit > 0 ? " · 부모급여 " + PayFloat(benefit) : string.Empty;

        /// <summary>육아 칸의 지금 하는 일 계열이에요 ("육아 중", 결정 472).</summary>
        public const string ParentingKey = "parenting";

        // 이름 뒤 주격 조사: 받침이 있으면 "이", 없으면 "가"예요 (한글 음절이 아니면 "가").
        internal static string Subject(string name)
        {
            return name + (Batchim(name) ? "이" : "가");
        }

        /// <summary>받침에 따라 "○○와"·"○○과"예요.</summary>
        internal static string With(string name) => name + (Batchim(name) ? "과" : "와");

        private static bool Batchim(string name)
        {
            char last = name[name.Length - 1];
            return last >= '가' && last <= '힣' && (last - '가') % 28 != 0;
        }

        /// <summary>취미 이름 (카드 버튼에 쓰는 짧은 이름).</summary>
        public static string HobbyName(string hobbyId)
        {
            switch (hobbyId)
            {
                case WorkSession.HobbyExerciseId: return "운동";
                case WorkSession.HobbyInstrumentId: return "악기";
                default: return "독서";
            }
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
