using System;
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
        public void TopRankIsItsOwnEnding()
        {
            Assert.That((int)EndingKind.Bureau, Is.EqualTo((int)EndingKind.LabDirector + 1));
            Assert.That(UiText.EndingName(EndingKind.Bureau), Is.EqualTo("국장"));
            Assert.That(UiText.EndingName(EndingKind.HappyOld), Is.EqualTo("행복한 노후"), "이름 줄이 밀리지 않아요");
            Assert.That(AchievementJudge.CollectorEndings, Has.No.Member(nameof(EndingKind.Bureau)));
        }

        private static int Pay(int level, int years) =>
            WorkRules.MonthlyPay(FirstPay, Career.Civil, WorkTrack.None, level, years);
    }
}
