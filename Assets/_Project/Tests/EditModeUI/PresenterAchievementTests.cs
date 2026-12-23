using System.Linq;
using NthLife.Characters;
using NthLife.DataModels;
using NUnit.Framework;

namespace NthLife.UI.Tests
{
    /// <summary>
    /// 업적·출석 화면(SCR-22)에 보여 줄 값과 떠오르는 글자예요 (구현계획_출석업적 Task 4, 결정 6·32).
    /// </summary>
    public sealed class PresenterAchievementTests
    {
        private AccountData _account;

        [SetUp]
        public void SetUp() => _account = new AccountData();

        [Test]
        public void ScreenHasNineteenLinesInOrder()
        {
            AchievementScreenData data = AchievementPresenter.Screen(_account);
            Assert.That(data.Lines.Count, Is.EqualTo(19), "켜지지 않은 업적은 빼요 (게시판 33)");
            Assert.That(data.Lines[0].Name, Is.EqualTo("회사의 등불"));
            Assert.That(data.Lines[0].Condition, Is.EqualTo("누적 야근 50번"));
            Assert.That(data.Lines.Any(l => l.Done), Is.False);
        }

        [Test]
        public void GrantedLineIsDoneAndRewardShowsStonesAndTitle()
        {
            new AchievementBook(_account).Grant(AchievementTable.CompanyLamp);
            AchievementScreenData data = AchievementPresenter.Screen(_account);
            Assert.That(data.Lines[0].Done, Is.True);
            Assert.That(data.Lines[0].Reward, Is.EqualTo("환생석 5 · 칭호"));
            Assert.That(data.Lines.Count(l => l.Done), Is.EqualTo(1));
        }

        [Test] // "학교의 인싸"는 이번 판의 사건 수를 보여 줘요 (게시판 34)
        public void SchoolStarShowsProgress()
        {
            var data = AchievementPresenter.Screen(_account, null, schoolEvents: 2);
            Assert.That(data.Lines.Single(l => l.Name == "학교의 인싸").Progress, Is.EqualTo("2/5"));
        }

        // 셀 수 있는 업적은 지금 값을 보여 줘요. 받은 줄과 셀 수 없는 줄은 비어요 (게시판 34).
        [Test]
        public void CountableLinesShowProgress()
        {
            var data = AchievementPresenter.Screen(_account);
            Assert.That(data.Lines[0].Progress, Is.EqualTo("0/50"));
            Assert.That(data.Lines[4].Progress, Is.Empty);
            AchievementLine streak = data.Lines.Single(l => l.Name == "개근상");
            Assert.That(streak.Progress, Is.EqualTo("0/30"));
            new AchievementBook(_account).Grant(AchievementTable.CompanyLamp);
            Assert.That(AchievementPresenter.Screen(_account).Lines[0].Progress, Is.Empty);
        }

        [Test]
        public void RewardWithoutTitleHasOnlyStones()
        {
            AchievementLine firstPay = AchievementPresenter.Screen(_account).Lines[3];
            Assert.That(firstPay.Name, Is.EqualTo("첫 월급"));
            Assert.That(firstPay.Reward, Is.EqualTo("환생석 1"));
        }

        [Test]
        public void LineNotTurnedOnYetIsHidden()
        {
            AchievementScreenData data = AchievementPresenter.Screen(_account);
            Assert.That(data.Lines.Select(l => l.Name), Has.None.EqualTo("연차 장인"));
            Assert.That(data.Lines.Select(l => l.Condition), Has.Some.EqualTo("엔딩 7개를 모두 봄").And.None.Contains("MVP"));
        }

        [Test]
        public void AttendanceLineShowsStreakAndDaysToBonus()
        {
            _account.attendance.streak = 3;
            Assert.That(AchievementPresenter.Screen(_account).Attendance,
                Is.EqualTo("연속 출석 3일 · 보너스까지 4일"));
        }

        [Test]
        public void StonesLineShowsTheCount()
        {
            _account.rebirth_stones = 12;
            Assert.That(AchievementPresenter.Screen(_account).Stones, Is.EqualTo("환생석 12개"));
        }

        [Test]
        public void TitlesLineJoinsOwnedTitlesOrSaysNone()
        {
            Assert.That(AchievementPresenter.Screen(_account).Titles, Is.EqualTo("아직 없어요"));
            var book = new AchievementBook(_account);
            book.Grant(AchievementTable.CompanyLamp);
            book.Grant(AchievementTable.WeekendStreak);
            Assert.That(AchievementPresenter.Screen(_account).Titles, Is.EqualTo("회사의 등불 · 월화수목금금금"));
        }

        [Test]
        public void TitleChips()
        {
            Assert.That(AchievementPresenter.Screen(_account).TitleChips, Is.Empty);
            Assert.That(AchievementPresenter.Screen(_account).Titles, Is.EqualTo("아직 없어요"));
            var book = new AchievementBook(_account);
            book.Grant(AchievementTable.CompanyLamp);
            book.Grant(AchievementTable.KaltoeGod);
            book.Wear("칼퇴의 신");

            var tapped = new System.Collections.Generic.List<string>();
            AchievementScreenData data = AchievementPresenter.Screen(_account, tapped.Add);

            Assert.That(data.TitleChips.Select(c => c.Name), Is.EqualTo(new[] { "회사의 등불", "칼퇴의 신" }));
            Assert.That(data.TitleChips.Select(c => c.Worn), Is.EqualTo(new[] { false, true }));
            data.TitleChips[0].Tap();
            Assert.That(tapped, Is.EqualTo(new[] { "회사의 등불" }));
            Assert.DoesNotThrow(() => AchievementPresenter.Screen(_account).TitleChips[0].Tap());
        }

        [Test]
        public void TitleLineFormat()
        {
            Assert.That(UiText.TitleLine(""), Is.EqualTo(""));
            Assert.That(UiText.TitleLine(null), Is.EqualTo(""));
            Assert.That(UiText.TitleLine("칼퇴의 신"), Is.EqualTo("★ 칼퇴의 신"));
        }

        [Test]
        public void AttendanceFloatNamesTheStampAndDay()
        {
            var normal = new AttendanceResult(true, 3, 1, false);
            Assert.That(UiText.AttendanceFloat(normal, true), Is.EqualTo("출근 도장 · 환생석 +1 (3일째)"));
            Assert.That(UiText.AttendanceFloat(normal, false), Is.EqualTo("등교 도장 · 환생석 +1 (3일째)"));
            var bonus = new AttendanceResult(true, 7, 4, true);
            Assert.That(UiText.AttendanceFloat(bonus, true), Is.EqualTo("출근 도장 · 환생석 +4 (7일째)"));
        }

        [Test]
        public void AchievementFloatNamesTheAchievementAndStones()
        {
            Assert.That(UiText.AchievementFloat(AchievementTable.Find(AchievementTable.FirstPay)),
                Is.EqualTo("업적 · 첫 월급 · 환생석 +1"));
        }
    }
}
