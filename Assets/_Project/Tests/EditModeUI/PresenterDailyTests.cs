using System;
using System.Linq;
using NthLife.Life;
using NUnit.Framework;

namespace NthLife.UI.Tests
{
    /// <summary>오늘의 업무 지시·점심 룰렛·퇴근길 글자예요 (결정 226~230·751). 문구는 제안이에요.</summary>
    public sealed class PresenterDailyTests
    {
        private static readonly Action s_none = () => { };

        [Test]
        public void PageShowsQuestsAndOpenButtons()
        {
            PhonePage page = DailyPresenter.Page(new DailyPageData
            {
                Stamped = true, Employed = true, LunchLeft = true, CommuteLeft = true, Lunch = s_none, Commute = s_none,
            });
            Assert.That(page.Lines, Is.EqualTo(new[]
            {
                "출근 도장 · 했어요", "선택 1번 · 아직이에요", "업무 처리 (회사·가게·학교 사건) · 아직이에요",
                "셋 다 하면 환생석 1개를 받아요",
            }));
            Assert.That(page.Buttons.Select(b => b.Label), Is.EqualTo(new[] { "점심 룰렛", "퇴근길" }));
        }

        [Test]
        public void StudentSeesOnlyTheQuests()
        {
            var data = new DailyPageData
            {
                Stamped = true, Choice = true, Work = true, LunchLeft = true, Claim = s_none,
            };
            PhonePage page = DailyPresenter.Page(data);
            Assert.That(page.Lines.Count, Is.EqualTo(4));
            Assert.That(page.Buttons.Select(b => b.Label), Is.EqualTo(new[] { "환생석 1개 받기" }));
            Assert.That(DailyPresenter.Count(data), Is.EqualTo(1));
        }

        [Test]
        public void UsedAndClosedThingsBecomeLines()
        {
            PhonePage page = DailyPresenter.Page(
                new DailyPageData { Paid = true, Employed = true, CommuteLeft = true });
            Assert.That(page.Lines.Skip(3), Is.EqualTo(new[]
            {
                "환생석 1개를 받았어요. 내일 새로 시작해요", "점심 룰렛 · 오늘은 했어요", "퇴근길 · 지금은 갈 수 없어요",
            }));
            Assert.That(page.Buttons, Is.Empty);
        }

        [Test]
        public void WithoutASaveNothingOpens()
        {
            Assert.That(DailyPresenter.Page(null).Lines, Is.EqualTo(new[] { "지금은 할 수 없어요" }));
            Assert.That(DailyPresenter.Count(null), Is.Zero);
        }

        [Test]
        public void LunchCardListsFourMenus()
        {
            string log = string.Empty;
            WorkCardData card = DailyPresenter.Lunch(() => log += "S", () => log += "X");
            Assert.That(card.Message, Is.EqualTo(
                "김치찌개 체력 +5\n돈가스 실적 +2\n샐러드 건강 +5\n국밥 멘탈 +5\n하루에 한 번 돌려요"));
            card.Buttons.ForEach(button => button.Click());
            Assert.That(log, Is.EqualTo("SX"));
            Assert.That(DailyPresenter.LunchResult(LunchMenu.PorkCutlet, s_none).Title, Is.EqualTo("오늘 점심은 돈가스"));
        }

        [Test]
        public void CommuteCardShowsPricesAndClosesWhatIsTooExpensive()
        {
            WorkPlay play = WorkPlay.Begin();
            play.School.AddMoney(30_000 - play.School.Money);
            WorkCardData card = DailyPresenter.Commute(play.Work, play.School.Money, stop => { }, s_none);
            Assert.That(card.Message, Is.EqualTo("오늘은 도보로 퇴근해요 · 지금 돈 30,000원\n하루에 한 곳만 들러요"));
            Assert.That(card.Buttons.Select(b => (b.Label, b.Enabled)), Is.EqualTo(new[]
            {
                ("편의점 1만 원 · 체력 +5", true), ("치킨집·포장마차 3만 원 · 멘탈 +8", true),
                ("헬스장 2만 원 · 체력 −3 · 건강 +5", true), ("학원 10만 원 · 다음 승진 시험 +5점", false),
                ("바로 집으로", true),
            }));
        }

        [TestCase(CommuteEvent.None, "체력 +5", "확인")]
        [TestCase(CommuteEvent.PackedTrain, "체력 +5\n지하철을 탔더니 지옥철이에요 · 멘탈 −3", "확인")]
        [TestCase(CommuteEvent.Sunset, "체력 +5\n노을을 보며 걸었어요 · 멘탈 +3", "확인")]
        [TestCase(CommuteEvent.BossCall, "체력 +5\n상사에게서 전화가 왔어요", "전화 받기")]
        public void CommuteResultTellsWhatHappened(CommuteEvent met, string message, string button)
        {
            WorkCardData card = DailyPresenter.CommuteResult(CommuteStop.Store, met, s_none);
            Assert.That((card.Title, card.Message, card.Buttons.Single().Label),
                Is.EqualTo(("편의점에 들렀어요", message, button)));
        }

        [Test]
        public void ExamCardTellsTheAcademyPoints()
        {
            WorkPlay play = WorkPlay.Begin();
            var presenter = new WorkPresenter(play.School, play.Work, play.Rules);
            Assert.That(presenter.ExamResult(65, s_none, 5).Message,
                Is.EqualTo("퇴근길 학원 +5점을 더했어요\n승진은 연말 결산에서 정해져요"));
            Assert.That(presenter.ExamResult(65, s_none).Message, Is.EqualTo("승진은 연말 결산에서 정해져요"));
        }
    }
}
