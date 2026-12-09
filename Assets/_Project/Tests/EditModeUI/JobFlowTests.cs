using NthLife.Life;
using NthLife.Tests;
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
            for (var i = 0; i < GameCalendar.SlotsPerYear; i++)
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

        // 직장이 시작된 판은 칸마다 연말 결산과 정년만 확인해요 (직장 뼈대 구현 계획 Task 6).
        [Test]
        public void WorkFlowOrder()
        {
            Assert.That(WorkFlow.BeforeSlot(null), Is.EqualTo(WorkStep.None));
            WorkPlay play = WorkPlay.Begin();
            for (var year = 0; year < 60 && !play.Work.IsRetired; year++)
            {
                PlayYearChecking(play, year);
                if (play.Work.ExamDue)
                {
                    // 시험 단계는 Task 5에서 WorkFlow에 붙어요. 그전까지 테스트가 그해 실적으로 시험을 봐요.
                    play.Work.RecordExam(play.Work.Performance, new FakeRandom(0.99));
                }

                play.Work.Settle();
            }

            Assert.That(play.Work.IsRetired, Is.True);
            Assert.That(WorkFlow.BeforeSlot(play.Work), Is.EqualTo(WorkStep.Retire));
        }

        // 취업 세션을 먼저 떼어 내야 직장 보기 거르기가 지워지지 않아요 (취업 Detach가 거르기를 null로 비움).
        [Test]
        public void StartingWorkKeepsTheWorkFilter()
        {
            JobPlay play = JobPlay.HighSchoolOnly("female");
            play.ReachSeason(Career.Office);
            Assert.That(play.ApplyAndDecide("E", true).Hired, Is.True);
            play.Job.ConfirmHire();
            var work = new WorkSession(play.School, WorkStart.From(play.Job.Hire), new LoanLedger());
            WorkFlow.Start(play.Job, work);
            Assert.That(play.School.IsWorkPhase, Is.True);
            Assert.That(play.School.HasAnyAt(Place.Academy, "work"), Is.False, "회사원은 부업이 닫혀요");
            Assert.That(play.School.HasAnyAt(Place.HomeStudy, "work"), Is.True, "언어 공부는 열려요");
        }

        // 직장 사건은 여행(놀러가기)·입원 칸을 빼고 떠요 (구현계획_직장말풍선 E1, 결정 350).
        [Test]
        public void WorkEventEligibility()
        {
            Assert.That(WorkFlow.EventsOpen(SlotKind.Hospital, Place.Home), Is.False, "입원");
            Assert.That(WorkFlow.EventsOpen(SlotKind.Place, Place.Outing), Is.False, "여행");
            Assert.That(WorkFlow.EventsOpen(SlotKind.Place, Place.Home), Is.True, "집");
            Assert.That(WorkFlow.EventsOpen(SlotKind.Place, Place.Work), Is.True, "회사");
        }

        // 칸 4개 동안은 직장 화면이 없고, 네 번째(겨울) 칸이 끝나면 결산을 기다려요.
        private static void PlayYearChecking(WorkPlay play, int year)
        {
            for (var slot = 0; slot < GameCalendar.SlotsPerYear; slot++)
            {
                Assert.That(WorkFlow.BeforeSlot(play.Work), Is.EqualTo(WorkStep.None), $"해 {year} 칸 {slot}");
                play.Slot(Place.Home);
            }

            Assert.That(WorkFlow.BeforeSlot(play.Work), Is.EqualTo(WorkStep.YearEnd), "해 " + year);
        }
    }
}
