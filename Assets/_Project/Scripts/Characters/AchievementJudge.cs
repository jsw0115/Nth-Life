using System;
using System.Collections.Generic;
using System.Linq;
using NthLife.Life;

namespace NthLife.Characters
{
    /// <summary>
    /// 업적 조건을 읽어 지금 채운 업적 번호를 돌려줘요 (결정 6, 32, 콘텐츠 목록 4장). 이미 받았는지는 보지 않아요 —
    /// 한 번만 주는 일은 <see cref="AchievementBook.Grant"/>가 해요. 상태를 바꾸지 않는 순수 판정이에요.
    /// </summary>
    public static class AchievementJudge
    {
        /// <summary>누적 야근 횟수 조건 (회사의 등불).</summary>
        public const int OvertimeGoal = 50;

        /// <summary>주말 출근을 이어 간 주 수 조건 (월화수목금금금).</summary>
        public const int WeekendWeekGoal = 4;

        /// <summary>승진 단계 조건 (칼퇴의 신).</summary>
        public const int KaltoeLevel = 3;

        /// <summary>쌓은 워라밸 포인트 조건 (워라밸).</summary>
        public const int LifePointsGoal = 10;

        /// <summary>연속 출석일 조건 (개근상).</summary>
        public const int AttendanceGoal = 30;

        /// <summary>수능 최고 등급 (수능 S).</summary>
        public const string SuneungTopGrade = "S";

        /// <summary>"엔딩 수집가"가 모으는 엔딩 이름이에요. 새 직업의 정점은 안 넣어요 (결정 656).</summary>
        public static readonly string[] CollectorEndings =
        {
            nameof(EndingKind.InvestGod), nameof(EndingKind.Ceo), nameof(EndingKind.Cto), nameof(EndingKind.Fire),
            nameof(EndingKind.FullRetirement), nameof(EndingKind.HappyOld), nameof(EndingKind.EarlyEnd),
        };

        /// <summary>학교 사건 업적에 필요한 수예요. 초안 (게시판 34).</summary>
        public const int SchoolEventGoal = 5;

        /// <summary>인생 정산에서 채운 업적이에요 (ACH-14·17). badges는 정산을 마친 계정의 뱃지예요.</summary>
        public static IReadOnlyList<string> LifeEnd(List<string> badges, int age)
        {
            var met = new List<string>();
            Check(met, Array.TrueForAll(CollectorEndings, badges.Contains),
                AchievementTable.EndingCollector);
            Check(met, age >= RetirementRules.EndAge, AchievementTable.Centenarian);
            return met;
        }

        /// <summary>직장 세션에서 채운 업적이에요 (ACH-01·02·03·04·05·06·08·12·13·15·16). 표 순서대로 돌려줘요.</summary>
        public static IReadOnlyList<string> Work(WorkSession work)
        {
            if (work == null)
            {
                throw new ArgumentNullException(nameof(work));
            }

            var met = new List<string>();
            Check(met, work.OvertimeCount >= OvertimeGoal, AchievementTable.CompanyLamp);
            Check(met, work.WeekendWeekStreak >= WeekendWeekGoal, AchievementTable.WeekendStreak);
            Check(met, work.Level >= KaltoeLevel && work.ForcedAccepted == 0, AchievementTable.KaltoeGod);
            Check(met, work.DaysOffLeft == 0, AchievementTable.LeaveMaster);
            Check(met, work.PayCount >= 1, AchievementTable.FirstPay);
            Check(met, work.Level >= 2, AchievementTable.FirstPromotion);
            Check(met, work.Loan.Borrowed > 0 && work.Loan.Balance == 0, AchievementTable.DebtFree);
            Check(met, work.LifePointsEarned >= LifePointsGoal, AchievementTable.WorkLifeBalance);
            Check(met, work.CompanyChanges >= 1, AchievementTable.FirstTransfer);
            Check(met, work.IsDeveloper && (work.App == AppState.Hit || work.App == AppState.Flop),
                AchievementTable.FirstDeploy);
            Check(met, work.OutagesHandled >= 1, AchievementTable.FirstOutage);
            return met;
        }

        /// <summary>
        /// 돈 세션에서 채운 업적이에요 (ACH-07·09). 지금 가진 주식과 집을 봐서, 다 팔면 판정에서 빠져요.
        /// </summary>
        public static IReadOnlyList<string> Money(FinanceSession finance)
        {
            if (finance == null)
            {
                throw new ArgumentNullException(nameof(finance));
            }

            var met = new List<string>();
            Check(met, HasStock(finance.Market), AchievementTable.FirstStock);
            Check(met, finance.Housing.Stage == HomeStage.Owned, AchievementTable.OwnHome);
            return met;
        }

        /// <summary>수능 등급으로 채운 업적이에요 (ACH-10). S 등급이면 수능 S예요.</summary>
        public static IReadOnlyList<string> Suneung(string grade)
        {
            var met = new List<string>();
            Check(met, grade == SuneungTopGrade, AchievementTable.SuneungS);
            return met;
        }

        /// <summary>학교 생활로 채운 업적이에요 (ACH-19·20). 학기는 고교의 1학기·2학기 칸이에요.</summary>
        public static IReadOnlyList<string> School(int events, IReadOnlyList<SlotRecord> history, int highSchoolSlots)
        {
            var met = new List<string>();
            Check(met, events >= SchoolEventGoal, AchievementTable.SchoolStar);
            Check(met, history.Any(record => IsAttendedTerm(record, highSchoolSlots)), AchievementTable.TermAttendance);
            return met;
        }

        private static bool IsAttendedTerm(SlotRecord record, int highSchoolSlots) =>
            record.SlotIndex < highSchoolSlots && record.SlotIndex % GameCalendar.SlotsPerYear is 0 or 2
            && !SchoolLifeSession.IsForcedLabel(record.Label);

        /// <summary>연속 출석일로 채운 업적이에요 (ACH-11). 30일 이상이면 개근상이에요.</summary>
        public static IReadOnlyList<string> Attendance(int streak)
        {
            var met = new List<string>();
            Check(met, streak >= AttendanceGoal, AchievementTable.PerfectAttendance);
            return met;
        }

        private static bool HasStock(StockMarket market)
        {
            for (var i = 0; i < FinanceRules.StockCount; i++)
            {
                if (market.Shares(i) > 0)
                {
                    return true;
                }
            }

            return false;
        }

        private static void Check(List<string> met, bool reached, string id)
        {
            if (reached)
            {
                met.Add(id);
            }
        }
    }
}
