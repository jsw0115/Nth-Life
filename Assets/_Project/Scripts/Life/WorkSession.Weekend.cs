using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using NthLife.DataModels;
using NthLife.Gauges;

namespace NthLife.Life
{
    /// <summary>주말 출근이 막힌 까닭이에요 (구현계획_주말출근 Task 2, 결정 376). None이면 출근할 수 있어요.</summary>
    public enum WeekendBlock
    {
        /// <summary>막히지 않았어요.</summary>
        None,
        /// <summary>주말(토·일)이 아니에요.</summary>
        NotWeekend,
        /// <summary>이 날은 이미 출근했어요 (실제 토·일 하루에 한 번).</summary>
        DoneToday,
        /// <summary>휴직 중이에요.</summary>
        OnLeave,
        /// <summary>일하는 중이 아니에요 (사직한 뒤, 정년 뒤, 아직 입사 전).</summary>
        NotWorking,
    }

    /// <summary>
    /// 직장 단계의 주말 출근 쪽이에요 (구현계획_주말출근 Task 2, 결정 133·347·376, 인생 초안 3-5).
    /// 실제 토·일에 누르면 바로 적용해요 (게임 칸을 쓰지 않아요). 수당(토큰)은 이직·재입사를 해도 이어져요.
    /// 날짜는 부르는 쪽이 넘겨요 (기기 날짜는 IClock 몫이라 이 클래스는 시계를 읽지 않아요).
    /// </summary>
    public sealed partial class WorkSession
    {
        private readonly HashSet<DateTime> _weekendDays = new HashSet<DateTime>();

        /// <summary>모은 주말 수당(토큰)이에요. 주말 출근 1회에 1개, 아이템으로 바꾸면 줄어요.</summary>
        public int WeekendTokenCount { get; private set; }

        /// <summary>지금까지 주말에 출근한 횟수예요.</summary>
        public int WeekendWorkTotal { get; private set; }

        /// <summary>
        /// 마지막으로 출근 처리된 날짜예요 (날짜만). 기기 시계를 되돌리면 더 이른 날짜일 수 있어요. 아직 없으면 null이에요.
        /// 하루 한 번 판정은 날짜 기록 전체를 쓰는 WorkedWeekendOn이 해요 (결정 420).
        /// </summary>
        public DateTime? LastWeekendWork { get; private set; }

        /// <summary>
        /// 주말 출근을 이어 한 주(월~일) 수예요. 바로 앞 주에 이어 출근하면 1 늘고, 같은 주는 그대로, 한 주라도 건너뛰면 1부터예요
        /// (업적 월화수목금금금, 결정 32).
        /// </summary>
        public int WeekendWeekStreak { get; private set; }

        /// <summary>그 날짜에 주말 출근을 이미 했는지 봐요. 출근한 날짜를 모두 기억해요 (결정 420).</summary>
        public bool WorkedWeekendOn(DateTime day) => _weekendDays.Contains(day.Date);

        /// <summary>
        /// 그날 주말 출근을 할 수 있는지, 막혔으면 까닭을 돌려줘요. 일하는 중인지 → 휴직 → 주말 → 하루 한 번 순서로 봐요.
        /// 하루 한 번은 출근한 날짜를 모두 기억해서, 시계를 되돌리거나 토·일을 오가도 같은 날은 다시 못 해요 (결정 376·420).
        /// </summary>
        public WeekendBlock WeekendBlockOn(DateTime today, bool onLeave)
        {
            if (!_attached || IsRetired || Resigned)
            {
                return WeekendBlock.NotWorking;
            }

            if (onLeave)
            {
                return WeekendBlock.OnLeave;
            }

            if (!WorkRules.IsWeekend(today))
            {
                return WeekendBlock.NotWeekend;
            }

            return WorkedWeekendOn(today) ? WeekendBlock.DoneToday : WeekendBlock.None;
        }

        /// <summary>
        /// 주말 출근해요. 실적 +2와 수당 1개를 받아요 (인생 초안 3-5). 칸 가중 없이 바로 더해요.
        /// 막혔으면 false를 돌려주고 아무것도 바꾸지 않아요.
        /// </summary>
        public bool WorkWeekend(DateTime today, bool onLeave)
        {
            if (WeekendBlockOn(today, onLeave) != WeekendBlock.None)
            {
                return false;
            }

            AddPerformance(WorkRules.WeekendPerformance);
            WeekendTokenCount += WorkRules.WeekendTokens;
            WeekendWorkTotal++;
            CountWeekendWeek(today.Date);
            LastWeekendWork = today.Date;
            _weekendDays.Add(today.Date);
            return true;
        }

        // 이번 출근이 바로 앞 주에 이어지면 주 수를 늘려요. LastWeekendWork를 덮어쓰기 전에 불러요.
        private void CountWeekendWeek(DateTime day)
        {
            DateTime monday = MondayOf(day);
            DateTime? lastMonday = LastWeekendWork == null ? (DateTime?)null : MondayOf(LastWeekendWork.Value);
            if (lastMonday == monday.AddDays(-7))
            {
                WeekendWeekStreak++;
            }
            else if (lastMonday != monday)
            {
                WeekendWeekStreak = 1;
            }
        }

