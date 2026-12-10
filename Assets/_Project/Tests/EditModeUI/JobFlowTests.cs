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

        // 직장이 시작된 판은 칸마다 승진 시험·연말 결산·정년을 확인해요 (직장 뼈대 구현 계획 Task 6, 구현계획_승진시험
        // Task 5). 시험 해에는 결산 앞에 시험이에요. 두 번째 누락부터 결산 뒤 이직 제안이 먼저라 [남기]를 골라요.
        [Test]
        public void WorkFlowOrder()
        {
            Assert.That(WorkFlow.BeforeSlot(null), Is.EqualTo(WorkStep.None));
            WorkPlay play = WorkPlay.Begin();
            for (var year = 0; year < 60 && !play.Work.IsRetired; year++)
            {
                PlayYearChecking(play, year);
                play.Work.Settle();
                if (play.Work.TransferOfferPending)
                {
                    Assert.That(WorkFlow.BeforeSlot(play.Work), Is.EqualTo(WorkStep.TransferOffer), "해 " + year);
                    play.Work.DeclineTransferOffer();
                }
            }

            Assert.That(play.Work.IsRetired, Is.True);
            Assert.That(WorkFlow.BeforeSlot(play.Work), Is.EqualTo(WorkStep.Retire));
        }

        // 회사원·첫 승진 4년 판: 1·2년째 끝은 결산만, 3년째 끝(특급 심사 해)은 시험이 먼저예요. 시험을 본 뒤에는
        // 곧바로 결산이라 그사이 칸이 시작되지 않아요(사건으로 장부가 바뀌지 않아요, Task 3 리뷰 Minor 1).
        [Test]
        public void WorkFlowExamFirst()
        {
            WorkPlay play = WorkPlay.Begin();
            for (var year = 0; year < 2; year++)
            {
                play.Year();
                Assert.That(WorkFlow.BeforeSlot(play.Work), Is.EqualTo(WorkStep.YearEnd), "해 " + year);
                play.Work.Settle();
            }

            play.Year();
            Assert.That(WorkFlow.BeforeSlot(play.Work), Is.EqualTo(WorkStep.Exam), "3년째 끝");
            play.Work.RecordExam(50, new FakeRandom(0.99));
            Assert.That(WorkFlow.BeforeSlot(play.Work), Is.EqualTo(WorkStep.YearEnd), "시험 뒤에는 결산");
        }

        // 개발자가 시니어가 된 결산 뒤에는 트랙을 골라야 다음 칸이 시작돼요 (P6).
        [Test]
        public void WorkFlowTrack()
        {
            WorkPlay play = WorkPlay.AtLevel(3, Career.Developer);
            Assert.That(WorkFlow.BeforeSlot(play.Work), Is.EqualTo(WorkStep.Track));
            play.Work.ChooseTrack(WorkTrack.Tech);
            Assert.That(WorkFlow.BeforeSlot(play.Work), Is.EqualTo(WorkStep.None));
        }

        // 시니어(3단계) 결산 뒤에는 트랙, 4단계 결산 뒤에는 서버 증설을 골라야 다음 칸이 시작돼요 (구현계획_개발자특화
        // Task 6, Q2 A). 트랙과 증설은 다른 결산에서 떠요.
        [Test]
        public void WorkFlowServers()
        {
            WorkPlay play = WorkPlay.AtLevel(3, Career.Developer);
            Assert.That(play.Work.ServerOfferPending, Is.False, "시니어는 증설 제안이 없어요");
            Assert.That(WorkFlow.BeforeSlot(play.Work), Is.EqualTo(WorkStep.Track));
            play.Work.ChooseTrack(WorkTrack.Tech);
            Assert.That(WorkFlow.BeforeSlot(play.Work), Is.EqualTo(WorkStep.None));
            PromoteToLevelFour(play);
            Assert.That(WorkFlow.BeforeSlot(play.Work), Is.EqualTo(WorkStep.Servers));
            play.Work.ChooseServers(true);
            Assert.That(WorkFlow.BeforeSlot(play.Work), Is.EqualTo(WorkStep.None));
        }

        // 정년 결산에서 4단계가 됐으면 증설 대신 정년이 먼저예요. 그해까지는 시험 0점으로 누락하다가 정년 해에 만점이에요.
        [Test]
        public void WorkFlowRetireBeforeServers()
        {
            WorkPlay play = WorkPlay.AtLevel(3, Career.Developer);
            play.Work.ChooseTrack(WorkTrack.Tech);
            for (var year = 0; year < 60 && !play.Work.IsRetired; year++)
            {
                play.Year();
                if (play.Work.ExamDue)
                {
                    play.Work.RecordExam(play.Work.Preview().Retired ? 100 : 0, new FakeRandom(0.99));
                }

                play.Work.Settle();
            }

            Assert.That(play.Work.IsRetired, Is.True);
            Assert.That(play.Work.ServerOfferPending, Is.True, "정년 결산에서 4단계가 됐어요");
            Assert.That(WorkFlow.BeforeSlot(play.Work), Is.EqualTo(WorkStep.Retire));
        }

        // 동기 단톡방은 누락한 해에만, 그리고 정년 해가 아닐 때만 떠요 (다음 심사가 없어서 독기를 말할 수 없어요).
        [Test]
        public void GroupChatOnlyWhenMissedAndNotRetired()
        {
            Assert.That(WorkFlow.OpensGroupChat(new YearEndReport { Promotion = PromotionOutcome.Missed }), Is.True);
            Assert.That(WorkFlow.OpensGroupChat(
                new YearEndReport { Promotion = PromotionOutcome.Missed, Retired = true }), Is.False);
            Assert.That(WorkFlow.OpensGroupChat(new YearEndReport { Promotion = PromotionOutcome.Promoted }), Is.False);
            Assert.That(WorkFlow.OpensGroupChat(
                new YearEndReport { Promotion = PromotionOutcome.Missed, Resigned = true }), Is.False, "결정 414");
        }

        // 결정 418: 사직서를 낸 채 심사 해를 마치면 시험 없이 결산이에요. 결산 전에 거두면 다시 시험이 먼저예요.
        [Test]
        public void WorkFlowResignSkipsExam()
        {
            WorkPlay play = WorkPlay.Begin(firstYears: 1);
            play.Work.RequestResign();
            play.Year();
            Assert.That(WorkFlow.BeforeSlot(play.Work), Is.EqualTo(WorkStep.YearEnd));
            play.Work.CancelResign();
            Assert.That(WorkFlow.BeforeSlot(play.Work), Is.EqualTo(WorkStep.Exam));
        }

        // 정년 결산에서 시니어가 됐으면 트랙 대신 정년이 먼저예요. 그해까지는 시험 0점으로 누락하다가 정년 해에 만점이에요.
        [Test]
        public void WorkFlowRetireBeforeTrack()
        {
            WorkPlay play = WorkPlay.AtLevel(2, Career.Developer);
            for (var year = 0; year < 60 && !play.Work.IsRetired; year++)
            {
                play.Year();
                if (play.Work.ExamDue)
                {
                    play.Work.RecordExam(play.Work.Preview().Retired ? 100 : 0, new FakeRandom(0.99));
                }

                play.Work.Settle();
            }

            Assert.That(play.Work.IsRetired, Is.True);
            Assert.That(play.Work.TrackPending, Is.True, "정년 결산에서 시니어가 됐어요");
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

        // 두 번째 누락 결산 뒤에는 이직 제안 카드가 먼저예요. [남기]를 고르면 칸이 시작돼요 (구현계획_이직휴직 Task 6).
        [Test]
        public void WorkFlowTransferOffer()
        {
            WorkPlay play = WorkPlay.Begin(firstYears: 1);
            MissYear(play);
            Assert.That(WorkFlow.BeforeSlot(play.Work), Is.EqualTo(WorkStep.None), "첫 누락");
            MissYear(play);
            Assert.That(WorkFlow.BeforeSlot(play.Work), Is.EqualTo(WorkStep.TransferOffer));
            play.Work.DeclineTransferOffer();
            Assert.That(WorkFlow.BeforeSlot(play.Work), Is.EqualTo(WorkStep.None));
        }

        // 누락이 이어지다 정년 결산을 맞으면 이직 제안 대신 정년이에요.
        [Test]
        public void WorkFlowRetireBeforeTransferOffer()
        {
            WorkPlay play = WorkPlay.Begin(firstYears: 1);
            for (var year = 0; year < 60 && !play.Work.IsRetired; year++)
            {
                MissYear(play);
                if (play.Work.TransferOfferPending)
                {
                    Assert.That(WorkFlow.BeforeSlot(play.Work), Is.EqualTo(WorkStep.TransferOffer), "해 " + year);
                    play.Work.DeclineTransferOffer();
                }
            }

            Assert.That(play.Work.IsRetired, Is.True);
            Assert.That(play.Work.MissStreak, Is.GreaterThanOrEqualTo(WorkRules.TransferMisses));
            Assert.That(WorkFlow.BeforeSlot(play.Work), Is.EqualTo(WorkStep.Retire));
        }

        // 사직 결산 뒤 취준 해(진로 고르기부터)를 지나 다시 합격하면, 재입사 뒤 직장 보기 거르기가 다시 붙어요 (C11).
        [Test]
        public void RejoinFlow()
        {
            JobPlay play = JobPlay.HighSchoolOnly("female");
            WorkSession work = HiredWork(play);
            work.RequestResign();
            PrepSlots(play);
            Assert.That(work.Settle().Resigned, Is.True);
            play.Job.Rejoin(work.TotalYears);
            Assert.That(JobFlow.BeforeSlot(play.Job), Is.EqualTo(JobStep.PickCareer));
            play.ReachSeason(Career.Office);
            Assert.That(play.ApplyAndDecide("E", true).Hired, Is.True);
            play.Job.ConfirmHire();
            WorkFlow.Rejoin(play.Job, work, WorkStart.From(play.Job.Hire));
            Assert.That(WorkFlow.BeforeSlot(work), Is.EqualTo(WorkStep.None));
            Assert.That(play.School.IsWorkPhase, Is.True);
            Assert.That(play.School.HasAnyAt(Place.Academy, "work"), Is.False, "회사원은 부업이 닫혀요");
            Assert.That(play.School.HasAnyAt(Place.HomeStudy, "work"), Is.True, "언어 공부는 열려요");
        }

        // 이직한 뒤에도 마무리 화면의 입사 줄과 제목은 첫 회사예요 (WU-03 최종 리뷰).
        [Test]
        public void HireSummaryKeepsFirstCompanyAfterTransfer()
        {
            JobPlay play = JobPlay.HighSchoolOnly("female");
            WorkSession work = HiredWork(play);
            string first = play.Presenter().HireSummary();
            PrepSlots(play);
            work.Settle();
            work.BeginTransfer();
            play.Job.OpenTransfer(work.TotalYears, work.CompanyGrade);
            Assert.That(play.ApplyAndDecide("D", true).Hired, Is.True);
            play.Job.ConfirmHire();
            work.ChangeCompany(WorkStart.From(play.Job.Hire));
            Assert.That(work.CompanyGrade, Is.EqualTo("D"));
            Assert.That(play.Presenter().HireSummary(), Is.EqualTo(first));
            Assert.That(play.Presenter().FinalTitle(), Is.EqualTo(("입사!", $"{Companies.Of("E").Name} 입사")));
        }

        // 사직 뒤 취준 해(입사 기록이 비어 있을 때)에도 첫 입사 줄을 보여 줘요.
        [Test]
        public void HireSummaryShownDuringPrepAfterResign()
        {
            JobPlay play = JobPlay.HighSchoolOnly("female");
            WorkSession work = HiredWork(play);
            string first = play.Presenter().HireSummary();
            work.RequestResign();
            PrepSlots(play);
            Assert.That(work.Settle().Resigned, Is.True);
            play.Job.Rejoin(work.TotalYears);
            Assert.That(play.Presenter().HireSummary(), Is.EqualTo(first));
            Assert.That(play.Presenter().FinalTitle(), Is.EqualTo(("입사!", $"{Companies.Of("E").Name} 입사")));
        }

        // 첫 지원 시즌에 E급에 합격해 직장을 시작해요.
        private static WorkSession HiredWork(JobPlay play)
        {
            play.ReachSeason(Career.Office);
            Assert.That(play.ApplyAndDecide("E", true).Hired, Is.True);
            play.Job.ConfirmHire();
            var work = new WorkSession(play.School, WorkStart.From(play.Job.Hire), new LoanLedger());
            WorkFlow.Start(play.Job, work);
            return work;
        }

        // 한 해 칸 4개를 쉬기로 지나요.
        private static void PrepSlots(JobPlay play)
        {
            for (var i = 0; i < GameCalendar.SlotsPerYear; i++)
            {
                play.Do(JobPrepRules.RestId);
            }
        }

        // 한 해를 지나 시험 해면 0점을 넣어 결산해요 (첫 승진 한 해라 사원은 해마다 심사 해예요).
        private static void MissYear(WorkPlay play)
        {
            play.Year();
            if (play.Work.ExamDue)
            {
                play.Work.RecordExam(0, new FakeRandom(0.99));
            }

            play.Work.Settle();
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

        // 휴직(입원) 칸이면 주말 출근이 막혀요 (구현계획_주말출근 Task 4).
        [Test]
        public void WeekendLeaveFlag()
        {
            Assert.That(WorkFlow.OnLeave(SlotKind.Hospital), Is.True, "입원");
            Assert.That(WorkFlow.OnLeave(SlotKind.Place), Is.False, "장소");
        }

        // 시험 만점으로 4단계가 될 때까지 해마다 결산해요. 3단계에서 머무는 해에는 증설 카드가 없어요.
        private static void PromoteToLevelFour(WorkPlay play)
        {
            for (var year = 0; year < 12 && play.Work.Level < 4; year++)
            {
                play.Year();
                if (play.Work.ExamDue)
                {
                    play.Work.RecordExam(100, new FakeRandom(0.99));
                }

                play.Work.Settle();
                Assert.That(WorkFlow.BeforeSlot(play.Work),
                    Is.EqualTo(play.Work.Level < 4 ? WorkStep.None : WorkStep.Servers), "해 " + year);
            }

            Assert.That(play.Work.Level, Is.EqualTo(4));
        }

        // 칸 4개 동안은 직장 화면이 없고, 네 번째(겨울) 칸이 끝나면 결산을 기다려요. 시험 해에는 그해 실적으로 시험을
        // 먼저 봐요.
        private static void PlayYearChecking(WorkPlay play, int year)
        {
            for (var slot = 0; slot < GameCalendar.SlotsPerYear; slot++)
            {
                Assert.That(WorkFlow.BeforeSlot(play.Work), Is.EqualTo(WorkStep.None), $"해 {year} 칸 {slot}");
                play.Slot(Place.Home);
            }

            if (play.Work.ExamDue)
            {
                Assert.That(WorkFlow.BeforeSlot(play.Work), Is.EqualTo(WorkStep.Exam), "시험 해 " + year);
                play.Work.RecordExam(play.Work.Performance, new FakeRandom(0.99));
            }

            Assert.That(WorkFlow.BeforeSlot(play.Work), Is.EqualTo(WorkStep.YearEnd), "해 " + year);
        }
    }
}
