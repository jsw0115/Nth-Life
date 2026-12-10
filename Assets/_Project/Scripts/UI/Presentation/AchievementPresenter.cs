using System.Collections.Generic;
using NthLife.Characters;
using NthLife.DataModels;

namespace NthLife.UI
{
    /// <summary>업적 목록의 한 줄이에요 (SCR-22).</summary>
    public sealed class AchievementLine
    {
        /// <summary>업적 이름.</summary>
        public string Name;

        /// <summary>달성 조건.</summary>
        public string Condition;

        /// <summary>받는 보상 ("환생석 5 · 칭호").</summary>
        public string Reward;

        /// <summary>이미 받았는지.</summary>
        public bool Done;

        /// <summary>아직 켜지지 않은 업적인지 (켜 주는 작업 단위가 정해져 있어요).</summary>
        public bool Locked;
    }

    /// <summary>업적·출석 화면(SCR-22)에 보여 줄 값이에요. 칭호 칩은 Task 5에서 더해요.</summary>
    public sealed class AchievementScreenData
    {
        /// <summary>출석 줄 ("연속 출석 3일 · 보너스까지 4일").</summary>
        public string Attendance;

        /// <summary>가진 환생석 줄.</summary>
        public string Stones;

        /// <summary>가진 칭호 줄. 없으면 "아직 없어요"예요.</summary>
        public string Titles;

        /// <summary>업적 18줄.</summary>
        public List<AchievementLine> Lines = new List<AchievementLine>();
    }

    /// <summary>
    /// 업적·출석 화면에 보여 줄 값을 만들어요 (구현계획_출석업적 Task 4, 결정 6·32). 값은 읽기만 해요.
    /// </summary>
    public static class AchievementPresenter
    {
        /// <summary>칭호가 하나도 없을 때의 글 (제안 문구).</summary>
        public const string NoTitles = "아직 없어요";

        /// <summary>계정의 출석·환생석·칭호·업적 18줄이에요.</summary>
        public static AchievementScreenData Screen(AccountData account)
        {
            var attendance = new Attendance(account);
            var book = new AchievementBook(account);
            var data = new AchievementScreenData
            {
                Attendance = $"연속 출석 {attendance.Streak}일 · 보너스까지 {attendance.DaysToBonus}일",
                Stones = $"환생석 {account.rebirth_stones}개", // 문구는 제안
                Titles = book.Titles.Count == 0 ? NoTitles : string.Join(" · ", book.Titles),
            };
            foreach (AchievementRow row in AchievementTable.All)
            {
                data.Lines.Add(Line(row, book.Has(row.Id)));
            }

            return data;
        }

        private static AchievementLine Line(AchievementRow row, bool done)
        {
            string reward = row.Title != null ? $"환생석 {row.Stones} · 칭호" : $"환생석 {row.Stones}";
            return new AchievementLine
            {
                Name = row.Name,
                Condition = row.Condition,
                Reward = reward,
                Done = done,
                Locked = row.TurnedOnBy != null,
            };
        }
    }
}
