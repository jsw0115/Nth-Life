using System;
using System.Collections.Generic;
using System.Linq;
using NthLife.Characters;
using NthLife.Core;
using NthLife.DataModels;
using NthLife.Gauges;
using NthLife.Life;
using NthLife.Tests;
using NUnit.Framework;
using TMPro;
using Vector2 = UnityEngine.Vector2;

namespace NthLife.UI.Tests
{
    /// <summary>
    /// 직장 화면에 보여 줄 값이에요: 연말 결산 카드, 직장 HUD 시간 줄, 닫힌 이유, 정년 마무리 줄
    /// (직장 뼈대 구현 계획 Task 5, 설계 3-2·3-5·3-7). 문구는 모두 초안이에요.
    /// </summary>
    public sealed class PresenterWorkTests
    {
        // 날짜는 늘 고정값이에요 (DateTime.Now를 읽지 않아요). 2026-12-12는 토요일이에요.
        private static readonly DateTime s_sat = new DateTime(2026, 12, 12);
        private static readonly DateTime s_mon = new DateTime(2026, 12, 14);

        // 사무실에는 상사와 팀원이 있고, 가장 높은 직급은 상사 없이 대표실이에요 (게시판 3-2-1).
        [Test]
        public void OfficeHasTheBossAndTheTeam()
        {
            var team = new[] { new TeamMember(0), new TeamMember(1) };
            PixelScenes.Person[] people = TeamPresenter.Office(1, 5, team);
            Assert.That(people.Length, Is.EqualTo(3));
            Assert.That(people[0].who, Is.EqualTo("female_worker"), "상사");
            Assert.That(people[1].name, Is.EqualTo("민지"));
            Assert.That(people[2].who, Is.EqualTo("male_worker"));
            Assert.That(TeamPresenter.Office(5, 5, new TeamMember[0]), Is.Empty);
            Assert.That(TeamPresenter.OfficeScene(5, 5), Is.EqualTo("company_ceo"));
            Assert.That(TeamPresenter.OfficeScene(3, 5), Is.EqualTo("company"));
        }

        // 설계 3-2-5의 표: 자리 이름과 장면의 자리가 모든 진로·트랙·직급에서 같은 기준이에요 (게시판 75).
        [Test]
        public void SeatNameAndSceneAgreeForEveryRank()
        {
            var spots = new Dictionary<string, Vector2> { ["신입석"] = PixelScenes.Find("company").seat.Value };
            foreach (int top in new[]
            {
                WorkRules.TopLevelOf(Career.Office, WorkTrack.None),
                WorkRules.TopLevelOf(Career.Developer, WorkTrack.Tech),
                WorkRules.TopLevelOf(Career.Developer, WorkTrack.Management),
            })
            {
                for (var level = 1; level <= top; level++)
                {
                    string name = level == top ? "대표실" : level == 1 ? "신입석" : level <= 3 ? "창가 자리" : "팀장석";
                    Vector2 seat = TeamPresenter.OfficeSeat(level, top);
                    Assert.That(TeamPresenter.SeatName(level, top), Is.EqualTo(name), $"{level}/{top}");
                    Assert.That(TeamPresenter.OfficeScene(level, top) == "company_ceo", Is.EqualTo(name == "대표실"));
                    spots[name] = spots.TryGetValue(name, out Vector2 known) ? known : seat;
                    Assert.That(seat, Is.EqualTo(spots[name]), $"{level}/{top} {name}");
                }
            }

            Assert.That(spots.Values.Distinct().Count(), Is.EqualTo(4), "이름이 다르면 자리도 달라요");
        }

        // 승진 알림은 자리가 그대로인 승진(2→3단계, 관리 4→5단계)에서 옮겼다고 하지 않아요.
        [TestCase(Career.Office, WorkTrack.None, "이제 계속 이제 이제")]
        [TestCase(Career.Developer, WorkTrack.Tech, "이제 계속 이제 이제")]
        [TestCase(Career.Developer, WorkTrack.Management, "이제 계속 이제 계속 이제")]
        public void PromotionTellsTheSeatOfTheScene(Career career, WorkTrack track, string moves)
        {
            WorkPlay play = WorkPlay.Begin(career, ability: 84, firstYears: 1);
            var told = new List<string>();
            foreach (string move in moves.Split(' '))
            {
                play.ClimbTo(play.Work.Level + 1);
                if (play.Work.TrackPending)
                {
                    play.Work.ChooseTrack(track);
                }

                string seat = TeamPresenter.SeatName(play.Work.Level, play.Work.TopLevel);
                string message = BossPresenter.Promoted(play.Work, () => { }).Message;
                Assert.That(message, Does.StartWith($"{move} {seat}에서 일해요\n"), play.Work.RankName);
                told.Add(seat);
            }

            Assert.That(told.Last(), Is.EqualTo("대표실"));
        }

        [Test]
        public void HireButtonSaysFirstCommute()
        {
            JobPlay play = JobPlay.Graduated("female");
            play.ReachSeason(Career.Office);
            Assert.That(play.ApplyAndDecide("C", true).Hired, Is.True);
            play.Job.ConfirmHire();
            Assert.That(play.Presenter().Hire(() => { }).StartLabel, Is.EqualTo("첫 출근하기"));
        }

        [Test]
        public void YearEndLinesInOrder()
        {
            WorkPlay play = WorkPlay.Begin(borrowed: 10000000);
            play.Year();
            YearEndScreenData data = play.Presenter().YearEnd(p => { }, () => { });
            Assert.That(data.ShowRepay, Is.True);
            Assert.That(data.Lines.Count, Is.EqualTo(5));
            string[] heads = { "성과급", "승진", "직장 학습", "학자금", "한 해" };
            for (int i = 0; i < heads.Length; i++)
            {
                Assert.That(data.Lines[i], Does.StartWith(heads[i]), $"{i + 1}번째 줄");
            }

            YearEndReport report = play.Work.Preview();
            Assert.That(data.Lines[3], Does.Contain(UiText.Number(report.LoanLeft)));
            Assert.That(data.Lines[4], Does.Contain(UiText.Number(report.YearPay)));
            Assert.That(data.Lines[4], Does.Contain(UiText.Number(report.YearLiving)));
        }

        [Test]
        public void NoLoanHidesRepay()
        {
            WorkPlay play = WorkPlay.Begin();
            play.Year();
            YearEndScreenData data = play.Presenter().YearEnd(p => { }, () => { });
            Assert.That(data.ShowRepay, Is.False);
            Assert.That(data.Lines.Count, Is.EqualTo(4));
            Assert.That(data.Lines.Any(line => line.StartsWith("학자금")), Is.False);
            Assert.That(data.Lines[3], Does.StartWith("한 해"));
        }

        [Test]
        public void YearEndTitleHudAndActions()
        {
            WorkPlay play = WorkPlay.Begin(borrowed: 10000000);
            play.Year();
            long moneyBefore = play.School.Money;
            int picked = 0;
            var confirmed = 0;
            YearEndScreenData data = play.Presenter().YearEnd(p => picked = p, () => confirmed++);
            Assert.That(data.Title, Is.EqualTo($"{play.School.Age - 1}세 결산"));
            Assert.That(data.Hud.Money, Is.EqualTo(moneyBefore));
            Assert.That(data.RepayPercent, Is.EqualTo(10));
            data.PickRepay(20);
            data.Confirm();
            Assert.That(picked, Is.EqualTo(20));
            Assert.That(confirmed, Is.EqualTo(1));
            Assert.That(play.School.Money, Is.EqualTo(moneyBefore), "카드를 그리기만 해서는 돈이 바뀌지 않아요");
            Assert.That(play.Work.YearEndPending, Is.True);
        }

        [Test]
        public void RepayPercentChangesTheNumbers()
        {
            WorkPlay play = WorkPlay.Begin(borrowed: 10000000);
            play.Year();
            WorkPresenter presenter = play.Presenter();
            string tenLine = presenter.YearEnd(p => { }, () => { }).Lines[3];
            play.Work.SetRepayPercent(20);
            YearEndScreenData twenty = presenter.YearEnd(p => { }, () => { });
            Assert.That(twenty.RepayPercent, Is.EqualTo(20));
            Assert.That(twenty.Lines[3], Is.Not.EqualTo(tenLine));
        }

        [Test]
        public void PromotionLineReadsTheOutcome()
        {
            WorkPlay play = WorkPlay.Begin();
            play.Year();
            string line = play.Presenter().YearEnd(p => { }, () => { }).Lines[1];
            Assert.That(line, Does.StartWith("승진"));
            Assert.That(play.Work.Preview().Promotion, Is.EqualTo(PromotionOutcome.NotYet));
            Assert.That(line, Does.Contain("아직"));
        }

        [Test]
        public void WorkHudTime()
        {
            WorkPlay play = WorkPlay.Begin();
            var town = new PrototypePresenter(play.School, play.Rules, TestData.Schools());
            town.SetWork(play.Work);
            Assert.That(town.Grade(false).Hud.Time, Is.EqualTo($"{play.School.Age}세 · 사원 · 상반기"));
            play.Slot(Place.Home);
            Assert.That(town.Grade(false).Hud.Time, Is.EqualTo($"{play.School.Age}세 · 사원 · 여름"));
            play.Slot(Place.Home);
            Assert.That(town.Grade(false).Hud.Time, Is.EqualTo($"{play.School.Age}세 · 사원 · 하반기"));
        }

        // 회사원은 정장, 개발자는 후드예요 (게시판 65). 정년 뒤에는 세션이 직장 단계여도 어르신 옷이에요 (게시판 31).
        [Test]
        public void WorkersAndRetireesLookTheirPart()
        {
            GradeScreenData office = Town(WorkPlay.Begin(Career.Office)).Grade(false);
            Assert.That((office.Stage, office.Track), Is.EqualTo(("worker", "office")));
            GradeScreenData developer = Town(WorkPlay.Begin(Career.Developer)).Grade(false);
            Assert.That((developer.Stage, developer.Track), Is.EqualTo(("worker", "developer")));
            WorkPlay play = WorkPlay.Retiring(10);
            play.Work.Settle();
            Assert.That(Town(play).Grade(false).Stage, Is.EqualTo("senior"));
        }

        // 결정 522: 정년 결산으로 은퇴하면 시간 칩은 지금 나이와 "은퇴", 둘째 칩은 사는 곳이고 시간 칩은 안 눌려요.
        [Test]
        public void RetiredHudShowsAgeAndHome()
        {
            WorkPlay play = WorkPlay.Retiring(10);
            var finance = new FinanceSession(play.School, new SystemRandom(1));
            play.Work.Settle();
            PrototypePresenter town = Town(play);
            town.SetFinance(finance);
            AssertRetiredHud(town, play.School, "본가");
            play.School.AddMoney(100000000);
            Assert.That(finance.MoveHome(HomeStage.OneRoom), Is.True);
            AssertRetiredHud(town, play.School, "원룸 월세");
        }

        // 사직한 뒤 취준 해 끝에 은퇴해도 같아요. 직장에서 보낸 해도 나이에 들어가요.
        [Test]
        public void ResignedThenRetiredHud()
        {
            WorkPlay play = Resigned();
            play.School.AddJobPrepYear();
            play.Year();
            play.Work.ReserveRetirement();
            Assert.That(play.Work.RetireIfDue(), Is.True);
            PrototypePresenter town = Town(play);
            town.SetFinance(new FinanceSession(play.School, new SystemRandom(1)));
            AssertRetiredHud(town, play.School, "본가");
        }

        // 직장에서 2해를 보내고 사직해도 취준 칩의 나이는 실제 나이예요. 막 끝난 직장 해의 칩은 나이만 봐요.
        [Test]
        public void JobPrepHudAfterResignCountsWorkYears()
        {
            WorkPlay play = Resigned();
            PrototypePresenter town = Town(play);
            town.SetFinance(new FinanceSession(play.School, new SystemRandom(1)));
            Assert.That(town.Grade(true).Hud.Time, Does.StartWith($"{play.School.Age - 1}세 · "));
            play.School.AddJobPrepYear();
            Assert.That(town.Grade(false).Hud.Time, Is.EqualTo($"{play.School.Age}세 · 재취업 준비 1년차 · 1학기"));
            Assert.That(town.Grade(false).Hud.TierText, Is.EqualTo(UiText.HomeStageName(HomeStage.Parents)));
            play.Slot(Place.Home);
            Assert.That(town.Grade(false).Hud.Time, Is.EqualTo($"{play.School.Age}세 · 재취업 준비 1년차 · 여름방학"));
        }

