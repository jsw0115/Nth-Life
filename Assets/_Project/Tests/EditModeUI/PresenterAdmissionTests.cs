using System.Linq;
using NUnit.Framework;
using NthLife.DataModels;
using NthLife.Gauges;
using NthLife.Life;
using NthLife.Tests;

namespace NthLife.UI.Tests
{
    /// <summary>
    /// 졸업 뒤 화면(진로 성향, 수능 결과, 갈 길 고르기, 입학 결과)에 보여 줄 값을 만들어요 (수능·대학 입학 설계 4장).
    /// </summary>
    public sealed class PresenterAdmissionTests
    {
        private SchoolLifeSession _school;
        private AdmissionSession _admission;
        private AdmissionPresenter _presenter;
        private PrototypeRulesData _rules;

        private void Setup(string schoolId, params double[] afterExam)
        {
            _rules = TestData.Rules();
            var effects = new GaugeValues { stamina = 5, mental = 5, health = 5 };
            _school = new SchoolLifeSession(TestTables.Uniform(0, effects), TestData.Schools(), _rules, new FakeRandom());
            _school.Start(2, "male", schoolId);
            while (!_school.IsSchoolLifeComplete)
            {
                _school.Choose(_school.BeginSlot().Affordable[0]);
            }

            foreach (GaugeType type in GaugeTypes.Abilities)
            {
                _school.Gauges.Set(type, 30);
            }

            _admission = new AdmissionSession(_school, TestData.Schools(), TestData.Universities(),
                new FakeRandom(afterExam), new PlayRandom());
            _presenter = new AdmissionPresenter(_school, _admission, _rules, TestData.Schools(), TestData.Universities());
        }

        // 수능은 졸업 전이에요. 재수 뒤에는 재수 해가 끝났다고 말해요 (게시판 45·83-2).
        [Test]
        public void TrackPickSaysWhichWinterItIs()
        {
            Setup(TestData.GeneralHigh);
            TrackPickScreenData first = _presenter.TrackPick(key => { });
            Assert.That(first.Title, Is.EqualTo("고3 겨울 · 수능을 준비해요"));
            Assert.That(first.Hud.Time, Does.Not.Contain("졸업"));
            _school.AddRetakeYear();
            Assert.That(_presenter.TrackPick(key => { }).Title, Is.EqualTo("재수 1년 끝!"));
        }

        [Test]
        public void RetakeTownCallsTheSchoolButtonRetakeAcademy()
        {
            Setup(TestData.GeneralHigh);
            Assert.That(_school.TownStage, Is.EqualTo("high"));
            _school.AddRetakeYear();
            Assert.That(_school.TownStage, Is.EqualTo("retake"));
            Assert.That(UiText.TownName(Place.School, _school.TownStage), Is.EqualTo("재수 학원"));
            Assert.That(UiText.TownName(Place.Academy, _school.TownStage), Is.EqualTo("학원"));
            foreach (Place place in new[] { Place.School, Place.Academy, Place.Outing })
            {
                Assert.That(Places.Paid(place, "retake", GameCalendar.WinterSlot),
                    Is.EqualTo(Places.Paid(place, "high", GameCalendar.WinterSlot)));
            }
        }

        [Test]
        public void TrackPickMarksTheDefaultTrackAsRecommended()
        {
            Setup(TestData.GeneralHigh);
            _school.Gauges.Set(GaugeType.Language, 90);
            TrackPickScreenData data = _presenter.TrackPick(key => { });
            Assert.That(data.Tracks.Select(t => t.Name), Is.EqualTo(new[] { "이과", "문과", "예체능" }));
            Assert.That(data.Tracks.Single(t => t.Recommended).Key, Is.EqualTo("humanities"));
        }

        [Test]
        public void ExamResultShowsFairPlayNoticeAndFourAreas()
        {
            Setup(TestData.GeneralHigh);
            _admission.ChooseTrack("science");
            ExamResultScreenData data = _presenter.ExamResult();
            Assert.That(data.Notice, Is.EqualTo("이 시험은 실력으로만 결정돼요. 유료 아이템과 광고 보상은 적용되지 않아요."));
            Assert.That(data.Areas.Select(a => a.Name), Is.EqualTo(new[] { "국어", "수학", "영어", "탐구" }));
            Assert.That(data.Grade, Is.EqualTo(_admission.Exam.Grade));
        }

