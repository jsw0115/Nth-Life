using System.Collections.Generic;
using System.Linq;
using NthLife.Core;
using NthLife.DataModels;
using NthLife.Life;
using NUnit.Framework;

namespace NthLife.Tests
{
    /// <summary>면접의 첫 질문을 살아온 기록에서 뽑아요 (게시판 10).</summary>
    public sealed class RecordQuestionTests
    {
        private static LifeRecord Full() => new LifeRecord
        {
            Major = "공대", Leave = "워킹홀리데이", InternDone = true, Certificates = 2,
            Activity = "코딩 동아리", ActivityCount = 5,
        };

        private static string Asked(LifeRecord record) => RecordQuestions.Pick(record, new SystemRandom(1)).text;

        [Test]
        public void EmptyRecordAsksAboutSchoolLife()
        {
            QuizQuestionData question = RecordQuestions.Pick(new LifeRecord(), new SystemRandom(1));
            Assert.That(question.id, Is.EqualTo(RecordQuestions.MemoryId));
            Assert.That(question.text, Does.Contain("학교생활에서").And.Contain("기억나는 일"));
        }

        [Test]
        public void QuestionNamesTheRecord()
        {
            Assert.That(Asked(new LifeRecord { Major = "공대" }), Does.Contain("공대 전공"));
            Assert.That(Asked(new LifeRecord { Leave = "워킹홀리데이" }), Does.Contain("워킹홀리데이"));
            Assert.That(Asked(new LifeRecord { InternDone = true }), Does.Contain("인턴"));
            Assert.That(Asked(new LifeRecord { Certificates = 2 }), Does.Contain("자격증 2개"));
            Assert.That(Asked(new LifeRecord { Activity = "코딩 동아리", ActivityCount = 5 }),
                Does.Contain("코딩 동아리").And.Contain("5번"));
        }

        [Test]
        public void EveryRecordCanBeAskedAndMemoryIsOnlyTheFallback()
        {
            var ids = new HashSet<string>();
            for (int seed = 0; seed < 200; seed++)
            {
                ids.Add(RecordQuestions.Pick(Full(), new SystemRandom(seed)).id);
            }

            Assert.That(ids.Count, Is.EqualTo(5));
            Assert.That(ids, Has.No.Member(RecordQuestions.MemoryId));
        }

        // 은행의 성향 문항과 같은 모양이에요: 보기 5개, 회사 성향 보기가 하나씩 (QuizBank.CheckStyle).
        [Test]
        public void EveryQuestionHasOneAnswerPerStyle()
        {
            var questions = Enumerable.Range(0, 200)
                .Select(seed => RecordQuestions.Pick(Full(), new SystemRandom(seed)))
                .Append(RecordQuestions.Pick(new LifeRecord(), new SystemRandom(1)));
            foreach (QuizQuestionData question in questions)
            {
                Assert.That(question.answers.Select(a => a.text).Distinct().Count(), Is.EqualTo(5), question.id);
                foreach (string style in Companies.All.Select(c => c.Style).Distinct())
                {
                    Assert.That(question.answers.Count(a => a.style == style), Is.EqualTo(1), question.id + style);
                }
            }
        }

        private static InterviewSession Interview(Company company, LifeRecord record) => InterviewSession.Interview(
            TestData.Bank(), Career.Office, company, new SystemRandom(3), 0,
            record == null ? null : RecordQuestions.Item(record, company, new SystemRandom(4)));

        // 기록 질문이 성향 문항 자리를 맡아서 S·A 5, B·C 4, D·E 3문항이에요 (결정 652).
        [Test]
        public void RecordQuestionTakesTheStyleSlot()
        {
            foreach (Company company in Companies.All)
            {
                InterviewSession run = Interview(company, Full());
                Assert.That(run.Items.Count, Is.EqualTo(HiringRules.InterviewQuestions(company.Grade)), company.Name);
                Assert.That(run.Items.Count(i => i.IsStyle), Is.EqualTo(1), company.Name);
                Assert.That(run.Items[0].IsStyle, Is.True, company.Name);
            }
        }

        // 결정 652 전에 저장한 면접(기록 + 지식 + 마지막 성향)도 남은 문항을 그대로 풀어요.
        [Test]
        public void OldInterviewWithTrailingStyleStillPlays()
        {
            Company company = Companies.Of("S");
            QuizSaveData save = Interview(company, Full()).ToSave();
            save.items.Add(Interview(company, null).ToSave().items.Last());
            InterviewSession old = InterviewSession.Restore(save);
            Assert.That(old.Items.Count, Is.EqualTo(HiringRules.InterviewQuestions("S") + 1));
            while (!old.Done)
            {
                QuizItem item = old.Current;
                old.Answer(item.IsStyle ? item.Styles.ToList().IndexOf(company.Style) : item.AnswerIndex);
                old.Next();
            }

            Assert.That(old.Tally.StyleMatch, Is.EqualTo(2));
            Assert.That(old.Tally.KnownRight, Is.EqualTo(HiringRules.InterviewQuestions("S") - 1));
        }

        // 면접이 지식 문항으로 끝나니 마지막 정답을 보다가 껐다 켜도 [다음]에서 결과로 가요 (결정 652, 게시판 9).
        [Test]
        public void ResumingOnTheLastRevealedAnswerStillShowsIt()
        {
            InterviewSession run = Interview(Companies.Of("C"), Full());
            while (run.Index < run.Items.Count)
            {
                run.Answer(0);
                if (run.Index < run.Items.Count)
                {
                    run.Next();
                }
            }

            InterviewSession revived = InterviewSession.Restore(run.ToSave());
            Assert.That(revived.Done && revived.Showing, Is.True);
            revived.Next();
            Assert.That(revived.Showing, Is.False);
        }

        // 문항·합격 굴림의 무작위는 그대로라, 지식 문항은 기록 질문이 없을 때와 같아요.
        [Test]
        public void RecordQuestionComesFirstAndKeepsTheRest()
        {
            foreach (Company company in Companies.All)
            {
                InterviewSession run = Interview(company, Full());
                QuizItem first = run.Items[0];
                Assert.That(first.QuestionId, Does.StartWith("record_"));
                Assert.That(first.Options.Count, Is.EqualTo(HiringRules.OptionCount(company.Grade)));
                Assert.That(first.Styles.Count(s => s == company.Style), Is.EqualTo(1), company.Name);
                Assert.That(run.Items.Skip(1).Select(i => i.QuestionId + string.Join("|", i.Options)),
                    Is.EqualTo(Interview(company, null).Items.Take(run.Items.Count - 1)
                        .Select(i => i.QuestionId + string.Join("|", i.Options))));
            }
        }

        // 성향 질문과 같은 점수예요: 맞으면 +3, 아니면 −2. 정답은 보여 주지 않아요 (결정 134).
        [Test]
        public void RecordQuestionScoresLikeAStyleQuestion()
        {
            Company company = Companies.Of("S");
            InterviewSession good = Interview(company, Full());
            good.Answer(good.Current.Styles.ToList().IndexOf(company.Style));
            InterviewSession bad = Interview(company, Full());
            bad.Answer(bad.Current.Styles.ToList().FindIndex(s => s != company.Style));
            Assert.That(HiringRules.FinalRate(50, good.Tally), Is.EqualTo(53));
            Assert.That(HiringRules.FinalRate(50, bad.Tally), Is.EqualTo(48));
            Assert.That(good.Revealed || bad.Revealed, Is.False);
        }
    }
}