        // 경력 5년이면 경력 보정이 이미 상한이라 인턴은 합격률을 올리지 않아요. 안 오르는 값은 적지 않아요 (게시판 73).
        [TestCase(3, "합격률 +2%p")]
        [TestCase(4, null)]
        public void InternCardShowsOnlyTheRealHireRateGain(int years, string rate)
        {
            WorkPlay play = WorkPlay.Tenured(years);
            play.Work.RequestResign();
            play.Year();
            play.Work.Settle();
            ChoiceData intern = play.School.FindChoice(JobPrepRules.InternId);
            var slot = new SlotStart { Options = { intern }, Affordable = { intern } };
            string card = Town(play).Choice(slot, picked => { }, () => { }).Cards[0].Effect;
            Assert.That(card, rate != null ? Does.Contain(rate) : Does.Not.Contain("합격률"));
        }

        // 직장인에게는 용돈 줄이 없어요 (게시판 38).
        [Test]
        public void WorkerFootnoteHasNoAllowanceLine()
        {
            WorkPlay play = WorkPlay.Tenured(1);
            PrototypePresenter town = Town(play);
            town.Snapshot();
            play.Slot(Place.Home);
            Assert.That(town.Result("집에서 쉬기", "rest").Footnote, Does.Not.Contain("용돈"));
        }

        // 한 해 다니고 다음 해에 사직서를 내 결산까지 마친 판이에요 (직장 8칸).
        private static WorkPlay Resigned()
        {
            WorkPlay play = WorkPlay.Tenured(1);
            play.Work.RequestResign();
            play.Year();
            play.Work.Settle();
            Assert.That(play.Work.Resigned, Is.True);
            return play;
        }

        private static PrototypePresenter Town(WorkPlay play)
        {
            var town = new PrototypePresenter(play.School, play.Rules, TestData.Schools());
            town.SetWork(play.Work);
            return town;
        }

        // 마을은 칸 사이(Grade(false))와 끝난 해(Grade(true)) 어느 쪽으로 그려도 같아요.
        private static void AssertRetiredHud(PrototypePresenter town, SchoolLifeSession school, string home)
        {
            foreach (bool yearDone in new[] { false, true })
            {
                HudData hud = town.Grade(yearDone).Hud;
                Assert.That(hud.Time, Is.EqualTo($"{school.Age}세 · 은퇴"));
                Assert.That(hud.TierText, Is.EqualTo(home));
                Assert.That(hud.TimeTappable, Is.False);
            }
        }

        // 직장 단계의 둘째 칩(형편 칩 자리)은 이동 수단이에요. 학교 단계는 형편 그대로예요 (결정 407).
        [Test]
        public void WorkHudSecondChipShowsCommute()
        {
            WorkPlay play = WorkPlay.AtLevel(3);
            var town = new PrototypePresenter(play.School, play.Rules, TestData.Schools());
            town.SetWork(play.Work);
            HudData hud = town.Grade(false).Hud;
            Assert.That(play.Work.RankName, Is.EqualTo("과장"));
            Assert.That(hud.Time, Is.EqualTo($"{play.School.Age}세 · 과장 · 상반기"));
            Assert.That(hud.TierText, Is.EqualTo("지하철 출근"));
            Assert.That(UiText.CommuteName(Commute.Walk), Is.EqualTo("도보"));
            Assert.That(UiText.CommuteName(Commute.Bus), Is.EqualTo("버스"));
            Assert.That(UiText.CommuteName(Commute.Car), Is.EqualTo("자차"));
        }

        // 결산·시험 화면의 칩 줄도 직장 단계라 형편 칩 자리에 이동 수단이 보여요 (마을 화면과 같아요).
        [Test]
        public void YearEndAndExamQuizHudsShowTheCommute()
        {
            WorkPlay play = WorkPlay.AtLevel(3);
            WorkPresenter presenter = play.Presenter();
            Assert.That(presenter.YearEnd(p => { }, () => { }).Hud.TierText, Is.EqualTo("지하철 출근"));
            InterviewSession run = InterviewSession.PromotionExam(
                TestData.Bank(), Career.Office, "C", 4, new SystemRandom(3));
            Assert.That(presenter.ExamQuiz(run, i => { }).Hud.TierText, Is.EqualTo("지하철 출근"));
        }

        [Test]
        public void SchoolHudKeepsTheTier()
        {
            var rules = TestData.Rules();
            var school = new SchoolLifeSession(TestData.Choices(), TestData.Schools(), rules, new FakeRandom());
            school.Start(4, "male", TestData.GeneralHigh);
            HudData hud = new PrototypePresenter(school, rules, TestData.Schools()).Grade(false).Hud;
            Assert.That(hud.TierText, Is.Empty);
            Assert.That(hud.Tier, Is.EqualTo(school.WealthTier));
        }

        [Test]
        public void ExamIntroCard()
        {
            WorkPlay play = WorkPlay.AtLevelTwo();
            var started = 0;
            WorkCardData card = play.Presenter().ExamIntro(() => started++);
            Assert.That(card.Title, Is.EqualTo("승진 시험"));
            Assert.That(card.Message, Does.Contain("대리 → 과장"));
            Assert.That(card.Message, Does.Contain("10문항 · 시간 제한 없음"));
            Assert.That(card.Buttons.Select(b => b.Label), Is.EqualTo(new[] { "시험 보기" }));
            card.Buttons[0].Click();
            Assert.That(started, Is.EqualTo(1));
        }

        [Test]
        public void ExamQuizHeader()
        {
            WorkPlay play = WorkPlay.AtLevelTwo();
            InterviewSession run = InterviewSession.PromotionExam(
                TestData.Bank(), Career.Office, "C", 3, new SystemRandom(7));
            var answered = -1;
            QuizScreenData data = play.Presenter().ExamQuiz(run, i => answered = i);
            Assert.That(data.Header, Is.EqualTo("승진 시험 1/10"));
            Assert.That(data.Notice, Is.EqualTo(AdmissionPresenter.FairPlayNotice));
            Assert.That(data.Options.Count, Is.EqualTo(3));
            Assert.That(data.Question, Is.Not.Empty);
            data.Answer(2);
            Assert.That(answered, Is.EqualTo(2));
        }

        // 승진 시험도 능력치 도움과 정답 공개를 같이 써요 (게시판 9).
        [Test]
        public void ExamQuizShowsHelpAndReveal()
        {
            WorkPresenter presenter = WorkPlay.AtLevelTwo().Presenter();
            InterviewSession run = InterviewSession.PromotionExam(
                TestData.Bank(), Career.Office, "C", 3, new SystemRandom(7), 60);
            Assert.That(presenter.ExamQuiz(run, i => { }).HelpLabel, Does.StartWith("보기 지우기 2 · "));
            run.TryAnswer(0);
            var next = 0;
            QuizScreenData shown = presenter.ExamQuiz(run, i => { }, null, () => next++);
            Assert.That(shown.Revealed && shown.Picked == 0, Is.True);
            Assert.That(shown.Header, Is.EqualTo("승진 시험 1/10"));
            shown.Next();
            Assert.That(next, Is.EqualTo(1));
        }

        [Test]
        public void ExamResultCard()
        {
            var next = 0;
            WorkCardData card = WorkPlay.Begin().Presenter().ExamResult(70, () => next++);
            Assert.That(card.Title, Is.EqualTo("승진 시험 70점"));
            Assert.That(card.Buttons.Select(b => b.Label), Is.EqualTo(new[] { "결산 보기" }));
            card.Buttons[0].Click();
            Assert.That(next, Is.EqualTo(1));
        }

        [Test]
        public void TrackCard()
        {
            WorkTrack picked = WorkTrack.None;
            WorkCardData card = WorkPlay.Begin(Career.Developer).Presenter().TrackChoice(t => picked = t);
            Assert.That(card.Buttons.Select(b => b.Label), Is.EqualTo(new[]
            {
                "기술 트랙 (테크리드 → CTO)", "관리 트랙 (팀장 → 본부장 → 대표)",
            }));
            card.Buttons[0].Click();
            Assert.That(picked, Is.EqualTo(WorkTrack.Tech));
            card.Buttons[1].Click();
            Assert.That(picked, Is.EqualTo(WorkTrack.Management));
        }

        [Test]
        public void NewsTexts()
        {
            WorkSession stacked = WorkPlay.CloudTwo().Work;
            WorkSession building = WorkPlay.AppThree().Work;
            Assert.That(UiText.WorkNewsText(WorkNews.Refactored, stacked), Is.EqualTo("리팩토링"), "부채가 0이었어요");
            Assert.That(UiText.WorkNewsText(WorkNews.StackCard, stacked), Is.EqualTo("스택 카드 +1 · 클라우드 2/3"));
            Assert.That(UiText.WorkNewsText(WorkNews.StackFull, stacked), Is.EqualTo("스택 카드를 다 모았어요"));
            Assert.That(UiText.WorkNewsText(WorkNews.Blog, stacked), Is.EqualTo("블로그 · 평판 +2"));
            Assert.That(UiText.WorkNewsText(WorkNews.AppProgress, building), Is.EqualTo("앱 만드는 중 3/6"));
            Assert.That(UiText.WorkNewsText(WorkNews.AppHit, stacked), Is.EqualTo("앱 대박! 매달 +300,000원"));
            Assert.That(UiText.WorkNewsText(WorkNews.AppFlop, stacked), Is.EqualTo("앱 출시… 반응이 없어요"));
            Assert.That(UiText.WorkNewsText(WorkNews.None, stacked), Is.Empty);
            Assert.That(Enum.GetValues(typeof(StackKind)).Cast<StackKind>().Select(UiText.StackName),
                Is.EqualTo(new[] { "언어", "프레임워크", "클라우드" }));
        }

        // 개발자 칸 끝 글자는 윗줄 효과, 아랫줄 소식이에요. 한쪽이 비면 다른 쪽 한 줄만이에요 (결정 410).
        [Test]
        public void SlotFloatTwoLines()
        {
            Assert.That(UiText.SlotFloat("코딩 +2", "스택 카드 +1 · 클라우드 2/3"),
                Is.EqualTo("코딩 +2\n스택 카드 +1 · 클라우드 2/3"));
            Assert.That(UiText.SlotFloat(string.Empty, "리팩토링 · 기술 부채 −30"), Is.EqualTo("리팩토링 · 기술 부채 −30"));
            Assert.That(UiText.SlotFloat("체력 +3 · 건강 +1", string.Empty), Is.EqualTo("체력 +3 · 건강 +1"));
            Assert.That(UiText.SlotFloat(string.Empty, string.Empty), Is.Empty);
        }

        // 컨트롤러가 칸을 마치면 효과 글자 아래 줄에 소식을 붙여 띄워요 (결정 410).
        [Test]
        public void FinishedSlotFloatsNewsBelowEffects()
        {
            WorkPlay play = WorkPlay.Begin(Career.Developer);
            play.Work.Events.Clear();
            using (TownRig rig = TownRig.AtWork(play))
            {
                play.School.AddGauge(GaugeType.Coding, 2);
                rig.Call("FinishPlaceSlot", WorkNews.Blog);
                Assert.That(rig.Map.FloatText, Is.EqualTo("코딩 +2\n블로그 · 평판 +2"));
                rig.DrainFloats(); // 앞 글자가 떠 있으면 줄을 서요 (게시판 61)
                rig.Call("FinishPlaceSlot", WorkNews.None);
                Assert.That(rig.Map.FloatText, Is.EqualTo("코딩 +2"), "소식이 없으면 효과 글자만");
            }
        }

