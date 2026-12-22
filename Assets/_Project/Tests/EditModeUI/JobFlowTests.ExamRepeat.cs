using System.Linq;
using System.Text.RegularExpressions;
using NthLife.Core;
using NthLife.DataModels;
using NthLife.Life;
using NthLife.Tests;
using NUnit.Framework;

namespace NthLife.UI.Tests
{
    // 승진 시험이 낸 문항을 기억해 다음 시험에서 빼요 (게시판 51).
    public sealed partial class JobFlowTests
    {
        [Test]
        public void ExamQuestionsAreRememberedAcrossRestart()
        {
            JobPlay jobs = JobPlay.HighSchoolOnly("female");
            using (TownRig saved = TownRig.WithPlay(jobs, ExamYearWork(jobs)))
            {
                saved.Call("NextSlot"); // 승진 시험 안내 카드
                saved.Call("StartExam");
                string[] asked = ExamIds(saved);
                Assert.That(saved.Get<JobSearchSession>("_job").RecentQuestions, Is.EqualTo(asked));
                using (TownRig resumed = TownRig.Resumed(saved.Files))
                {
                    Assert.That(resumed.Get<JobSearchSession>("_job").RecentQuestions, Is.EqualTo(asked));
                    resumed.Call("StartExam"); // 다음 심사 해에 다시 보는 것과 같은 뽑기예요
                    Assert.That(ExamIds(resumed).Intersect(asked), Is.Empty);
                }
            }
        }

        private static string[] ExamIds(TownRig rig) =>
            rig.Get<InterviewSession>("_examRun").Items.Select(i => i.QuestionId).ToArray();

        [Test]
        public void SaveWithoutRecentQuestionsStillLoads()
        {
            JobPlay play = JobPlay.HighSchoolOnly("female");
            var data = new SaveData();
            data.life.job = play.Job.ToSave();
            var serializer = new UnitySaveSerializer();
            string json = serializer.ToJson(data);
            string old = Regex.Replace(json, ",\"recent_questions\":\\[[^\\]]*\\]", string.Empty);
            Assert.That(json, Does.Contain("recent_questions"));
            Assert.That(old, Does.Not.Contain("recent_questions"));
            JobSaveData loaded = serializer.FromJson(old).life.job;
            var revived = new JobSearchSession(
                play.School, play.Admission, play.Univ, TestData.Bank(), new FakeRandom());
            revived.Restore(loaded);
            Assert.That(revived.Phase, Is.EqualTo(play.Job.Phase));
            Assert.That(revived.RecentQuestions, Is.Empty);
        }

        [Test]
        public void ExamIntroTellsTheScoreRule()
        {
            WorkCardData card = WorkPlay.AtLevelTwo().Presenter().ExamIntro(() => { });
            Assert.That(card.Message, Does.Contain("실적 40 + 평판 20 + 호감 20 + 시험 20, 70점이면 승진"));
            Assert.That(WorkRules.PromotionScore(100, 0, 0, 0), Is.EqualTo(40), "글자는 점수 식과 같아야 해요");
            Assert.That(WorkRules.PromotionScore(0, 100, 0, 0), Is.EqualTo(20));
            Assert.That(WorkRules.PromotionScore(0, 0, 100, 0), Is.EqualTo(20));
            Assert.That(WorkRules.PromotionScore(0, 0, 0, 100), Is.EqualTo(20));
        }
    }
}
