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
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace NthLife.UI.Tests
{
    /// <summary>
    /// 취업 화면(SCR-35 진로, SCR-36 회사, SCR-15·14 문항, 결과, POP-20, SCR-37 입사)에 보여 줄 값이에요
    /// (취업 구현 계획 Task 8). 문구는 모두 초안이에요.
    /// </summary>
    public sealed class PresenterJobTests
    {
        private static readonly string[] s_styleWords =
        {
            "협업", "도전", "안정", "cooperation", "challenge", "stability",
        };

        [Test]
        public void CareerPickShowsMilitaryOnlyWhenAllowed()
        {
            JobPlay male = JobPlay.HighSchoolOnly("male");
            var picked = new List<Career>();
            var served = 0;
            CareerPickScreenData data = male.Presenter().CareerPick(picked.Add, () => served++);
            Assert.That(data.Title, Is.EqualTo("어떤 일을 해 볼까요?"));
            Assert.That(data.CanServe, Is.True);
            Assert.That(data.ServeLabel, Is.EqualTo("병역 가기"));
            Assert.That(data.Options.Select(o => o.Label), Is.EqualTo(new[]
            {
                "개발자 · 코딩 테스트를 봐요", "회사원 · 기술 실력이 중요해요", "공무원 · 필기 시험을 봐요",
            }));
            data.Options.ForEach(option => option.Pick());
            data.Serve();
            Assert.That(picked, Is.EqualTo(new[] { Career.Developer, Career.Office, Career.Civil }));
            Assert.That(served, Is.EqualTo(1));
            JobPlay female = JobPlay.HighSchoolOnly("female");
            Assert.That(female.Presenter().CareerPick(c => { }, () => { }).CanServe, Is.False);
        }

        [Test]
        public void CareerPickShowsLockedCareersWithoutAButton()
        {
            JobPlay play = JobPlay.HighSchoolOnly("female");

            CareerPickScreenData data = play.Presenter().CareerPick(c => { }, () => { });

            Assert.That(data.Locked, Is.EqualTo(new[]
            {
                "연구원 · 4년제 대학을 졸업하면 열려요", "자영업 · 준비 중이에요",
            }));
        }

        [Test]
        public void GraduatesCanPickTheResearcher()
        {
            JobPlay play = JobPlay.Graduated("female");

            CareerPickScreenData data = play.Presenter().CareerPick(c => { }, () => { });

            Assert.That(data.Options.Select(o => o.Label), Does.Contain("연구원 · 수리·과학 실력이 중요해요"));
        }

        [Test]
        public void OfficeLineNamesTheRealAbility()
        {
            Assert.That(OfficeLabel(JobPlay.HighSchoolOnly("female")), Is.EqualTo("회사원 · 기술 실력이 중요해요"),
                "고졸은 진로와 상관없이 기술이에요 (결정 110)");
            Assert.That(OfficeLabel(JobPlay.Graduated("female")), Is.EqualTo("회사원 · 언어 실력이 중요해요"));
        }

        private static string OfficeLabel(JobPlay play) =>
            play.Presenter().CareerPick(c => { }, () => { }).Options.First(o => o.Career == Career.Office).Label;

        [Test]
        public void CodeTextKeepsHangulOutOfNarrowSpacing()
        {
            const string code = "s = \"가나\" < 3";
            string text = QuizView.CodeText(code);
            Assert.That(text, Is.EqualTo("<mspace=0.6em><noparse>s = \"</noparse></mspace>"
                + "<mspace=1.2em><noparse>가나</noparse></mspace>"
                + "<mspace=0.6em><noparse>\" < 3</noparse></mspace>"));
            const string tags = "</?(mspace|noparse)[^>]*>";
            string plain = System.Text.RegularExpressions.Regex.Replace(text, tags, string.Empty);
            Assert.That(plain, Is.EqualTo(code), "조각을 이으면 원래 코드예요");
            Assert.That(QuizView.CodeText("a\n  b"), Is.EqualTo("<mspace=0.6em><noparse>a\n  b</noparse></mspace>"));
        }

        [Test]
        public void QuizScrollsBackToTheTop()
        {
            JobPlay play = JobPlay.Graduated("female");
            play.ReachSeason(Career.Developer);
            JobApplication app = play.Job.Apply("C");
            var assets = AssetDatabase.LoadAssetAtPath<UiAssets>("Assets/_Project/Art/UI/UiAssets.asset");
            var root = new GameObject("root", typeof(RectTransform), typeof(Canvas));
            try
            {
                var go = new GameObject("QuizView", typeof(RectTransform));
                go.transform.SetParent(root.transform, false);
                QuizView view = go.AddComponent<QuizView>();
                view.EnsureBuilt(new UiFactory(assets));
                RectTransform content = view.GetComponentInChildren<ScrollRect>().content;
                content.anchoredPosition = new Vector2(0f, 500f);
                view.Bind(play.Presenter().Quiz(app.CodingTest, JobPresenter.CodingTitle, i => { }));
                Assert.That(content.anchoredPosition.y, Is.EqualTo(0f), "새 문항은 맨 위부터 보여요");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void MilitaryPopupNotWhileServing()
        {
            JobPlay male = JobPlay.HighSchoolOnly("male");
            male.ReachSeason(Career.Office);
            male.ApplyAndDecide("E", true);
            JobPresenter presenter = male.Presenter();
            Assert.That(presenter.MilitaryBeforeHire, Is.True);
            SpanLoop span = male.Job.StartMilitary();
            Assert.That(presenter.MilitaryBeforeHire, Is.False, "병역 중에는 POP-20을 다시 띄우지 않아요");
            span.RunToEnd();
            Assert.That(presenter.MilitaryBeforeHire, Is.False);
        }

        [Test]
        public void CompanyCardsHideStyle()
        {
            JobPlay play = JobPlay.Graduated("female");
            play.ReachSeason(Career.Developer);
            var applied = new List<string>();
            var next = 0;
            CompanyPickScreenData data = play.Presenter().CompanyPick(applied.Add, () => next++);
            IReadOnlyList<CompanyOffer> offers = play.Job.Offers();
            Assert.That(data.Cards.Count, Is.EqualTo(6));
            for (var i = 0; i < 6; i++)
            {
                Company company = offers[i].Company;
                Assert.That(data.Cards[i].Line, Is.EqualTo($"{company.Name} · {company.Kind}"));
                Assert.That(data.Cards[i].Hint, Is.EqualTo(company.Hint));
                Assert.That(data.Cards[i].RateText, Is.EqualTo($"합격률 {offers[i].ShownRate}%"));
                Assert.That(data.Cards[i].Open, Is.True);
                data.Cards[i].Apply();
            }

            Assert.That(applied, Is.EqualTo(new[] { "S", "A", "B", "C", "D", "E" }));
            Assert.That(data.NextLabel, Is.EqualTo("다음 해로"));
            data.NextYear();
            Assert.That(next, Is.EqualTo(1));
            AssertNoStyle(AllText(data));
        }

        // 회사를 고를 때 월급과 합격률이 그 숫자인 까닭이 보여요 (게시판 12).
        [Test]
        public void CompanyCardsShowPayAndRateBreakdown()
        {
            JobPlay play = JobPlay.Graduated("female");
            play.ReachSeason(Career.Developer);
            CompanyCardData card = play.Presenter().CompanyPick(g => { }, () => { }).Cards[0];
            HireProfile me = play.Job.Profile();
            int pay = HiringRules.StartingPay("S", me.Education, me.UniversityGrade);
            Assert.That(card.PayText, Is.EqualTo($"월급 {UiText.Number(pay)}원"));
            Assert.That(card.RateDetail, Does.StartWith($"기본 {HiringRules.BaseRate("S")}%"));
            Assert.That(card.RateDetail, Does.Not.Contain("+0").And.Not.Contain("−0"));
        }

        // 이직 카드의 "옮긴 뒤 월급"은 실제로 옮겼을 때의 월급과 같아요 (게시판 83-6).
        [Test]
        public void TransferCardPayMatchesThePayAfterMoving()
        {
            JobPlay play = JobPlay.HighSchoolOnly("female");
            WorkSession work = JobFlowTests.HiredWork(play);
            JobFlowTests.PrepSlots(play);
            work.Settle();
            int before = work.MonthlyPay;
            work.BeginTransfer();
            play.Job.OpenTransfer(work.TotalYears, work.CompanyGrade);
            CompanyPickScreenData data = play.Presenter().CompanyPick(g => { }, () => { }, work);
            string shown = data.Cards.Single(card => card.Grade == "D").PayText;
            string current = data.Cards.Single(card => card.Grade == "E").PayText;
            Assert.That(current, Is.EqualTo($"지금 월급 {UiText.Number(before)}원"));
            Assert.That(play.ApplyAndDecide("D", true).Hired, Is.True);
            play.Job.ConfirmHire();
            work.ChangeCompany(WorkStart.From(play.Job.Hire));
            Assert.That(shown, Is.EqualTo($"월급 {UiText.Number(before)}원 → {UiText.Number(work.MonthlyPay)}원"));
        }

        // 정장은 회사 고르기에서 바로 사고 합격률 +1%p를 적어요 (게시판 11).
        [Test]
        public void CompanyPickSellsTheSuit()
        {
            JobPlay play = JobPlay.Graduated("female");
            play.ReachSeason(Career.Office);
            var bought = 0;
            CompanyPickScreenData Pick() => play.Presenter()
                .CompanyPick(g => { }, () => { }, buySuit: () => bought++);
            play.School.AddMoney(-play.School.Money);
            Assert.That(Pick().SuitLabel, Is.EqualTo("정장 사기 · 200,000원 · 돈이 모자라요"));
            Assert.That(Pick().CanBuySuit, Is.False);
            play.School.AddMoney(200_000);
            CompanyPickScreenData rich = Pick();
            Assert.That(rich.SuitLabel, Is.EqualTo("정장 사기 · 200,000원 · 합격률 +1%p"));
            Assert.That(rich.CanBuySuit, Is.True);
            rich.BuySuit();
            Assert.That(bought, Is.EqualTo(1));
            play.Job.BuySuit();
            Assert.That(Pick().SuitLabel, Is.EqualTo("정장 있음 · 합격률 +1%p"));
            Assert.That(Pick().CanBuySuit, Is.False);
            HireResult result = play.ApplyAndDecide("C", true);
            Assert.That(play.Presenter().InterviewResult(result, () => { }).Lines, Does.Contain("정장 · 합격률 +1%p"));
        }

        [Test]
        public void HighSchoolLocksAndAppliedCardsSayWhy()
        {
            JobPlay play = JobPlay.HighSchoolOnly("female");
            play.ReachSeason(Career.Developer);
            JobApplication app = play.Job.Apply("C");
            play.AnswerAll(app.CodingTest, true);
            play.Job.FinishCodingTest();
            play.Job.Withdraw();
            CompanyPickScreenData data = play.Presenter().CompanyPick(g => { }, () => { });
            const string locked = "고졸 첫 취업은 지원할 수 없어요 · 경력 3년 이상이면 이직으로 지원해요";
            Assert.That(data.Cards.Select(c => c.Notice), Is.EqualTo(new[]
            {
                locked, locked, string.Empty, "다음 해에 다시 지원할 수 있어요", string.Empty, string.Empty,
            }));
            Assert.That(data.Cards.Select(c => c.Open), Is.EqualTo(new[] { false, false, true, false, true, true }));
            AssertNoStyle(AllText(data));
        }

        [Test]
        public void QuizHeaderCountsProgress()
        {
            JobPlay play = JobPlay.Graduated("female");
            play.ReachSeason(Career.Developer);
            JobApplication app = play.Job.Apply("C");
            var answers = new List<int>();
            JobPresenter presenter = play.Presenter();
            QuizScreenData quiz = presenter.Quiz(app.CodingTest, JobPresenter.CodingTitle, answers.Add);
            Assert.That(quiz.Header, Is.EqualTo("코딩 테스트 1/10"));
            Assert.That(quiz.Options.Count, Is.EqualTo(HiringRules.OptionCount("C")));
            Assert.That(quiz.Options, Is.EqualTo(app.CodingTest.Current.Options));
            Assert.That(quiz.Notice, Is.EqualTo(AdmissionPresenter.FairPlayNotice));
            Assert.That(quiz.Question, Does.Not.Contain("```"));
            Assert.That(quiz.Code, Is.Not.Empty, "코딩 테스트 문항은 코드 블록이 있어요");
            quiz.Answer(2);
            Assert.That(answers, Is.EqualTo(new[] { 2 }));
            app.CodingTest.Answer(0);
            app.CodingTest.Next();
            Assert.That(presenter.Quiz(app.CodingTest, JobPresenter.CodingTitle, i => { }).Header,
                Is.EqualTo("코딩 테스트 2/10"));
        }

        [Test]
        public void InterviewQuizReadsCompanyNameAndStyleItems()
        {
            JobPlay play = JobPlay.Graduated("female");
            play.ReachSeason(Career.Office);
            JobApplication app = play.Job.Apply("S");
            JobPresenter presenter = play.Presenter();
            string title = JobPresenter.InterviewTitle(app.Company);
            int count = app.Interview.Items.Count;
            Assert.That(presenter.Quiz(app.Interview, title, i => { }).Header, Is.EqualTo($"큰별그룹 면접 1/{count}"));
            while (!app.Interview.Done)
            {
                QuizScreenData quiz = presenter.Quiz(app.Interview, title, i => { });
                Assert.That(quiz.Options.Count, Is.EqualTo(HiringRules.OptionCount("S")));
                AssertNoStyle(new List<string>(quiz.Options) { quiz.Header, quiz.Question, quiz.Code });
                app.Interview.Answer(0);
                app.Interview.Next();
            }
        }

        [Test]
        public void CodingSplitsTheCodeBlock()
        {
            JobPresenter.SplitCode("값은?\n```\na = 1\nif a < 2:\n    a += 1\n```", out string question, out string code);
            Assert.That(question, Is.EqualTo("값은?"));
            Assert.That(code, Is.EqualTo("a = 1\nif a < 2:\n    a += 1"));
            JobPresenter.SplitCode("그냥 문항", out question, out code);
            Assert.That(question, Is.EqualTo("그냥 문항"));
            Assert.That(code, Is.Empty);
        }

        [Test]
        public void CodingResultShowsRateChange()
        {
            JobPlay play = JobPlay.Graduated("female");
            play.ReachSeason(Career.Developer);
            JobApplication app = play.Job.Apply("C");
            play.AnswerAll(app.CodingTest, true);
            int before = HiringRules.ShownRate(play.Job.Profile(), "C", null);
            int score = play.Job.FinishCodingTest();
            var calls = new List<string>();
            ApplyResultScreenData data = play.Presenter().CodingResult(() => calls.Add("i"), () => calls.Add("o"));
            Assert.That(data.Headline, Is.EqualTo("다솜테크"));
            Assert.That(data.Title, Is.EqualTo($"코딩 테스트 {score}점"));
            Assert.That(data.Lines, Is.EqualTo(new[]
            {
                "10문항 가운데 10문항을 맞혔어요", $"합격률 {before}% → {app.ShownRate}%", "축하해요! 합격률이 올랐어요",
            }));
            Assert.That(app.ShownRate, Is.GreaterThan(before));
            Assert.That(data.PrimaryLabel, Is.EqualTo("면접 보기"));
            Assert.That(data.SecondaryLabel, Is.EqualTo("다른 회사 고르기"));
            data.Primary();
            data.Secondary();
            Assert.That(calls, Is.EqualTo(new[] { "i", "o" }));
        }

        [Test]
        public void LowCodingScoreIsNotCongratulated()
        {
            JobPlay play = JobPlay.Graduated("female");
            play.ReachSeason(Career.Developer);
            play.AnswerAll(play.Job.Apply("C").CodingTest, false);
            play.Job.FinishCodingTest();
            List<string> lines = play.Presenter().CodingResult(() => { }, () => { }).Lines;
            Assert.That(lines[0], Is.EqualTo("10문항 가운데 0문항을 맞혔어요"));
            Assert.That(lines[2], Is.EqualTo("면접에서 더 올릴 수 있어요"));
        }

        // 백틱으로 감싼 부분만 코드 모양이고, 다른 태그는 계속 글자 그대로예요 (게시판 9).
        [Test]
        public void BackticksBecomeCodeAndTagsStayBlocked()
        {
            Assert.That(QuizView.Styled("`v`의 값은?"), Is.EqualTo(
                "<color=#2F5D8A><mspace=0.6em><noparse>v</noparse></mspace></color><noparse>의 값은?</noparse>"));
            Assert.That(QuizView.Styled("<b>굵게</b>"), Is.EqualTo("<noparse><b>굵게</b></noparse>"));
            Assert.That(QuizView.Styled("`<b>`"), Does.Contain("<noparse><b></noparse>"));
            Assert.That(QuizView.Styled("짝 없는 ` 기호"), Is.EqualTo("<noparse>짝 없는 ` 기호</noparse>"));
            Assert.That(QuizView.Styled(string.Empty), Is.Empty);
        }

        [Test]
        public void QuizShowsHelpThenReveal()
        {
            JobPlay play = JobPlay.Graduated("female");
            play.School.Gauges.Set(GaugeType.Coding, 100);
            play.ReachSeason(Career.Developer);
            InterviewSession run = play.Job.Apply("C").CodingTest;
            JobPresenter presenter = play.Presenter();
            QuizScreenData Data() => presenter.Quiz(run, JobPresenter.CodingTitle, i => { });
            Assert.That(Data().HelpLabel, Is.EqualTo($"보기 지우기 {run.HelpsLeft} · 코딩 실력"));
            run.RemoveWrong(new SystemRandom(1));
            Assert.That(Data().Removed, Is.EqualTo(run.Current.Removed));
            Assert.That(Data().HelpLabel, Is.Empty, "보기가 2개만 남으면 버튼이 없어요");
            QuizItem item = run.Current;
            run.TryAnswer(item.AnswerIndex);
            QuizScreenData shown = Data();
            Assert.That(shown.Header, Is.EqualTo("코딩 테스트 1/10"), "정답을 보여 주는 동안은 같은 문항이에요");
            Assert.That(shown.Options, Is.EqualTo(item.Options));
            Assert.That((shown.Revealed, shown.Picked, shown.CorrectOption),
                Is.EqualTo((true, item.AnswerIndex, item.AnswerIndex)));
            Assert.That(shown.HelpLabel, Is.Empty);
        }

        [Test]
        public void InterviewResultShowsOnlyTheFinalRate()
        {
            JobPlay play = JobPlay.Graduated("female", 0.999);
            play.ReachSeason(Career.Office);
            HireResult failed = play.ApplyAndDecide("C", true);
            var next = 0;
            ApplyResultScreenData data = play.Presenter().InterviewResult(failed, () => next++);
            Assert.That(failed.Hired, Is.False);
            Assert.That(data.Title, Is.EqualTo("아쉽게 떨어졌어요"));
            Assert.That(failed.ShownRate, Is.Not.EqualTo(failed.FinalRate));
            Assert.That(data.Lines, Is.EqualTo(new[] { $"최종 합격률 {failed.FinalRate}%" }),
                "오른 폭을 보여 주면 성향 문항이 맞았는지 계산할 수 있어요 (결정 134)");
            Assert.That(data.PrimaryLabel, Is.EqualTo("다음"));
            Assert.That(data.SecondaryLabel, Is.Empty);
            data.Primary();
            Assert.That(next, Is.EqualTo(1));
            HireResult hired = play.ApplyAndDecide("E", true);
            ApplyResultScreenData ok = play.Presenter().InterviewResult(hired, () => { });
            Assert.That(ok.Title, Is.EqualTo("합격했어요!"));
            Assert.That(ok.Headline, Is.EqualTo("골목상사"));
            AssertNoStyle(AllText(ok));
        }

        [Test]
        public void MilitaryPopupButton()
        {
            Assert.That(new FamilyPopupData().ButtonLabel, Is.EqualTo("확인"));
            JobPlay male = JobPlay.HighSchoolOnly("male");
            male.ReachSeason(Career.Office);
            JobPresenter presenter = male.Presenter();
            Assert.That(presenter.MilitaryBeforeHire, Is.False, "합격 전에는 POP-20이 없어요");
            Assert.That(male.ApplyAndDecide("E", true).Hired, Is.True);
            Assert.That(male.Job.CanServeMilitaryNow, Is.False, "합격 뒤에는 CanServeMilitaryNow가 false예요");
            Assert.That(presenter.MilitaryBeforeHire, Is.True);
            FamilyPopupData popup = presenter.MilitaryRequired();
            Assert.That(popup.Title, Is.EqualTo("병역 확인"));
            Assert.That(popup.Message, Is.EqualTo("병역을 먼저 다녀와야 해요"));
            Assert.That(popup.ButtonLabel, Is.EqualTo("병역 가기"));
            male.Job.StartMilitary().RunToEnd();
            Assert.That(presenter.MilitaryBeforeHire, Is.False);
            JobPlay female = JobPlay.HighSchoolOnly("female");
            female.ReachSeason(Career.Office);
            female.ApplyAndDecide("E", true);
            Assert.That(female.Presenter().MilitaryBeforeHire, Is.False);
        }

        [Test]
        public void HireLinesMatchRecord()
        {
            JobPlay play = JobPlay.Graduated("female");
            play.Univ.Loan.Borrow(3_500_000); // 넉넉한 집은 등록금을 집에서 내서, 대출 줄을 보려고 빌려요 (결정 659)
            play.ReachSeason(Career.Office);
            Assert.That(play.ApplyAndDecide("C", true).Hired, Is.True);
            HireRecord hire = play.Job.ConfirmHire();
            var started = 0;
            JobPresenter presenter = play.Presenter();
            HireScreenData data = presenter.Hire(() => started++);
            Assert.That(data.Title, Is.EqualTo("입사!"));
            Assert.That(data.Lines, Is.EqualTo(new[]
            {
                hire.CompanyName, "직급 사원", $"월급 {UiText.Number(hire.MonthlyPay)}원", $"입사 나이 {hire.AgeAtHire}세",
                $"학자금 대출 잔액 {UiText.Number(hire.LoanBalance)}원", "출근은 매일 자동이에요",
            }));
            Assert.That(hire.LoanBalance, Is.GreaterThan(0));
            Assert.That(data.StartLabel, Is.EqualTo("첫 출근하기"));
            data.Start();
            Assert.That(started, Is.EqualTo(1));
            Assert.That(presenter.HireSummary(), Is.EqualTo(
                $"다솜테크 입사 · 사원 · 월급 {UiText.Number(hire.MonthlyPay)}원 · {hire.AgeAtHire}세"));
            Assert.That(presenter.FinalTitle(), Is.EqualTo(("입사!", "다솜테크 입사")));
        }

        [Test]
        public void GradeLabelReadsJobPrep()
        {
            PrototypeRulesData rules = TestData.Rules();
            Assert.That(UiText.Grade(7, rules, 0, 4), Is.EqualTo("취업 준비 1년차"));
            Assert.That(UiText.Grade(8, rules, 0, 4), Is.EqualTo("취업 준비 2년차"));
            Assert.That(UiText.Grade(6, rules, 0, 4), Is.EqualTo("대학 4학년"));
            Assert.That(UiText.Grade(3, rules, 0, 0), Is.EqualTo("취업 준비 1년차"));
            Assert.That(UiText.Grade(3, rules, 1, 0), Is.EqualTo("재수"));
            Assert.That(UiText.Grade(4, rules, 1, 0), Is.EqualTo("취업 준비 1년차"));
            Assert.That(UiText.Grade(7, rules, 0), Is.EqualTo("대학 5학년"), "기존 3인자 Grade는 그대로예요");
            Assert.That(UiText.Grade(3, rules), Is.EqualTo("재수"));
        }

        [Test]
        public void TownClockReadsJobPrepYears()
        {
            JobPlay play = JobPlay.HighSchoolOnly("female");
            var town = new PrototypePresenter(play.School, play.Rules, TestData.Schools());
            play.Job.ChooseCareer(Career.Office);
            GradeScreenData grade = town.Grade(false);
            Assert.That(grade.Hud.Time, Is.EqualTo("20세 · 취업 준비 1년차 · 1학기"));
            Assert.That(grade.CharacterKey, Is.EqualTo("female_university"));
            Assert.That(grade.Track, Is.EqualTo(LookStage.Casual), "취업 준비 때는 사복이에요 (게시판 31)");
            Assert.That(grade.TownStage, Is.EqualTo("jobprep"));
            play.Do(JobPrepRules.RestId);
            Assert.That(town.Grade(false).Hud.Time, Is.EqualTo("20세 · 취업 준비 1년차 · 여름방학"));
            play.Do(JobPrepRules.RestId);
            play.Do(JobPrepRules.RestId);
            play.Do(JobPrepRules.RestId);
            Assert.That(town.Grade(true).Hud.Time, Is.EqualTo("20세 · 취업 준비 1년차 · 겨울방학"));
            play.Job.OpenSeason();
            play.Job.EndSeason();
            play.Job.ChooseCareer(Career.Office);
            Assert.That(town.Grade(false).Hud.Time, Is.EqualTo("21세 · 취업 준비 2년차 · 1학기"));
            Assert.That(town.Final(0f).History.Last().Key, Is.EqualTo("취업 준비 1년차 · 겨울방학"));
        }

        // 합격률이 오르는 취준 보기는 카드·결과 화면·떠오르는 글자에 합격률을 적어요 (게시판 73).
        [TestCase(JobPrepRules.InterviewStudyId, "합격률 +2%p", 2)]
        [TestCase(JobPrepRules.SuitId, "합격률 +1%p", 1)]
        [TestCase(JobPrepRules.InternId, "체력 −10 · 합격률 +2%p", 2)]
        [TestCase(JobPrepRules.RestId, null, 0)]
        public void HiringChoicesShowTheirChance(string id, string effect, int chance)
        {
            JobPlay play = JobPlay.HighSchoolOnly("female");
            play.Job.ChooseCareer(Career.Office);
            var town = new PrototypePresenter(play.School, play.Rules, TestData.Schools());
            ChoiceData choice = play.School.FindChoice(id);
            var slot = new SlotStart { Options = { choice }, Affordable = { choice } };
            string card = town.Choice(slot, picked => { }, () => { }).Cards[0].Effect;
            int earn = play.School.SlotMoney(choice.earn_money); // 인턴은 월급도 적어요 (결정 658)
            string pay = earn == 0 ? string.Empty : $" · 벌이 +{UiText.Number(earn)}원";
            Assert.That(card, effect != null ? Is.EqualTo(effect + pay) : Does.Not.Contain("합격률"));
            town.Snapshot();
            play.Do(id);
            string[] rates = town.Result(choice.title, choice.category).Changes
                .Where(change => change.Name == "합격률").Select(change => change.DeltaText).ToArray();
            Assert.That(rates, Is.EqualTo(chance > 0 ? new[] { $"+{chance}%p" } : new string[0]));
            Assert.That(town.FloatText().Contains("합격률"), Is.EqualTo(chance > 0));
        }

        [Test]
        public void MilitaryYearAddsAgeInJobPrep()
        {
            JobPlay play = JobPlay.HighSchoolOnly("male");
            var town = new PrototypePresenter(play.School, play.Rules, TestData.Schools());
            play.Job.StartMilitary().RunToEnd();
            play.Job.ChooseCareer(Career.Office);
            Assert.That(town.Grade(false).Hud.Time, Is.EqualTo("21세 · 취업 준비 1년차 · 1학기"));
            Assert.That(town.Grade(false).CharacterKey, Is.EqualTo("male_university"));
        }

        // 취업 준비는 학기가 아니고 카드 수가 달라요 (게시판 43). 부제의 수는 보이는 카드 수예요.
        [Test]
        public void JobPrepChoiceCountsItsCards()
        {
            JobPlay play = JobPlay.HighSchoolOnly("female");
            var town = new PrototypePresenter(play.School, play.Rules, TestData.Schools());
            play.Job.ChooseCareer(Career.Office);
            ChoiceScreenData data = town.Choice(play.School.BeginSlot(), pick => { }, () => { });
            var words = new Dictionary<int, string> { { 2, "둘" }, { 3, "셋" }, { 4, "넷" }, { 5, "다섯" } };
            Assert.That(data.Title, Is.EqualTo("취업 준비, 이번엔 뭘 할까?"));
            Assert.That(data.Subtitle, Is.EqualTo($"{words[data.Cards.Count]} 중 하나를 골라요"), "카드 " + data.Cards.Count);
        }

        [Test]
        public void UniversityGraduateClockReadsJobPrep()
        {
            JobPlay play = JobPlay.Graduated("female");
            var town = new PrototypePresenter(play.School, play.Rules, TestData.Schools());
            play.Job.ChooseCareer(Career.Office);
            Assert.That(town.Grade(false).Hud.Time, Is.EqualTo("24세 · 취업 준비 1년차 · 1학기"));
            Assert.That(town.Grade(false).Campus, Is.True);
            Assert.That(town.Grade(false).TownStage, Is.EqualTo("jobprep"));
        }

        [Test]
        public void TownNamesInJobPrep()
        {
            Assert.That(UiText.TownName(Place.School, "jobprep"), Is.EqualTo("회사"));
            Assert.That(UiText.TownName(Place.Academy, "jobprep"), Is.EqualTo("도서관"));
            Assert.That(UiText.TownName(Place.Work, "jobprep"), Is.EqualTo("회사"));
            Assert.That(UiText.TownName(Place.Home, "jobprep"), Is.EqualTo("집 쉬기"));
            Assert.That(UiText.TownName(Place.School, "university"), Is.EqualTo("대학"));
            Assert.That(UiText.TownName(Place.School, "high"), Is.EqualTo("학교"));
            Assert.That(UiText.TownName(Place.Academy, "high"), Is.EqualTo("학원"));
            Assert.That(UiText.CareerName(Career.Developer), Is.EqualTo("개발자"));
            Assert.That(UiText.CareerName(Career.Office), Is.EqualTo("회사원"));
        }

        [Test]
        public void ClosedTextsSplitByReason()
        {
            Assert.That(UiText.ClosedRole(true), Is.EqualTo("방학"));
            Assert.That(UiText.ClosedRole(false), Is.EqualTo("쉬어요"));
            Assert.That(UiText.ClosedTap(true), Is.EqualTo("방학이라 학교는 쉬어요"));
            Assert.That(UiText.ClosedTap(false), Is.EqualTo("지금은 여기서 할 일이 없어 쉬어요"));
            Assert.That(UiText.VacationPhrase("인턴 하는 중", Place.Work), Is.EqualTo("인턴 하는 중"), "회사는 방학이 없어요");
            Assert.That(UiText.VacationPhrase("쉬기 하는 중", Place.Home), Is.EqualTo("방학 · 집에서 쉬는 중"));
            Assert.That(UiText.VacationPhrase("공부 하는 중", Place.Academy), Is.EqualTo("방학 · 공부 하는 중"));
        }

        [Test]
        public void TownButtonsReadJobPrepNamesAndClosedReason()
        {
            JobPlay play = JobPlay.HighSchoolOnly("female");
            play.Job.ChooseCareer(Career.Office);
            var assets = AssetDatabase.LoadAssetAtPath<UiAssets>("Assets/_Project/Art/UI/UiAssets.asset");
            var root = new GameObject("root", typeof(RectTransform), typeof(Canvas));
            try
            {
                var go = new GameObject("GradeView", typeof(RectTransform));
                go.transform.SetParent(root.transform, false);
                GradeView view = go.AddComponent<GradeView>();
                view.EnsureBuilt(new UiFactory(assets));
                view.Bind(new PrototypePresenter(play.School, play.Rules, TestData.Schools()).Grade(false));
                view.Map.SetAffordable(p => p != Place.Playground, p => p == Place.Playground,
                    p => p == Place.Playground);
                List<string> texts = view.Map.GetComponentsInChildren<TMP_Text>().Select(t => t.text).ToList();
                Assert.That(texts, Does.Contain("회사"));
                Assert.That(texts, Does.Contain("도서관"));
                Assert.That(texts, Does.Contain("쉬어요"));
                Assert.That(texts, Does.Not.Contain("방학"));
                view.Map.SetAffordable(p => p != Place.School, p => p == Place.School, p => false);
                texts = view.Map.GetComponentsInChildren<TMP_Text>().Select(t => t.text).ToList();
                Assert.That(texts, Does.Contain("방학"));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        // 이직 시즌의 회사 고르기: 제목과 아래 버튼이 달라지고, 지금 다니는 회사 카드는 닫힌 채 안내가 붙어요.
        [Test]
        public void TransferCompanyPick()
        {
            JobPlay play = JobPlay.Graduated("female");
            play.ReachSeason(Career.Office);
            Assert.That(play.ApplyAndDecide("C", true).Hired, Is.True);
            play.Job.ConfirmHire();
            play.Job.OpenTransfer(2, "C");
            var next = 0;
            CompanyPickScreenData data = play.Presenter().CompanyPick(g => { }, () => next++);
            Assert.That(data.Title, Is.EqualTo("어느 회사로 옮길까요?"));
            Assert.That(data.NextLabel, Is.EqualTo("그만 알아보기"));
            CompanyCardData current = data.Cards.Single(card => card.Grade == "C");
            Assert.That(current.Open, Is.False);
            Assert.That(current.Notice, Is.EqualTo("지금 다니는 회사예요"));
            Assert.That(data.Cards.Count(card => card.Notice == "지금 다니는 회사예요"), Is.EqualTo(1));
            data.NextYear();
            Assert.That(next, Is.EqualTo(1));
        }

        [Test]
        public void FirstSeasonKeepsItsTexts()
        {
            JobPlay play = JobPlay.Graduated("female");
            play.ReachSeason(Career.Office);
            CompanyPickScreenData data = play.Presenter().CompanyPick(g => { }, () => { });
            Assert.That(data.Title, Is.EqualTo("어느 회사에 지원할까요?"));
            Assert.That(data.NextLabel, Is.EqualTo("다음 해로"));
            Assert.That(data.Cards.Any(card => card.Notice == "지금 다니는 회사예요"), Is.False);
        }

        private static List<string> AllText(CompanyPickScreenData data)
        {
            var texts = new List<string> { data.Title, data.NextLabel };
            foreach (CompanyCardData card in data.Cards)
            {
                texts.AddRange(new[] { card.Line, card.Hint, card.RateText, card.Notice });
            }

            return texts;
        }

        private static List<string> AllText(ApplyResultScreenData data)
        {
            var texts = new List<string> { data.Headline, data.Title, data.PrimaryLabel, data.SecondaryLabel };
            texts.AddRange(data.Lines);
            return texts;
        }

        private static void AssertNoStyle(IEnumerable<string> texts)
        {
            foreach (string text in texts)
            {
                foreach (string word in s_styleWords)
                {
                    Assert.That(text ?? string.Empty, Does.Not.Contain(word), "성향 이름은 보이지 않아요 (결정 134)");
                }
            }
        }
    }

    /// <summary>
    /// 취업 화면 테스트가 함께 쓰는 판 진행 도우미예요 (Core의 JobSeasonTests 도우미와 같은 칸 진행).
    /// </summary>
    internal sealed class JobPlay
    {
        private const int Rich = 100000000;

        public SchoolLifeSession School { get; private set; }
        public AdmissionSession Admission { get; private set; }
        public UniversitySession Univ { get; private set; }
        public JobSearchSession Job { get; private set; }
        public PrototypeRulesData Rules { get; private set; }

        public JobPresenter Presenter() => new JobPresenter(School, Job, Rules);

        /// <summary>고교(일반고 3년) 뒤 진학 안 함으로 취업을 시작해요.</summary>
        public static JobPlay HighSchoolOnly(string gender, params double[] rolls)
        {
            JobPlay play = FinishHighSchool(gender);
            play.Admission.SkipCollege();
            play.Univ = new UniversitySession(play.School, play.Admission, TestData.Universities(), new FakeRandom());
            play.Begin(rolls);
            return play;
        }

        /// <summary>첫 전공·첫 대학으로 4년을 다니고 졸업해 취업을 시작해요. 등록금은 대출로 내요.</summary>
        public static JobPlay Graduated(string gender, params double[] rolls)
        {
            JobPlay play = FinishHighSchool(gender);
            MajorOption option = play.Admission.MajorOptions()[0];
            Assert.That(play.Admission.Apply(option.Universities[0].id, option.Major.id).Admitted, Is.True);
            play.Univ = new UniversitySession(play.School, play.Admission, TestData.Universities(), new FakeRandom());
            play.Univ.Begin();
            play.PlaySlots(4 * GameCalendar.SlotsPerYear);
            Assert.That(play.Univ.IsGraduated, Is.True);
            play.Begin(rolls);
            return play;
        }

        /// <summary>진로를 고르고 한 해 칸 4개를 쉬기로 지나 지원 시즌을 열어요.</summary>
        public void ReachSeason(Career career)
        {
            Job.ChooseCareer(career);
            for (var i = 0; i < GameCalendar.SlotsPerYear; i++)
            {
                Do(JobPrepRules.RestId);
            }

            Job.OpenSeason();
        }

        /// <summary>칸 하나를 그 보기로 지나요. 입원 칸이면 입원으로 지나요.</summary>
        public void Do(string id)
        {
            if (School.BeginSlot().IsHospital)
            {
                School.ConfirmHospital();
                return;
            }

            School.AddMoney(Math.Max(0, Rich - School.Money));
            ChoiceData choice = Array.Find(TestData.Choices().choices, c => c.id == id);
            School.ChooseAtPlace(Places.Of(choice), choice);
        }

        /// <summary>모든 문항에 정답(성향은 회사 성향)이나 오답을 골라요.</summary>
        public void AnswerAll(InterviewSession run, bool right)
        {
            string style = Job.Current.Company.Style;
            while (!run.Done)
            {
                QuizItem item = run.Current;
                int pick = 0;
                while (Good(item, pick, style) != right)
                {
                    pick++;
                }

                run.Answer(pick);
            }
        }

        /// <summary>지원해 (개발자는 코딩 테스트를 거쳐) 면접을 보고 결과를 받아요.</summary>
        public HireResult ApplyAndDecide(string grade, bool right)
        {
            JobApplication app = Job.Apply(grade);
            if (app.CodingTest != null)
            {
                AnswerAll(app.CodingTest, right);
                Job.FinishCodingTest();
                Job.StartInterview();
            }

            AnswerAll(app.Interview, right);
            return Job.Decide();
        }

        private static bool Good(QuizItem item, int option, string style) =>
            item.IsStyle ? item.Styles[option] == style : option == item.AnswerIndex;

        private static JobPlay FinishHighSchool(string gender)
        {
            var play = new JobPlay { Rules = TestData.Rules() };
            play.School = new SchoolLifeSession(Table(), TestData.Schools(), play.Rules, new SystemRandom(7));
            play.School.Start(4, gender, TestData.GeneralHigh);
            play.PlaySlots(3 * GameCalendar.SlotsPerYear);
            play.Admission = new AdmissionSession(play.School, TestData.Schools(), TestData.Universities(),
                new FakeRandom(0.5, 0.5, 0.5, 0.5, 0.0));
            play.Admission.ChooseTrack("science");
            play.Admission.ContinueToPath();
            return play;
        }

        private static ChoiceTable Table()
        {
            ChoiceTable table = TestTables.Uniform(0, new GaugeValues { stamina = 5, mental = 5, health = 5 });
            var all = new List<ChoiceData>(table.choices);
            all.AddRange(Array.FindAll(
                TestData.Choices().choices, choice => choice.stage == "jobprep" || choice.stage == "work"));
            table.choices = all.ToArray();
            return table;
        }

        private void Begin(double[] rolls)
        {
            Job = new JobSearchSession(School, Admission, Univ, TestData.Bank(), new FakeRandom(rolls));
            Job.Begin();
        }

        private void PlaySlots(int count)
        {
            for (var i = 0; i < count; i++)
            {
                DrainCampus();
                School.Choose(School.BeginSlot().Affordable[0]);
            }
        }

        private void DrainCampus()
        {
            CampusStep step;
            while (Univ != null && (step = Univ.NextStep()) != CampusStep.None)
            {
                if (step == CampusStep.LeaveOffer)
                {
                    Univ.DeclineLeave();
                }
                else
                {
                    Univ.SettleTerm(true, false);
                }
            }
        }
    }
}