        // 직장 단계 칸 끝 글자에서 월급은 빼요. 월급은 돈 칩 "+₩"에만 떠요. 칸이 직접 번 돈은 그대로예요 (결정 411).
        [Test]
        public void FloatLeavesOutSalary()
        {
            WorkPlay play = WorkPlay.Begin();
            var town = new PrototypePresenter(play.School, play.Rules, TestData.Schools());
            town.SetWork(play.Work);
            town.Snapshot();
            Assert.That(play.Work.PassDay(0, FirstPayDay()), Is.GreaterThan(0));
            Assert.That(town.FloatText(), Is.Empty, "월급만 들어왔어요");
            play.School.AddMoney(500000);
            Assert.That(town.FloatText(), Is.EqualTo("돈 +500,000"), "외주처럼 칸이 번 돈은 보여요");

            var school = new PrototypePresenter(play.School, play.Rules, TestData.Schools());
            school.Snapshot();
            play.School.AddMoney(1000);
            Assert.That(school.FloatText(), Is.EqualTo("돈 +1,000"), "직장 세션이 없으면 그대로예요");
        }

        // 월급날이 낀 직장 칸이 끝나도 캐릭터 위 글자는 게이지만이에요 (결정 411, 전에는 "… · 돈 +2,400,000").
        [Test]
        public void PaydaySlotFloatsOnlyStats()
        {
            WorkPlay play = WorkPlay.Begin(Career.Developer);
            play.Work.Events.Clear();
            using (TownRig rig = TownRig.AtWork(play))
            {
                long before = play.School.Money;
                TownLoop loop = rig.Loop;
                rig.PassDay();
                rig.DrainFloats(); // 켤 때 도장 글자가 먼저 지나가요 (게시판 61)
                rig.PassDaysUntil(() => loop.Slot == null);
                for (int i = 0; i < 8 && rig.Map.FloatText != "체력 +3 · 건강 +1"; i++)
                {
                    rig.Map.Step(TownMap.FloatSeconds); // 업적 글자 뒤에 칸 글자가 와요
                }

                Assert.That(play.School.Money, Is.GreaterThan(before), "월급날이 지났어요");
                Assert.That(rig.Map.FloatText, Is.EqualTo("체력 +3 · 건강 +1"));
            }
        }

        // 첫 칸(해 안 날 0부터)의 첫 월급날이에요.
        private static int FirstPayDay() => Enumerable.Range(0, GameCalendar.DaysIn(0))
            .First(d => GameCalendar.Date(0, d).day == WorkRules.PayDay);

        // 리팩토링 글자는 실제로 줄어든 부채예요: 30이면 −30, 10이면 −10, 0이면 부채 말 없이 "리팩토링" (최종 리뷰 Minor 1).
        [Test]
        public void RefactorNewsShowsActualCut()
        {
            WorkPlay thirty = WorkPlay.DebtThirty();
            thirty.Do(WorkSession.RefactorId);
            Assert.That(UiText.WorkNewsText(WorkNews.Refactored, thirty.Work), Is.EqualTo("리팩토링 · 기술 부채 −30"));

            WorkPlay ten = WorkPlay.Developer(new double[0]);
            ten.Year();
            ten.Work.Settle();
            Assert.That(ten.Work.TechDebt, Is.EqualTo(10));
            ten.Do(WorkSession.RefactorId);
            Assert.That(UiText.WorkNewsText(WorkNews.Refactored, ten.Work), Is.EqualTo("리팩토링 · 기술 부채 −10"));

            WorkPlay zero = WorkPlay.Developer(new double[0]);
            zero.Do(WorkSession.RefactorId);
            Assert.That(UiText.WorkNewsText(WorkNews.Refactored, zero.Work), Is.EqualTo("리팩토링"));
        }

        [Test]
        public void DeveloperYearEndLines()
        {
            WorkPlay play = WorkPlay.DebtThirty();
            WorkPresenter presenter = play.Presenter();
            YearEndReport report = play.Work.Preview();
            Assert.That(presenter.DeveloperLines(report), Is.EqualTo(new[]
            {
                "기술 부채 30 (실적 −6) · 리팩토링 보너스 +2", "스택 카드 언어 2 · 프레임워크 1 · 클라우드 0",
            }));
            Assert.That(presenter.YearEnd(p => { }, () => { }).Lines, Is.SupersetOf(presenter.DeveloperLines(report)));
            report.AppIncome = 1800000;
            Assert.That(presenter.DeveloperLines(report).Last(), Is.EqualTo("앱 수입 +1,800,000원"));

            WorkPlay office = WorkPlay.Begin();
            Assert.That(office.Presenter().DeveloperLines(office.Work.Preview()), Is.Empty);
            List<string> lines = office.Presenter().YearEnd(p => { }, () => { }).Lines;
            Assert.That(lines.Any(l => l.StartsWith("기술 부채")), Is.False);
        }

        [Test]
        public void ServerOfferCard()
        {
            var picks = new List<string>();
            WorkCardData card = WorkPlay.Begin(Career.Developer).Presenter()
                .ServerOffer(() => picks.Add("expand"), () => picks.Add("keep"));
            Assert.That(card.Title, Is.EqualTo("서버 증설"));
            Assert.That(card.Message, Does.Contain("서버 장애 해마다 2번 → 1번").And.Contain("되돌릴 수 없어요"));
            Assert.That(card.Buttons.Select(b => b.Label), Is.EqualTo(new[] { "증설하기", "그대로 두기" }));
            card.Buttons[0].Click();
            card.Buttons[1].Click();
            Assert.That(picks, Is.EqualTo(new[] { "expand", "keep" }));
        }

        [Test]
        public void GroupChatCard()
        {
            var closed = 0;
            WorkCardData card = WorkPlay.AtLevelTwo().Presenter().GroupChat(() => closed++);
            Assert.That(card.Title, Is.EqualTo("동기 단톡방"));
            Assert.That(card.Message.Split('\n'), Is.EqualTo(new[]
            {
                "김동기: 나 과장 됐다!!", "이동기: 와 축하해~ 다음은 너야", "독기가 생겼어요 · 다음 심사까지 실적 +20%",
            }));
            Assert.That(card.Buttons.Select(b => b.Label), Is.EqualTo(new[] { "확인" }));
            card.Buttons[0].Click();
            Assert.That(closed, Is.EqualTo(1));
        }

        [Test]
        public void YearEndPromotionLines()
        {
            WorkPresenter first = WorkPlay.Begin().Presenter(); // 사원, 도보
            var special = new YearEndReport
            {
                Promotion = PromotionOutcome.Promoted, Special = true, NewRank = "대리", Score = 91.2,
            };
            Assert.That(first.PromotionLines(special), Is.EqualTo(new[]
            {
                "특급승진! 사원 → 대리 (승진 점수 91.2)", "이제 버스로 출근해요",
            }));
            var missed = new YearEndReport { Promotion = PromotionOutcome.Missed, NewRank = "사원", Score = 64 };
            Assert.That(first.PromotionLines(missed), Is.EqualTo(new[]
            {
                "승진 누락 · 독기! 다음 심사까지 실적 +20% (승진 점수 64.0)",
            }));
            WorkPresenter second = WorkPlay.AtLevelTwo().Presenter(); // 대리, 버스
            var promoted = new YearEndReport { Promotion = PromotionOutcome.Promoted, NewRank = "과장", Score = 72 };
            Assert.That(second.PromotionLines(promoted), Is.EqualTo(new[]
            {
                "승진! 대리 → 과장 (승진 점수 72.0)", "이제 지하철로 출근해요",
            }));
        }

        // 정년 해에 누락하면 다음 심사가 없어서 독기 약속 없이 "승진 누락"만 보여요.
        [Test]
        public void RetirementYearMissLineHasNoGritPromise()
        {
            var missed = new YearEndReport
            {
                Promotion = PromotionOutcome.Missed, NewRank = "사원", Score = 64, Retired = true,
            };
            string line = WorkPlay.Begin().Presenter().PromotionLines(missed).Single();
            Assert.That(line, Is.EqualTo("승진 누락 (승진 점수 64.0)"));
            Assert.That(line, Does.Not.Contain("독기"));
        }

        // 독기가 켜진 해의 성과급 줄은 올려 쓴 실적을 보여 줘요. 독기가 없는 해는 그대로예요.
        [Test]
        public void YearEndBonusLineShowsGritPerformance()
        {
            WorkPlay play = WorkPlay.Begin(firstYears: 1);
            play.Year();
            YearEndReport plain = play.Work.Preview();
            string plainLine = play.Presenter().YearEnd(p => { }, () => { }).Lines[0];
            Assert.That(plainLine, Is.EqualTo($"성과급 {Won(plain.Bonus)} (실적 {play.Work.Performance})"));
            play.Work.RecordExam(0);
            Assert.That(play.Work.Settle().Promotion, Is.EqualTo(PromotionOutcome.Missed));
            play.Year();
            play.Work.RecordExam(50);
            YearEndReport report = play.Work.Preview();
            int boosted = WorkRules.WithGrit(play.Work.Performance);
            Assert.That(report.Grit, Is.True);
            Assert.That(boosted, Is.GreaterThan(play.Work.Performance));
            string line = play.Presenter().YearEnd(p => { }, () => { }).Lines[0];
            Assert.That(line, Is.EqualTo($"성과급 {Won(report.Bonus)} (실적 {play.Work.Performance} → {boosted} · 독기)"));
        }

        private static string Won(int amount) => amount > 0 ? $"{UiText.Number(amount)}원" : "없음";

        // 특급 심사 해에 떨어진(NotYet) 줄은 "심사 전"이 아니라 놓쳤다고 알려요 (게시판 50). 정년 해는 내년이 없어요.
        [TestCase(false, "특급승진은 놓쳤어요 · 점수 98.4 · 정규 심사는 내년")]
        [TestCase(true, "특급승진은 놓쳤어요 · 점수 98.4")]
        public void SpecialYearNotYetSaysItWasMissed(bool retired, string expected)
        {
            var notYet = new YearEndReport
            {
                Promotion = PromotionOutcome.NotYet, NewRank = "사원", Score = 98.4, Retired = retired,
            };
            string line = WorkPlay.Begin().Presenter().PromotionLines(notYet).Single();
            Assert.That(line, Is.EqualTo(expected));
        }

        // 특급 해의 시험 안내에만 특급 조건이 있어요 (결정 661, 게시판 50).
        [TestCase(2, true)]
        [TestCase(1, false)]
        public void ExamIntroTellsTheSpecialChance(int firstYears, bool special)
        {
            WorkPlay play = WorkPlay.Begin(firstYears: firstYears);
            play.Year();
            Assert.That(play.Work.ExamDue, Is.True);
            string message = play.Presenter().ExamIntro(() => { }).Message;
            Assert.That(message.Contains("특급승진: 승진 점수 78점 이상이면 확정"), Is.EqualTo(special), message);
        }

        // 연속으로 누락하면 단톡방 대화가 달라져요. 첫 대화는 그대로예요 (게시판 52).
        [Test]
        public void GroupChatChangesWithEachMiss()
        {
            WorkPlay play = WorkPlay.Begin(firstYears: 1);
            var chats = new List<string>();
            for (var year = 0; year < 4; year++)
            {
                play.Year();
                play.Work.RecordExam(0);
                Assert.That(play.Work.Settle().Promotion, Is.EqualTo(PromotionOutcome.Missed));
                chats.Add(play.Presenter().GroupChat(() => { }).Message);
            }

            Assert.That(chats[0], Does.StartWith("김동기: 나 대리 됐다!!\n이동기: 와 축하해~ 다음은 너야\n"));
            Assert.That(chats.Distinct().Count(), Is.EqualTo(3), "세 번째부터는 같은 대화예요");
            Assert.That(chats, Is.All.Contains("다음 심사까지 실적 +20%"));
        }