        [Test]
        public void ExamAreaCardShowsRuleAndFinishedAreas()
        {
            Setup(TestData.GeneralHigh);
            _admission.StartExam("science");
            ExamAreaScreenData first = _presenter.ExamArea();
            Assert.That(first.Title, Is.EqualTo("수능 1교시 · 국어"));
            Assert.That(first.DoneText, Is.Empty);
            _admission.FinishArea(0, 70);
            ExamAreaScreenData second = _presenter.ExamArea();
            Assert.That(second.Title, Is.EqualTo("수능 2교시 · 수학"));
            Assert.That(second.DoneText, Is.EqualTo("끝낸 영역: 국어 50점"));
            Assert.That(_presenter.ExamOutcome(0, null).Headline, Is.EqualTo("국어 50점"));
        }

        [Test]
        public void ExamResultShowsScaleCutsAndGrowth()
        {
            Setup(TestData.GeneralHigh);
            _school.Gauges.Set(GaugeType.MathScience, 42);
            _admission.ChooseTrack("science");
            ExamResultScreenData data = _presenter.ExamResult();
            Assert.That(data.ScoreText, Does.EndWith("점 / 100점"));
            Assert.That(data.CutText, Does.Contain($"S {SuneungRules.GeneralCuts[0]:0.#}"));
            Assert.That(data.GrowthText, Does.Contain($"+{42 - _rules.start_ability}"));
            Assert.That(data.PracticalText, Is.Empty, "예체능 성향만 실기를 보여요");
        }

        // 게시판 81: 예체능은 실기 점수와 "수능 X + 실기 Y → Z"를 보여요.
        [Test]
        public void ArtsShowsPracticalScoreAndSum()
        {
            Setup(TestData.GeneralHigh);
            _school.Gauges.Set(GaugeType.Sports, 44);
            _admission.ChooseTrack("arts");
            double exam = _admission.Exam.Score;
            double sum = SuneungSystem.ArtsScore(exam, _school.Gauges);
            Assert.That(_presenter.ExamResult().PracticalText,
                Does.StartWith("실기(").And.Contain("44점").And.Contain($"{sum:0.0}점"));
            _admission.ContinueToPath();
            PathPickScreenData path = _presenter.PathPick((university, major) => { }, () => { });
            Assert.That(path.Majors[3].ScoreText, Does.StartWith($"수능 {exam:0.0} + 실기 44 → {sum:0.0} (반씩 · "));
            Assert.That(path.Majors[0].ScoreText, Is.Empty);
        }

        [Test]
        public void FriendLineShowsTheDifference()
        {
            int score = SuneungSystem.Estimate(40);
            Assert.That(FriendLine(score + 3.25), Does.EndWith("내가 3.3점 앞서요"));
            Assert.That(FriendLine(score - 2), Does.EndWith("내가 2.0점 뒤져요"));
            Assert.That(FriendLine(score), Does.EndWith("나와 똑같아요"));
            Assert.That(FriendLine(45, SuneungRules.OldScaleCuts), Does.EndWith("내가 5.0점 앞서요"), "옛 수능은 옛 점수끼리 견줘요");
        }

        private static string FriendLine(double mine, int version = SuneungRules.NewestCuts) => RivalPresenter.ExamLine(
            Rival.From(new RivalSaveData { name = "바다", score = 40 }),
            new SuneungResult { Score = mine, CutVersion = version });

        [Test]
        public void PathPickListsFourMajorsWithGradeAndOdds()
        {
            Setup("school_science_high");
            _admission.ChooseTrack("science");
            _admission.ContinueToPath();
            PathPickScreenData data = _presenter.PathPick((university, major) => { }, () => { });
            Assert.That(data.Majors.Select(m => m.Name), Is.EqualTo(new[] { "공대", "자연과학", "인문·사회", "예체능" }));
            MajorCardData engineering = data.Majors[0];
            Assert.That(engineering.BonusText, Does.Contain("가산 +3%p"));
            Assert.That(data.Majors[2].BonusText, Is.Empty);
            Assert.That(engineering.Universities[0].OddsText, Does.Match(@"^합격률 \d+% \(가산 전 \d+%\)$"), "게시판 20");
            Assert.That(data.Majors[2].Universities[0].OddsText, Does.Match(@"^합격률 \d+%$"));
            Assert.That(engineering.Universities.Count, Is.GreaterThan(0));
            Assert.That(engineering.Universities.All(u => u.OddsText.StartsWith("합격률 ")), Is.True);
        }

