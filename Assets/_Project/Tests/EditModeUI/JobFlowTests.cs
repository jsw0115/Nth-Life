using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NthLife.Life;
using NthLife.Tests;
using NUnit.Framework;
using TMPro;
using UnityEngine.UI;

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

        // 정년 결산에서 4단계가 됐어도 증설은 묻지 않고 정년이 먼저예요. 그해까지는 시험 0점으로 누락하다가 정년 해에 만점이에요.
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
            Assert.That(play.Work.Level, Is.EqualTo(4), "정년 결산에서 4단계가 됐어요");
            Assert.That(play.Work.ServerOfferPending, Is.False, "정년퇴직한 뒤에는 증설을 묻지 않아요 (8-4 WU-04)");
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
        internal static WorkSession HiredWork(JobPlay play)
        {
            play.ReachSeason(Career.Office);
            Assert.That(play.ApplyAndDecide("E", true).Hired, Is.True);
            play.Job.ConfirmHire();
            var work = new WorkSession(play.School, WorkStart.From(play.Job.Hire), new LoanLedger());
            WorkFlow.Start(play.Job, work);
            return work;
        }

        // 한 해 칸 4개를 쉬기로 지나요.
        internal static void PrepSlots(JobPlay play)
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

    /// <summary>
    /// [돈] 메뉴를 직장 마을에 이은 컨트롤러 흐름이에요 (구현계획_돈메뉴 Task 6, 결정 140·141·143·354·370·372).
    /// 돈 세션은 FakeRandom으로 정해서 폭락·복권 1등·소문 날짜가 늘 같게 나와요.
    /// </summary>
    public sealed class MoneyFlowTests
    {
        private const int Slot = 0;
        private const int MonthEnd = 30; // 3/31, 한 해 첫 월말

        private static float s_now = 1e6f; // 카드마다 앞으로만 가는 시계 (입력 잠금 0.4초를 풀어요)

        // 해 시작 뽑기 21개 (M19): 폭락, 업종 뉴스 5 + 기업 10(모두 0.5), 소문 기업·결과·날, 힌트 2. 뒤는 0이 나와요.
        private static double[] Draws(double crash, double rumorStock, double rumorDay)
        {
            var values = new List<double> { crash };
            values.AddRange(Enumerable.Repeat(0.5, 15));
            values.AddRange(new[] { rumorStock, 0.9, rumorDay, 0.0, 0.0 });
            return values.ToArray();
        }

        private static FinanceSession Finance(WorkPlay play, params double[] draws) =>
            new FinanceSession(play.School, new FakeRandom(draws));

        private static TownRig AtWorkWith(WorkPlay play, FinanceSession finance)
        {
            play.Work.Events.Clear();
            TownRig rig = TownRig.AtWork(play);
            rig.Call("AttachFinance", finance);
            return rig;
        }

        private static string CardTitle(TownRig rig)
        {
            var popup = rig.Get<WorkCardPopup>("_workCard");
            return popup.gameObject.activeSelf ? popup.GetComponentsInChildren<TMP_Text>()[0].text : null;
        }

        // 보이는 버튼 중 그 글자의 버튼을 눌러요. 입력 잠금(0.4초)은 시계를 앞으로 돌려 풀어요.
        private static void Click(TownRig rig, string label)
        {
            var popup = rig.Get<WorkCardPopup>("_workCard");
            popup.Clock = () => s_now += 10f;
            rig.Set("_locked", false);
            ClayButton button = popup.GetComponentsInChildren<ClayButton>()
                .First(b => b.GetComponentInChildren<TMP_Text>().text == label);
            button.GetComponentInChildren<Button>().onClick.Invoke();
        }

        [Test]
        public void MoneyButtonOnlyAtWork()
        {
            WorkPlay play = WorkPlay.Begin();
            using (TownRig rig = TownRig.AtWork(play))
            {
                Assert.That(rig.Grade.Hud.MoneyButtonOn, Is.False, "직장을 이어 받기 전");
                rig.Call("AttachFinance", Finance(play, Draws(0.5, 0.0, 0.5)));
                Assert.That(rig.Grade.Hud.MoneyButtonOn, Is.True, "직장을 시작한 뒤");
                rig.Call("ClearWork");
                Assert.That(rig.Grade.Hud.MoneyButtonOn, Is.False, "새 판");
                Assert.That(rig.Get<FinanceSession>("_finance"), Is.Null);
            }
        }

        [Test]
        public void MoneyMenuStopsTime()
        {
            WorkPlay play = WorkPlay.Begin();
            using (TownRig rig = AtWorkWith(play, Finance(play, Draws(0.5, 0.0, 0.5))))
            {
                Assert.That((bool)rig.Call("TimeRuns"), Is.True);
                rig.Call("OpenMoneyMenu", MoneyTab.Stock);
                Assert.That(rig.Get<MoneyMenuView>("_moneyMenu").gameObject.activeSelf, Is.True);
                Assert.That((bool)rig.Call("PopupOpen"), Is.True);
                Assert.That((bool)rig.Call("TimeRuns"), Is.False, "메뉴가 떠 있으면 날짜·돈이 안 흘러요");
                Assert.That(rig.Get<MoneyTab>("_moneyTab"), Is.EqualTo(MoneyTab.Stock));
                rig.Call("CloseMoneyMenu");
                Assert.That((bool)rig.Call("TimeRuns"), Is.True);
            }
        }

        // 돈 칩을 누르면 [돈] 메뉴가 열려요. 처음에는 [예금·적금] 탭이고, 화면이 바뀌면 닫혀요 (결정 370).
        [Test]
        public void MoneyChipOpensTheMenuAndShowOnlyClosesIt()
        {
            WorkPlay play = WorkPlay.Begin();
            using (TownRig rig = AtWorkWith(play, Finance(play, Draws(0.5, 0.0, 0.5))))
            {
                // EditMode에서는 Wire가 안 돌아서 GradeView의 MoneyPressed 알림을 직접 보내요 (HUD 칩 → 알림은 HudBar 테스트).
                FieldInfo pressed = typeof(GradeView).GetField(
                    "MoneyPressed", BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.That(pressed, Is.Not.Null, "GradeView.MoneyPressed not found");
                ((System.Action)pressed.GetValue(rig.Grade)).Invoke();
                Assert.That(rig.Get<MoneyMenuView>("_moneyMenu").gameObject.activeSelf, Is.True);
                Assert.That(rig.Get<MoneyTab>("_moneyTab"), Is.EqualTo(MoneyTab.Saving));
                rig.Call("ShowOnly", rig.Grade);
                Assert.That(rig.Get<MoneyMenuView>("_moneyMenu").gameObject.activeSelf, Is.False);
                Assert.That((bool)rig.Call("PopupOpen"), Is.False);
            }
        }

        // 한 월말에 폭락 소식과 복권 1등이 같이 쌓여요. 폭락 카드가 먼저, 닫으면 당첨 카드가 떠요 (순서를 못 박아 둬요).
        [Test]
        public void CrashCardComesBeforeLotteryWin()
        {
            WorkPlay play = WorkPlay.Begin();
            play.School.AddMoney(1_000_000);
            FinanceSession finance = Finance(play, Draws(0.1, 0.0, 0.5));
            using (TownRig rig = AtWorkWith(play, finance))
            {
                Assert.That(finance.BuyTicket(), Is.True);
                rig.Call("ShowLotteryResult", finance.PassDay(Slot, MonthEnd, false));
                rig.Call("ShowFinanceNews");
                Assert.That(CardTitle(rig), Is.EqualTo("폭락장!"));
                Assert.That((bool)rig.Call("PopupOpen"), Is.True);
                Click(rig, "버티기");
                Assert.That(CardTitle(rig), Is.EqualTo("복권 1등 당첨!"));
                Click(rig, "확인");
                Assert.That(CardTitle(rig), Is.Null);
                Assert.That((bool)rig.Call("PopupOpen"), Is.False);
            }
        }

        [Test]
        public void SellingOnCrashSellsEveryShare()
        {
            WorkPlay play = WorkPlay.Begin();
            play.School.AddMoney(1_000_000);
            FinanceSession finance = Finance(play, Draws(0.1, 0.0, 0.5));
            finance.BuyStock(0, 500_000);
            using (TownRig rig = AtWorkWith(play, finance))
            {
                long before = play.School.Money;
                finance.PassDay(Slot, MonthEnd, false);
                rig.Call("ShowFinanceNews");
                Click(rig, "팔기");
                Assert.That(finance.Market.Shares(0), Is.EqualTo(0));
                Assert.That(play.School.Money, Is.GreaterThan(before), "판 돈이 가진 돈으로 와요");
                Assert.That(CardTitle(rig), Is.Null);
            }
        }

        [Test]
        public void HoldingOnCrashKeepsShares()
        {
            WorkPlay play = WorkPlay.Begin();
            play.School.AddMoney(1_000_000);
            FinanceSession finance = Finance(play, Draws(0.1, 0.0, 0.5));
            finance.BuyStock(0, 500_000);
            using (TownRig rig = AtWorkWith(play, finance))
            {
                finance.PassDay(Slot, MonthEnd, false);
                rig.Call("ShowFinanceNews");
                Click(rig, "버티기");
                Assert.That(finance.Market.Shares(0), Is.GreaterThan(0));
                Assert.That(CardTitle(rig), Is.Null);
            }
        }

        [Test]
        public void SavingMaturedCardShowsThePayout()
        {
            WorkPlay play = WorkPlay.Begin();
            play.School.AddMoney(100_000_000);
            FinanceSession finance = Finance(play, Draws(0.5, 0.0, 0.5));
            Assert.That(finance.JoinSaving(100_000), Is.True);
            for (int month = 0; month < FinanceRules.SavingMonths; month++)
            {
                finance.PassDay(Slot, 24, true);
            }

            using (TownRig rig = AtWorkWith(play, finance))
            {
                rig.Call("ShowFinanceNews");
                Assert.That(CardTitle(rig), Is.EqualTo("적금 만기!"));
                Click(rig, "확인");
                Assert.That(CardTitle(rig), Is.Null);
            }
        }

        [Test]
        public void NewsWaitsWhileAnotherPopupIsOpen()
        {
            WorkPlay play = WorkPlay.Begin();
            play.School.AddMoney(1_000_000);
            FinanceSession finance = Finance(play, Draws(0.1, 0.0, 0.5));
            using (TownRig rig = AtWorkWith(play, finance))
            {
                rig.Call("OpenMoneyMenu", MoneyTab.Saving);
                finance.PassDay(Slot, MonthEnd, false);
                rig.Call("ShowFinanceNews");
                Assert.That(CardTitle(rig), Is.Null, "메뉴가 떠 있으면 소식은 기다려요");
                rig.Call("CloseMoneyMenu");
                rig.Call("ShowFinanceNews");
                Assert.That(CardTitle(rig), Is.EqualTo("폭락장!"));
            }
        }

        // 칸의 마지막 날 월말에 당첨되면 곧 결산·결과 화면이 마을을 덮어서 카드가 사라져요. 그래서 소식을 꺼내지 않고 있다가
        // 다음 칸이 시작되어 마을이 다시 보일 때 띄워요.
        [Test]
        public void NewsOnTheLastDayWaitsForTheNextSlot()
        {
            WorkPlay play = WorkPlay.Begin();
            play.School.AddMoney(1_000_000);
            FinanceSession finance = Finance(play, Draws(0.5, 0.0, 0.5));
            using (TownRig rig = AtWorkWith(play, finance))
            {
                TownLoop loop = rig.Loop;
                rig.PassDaysUntil(() => loop.DayIndex == loop.DaysInSlot - 1);
                Assert.That(finance.BuyTicket(), Is.True);
                rig.PassDay();
                Assert.That(loop.Slot, Is.Null, "칸이 끝났어요");
                Assert.That(CardTitle(rig), Is.Null, "마지막 날 소식은 기다려요");
                rig.Refill();
                rig.WaitForNextSlot();
                Assert.That(CardTitle(rig), Is.EqualTo("복권 1등 당첨!"), "다음 칸이 시작되자 떠요");
            }
        }

        [Test]
        public void RumorCardGoesToTheStockTab()
        {
            WorkPlay play = WorkPlay.Begin();
            FinanceSession finance = Finance(play, Draws(0.5, 0.35, 0.5));
            using (TownRig rig = AtWorkWith(play, finance))
            {
                Assert.That(finance.Market.RumorStock, Is.EqualTo(3));
                rig.Call("OpenWorkEvent", new WorkEvent(WorkEventKind.StockRumor));
                Assert.That(CardTitle(rig), Is.EqualTo("급등 소문!"));
                Click(rig, "사러 가기");
                Assert.That(CardTitle(rig), Is.Null);
                Assert.That(rig.Get<MoneyMenuView>("_moneyMenu").gameObject.activeSelf, Is.True);
                Assert.That(rig.Get<MoneyTab>("_moneyTab"), Is.EqualTo(MoneyTab.Stock));
                Assert.That(rig.Get<MoneyPresenter>("_moneyPresenter").SelectedStock, Is.EqualTo(3));
            }
        }

        [Test]
        public void SkippingTheRumorOnlyClosesTheCard()
        {
            WorkPlay play = WorkPlay.Begin();
            FinanceSession finance = Finance(play, Draws(0.5, 0.35, 0.5));
            using (TownRig rig = AtWorkWith(play, finance))
            {
                rig.Call("OpenWorkEvent", new WorkEvent(WorkEventKind.StockRumor));
                Click(rig, "넘기기");
                Assert.That(CardTitle(rig), Is.Null);
                Assert.That(rig.Get<MoneyMenuView>("_moneyMenu").gameObject.activeSelf, Is.False);
            }
        }

        // 꽝·3·4등은 카드 없이 돈 칩에 글자만 떠요. 산 장이 없으면 아무것도 안 떠요 (M16).
        [Test]
        public void LowRanksFloatOnTheMoneyChip()
        {
            WorkPlay play = WorkPlay.Begin();
            using (TownRig rig = AtWorkWith(play, Finance(play, Draws(0.5, 0.0, 0.5))))
            {
                rig.Call("ShowLotteryResult", (object)null);
                Assert.That(rig.Grade.Hud.MoneyFloatShown, Is.False);
                rig.Call("ShowLotteryResult", new LotteryResult(1, 4, 10_000, new[] { 0, 0, 0, 0, 1 }));
                Assert.That(rig.Grade.Hud.MoneyFloatText, Is.EqualTo("복권 4등 +₩10,000"));
                rig.Call("ShowLotteryResult", new LotteryResult(2, 0, 0, new[] { 2, 0, 0, 0, 0 }));
                Assert.That(rig.Grade.Hud.MoneyFloatText, Is.EqualTo("복권 꽝"));
                Assert.That((bool)rig.Call("PopupOpen"), Is.False);
            }
        }

        [Test]
        public void DepositAndSavingButtonsMoveMoney()
        {
            WorkPlay play = WorkPlay.Begin();
            play.School.AddMoney(10_000_000);
            FinanceSession finance = Finance(play, Draws(0.5, 0.0, 0.5));
            using (TownRig rig = AtWorkWith(play, finance))
            {
                rig.Call("OpenMoneyMenu", MoneyTab.Saving);
                long start = play.School.Money;
                rig.Call("OnMoneyPut", 1_000_000L);
                Assert.That(finance.Deposit.Balance, Is.EqualTo(1_000_000L));
                rig.Call("OnMoneyTake", 400_000L);
                Assert.That(finance.Deposit.Balance, Is.EqualTo(600_000L));
                rig.Call("OnMoneyJoin", 100_000);
                Assert.That(finance.Saving.Joined, Is.True);
                rig.Call("OnMoneyCancel");
                Assert.That(finance.Saving.Joined, Is.False);
                Assert.That(play.School.Money, Is.EqualTo(start - 600_000L));
            }
        }

        [Test]
        public void StockAndTicketButtonsMoveMoney()
        {
            WorkPlay play = WorkPlay.Begin();
            play.School.AddMoney(10_000_000);
            FinanceSession finance = Finance(play, Draws(0.5, 0.0, 0.5));
            using (TownRig rig = AtWorkWith(play, finance))
            {
                rig.Call("OpenMoneyMenu", MoneyTab.Stock);
                rig.Get<MoneyPresenter>("_moneyPresenter").SelectedStock = 2;
                rig.Call("OnMoneyBuy", 100_000L);
                Assert.That(finance.Market.Shares(2), Is.EqualTo(10));
                rig.Call("OnMoneySell", false);
                Assert.That(finance.Market.Shares(2), Is.EqualTo(5));
                rig.Call("OnMoneySell", true);
                Assert.That(finance.Market.Shares(2), Is.EqualTo(0));
                rig.Call("OnMoneyNewspaper", true);
                Assert.That(finance.Newspaper, Is.True);
                rig.Call("OnMoneyTicket");
                Assert.That(finance.Lottery.BoughtThisMonth, Is.EqualTo(1));
            }
        }

        // 사직 결산이면 돈 칩이 꺼지고 소문이 없어요. 재입사하면 칩이 켜지고 새 해 소문이 한 번만 잡혀요 (결정 143·370).
        [Test]
        public void ResignedYearTurnsTheChipOffAndRejoinTurnsItOn()
        {
            JobPlay jobs = JobPlay.HighSchoolOnly("female");
            WorkSession work = JobFlowTests.HiredWork(jobs);
            work.Events.Clear();
            work.RequestResign();
            JobFlowTests.PrepSlots(jobs);
            double[] draws = Draws(0.5, 0.0, 0.5).Concat(Draws(0.5, 0.35, 0.25)).ToArray();
            var finance = new FinanceSession(jobs.School, new FakeRandom(draws));
            using (TownRig rig = TownRig.AtYearEnd(jobs, work, finance))
            {
                Assert.That(rig.Grade.Hud.MoneyButtonOn, Is.True, "사직서를 낸 해는 아직 직장이에요");

                // OnYearEndConfirmed는 결산 뒤 취준 칸까지 시작해서, 결산 앞뒤 단계만 차례로 불러요.
                var (company, performance) = ((string, int))rig.Call("BeforeWorkSettle");
                YearEndReport report = work.Settle();
                rig.Call("AfterWorkSettle", company, performance, report);
                rig.Call("RejoinJobSearchIfResigned", report);

                Assert.That(work.Resigned, Is.True);
                Assert.That(rig.Grade.Hud.MoneyButtonOn, Is.False, "사직 결산 뒤 돈 칩이 꺼져요");
                Assert.That(Drained(work.Events, 364).Count(k => k == WorkEventKind.StockRumor), Is.EqualTo(0));

                jobs.ReachSeason(Career.Office);
                Assert.That(jobs.ApplyAndDecide("E", true).Hired, Is.True);
                rig.Call("OnRejoinHired");

                Assert.That(work.Resigned, Is.False);
                Assert.That(rig.Grade.Hud.MoneyButtonOn, Is.True, "재입사하면 돈 칩이 켜져요");
                Assert.That(Drained(work.Events, 364).Count(k => k == WorkEventKind.StockRumor), Is.EqualTo(1));
            }
        }

        // 기업 버튼은 컨트롤러의 Guarded 안에서 고른 기업을 바꿔요. 잠겨 있으면(빨리 두 번 누름) 고른 기업도 안 바뀌어요.
        [Test]
        public void StockButtonSelectsThroughTheGuard()
        {
            WorkPlay play = WorkPlay.Begin();
            using (TownRig rig = AtWorkWith(play, Finance(play, Draws(0.5, 0.0, 0.5))))
            {
                rig.Call("OpenMoneyMenu", MoneyTab.Stock);
                var presenter = rig.Get<MoneyPresenter>("_moneyPresenter");

                rig.Set("_locked", true);
                ClickMenu(rig, "구름다리소프트");
                Assert.That(presenter.SelectedStock, Is.EqualTo(0), "잠겨 있으면 안 바뀌어요");

                rig.Set("_locked", false);
                ClickMenu(rig, "구름다리소프트");
                Assert.That(presenter.SelectedStock, Is.EqualTo(1));
                Assert.That(rig.Get<MoneyMenuView>("_moneyMenu").GetComponentsInChildren<TMP_Text>()
                    .Any(t => t.text.StartsWith("구름다리소프트 ") && t.text.Contains("주 · 평가")), Is.True,
                    "메뉴가 새로 그려져 고른 기업 줄이 바뀌어요");
            }
        }

        // 돈 메뉴에서 그 글자로 시작하는 버튼을 눌러요.
        private static void ClickMenu(TownRig rig, string labelStart)
        {
            ClayButton button = rig.Get<MoneyMenuView>("_moneyMenu").GetComponentsInChildren<ClayButton>()
                .First(b => b.GetComponentInChildren<TMP_Text>().text.StartsWith(labelStart));
            button.GetComponentInChildren<Button>().onClick.Invoke();
        }

        // 칸의 마지막 날 월말에 꽝이면 곧 결산·결과 화면이 돈 칩 글자를 지워요. 그래서 마을이 다시 보일 때 띄워요 (M16).
        [Test]
        public void LotteryFloatOnTheLastDayWaitsForTheNextSlot()
        {
            WorkPlay play = WorkPlay.Begin();
            play.School.AddMoney(1_000_000);
            double[] wobbles = Enumerable.Repeat(0.5, 4 * FinanceRules.StockCount).ToArray();
            FinanceSession finance = Finance(play, Draws(0.5, 0.0, 0.5).Concat(wobbles).Append(0.99).ToArray());
            using (TownRig rig = AtWorkWith(play, finance))
            {
                TownLoop loop = rig.Loop;
                rig.PassDaysUntil(() => loop.DayIndex == loop.DaysInSlot - 1);
                Assert.That(finance.BuyTicket(), Is.True);
                rig.PassDay();
                Assert.That(loop.Slot, Is.Null, "칸이 끝났어요");
                Assert.That(rig.Grade.Hud.MoneyFloatText, Is.Not.EqualTo("복권 꽝"), "마을이 안 보이면 기다려요");
                rig.Refill();
                rig.WaitForNextSlot();
                Assert.That(rig.Grade.Hud.MoneyFloatText, Is.EqualTo("복권 꽝"), "다음 칸이 시작되자 떠요");
            }
        }

        // 연말 결산을 확인하면 못 뜬 소문은 다음 해로 가지 않고, 새 해 소문이 그 해의 날에 한 번 잡혀요 (결정 143).
        [Test]
        public void YearEndDropsOldRumorAndSchedulesTheNewOne()
        {
            WorkPlay play = WorkPlay.Begin();
            play.Work.Events.Clear();
            play.Year();
            double[] draws = Draws(0.5, 0.0, 0.5).Concat(Draws(0.5, 0.35, 0.25)).ToArray();
            FinanceSession finance = Finance(play, draws);
            Assert.That(finance.Market.RumorDay, Is.EqualTo(182));
            using (TownRig rig = TownRig.AtYearEnd(play, finance))
            {
                rig.Call("OnYearEndConfirmed");
                Assert.That(finance.Market.RumorStock, Is.EqualTo(3));
                Assert.That(finance.Market.RumorDay, Is.EqualTo(91));
                Assert.That(Drained(play.Work.Events, 90).Count(k => k == WorkEventKind.StockRumor), Is.EqualTo(0));
                Assert.That(Drained(play.Work.Events, 91).Count(k => k == WorkEventKind.StockRumor), Is.EqualTo(1));
                Assert.That(Drained(play.Work.Events, 364).Count(k => k == WorkEventKind.StockRumor), Is.EqualTo(0),
                    "옛 소문(182일)이 남아 있지 않아요");
            }
        }

        // 그 날까지 지나고 떠 있거나 줄 선 사건을 모두 꺼내 종류를 돌려줘요.
        private static List<WorkEventKind> Drained(WorkEvents events, int day)
        {
            events.PassDay(day, true);
            var kinds = new List<WorkEventKind>();
            while (events.Active != null)
            {
                kinds.Add(events.Claim().Kind);
            }

            return kinds;
        }

        // 폭락 해는 소문이 없어서(RumorDay -1) 결산 뒤에도 소문을 잡지 않아요.
        [Test]
        public void CrashYearSchedulesNoRumor()
        {
            WorkPlay play = WorkPlay.Begin();
            play.Work.Events.Clear();
            play.Year();
            FinanceSession finance = Finance(play, Draws(0.5, 0.0, 0.5).Concat(Draws(0.1, 0.0, 0.5)).ToArray());
            using (TownRig rig = TownRig.AtYearEnd(play, finance))
            {
                rig.Call("OnYearEndConfirmed");
                Assert.That(finance.Market.CrashYear, Is.True);
                Assert.That(Drained(play.Work.Events, 364).Count(k => k == WorkEventKind.StockRumor), Is.EqualTo(0));
            }
        }
    }
}