        // 가장 높은 직급 말은 한 번만 하고, 그 뒤 해는 그 직급의 햇수를 알려요 (게시판 75).
        [Test]
        public void TopRankIsAnnouncedOnceThenCountsYears()
        {
            var top = new YearEndReport { Promotion = PromotionOutcome.Top, NewRank = "사원" };
            WorkPlay play = WorkPlay.Begin(firstYears: 4);
            string first = play.Presenter().PromotionLines(top).Single();
            Assert.That(first, Is.EqualTo("승진 · 가장 높은 직급이에요"));
            play.Year();
            play.Work.Settle();
            string next = play.Presenter().PromotionLines(top).Single();
            Assert.That(next, Is.EqualTo($"승진 · {play.Work.RankName} 2년째"));
        }

        // 마감의 두드리는 단추는 직급에 맞는 말이에요 (게시판 75).
        [Test]
        public void DeadlinePaperFollowsTheRank()
        {
            EndingFlowTests.Ceo(out WorkSession ceo);
            Assert.That(BossPresenter.PaperLabel(WorkPlay.AtLevel(3).Work), Is.EqualTo("서류 쓰기!"));
            Assert.That(BossPresenter.PaperLabel(WorkPlay.AtLevel(4).Work), Is.EqualTo("결재하기!"));
            Assert.That(BossPresenter.PaperLabel(ceo), Is.EqualTo("서명하기!"));
        }

        // 승진으로 자리가 바뀌면 옮기는 장면이 있고, 안 바뀌면(2→3단계) 없어요. 맨 위 직급은 대표실이에요 (게시판 3-2-5).
        [TestCase(2, "company", true)]
        [TestCase(3, "company", false)]
        [TestCase(4, "company", true)]
        public void PromotionShowsTheSeatMove(int level, string scene, bool moves)
        {
            WorkCardData card = BossPresenter.Promoted(WorkPlay.AtLevel(level).Work, () => { });
            Assert.That(card.Move != null, Is.EqualTo(moves));
            if (moves)
            {
                Assert.That(card.Move.Scene, Is.EqualTo(scene));
                Assert.That(card.Move.From, Is.Not.EqualTo(card.Move.To));
            }
        }

        [Test]
        public void TopPromotionWalksIntoTheCeoRoom()
        {
            EndingFlowTests.Ceo(out WorkSession ceo);
            WorkCardData card = BossPresenter.Promoted(ceo, () => { });
            Assert.That(card.Move.Scene, Is.EqualTo("company_ceo"));
            Assert.That(card.Move.To, Is.EqualTo(PixelScenes.CeoSeat));
        }

        [Test]
        public void NotReviewedYearHasNoScore()
        {
            var notYet = new YearEndReport { Promotion = PromotionOutcome.NotYet, NewRank = "사원" };
            string line = WorkPlay.Begin().Presenter().PromotionLines(notYet).Single();
            Assert.That(line, Does.Not.Contain("승진 점수"));
        }

        [Test]
        public void MoneyChipBelowHundredMillion()
        {
            Assert.That(UiText.Money(152000), Is.EqualTo("₩ 152,000"));
            Assert.That(UiText.Money(99_999_999L), Is.EqualTo("₩ 99,999,999"));
        }

        // 1억 이상이면 "24억 9,000만"으로 줄이고 만 원 아래는 버려요 (결정 365).
        [Test]
        public void MoneyChipLong()
        {
            Assert.That(UiText.Money(100_000_000L), Is.EqualTo("₩ 1억"));
            Assert.That(UiText.Money(2_490_000_000L), Is.EqualTo("₩ 24억 9,000만"));
            Assert.That(UiText.Money(2_490_009_999L), Is.EqualTo("₩ 24억 9,000만"));
            Assert.That(UiText.Money(-5000), Is.EqualTo("₩ -5,000"));
        }

        // 돈 칩은 1억 원부터만 줄이고, 앨범 같은 기록 줄은 0원·음수까지 늘 전체 숫자예요 (결정 365, MN-11).
        [TestCase(0L, "₩ 0", "0원")]
        [TestCase(99_999_999L, "₩ 99,999,999", "99,999,999원")]
        [TestCase(100_000_000L, "₩ 1억", "100,000,000원")]
        [TestCase(-5_000L, "₩ -5,000", "-5,000원")]
        [TestCase(-100_000_000L, "₩ -100,000,000", "-100,000,000원")]
        public void ChipShortensButRecordsDoNot(long money, string chip, string record)
        {
            Assert.That(UiText.Money(money), Is.EqualTo(chip));
            var entry = new AlbumEntry { name = "하늘", age = 60, rank = "과장", net_worth = money, family = "미혼" };
            Assert.That(UiText.AlbumText(entry), Does.Contain($"과장 · {record} · 미혼"));
        }

        [Test]
        public void NumberLong()
        {
            Assert.That(UiText.Number(3_000_000_000L), Is.EqualTo("3,000,000,000"));
            Assert.That(UiText.Won(3_000_000_000L), Is.EqualTo("3,000,000,000원"));
        }

        [Test]
        public void WorkTermsAndTownNames()
        {
            Assert.That(UiText.WorkTime(34, "과장", 0), Is.EqualTo("34세 · 과장 · 상반기"));
            Assert.That(UiText.WorkTerm(1), Is.EqualTo("여름"));
            Assert.That(UiText.WorkTerm(2), Is.EqualTo("하반기"));
            Assert.That(UiText.TownName(Place.Home, "work"), Is.EqualTo("집 쉬기"));
            Assert.That(UiText.TownName(Place.HomeStudy, "work"), Is.EqualTo("공부"));
            Assert.That(UiText.TownName(Place.School, "work"), Is.EqualTo("더 일하기"));
            Assert.That(UiText.TownName(Place.Academy, "work"), Is.EqualTo("부업"));
            Assert.That(UiText.TownName(Place.Playground, "work"), Is.EqualTo("워라밸"));
            Assert.That(UiText.TownName(Place.Outing, "work"), Is.EqualTo("여행"));
        }

        [Test]
        public void WorkTimeWinter()
        {
            Assert.That(UiText.WorkTime(34, "과장", 3), Is.EqualTo("34세 · 과장 · 겨울"));
            Assert.That(UiText.WorkTerm(GameCalendar.WinterSlot), Is.EqualTo("겨울"));
        }

        [Test]
        public void WorkDateUsesWorkTermsAndSchoolDateIsUnchanged()
        {
            Assert.That(UiText.WorkDate(1, 24, SkyPhase.Day), Is.EqualTo("7월 25일 · 여름 · 낮"));
            Assert.That(UiText.WorkDate(0, 0, SkyPhase.Day), Is.EqualTo("3월 1일 · 상반기 · 낮"));
            Assert.That(UiText.WorkDate(2, 999, SkyPhase.Night), Is.EqualTo("12월 31일 · 하반기 · 밤"),
                "날 번호는 칸 안으로 맞춰요");
            Assert.That(UiText.WorkDate(3, 999, SkyPhase.Dawn), Is.EqualTo("2월 28일 · 겨울 · 새벽"));
            Assert.That(UiText.SlotDate(1, 24, SkyPhase.Day), Is.EqualTo("7월 25일 · 여름방학 · 낮"));
        }

        [Test]
        public void WorkPhraseHasNoVacation()
        {
            Assert.That(UiText.SlotPhrase("쉬기 하는 중", Place.Home, true, false), Is.EqualTo("방학 · 집에서 쉬는 중"));
            Assert.That(UiText.SlotPhrase("쉬기 하는 중", Place.Home, true, true), Is.EqualTo("쉬기 하는 중"));
            Assert.That(UiText.SlotPhrase("공부 하는 중", Place.Academy, true, true), Is.EqualTo("공부 하는 중"));
            Assert.That(UiText.SlotPhrase("공부 하는 중", Place.Academy, false, false), Is.EqualTo("공부 하는 중"));
        }

        [Test]
        public void FinalHistoryLabelsWorkSlotsAsWorkYears()
        {
            WorkPlay play = WorkPlay.Begin();
            play.Year();
            play.Year();
            var presenter = new PrototypePresenter(play.School, play.Rules, TestData.Schools());
            var rows = presenter.Final(0f).History;
            int start = play.School.WorkStartSlot;
            Assert.That(start, Is.EqualTo(4 * GameCalendar.SlotsPerYear));
            Assert.That(rows[start - 1].Key, Is.EqualTo("취업 준비 1년차 · 겨울방학"), "직장 앞 칸은 그대로예요");
            string[] expected =
            {
                "직장 1년차 · 상반기", "직장 1년차 · 여름", "직장 1년차 · 하반기", "직장 1년차 · 겨울",
                "직장 2년차 · 상반기", "직장 2년차 · 여름", "직장 2년차 · 하반기", "직장 2년차 · 겨울",
            };
            for (int i = 0; i < expected.Length; i++)
            {
                Assert.That(rows[start + i].Key, Is.EqualTo(expected[i]), $"{i + 1}번째 직장 칸");
            }
        }

        [Test]
        public void ShortSlotWithoutWorkIsUnchanged()
        {
            PrototypeRulesData rules = TestData.Rules();
            int perYear = GameCalendar.SlotsPerYear;
            Assert.That(UiText.ShortSlot(3 * perYear + 1, rules, 0), Is.EqualTo("대학 1학년 · 여름방학"));
            Assert.That(UiText.ShortSlot(3 * perYear + 1, rules, 0, 4, -1), Is.EqualTo("대학 1학년 · 여름방학"));
            Assert.That(UiText.ShortSlot(perYear + 1, rules, 0, 0, 4 * perYear), Is.EqualTo("고2 · 여름방학"),
                "직장 앞 칸은 학교 이름이에요");
        }

        [Test]
        public void ClosedReasons()
        {
            WorkPresenter office = WorkPlay.Begin().Presenter();
            Assert.That(office.ClosedReason(Place.Academy), Is.EqualTo("개발자만 할 수 있어요"));
            foreach (Place open in new[] { Place.Home, Place.HomeStudy, Place.Work, Place.Outing, Place.Playground })
            {
                Assert.That(office.ClosedReason(open), Is.Null, open.ToString());
            }

            WorkPresenter developer = WorkPlay.Begin(Career.Developer).Presenter();
            Assert.That(developer.ClosedReason(Place.Academy), Is.Null, "개발자는 부업을 할 수 있어요");
            Assert.That(developer.ClosedReason(Place.Playground), Is.Null, "[취미]는 워라밸 카드를 열어요");
        }