        [Test]
        public void PathPickAlwaysShowsJuniorCollegeOdds()
        {
            Setup(TestData.GeneralHigh);
            _admission.ChooseTrack("science");
            _admission.ContinueToPath();
            PathPickScreenData data = _presenter.PathPick((university, major) => { }, () => { });
            Assert.That(data.JuniorText, Does.Contain("85%"));
        }

        [Test]
        public void EnrollResultTexts()
        {
            Setup(TestData.GeneralHigh, 0.0);
            _admission.ChooseTrack("science");
            _admission.ContinueToPath();
            ApplyResult result = _admission.Apply("univ_b", "major_engineering");
            EnrollResultScreenData admitted = _presenter.EnrollResult();
            Assert.That(admitted.Headline, Is.EqualTo("합격!"));
            Assert.That(admitted.Title, Does.Contain("새봄대학교").And.Contain("공대"));
            Assert.That(result.Admitted, Is.True);
        }

        [Test]
        public void RejectedNoticeAndSkippedResult()
        {
            Setup(TestData.GeneralHigh, 0.99);
            _admission.ChooseTrack("science");
            _admission.ContinueToPath();
            ApplyResult rejected = _admission.Apply("univ_b", "major_engineering");
            Assert.That(_presenter.RejectedNotice(rejected), Does.Contain("불합격").And.Contain("새봄대학교"));
            _admission.SkipCollege();
            EnrollResultScreenData skipped = _presenter.EnrollResult();
            Assert.That(skipped.Headline, Is.EqualTo("진학 안 함"));
        }

        [Test]
        public void RetakeYearIsLabeledInTimeTexts()
        {
            Setup(TestData.GeneralHigh);
            Assert.That(UiText.Grade(3, _rules), Is.EqualTo("재수"));
            Assert.That(UiText.SlotTime(3 * GameCalendar.SlotsPerYear, _rules), Does.Contain("재수"));
            _school.AddRetakeYear();
            var screens = new PrototypePresenter(_school, _rules, TestData.Schools());
            ChoiceScreenData choice = screens.Choice(_school.BeginSlot(), pick => { }, () => { });
            Assert.That(choice.Hud.Time, Does.Contain("재수"));
        }

        [Test]
        public void EnrollSummaryNamesTheEnrollmentOrSkip()
        {
            Setup(TestData.GeneralHigh, 0.0);
            _admission.ChooseTrack("science");
            _admission.ContinueToPath();
            _admission.Apply("univ_b", "major_engineering");
            Assert.That(_presenter.EnrollSummary(), Is.EqualTo("입학: 새봄대학교 공대"));
            Assert.That(_presenter.EnrollResult().Lines, Does.Contain("고등학교를 졸업했어요"), "게시판 45");
            Setup(TestData.GeneralHigh);
            _admission.ChooseTrack("science");
            _admission.ContinueToPath();
            _admission.SkipCollege();
            Assert.That(_presenter.EnrollSummary(), Is.EqualTo("진학 안 함"));
        }

        [Test]
        public void JobPrepPassesCheck()
        {
            ChoiceTable choices = TestData.Choices();
            Assert.That(PrototypeDataCheck.ValidateJobPrep(choices), Is.Null);
            Assert.That(PrototypeDataCheck.Validate(choices, TestData.Schools(), TestData.Rules()), Is.Null);
            var broken = new ChoiceTable { choices = choices.choices.Where(c => c.id != "choice_job_suit").ToArray() };
            Assert.That(PrototypeDataCheck.ValidateJobPrep(broken), Does.Contain("choice_job_suit"));
            Assert.That(PrototypeDataCheck.ValidateJobPrep(null), Is.Not.Null);
        }

