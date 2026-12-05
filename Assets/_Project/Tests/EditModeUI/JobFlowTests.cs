using NthLife.Life;
using NUnit.Framework;

namespace NthLife.UI.Tests
{
    /// <summary>
    /// 칸을 시작하기 전에 취업 쪽에서 먼저 띄울 화면이에요 (취업 구현 계획 Task 9). 취준 해가 끝날 때마다
    /// 졸업·진로 성향 화면(ShowSchoolLifeEnd)으로 가지 않아야 해요.
    /// </summary>
    public sealed class JobFlowTests
    {
        [Test]
        public void NoJobMeansSchoolFlow()
        {
            Assert.That(JobFlow.BeforeSlot(null), Is.EqualTo(JobStep.None));
        }

        [Test]
        public void YearStartPicksCareer()
        {
            JobPlay play = JobPlay.Graduated("female");
            Assert.That(play.School.IsSchoolLifeComplete, Is.True);
            Assert.That(JobFlow.BeforeSlot(play.Job), Is.EqualTo(JobStep.PickCareer));
        }

        [Test]
        public void PrepYearRunsSlotsThenOpensSeason()
        {
            JobPlay play = JobPlay.HighSchoolOnly("female");
            play.Job.ChooseCareer(Career.Office);
            for (var i = 0; i < 3; i++)
            {
                Assert.That(JobFlow.BeforeSlot(play.Job), Is.EqualTo(JobStep.None), "칸 " + i);
                play.Do(JobPrepRules.RestId);
            }

            Assert.That(play.School.IsSchoolLifeComplete, Is.True);
            Assert.That(JobFlow.BeforeSlot(play.Job), Is.EqualTo(JobStep.OpenSeason));
            play.Job.OpenSeason();
            Assert.That(JobFlow.BeforeSlot(play.Job), Is.EqualTo(JobStep.CompanyPick));
            play.Job.EndSeason();
            Assert.That(JobFlow.BeforeSlot(play.Job), Is.EqualTo(JobStep.PickCareer), "다음 해는 다시 SCR-35");
        }

        [Test]
        public void HiredGoesToJoin()
        {
            JobPlay play = JobPlay.HighSchoolOnly("male");
            play.ReachSeason(Career.Office);
            Assert.That(play.ApplyAndDecide("E", true).Hired, Is.True);
            Assert.That(JobFlow.BeforeSlot(play.Job), Is.EqualTo(JobStep.Join));
            play.Job.StartMilitary().RunToEnd();
            play.Job.ConfirmHire();
            Assert.That(JobFlow.BeforeSlot(play.Job), Is.EqualTo(JobStep.Join));
        }
    }
}
