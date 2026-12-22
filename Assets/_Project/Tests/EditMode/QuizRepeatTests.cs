using System.Collections.Generic;
using System.Linq;
using NthLife.Core;
using NthLife.DataModels;
using NthLife.Life;
using NUnit.Framework;

namespace NthLife.Tests
{
    /// <summary>한 시험 안에서 틀이 겹치지 않고, 최근에 낸 문항은 빼요 (게시판 51).</summary>
    public sealed class QuizRepeatTests
    {
        private const string Easy = "easy";

        // 쉬운 시험 문항만 갈아 끼운 은행이에요. 문항 i의 틀은 templateOf(i)예요 (null이면 틀이 없는 v1 데이터).
        private static QuizBank Bank(int count, System.Func<int, string> templateOf)
        {
            var exam = new QuizBankData { questions = Enumerable.Range(0, count).Select(i => new QuizQuestionData
            {
                id = "q" + i, difficulty = Easy, text = "문제 " + i, template = templateOf(i),
                options = new[] { "가", "나", "다", "라", "마" },
            }).ToArray() };
            return new QuizBank(exam, TestData.QuizBank("job_developer"), TestData.QuizBank("job_office"),
                TestData.QuizBank("company_interview"), TestData.QuizBank("style_interview"), exam);
        }

        // E급 코딩 테스트와 대리 승진 시험은 모두 쉬운 문항이에요.
        private static List<string> CodingIds(QuizBank bank, int seed, params string[] recent) =>
            Ids(InterviewSession.CodingTest(bank, "E", new SystemRandom(seed), 0, recent));

        private static List<string> ExamIds(QuizBank bank, int seed, params string[] recent) =>
            Ids(InterviewSession.PromotionExam(bank, Career.Office, "E", 2, new SystemRandom(seed), 0, recent));

        private static List<string> Ids(InterviewSession run) => run.Items.Select(i => i.QuestionId).ToList();

        private static string TemplateOf(string id, int templates) => "t" + int.Parse(id.Substring(1)) % templates;

        [Test]
        public void TemplatesDoNotRepeatInOneExam()
        {
            QuizBank bank = Bank(36, i => "t" + i % 12);
            for (int seed = 1; seed <= 30; seed++)
            {
                foreach (List<string> ids in new[] { CodingIds(bank, seed), ExamIds(bank, seed) })
                {
                    Assert.That(ids.Select(id => TemplateOf(id, 12)).Distinct().Count(), Is.EqualTo(10), "씨앗 " + seed);
                }
            }
        }

        [TestCase(null)]
        [TestCase("")]
        public void QuestionsWithoutTemplateAreTheirOwn(string template)
        {
            QuizBank bank = Bank(10, i => template);
            Assert.That(ExamIds(bank, 1).Distinct().Count(), Is.EqualTo(10), "틀이 비어도 10문항을 모두 써요");
        }

        [Test]
        public void TooFewTemplatesStillMakeAnExam()
        {
            List<string> ids = ExamIds(Bank(20, i => "t" + i % 4), 3);
            Assert.That(ids.Distinct().Count(), Is.EqualTo(10), "문항은 겹치지 않아요");
            Assert.That(ids.Take(4).Select(id => TemplateOf(id, 4)).Distinct().Count(), Is.EqualTo(4));
        }

        [Test]
        public void RecentQuestionsAreLeftOut()
        {
            QuizBank bank = Bank(60, i => "t" + i % 20);
            for (int seed = 1; seed <= 30; seed++)
            {
                List<string> first = ExamIds(bank, seed);
                List<string> second = ExamIds(bank, seed, first.ToArray());
                List<string> third = ExamIds(bank, seed, first.Concat(second).ToArray());
                Assert.That(second.Intersect(first), Is.Empty);
                Assert.That(third.Intersect(first.Concat(second)), Is.Empty);
                Assert.That(third.Select(id => TemplateOf(id, 20)).Distinct().Count(), Is.EqualTo(10));
            }
        }

        [Test]
        public void OldestRecentQuestionsComeBackFirst()
        {
            string[] recent = { "q7", "q3", "q9", "q1", "q5", "q0", "q2" }; // 오래된 것부터
            List<string> ids = ExamIds(Bank(12, i => null), 1, recent);
            Assert.That(ids.Take(5), Is.EquivalentTo(new[] { "q4", "q6", "q8", "q10", "q11" }));
            Assert.That(ids.Skip(5), Is.EqualTo(new[] { "q7", "q3", "q9", "q1", "q5" }));
        }

        [Test]
        public void UnknownRecentIdsChangeNothing()
        {
            QuizBank bank = TestData.Bank();
            Assert.That(CodingIds(bank, 5, "지워진 문항"), Is.EqualTo(CodingIds(bank, 5)));
        }
    }
}