        // 그 날이 든 주(월~일)의 월요일이에요.
        private static DateTime MondayOf(DateTime day) => day.Date.AddDays(-(((int)day.DayOfWeek + 6) % 7));

        // ---- 저장·불러오기 (구현계획_저장 Task 4a, 결정 382, S15: 날짜는 "yyyy-MM-dd" 글자) ----

        private const string DayFormat = "yyyy-MM-dd";

        private void WeekendToSave(WorkLifeSaveData life)
        {
            life.weekend_days = _weekendDays.OrderBy(day => day)
                .Select(day => day.ToString(DayFormat, CultureInfo.InvariantCulture)).ToList();
            life.weekend_token_count = WeekendTokenCount;
            life.weekend_work_total = WeekendWorkTotal;
            life.last_weekend_work = LastWeekendWork == null
                ? string.Empty : LastWeekendWork.Value.ToString(DayFormat, CultureInfo.InvariantCulture);
            life.weekend_week_streak = WeekendWeekStreak;
        }

        // 출근한 날은 모두 다르고 횟수와 같아요. 마지막 출근은 그 날들 가운데 하나(없으면 빈 글자)이고,
        // 한 번이라도 했으면 주 수가 1 이상이에요.
        private static void CheckWeekendSave(WorkLifeSaveData life)
        {
            bool parsed = TryParseDays(life.weekend_days, out List<DateTime> days);
            bool counts = parsed && life.weekend_token_count >= 0 && life.weekend_week_streak >= 0
                && life.weekend_work_total == days.Count && days.Distinct().Count() == days.Count
                && (days.Count > 0) == (life.weekend_week_streak > 0);
            bool last = counts && (life.last_weekend_work == string.Empty
                ? days.Count == 0
                : TryParseDay(life.last_weekend_work, out DateTime day) && days.Contains(day));
            if (!last)
            {
                throw new ArgumentException("직장 세이브의 주말 출근 값이 맞지 않아요.", nameof(life));
            }
        }

        private void RestoreWeekend(WorkLifeSaveData life)
        {
            TryParseDays(life.weekend_days, out List<DateTime> days);
            days.ForEach(day => _weekendDays.Add(day));
            WeekendTokenCount = life.weekend_token_count;
            WeekendWorkTotal = life.weekend_work_total;
            LastWeekendWork = TryParseDay(life.last_weekend_work, out DateTime last) ? last : (DateTime?)null;
            WeekendWeekStreak = life.weekend_week_streak;
        }

        private static bool TryParseDays(List<string> texts, out List<DateTime> days)
        {
            days = new List<DateTime>();
            foreach (string text in texts ?? new List<string>())
            {
                if (!TryParseDay(text, out DateTime day))
                {
                    return false;
                }

                days.Add(day);
            }

            return texts != null;
        }

        private static bool TryParseDay(string text, out DateTime day) =>
            DateTime.TryParseExact(text, DayFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out day);

        /// <summary>수당이 모자라지 않은지 봐요. 요일과 재직 여부는 보지 않아요 (바꾸기는 아무 날이나 돼요).</summary>
        public bool CanExchange(WeekendItem item) => WeekendTokenCount >= WorkRules.Cost(item);

        /// <summary>
        /// 수당을 아이템으로 바꿔서 쓰는 곳이에요. 수당이 모자라면 false를 돌려주고 아무것도 바꾸지 않아요.
        /// 커피·영양제는 체력, 휴식권은 번아웃 한 단계 내림과 멘탈이에요 (인생 초안 3-5, 결정 133).
        /// </summary>
        public bool Exchange(WeekendItem item)
        {
            if (!CanExchange(item))
            {
                return false;
            }

            ApplyWeekendItem(item);
            WeekendTokenCount -= WorkRules.Cost(item);
            return true;
        }

        /// <summary>번아웃 연속을 1 내려요. 0이면 그대로예요 (휴식권, 인생 초안 3-5).</summary>
        public void EaseBurnout() => BurnoutStreak = Math.Max(0, BurnoutStreak - 1);

        // 아이템 효과예요. 아이템마다 분명히 적어서, 새 아이템이 생기면 여기서 막혀요.
        private void ApplyWeekendItem(WeekendItem item)
        {
            switch (item)
            {
                case WeekendItem.Coffee:
                    WorkRules.AddSurvival(_school, GaugeType.Stamina, WorkRules.CoffeeStamina);
                    break;
                case WeekendItem.Vitamin:
                    WorkRules.AddSurvival(_school, GaugeType.Stamina, WorkRules.VitaminStamina);
                    break;
                case WeekendItem.RestTicket:
                    EaseBurnout();
                    WorkRules.AddSurvival(_school, GaugeType.Mental, WorkRules.RestTicketMental);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(item), item, "알 수 없는 주말 아이템이에요.");
            }
        }
    }
}
