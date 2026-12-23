using System;
using System.Linq;
using NthLife.Characters;
using NthLife.Gauges;
using NthLife.Life;
using NthLife.Tests;
using NUnit.Framework;

namespace NthLife.UI.Tests
{
    /// <summary>공무원의 수치, 공채, 직장 규칙이에요 (게시판 13, 결정 654·656). 값은 인생전체 수치 초안 8-1장 B안·가안이에요.</summary>
    public sealed class CivilServantTests
    {
        private const int FirstPay = 2348115;

        [Test]
        public void FirstPayIgnoresGrades()
        {
            Assert.That(HiringRules.StartingPay(Career.Civil, "C", Education.University, "S"), Is.EqualTo(FirstPay));
            Assert.That(HiringRules.StartingPay(Career.Civil, "C", Education.HighSchool, null), Is.EqualTo(FirstPay));
        }

        // 계산기(career_calc.py) B안: 35년을 마친 국장의 월급이 7,519,838원이에요.
        [Test]
        public void PayRisesEveryYearAndByRank()
        {
            Assert.That(Pay(1, 0), Is.EqualTo(FirstPay));
            Assert.That(Pay(1, 1), Is.EqualTo(2383337));
            Assert.That(Pay(5, 35), Is.EqualTo(7519838));
            Assert.That(WorkRules.MonthlyPay(FirstPay, Career.Office, WorkTrack.None, 1, 10), Is.EqualTo(FirstPay),
                "회사원은 근속으로 오르지 않아요");
        }

        [Test]
        public void StayYearsAreFiveFiveSixEightAndHighSchoolIsTwoLater()
        {
            int[] stay = { 5, 5, 6, 8, int.MaxValue };
            for (var level = 1; level <= stay.Length; level++)
            {
                Assert.That(WorkRules.MinYears(Career.Civil, level, 4), Is.EqualTo(stay[level - 1]));
            }

            Assert.That(WorkRules.MinYears(Career.Civil, 1, 6), Is.EqualTo(7), "고졸은 첫 승진이 2년 늦어요");
            Assert.That(WorkRules.MinYears(Career.Civil, 2, 6), Is.EqualTo(5));
            Assert.That(WorkRules.MinYears(Career.Office, 2, 6), Is.EqualTo(WorkRules.MinYears(2, 6)));
        }

        [Test]
        public void InterviewStartsAtSixtyAndIgnoresUniversityAndExamScore()
        {
            var profile = new HireProfile
            {
                Career = Career.Civil, Education = Education.University, UniversityGrade = "S", Ability = 50,
            };

            Assert.That(HiringRules.ShownRate(profile, "C", 100), Is.EqualTo(60));
        }

        [Test]
        public void FailingTheWrittenExamEndsThisYear()
        {
            JobPlay play = JobPlay.Graduated("female");
            play.ReachSeason(Career.Civil);
            Assert.That(play.Job.Offers(), Has.Count.EqualTo(1), "공채는 한 곳이에요");
            JobApplication app = play.Job.Apply("C");
            Assert.That(app.CodingTest.Items, Has.Count.EqualTo(HiringRules.CodingQuestions));

            play.AnswerAll(app.CodingTest, false);
            play.Job.FinishCodingTest();
            ApplyResultScreenData result = play.Presenter().CodingResult(() => { }, () => { });

            Assert.That(play.Job.PassedTest, Is.False);
            Assert.That(result.Title, Is.EqualTo("필기 시험 0점"));
            Assert.That(result.PrimaryLabel, Is.EqualTo("돌아가기"));
            Assert.That(result.SecondaryLabel, Is.Empty);
            Assert.Throws<InvalidOperationException>(() => play.Job.StartInterview());
            play.Job.Withdraw();
            Assert.That(play.Job.Offers()[0].State, Is.EqualTo(OfferState.AppliedThisSeason));
        }

