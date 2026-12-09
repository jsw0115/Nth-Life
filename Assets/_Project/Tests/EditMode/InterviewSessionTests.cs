using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using NthLife.Core;
using NthLife.DataModels;
using NthLife.Life;

namespace NthLife.Tests
{
    /// <summary>
    /// 코딩 테스트·면접 문항 진행 (구현 계획 Task 4, 면접 설계 2장).
    /// </summary>
    public sealed class InterviewSessionTests
    {
        private static readonly string[] s_grades = { "S", "A", "B", "C", "D", "E" };

        private static Dictionary<string, QuizQuestionData> s_source;

        private static QuizBank Bank() => TestData.Bank();

        private static InterviewSession Interview(string grade, Career career, int seed)
        {
            return InterviewSession.Interview(Bank(), career, Companies.Of(grade), new SystemRandom(seed));
        }

        private static InterviewSession Coding(string grade, int seed)
        {
            return InterviewSession.CodingTest(Bank(), grade, new SystemRandom(seed));
        }

        private static QuizQuestionData Source(string id)
        {
            if (s_source == null)
            {
                s_source = new Dictionary<string, QuizQuestionData>();
                foreach (string name in new[] { "exam_developer", "job_developer", "job_office", "company_interview" })
                {
                    foreach (QuizQuestionData q in TestData.QuizBank(name).questions)
                    {
                        s_source[q.id] = q;
                    }
                }
            }

            return s_source[id];
        }

        [Test]
        public void CodingTestHasTenItemsOfGradeShape()
        {
            InterviewSession top = Coding("S", 1);
            Assert.That(top.Items.Count, Is.EqualTo(10));
            Assert.That(top.Items.All(i => i.Options.Count == 5 && i.QuestionId.StartsWith("eq_d_h")));

            InterviewSession low = Coding("E", 1);
            Assert.That(low.Items.Count, Is.EqualTo(10));
            Assert.That(low.Items.All(i => i.Options.Count == 2 && i.QuestionId.StartsWith("eq_d_e")));
        }

        [Test]
        public void CodingDifficultyFollowsCompanyGrade()
        {
            Assert.That(Coding("A", 2).Items.All(i => i.QuestionId.StartsWith("eq_d_h")));
            Assert.That(Coding("B", 2).Items.All(i => i.QuestionId.StartsWith("eq_d_n")));
            Assert.That(Coding("C", 2).Items.All(i => i.QuestionId.StartsWith("eq_d_n")));
            Assert.That(Coding("D", 2).Items.All(i => i.QuestionId.StartsWith("eq_d_e")));
        }

        [Test]
        public void OptionsAlwaysContainAnswer()
        {
            for (int seed = 1; seed <= 20; seed++)
            {
                foreach (string grade in s_grades)
                {
                    AssertKnowledgeItems(Coding(grade, seed), grade);
                    AssertKnowledgeItems(Interview(grade, Career.Developer, seed), grade);
                    AssertKnowledgeItems(Interview(grade, Career.Office, seed), grade);
                }
            }
        }

        private static void AssertKnowledgeItems(InterviewSession session, string grade)
        {
            foreach (QuizItem item in session.Items.Where(i => !i.IsStyle))
            {
                QuizQuestionData source = Source(item.QuestionId);
                Assert.That(item.Options.Count, Is.EqualTo(HiringRules.OptionCount(grade)), item.QuestionId);
                Assert.That(item.Options[item.AnswerIndex], Is.EqualTo(source.options[source.answer_index]));
                Assert.That(item.Options.Distinct().Count(), Is.EqualTo(item.Options.Count), item.QuestionId);
                Assert.That(item.Options.All(o => source.options.Contains(o)), item.QuestionId);
            }
        }

