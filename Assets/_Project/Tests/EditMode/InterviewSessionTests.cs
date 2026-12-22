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

        // ---- 보기 지우기, 정답 공개 (게시판 9, 결정 581) ----

        private static InterviewSession Helped(string grade, int ability, int seed = 1)
        {
            return InterviewSession.CodingTest(Bank(), grade, new SystemRandom(seed), ability);
        }

        [TestCase(0, 0)]
        [TestCase(29, 0)]
        [TestCase(30, 1)]
        [TestCase(59, 1)]
        [TestCase(60, 2)]
        [TestCase(89, 2)]
        [TestCase(90, 3)]
        [TestCase(100, 3)]
        public void HelpCountFollowsAbility(int ability, int helps)
        {
            Company company = Companies.Of("C");
            Assert.That(HiringRules.HelpCount(ability), Is.EqualTo(helps));
            Assert.That(Helped("C", ability).HelpsLeft, Is.EqualTo(helps), "코딩 테스트");
            Assert.That(InterviewSession.PromotionExam(Bank(), Career.Office, "C", 2, new SystemRandom(1), ability)
                .HelpsLeft, Is.EqualTo(helps), "승진 시험");
            Assert.That(InterviewSession.Interview(Bank(), Career.Office, company, new SystemRandom(1), ability)
                .HelpsLeft, Is.EqualTo(helps), "면접");
        }

        // 능력치를 넘겨도 문항은 그대로예요: 문항을 뽑는 무작위를 더 쓰지 않아요.
        [Test]
        public void AbilityDoesNotChangeTheDrawnItems()
        {
            var plain = Helped("A", 0, 9).Items.Select(i => i.QuestionId + i.AnswerIndex);
            Assert.That(Helped("A", 100, 9).Items.Select(i => i.QuestionId + i.AnswerIndex), Is.EqualTo(plain));
        }

        [Test]
        public void RemoveWrongKeepsTheAnswerAndTwoOptions()
        {
            for (int seed = 1; seed <= 30; seed++)
            {
                foreach (string grade in s_grades)
                {
                    InterviewSession session = Helped(grade, 100, seed);
                    int removable = Math.Min(3, HiringRules.OptionCount(grade) - 2);
                    var random = new SystemRandom(seed);
                    for (int i = 0; i < removable; i++)
                    {
                        Assert.That(session.RemoveWrong(random), Is.True);
                    }

                    Assert.That(session.HelpsLeft, Is.EqualTo(3 - removable));
                    Assert.That(session.RemoveWrong(random), Is.False, "보기 2개는 남아요: " + grade);
                    Assert.That(session.HelpsLeft, Is.EqualTo(3 - removable), "못 지우면 수가 줄지 않아요");
                    Assert.That(session.Current.Removed.Distinct().Count(), Is.EqualTo(removable));
                    Assert.That(session.Current.Removed, Has.No.Member(session.Current.AnswerIndex));
                }
            }
        }

        // 늘 첫 오답을 지우면 지운 자리로 정답을 알 수 있어요. 어느 오답이든 지워질 수 있어야 해요.
        [Test]
        public void RemovedPlaceDoesNotTellTheAnswer()
        {
            var places = new HashSet<int>();
            for (int seed = 1; seed <= 40; seed++)
            {
                InterviewSession session = Helped("S", 30);
                session.RemoveWrong(new SystemRandom(seed));
                places.Add(session.Current.Removed[0]);
            }

            Assert.That(places.Count, Is.EqualTo(4), "보기 5개 가운데 오답 4개가 모두 나와요");
        }

        [Test]
        public void HelpsRunOutAndDoNotRefill()
        {
            InterviewSession session = Helped("C", 30);
            Assert.That(session.RemoveWrong(new SystemRandom(1)), Is.True);
            session.Answer(session.Current.AnswerIndex);
            session.Next();
            Assert.That(session.CanRemove, Is.False);
            Assert.That(session.RemoveWrong(new SystemRandom(1)), Is.False);
            Assert.That(session.Current.Removed, Is.Empty);
        }

        [Test]
        public void RemovedOptionCannotBePicked()
        {
            InterviewSession session = Helped("C", 30);
            session.RemoveWrong(new SystemRandom(1));
            int removed = session.Current.Removed[0];
            Assert.That(session.TryAnswer(removed), Is.False);
            Assert.Throws<ArgumentOutOfRangeException>(() => session.Answer(removed));
            Assert.That(session.Index, Is.EqualTo(0));
        }

        // 답을 냄 → 정답 공개 → [다음]. 공개한 동안 다시 눌러도 답과 점수가 바뀌지 않아요.
        [Test]
        public void RevealedAnswerIsFinal()
        {
            InterviewSession session = Helped("C", 90);
            int answer = session.Current.AnswerIndex;
            int wrong = (answer + 1) % session.Current.Options.Count;
            Assert.That(session.Next(), Is.False, "아직 답하지 않았어요");
            Assert.That(session.TryAnswer(wrong), Is.True);
            Assert.That((session.Revealed, session.Picked, session.ShownIndex), Is.EqualTo((true, wrong, 0)));
            Assert.That(session.TryAnswer(answer), Is.False);
            Assert.That(session.RemoveWrong(new SystemRandom(1)), Is.False, "공개한 동안은 못 지워요");
            Assert.That((session.CorrectCount, session.Index, session.HelpsLeft), Is.EqualTo((0, 1, 3)));
            Assert.That(session.Next(), Is.True);
            Assert.That(session.Next(), Is.False, "[다음]을 두 번 눌러도 문항을 건너뛰지 않아요");
            Assert.That((session.Revealed, session.ShownIndex, session.Index), Is.EqualTo((false, 1, 1)));
        }

        // 성향 문항은 맞음·틀림이나 지운 보기로 회사 성향이 드러나지 않게 해요 (결정 134).
        [Test]
        public void StyleItemIsNeitherHelpedNorRevealed()
        {
            InterviewSession session = InterviewSession.Interview(
                Bank(), Career.Office, Companies.Of("S"), new SystemRandom(2), 100);
            while (!session.Current.IsStyle)
            {
                session.TryAnswer(session.Current.AnswerIndex);
                session.Next();
            }

            Assert.That(session.HelpsLeft, Is.EqualTo(3));
            Assert.That(session.CanRemove || session.RemoveWrong(new SystemRandom(1)), Is.False);
            Assert.That(session.TryAnswer(0), Is.True);
            Assert.That(session.Done && !session.Revealed, Is.True);
            Assert.That(session.TryAnswer(0), Is.False, "끝난 뒤의 탭은 무시해요");
        }

        [Test]
        public void ExplanationComesFromTheBank()
        {
            QuizBankData exam = TestData.QuizBank("exam_developer");
            foreach (QuizQuestionData q in exam.questions)
            {
                q.explanation = "해설 " + q.id;
            }

            var bank = new QuizBank(
                exam, TestData.QuizBank("job_developer"), TestData.QuizBank("job_office"),
                TestData.QuizBank("company_interview"), TestData.QuizBank("style_interview"),
                TestData.QuizBank("exam_office"));
            InterviewSession session = InterviewSession.CodingTest(bank, "C", new SystemRandom(1));
            Assert.That(session.Items.All(i => i.Explanation == "해설 " + i.QuestionId), Is.True);
            InterviewSession revived = InterviewSession.Restore(session.ToSave());
            Assert.That(revived.Items.All(i => i.Explanation == "해설 " + i.QuestionId), Is.True, "세이브에도 있어요");
        }
    }
}
