using System.Collections.Generic;
using System.Linq;
using NthLife.Core;
using NthLife.DataModels;
using NthLife.Life;
using NUnit.Framework;

namespace NthLife.Tests
{
    /// <summary>최근에 낸 시험 문항 목록의 저장이에요 (게시판 51).</summary>
    public sealed partial class StageRoundTripTests
    {
        private static InterviewSession ExamOf(Stage stage, int seed) => InterviewSession.PromotionExam(
            TestData.Bank(), Career.Office, "C", 2, new SystemRandom(seed), 0, stage.Job.RecentQuestions);

        private static List<string> IdsOf(InterviewSession run) => run.Items.Select(i => i.QuestionId).ToList();

        [Test]
        public void RecentQuestionsKeepTheLastTwentyOldestFirst()
        {
            Stage stage = JobStage();
            var asked = new List<string>();
            for (int year = 0; year < 3; year++)
            {
                InterviewSession run = ExamOf(stage, year);
                stage.Job.RememberQuestions(run);
                asked.AddRange(IdsOf(run));
            }

            Assert.That(asked.Skip(10).Distinct().Count(), Is.EqualTo(20), "잇따른 두 시험은 문항이 안 겹쳐요");
            Assert.That(stage.Job.RecentQuestions, Is.EqualTo(asked.Skip(10)));
            Stage revived = Revive(stage);
            Assert.That(revived.Job.RecentQuestions, Is.EqualTo(stage.Job.RecentQuestions));
            AssertSameStage(stage, revived);
        }

        [Test]
        public void AskingAgainMovesTheQuestionToTheEnd()
        {
            Stage stage = JobStage();
            InterviewSession first = ExamOf(stage, 1);
            InterviewSession second = ExamOf(stage, 2);
            stage.Job.RememberQuestions(first);
            stage.Job.RememberQuestions(second);
            stage.Job.RememberQuestions(first);
            Assert.That(stage.Job.RecentQuestions.Distinct().Count(), Is.EqualTo(stage.Job.RecentQuestions.Count));
            Assert.That(stage.Job.RecentQuestions.Skip(stage.Job.RecentQuestions.Count - 10), Is.EqualTo(IdsOf(first)));
        }

        [Test]
        public void CodingTestIsRememberedWhenApplying()
        {
            Stage stage = JobStage(graduate: true);
            ReachSeason(stage, Career.Developer);
            List<string> first = IdsOf(stage.Job.Apply("C").CodingTest);
            Assert.That(stage.Job.RecentQuestions, Is.EqualTo(first));
            AnswerQuiz(stage.Job.Current.CodingTest, null, -1, false);
            stage.Job.FinishCodingTest();
            stage.Job.Withdraw();
            Assert.That(IdsOf(stage.Job.Apply("B").CodingTest).Intersect(first), Is.Empty, "같은 난이도의 다른 회사");
        }

        // 최근 문항은 없어도 되는 값이라, 목록이 없거나 이상해도 판을 버리지 않아요 (S9).
        [Test]
        public void OddRecentListDoesNotLoseTheLife()
        {
            Stage cut = JobStage();
            JobSaveData data = cut.Job.ToSave();
            data.recent_questions = null;
            Assert.That(RecentAfter(cut, data), Is.Empty);
            data.recent_questions = new List<string> { null, "", "eq_o_e_01", "eq_o_e_01" };
            Assert.That(RecentAfter(cut, data), Is.EqualTo(new[] { "eq_o_e_01" }));
            data.recent_questions = Enumerable.Range(0, 30).Select(i => "q" + i).ToList();
            Assert.That(RecentAfter(cut, data), Is.EqualTo(Enumerable.Range(10, 20).Select(i => "q" + i)));
        }

        private static IEnumerable<string> RecentAfter(Stage cut, JobSaveData data)
        {
            Stage revived = ReviveBeforeJob(cut);
            revived.Job.Restore(data);
            return revived.Job.RecentQuestions;
        }
    }
}