        // 직장의 [취미]는 연 취미가 없어도 워라밸 카드를 여는 버튼이라 닫혀 보이지 않고 "워라밸 N점"이에요 (최종 리뷰 Important 1).
        [Test]
        public void WorkTownHobbyButtonLooksOpenWithPoints()
        {
            WorkPlay play = WorkPlay.Begin(Career.Developer); // 회사원은 [부업]이 닫혀 "쉬어요"가 따로 보여요
            play.Work.DeclineOvertime();
            var loop = new TownLoop(play.School, play.Rules);
            Assert.That(loop.ClosedForStage(Place.Playground), Is.True, "연 취미가 없어요");
            var assets = UnityEditor.AssetDatabase.LoadAssetAtPath<UiAssets>("Assets/_Project/Art/UI/UiAssets.asset");
            var root = new UnityEngine.GameObject(
                "root", typeof(UnityEngine.RectTransform), typeof(UnityEngine.Canvas));
            try
            {
                var go = new UnityEngine.GameObject("GradeView", typeof(UnityEngine.RectTransform));
                go.transform.SetParent(root.transform, false);
                GradeView view = go.AddComponent<GradeView>();
                view.EnsureBuilt(new UiFactory(assets));
                view.Bind(new PrototypePresenter(play.School, play.Rules, TestData.Schools()).Grade(false));
                view.Map.SetAffordable(loop, play.Work);
                TMP_Text[] texts = view.Map.GetComponentsInChildren<TMP_Text>();
                Assert.That(texts.Select(t => t.text), Does.Not.Contain("쉬어요"));
                TMP_Text note = texts.Single(t => t.text == "2점");
                Assert.That(note.color, Is.Not.EqualTo(UiTheme.DangerInk), "닫힌 빨간 글자가 아니에요");
                view.Map.SetAffordable(loop, null);
                texts = view.Map.GetComponentsInChildren<TMP_Text>();
                Assert.That(texts.Select(t => t.text), Does.Contain("쉬어요"), "직장이 아니면 원래대로");
                Assert.That(texts.Select(t => t.text), Does.Not.Contain("2점"));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        // 사건 날이 밤이면 뜨지 않고 기다렸다가 아침 첫날에 떠요 (결정 388, 달력 개편 1-3).
        [Test]
        public void EventWaitsForMorning()
        {
            int night = FirstNightDay();
            WorkPlay play = WorkPlay.Begin();
            PlanOneEvent(play, night);
            using (TownRig rig = TownRig.AtWork(play))
            {
                TownLoop loop = rig.Loop;
                rig.PassDaysUntil(() => loop.DayIndex > night);
                Assert.That(loop.Asleep, Is.True);
                Assert.That(play.Work.Events.Active, Is.Null, "밤에는 뜨지 않아요");
                Assert.That(rig.Map.TapBubbleShown, Is.False);
                rig.PassDaysUntil(() => !loop.Asleep);
                Assert.That(play.Work.Events.Active, Is.Not.Null, "아침 첫날에 떠요");
                Assert.That(rig.Map.TapBubbleShown, Is.True);
                Assert.That(rig.Map.TapBubbleLabel, Is.EqualTo(UiText.WorkEventLabel(WorkEventKind.ForcedOvertime)));
            }
        }

        // 떠 있던 사건은 밤 동안 남은 시간이 멈추고 말풍선이 감춰졌다가, 아침에 이어져요 (결정 349와 같은 멈춤).
        [Test]
        public void ShownEventFreezesAtNight()
        {
            int night = FirstNightDay();
            WorkPlay play = WorkPlay.Begin();
            PlanOneEvent(play, night - 2);
            using (TownRig rig = TownRig.AtWork(play))
            {
                TownLoop loop = rig.Loop;
                rig.PassDaysUntil(() => play.Work.Events.Active != null);
                rig.PassDaysUntil(() => loop.Asleep);
                float left = play.Work.Events.Active.Remaining;
                Assert.That(left, Is.LessThan(WorkEvents.LifeSeconds));
                rig.PassDay();
                rig.PassDay();
                Assert.That(play.Work.Events.Active.Remaining, Is.EqualTo(left), "밤에는 줄지 않아요");
                Assert.That(rig.Map.TapBubbleShown, Is.False, "밤에는 감춰요");
                rig.PassDaysUntil(() => !loop.Asleep);
                rig.Frame(TownLoop.MaxStep);
                Assert.That(play.Work.Events.Active.Remaining, Is.LessThan(left), "아침에 이어서 줄어요");
                Assert.That(rig.Map.TapBubbleShown, Is.True);
            }
        }

        // 칸의 마지막 밤 주에 날짜가 된 사건은 다음 칸이 시작되는(깨는) 아침에 바로 떠요. 하루 늦지 않아요 (리뷰 Minor 4).
        [Test]
        public void EventDueInFinalNightShowsAtDawn()
        {
            int day = GameCalendar.DaysIn(0) - 3;
            Assert.That(GameCalendar.IsNight(GameCalendar.DayOfYear(0, day)), Is.True);
            WorkPlay play = WorkPlay.Begin();
            PlanOneEvent(play, GameCalendar.DayOfYear(0, day));
            using (TownRig rig = TownRig.AtWork(play))
            {
                TownLoop loop = rig.Loop;
                rig.PassDaysUntil(() => loop.Slot == null);
                Assert.That(play.Work.Events.Active, Is.Null, "밤이라 아직 안 떠요");
                rig.Refill();
                rig.WaitForNextSlot();
                Assert.That(loop.Asleep, Is.False);
                Assert.That(loop.DayIndex, Is.EqualTo(0), "새 칸 첫날 아침");
                Assert.That(play.Work.Events.Active, Is.Not.Null, "깨자마자 떠요");
            }
        }

        // 25일은 늘 밤이에요. 자는 동안에도 월급 글자가 떠요 (결정 391).
        [Test]
        public void PayAtNight()
        {
            int payDay = Enumerable.Range(0, GameCalendar.DaysIn(0))
                .First(d => GameCalendar.Date(0, d).day == WorkRules.PayDay);
            Assert.That(GameCalendar.IsNight(GameCalendar.DayOfYear(0, payDay)), Is.True);
            WorkPlay play = WorkPlay.Begin();
            play.Work.Events.Clear();
            using (TownRig rig = TownRig.AtWork(play))
            {
                TownLoop loop = rig.Loop;
                rig.PassDaysUntil(() => loop.DayIndex > payDay - 1);
                rig.DrainFloats(); // 앞서 뜬 도장 글자가 지나가요 (게시판 61)
                long before = play.School.Money;
                rig.PassDay();
                Assert.That(loop.Asleep, Is.True);
                Assert.That(play.School.Money, Is.GreaterThan(before));
                Assert.That(rig.Grade.Hud.MoneyFloatText, Does.StartWith("+₩"));
                // 첫 월급날이라 업적 글자만 캐릭터 위에 떠요 (구현계획_출석업적 Task 6). 월급 글자는 돈 칩에서만 떠요.
                string firstPay = UiText.AchievementFloat(AchievementTable.Find(AchievementTable.FirstPay));
                Assert.That(rig.Map.FloatText, Is.EqualTo(firstPay), "월급 글자는 캐릭터 위가 아니라 돈 칩에서 떠요");
            }
        }

        // 월급 글자가 뜬 채 다른 화면으로 가면 지워요. 돌아와도 다시 떠오르지 않아요 (최종 리뷰).
        [Test]
        public void PayFloatClearedWhenGradeHides()
        {
            WorkPlay play = WorkPlay.Begin();
            using (TownRig rig = TownRig.AtWork(play))
            {
                rig.Grade.Hud.FloatMoney("+₩1,000,000");
                rig.Call("ShowOnly", rig.Get<ResultView>("_result"));
                rig.Call("ShowOnly", rig.Grade);
                Assert.That(rig.Grade.Hud.MoneyFloatShown, Is.False);
            }
        }

        // 해 안 날로 첫 밤 (3월 25일).
        private static int FirstNightDay() => Enumerable.Range(0, GameCalendar.DaysInYear).First(GameCalendar.IsNight);

        // 앞으로 올 사건을 비우고 강제 야근 하나를 그날로 잡아요 (날 = (int)(r × 365)).
        private static void PlanOneEvent(WorkPlay play, int day)
        {
            play.Work.Events.Clear();
            play.Work.Events.PlanYear(1, 0, 0, new FakeRandom((day + 0.5) / GameCalendar.DaysInYear));
        }

        [Test]
        public void RetiredFinal()
        {
            WorkPlay play = WorkPlay.Begin(borrowed: 10000000);
            play.Year();
            play.Work.Settle();
            string line = play.Presenter().FinalLine();
            Assert.That(line, Does.Contain("테스트 사원"));
            Assert.That(line, Does.Contain("근속 1년"));
            Assert.That(line, Does.Contain($"모은 돈 {UiText.Number(play.School.Money)}원"));
            Assert.That(line, Does.Contain($"남은 학자금 {UiText.Number(play.Work.Loan.Balance)}원"));
        }

        // C6 (결정 345): 60세 결산 때 그 회사 근속이 10년이면 "정년퇴직", 9년이면 "퇴직"이에요. 결산 카드는 결산 전에
        // 그려서 이번 결산까지 센 근속으로 정해요.
        [Test]
        public void RetiredWordNeedsTenYears()
        {
            AssertRetired(WorkPlay.Retiring(10), "정년퇴직이에요");
            AssertRetired(WorkPlay.Retiring(9), "퇴직이에요");
        }

        private static void AssertRetired(WorkPlay play, string moneyWord)
        {
            YearEndReport report = play.Work.Preview();
            string money = play.Presenter().YearEnd(p => { }, () => { }).Lines.Last();
            Assert.That(money.Split('\n')[1], Is.EqualTo($"{moneyWord} · 퇴직금 +{UiText.Number(report.Severance)}원"));
            play.Work.Settle();
            Assert.That(play.Work.IsRetired, Is.True);
        }

        // 사직한 뒤 취준 해의 입원 칸은 월급이 없어서 월급 문구를 빼요 (쓰러짐 경고는 그대로).
        [Test]
        public void LeaveNoticeAfterResignHasNoPay()
        {
            WorkPlay play = WorkPlay.Tenured(1);
            play.Work.RequestResign();
            play.Year();
            play.Work.Settle();
            LeaveNoticeData notice = play.Presenter().Leave(LeaveCause.Collapse, new List<string>());
            Assert.That(notice.Subtitle, Is.EqualTo("이번 칸은 쉬어요"));
            Assert.That(notice.Warning, Is.EqualTo("한 번 더 쓰러지면 인생 1막이 끝나요"));
        }

        // 회사 카드 (결정 345·412): 제목은 회사와 등급, 줄은 직급·근속, 실적·평판·상사 호감, 번아웃이에요 (제안 문구).
        [Test]
        public void CompanyCard()
        {
            WorkPlay play = WorkPlay.Tenured(2);
            play.TiredSlots(2);
            WorkCardData card = play.Presenter().Company(
                () => { }, () => { }, s_mon, () => { }, () => { }, () => { }, () => { }, () => { });
            Assert.That(card.Title, Is.EqualTo("테스트 C급"));
            Assert.That(card.Message.Split('\n'), Is.EqualTo(new[]
            {
                "사원 · 이 회사 2년 · 전체 2년",
                $"실적 {play.Work.Performance} · 평판 {play.Work.Reputation} · 상사 호감 {play.Work.BossFavor}",
                "번아웃 지침 (2/4)",
            }));
        }

        [Test]
        public void CompanyCardAfterTransferCountsBothTenures()
        {
            WorkPlay play = WorkPlay.Tenured(3);
            play.MoveToBrightLabs();
            WorkCardData card = play.Presenter().Company(
                () => { }, () => { }, s_mon, () => { }, () => { }, () => { }, () => { }, () => { });
            string line = card.Message.Split('\n')[0];
            Assert.That(line, Is.EqualTo("사원 · 이 회사 0년 · 전체 3년"));
        }

        [Test]
        public void CompanyCardButtons()
        {
            var clicks = new List<string>();
            WorkPlay play = WorkPlay.Tenured(1);
            WorkCardData card = play.Presenter().Company(
                () => clicks.Add("seek"), () => clicks.Add("resign"), s_mon, () => clicks.Add("weekend"),
                () => clicks.Add("team"), () => clicks.Add("inbox"), () => clicks.Add("off"),
                () => clicks.Add("close"));
            Assert.That(card.Buttons.Select(b => b.Label), Is.EqualTo(
                new[] { "이직 알아보기", "사직서", "주말 출근", "팀", "업무함 0", "연차 (남은 5번)", "닫기" }));
            Assert.That(card.Buttons.Select(b => b.Enabled),
                Is.EqualTo(new[] { true, true, true, true, false, true, true }), "놓친 일이 없으면 업무함은 꺼져요");
            card.Buttons.ForEach(b => b.Click());
            Assert.That(clicks, Is.EqualTo(new[] { "seek", "resign", "weekend", "team", "inbox", "off", "close" }));
        }

        // 연차를 쓸 수 없으면(휴직 중, 다 씀) 꺼지고, 묻는 글은 효과와 남은 날을 알려요 (결정 750).
        [Test]
        public void CompanyCardDaysOff()
        {
            WorkPlay play = WorkPlay.Tenured(1);
            Assert.That(play.Work.TakeDaysOff(false), Is.True);
            WorkCardData card = play.Presenter().Company(
                () => { }, () => { }, s_mon, () => { }, () => { }, () => { }, null, () => { });
            Assert.That(card.Buttons[5].Label, Is.EqualTo("연차 (남은 4번)"));
            Assert.That(card.Buttons[5].Enabled, Is.False);
            Assert.That(play.Presenter().DaysOffMessage(), Is.EqualTo(
                "3일 쉬고 와요. 번아웃은 처음부터 다시 세요\n멘탈 +15 · 실적 −5\n올해 남은 연차 12일"));
        }

        [Test]
        public void CompanyCardSeekIsOffInTheFirstYear()
        {
            WorkPlay play = WorkPlay.Begin();
            WorkCardData card = play.Presenter().Company(
                () => { }, () => { }, s_mon, () => { }, () => { }, () => { }, () => { }, () => { });
            Assert.That(play.Work.CanSeekTransfer, Is.False);
            Assert.That(card.Buttons[0].Enabled, Is.False);
            Assert.That(card.Buttons[1].Enabled, Is.True);
        }

        [Test]
        public void CompanyCardWithResignPendingOffersCancel()
        {
            WorkPlay play = WorkPlay.Tenured(2);
            play.Work.RequestResign();
            WorkCardData card = play.Presenter().Company(
                () => { }, () => { }, s_mon, () => { }, () => { }, () => { }, () => { }, () => { });
            Assert.That(card.Buttons.Select(b => b.Label), Is.EqualTo(
                new[] { "이직 알아보기", "사직 취소", "주말 출근", "팀", "업무함 0", "연차 (남은 5번)", "닫기" }));
            Assert.That(card.Buttons[0].Enabled, Is.False, "사직서를 낸 동안은 이직을 알아볼 수 없어요");
            Assert.That(card.Buttons[1].Enabled, Is.True);
        }

        // 마감(6월 9일)과 야근(3월 4일)을 놓친 판이에요.
        private static WorkPlay TwoMissed()
        {
            WorkPlay play = WorkPlay.Begin(firstYears: 1);
            play.Work.Events.Clear();
            play.Work.Miss(new WorkEvent(WorkEventKind.DeadlineOvertime, 100));
            play.Work.Miss(new WorkEvent(WorkEventKind.ForcedOvertime, 3));
            return play;
        }

        // 업무함 (게시판 48·72, 결정 580): 회사 카드에 수가 보이고, 해 중간에는 날짜 순서 목록과 [닫기]예요.
        [Test]
        public void InboxCardListsMissedWorkByDay()
        {
            WorkPlay play = TwoMissed();
            WorkCardData company = play.Presenter().Company(
                () => { }, () => { }, s_mon, () => { }, () => { }, () => { }, () => { }, () => { });
            Assert.That(company.Buttons[4].Label, Is.EqualTo("업무함 2"));
            Assert.That(company.Buttons[4].Enabled, Is.True);

            InboxItem opened = null;
            WorkCardData mid = play.Presenter().InboxCard(item => opened = item, () => { }, () => { });
            Assert.That(mid.Title, Is.EqualTo("업무함"));
            Assert.That(mid.Buttons.Select(b => b.Label),
                Is.EqualTo(new[] { "3월 4일 · 야근 요청", "6월 9일 · 마감 임박", "닫기" }));
            mid.Buttons[0].Click();
            Assert.That(opened, Is.SameAs(play.Work.Inbox.Items[0]));
        }

        // 해가 끝났으면 [모두 정리]이고 시험보다 먼저예요.
        [Test]
        public void YearEndInboxCardClearsBeforeTheExam()
        {
            WorkPlay play = TwoMissed();
            play.Year();
            WorkCardData end = play.Presenter().InboxCard(item => { }, () => { }, () => { });
            Assert.That(end.Title, Is.EqualTo("올해 남은 일"));
            Assert.That(end.Message, Does.Contain("야근마다 워라밸 +1"));
            Assert.That(end.Buttons.Last().Label, Is.EqualTo("모두 정리"));
            Assert.That(WorkFlow.BeforeSlot(play.Work), Is.EqualTo(WorkStep.Inbox));
            play.Work.ClearInbox();
            Assert.That(WorkFlow.BeforeSlot(play.Work), Is.EqualTo(WorkStep.Exam));
        }

        // 회사 카드의 [주말 출근] 버튼 (결정 375·419): 토·일은 "주말 출근!", 평일은 "주말 출근"이고 늘 켜져 있어요.
        [Test]
        public void CompanyCardWeekend()
        {
            var clicks = new List<string>();
            WorkPresenter presenter = WorkPlay.Tenured(1).Presenter();
            Action weekend = () => clicks.Add("weekend");
            WorkCardData sat = presenter.Company(
                () => { }, () => { }, s_sat, weekend, () => { }, () => { }, () => { }, () => { });
            WorkCardData mon = presenter.Company(
                () => { }, () => { }, s_mon, weekend, () => { }, () => { }, () => { }, () => { });
            Assert.That(sat.Buttons[2].Label, Is.EqualTo("주말 출근!"));
            Assert.That(mon.Buttons[2].Label, Is.EqualTo("주말 출근"));
            Assert.That(sat.Buttons[2].Enabled && mon.Buttons[2].Enabled, Is.True, "평일에도 눌러 이유를 봐요");
            Assert.That(sat.Buttons.Count, Is.LessThanOrEqualTo(WorkCardData.MaxButtons));
            sat.Buttons[2].Click();
            Assert.That(clicks, Is.EqualTo(new[] { "weekend" }));
        }

        private static WorkCardData WeekendCard(WorkPlay play, DateTime today, bool onLeave = false,
            Action<WeekendItem> exchange = null)
        {
            return play.Presenter().Weekend(today, onLeave, () => { }, exchange ?? (item => { }), () => { });
        }

        // 주말 카드 (결정 133·376, 인생 초안 3-5): 수당이 없으면 교환 버튼이 꺼져요 (문구는 모두 제안).
        [Test]
        public void WeekendCardOpen()
        {
            WorkCardData card = WeekendCard(WorkPlay.Tenured(1), s_sat);
            Assert.That(card.Title, Is.EqualTo("주말 출근"));
            Assert.That(card.Message, Is.EqualTo("오늘은 토요일이에요 · 주말 수당 0개"));
            Assert.That(card.Buttons.Select(b => b.Label), Is.EqualTo(new[]
            {
                "출근하기 (실적 +2 · 수당 +1)", "커피 (수당 1) 체력 +5", "영양제 (수당 2) 체력 +10",
                "휴식권 (수당 3) 번아웃 −1 · 멘탈 +10", "닫기",
            }));
            Assert.That(card.Buttons.Select(b => b.Enabled), Is.EqualTo(new[] { true, false, false, false, true }));
            Assert.That(card.Buttons.Count, Is.LessThanOrEqualTo(WorkCardData.MaxButtons));
        }

        [Test]
        public void WeekendCardReasons()
        {
            WorkPlay play = WorkPlay.Tenured(1);
            WorkCardData mon = WeekendCard(play, s_mon);
            Assert.That(mon.Message.Split('\n'), Is.EqualTo(new[]
            {
                "오늘은 월요일이에요 · 주말 수당 0개", "토·일에만 출근할 수 있어요",
            }));
            Assert.That(mon.Buttons[0].Enabled, Is.False);
            Assert.That(WeekendCard(play, s_sat, true).Message, Does.EndWith("\n휴직 중이에요"));
            Assert.That(WeekendCard(play, s_sat, true).Buttons[0].Enabled, Is.False);
            play.Work.WorkWeekend(s_sat, false);
            WorkCardData done = WeekendCard(play, s_sat);
            Assert.That(done.Message.Split('\n'), Is.EqualTo(new[]
            {
                "오늘은 토요일이에요 · 주말 수당 1개", "오늘은 이미 출근했어요",
            }));
            Assert.That(done.Buttons[0].Enabled, Is.False);
            Assert.That(done.Buttons[1].Enabled, Is.True, "수당 1개면 커피는 바꿀 수 있어요");
        }

        [Test]
        public void WeekendCardNotWorkingHasAReason()
        {
            WorkPlay play = WorkPlay.Begin();
            play.Year();
            play.Work.RequestResign();
            play.Work.Settle();
            WorkCardData card = WeekendCard(play, s_sat);
            Assert.That(card.Message.Split('\n')[1], Is.EqualTo("지금은 회사에 다니지 않아요"));
            Assert.That(card.Buttons[0].Enabled, Is.False);
        }

        [Test]
        public void WeekendCardTokens()
        {
            WorkPlay play = WorkPlay.Tenured(1);
            foreach (DateTime day in new[] { s_sat, s_sat.AddDays(1), s_sat.AddDays(7) })
            {
                Assert.That(play.Work.WorkWeekend(day, false), Is.True);
            }

            var picked = new List<WeekendItem>();
            WorkCardData card = WeekendCard(play, s_mon, false, picked.Add);
            Assert.That(card.Message.Split('\n')[0], Is.EqualTo("오늘은 월요일이에요 · 주말 수당 3개"));
            Assert.That(card.Buttons.Select(b => b.Enabled), Is.EqualTo(new[] { false, true, true, true, true }));
            card.Buttons.Skip(1).Take(3).ToList().ForEach(b => b.Click());
            Assert.That(picked, Is.EqualTo(new[] { WeekendItem.Coffee, WeekendItem.Vitamin, WeekendItem.RestTicket }));
        }

        [Test]
        public void WeekendCardWorkAndCloseButtons()
        {
            var clicks = new List<string>();
            WorkCardData card = WorkPlay.Tenured(1).Presenter().Weekend(
                s_sat, false, () => clicks.Add("work"), item => clicks.Add("item"), () => clicks.Add("close"));
            card.Buttons[0].Click();
            card.Buttons[4].Click();
            Assert.That(clicks, Is.EqualTo(new[] { "work", "close" }));
        }

        [Test]
        public void DayNamesAndWeekendTexts()
        {
            var week = new[]
            {
                DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday,
                DayOfWeek.Saturday, DayOfWeek.Sunday,
            };
            Assert.That(week.Select(UiText.DayName), Is.EqualTo(new[]
            {
                "월요일", "화요일", "수요일", "목요일", "금요일", "토요일", "일요일",
            }));
            Assert.That(UiText.WeekendBlockText(WeekendBlock.None), Is.Empty);
            Assert.That(UiText.WeekendBlockText(WeekendBlock.NotWeekend), Is.EqualTo("토·일에만 출근할 수 있어요"));
            Assert.That(UiText.WeekendBlockText(WeekendBlock.DoneToday), Is.EqualTo("오늘은 이미 출근했어요"));
            Assert.That(UiText.WeekendBlockText(WeekendBlock.OnLeave), Is.EqualTo("휴직 중이에요"));
            Assert.That(UiText.WeekendItemLabel(WeekendItem.Coffee), Is.EqualTo("커피 (수당 1) 체력 +5"));
            Assert.That(UiText.WeekendWorked(), Is.EqualTo("주말 출근 · 실적 +2 · 수당 +1"));
        }

        [Test]
        public void BurnoutNames()
        {
            Assert.That(UiText.BurnoutName(BurnoutStage.Normal), Is.EqualTo("정상"));
            Assert.That(UiText.BurnoutName(BurnoutStage.Tired), Is.EqualTo("피곤"));
            Assert.That(UiText.BurnoutName(BurnoutStage.Exhausted), Is.EqualTo("지침"));
            Assert.That(UiText.BurnoutName(BurnoutStage.Burnout), Is.EqualTo("번아웃"));
            Assert.That(UiText.CompanyTitle("다솜테크", "C"), Is.EqualTo("다솜테크 C급"));
        }

        // 사직서 확인 카드: 퇴직금은 올해 결산까지 센 근속(7년이면 8년)이에요 (결정 345).
        [Test]
        public void ResignCard()
        {
            WorkPlay play = WorkPlay.Tenured(7);
            var clicks = new List<string>();
            WorkCardData card = play.Presenter().ResignConfirm(() => clicks.Add("quit"), () => clicks.Add("stay"));
            Assert.That(card.Title, Is.EqualTo("사직서를 낼까요?"));
            Assert.That(card.Message.Split('\n'), Is.EqualTo(new[]
            {
                $"퇴직금 {UiText.Number(play.Work.MonthlyPay * 8)}원 (이 회사 8년)",
                "올해 결산 뒤에 그만둬요",
                "정년퇴직은 60세 때 다니는 회사에 10년 이상이어야 해요",
            }));
            Assert.That(card.Buttons.Select(b => b.Label), Is.EqualTo(new[] { "그만두기", "남기" }));
            card.Buttons.ForEach(b => b.Click());
            Assert.That(clicks, Is.EqualTo(new[] { "quit", "stay" }));
        }

        [Test]
        public void TransferOfferCard()
        {
            var clicks = new List<string>();
            WorkPlay play = WorkPlay.Tenured(2);
            WorkCardData card = play.Presenter()
                .TransferOffer("D", 2_000_000, () => clicks.Add("interview"), () => clicks.Add("stay"));
            Assert.That(card.Title, Is.EqualTo("이직 제안"));
            Assert.That(card.Message, Is.EqualTo("꿈틀소프트 D급에서 같이 일하자는 제안이 왔어요\n"
                + $"지금 연봉 {UiText.Number(play.Work.MonthlyPay * 12L)}원\n새 연봉 24,000,000원\n면접을 볼까요?"));
            Assert.That(card.Buttons.Select(b => b.Label), Is.EqualTo(new[] { "면접 보기", "남기" }));
            card.Buttons.ForEach(b => b.Click());
            Assert.That(clicks, Is.EqualTo(new[] { "interview", "stay" }));
        }

        // 옮긴 카드: 새 회사, 월급 변화(옛 월급 → 새 월급), 옛 회사 퇴직금이에요. 퇴직금이 없으면(재입사) 그 줄이 없어요.
        [Test]
        public void MovedCard()
        {
            WorkPlay play = WorkPlay.Tenured(2);
            int oldPay = play.Work.MonthlyPay;
            int severance = play.MoveToBrightLabs();
            var closed = 0;
            WorkCardData card = play.Presenter().Moved(severance, () => closed++, oldPay);
            Assert.That(card.Title, Is.EqualTo("반짝랩스 A급으로 옮겼어요"));
            Assert.That(card.Message.Split('\n'), Is.EqualTo(new[]
            {
                $"월급 {UiText.Number(oldPay)}원 → {UiText.Number(play.Work.MonthlyPay)}원",
                $"퇴직금 +{UiText.Number(severance)}원",
            }));
            Assert.That(severance, Is.EqualTo(oldPay * 2));
            card.Buttons[0].Click();
            Assert.That(closed, Is.EqualTo(1));
            Assert.That(play.Presenter().Moved(0, () => { }, oldPay).Message, Does.Not.Contain("퇴직금"));
        }

        // 옛 월급을 모르면(0) 화살표 없이 새 월급 한 줄만 보여요.
        [Test]
        public void MovedCardWithoutOldPayShowsOnlyTheNewPay()
        {
            WorkPlay play = WorkPlay.Tenured(2);
            play.MoveToBrightLabs();
            string[] lines = play.Presenter().Moved(0, () => { }).Message.Split('\n');
            Assert.That(lines, Is.EqualTo(new[] { $"월급 {UiText.Number(play.Work.MonthlyPay)}원" }));
        }

        [Test]
        public void LeaveNotice()
        {
            var recovery = new List<string> { "체력 +30", "멘탈 +30", "건강 +20" };
            WorkPresenter presenter = WorkPlay.Begin().Presenter();
            LeaveNoticeData collapse = presenter.Leave(LeaveCause.Collapse, recovery);
            Assert.That(collapse.Title, Is.EqualTo("쓰러져서 휴직해요"));
            Assert.That(collapse.Warning, Is.EqualTo("한 번 더 쓰러지면 인생 1막이 끝나요"));
            LeaveNoticeData burnout = presenter.Leave(LeaveCause.Burnout, recovery);
            Assert.That(burnout.Title, Is.EqualTo("번아웃으로 휴직해요"));
            Assert.That(burnout.Warning, Is.Empty);
            foreach (LeaveNoticeData notice in new[] { collapse, burnout })
            {
                Assert.That(notice.Subtitle, Is.EqualTo("이번 칸은 쉬어요 · 월급은 그대로 나와요"));
                Assert.That(notice.Recovery, Is.EqualTo(recovery));
            }
        }

        [Test]
        public void YearEndResignLine()
        {
            WorkPlay play = WorkPlay.Tenured(2);
            play.Year();
            play.Work.RequestResign();
            YearEndReport report = play.Work.Preview();
            List<string> lines = play.Presenter().YearEnd(p => { }, () => { }).Lines;
            string money = lines.Last();
            Assert.That(report.Resigned, Is.True);
            Assert.That(lines[1], Is.EqualTo("승진 · 사직하는 해라 심사가 없어요"), "결정 418");
            Assert.That(money, Does.Contain($"사직 · 퇴직금 +{UiText.Number(report.Severance)}원"));
            Assert.That(money, Does.Not.Contain("정년퇴직"));
        }

        // 네 칸 모두 육아 칸인 해는 심사가 없어서 승진 줄이 그렇게 말해요. 직급 근속은 늘지 않아요 (결정 481).
        [Test]
        public void YearEndFullLeaveLine()
        {
            WorkPlay play = WorkPlay.Tenured(1);
            int years = play.Work.YearsInRank;
            play.Work.StartParentalLeave(4);
            for (var i = 0; i < GameCalendar.SlotsPerYear; i++)
            {
                Assert.That(play.School.BeginSlot().IsParenting, Is.True);
                play.School.ConfirmParenting();
            }

            List<string> lines = play.Presenter().YearEnd(p => { }, () => { }).Lines;
            Assert.That(lines[1], Is.EqualTo("승진 · 육아휴직 해라 심사가 없어요"));
            play.Work.Settle();
            Assert.That(play.Work.YearsInRank, Is.EqualTo(years));
        }

        // 시간 칩은 직장 재직 중 마을 화면에서만 눌러요 (결정 412). 학교·취준·사직한 뒤는 아니에요.
        [Test]
        public void TimeChipTappableAtWork()
        {
            WorkPlay play = WorkPlay.Begin();
            var town = new PrototypePresenter(play.School, play.Rules, TestData.Schools());
            town.SetWork(play.Work);
            Assert.That(town.Grade(false).Hud.TimeTappable, Is.True);
            Assert.That(play.Presenter().YearEnd(p => { }, () => { }).Hud.TimeTappable, Is.False, "결산 칩 줄은 아니에요");
            play.Year();
            play.Work.RequestResign();
            play.Work.Settle();
            Assert.That(play.Work.Resigned, Is.True);
            Assert.That(town.Grade(false).Hud.TimeTappable, Is.False, "사직 결산 뒤");
        }

        [Test]
        public void TimeChipIsNotTappableInSchoolOrJobPrep()
        {
            var rules = TestData.Rules();
            var school = new SchoolLifeSession(TestData.Choices(), TestData.Schools(), rules, new FakeRandom());
            school.Start(4, "male", TestData.GeneralHigh);
            var highSchool = new PrototypePresenter(school, rules, TestData.Schools());
            Assert.That(highSchool.Grade(false).Hud.TimeTappable, Is.False);
            JobPlay prep = JobPlay.Graduated("female");
            var town = new PrototypePresenter(prep.School, prep.Rules, TestData.Schools());
            Assert.That(town.Grade(false).Hud.TimeTappable, Is.False, "취준");
        }
    }

    // 결산 카드의 돈 줄 (구현계획_돈메뉴 M18): 학자금 줄 뒤, 한 해 월급 줄 앞이에요.
    public sealed class PresenterWorkMoneyLineTests
    {
        private static FinanceSession Finance(WorkPlay play)
        {
            // 해 시작 뽑기가 모두 0.5라 모든 기업이 해마다 +5%예요 (기업 +5%, 업종 뉴스 0).
            return new FinanceSession(play.School, new FakeRandom(Enumerable.Repeat(0.5, 21).ToArray()));
        }

        private static void MonthEnds(FinanceSession finance, int count)
        {
            int done = 0;
            for (int slot = 0; slot < GameCalendar.SlotsPerYear && done < count; slot++)
            {
                for (int day = 0; day < GameCalendar.DaysIn(slot) && done < count; day++)
                {
                    if (GameCalendar.IsMonthEnd(slot, day))
                    {
                        finance.PassDay(slot, day, false);
                        done++;
                    }
                }
            }
        }

        private static List<string> Lines(WorkPlay play, FinanceSession finance)
        {
            WorkPresenter presenter = play.Presenter();
            presenter.SetFinance(finance);
            return presenter.YearEnd(p => { }, () => { }).Lines;
        }

        [Test]
        public void YearEndMoneyLines()
        {
            WorkPlay play = WorkPlay.Begin(borrowed: 10_000_000);
            play.Year();
            FinanceSession finance = Finance(play);
            play.School.AddMoney(5_000_000);
            Assert.AreEqual(30_000, finance.BuyStock(0, 30_000));
            Assert.IsTrue(finance.PutDeposit(1_200_000));
            MonthEnds(finance, 12);

            List<string> lines = Lines(play, finance);

            int loan = lines.FindIndex(l => l.StartsWith("학자금 이자"));
            int money = lines.FindIndex(l => l.StartsWith("한 해 월급"));
            Assert.That(lines[loan + 1], Is.EqualTo("투자 주식 +5% · 예금 이자 +36,000원"));
            Assert.That(money, Is.EqualTo(loan + 2));
        }

        [Test]
        public void SavingLineShowsMonthsAndPaid()
        {
            WorkPlay play = WorkPlay.Begin();
            play.Year();
            FinanceSession finance = Finance(play);
            play.School.AddMoney(50_000_000);
            Assert.IsTrue(finance.JoinSaving(500_000));
            for (int i = 0; i < 24; i++)
            {
                finance.PassDay(0, 24, true);
            }

            List<string> lines = Lines(play, finance);

            int index = lines.IndexOf("적금 24/36달 · 넣은 돈 12,000,000원");
            Assert.That(index, Is.GreaterThanOrEqualTo(0));
            Assert.That(lines[index + 1], Does.StartWith("한 해 월급"));
            Assert.That(lines.Any(l => l.StartsWith("투자 주식") || l.Contains("예금 이자")), Is.False);
        }

        [Test]
        public void StockOnlyOrDepositOnly()
        {
            WorkPlay stock = WorkPlay.Begin();
            stock.Year();
            FinanceSession onlyStock = Finance(stock);
            stock.School.AddMoney(1_000_000);
            onlyStock.BuyStock(0, 30_000);
            Assert.That(Lines(stock, onlyStock), Does.Contain("투자 주식 +5%"));

            WorkPlay deposit = WorkPlay.Begin();
            deposit.Year();
            FinanceSession onlyDeposit = Finance(deposit);
            deposit.School.AddMoney(2_000_000);
            onlyDeposit.PutDeposit(1_200_000);
            MonthEnds(onlyDeposit, 12);
            Assert.That(Lines(deposit, onlyDeposit), Does.Contain("예금 이자 +36,000원"));
        }

        [Test]
        public void NoMoneyLinesWithoutHoldings()
        {
            WorkPlay play = WorkPlay.Begin();
            play.Year();
            List<string> plain = play.Presenter().YearEnd(p => { }, () => { }).Lines;

            List<string> empty = Lines(play, Finance(play));
            WorkPresenter cleared = play.Presenter();
            cleared.SetFinance(null);

            Assert.That(empty, Is.EqualTo(plain));
            Assert.That(cleared.YearEnd(p => { }, () => { }).Lines, Is.EqualTo(plain));
            Assert.That(plain.Any(l => l.StartsWith("투자") || l.StartsWith("적금")), Is.False);
        }

        // 집이 있으면 결산 카드 돈 줄 뒤에 "내 집 515,000,000원 · 산 값보다 +3%"(산 뒤 누적 변화)예요. 집이 없으면 줄이 없어요 (H13).
        [Test]
        public void YearEndHouseLine()
        {
            WorkPlay play = WorkPlay.Begin();
            play.Year();
            FinanceSession finance = Finance(play);
            Assert.That(Lines(play, finance).Any(l => l.StartsWith("내 집")), Is.False, "집이 없어요");

            finance.Housing.BuyHome(500_000_000, 350_000_000);
            finance.Housing.House.Roll(new FakeRandom(8.0 / 13)); // +3%
            List<string> lines = Lines(play, finance);

            int money = lines.FindIndex(l => l.StartsWith("한 해 월급"));
            Assert.That(lines[money + 1], Is.EqualTo("내 집 515,000,000원 · 산 값보다 +3%"));
            Assert.That(lines.Count, Is.EqualTo(money + 2), "돈 줄 바로 뒤가 마지막이에요");
            finance.Housing.House.Roll(new FakeRandom(0.0)); // −5%
            Assert.That(Lines(play, finance).Last(), Is.EqualTo("내 집 489,250,000원 · 산 값보다 −2%"));
        }

        // 비혼이면 결산 카드 맨 끝에 취미 줄이 붙어요 (결정 474). 결혼했거나 미혼이면 없어요. 줄을 그려도 멘탈은 그대로예요.
        [Test]
        public void YearEndHobbyLine()
        {
            WorkPlay play = WorkPlay.Begin();
            play.Year();
            FinanceSession finance = Finance(play);
            Assert.That(Lines(play, finance).Any(l => l.StartsWith("취미")), Is.False, "아직 미혼이에요");

            finance.Family.StayUnmarried();
            int mental = play.School.Gauges.Get(NthLife.Gauges.GaugeType.Mental);
            List<string> lines = Lines(play, finance);

            Assert.That(lines.Last(), Is.EqualTo("취미 시간 +1칸 · 멘탈 +8"));
            Assert.That(play.School.Gauges.Get(NthLife.Gauges.GaugeType.Mental), Is.EqualTo(mental));
        }

        [Test]
        public void LinesDoNotChangeTheMoney()
        {
            WorkPlay play = WorkPlay.Begin();
            play.Year();
            FinanceSession finance = Finance(play);
            play.School.AddMoney(5_000_000);
            finance.BuyStock(0, 30_000);
            finance.PutDeposit(1_000_000);
            long money = play.School.Money;
            long balance = finance.Deposit.Balance;

            Lines(play, finance);
            Lines(play, finance);

            Assert.That(play.School.Money, Is.EqualTo(money));
            Assert.That(finance.Deposit.Balance, Is.EqualTo(balance));
            Assert.That(finance.Market.Month, Is.EqualTo(0));
        }
    }

    /// <summary>직장 화면 테스트가 함께 쓰는 판 진행 도우미예요 (Core의 WorkSessionTests 도우미와 같은 칸 진행).</summary>
    internal sealed class WorkPlay
    {
        public SchoolLifeSession School { get; private set; }
        public WorkSession Work { get; private set; }
        public PrototypeRulesData Rules { get; private set; }

        /// <summary>고교 3년·취준 한 해를 마치고 직장을 시작해요. 진로 능력치는 40이에요.</summary>
        public static WorkPlay Begin(Career career = Career.Office, int borrowed = 0, int ability = 40,
            int firstYears = 4, IRandom random = null, int leaveYears = 0, int basePay = 2000000)
        {
            var play = new WorkPlay { Rules = TestData.Rules() };
            play.PrepareSchool(leaveYears);
            var start = new WorkStart
            {
                CompanyGrade = "C", CompanyName = "테스트", Career = career, Education = Education.University,
                BasePay = basePay, FirstPromotionYears = firstYears,
            };
            GaugeType abilityType = JobPrepRules.CareerAbility(career, Education.University);
            play.School.AddGauge(abilityType, ability - play.School.Gauges.Get(abilityType));
            var loan = new LoanLedger();
            loan.Borrow(borrowed);
            play.Work = random == null
                ? new WorkSession(play.School, start, loan)
                : new WorkSession(play.School, start, loan, random);
            play.Work.Begin();
            return play;
        }

        // 고교 3년·취준 한 해를 마치고 휴직 해를 leaveYears 더해요 (나이만 늘어요, 21 + leaveYears세에 입사).
        private void PrepareSchool(int leaveYears)
        {
            School = new SchoolLifeSession(TestData.Choices(), TestData.Schools(), Rules, new FakeRandom());
            School.Start(4, "male", TestData.GeneralHigh);
            PlayRandom(3 * GameCalendar.SlotsPerYear);
            School.AddJobPrepYear();
            PlayRandom(GameCalendar.SlotsPerYear);
            for (var i = 0; i < leaveYears; i++)
            {
                School.AddLeaveYear();
            }

            Refill();
        }

        /// <summary>
        /// 그 회사 근속 companyYears년째 해가 60세 정년 결산을 기다리는 판이에요 (사원, 시험 없음). 결산하면 그 회사 근속이
        /// companyYears년이에요 (WorkTransferTests.FullTenureBoundary와 같은 나이).
        /// </summary>
        public static WorkPlay Retiring(int companyYears)
        {
            WorkPlay play = Begin(firstYears: 20, leaveYears: WorkRules.RetireAge - 21 - companyYears);
            for (var year = 0; year < companyYears; year++)
            {
                play.Year();
                if (play.Work.Preview().Retired)
                {
                    break;
                }

                play.Work.Settle();
            }

            Assert.That(play.Work.CompanyYears + 1, Is.EqualTo(companyYears));
            return play;
        }

        /// <summary>첫 승진을 한 해로 줄이고 시험 만점으로 대리(2단계)가 된 판이에요.</summary>
        public static WorkPlay AtLevelTwo() => AtLevel(2);

        /// <summary>해마다 시험 만점으로 그 직급 단계가 될 때까지 지나요 (첫 승진 한 해). 트랙은 고르지 않아요.</summary>
        public static WorkPlay AtLevel(int level, Career career = Career.Office, int basePay = 2000000)
        {
            WorkPlay play = Begin(career, ability: 84, firstYears: 1, basePay: basePay);
            play.ClimbTo(level);
            return play;
        }

        /// <summary>그 직급 단계가 될 때까지 해마다 시험 만점으로 결산해요. 서버 증설 권유는 넘겨요.</summary>
        public void ClimbTo(int level)
        {
            for (var year = 0; year < 30 && Work.Level < level; year++)
            {
                if (Work.ServerOfferPending)
                {
                    Work.ChooseServers(false);
                }

                Year();
                if (Work.ExamDue)
                {
                    Work.RecordExam(100);
                }

                Work.Settle();
            }

            Assert.That(Work.Level, Is.EqualTo(level));
        }

        /// <summary>첫 승진이 멀어서(20년) 사원인 채로 그 햇수만큼 해마다 결산해요. 그 회사 근속과 전체 근속이 같아요.</summary>
        public static WorkPlay Tenured(int years)
        {
            WorkPlay play = Begin(firstYears: 20);
            for (var year = 0; year < years; year++)
            {
                play.Year();
                play.Work.Settle();
            }

            return play;
        }

        /// <summary>멘탈 29로 끝난 칸을 count개 지나요 (번아웃 연속이 그만큼 늘어요).</summary>
        public void TiredSlots(int count)
        {
            for (var i = 0; i < count; i++)
            {
                TiredSlot();
            }
        }

        private void TiredSlot()
        {
            Refill();
            School.BeginSlot();
            School.BeginAccrualAt(Place.Home, School.PickForPlace(Place.Home));
            int days = GameCalendar.DaysIn(School.SlotInYear);
            for (var day = 0; day < days; day++)
            {
                School.AccrueDay(day, days);
            }

            School.Gauges.Set(GaugeType.Mental, WorkRules.BurnoutMental - 1);
            School.CompleteAccrual();
        }

        /// <summary>이직을 알아보고 A급 반짝랩스(기본 월급 3,801,710원, 같은 진로)로 옮겨요. 옛 회사 퇴직금을 돌려줘요.</summary>
        public int MoveToBrightLabs()
        {
            Work.BeginTransfer();
            return Work.ChangeCompany(new WorkStart
            {
                CompanyGrade = "A", CompanyName = "반짝랩스", Career = Work.Career, Education = Education.University,
                BasePay = 3801710, FirstPromotionYears = 4,
            });
        }

        public WorkPresenter Presenter() => new WorkPresenter(School, Work, Rules);

        // 해 일정 뽑기가 먼저 쓰는 NextDouble 수예요 (WorkDeveloperTests와 같아요).
        private static readonly int PlanDraws = WorkRules.ForcedCount(false) + WorkRules.DeadlinePerYear
            + WorkRules.OutageCount(Career.Developer, false);

        /// <summary>
        /// 개발자로 입사해요. cardRolls는 일정 뽑기 뒤에 스택 카드 굴림으로 쓰여요. 첫 승진은 9년 뒤라
        /// 승진 시험이 끼지 않아요.
        /// </summary>
        public static WorkPlay Developer(double[] cardRolls, int borrowed = 0)
        {
            double[] rolls = new double[PlanDraws].Concat(cardRolls).ToArray();
            return Begin(Career.Developer, borrowed, firstYears: 9, random: new FakeRandom(rolls));
        }

        // 칸 몫은 한 해 4칸이 1·0·1·1이라, 몫이 있는 보기는 4칸을 모두 같은 보기로 해야 맞아요 (결정 397).
        private void DoYear(string choiceId, int slots = 4)
        {
            for (var slot = 0; slot < slots; slot++)
            {
                Do(choiceId);
            }
        }

        /// <summary>첫 해 [공부] 세 칸(몫 1·0·1)으로 클라우드 카드가 2장인 판이에요 (굴림 0.9는 늘 남은 종류의 맨 뒤).</summary>
        public static WorkPlay CloudTwo()
        {
            WorkPlay play = Developer(new[] { 0.9, 0.9 });
            play.DoYear(WorkSession.StudyCodingId, 3);
            return play;
        }

        /// <summary>첫 해 앱 네 칸(몫 1·0·1·1)으로 앱이 3/6인 판이에요.</summary>
        public static WorkPlay AppThree()
        {
            WorkPlay play = Developer(new double[0]);
            play.DoYear(WorkSession.AppId);
            return play;
        }

        /// <summary>
        /// 첫 해 [공부] 네 칸(카드 언어 2·프레임워크 1), 둘째·셋째 해 첫 칸 리팩토링(보너스 +2)을 하고
        /// 해마다 결산해서 부채 30인 여섯째 해에 와요.
        /// </summary>
        public static WorkPlay DebtThirty(int borrowed = 0)
        {
            WorkPlay play = Developer(new[] { 0.0, 0.0, 0.5 }, borrowed);
            play.DoYear(WorkSession.StudyCodingId);
            play.Work.Settle();
            for (var year = 0; year < 4; year++)
            {
                if (year < 2)
                {
                    play.RefactorThenRest();
                }
                else
                {
                    play.Year();
                }

                play.Work.Settle();
            }

            return play;
        }

        // 첫 칸은 리팩토링, 남은 칸은 [집]으로 한 해를 지나요.
        private void RefactorThenRest()
        {
            Do(WorkSession.RefactorId);
            for (var slot = 1; slot < GameCalendar.SlotsPerYear; slot++)
            {
                Slot(Place.Home);
            }
        }

        /// <summary>그 보기로 칸 하나를 끝까지 지나요.</summary>
        public void Do(string choiceId)
        {
            ChoiceData choice = Array.Find(TestData.Choices().choices, c => c.id == choiceId);
            Refill();
            School.BeginSlot();
            School.ChooseAtPlace(Places.Of(choice), choice);
        }

        /// <summary>칸 하나를 그 장소로 지나요.</summary>
        public void Slot(Place place)
        {
            Refill();
            School.BeginSlot();
            School.ChooseAtPlace(place, School.PickForPlace(place));
        }

        /// <summary>한 해(칸 4개)를 집에서 쉬어 지나요.</summary>
        public void Year()
        {
            for (var i = 0; i < GameCalendar.SlotsPerYear; i++)
            {
                Slot(Place.Home);
            }
        }

        private void PlayRandom(int count)
        {
            for (var i = 0; i < count; i++)
            {
                School.Choose(School.BeginSlot().Affordable[0]);
            }
        }

        private void Refill()
        {
            foreach (GaugeType type in GaugeTypes.Survival)
            {
                School.Gauges.Set(type, 100);
            }
        }
    }
}