        [Test]
        public void InterviewShapeFollowsGrade()
        {
            InterviewSession s = Interview("S", Career.Developer, 3);
            Assert.That(s.Items.Count, Is.EqualTo(5));
            Assert.That(s.Items.Count(i => i.IsStyle), Is.EqualTo(1));
            Assert.That(s.Items.Count(i => i.QuestionId.StartsWith("CI-S-")), Is.EqualTo(1));
            Assert.That(s.Items.Count(i => i.QuestionId.StartsWith("JI-DEV-H")), Is.EqualTo(3));

            InterviewSession d = Interview("D", Career.Office, 3);
            Assert.That(d.Items.Count, Is.EqualTo(3));
            Assert.That(d.Items.Count(i => i.IsStyle), Is.EqualTo(1));
            Assert.That(d.Items.Count(i => i.QuestionId.StartsWith("CI-D-")), Is.EqualTo(1));
            Assert.That(d.Items.Count(i => i.QuestionId.StartsWith("JI-OFF-E")), Is.EqualTo(1));
        }

        [Test]
        public void InterviewDifficultiesMatchGradeTable()
        {
            InterviewSession a = Interview("A", Career.Developer, 4);
            Assert.That(a.Items.Count(i => i.QuestionId.StartsWith("CI-A-")), Is.EqualTo(1));
            Assert.That(a.Items.Count(i => i.QuestionId.StartsWith("JI-DEV-H")), Is.EqualTo(1));
            Assert.That(a.Items.Count(i => i.QuestionId.StartsWith("JI-DEV-N")), Is.EqualTo(2));

            InterviewSession c = Interview("C", Career.Office, 4);
            Assert.That(c.Items.Count(i => i.QuestionId.StartsWith("CI-C-")), Is.EqualTo(1));
            Assert.That(c.Items.Count(i => i.QuestionId.StartsWith("JI-OFF-N")), Is.EqualTo(1));
            Assert.That(c.Items.Count(i => i.QuestionId.StartsWith("JI-OFF-E")), Is.EqualTo(1));
        }

        [Test]
        public void StyleItemIncludesCompanyStyle()
        {
            for (int seed = 1; seed <= 10; seed++)
            {
                foreach (string grade in s_grades)
                {
                    AssertStyleItem(Interview(grade, Career.Developer, seed), grade);
                    AssertStyleItem(Interview(grade, Career.Office, seed), grade);
                }
            }
        }

        private static void AssertStyleItem(InterviewSession session, string grade)
        {
            QuizItem style = session.Items.Single(i => i.IsStyle);
            Assert.That(style.AnswerIndex, Is.EqualTo(-1));
            Assert.That(style.Options.Count, Is.EqualTo(HiringRules.OptionCount(grade)));
            Assert.That(style.Styles.Count, Is.EqualTo(style.Options.Count));
            Assert.That(style.Styles.Count(s => s == Companies.Of(grade).Style), Is.EqualTo(1));
        }

        [Test]
        public void TallyCountsAnswers()
        {
            InterviewSession session = Interview("D", Career.Developer, 5);
            int knowledgeSeen = 0;
            while (!session.Done)
            {
                QuizItem item = session.Current;
                if (item.IsStyle)
                {
                    Assert.That(session.Answer(item.Styles.ToList().IndexOf("challenge")), Is.True);
                }
                else
                {
                    int pick = knowledgeSeen++ == 0 ? item.AnswerIndex : (item.AnswerIndex + 1) % item.Options.Count;
                    Assert.That(session.Answer(pick), Is.EqualTo(pick == item.AnswerIndex));
                }
            }

            AnswerTally t = session.Tally;
            Assert.That((t.KnownRight, t.KnownWrong, t.StyleMatch, t.StyleMiss), Is.EqualTo((1, 1, 1, 0)));
            Assert.That(HiringRules.FinalRate(50, t), Is.EqualTo(54));
        }

        [Test]
        public void WrongStyleAnswerCountsAsMiss()
        {
            InterviewSession session = Interview("B", Career.Office, 6);
            while (!session.Done)
            {
                QuizItem item = session.Current;
                bool style = item.IsStyle;
                int pick = style ? item.Styles.ToList().FindIndex(s => s != "stability") : item.AnswerIndex;
                Assert.That(session.Answer(pick), Is.EqualTo(!style));
            }

            Assert.That(session.Tally.StyleMiss, Is.EqualTo(1));
            Assert.That(session.Tally.StyleMatch, Is.EqualTo(0));
            Assert.That(session.Tally.KnownRight, Is.EqualTo(3));
        }