        [Test]
        public void WorkChoicesPassCheck()
        {
            ChoiceTable choices = TestData.Choices();
            Assert.That(PrototypeDataCheck.ValidateWork(choices), Is.Null);
            foreach (string id in new[]
            {
                WorkSession.RestId, WorkSession.OvertimeId, WorkSession.StudyCodingId,
                WorkSession.StudyLanguageId, WorkSession.StudyTechnicalId, WorkSession.SideJobId,
                WorkSession.RefactorId, WorkSession.BlogId, WorkSession.AppId,
            })
            {
                var missing = new ChoiceTable { choices = choices.choices.Where(c => c.id != id).ToArray() };
                Assert.That(PrototypeDataCheck.ValidateWork(missing), Does.Contain(id), id);
            }

            ChoiceData wrongStage = choices.choices.First(c => c.id == WorkSession.OvertimeId);
            string stage = wrongStage.stage;
            wrongStage.stage = "jobprep";
            Assert.That(PrototypeDataCheck.ValidateWork(choices), Does.Contain(WorkSession.OvertimeId));
            wrongStage.stage = stage;
            Assert.That(PrototypeDataCheck.ValidateWork(null), Is.Not.Null);
        }

        [Test]
        public void UniversityDataCheckAcceptsTheRealDataAndRejectsMissingJuniorCollege()
        {
            UniversityTable table = TestData.Universities();
            Assert.That(PrototypeDataCheck.ValidateUniversities(table), Is.Null);
            var broken = new UniversityTable
            {
                universities = table.universities.Where(u => !u.junior).ToArray(), majors = table.majors,
            };
            Assert.That(PrototypeDataCheck.ValidateUniversities(broken), Does.Contain("전문대"));
            Assert.That(PrototypeDataCheck.ValidateUniversities(null), Is.Not.Null);
        }

        [Test]
        public void GradeLabelsReadUniversity()
        {
            Assert.That(new[] { 0, 1, 2 }.Select(y => UiText.Grade(y, _rules, 0)),
                Is.EqualTo(new[] { "고1", "고2", "고3" }));
            Assert.That(UiText.Grade(3, _rules, 1), Is.EqualTo("재수"));
            Assert.That(UiText.Grade(4, _rules, 1), Is.EqualTo("대학 1학년"));
            Assert.That(UiText.Grade(3, _rules, 0), Is.EqualTo("대학 1학년"));
            Assert.That(UiText.Grade(6, _rules, 0), Is.EqualTo("대학 4학년"));
            Assert.That(UiText.SlotTime(3 * GameCalendar.SlotsPerYear, _rules, 0), Is.EqualTo("20세 · 대학 1학년 · 1학기"));
            Assert.That(UiText.SlotTime(3 * GameCalendar.SlotsPerYear, _rules, 0, 1),
                Is.EqualTo("21세 · 대학 1학년 · 1학기"), "휴학한 해만큼 나이가 늘어요");
            Assert.That(UiText.ShortSlot(3 * GameCalendar.SlotsPerYear + 1, _rules, 0), Is.EqualTo("대학 1학년 · 여름방학"));
        }

        [Test]
        public void ChoiceDataCheckNeedsUniversityPoolsAndUniqueIds()
        {
            ChoiceTable real = TestData.Choices();
            Assert.That(PrototypeDataCheck.Validate(real, TestData.Schools(), TestData.Rules()), Is.Null);
            var noUniv = new ChoiceTable { choices = real.choices.Where(c => c.stage != "university").ToArray() };
            Assert.That(PrototypeDataCheck.Validate(noUniv, TestData.Schools(), TestData.Rules()),
                Does.Contain("university"));
            var twice = new ChoiceTable { choices = real.choices.Concat(new[] { real.choices[0] }).ToArray() };
            Assert.That(PrototypeDataCheck.Validate(twice, TestData.Schools(), TestData.Rules()), Does.Contain("겹쳐"));
        }

        [Test]
        public void RejectedJuniorCollegeIsClosedOnThePathScreen()
        {
            Setup(TestData.GeneralHigh, 0.99);
            _admission.ChooseTrack("science");
            _admission.ContinueToPath();
            Assert.That(_presenter.PathPick((university, major) => { }, () => { }).JuniorOpen, Is.True);
            _admission.ApplyJuniorCollege();
            PathPickScreenData data = _presenter.PathPick((university, major) => { }, () => { });
            Assert.That(data.JuniorOpen, Is.False);
            Assert.That(data.JuniorText, Does.Contain("불합격").And.Contain("재수 뒤 다시 지원"));
        }