        [Test]
        public void PassingBothMakesANinthGradeOfficer()
        {
            JobPlay play = JobPlay.Graduated("female", 0.0);
            play.ReachSeason(Career.Civil);
            JobApplication app = play.Job.Apply("C");
            play.AnswerAll(app.CodingTest, true);
            play.Job.FinishCodingTest();
            Assert.That(play.Job.PassedTest, Is.True);
            play.Job.StartInterview();
            play.AnswerAll(app.Interview, true);
            Assert.That(play.Job.Decide().Hired, Is.True);

            HireRecord hire = play.Job.ConfirmHire();

            Assert.That(hire.CompanyName, Is.EqualTo("정부청사"));
            Assert.That(hire.Rank, Is.EqualTo("9급"));
            Assert.That(hire.Career, Is.EqualTo(Career.Civil));
            Assert.That(hire.MonthlyPay, Is.EqualTo(FirstPay));
        }

        [Test]
        public void OfficersGetRaisesAndNeverTransfer()
        {
            WorkPlay play = WorkPlay.Begin(Career.Civil, basePay: FirstPay);
            Assert.That(play.Work.MonthlyPay, Is.EqualTo(FirstPay));
            Assert.That(play.Work.RankName, Is.EqualTo("9급"));

            play.Year();
            play.Work.Settle();

            Assert.That(play.Work.TotalYears, Is.EqualTo(1));
            Assert.That(play.Work.MonthlyPay, Is.EqualTo(2383337));
            Assert.That(play.Work.CanSeekTransfer, Is.False);
        }

        [Test]
        public void ForcedOvertimeCostsHalfTheMental()
        {
            WorkPlay play = WorkPlay.Begin(Career.Civil, basePay: FirstPay);
            play.School.Gauges.Set(GaugeType.Mental, 50);

            play.Work.AcceptOvertime(LateSnack.None);

            Assert.That(play.School.Gauges.Get(GaugeType.Mental), Is.EqualTo(46));
            Assert.That(WorkEventPresenter.Overtime(() => { }, () => { }, null, -4).Message, Does.Contain("멘탈 −4"));
        }

        [Test]
        public void ReachingTheBureauMakesTheEnding()
        {
            var top = new EndingFacts(Career.Civil, WorkTrack.None, 5, 50, 0, 0, true);
            var below = new EndingFacts(Career.Civil, WorkTrack.None, 4, 50, 0, 0, false);

            Assert.That(string.Join(" ", EndingRules.Met(top)), Is.EqualTo("Bureau FullRetirement"));
            Assert.That(EndingRules.Met(below), Is.Empty);
        }

        // 필기와 승진 시험이 다른 직업의 문제를 빌려 쓰지 않아요 (게시판 13).
        [Test]
        public void ExamQuestionsComeFromTheCareersOwnBank()
        {
            QuizBank bank = TestData.Bank();
            Assert.That(bank.Exam(Career.Civil, "normal").Select(q => q.id), Has.All.StartsWith("eq_c_"));
            Assert.That(bank.Exam(Career.Researcher, "normal").Select(q => q.id), Has.All.StartsWith("eq_r_"));
            JobPlay play = JobPlay.Graduated("female");
            play.ReachSeason(Career.Civil);
            var own = bank.Exam(Career.Civil, "normal").Select(q => q.text).ToList();

            JobApplication app = play.Job.Apply("C");

            Assert.That(app.CodingTest.Items.Select(i => i.Text), Is.SubsetOf(own));
        }

        // 정부청사 면접에는 회사 문제(다솜테크)가 섞이지 않아요.
        [Test]
        public void CivilInterviewHasNoCompanyQuestion()
        {
            JobPlay play = JobPlay.Graduated("female");
            play.ReachSeason(Career.Civil);
            JobApplication app = play.Job.Apply("C");
            play.AnswerAll(app.CodingTest, true);
            play.Job.FinishCodingTest();

            play.Job.StartInterview();

            var company = TestData.Bank().CompanySpecific("C").Select(q => q.text).ToList();
            Assert.That(app.Interview.Items.Select(i => i.Text).Intersect(company), Is.Empty);
            Assert.That(app.Interview.Items, Has.Count.EqualTo(HiringRules.InterviewQuestions("C")));
        }