        [Test]
        public void ScoreIsTenPerCorrect()
        {
            InterviewSession session = Coding("C", 7);
            for (int i = 0; i < 10; i++)
            {
                QuizItem item = session.Current;
                session.Answer(i < 7 ? item.AnswerIndex : (item.AnswerIndex + 1) % item.Options.Count);
            }

            Assert.That(session.Done, Is.True);
            Assert.That(session.CorrectCount, Is.EqualTo(7));
            Assert.That(session.Score, Is.EqualTo(70));
            Assert.Throws<InvalidOperationException>(() => session.Answer(0));
        }

        [Test]
        public void AnswerRejectsOutOfRangeOption()
        {
            InterviewSession session = Coding("E", 8);
            Assert.Throws<ArgumentOutOfRangeException>(() => session.Answer(2));
            Assert.Throws<ArgumentOutOfRangeException>(() => session.Answer(-1));
            Assert.That(session.Index, Is.EqualTo(0));
        }

        [Test]
        public void NoRepeatInSession()
        {
            for (int seed = 1; seed <= 20; seed++)
            {
                foreach (string grade in s_grades)
                {
                    AssertNoRepeat(Coding(grade, seed));
                    AssertNoRepeat(Interview(grade, Career.Developer, seed));
                }
            }
        }

        private static void AssertNoRepeat(InterviewSession session)
        {
            var ids = session.Items.Select(i => i.QuestionId).ToList();
            Assert.That(ids.Distinct().Count(), Is.EqualTo(ids.Count));
        }

        [Test]
        public void SameSeedGivesSameItems()
        {
            var first = Interview("A", Career.Developer, 9).Items.Select(i => i.QuestionId + i.AnswerIndex);
            var second = Interview("A", Career.Developer, 9).Items.Select(i => i.QuestionId + i.AnswerIndex);
            Assert.That(first, Is.EqualTo(second));
        }

        private static InterviewSession Promotion(Career career, string grade, int level, int seed)
        {
            return InterviewSession.PromotionExam(Bank(), career, grade, level, new SystemRandom(seed));
        }

        [Test]
        public void PromotionExamShape()
        {
            InterviewSession session = Promotion(Career.Office, "C", 2, 3);
            Assert.That(session.Items.Count, Is.EqualTo(10));
            Assert.That(session.Items.All(i => i.QuestionId.StartsWith("eq_o_e")), Is.True);
            Assert.That(session.Items.Select(i => i.QuestionId).Distinct().Count(), Is.EqualTo(10));
            Assert.That(session.Items.All(i => i.Options.Count == 3), Is.True);
            Assert.That(Promotion(Career.Office, "S", 2, 3).Items.All(i => i.Options.Count == 5), Is.True);
            Assert.That(Promotion(Career.Office, "E", 2, 3).Items.All(i => i.Options.Count == 2), Is.True);
        }

        [Test]
        public void PromotionExamDifficulty()
        {
            foreach (Career career in new[] { Career.Office, Career.Developer })
            {
                string prefix = career == Career.Office ? "eq_o_" : "eq_d_";
                Assert.That(Promotion(career, "B", 3, 4).Items.All(i => i.QuestionId.StartsWith(prefix + "e")));
                Assert.That(Promotion(career, "B", 4, 4).Items.All(i => i.QuestionId.StartsWith(prefix + "n")));
                Assert.That(Promotion(career, "B", 5, 4).Items.All(i => i.QuestionId.StartsWith(prefix + "h")));
                Assert.That(Promotion(career, "B", 6, 4).Items.All(i => i.QuestionId.StartsWith(prefix + "h")));
            }
        }

        [Test]
        public void PromotionExamScore()
        {
            InterviewSession session = Promotion(Career.Office, "C", 3, 5);
            for (int i = 0; i < 10; i++)
            {
                QuizItem item = session.Current;
                session.Answer(i < 7 ? item.AnswerIndex : (item.AnswerIndex + 1) % item.Options.Count);
            }

            Assert.That(session.Score, Is.EqualTo(70));
        }
    }
}