        // 지원하기 전에 문항 수·보기 수와 재수 횟수·학원비를 알려 줘요 (화면 명세 SCR-30, 결정 728~730).
        [Test]
        public void PathPickTellsInterviewAndRetake()
        {
            Setup(TestData.GeneralHigh);
            _admission.ChooseTrack("science");
            _admission.ContinueToPath();
            PathPickScreenData data = _presenter.PathPick((university, major) => { }, () => { });
            UniversityRowData b = data.Majors[0].Universities.Single(u => u.GradeText == "B급");
            Assert.That(b.InterviewText, Is.EqualTo("면접 4문항 · 보기 4개"));
            Assert.That(data.JuniorText, Does.EndWith("합격률 85% · 면접 3문항 · 보기 2개"));
            Assert.That((data.CanRetake, data.RetakeText),
                Is.EqualTo((true, "재수는 2번 더 할 수 있어요 · 한 해 공부하면 학원비 3,000,000원")));
        }

        [Test]
        public void AfterTwoRetakesTheButtonHides()
        {
            Setup(TestData.GeneralHigh, 0.99);
            for (int i = 0; i < AdmissionSession.MaxRetakes; i++)
            {
                RetakeOnce();
            }

            _admission.ChooseTrack("science");
            _admission.ContinueToPath();
            PathPickScreenData data = _presenter.PathPick((university, major) => { }, () => { });
            Assert.That((data.CanRetake, data.RetakeText), Is.EqualTo((false, "재수는 2번까지라 더 할 수 없어요")));
            MajorOption option = _admission.MajorOptions()[0];
            ApplyResult rejected = _admission.Apply(option.Universities[0].id, option.Major.id);
            Assert.That(_presenter.RejectedNotice(rejected), Does.Not.Contain("재수"));
        }

        private void RetakeOnce()
        {
            _admission.ChooseTrack("science");
            _admission.ContinueToPath();
            _admission.StartRetake();
            for (int slot = 0; slot < GameCalendar.SlotsPerYear; slot++)
            {
                _school.Choose(_school.BeginSlot().Affordable[0]);
            }

            _admission.FinishRetake();
        }

        [Test]
        public void InterviewQuizAndResultTexts()
        {
            Setup("school_science_high", 0.0);
            _admission.ChooseTrack("science");
            _admission.ContinueToPath();
            _admission.BeginInterview("univ_b", "major_engineering", TestData.Bank(), new FakeRandom());
            InterviewSession run = _admission.Interview;
            QuizScreenData quiz = _presenter.InterviewQuiz(i => { }, () => { });
            Assert.That(quiz.Header, Does.EndWith("면접 1/4 · 합격률 63%"));
            Assert.That((quiz.HelpLabel, quiz.Options.Count), Is.EqualTo((string.Empty, 4)));
            AnswerAllRight(run);
            ApplyResultScreenData data = _presenter.InterviewResult(
                _admission.FinishInterview(), run, () => { }, () => { }, () => { });
            Assert.That((data.Title, data.PrimaryLabel, data.SecondaryLabel), Is.EqualTo(("합격!", "다음", "")));
            Assert.That(data.Lines, Is.EqualTo(new[]
            {
                "기본 합격률 60% · 학교 가산 +3%p", "4문항 가운데 4문항 맞힘 · 답 보정 +16%p", "최종 합격률 79%",
            }));
        }

        private static void AnswerAllRight(InterviewSession run)
        {
            while (!run.Done)
            {
                run.Answer(run.Current.AnswerIndex);
                run.Next();
            }
        }

        // 재수 해의 공부 카드는 학원비를, 돈이 모자라면 독학과 절반 효과를 보여 줘요 (결정 729).
        [Test]
        public void RetakeStudyCardShowsTuitionOrSelfStudy()
        {
            Setup(TestData.GeneralHigh);
            _school.AddRetakeYear();
            var screens = new PrototypePresenter(_school, _rules, TestData.Schools());
            _school.AddMoney(100_000_000);
            Assert.That(StudyCard(screens).Cost, 
                Is.EqualTo(UiText.Won(-_school.SlotMoney(-SchoolLifeSession.RetakeTuition))));
            _school.AddMoney(-_school.Money);
            ChoiceCardData alone = StudyCard(screens);
            Assert.That((alone.Title, alone.Cost, alone.Enabled), Is.EqualTo(("독학 · study", "무료", true)));
        }

        private ChoiceCardData StudyCard(PrototypePresenter screens)
        {
            ChoiceData study = _school.FindChoice("test_high_study");
            var slot = new SlotStart { Options = { study }, Affordable = { study } };
            return screens.Choice(slot, pick => { }, () => { }).Cards.Single();
        }
    }
}