        // 마지막 월급은 퇴직금을 계산한 월급과 같아요. 결산이 근속을 늘린 뒤에 읽으면 한 해 치가 더 붙어요.
        [Test]
        public void LastPayMatchesTheSeverancePay()
        {
            WorkPlay play = WorkPlay.Begin(Career.Civil, basePay: FirstPay);
            play.Year();
            play.Work.Settle();
            play.Work.RequestResign();
            play.Year();

            YearEndReport report = play.Work.Settle();

            Assert.That(play.Work.Resigned, Is.True);
            Assert.That(play.Work.LastPay, Is.EqualTo(Pay(1, 1)));
            Assert.That(report.Severance, Is.EqualTo(WorkRules.Severance(Pay(1, 1), play.Work.CompanyYears)));
        }

        [Test]
        public void RejoiningHasNoNegotiationRaise()
        {
            WorkPlay play = WorkPlay.Begin(Career.Civil, basePay: FirstPay);

            Assert.That(play.Work.PayAt(FirstPay), Is.EqualTo(FirstPay));
        }

        [Test]
        public void TopRankIsItsOwnEnding()
        {
            Assert.That((int)EndingKind.Bureau, Is.EqualTo((int)EndingKind.LabDirector + 1));
            Assert.That(UiText.EndingName(EndingKind.Bureau), Is.EqualTo("국장"));
            Assert.That(UiText.EndingName(EndingKind.HappyOld), Is.EqualTo("행복한 노후"), "이름 줄이 밀리지 않아요");
            Assert.That(AchievementJudge.CollectorEndings, Has.No.Member(nameof(EndingKind.Bureau)));
        }

        // 컨트롤러의 화면 흐름이에요. 문제 묶음은 시험용 취업 세션이 들고 있어요 (씬 연결은 씬을 다시 만들어야 생겨요).
        [Test]
        public void FailedExamScreenGoesBackToTheNextYear()
        {
            JobPlay jobs = JobPlay.Graduated("female");
            jobs.ReachSeason(Career.Civil);
            using (TownRig rig = TownRig.WithPlay(jobs))
            {
                rig.Call("ShowCompanyPick");
                rig.Call("OnCompanyApply", "C");
                Solve(rig, jobs.Job.Current.CodingTest, JobPresenter.ExamTitle, false);
                Assert.That(rig.Get<ApplyResultView>("_applyResult").gameObject.activeSelf, Is.True);

                rig.Call("OnWithdraw");
                rig.Call("OnNextYear");

                Assert.That(jobs.Job.Phase, Is.EqualTo(JobPhase.PickCareer));
                Assert.That(rig.Get<CareerPickView>("_careerPick").gameObject.activeSelf, Is.True);
            }
        }

        [Test]
        public void PassedExamLeadsToTheGovernmentOffice()
        {
            JobPlay jobs = JobPlay.Graduated("female", 0.0);
            jobs.ReachSeason(Career.Civil);
            using (TownRig rig = TownRig.WithPlay(jobs))
            {
                rig.Call("ShowCompanyPick");
                rig.Call("OnCompanyApply", "C");
                Solve(rig, jobs.Job.Current.CodingTest, JobPresenter.ExamTitle, true);
                rig.Call("StartInterviewQuiz");
                Solve(rig, jobs.Job.Current.Interview, "정부청사 면접", true);
                rig.Call("ShowJoin");
                rig.Call("StartWork");

                Assert.That(rig.Get<WorkSession>("_work").Career, Is.EqualTo(Career.Civil));
                Assert.That(rig.Map.WorkScene, Is.EqualTo("gov_office"));
            }
        }

        // 화면이 부르는 순서대로 답하고 [다음]을 눌러요.
        private static void Solve(TownRig rig, InterviewSession run, string title, bool right)
        {
            while (!run.Done)
            {
                QuizItem item = run.Current;
                var pick = 0;
                while ((item.IsStyle ? item.Styles[pick] == "stability" : pick == item.AnswerIndex) != right)
                {
                    pick++;
                }

                rig.Call("OnQuizAnswered", title, pick);
                rig.Call("OnQuizNext", title);
            }
        }

        private static int Pay(int level, int years) =>
            WorkRules.MonthlyPay(FirstPay, Career.Civil, WorkTrack.None, level, years);
    }
}
