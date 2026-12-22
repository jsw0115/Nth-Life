using System;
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
    }

    /// <summary>가진 칭호 칩 하나예요 (결정 381). 누르면 달고, 단 칭호를 누르면 벗어요.</summary>
    public sealed class TitleChip
    {
        /// <summary>칭호 이름.</summary>
        public string Name;

        /// <summary>지금 달고 있는지.</summary>
        public bool Worn;

        /// <summary>눌렀을 때 (없으면 null).</summary>
        public Action Tap;
    }

    /// <summary>업적·출석 화면(SCR-22)에 보여 줄 값이에요.</summary>
    public sealed class AchievementScreenData
    {
        /// <summary>출석 줄 ("연속 출석 3일 · 보너스까지 4일").</summary>
        public string Attendance;

        /// <summary>가진 환생석 줄.</summary>
        public string Stones;

        /// <summary>가진 칭호 줄. 없으면 "아직 없어요"예요.</summary>
        public string Titles;

        /// <summary>가진 칭호 칩. 칭호가 없으면 비어 있고 그때는 <see cref="Titles"/>가 "아직 없어요"예요.</summary>
        public List<TitleChip> TitleChips = new List<TitleChip>();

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

        /// <summary>계정의 출석·환생석·칭호·업적 18줄이에요. 칭호 칩을 눌러도 아무 일도 없어요.</summary>
        public static AchievementScreenData Screen(AccountData account) => Screen(account, null);

        /// <summary>
        /// 계정의 출석·환생석·칭호·업적 18줄이에요. 칭호 칩을 누르면 tapTitle(칭호 이름)을 불러요 (결정 381).
        /// </summary>
        public static AchievementScreenData Screen(AccountData account, Action<string> tapTitle)
        {
            var attendance = new Attendance(account);
            var book = new AchievementBook(account);
            var data = new AchievementScreenData
            {
                Attendance = $"연속 출석 {attendance.Streak}일 · 보너스까지 {attendance.DaysToBonus}일",
                Stones = $"환생석 {account.rebirth_stones}개", // 문구는 제안
                Titles = book.Titles.Count == 0 ? NoTitles : string.Join(" · ", book.Titles),
            };
            foreach (string title in book.Titles)
            {
                data.TitleChips.Add(Chip(title, title == book.WornTitle, tapTitle));
            }

            AddLines(data, book);
            return data;
        }

        private static void AddLines(AchievementScreenData data, AchievementBook book)
        {
            foreach (AchievementRow row in AchievementTable.All)
            {
                if (row.TurnedOnBy == null || book.Has(row.Id)) // 아직 안 켜진 업적은 숨겨요 (게시판 33)
                {
                    data.Lines.Add(Line(row, book.Has(row.Id)));
                }
            }
        }

        private static TitleChip Chip(string name, bool worn, Action<string> tapTitle)
        {
            return new TitleChip { Name = name, Worn = worn, Tap = () => tapTitle?.Invoke(name) };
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
            };
        }
    }
}
