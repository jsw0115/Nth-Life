using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NthLife.Characters;
using NthLife.Core;
using NthLife.DataModels;
using NthLife.Gauges;
using NthLife.Life;
using NthLife.Save;
using NthLife.Tests;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NthLife.UI.Tests
{
    /// <summary>
    /// 칸을 시작하기 전에 취업 쪽에서 먼저 띄울 화면이에요 (취업 구현 계획 Task 9). 취준 해가 끝날 때마다
    /// 졸업·진로 성향 화면(ShowSchoolLifeEnd)으로 가지 않아야 해요.
    /// </summary>
    public sealed partial class JobFlowTests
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
            Assert.That(WorkFlow.BeforeSlot(play.Work), Is.EqualTo(WorkStep.OldAge));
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
                play.Work.ClearInbox(); // 업무함 정리가 먼저예요 (결정 580)
                Assert.That(WorkFlow.BeforeSlot(play.Work), Is.EqualTo(WorkStep.YearEnd), "해 " + year);
                play.Work.Settle();
            }

            play.Year();
            Assert.That(WorkFlow.BeforeSlot(play.Work), Is.EqualTo(WorkStep.Inbox), "시험보다 업무함이 먼저");
            play.Work.ClearInbox();
            Assert.That(WorkFlow.BeforeSlot(play.Work), Is.EqualTo(WorkStep.Exam), "3년째 끝");
            play.Work.RecordExam(50);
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
                    play.Work.RecordExam(play.Work.Preview().Retired ? 100 : 0);
                }

                play.Work.Settle();
            }

            Assert.That(play.Work.IsRetired, Is.True);
            Assert.That(play.Work.Level, Is.EqualTo(4), "정년 결산에서 4단계가 됐어요");
            Assert.That(play.Work.ServerOfferPending, Is.False, "정년퇴직한 뒤에는 증설을 묻지 않아요 (8-4 WU-04)");
            Assert.That(WorkFlow.BeforeSlot(play.Work), Is.EqualTo(WorkStep.OldAge));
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
            play.Work.ClearInbox();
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
                    play.Work.RecordExam(play.Work.Preview().Retired ? 100 : 0);
                }

                play.Work.Settle();
            }

            Assert.That(play.Work.IsRetired, Is.True);
            Assert.That(play.Work.TrackPending, Is.True, "정년 결산에서 시니어가 됐어요");
            Assert.That(WorkFlow.BeforeSlot(play.Work), Is.EqualTo(WorkStep.OldAge));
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
            Assert.That(WorkFlow.BeforeSlot(play.Work), Is.EqualTo(WorkStep.OldAge));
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
                play.Work.RecordExam(0);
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
                    play.Work.RecordExam(100);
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

            Assert.That(WorkFlow.BeforeSlot(play.Work), Is.EqualTo(WorkStep.Inbox), "업무함 먼저, 해 " + year);
            play.Work.ClearInbox();
            if (play.Work.ExamDue)
            {
                Assert.That(WorkFlow.BeforeSlot(play.Work), Is.EqualTo(WorkStep.Exam), "시험 해 " + year);
                play.Work.RecordExam(play.Work.Performance);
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

        // 메뉴를 보는 동안에도 날이 흐르고 월급날에 다시 그려요. 적금 확인 카드에서만 멈춰요 (E-10, 결정 370을 바꿔요).
        [Test]
        public void MoneyMenuKeepsTimeRunning()
        {
            WorkPlay play = WorkPlay.Begin();
            using (TownRig rig = AtWorkWith(play, Finance(play, Draws(0.5, 0.0, 0.5))))
            {
                rig.Call("OpenMoneyMenu", MoneyTab.Saving);
                Assert.That((bool)rig.Call("TimeRuns"), Is.True);
                var menu = rig.Get<MoneyMenuView>("_moneyMenu");
                string before = MenuText(menu);
                long money = play.School.Money;
                rig.PassDaysUntil(() => play.School.Money != money);
                Assert.That(menu.gameObject.activeSelf, Is.True);
                Assert.That(MenuText(menu), Is.Not.EqualTo(before), "월급날에 다시 그려요");
                rig.Call("OnMoneyJoin", 100_000);
                Assert.That((bool)rig.Call("TimeRuns"), Is.False);
            }
        }

        // 주식 탭을 연 채 월말이 지나면 새 가격을 보여 줘요 (E-10).
        [Test]
        public void OpenStockTabShowsTheNewPriceAfterMonthEnd()
        {
            WorkPlay play = WorkPlay.Begin();
            FinanceSession finance = Finance(play, Draws(0.5, 0.0, 0.5));
            using (TownRig rig = AtWorkWith(play, finance))
            {
                rig.Call("OpenMoneyMenu", MoneyTab.Stock);
                long price = finance.Market.Price(0);
                rig.PassDaysUntil(() => finance.Market.Price(0) != price);
                Assert.That(MenuText(rig.Get<MoneyMenuView>("_moneyMenu")),
                    Does.Contain($"{UiText.Number(finance.Market.Price(0))}원"));
            }
        }

        private static string MenuText(MoneyMenuView menu) =>
            string.Join("|", menu.GetComponentsInChildren<TMP_Text>().Select(text => text.text));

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
            finance.BuyStock(0, 500_000); // 폭락 카드는 주식이 있을 때만 떠요 (게시판 80)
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

        // 주식이 없으면 폭락 카드 대신 글자 한 줄이고, 뒤에 쌓인 소식이 바로 이어서 떠요 (게시판 80).
        [Test]
        public void CrashWithoutStocksIsOneLine()
        {
            WorkPlay play = WorkPlay.Begin();
            play.School.AddMoney(1_000_000);
            FinanceSession finance = Finance(play, Draws(0.1, 0.0, 0.5));
            using (TownRig rig = AtWorkWith(play, finance))
            {
                Assert.That(finance.BuyTicket(), Is.True);
                rig.Call("ShowLotteryResult", finance.PassDay(Slot, MonthEnd, false));
                rig.Call("ShowFinanceNews");
                Assert.That(CardTitle(rig), Is.EqualTo("복권 1등 당첨!"));
            }
        }

        // 주식 없는 폭락 한 줄은 돈 칩 글자라, 같은 순간의 업적·출석 글자(머리 위)가 덮지 않아요 (게시판 80).
        [Test]
        public void CrashLineSurvivesAchievementNews()
        {
            WorkPlay play = WorkPlay.Begin();
            FinanceSession finance = Finance(play, Draws(0.1, 0.0, 0.5));
            using (TownRig rig = AtWorkWith(play, finance))
            {
                finance.PassDay(Slot, MonthEnd, false);
                rig.Grade.Hud.ClearFloat();
                rig.Call("ShowFinanceNews");
                rig.Get<List<string>>("_achievementNews").Add("새 업적");
                rig.Call("ShowAchievementNews");
                Assert.That(rig.Grade.Hud.MoneyFloatText, Does.Contain("폭락장"));
                Assert.That(rig.Map.FloatText, Does.Contain("새 업적"));
            }
        }

        // 돈 칩에 다른 글자(월급 등)가 떠 있으면 기다렸다가 뒤에 떠요. 둘 다 버리지 않아요 (게시판 80).
        [Test]
        public void CrashLineWaitsForTheMoneyChip()
        {
            WorkPlay play = WorkPlay.Begin();
            FinanceSession finance = Finance(play, Draws(0.1, 0.0, 0.5));
            using (TownRig rig = AtWorkWith(play, finance))
            {
                finance.PassDay(Slot, MonthEnd, false);
                rig.Grade.Hud.FloatMoney("월급");
                rig.Call("ShowFinanceNews");
                Assert.That(rig.Grade.Hud.MoneyFloatText, Is.EqualTo("월급"));
                rig.Grade.Hud.ClearFloat();
                rig.Call("ShowFamilyFloats");
                Assert.That(rig.Grade.Hud.MoneyFloatText, Does.Contain("폭락장"));
            }
        }

        // 워라밸 카드에서 점수를 쓰면 카드 뒤 마을의 점수와 게이지도 바로 바뀌어요 (게시판 59).
        [Test]
        public void SpendingPointsRefreshesTheTownBehind()
        {
            WorkPlay play = WorkPlay.Begin();
            for (var i = 0; i < 2; i++) // 거절 한 번에 워라밸 2점 (게시판 48)
            {
                play.Work.DeclineOvertime();
            }

            using (TownRig rig = AtWorkWith(play, Finance(play, Draws(0.5, 0.0, 0.5))))
            {
                rig.Session.Gauges.Set(GaugeType.Mental, 33);
                rig.Call("RefreshTown");
                rig.Call("OpenLifePoints");
                Assert.That(TownTexts(rig), Does.Contain("4점").And.Contain("33"));
                Click(rig, "멘탈 +10 (1점)");
                Assert.That(TownTexts(rig), Does.Contain("3점").And.Contain("43"));
                Click(rig, "운동 열기 (3점)");
                Assert.That(TownTexts(rig), Does.Contain("0점"));
            }
        }

        // 주말 수당을 커피로 바꾸면 카드 뒤 마을의 체력도 바로 바뀌어요 (게시판 59).
        [Test]
        public void ExchangingTokensRefreshesTheTownBehind()
        {
            WorkPlay play = WorkPlay.Begin();
            Assert.That(play.Work.WorkWeekend(new System.DateTime(2026, 12, 5), false), Is.True, "토요일");
            using (TownRig rig = AtWorkWith(play, Finance(play, Draws(0.5, 0.0, 0.5))))
            {
                rig.Session.Gauges.Set(GaugeType.Stamina, 33);
                rig.Call("RefreshTown");
                rig.Call("OpenCompanyCard");
                Click(rig, "주말 출근");
                Click(rig, "커피 (수당 1) 체력 +5");
                Assert.That(TownTexts(rig), Does.Contain("38"));
            }
        }

        private static string[] TownTexts(TownRig rig) =>
            rig.Grade.GetComponentsInChildren<TMP_Text>().Select(text => text.text).ToArray();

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
            finance.BuyStock(0, 500_000); // 폭락 카드는 주식이 있을 때만 떠요 (게시판 80)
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

        // 휴직(입원) 안내가 떠 있을 때도 돈 소식은 기다려요. 돈은 맨 뒤예요 (결정 451). 안내를 닫으면 소식이 떠요.
        [Test]
        public void NewsWaitsForLeavePopup()
        {
            WorkPlay play = WorkPlay.Begin();
            play.School.AddMoney(1_000_000);
            FinanceSession finance = Finance(play, Draws(0.1, 0.0, 0.5));
            finance.BuyStock(0, 500_000); // 폭락 카드는 주식이 있을 때만 떠요 (게시판 80)
            using (TownRig rig = AtWorkWith(play, finance))
            {
                var hospital = rig.Get<HospitalPopup>("_hospital");
                hospital.Show();
                finance.PassDay(Slot, MonthEnd, false);
                rig.Call("ShowFinanceNews");
                Assert.That(CardTitle(rig), Is.Null, "휴직 안내가 떠 있으면 소식은 기다려요");
                hospital.Hide();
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
                // 1등이면 파이어족이라 다음 칸 전에 엔딩 카드가 떠요 (EndingFlowTests). 여기서는 소식이 뜨는 때만 봐요.
                rig.Get<EndingLedger>("_endings").Record(new[] { EndingKind.Fire });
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
                rig.Call("OpenWorkEvent", new WorkEvent(WorkEventKind.StockRumor), null);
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
                rig.Call("OpenWorkEvent", new WorkEvent(WorkEventKind.StockRumor), null);
                Click(rig, "넘기기");
                Assert.That(CardTitle(rig), Is.Null);
                Assert.That(rig.Get<MoneyMenuView>("_moneyMenu").gameObject.activeSelf, Is.False);
            }
        }

        // 월말 복권 글자는 두 줄 월급 글자의 아랫줄까지 지나간 뒤에 떠요. 화면이 바뀌어 윗줄을 지워도 같아요 (결정 651).
        [TestCase(false)]
        [TestCase(true)]
        public void LotteryFloatWaitsForBothSalaryLines(bool screenChanged)
        {
            WorkPlay play = WorkPlay.Begin();
            using (TownRig rig = AtWorkWith(play, Finance(play, Draws(0.5, 0.0, 0.5))))
            {
                rig.Grade.Hud.FloatMoney("+₩1\n+₩2");
                if (screenChanged)
                {
                    rig.Grade.Hud.ClearFloat();
                }

                rig.Call("ShowLotteryResult", new LotteryResult(2, 0, 0, new[] { 2, 0, 0, 0, 0 }));
                Assert.That(rig.Grade.Hud.MoneyFloatText, Is.EqualTo("+₩1"));
                rig.Grade.Hud.Step(screenChanged ? 0f : TownMap.FloatSeconds);
                rig.Call("ShowDay");
                Assert.That(rig.Grade.Hud.MoneyFloatText, Is.EqualTo("+₩2"));
                rig.Grade.Hud.Step(TownMap.FloatSeconds);
                rig.Call("ShowDay");
                Assert.That(rig.Grade.Hud.MoneyFloatText, Is.EqualTo("복권 꽝"));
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
                rig.Grade.Hud.ClearFloat(); // 앞 글자가 지나간 뒤에 다음 글자가 떠요 (결정 651)
                rig.Call("ShowLotteryResult", new LotteryResult(2, 0, 0, new[] { 2, 0, 0, 0, 0 }));
                Assert.That(rig.Grade.Hud.MoneyFloatText, Is.EqualTo("복권 꽝"));
                Assert.That((bool)rig.Call("PopupOpen"), Is.False);
            }
        }

        // 청년월세 지원금이 들어오는 월급날에는 돈 칩 글자에 월급과 함께 "청년월세 +₩200,000"이 떠요. 본가는 월급만이에요
        // (결정 463, 최종 리뷰 M-2).
        [TestCase(HomeStage.OneRoom, true)]
        [TestCase(HomeStage.Parents, false)]
        public void PaydayFloatShowsTheYouthRentSubsidy(HomeStage stage, bool subsidy)
        {
            int payDay = Enumerable.Range(0, GameCalendar.DaysIn(0))
                .First(d => GameCalendar.Date(0, d).day == WorkRules.PayDay);
            WorkPlay play = WorkPlay.Begin();
            FinanceSession finance = Finance(play, Draws(0.5, 0.0, 0.5));
            if (stage != HomeStage.Parents)
            {
                Assert.That(finance.MoveHome(stage), Is.True);
            }

            using (TownRig rig = AtWorkWith(play, finance))
            {
                TownLoop loop = rig.Loop;
                rig.PassDaysUntil(() => loop.DayIndex > payDay - 1);
                rig.PassDay();
                string text = rig.Grade.Hud.MoneyFloatText;
                Assert.That(text, Does.StartWith("+₩"));
                Assert.That(text.EndsWith(" · 청년월세 +₩200,000"), Is.EqualTo(subsidy), text);
            }
        }

        // 대출이 있는 월급날에는 돈 칩 글자에 상환액이 함께 떠요: 내 집은 "대출 −₩…", 전세는 "대출 이자 −₩…". 돈 칩은 월급에서
        // 상환액만큼 덜 늘어요 (최종 리뷰 B I-1, 결정 462). 낼 돈이 모자란 월급날("대출 못 냈어요")은 이제 대출 카드예요
        // (결정 536이 결정 458을 좁힘, PaydayShortRepayOffersLoan).
        [TestCase(HomeStage.Owned, false)]
        [TestCase(HomeStage.Jeonse, true)]
        public void PaydayFloatShowsTheLoanRepayment(HomeStage stage, bool interestOnly)
        {
            int payDay = PayDayIndex();
            WorkPlay play = WorkPlay.Begin();
            FinanceSession finance = Finance(play, Draws(0.5, 0.0, 0.5));
            long cash = stage == HomeStage.Owned ? 300_000_000 : 100_000_000; // 전세는 모자란 만큼 빌려요
            play.School.AddMoney(-play.School.Money + cash);
            Assert.That(stage == HomeStage.Owned ? finance.BuyHouse() : finance.MoveHome(HomeStage.Jeonse), Is.True);
            long due = finance.Housing.Loan.Due;
            Assert.That(finance.Housing.Loan.InterestOnly, Is.EqualTo(interestOnly));
            using (TownRig rig = AtWorkWith(play, finance))
            {
                TownLoop loop = rig.Loop;
                rig.PassDaysUntil(() => loop.DayIndex > payDay - 1);
                long before = rig.Session.Money;
                rig.PassDay();
                string text = rig.Grade.Hud.MoneyFloatText;
                long net = long.Parse(text.Split(' ')[0].Substring(2).Replace(",", ""));
                Assert.That(text, Does.EndWith((interestOnly ? " · 대출 이자 −₩" : " · 대출 −₩") + UiText.Number(due)), text);
                Assert.That(rig.Session.Money - before, Is.EqualTo(net - due), "돈 칩이 상환액만큼 덜 늘어요");
            }
        }

        private static int PayDayIndex() => Enumerable.Range(0, GameCalendar.DaysIn(0))
            .First(d => GameCalendar.Date(0, d).day == WorkRules.PayDay);

        // 내 집 대출이 있고 돈이 하나도 없는 판의 월급날 바로 앞이에요. 순수입만으로는 상환이 모자라요.
        private static TownRig ShortPaydayRig(out FinanceSession finance)
        {
            int payDay = PayDayIndex();
            WorkPlay play = WorkPlay.Begin();
            finance = Finance(play, Draws(0.5, 0.0, 0.5));
            play.School.AddMoney(-play.School.Money + 300_000_000);
            Assert.That(finance.BuyHouse(), Is.True);
            play.School.AddMoney(-play.School.Money);
            TownRig rig = AtWorkWith(play, finance);
            TownLoop loop = rig.Loop;
            rig.PassDaysUntil(() => loop.DayIndex > payDay - 1);
            return rig;
        }

        // 월급날 상환이 가진 돈보다 크면 못 내기 전에 대출 카드가 떠요. 날이 멈추고 신용·빚은 그대로이고(못 낸 달 −1 없음),
        // 기다리는 동안 판을 저장하지 않아요. 카드를 가려도 날은 안 가고 마을이 보이면 다시 떠요 (결정 536, L13).
        [Test]
        public void PaydayShortRepayOffersLoan()
        {
            using (TownRig rig = ShortPaydayRig(out FinanceSession finance))
            {
                rig.PassDay();
                int day = rig.Loop.DayIndex;
                Assert.That(CardTitle(rig), Is.EqualTo("월급날 대출 상환이 모자라요"));
                Assert.That(rig.Loop.Held, Is.True);
                Assert.That(finance.Housing.Credit.Grade, Is.EqualTo(3), "못 낸 달 −1이 없어요");
                Assert.That(finance.Housing.Loan.MonthsLeft, Is.EqualTo(360));
                Assert.That((bool)rig.Call("get_CanSaveLife"), Is.False);
                rig.Get<WorkCardPopup>("_workCard").Hide();
                rig.Frame(TownLoop.MaxStep);
                Assert.That(rig.Loop.DayIndex, Is.EqualTo(day), "날이 멈춰요");
                Assert.That(CardTitle(rig), Is.EqualTo("월급날 대출 상환이 모자라요"));
            }
        }

        // [대출 받기]: 모자란 만큼만 받아 그 상환을 내고 날이 다시 흘러요. 월급 글자에 상환액이 떠요.
        [Test]
        public void AcceptPaysRepayment()
        {
            using (TownRig rig = ShortPaydayRig(out FinanceSession finance))
            {
                long due = finance.Housing.Loan.Due;
                rig.PassDay();
                long shortfall = finance.PaydayShort;
                Click(rig, "대출 받기");
                Assert.That(CardTitle(rig), Is.Null);
                Assert.That(rig.Loop.Held, Is.False);
                Assert.That(finance.Housing.Loan.MonthsLeft, Is.EqualTo(359));
                Assert.That(finance.Housing.Credit.Grade, Is.EqualTo(3));
                Assert.That(finance.LivingLoan.Balance, Is.EqualTo(shortfall));
                Assert.That(rig.Session.Money, Is.EqualTo(0L));
                Assert.That(rig.Grade.Hud.MoneyFloatText, Does.EndWith(" · 대출 −₩" + UiText.Number(due)));
                int day = rig.Loop.DayIndex;
                rig.PassDay();
                Assert.That(rig.Loop.DayIndex, Is.EqualTo(day + 1));
            }
        }

        // 카드를 기다리는 사이 돈이 생기면(예금 찾기·이사 보증금 등) 빌리지 않고 그 월급날을 그대로 보내고 날이 다시 흘러요.
        [Test]
        public void MoneyArrivingReleasesHold()
        {
            using (TownRig rig = ShortPaydayRig(out FinanceSession finance))
            {
                rig.PassDay();
                rig.Get<WorkCardPopup>("_workCard").Hide();
                rig.Session.AddMoney(finance.PaydayShort);
                rig.Frame(TownLoop.MaxStep);
                Assert.That(rig.Loop.Held, Is.False);
                Assert.That(CardTitle(rig), Is.Null);
                Assert.That(finance.Housing.Loan.MonthsLeft, Is.EqualTo(359));
                Assert.That(finance.LivingLoan.IsOpen, Is.False);
            }
        }

        // 직장에서도 생활비 대출 마감 달에 다 못 내면 그 월급날에 바로 끝나요: 칸 끝까지 기다리지 않아요 (L9, 결정 534).
        [Test]
        public void DeadlineDefaultEndsAtPayday()
        {
            int payDay = PayDayIndex();
            WorkPlay play = WorkPlay.Begin();
            FinanceSession finance = Finance(play, Draws(0.5, 0.0, 0.5));
            finance.BorrowLiving(600_000_000);
            for (var i = 0; i < LivingLoan.Months - 1; i++)
            {
                play.School.AddMoney(finance.LivingLoan.Due);
                finance.PassDay(Slot, payDay, true);
            }

            play.School.AddMoney(-play.School.Money);
            using (TownRig rig = AtWorkWith(play, finance))
            {
                TownLoop loop = rig.Loop;
                rig.PassDaysUntil(() => loop.DayIndex > payDay);
                Assert.That(rig.Session.EndedByDebt, Is.True);
                Assert.That(rig.Get<FinalView>("_final").gameObject.activeSelf, Is.True, "칸 끝을 기다리지 않아요");
            }
        }

        // 돈 칩 글자는 한 줄이라 쪽지를 글자 수 한계(UiText.NoteFloatChars)까지만 이어요. 넘치는 쪽지는 대기열에 남았다가
        // 앞 글자가 지나간 뒤 따로 떠요 (최종 리뷰 M-6).
        [Test]
        public void LongHousingNotesFloatInTwoTurns()
        {
            WorkPlay play = WorkPlay.Begin();
            FinanceSession finance = Finance(play, Draws(0.5, 0.0, 0.5));
            finance.Housing.Note(HousingNote.SubsidyEnded);
            finance.Housing.Note(HousingNote.Nag);
            finance.Housing.Note(HousingNote.CreditDown);
            using (TownRig rig = AtWorkWith(play, finance))
            {
                rig.Call("ShowDay");
                Assert.That(rig.Grade.Hud.MoneyFloatText, Is.EqualTo("청년월세 지원이 끝났어요 · 부모님 잔소리… 멘탈 −2"));
                Assert.That(finance.Housing.HasNotes, Is.True, "셋째 쪽지는 남아요");
                rig.Call("ShowDay");
                Assert.That(rig.Grade.Hud.MoneyFloatText, Does.StartWith("청년월세"), "앞 글자가 떠 있는 동안은 기다려요");
                rig.Grade.Hud.ClearFloat();
                rig.Call("ShowDay");
                Assert.That(rig.Grade.Hud.MoneyFloatText, Is.EqualTo("신용 3등급으로 내려갔어요"));
                Assert.That(finance.Housing.HasNotes, Is.False);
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
                Assert.That(finance.Saving.Joined, Is.False, "한 번 더 물어요 (게시판 57)");
                ConfirmCard(rig);
                Assert.That(finance.Saving.Joined, Is.True);
                rig.Call("OnMoneyCancel");
                Assert.That(finance.Saving.Joined, Is.False);
                Assert.That(play.School.Money, Is.EqualTo(start - 600_000L));
            }
        }

        // 카드의 첫 버튼을 눌러요 (입력 잠금 시간을 건너뛰어요).
        private static void ConfirmCard(TownRig rig)
        {
            var card = rig.Get<WorkCardPopup>("_workCard");
            float now = 1000000f; // 카드가 묶인 실제 시각보다 뒤예요
            card.Clock = () => now += 10f;
            rig.Set("_locked", false);
            card.GetComponentsInChildren<UnityEngine.UI.Button>().First().onClick.Invoke();
            rig.Set("_locked", false);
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
        internal static void ClickMenu(TownRig rig, string labelStart)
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
                rig.Grade.Hud.Step(TownMap.FloatSeconds); // 앞의 월급 글자가 지나간 뒤예요 (결정 651)
                rig.Call("ShowDay");
                Assert.That(rig.Grade.Hud.MoneyFloatText, Is.EqualTo("복권 꽝"), "다음 칸에서 떠요");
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

        // 연말 결산에서 학자금을 덜 갚으면 신용이 한 칸 내려가고, 마을이 보이면 돈 칩에 글자로 알려요 (결정 458, H12).
        [Test]
        public void StudentLoanCreditAtYearEnd()
        {
            WorkPlay play = WorkPlay.Begin(borrowed: 10_000_000);
            play.Work.Events.Clear();
            play.Year();
            play.School.AddMoney(-play.School.Money);
            double[] draws = Draws(0.5, 0.0, 0.5).Concat(Draws(0.5, 0.0, 0.5)).ToArray();
            FinanceSession finance = Finance(play, draws);
            using (TownRig rig = TownRig.AtYearEnd(play, finance))
            {
                rig.Call("OnYearEndConfirmed");
                Assert.That(finance.Housing.Credit.Grade, Is.EqualTo(4), "덜 갚아서 한 칸 내려가요");
                rig.Refill();
                rig.WaitForNextSlot();
                rig.Frame(TownLoop.MaxStep);
                Assert.That(rig.Grade.Hud.MoneyFloatText, Is.EqualTo("신용 4등급으로 내려갔어요"));
                Assert.That(finance.TakeHousingNote(), Is.EqualTo(HousingNote.None), "쪽지를 모두 꺼냈어요");
            }
        }
    }

    /// <summary>
    /// 판 이어 하기: 섹션 차례, 판 다시 만들기, 켤 때 화면이에요 (구현계획_저장 Task 5a, S5·S9·S12·S14, 결정 382·428).
    /// 저장은 Tick이 끝난 뒤에만 불러요(DayPassed 안에서 저장하지 않음, Task 2b). 저장소는 UnitySaveSerializer(JsonUtility)를
    /// 거쳐서 소수(기간·칸 시간)까지 JSON을 지나 되살아나요.
    /// </summary>
    public sealed partial class JobFlowTests
    {
        private static readonly string[] s_sectionOrder =
        {
            "학교", "입시", "대학", "대출", "취준", "직장", "가게", "사건", "돈", "주거", "가족", "은퇴", "학교 사건", "핸드폰",
            "학교 칸 중간", "마을", "기간", "겉모습",
            "코인", "흐름",
        };

        // 되살리는 차례가 S14와 같아요 (저장도 같은 차례).
        [Test]
        public void SectionOrder()
        {
            using (TownRig rig = TownRig.AtAcademy())
            {
                var sections = (LifeSections)rig.Call("LifeSectionsFor");
                Assert.That(sections.Names, Is.EqualTo(s_sectionOrder));
            }
        }

        // 채운 엔딩은 이어 해도 남고, 새 인생에는 따라가지 않아요 (결정 145).
        [Test]
        public void EndingsResumeButNotIntoTheNextLife()
        {
            using (TownRig saved = TownRig.AtAcademy())
            {
                saved.Get<EndingLedger>("_endings").Record(new[] { EndingKind.Ceo });
                saved.Call("SaveLife");
                using (TownRig resumed = TownRig.Resumed(saved.Files))
                {
                    Assert.That(resumed.Get<EndingLedger>("_endings").Filled, Is.EqualTo(new[] { EndingKind.Ceo }));
                    resumed.Call("BeginLife", 0, "male", TestData.GeneralHigh);
                    Assert.That(resumed.Get<EndingLedger>("_endings").Filled, Is.Empty);
                }
            }
        }

        // 고1 칸 중간에 저장하고 켜면 같은 날·장소·게이지·돈의 마을이고, 칸 끝 결과 화면도 끊지 않은 판과 같아요.
        [Test]
        public void SchoolMidSlotResumes()
        {
            using (TownRig saved = TownRig.AtAcademy())
            {
                PassDays(saved, 3);
                saved.Call("SaveLife");
                using (TownRig resumed = TownRig.Resumed(saved.Files))
                {
                    AssertSameTown(saved, resumed);
                    Assert.That(resumed.Grade.gameObject.activeSelf, Is.True, "마을이 보여요");
                    Assert.That(ResultLines(resumed), Is.EqualTo(ResultLines(saved)), "칸 시작 값이 같아요");
                }
            }
        }

        // 앱을 켜면(Start) 시작 화면 대신 저장한 판의 마을이에요.
        [Test]
        public void StartupResumes()
        {
            using (TownRig saved = TownRig.AtAcademy())
            {
                PassDays(saved, 2);
                saved.Call("SaveLife");
                using (TownRig started = TownRig.Build(saved.Files))
                {
                    Assert.That(started.Grade.gameObject.activeSelf, Is.True);
                    Assert.That(started.Get<StartView>("_start").gameObject.activeSelf, Is.False);
                    Assert.That(started.Loop.DateText, Is.EqualTo(saved.Loop.DateText));
                }
            }
        }

        // 밤에 저장하고 켜면 자러 가요 (S11: 되살릴 때는 SleepChanged가 불리지 않아 컨트롤러가 GoToBed를 불러요).
        [Test]
        public void NightResume()
        {
            using (TownRig saved = TownRig.AtAcademy())
            {
                saved.PassDaysUntil(() => saved.Loop.Asleep);
                saved.Call("SaveLife");
                using (TownRig resumed = TownRig.Resumed(saved.Files))
                {
                    Assert.That(resumed.Loop.Asleep, Is.True);
                    Assert.That(resumed.Get<bool>("_nightWalk"), Is.True, "GoToBed가 불렸어요");
                    resumed.StepMap();
                    Assert.That(resumed.Map.Sleeping, Is.True, "집에서 자요");
                }
            }
        }

        // 섹션 하나라도 되살리지 못하면 판만 버리고 계정(코인)은 그대로, 시작 화면이에요 (S9).
        [Test]
        public void ResumeFailureKeepsAccount()
        {
            using (TownRig saved = TownRig.AtAcademy())
            {
                saved.Call("SaveLife");
                saved.Saves.Data.life.school.school_id = "no_such_school";
                saved.Saves.Data.account.closet.coins = 7;
                Assert.That(saved.Saves.Commit(), Is.True);
                using (TownRig resumed = TownRig.Build())
                {
                    resumed.Set("_saves", TownRig.NewSaves(saved.Files, true));
                    Assert.That((bool)resumed.Call("TryResumeLife"), Is.False);
                    Assert.That(resumed.Get<StartView>("_start").gameObject.activeSelf, Is.True, "시작 화면");
                    GameSaveStore reloaded = saved.Reload();
                    Assert.That(reloaded.Data.life.in_progress, Is.False, "버린 판을 저장했어요");
                    Assert.That(reloaded.Data.account.closet.coins, Is.EqualTo(7), "계정은 그대로예요");
                }
            }
        }

        // 수능 결과 화면에서 저장하고 켜면 같은 수능 결과 화면이에요 (진로 성향 고르기로 가지 않음, S5 ⑤).
        [Test]
        public void AdmissionResumesAtScreen()
        {
            using (TownRig saved = TownRig.Build())
            {
                EnterAfterHighSchool(saved, "female");
                saved.Call("ShowTrackPick");
                var admission = saved.Get<AdmissionSession>("_admissionSession");
                admission.ChooseTrack("science");
                saved.Call("ShowExamResult");
                saved.Call("SaveLife");
                using (TownRig resumed = TownRig.Resumed(saved.Files))
                {
                    var again = resumed.Get<AdmissionSession>("_admissionSession");
                    Assert.That(again.Phase, Is.EqualTo(AdmissionPhase.ExamResult));
                    Assert.That(again.Exam.Score, Is.EqualTo(admission.Exam.Score));
                    Assert.That(resumed.Get<ExamResultView>("_examResult").gameObject.activeSelf, Is.True);
                    Assert.That(resumed.Get<TrackPickView>("_trackPick").gameObject.activeSelf, Is.False);
                }
            }
        }

        // 직장 칸 중간(학자금 대출·돈 세션·사건 예약)에서 저장하고 켜면 같은 날짜·돈·사건이고 돈 칩이 켜져 있어요.
        [Test]
        public void WorkMidSlotResumes()
        {
            JobPlay jobs = JobPlay.Graduated("female");
            jobs.Univ.Loan.Borrow(3_500_000); // 넉넉한 집은 등록금을 집에서 내서, 대출이 있는 판으로 빌려요 (결정 659)
            jobs.ReachSeason(Career.Office);
            Assert.That(jobs.ApplyAndDecide("E", true).Hired, Is.True);
            using (TownRig saved = TownRig.WithPlay(jobs))
            {
                saved.Call("ShowJoin");
                saved.Call("StartWork");
                saved.Call("OnMovePicked", HomeStage.Parents); // 첫 입사 이사 카드
                saved.StepMap();
                PassDays(saved, 5);
                var work = saved.Get<WorkSession>("_work");
                Assert.That(work.Loan.Balance, Is.GreaterThan(0), "학자금 대출이 있어요");
                Assert.That(work.Events.Waiting, Is.GreaterThan(0), "사건 예약이 있어요");
                saved.Call("SaveLife");
                using (TownRig resumed = TownRig.Resumed(saved.Files))
                {
                    AssertSameTown(saved, resumed);
                    AssertSameWork(saved, resumed);
                }
            }
        }

        // 내 집을 사고 돈을 다 써서 다음 월급날에 대출 카드가 뜨는 직장 판이에요.
        private static TownRig BrokeOwnerRig()
        {
            TownRig rig = WorkingRig();
            rig.Session.AddMoney(200_000_000);
            Assert.That(rig.Get<FinanceSession>("_finance").BuyHouse(), Is.True);
            rig.Session.AddMoney(-rig.Session.Money);
            rig.Get<WorkSession>("_work").Events.Clear();
            rig.StepMap();
            return rig;
        }

        // 메신저를 연 채 꺼 두었다가 월급날에 멈춰도 판은 다시 열려요 (Resumed가 이어 하기를 확인해요).
        [Test]
        public void HeldPaydayWithTheMessengerOpenResumes()
        {
            using (TownRig rig = BrokeOwnerRig())
            {
                rig.Call("ShowPhone", PhoneApp.Messenger);
                BackgroundFor(rig, (long)(GameCalendar.DaysInYear * GameCalendar.DaySeconds * 1000f));
                Assert.That(rig.Loop.Held, Is.True);
                using (TownRig resumed = TownRig.Resumed(rig.Files))
                {
                    Assert.That(resumed.Session.SlotsDone, Is.EqualTo(rig.Session.SlotsDone));
                }
            }
        }

        // 내 집을 사고 돈을 다 쓴 직장 판이 월급날에서 멈춰 대출 카드가 뜬 채예요 (판을 저장하는 실제 흐름의 장치).
        private static TownRig HeldPaydayRig()
        {
            TownRig rig = BrokeOwnerRig();
            TownLoop loop = rig.Loop;
            rig.PassDaysUntil(() => loop.Held);
            Assert.That(CardTitle(rig), Is.EqualTo("월급날 대출 상환이 모자라요"));
            return rig;
        }

        // [여기서 끝내기]: 칸 중간에서 그 자리에서 조기 종료예요. 팝업 없이 마무리 화면이고, 정산해 판 저장을 비우고 조기 종료
        // 뱃지를 줘요 (결정 533, Task 5와 같은 길).
        [Test]
        public void DeclineEndsLife()
        {
            using (TownRig rig = HeldPaydayRig())
            {
                ClickCard(rig, "여기서 끝내기");
                Assert.That(rig.Session.EndedByDebt, Is.True);
                Assert.That(rig.Get<FinalView>("_final").gameObject.activeSelf, Is.True, "팝업 없이 마무리 화면");
                GameSaveStore reloaded = rig.Reload();
                Assert.That(reloaded.Data.life.in_progress, Is.False);
                Assert.That(reloaded.Data.account.badges, Does.Contain(nameof(EndingKind.EarlyEnd)));
            }
        }

        // 월급날 대출 카드가 뜬 채 끄면 판은 월급날 앞 저장 그대로예요(기다리는 동안 저장하지 않음). 다시 켜서 날이 흐르면 같은
        // 월급날에 다시 멈춰 카드가 떠요: 저장 형식을 바꾸지 않아요 (결정 536, Task 7은 받은 대출 장부만).
        [Test]
        public void ReloadWithPaydayCardStopsAgain()
        {
            using (TownRig saved = HeldPaydayRig())
            {
                int day = saved.Loop.DayIndex;
                saved.Call("OnApplicationPause", true);
                using (TownRig resumed = TownRig.Resumed(saved.Files))
                {
                    TownLoop again = resumed.Loop;
                    Assert.That(again.DayIndex, Is.LessThan(day), "월급날 앞 저장이에요");
                    resumed.StepMap();
                    resumed.PassDaysUntil(() => again.Held);
                    Assert.That(again.DayIndex, Is.EqualTo(day));
                    Assert.That(CardTitle(resumed), Is.EqualTo("월급날 대출 상환이 모자라요"));
                }
            }
        }

        private static Button SuitButton(TownRig rig)
        {
            CompanyPickView pick = rig.Get<CompanyPickView>("_companyPick");
            Button buy = System.Array.Find(pick.GetComponentsInChildren<Button>(true),
                button => button.transform.parent.name == "정장" || button.name == "정장");
            Assert.That(buy, Is.Not.Null, "[정장 사기] 버튼");
            return buy;
        }

        // 회사 고르기에서 정장을 사면 저장되고, 면접 때 그 정장을 입어요 (게시판 11).
        [Test]
        public void SuitBoughtAtCompanyPickIsWornToTheInterview()
        {
            JobPlay jobs = JobPlay.HighSchoolOnly("female");
            jobs.ReachSeason(Career.Office);
            jobs.School.AddMoney(1_000_000);
            using (TownRig rig = TownRig.WithPlay(jobs))
            {
                rig.Call("ShowCompanyPick");
                Button buy = SuitButton(rig);
                long money = jobs.School.Money;
                buy.onClick.Invoke();
                Assert.That(jobs.Job.HasSuit, Is.True);
                Assert.That(jobs.School.Money, Is.EqualTo(money - 200_000));
                rig.Call("OnCompanyApply", "E");
                CharacterRig worn = rig.Get<QuizView>("_quiz").GetComponentInChildren<CharacterRig>(true);
                Assert.That(worn?.OutfitId, Is.EqualTo("shop_suit"));
                using (TownRig resumed = TownRig.Resumed(rig.Files))
                {
                    Assert.That(resumed.Get<JobSearchSession>("_job").HasSuit, Is.True);
                }
            }
        }

        // 코딩 테스트 4번 문항까지 풀고 저장하면, 켰을 때 5번째 문항이고 마지막 답 뒤 코딩 점수가 매겨져요 (결정 386).
        [Test]
        public void QuizResumeRepointsRun()
        {
            JobPlay jobs = JobPlay.HighSchoolOnly("female");
            jobs.ReachSeason(Career.Developer);
            using (TownRig saved = TownRig.WithPlay(jobs))
            {
                saved.Call("ShowCompanyPick");
                saved.Call("OnCompanyApply", "E");
                AnswerQuiz(saved, 4);
                saved.Call("SaveLife");
                using (TownRig resumed = TownRig.Resumed(saved.Files))
                {
                    JobApplication app = resumed.Get<JobSearchSession>("_job").Current;
                    Assert.That(app.CodingTest.Index, Is.EqualTo(4));
                    Assert.That(resumed.Get<InterviewSession>("_quizRun"), Is.SameAs(app.CodingTest));
                    int count = app.CodingTest.Items.Count;
                    Assert.That(QuizHeader(resumed), Is.EqualTo($"{JobPresenter.CodingTitle} 5/{count}"));
                    AnswerQuiz(resumed, count - 4);
                    Assert.That(app.CodingScore.HasValue, Is.True, "_quizRun == Current.CodingTest 흐름이에요");
                    Assert.That(resumed.Get<ApplyResultView>("_applyResult").gameObject.activeSelf, Is.True);
                }
            }
        }

        // 정답을 본 뒤 저장을 따로 부르지 않고 꺼도, 켜면 같은 정답 화면이고 답을 바꿀 수 없어요 (게시판 9).
        [Test]
        public void RevealedCodingAnswerStaysFinalAfterRestart()
        {
            JobPlay jobs = JobPlay.HighSchoolOnly("female");
            jobs.ReachSeason(Career.Developer);
            using (TownRig saved = TownRig.WithPlay(jobs))
            {
                saved.Call("ShowCompanyPick");
                saved.Call("OnCompanyApply", "E");
                AnswerQuiz(saved, 9);
                InterviewSession run = saved.Get<InterviewSession>("_quizRun");
                int wrong = 1 - run.Current.AnswerIndex; // E급은 보기가 2개예요
                int score = run.Score;
                saved.Call("OnQuizAnswered", JobPresenter.CodingTitle, wrong);
                using (TownRig resumed = TownRig.Resumed(saved.Files))
                {
                    InterviewSession again = resumed.Get<InterviewSession>("_quizRun");
                    Assert.That((again.Done, again.Revealed, again.Picked), Is.EqualTo((true, true, wrong)));
                    Assert.That(QuizHeader(resumed), Is.EqualTo($"{JobPresenter.CodingTitle} 10/10"), "마지막 정답 화면");
                    resumed.Call("OnQuizAnswered", JobPresenter.CodingTitle, 1 - wrong);
                    Assert.That(again.Score, Is.EqualTo(score), "답을 못 바꿔요");
                    JobApplication app = resumed.Get<JobSearchSession>("_job").Current;
                    Assert.That(app.CodingScore.HasValue, Is.False, "[다음]을 눌러야 점수 화면이에요");
                    resumed.Call("OnQuizNext", JobPresenter.CodingTitle);
                    resumed.Call("OnQuizNext", JobPresenter.CodingTitle);
                    Assert.That(app.CodingScore.HasValue, Is.True);
                    Assert.That(resumed.Get<ApplyResultView>("_applyResult").gameObject.activeSelf, Is.True);
                }
            }
        }

        // 보기를 지우고 바로 꺼도 쓴 도움은 돌아오지 않고, 지운 보기도 그대로예요 (게시판 9).
        [Test]
        public void UsedHelpStaysUsedAfterRestart()
        {
            JobPlay jobs = JobPlay.Graduated("female");
            jobs.School.Gauges.Set(JobPrepRules.CareerAbility(Career.Developer, Education.University), 100);
            jobs.ReachSeason(Career.Developer);
            using (TownRig saved = TownRig.WithPlay(jobs))
            {
                saved.Call("ShowCompanyPick");
                saved.Call("OnCompanyApply", "C");
                InterviewSession run = saved.Get<InterviewSession>("_quizRun");
                int helps = run.HelpsLeft;
                Assert.That(helps, Is.GreaterThan(0));
                saved.Call("OnQuizHelp", JobPresenter.CodingTitle);
                using (TownRig resumed = TownRig.Resumed(saved.Files))
                {
                    InterviewSession again = resumed.Get<InterviewSession>("_quizRun");
                    Assert.That(again.HelpsLeft, Is.EqualTo(helps - 1));
                    Assert.That(again.Current.Removed, Is.EqualTo(run.Current.Removed).And.Count.EqualTo(1));
                    resumed.Call("OnQuizHelp", JobPresenter.CodingTitle);
                    Assert.That(again.HelpsLeft, Is.EqualTo(helps - 1), "보기 3개짜리는 한 번만 지워요");
                }
            }
        }

        // 승진 시험의 도움과 정답 공개도 껐다 켜도 그대로예요 (게시판 9).
        [Test]
        public void ExamHelpAndRevealSurviveRestart()
        {
            JobPlay jobs = JobPlay.HighSchoolOnly("female");
            WorkSession work = ExamYearWork(jobs, "C"); // 보기 3개라 하나 지울 수 있어요
            jobs.School.Gauges.Set(work.CareerAbility, 100);
            using (TownRig saved = TownRig.WithPlay(jobs, work))
            {
                saved.Call("NextSlot"); // 승진 시험 안내 카드
                saved.Call("StartExam");
                InterviewSession run = saved.Get<InterviewSession>("_examRun");
                Assert.That(run.HelpsLeft, Is.EqualTo(3), "직장의 진로 능력치로 정해요");
                Assert.That(run.CanRemove, Is.True);
                saved.Call("OnExamHelp");
                using (TownRig helped = TownRig.Resumed(saved.Files))
                {
                    InterviewSession kept = helped.Get<InterviewSession>("_examRun");
                    Assert.That((kept.HelpsLeft, kept.Current.Removed.Count), Is.EqualTo((2, 1)), "쓴 도움을 바로 저장해요");
                }

                int pick = run.Current.AnswerIndex;
                saved.Call("OnExamAnswered", pick);
                saved.Call("OnExamAnswered", pick);
                Assert.That((run.Index, run.CorrectCount), Is.EqualTo((1, 1)), "두 번 눌러도 한 번이에요");
                using (TownRig resumed = TownRig.Resumed(saved.Files))
                {
                    InterviewSession again = resumed.Get<InterviewSession>("_examRun");
                    Assert.That((again.Revealed, again.Picked, again.Index), Is.EqualTo((true, pick, 1)));
                    Assert.That(again.HelpsLeft, Is.EqualTo(2));
                    resumed.Call("OnExamNext");
                    resumed.Call("OnExamNext");
                    Assert.That((again.Revealed, again.Index), Is.EqualTo((false, 1)));
                }
            }
        }

        // 승진 시험도 같아요: 3문항까지 풀고 저장하면 켰을 때 4번째 문항, _examRun은 직장의 시험이고 끝나면 점수가 들어가요.
        [Test]
        public void ExamResumeRepointsRun()
        {
            JobPlay jobs = JobPlay.HighSchoolOnly("female");
            WorkSession work = ExamYearWork(jobs);
            using (TownRig saved = TownRig.WithPlay(jobs, work))
            {
                saved.Call("NextSlot"); // 승진 시험 안내 카드
                saved.Call("StartExam");
                AnswerExam(saved, 3);
                saved.Call("SaveLife");
                using (TownRig resumed = TownRig.Resumed(saved.Files))
                {
                    var again = resumed.Get<WorkSession>("_work");
                    Assert.That(again.ExamRun.Index, Is.EqualTo(3));
                    Assert.That(resumed.Get<InterviewSession>("_examRun"), Is.SameAs(again.ExamRun));
                    Assert.That(resumed.Get<QuizView>("_quiz").gameObject.activeSelf, Is.True);
                    AnswerExam(resumed, again.ExamRun.Items.Count - 3);
                    Assert.That(again.ExamTaken, Is.True);
                    Assert.That(resumed.Get<WorkCardPopup>("_workCard").gameObject.activeSelf, Is.True, "결과 카드");
                }
            }
        }

        // 이직 시즌 중(회사 1곳 지원)에 저장하고 켜면 시즌을 닫고 같은 회사의 마을이에요. 올해는 다시 알아볼 수 없어요 (결정 428).
        [Test]
        public void TransferSeasonClosedOnResume()
        {
            JobPlay jobs = JobPlay.HighSchoolOnly("female");
            using (TownRig saved = TransferApplied(jobs))
            {
                saved.Call("SaveLife");
                using (TownRig resumed = TownRig.Resumed(saved.Files))
                {
                    var job = resumed.Get<JobSearchSession>("_job");
                    var work = resumed.Get<WorkSession>("_work");
                    Assert.That(job.Phase, Is.EqualTo(JobPhase.Joined));
                    Assert.That(job.IsTransfer, Is.False);
                    Assert.That(work.CompanyName, Is.EqualTo(saved.Get<WorkSession>("_work").CompanyName));
                    Assert.That(work.CanSeekTransfer, Is.False, "올해는 이미 알아봤어요");
                    Assert.That(resumed.Grade.gameObject.activeSelf, Is.True, "마을");
                    Assert.That(resumed.Loop.DateText, Is.EqualTo(saved.Loop.DateText));
                }
            }
        }

        // 이직 합격 판정을 본 뒤(Hired)에 저장했으면 정해진 결과라 켜면 회사를 옮기고 옮김 카드를 띄워요 (Task 5a 지시).
        [Test]
        public void TransferHireKeptOnResume()
        {
            JobPlay jobs = JobPlay.HighSchoolOnly("female");
            using (TownRig saved = TransferApplied(jobs))
            {
                jobs.AnswerAll(jobs.Job.Current.Interview, true);
                HireResult result = jobs.Job.Decide();
                Assert.That(result.Hired, Is.True);
                saved.Call("ShowInterviewResult", result);
                saved.Call("SaveLife");
                using (TownRig resumed = TownRig.Resumed(saved.Files))
                {
                    Assert.That(resumed.Get<JobSearchSession>("_job").Phase, Is.EqualTo(JobPhase.Joined));
                    Assert.That(resumed.Get<WorkSession>("_work").CompanyGrade, Is.EqualTo("D"));
                    Assert.That(resumed.Get<WorkCardPopup>("_workCard").gameObject.activeSelf, Is.True, "옮김 카드");
                    Assert.That(resumed.Grade.gameObject.activeSelf, Is.True);
                }
            }
        }

        // 취준 병역 기간 중간에 저장해 JSON을 지나 켜도 소수 시간까지 같고 같은 빠르기로 이어 가요 (Task 2b 지시).
        [Test]
        public void MidSpanResumesThroughJson()
        {
            using (TownRig saved = TownRig.Build())
            {
                EnterJobMilitary(saved);
                FrameBoth(saved, null, 37);
                saved.Call("SaveLife");
                using (TownRig resumed = TownRig.Resumed(saved.Files))
                {
                    var span = resumed.Get<SpanLoop>("_span");
                    Assert.That(span.Owner, Is.EqualTo(SpanOwner.JobMilitary));
                    AssertSameSpan(saved, resumed);
                    FrameBoth(saved, resumed, 9);
                    AssertSameSpan(saved, resumed);
                    Assert.That(resumed.Grade.gameObject.activeSelf, Is.True);
                }
            }
        }

        private static void PassDays(TownRig rig, int days)
        {
            for (var i = 0; i < days; i++)
            {
                rig.PassDay();
            }
        }

        private static void FrameBoth(TownRig first, TownRig second, int frames)
        {
            for (var i = 0; i < frames; i++)
            {
                first.Frame(TownLoop.MaxStep);
                second?.Frame(TownLoop.MaxStep);
            }
        }

        private static void AssertSameSpan(TownRig saved, TownRig resumed)
        {
            var first = saved.Get<SpanLoop>("_span");
            var second = resumed.Get<SpanLoop>("_span");
            Assert.That(first.DayIndex, Is.GreaterThan(0));
            Assert.That(second.DayIndex, Is.EqualTo(first.DayIndex));
            Assert.That(second.Elapsed, Is.EqualTo(first.Elapsed), "소수 시간이 JSON을 지나도 같아요");
        }

        private static void AssertSameTown(TownRig saved, TownRig resumed)
        {
            Assert.That(resumed.Loop.DateText, Is.EqualTo(saved.Loop.DateText));
            Assert.That(resumed.Loop.Place, Is.EqualTo(saved.Loop.Place));
            Assert.That(resumed.Session.Money, Is.EqualTo(saved.Session.Money));
            foreach (GaugeType type in System.Enum.GetValues(typeof(GaugeType)))
            {
                int expected = saved.Session.Gauges.Get(type);
                Assert.That(resumed.Session.Gauges.Get(type), Is.EqualTo(expected), type.ToString());
            }
        }

        private static void AssertSameWork(TownRig saved, TownRig resumed)
        {
            var work = saved.Get<WorkSession>("_work");
            var again = resumed.Get<WorkSession>("_work");
            Assert.That(again.Loan, Is.SameAs(resumed.Get<UniversitySession>("_university").Loan), "대학 장부를 이어 써요");
            Assert.That(again.Loan.Balance, Is.EqualTo(work.Loan.Balance));
            Assert.That(JsonUtility.ToJson(again.Events.ToSave()), Is.EqualTo(JsonUtility.ToJson(work.Events.ToSave())),
                "사건이 같고 소문을 다시 잡지 않아요");
            // 돈 세션은 JSON이 담을 수 있는 값과 같아요 (JsonUtility가 double의 마지막 자리를 잃는 것은 보고에 적음).
            string original = JsonUtility.ToJson(saved.Get<FinanceSession>("_finance").ToSave());
            string carried = JsonUtility.ToJson(JsonUtility.FromJson<FinanceSaveData>(original));
            Assert.That(JsonUtility.ToJson(resumed.Get<FinanceSession>("_finance").ToSave()), Is.EqualTo(carried));
            Assert.That(resumed.Grade.Hud.MoneyButtonOn, Is.True, "돈 칩이 켜져 있어요");
        }

        // 칸이 끝날 때까지 날을 지나 결과 화면의 글자를 모아요.
        private static string[] ResultLines(TownRig rig)
        {
            rig.PassDaysUntil(() => rig.Loop.Slot == null);
            var result = rig.Get<ResultView>("_result");
            Assert.That(result.gameObject.activeSelf, Is.True, "결과 화면");
            return result.GetComponentsInChildren<TMP_Text>(true).Select(t => t.text).ToArray();
        }

        // 고교 3년을 (생존 게이지를 채우며) 마친 학교 세션을 넣고 BuildSessions로 그 판의 세션을 만들어요.
        internal static void EnterAfterHighSchool(TownRig rig, string gender, params GaugeType[] talents)
        {
            PrototypeRulesData rules = TestData.Rules();
            var school = new SchoolLifeSession(TestData.Choices(), TestData.Schools(), rules, new SystemRandom(7));
            school.Start(rules.allowance_per_slot.Length - 1, gender, TestData.GeneralHigh, talents);
            for (var i = 0; i < 3 * GameCalendar.SlotsPerYear; i++)
            {
                PlaySchoolSlot(school);
            }

            Assert.That(school.IsSchoolLifeComplete, Is.True);
            rig.UseSchool(school, rules);
            rig.Call("BuildSessions");
            rig.Set("_lifeActive", true); // 진행 중인 판이라 저장 시점마다 저장돼요 (Task 5b)
        }

        // 고교를 마친 남자가 진학하지 않고 취업을 시작해 해 시작 병역(365일)을 가요.
        private static void EnterJobMilitary(TownRig rig)
        {
            EnterAfterHighSchool(rig, "male");
            var admission = rig.Get<AdmissionSession>("_admissionSession");
            admission.ChooseTrack("science");
            admission.ContinueToPath();
            admission.SkipCollege();
            rig.Call("StartJobSearch");
            rig.Call("OnJobMilitary");
        }

        // 생존 게이지를 채우고 칸 하나를 첫 보기로(입원 칸이면 입원으로) 지나요.
        private static void PlaySchoolSlot(SchoolLifeSession school)
        {
            foreach (GaugeType type in GaugeTypes.Survival)
            {
                school.Gauges.Set(type, 100);
            }

            SlotStart slot = school.BeginSlot();
            if (slot.IsHospital)
            {
                school.ConfirmHospital();
                return;
            }

            school.Choose(slot.Affordable[0]);
        }

        // 끝난 판은 [처음으로] 뒤 시작 화면·다음 판의 학교 고르기에서도, 구경 중에도 저장하지 않아요 (S1·S4, Task 5a 리뷰 1).
        [Test]
        public void EndedLifeIsNotSaved()
        {
            using (TownRig rig = EndedRig())
            {
                Assert.That(CanSave(rig), Is.False, "마무리 화면");
                rig.Controller.ShowOnlyStart();
                Assert.That(CanSave(rig), Is.False, "[처음으로] 뒤 시작 화면");
                rig.Call("StartLife", "male");
                Assert.That(CanSave(rig), Is.False, "다음 판의 학교 고르기");
            }

            using (TownRig rig = EndedRig())
            {
                rig.Call("StartTour");
                Assert.That(CanSave(rig), Is.False, "구경");
            }
        }

        // 결산 뒤 이직 제안의 [면접 보기]로 연 시즌에 저장했으면, 켤 때 시즌을 닫고 제안을 다시 띄우지 않은 채 다음 칸을
        // 시작해요 (S12, 결정 428, Task 5a 리뷰 2).
        [Test]
        public void OfferedTransferSeasonClosedOnResume()
        {
            JobPlay jobs = JobPlay.HighSchoolOnly("female");
            using (TownRig saved = TownRig.WithPlay(jobs, OfferPendingWork(jobs)))
            {
                saved.Call("NextSlot");
                Assert.That(saved.Get<WorkCardPopup>("_workCard").gameObject.activeSelf, Is.True, "이직 제안");
                var current = saved.Get<WorkSession>("_work");
                int starting = HiringRules.StartingPay("D", jobs.Job.Education, jobs.Job.UniversityGrade);
                Assert.That(EndingFlowTests.Message(saved), Does.Contain("꿈틀소프트 D급") // 지금(E)보다 한 등급 위
                    .And.Contain($"연봉 {UiText.Number(current.MonthlyPay * 12L)}원")
                    .And.Contain($"{UiText.Number(current.PayAt(starting) * 12L)}원"), "게시판 49");
                saved.Call("OnOfferInterview"); // 정장을 살 수 있는 화면에 제안한 회사 한 곳이에요 (93차 결정 678)
                var pick = saved.Get<CompanyPickView>("_companyPick");
                Assert.That(pick.gameObject.activeSelf, Is.True);
                Assert.That(pick.GetComponentsInChildren<Transform>(true).Select(t => t.name),
                    Does.Contain("D").And.No.Member("C").And.No.Member("E"));
                saved.Call("OnCompanyApply", "D");
                Assert.That(saved.Get<QuizView>("_quiz").gameObject.activeSelf, Is.True);
                Assert.That(jobs.Job.Current.Company.Grade, Is.EqualTo("D"), "제안한 회사의 면접이에요");
                saved.Call("SaveLife");
                using (TownRig resumed = TownRig.Resumed(saved.Files))
                {
                    var work = resumed.Get<WorkSession>("_work");
                    Assert.That(resumed.Get<JobSearchSession>("_job").Phase, Is.EqualTo(JobPhase.Joined));
                    Assert.That(work.TransferOfferPending || work.CanSeekTransfer, Is.False, "올해는 이미 알아봤어요");
                    Assert.That(resumed.Get<WorkCardPopup>("_workCard").gameObject.activeSelf, Is.False);
                    Assert.That(resumed.Get<CompanyPickView>("_companyPick").gameObject.activeSelf, Is.False);
                    Assert.That(resumed.Grade.gameObject.activeSelf, Is.True, "마을");
                    Assert.That(resumed.Loop.Slot, Is.Not.Null, "다음 칸이 시작돼요");
                }
            }
        }

        private static bool CanSave(TownRig rig) => (bool)rig.Call("get_CanSaveLife");

        // 진행 중인 판을 조기 종료해 마무리 화면을 띄워요.
        private static TownRig EndedRig()
        {
            TownRig rig = TownRig.AtAcademy();
            Assert.That(CanSave(rig), Is.True, "진행 중인 판");
            EndEarly(rig);
            rig.Call("ShowFinal");
            return rig;
        }

        // 생존 게이지 둘이 한 칸에 0이 되는 학교 세션으로 바꿔 조기 종료한 판으로 만들어요 (MenuFlowTests와 같은 방법).
        internal static void EndEarly(TownRig rig)
        {
            PrototypeRulesData rules = TestData.Rules();
            var school = new SchoolLifeSession(
                TestTables.Uniform(0, new GaugeValues()), TestData.Schools(), rules, new FakeRandom());
            school.Start(2, "male", TestData.GeneralHigh);
            school.Gauges.Set(GaugeType.Stamina, 3);
            school.Gauges.Set(GaugeType.Mental, 2);
            school.Choose(school.BeginSlot().Affordable[0]);
            Assert.That(school.IsEarlyEnded, Is.True);
            rig.UseSchool(school, rules);
        }

        // 첫 승진 한 해짜리 사원이 해마다 시험 0점으로 누락해, 두 번째 누락 결산 뒤 이직 제안을 기다리는 직장이에요 (C9).
        private static WorkSession OfferPendingWork(JobPlay jobs)
        {
            WorkSession work = ExamYearWork(jobs);
            for (var year = 0; year < 10 && !work.TransferOfferPending; year++)
            {
                if (year > 0)
                {
                    PrepSlots(jobs);
                }

                if (work.ExamDue)
                {
                    work.RecordExam(0);
                }

                work.Settle();
            }

            Assert.That(work.TransferOfferPending, Is.True);
            return work;
        }

        // 첫 승진 한 해짜리 회사에 들어가 한 해를 마쳐 승진 시험을 기다리는 직장이에요.
        private static WorkSession ExamYearWork(JobPlay jobs, string grade = "E")
        {
            jobs.ReachSeason(Career.Office);
            Assert.That(jobs.ApplyAndDecide(grade, true).Hired, Is.True);
            WorkStart start = WorkStart.From(jobs.Job.ConfirmHire());
            start.FirstPromotionYears = 1;
            var work = new WorkSession(jobs.School, start, new LoanLedger());
            WorkFlow.Start(jobs.Job, work);
            PrepSlots(jobs);
            Assert.That(work.ExamDue, Is.True);
            return work;
        }

        // 한 해를 다닌 직장 칸 중간에 [이직 알아보기]로 이직 시즌을 열고 D급에 지원해 면접을 보는 중이에요.
        private static TownRig TransferApplied(JobPlay jobs)
        {
            WorkSession work = HiredWork(jobs);
            PrepSlots(jobs);
            work.Settle();
            TownRig rig = TownRig.WithPlay(jobs, work);
            rig.Call("NextSlot");
            rig.StepMap();
            rig.PassDay();
            rig.Call("OnSeekTransfer");
            rig.Call("OnCompanyApply", "D");
            Assert.That(jobs.Job.IsTransfer && jobs.Job.Phase == JobPhase.Season && jobs.Job.Current != null, Is.True);
            return rig;
        }

        private static void AnswerQuiz(TownRig rig, int count)
        {
            for (var i = 0; i < count; i++)
            {
                rig.Call("OnQuizAnswered", JobPresenter.CodingTitle, 0);
                rig.Call("OnQuizNext", JobPresenter.CodingTitle);
            }
        }

        private static void AnswerExam(TownRig rig, int count)
        {
            for (var i = 0; i < count; i++)
            {
                rig.Call("OnExamAnswered", 0);
                rig.Call("OnExamNext");
            }
        }

        private static string QuizHeader(TownRig rig)
        {
            var quiz = rig.Get<QuizView>("_quiz");
            Assert.That(quiz.gameObject.activeSelf, Is.True, "시험 화면");
            string header = $"{JobPresenter.CodingTitle} ";
            return quiz.GetComponentsInChildren<TMP_Text>(true).Select(t => t.text)
                .FirstOrDefault(t => t.StartsWith(header));
        }
    }

    /// <summary>
    /// 판을 저장하는 때, 기간 끝 동작, 꺼낸 사건 카드예요 (구현계획_저장 Task 5b, S3·S4·S6·S10·S13, 결정 382·383·428·429).
    /// 컨트롤러가 정해진 때(날마다·결정과 굴림 바로 뒤·백그라운드)에 스스로 저장해요. 그래서 이 테스트는 SaveLife를 직접
    /// 부르지 않고, 저장소에 쓴 세이브(saved_count와 다시 읽은 값)와 그 세이브로 켠 판을 봐요.
    /// </summary>
    public sealed partial class JobFlowTests
    {
        // 기간 날 100에 저장된 판을 켜면 기간이 이어지고, 끝나면 그 기간의 끝 동작이 한 번 불려요 (S6).
        [TestCase(SpanEnd.LeavePopup)]
        [TestCase(SpanEnd.Graduation)]
        [TestCase(SpanEnd.CareerPick)]
        [TestCase(SpanEnd.Join)]
        public void MidSpanResumesWithEnd(SpanEnd end)
        {
            using (TownRig saved = SpanRig(end))
            {
                SpanDays(saved, 100);
                Assert.That(saved.Get<SpanLoop>("_span").DayIndex, Is.EqualTo(100));
                using (TownRig resumed = TownRig.Resumed(saved.Files))
                {
                    AssertSameSpan(saved, resumed);
                    Assert.That(resumed.Get<SpanEnd>("_spanEnd"), Is.EqualTo(end));
                    int leaves = resumed.Get<UniversitySession>("_university").LeaveCount;
                    SpanDays(resumed, SpanLoop.DaysInSpan);
                    Assert.That(resumed.Get<SpanLoop>("_span"), Is.Null, "기간이 끝났어요");
                    ConfirmDischarge(resumed, end);
                    Assert.That(EndScreen(resumed, end).gameObject.activeSelf, Is.True, "끝 동작의 화면");
                    int added = end == SpanEnd.LeavePopup ? 1 : 0;
                    Assert.That(resumed.Get<UniversitySession>("_university").LeaveCount, Is.EqualTo(leaves + added));
                }
            }
        }

        // 꺼낸 사건 카드가 떠 있을 때 저장된 판을 켜면 마을 위에 같은 카드예요. 사건은 다시 나오지 않아요 (결정 429).
        [TestCase(WorkEventKind.ForcedOvertime)]
        [TestCase(WorkEventKind.DeadlineOvertime)]
        [TestCase(WorkEventKind.ServerOutage)]
        [TestCase(WorkEventKind.StockRumor)]
        public void ClaimedCardReshown(WorkEventKind kind)
        {
            using (TownRig saved = WorkingRig())
            {
                ShowEventBubble(saved, kind);
                Assert.That((bool)saved.Call("ClaimWorkEvent"), Is.True);
                string title = CardTitle(saved);
                Assert.That(title, Is.Not.Null, "카드가 떠 있어요");
                using (TownRig resumed = TownRig.Resumed(saved.Files))
                {
                    WorkEvents events = resumed.Get<WorkSession>("_work").Events;
                    Assert.That(CardTitle(resumed), Is.EqualTo(title), "같은 카드");
                    Assert.That(resumed.Grade.gameObject.activeSelf, Is.True, "마을 위에 떠요");
                    Assert.That(events.Active == null && events.Waiting == 0, Is.True, "사건이 다시 나오지 않아요");
                    Assert.That(resumed.Get<int>("_claimedEvent"), Is.EqualTo((int)kind));
                }
            }
        }

        // 마감 탭 연타 중에는 판을 저장하지 않아요. 그때 꺼졌으면 켤 때 마감 카드부터 다시예요 (S4·S13).
        [Test]
        public void DeadlineRushRestartsAtCard()
        {
            using (TownRig saved = WorkingRig())
            {
                ShowEventBubble(saved, WorkEventKind.DeadlineOvertime);
                saved.Call("ClaimWorkEvent");
                string title = CardTitle(saved);
                saved.Call("OnDeadlineStart", (InboxItem)null);
                Assert.That(CanSave(saved), Is.False, "탭 연타 중");
                saved.Call("OnApplicationPause", true);
                using (TownRig resumed = TownRig.Resumed(saved.Files))
                {
                    Assert.That(CardTitle(resumed), Is.EqualTo(title), "마감 카드부터");
                    Assert.That(resumed.Get<TapRushPopup>("_tapRush").gameObject.activeSelf, Is.False);
                }
            }
        }

        // 꺼낸 사건은 꺼낸 바로 뒤 저장하고, 카드를 처리한 뒤에는 비워 저장해요 (S3 ③·S13).
        [Test]
        public void CardClearedAfterResolve()
        {
            using (TownRig rig = WorkingRig())
            {
                ShowEventBubble(rig, WorkEventKind.ForcedOvertime);
                rig.Call("ClaimWorkEvent");
                Assert.That(SavedLife(rig).pending_events.claimed_kind, Is.EqualTo((int)WorkEventKind.ForcedOvertime));
                rig.Call("OnOvertimeDeclined", (InboxItem)null);
                Assert.That(CardTitle(rig), Is.Null, "카드를 닫았어요");
                Assert.That(SavedLife(rig).pending_events.claimed_kind, Is.EqualTo(-1), "처리한 뒤 비워 저장해요");
                Assert.That(rig.Get<int>("_claimedEvent"), Is.EqualTo(-1));
            }
        }

        // 백그라운드로 가면 판과 계정을 함께 저장해요. 안내 팝업의 이어 갈 동작이 남아 있으면 계정만이에요 (S3 ④·S4).
        [Test]
        public void PauseSavesLife()
        {
            using (TownRig rig = TownRig.AtAcademy())
            {
                long count = SavedCount(rig);
                rig.Call("OnApplicationPause", true);
                Assert.That(SavedCount(rig), Is.EqualTo(count + 1));
                Assert.That(SavedLife(rig).in_progress, Is.True);
                int day = SavedLife(rig).town.day_index;
                rig.Set("_afterPopup", (System.Action)(() => { }));
                PassDays(rig, 2);
                rig.Call("OnApplicationPause", true);
                Assert.That(SavedCount(rig), Is.EqualTo(count + 2), "계정은 저장해요");
                Assert.That(SavedLife(rig).town.day_index, Is.EqualTo(day), "판은 앞 저장 그대로예요");
            }
        }

        // 진로 성향을 고르면 바로 저장해요. 그 세이브로 켜면 1교시 앞이에요 (S3 ③, 게시판 14).
        [Test]
        public void SavedRightAfterRollsSuneung()
        {
            using (TownRig saved = TownRig.Build())
            {
                EnterAfterHighSchool(saved, "female");
                saved.Call("ShowTrackPick");
                long count = SavedCount(saved);
                PickFirstTrack(saved);
                Assert.That(SavedCount(saved), Is.GreaterThan(count));
                Assert.That(SavedLife(saved).education.admission.phase, Is.EqualTo((int)AdmissionPhase.Exam));
                using (TownRig resumed = TownRig.Resumed(saved.Files))
                {
                    string track = saved.Get<AdmissionSession>("_admissionSession").Track;
                    Assert.That(resumed.Get<AdmissionSession>("_admissionSession").Track, Is.EqualTo(track));
                    Assert.That(resumed.Get<SuneungPlayView>("_suneungPlay").gameObject.activeSelf, Is.True);
                }
            }
        }

        // 대학 지원 판정(OnApplied) 바로 뒤 저장해요. 켜면 같은 판정이에요 (붙었으면 입학 결과, 떨어졌으면 대학 고르기).
        [Test]
        public void SavedRightAfterRollsApply()
        {
            using (TownRig saved = TownRig.Build())
            {
                EnterAfterHighSchool(saved, "female");
                var admission = saved.Get<AdmissionSession>("_admissionSession");
                admission.ChooseTrack("science");
                admission.ContinueToPath();
                MajorOption option = admission.MajorOptions()[0];
                long count = SavedCount(saved);
                saved.Call("OnApplied", admission.Apply(option.Universities[0].id, option.Major.id));
                Assert.That(SavedCount(saved), Is.EqualTo(count + 1));
                using (TownRig resumed = TownRig.Resumed(saved.Files))
                {
                    var again = resumed.Get<AdmissionSession>("_admissionSession");
                    Assert.That(again.Phase, Is.EqualTo(admission.Phase));
                    Assert.That(again.EnrolledUniversityId, Is.EqualTo(admission.EnrolledUniversityId));
                }
            }
        }

        // 면접 마지막 답 뒤 채용 판정을 바로 저장해요. 켜면 같은 합격이고 입사 화면이에요.
        [Test]
        public void SavedRightAfterRollsHire()
        {
            JobPlay jobs = JobPlay.HighSchoolOnly("female");
            jobs.ReachSeason(Career.Office);
            using (TownRig saved = TownRig.WithPlay(jobs))
            {
                saved.Call("OnCompanyApply", "E");
                AnswerInterviewRight(saved, jobs.Job.Current);
                Assert.That(jobs.Job.Phase, Is.EqualTo(JobPhase.Hired));
                Assert.That(SavedLife(saved).job.phase, Is.EqualTo((int)JobPhase.Hired), "판정 바로 뒤 저장해요");
                using (TownRig resumed = TownRig.Resumed(saved.Files))
                {
                    Assert.That(resumed.Get<JobSearchSession>("_job").Hire.CompanyGrade, Is.EqualTo("E"));
                    Assert.That(resumed.Get<HireView>("_hire").gameObject.activeSelf, Is.True, "입사 화면");
                }
            }
        }

        // 코딩 테스트는 문항마다 답 바로 뒤 저장해요 (결정 386). 켜면 다음 문항이에요.
        [Test]
        public void SavedRightAfterRollsCodingAnswer()
        {
            JobPlay jobs = JobPlay.HighSchoolOnly("female");
            jobs.ReachSeason(Career.Developer);
            using (TownRig saved = TownRig.WithPlay(jobs))
            {
                saved.Call("OnCompanyApply", "E");
                long count = SavedCount(saved);
                AnswerQuiz(saved, 4);
                Assert.That(SavedCount(saved), Is.EqualTo(count + 4), "문항마다 저장해요");
                using (TownRig resumed = TownRig.Resumed(saved.Files))
                {
                    Assert.That(resumed.Get<JobSearchSession>("_job").Current.CodingTest.Index, Is.EqualTo(4));
                }
            }
        }

        // 승진 시험도 문항마다 저장하고, 마지막 답 뒤 점수(RecordExam)도 바로 저장해요.
        [Test]
        public void SavedRightAfterRollsExam()
        {
            JobPlay jobs = JobPlay.HighSchoolOnly("female");
            using (TownRig saved = TownRig.WithPlay(jobs, ExamYearWork(jobs)))
            {
                saved.Call("NextSlot"); // 승진 시험 안내 카드
                saved.Call("StartExam");
                long count = SavedCount(saved);
                int total = saved.Get<InterviewSession>("_examRun").Items.Count;
                AnswerExam(saved, total);
                Assert.That(SavedCount(saved), Is.EqualTo(count + total + 1), "문항마다, 그리고 점수 뒤");
                var work = saved.Get<WorkSession>("_work");
                Assert.That(SavedLife(saved).career.exam_taken, Is.True);
                using (TownRig resumed = TownRig.Resumed(saved.Files))
                {
                    Assert.That(resumed.Get<WorkSession>("_work").ExamScore, Is.EqualTo(work.ExamScore));
                }
            }
        }

        // 칸에서 하루가 지날 때마다 한 번 저장해요. 밤에도 날이 지나면 저장해요 (S3 ①, 결정 383).
        [Test]
        public void DailySave()
        {
            using (TownRig rig = TownRig.AtAcademy())
            {
                long count = SavedCount(rig);
                PassDays(rig, 3);
                Assert.That(SavedCount(rig), Is.EqualTo(count + 3), "하루마다 한 번");
                Assert.That(SavedLife(rig).town.day_index, Is.EqualTo(rig.Loop.DayIndex));
                rig.PassDaysUntil(() => rig.Loop.Asleep);
                count = SavedCount(rig);
                rig.PassDay();
                Assert.That(SavedCount(rig), Is.EqualTo(count + 1), "밤에도");
            }
        }

        // 엔딩·조기 종료 화면에서 판을 비워 저장해요. 다시 켜면 [다음 인생] 카드예요 (S10, 구현계획_엔딩대물림 G14).
        [Test]
        public void ClearOnFinal()
        {
            using (TownRig rig = TownRig.AtAcademy())
            {
                Assert.That(SavedLife(rig).in_progress, Is.True, "칸을 시작하면 저장해요");
                EndEarly(rig);
                rig.Call("ShowFinal");
                Assert.That(SavedLife(rig).in_progress, Is.False);
                using (TownRig again = TownRig.Build(rig.Files))
                {
                    Assert.That(again.Get<StartView>("_start").gameObject.activeSelf, Is.False, "시작 화면이 아니에요");
                    Assert.That(again.Get<WorkCardPopup>("_workCard").gameObject.activeSelf, Is.True, "[다음 인생]");
                }
            }
        }

        // [이직 알아보기] 직후 저장해요. 그 세이브로 켜면 시즌을 닫고 올해는 다시 알아볼 수 없어요 (S12, 결정 428).
        [Test]
        public void TransferStartSaved()
        {
            JobPlay jobs = JobPlay.HighSchoolOnly("female");
            WorkSession work = HiredWork(jobs);
            PrepSlots(jobs);
            work.Settle();
            using (TownRig saved = TownRig.WithPlay(jobs, work))
            {
                saved.Call("NextSlot");
                saved.StepMap();
                saved.PassDay();
                long count = SavedCount(saved);
                saved.Call("OnSeekTransfer");
                Assert.That(SavedCount(saved), Is.EqualTo(count + 1), "이직 시즌을 연 직후");
                using (TownRig resumed = TownRig.Resumed(saved.Files))
                {
                    Assert.That(resumed.Get<WorkSession>("_work").CanSeekTransfer, Is.False, "올해는 이미 알아봤어요");
                    Assert.That(resumed.Get<JobSearchSession>("_job").Phase, Is.EqualTo(JobPhase.Joined));
                }
            }
        }

        // 해를 마쳐 받은 코인은 판(코인을 준 해)과 함께 저장해요. 따로 쓰면 켤 때 같은 해 코인을 또 받아요.
        [Test]
        public void YearCoinsSavedWithLife()
        {
            using (TownRig rig = TownRig.Build())
            {
                EnterAfterHighSchool(rig, "female");
                rig.Call("RefreshTown");
                GameSaveStore reloaded = rig.Reload();
                Assert.That(reloaded.Data.life.life_coins.paid_years, Is.EqualTo(3), "고교 3년");
                Assert.That(reloaded.Data.account.closet.coins, Is.EqualTo(rig.Get<Closet>("_closet").Coins));
                Assert.That(reloaded.Data.account.closet.coins, Is.GreaterThan(0));
            }
        }

        // 백업에서 불러온 판을 이어 하면 저장 안내 카드를 마을 위에 한 번 띄워요 (결정 426).
        [Test]
        public void ResumeShowsSaveNotice()
        {
            using (TownRig saved = TownRig.AtAcademy())
            {
                PassDays(saved, 2);
                saved.Files.Corrupt(SaveSystem.MainFile);
                using (TownRig resumed = TownRig.Build(saved.Files))
                {
                    Assert.That(resumed.Saves.Status, Is.EqualTo(SaveLoadStatus.RecoveredFromBackup));
                    Assert.That(resumed.Grade.gameObject.activeSelf, Is.True, "백업의 판을 이어 해요");
                    Assert.That(CardTitle(resumed), Is.EqualTo("저장 안내"));
                }
            }
        }

        private static long SavedCount(TownRig rig) => rig.Reload().Data.header.saved_count;

        private static LifeData SavedLife(TownRig rig) => rig.Reload().Data.life;

        private static string CardTitle(TownRig rig)
        {
            var popup = rig.Get<WorkCardPopup>("_workCard");
            return popup.gameObject.activeSelf ? popup.GetComponentsInChildren<TMP_Text>()[0].text : null;
        }

        // 병역의 끝은 전역 카드를 먼저 확인해요 (게시판 71). 휴학 병역은 휴학 안내가 곧 전역 카드라 건너뛰어요.
        private static void ConfirmDischarge(TownRig rig, SpanEnd end)
        {
            if (end != SpanEnd.LeavePopup)
            {
                rig.Call("OnPopupConfirmed");
            }
        }

        // 기간의 날을 한 프레임에 그만큼 지나요 (배속을 잠깐 올림). 끝까지 가면 끝 동작까지 불려요.
        private static void SpanDays(TownRig rig, int days)
        {
            var span = rig.Get<SpanLoop>("_span");
            float speed = span.Speed;
            int target = System.Math.Min(span.DayIndex + days, SpanLoop.DaysInSpan);
            float remaining = target * GameCalendar.DaySeconds - span.Elapsed;
            span.Speed = System.Math.Max(remaining, 1e-3f) / TownLoop.MaxStep * 1.0001f;
            rig.Frame(TownLoop.MaxStep);
            span.Speed = speed;
        }

        // 끝 동작이 띄우는 화면: 휴학 안내 팝업, 졸업, 진로 고르기, 입사예요.
        private static ScreenView EndScreen(TownRig rig, SpanEnd end)
        {
            string field = end == SpanEnd.LeavePopup ? "_familyEvent"
                : end == SpanEnd.Graduation ? "_graduation"
                : end == SpanEnd.CareerPick ? "_careerPick" : "_hire";
            return rig.Get<ScreenView>(field);
        }

        // 그 끝 동작으로 가는 기간을 실제 흐름으로 시작한 판이에요.
        private static TownRig SpanRig(SpanEnd end)
        {
            switch (end)
            {
                case SpanEnd.LeavePopup:
                    return LeaveRig();
                case SpanEnd.Graduation:
                    return GraduateMilitaryRig();
                case SpanEnd.CareerPick:
                    TownRig rig = TownRig.Build();
                    EnterJobMilitary(rig);
                    return rig;
                default:
                    return HireMilitaryRig();
            }
        }

        [Test] // 알바 휴학 도중에 켜도 한 해 뒤 같은 돈을 받고 경력으로 남아요 (게시판 23)
        public void PartTimeLeaveResumesMidYear()
        {
            using (TownRig whole = AfterLeaveRig())
            using (TownRig saved = LeaveRig())
            {
                SpanDays(saved, 100);
                saved.Call("SaveLife");
                using (TownRig resumed = TownRig.Resumed(saved.Files))
                {
                    SpanDays(resumed, SpanLoop.DaysInSpan - 100);
                    resumed.Call("OnPopupConfirmed");
                    Assert.That(resumed.Session.Money, Is.EqualTo(whole.Session.Money));
                    Assert.That(resumed.Get<UniversitySession>("_university").PartTimeYearTaken, Is.True);
                }
            }
        }

        // 대학 첫 해의 휴학 제안에서 아르바이트 휴학을 골라요.
        private static TownRig LeaveRig()
        {
            TownRig rig = TownRig.Build();
            EnterUniversity(rig, "female");
            rig.Call("OnLeaveTaken", LeaveKind.PartTimeYear);
            return rig;
        }

        // 남자가 대학을 마치고 졸업 화면에서 병역을 가요.
        private static TownRig GraduateMilitaryRig()
        {
            TownRig rig = TownRig.Build();
            EnterUniversity(rig, "male");
            Graduate(rig);
            rig.Call("OnServeMilitary");
            return rig;
        }

        // 고졸 남자가 회사에 붙었는데 병역이 남아, 병역 안내를 확인하고 병역 한 해를 시작해요.
        private static TownRig HireMilitaryRig()
        {
            JobPlay jobs = JobPlay.HighSchoolOnly("male");
            jobs.ReachSeason(Career.Office);
            Assert.That(jobs.ApplyAndDecide("E", true).Hired, Is.True);
            TownRig rig = TownRig.WithPlay(jobs);
            rig.Call("ShowJoin"); // 병역 필요 안내
            rig.Call("OnPopupConfirmed");
            Assert.That(rig.Get<SpanLoop>("_span"), Is.Not.Null, "합격 뒤 병역");
            return rig;
        }

        // 고교를 마친 판이 수능을 보고 첫 대학에 붙어 2학년을 앞둬요 (휴학 제안 화면, 첫해에는 안 물어요). 입시 굴림은 정해 둬요.
        private static void EnterUniversity(TownRig rig, string gender)
        {
            rig.Set("_random", new FakeRandom(0.0));
            EnterAfterHighSchool(rig, gender);
            var admission = rig.Get<AdmissionSession>("_admissionSession");
            admission.ChooseTrack("science");
            admission.ContinueToPath();
            MajorOption option = admission.MajorOptions()[0];
            Assert.That(admission.Apply(option.Universities[0].id, option.Major.id).Admitted, Is.True);
            rig.Call("OnEnrollNext");
            for (int i = 0; i < GameCalendar.SlotsPerYear; i++)
            {
                rig.Session.PassRetiredSlot();
            }

            rig.Set("_locked", false);
            rig.Call("NextSlot");
            Assert.That(rig.Get<LeavePickView>("_leavePick").gameObject.activeSelf, Is.True, "휴학 제안");
        }

        // 직장에 다니는 판을 다음 날 켜면 "출근 도장"이에요. 판을 되살린 뒤에 글자를 만들어요 (게시판 83-7).
        [Test]
        public void LaunchStampAtWorkSaysCommute()
        {
            using (TownRig saved = WorkingRig())
            {
                saved.Call("OnApplicationPause", true);
                var clock = new FakeClock { Today = TownRig.DefaultDay.AddDays(1), UtcNow = TownRig.DefaultDay };
                using (TownRig rig = TownRig.Build(saved.Files, clock))
                {
                    Assert.That(rig.Get<string>("_attendanceNews"), Is.EqualTo("출근 도장 · 환생석 +1 (2일째)"));
                }
            }
        }

        // 취준 해에는 학교도 직장도 아니라서 "출석 도장"이에요 (게시판 83-7).
        [Test]
        public void StampWhileJobSeekingIsNeutral()
        {
            JobPlay jobs = JobPlay.HighSchoolOnly("female");
            jobs.Job.ChooseCareer(Career.Office);
            using (TownRig rig = TownRig.WithPlay(jobs))
            {
                rig.Get<FakeClock>("_clock").Today = TownRig.DefaultDay.AddDays(1);
                rig.Call("OnApplicationPause", false);
                Assert.That(rig.Get<string>("_attendanceNews"), Is.EqualTo("출석 도장 · 환생석 +1 (2일째)"));
            }
        }

        // 번아웃으로 쉬는 칸은 진행 줄과 결과 화면이 "입원"이 아니라 "휴직"이에요 (게시판 83-1).
        [Test]
        public void BurnoutLeaveIsNotCalledHospital()
        {
            WorkPlay play = WorkPlay.Begin();
            play.TiredSlots(WorkRules.BurnoutSlots);
            play.Work.Events.Clear();
            var finance = new FinanceSession(play.School, new FakeRandom(Enumerable.Repeat(0.5, 21).ToArray()));
            using (TownRig rig = TownRig.AtYearEnd(play, finance))
            {
                rig.Call("OnYearEndConfirmed");
                Assert.That(play.Work.PendingLeave, Is.EqualTo(LeaveCause.Burnout));
                rig.Call("OnHospitalConfirmed");
                Assert.That(rig.Get<string>("_resultCategory"), Is.EqualTo("leave"));
                rig.StepMap();
                rig.Refill();
                rig.PassDaysUntil(() => rig.Loop.Slot == null);
                string[] texts = rig.Get<ResultView>("_result").GetComponentsInChildren<TMP_Text>()
                    .Select(text => text.text).ToArray();
                Assert.That(texts, Does.Contain("휴직").And.No.Member("입원"));
                Assert.That(rig.Get<ResultView>("_result").GetComponentsInChildren<UnityEngine.UI.Image>()
                    .Select(image => image.sprite), Does.Contain(PixelIcons.Category(UiText.LeaveKey))); // 게시판 42
            }
        }

        // 쓰러진 칸은 그대로 "입원"이에요 (게시판 83-1).
        [Test]
        public void CollapseLeaveIsStillHospital()
        {
            using (TownRig rig = HiredRig(scheduleLeave: true))
            {
                rig.Call("OnHospitalConfirmed");
                Assert.That(rig.Get<string>("_resultCategory"), Is.EqualTo("hospital"));
            }
        }

        // 졸업 때의 "솔로"가 아니라 지금 가족을 마무리 화면에 적어요 (게시판 68).
        [Test]
        public void FinalSaysTheFamilyOfToday()
        {
            using (TownRig rig = TownRig.Build())
            {
                EnterUniversity(rig, "female");
                Graduate(rig);
                rig.Call("ShowFinal");
                Assert.That(EndingFlowTests.FinalTexts(rig), Does.Contain("전공 ").And.Not.Contain("솔로"));
                Assert.That(EndingFlowTests.FinalTexts(rig).Split('\n'), Does.Contain("미혼"));
            }

            using (TownRig rig = MarriedRig(30, child: true))
            {
                rig.Call("ShowFinal");
                Assert.That(EndingFlowTests.FinalTexts(rig).Split('\n'), Does.Contain("결혼 · 자녀 1명"));
            }
        }

        // 대학을 학교 세션에서 바로 마쳐요 (휴학은 거절, 등록금은 대출). 마을 칸은 시작하지 않아요.
        private static void Graduate(TownRig rig)
        {
            var university = rig.Get<UniversitySession>("_university");
            for (var i = 0; i < 4 * GameCalendar.SlotsPerYear && !university.IsGraduated; i++)
            {
                DrainCampus(university);
                PlaySchoolSlot(rig.Session);
            }

            Assert.That(university.IsGraduated, Is.True);
        }

        private static void DrainCampus(UniversitySession university)
        {
            for (CampusStep step = university.NextStep(); step != CampusStep.None; step = university.NextStep())
            {
                if (step == CampusStep.LeaveOffer)
                {
                    university.DeclineLeave();
                }
                else
                {
                    university.SettleTerm(true, false);
                }
            }
        }

        // 고졸로 E급 회사에 들어가 첫 직장 칸에 있는 판이에요. 돈 세션은 소문이 있는 해(폭락 아님)로 다시 붙여요.
        // 메뉴를 연 채로 날이 지나면 넣은 돈이 저장돼요. 닫지 않고 화면이 바뀌어도 남아요 (E-10).
        [Test]
        public void MoneyMovedInTheOpenMenuIsSavedAsDaysPass()
        {
            using (TownRig rig = WorkingRig())
            {
                rig.Session.AddMoney(1_000_000);
                rig.Call("OpenMoneyMenu", MoneyTab.Saving);
                Assert.That(rig.Get<MoneyMenuView>("_moneyMenu").gameObject.activeSelf, Is.True);
                rig.Call("OnMoneyPut", 100_000L);
                rig.PassDaysUntil(() => rig.Saves.Data.life.finance.deposit.balance >= 100_000);
            }
        }

        // [돈] 메뉴를 보는 동안 시간은 흘러도, 밀린 가족 카드는 날보다 먼저예요 (E-10).
        [Test]
        public void DueFamilyCardComesUpOverTheMoneyMenu()
        {
            using (TownRig rig = WorkingRig())
            {
                rig.Call("OpenMoneyMenu", MoneyTab.Saving);
                rig.Set("_loveNote", FamilyNote.Met);
                rig.Call("Update");
                Assert.That(CardTitle(rig), Is.Not.Null);
            }
        }

        // [돈] 메뉴의 주식 사고팔기는 확인 카드를 거쳐요. 그 카드에서만 시간이 멈춰요 (E-10).
        [Test]
        public void StockTradesAskFirst()
        {
            using (TownRig rig = WorkingRig())
            {
                rig.Session.AddMoney(1_000_000);
                rig.Call("OpenMoneyMenu", MoneyTab.Stock);
                var finance = rig.Get<FinanceSession>("_finance");
                Assert.That((bool)rig.Call("TimeRuns"), Is.True, "메뉴를 보는 동안은 흘러요");
                rig.Set("_locked", false);
                MoneyFlowTests.ClickMenu(rig, "10만 사기");
                Assert.That(finance.Market.Shares(0), Is.EqualTo(0));
                Assert.That((bool)rig.Call("TimeRuns"), Is.False);
                EndingFlowTests.Click(rig, "사기");
                int shares = finance.Market.Shares(0);
                Assert.That(shares, Is.GreaterThan(0));
                rig.Set("_locked", false);
                MoneyFlowTests.ClickMenu(rig, "모두 팔기");
                Assert.That(finance.Market.Shares(0), Is.EqualTo(shares));
                EndingFlowTests.Click(rig, "팔기");
                Assert.That(finance.Market.Shares(0), Is.EqualTo(0));
            }
        }

        // 고르는 중에 앱을 내려도 꺼 둔 시간은 흘러요. 핸드폰과 확인 카드를 접고 진행해요 (결정 586, E-10).
        [Test]
        public void OfflineTimePassesWhileReplying()
        {
            using (TownRig rig = TownRig.AtAcademy())
            {
                var phone = rig.Get<Phone>("_phone");
                for (int i = 0; i < Phone.MessageGap; i++)
                {
                    phone.PassDay(PhoneStage.High, false, false);
                }

                rig.Call("ShowPhone", PhoneApp.Messenger);
                int day = rig.Loop.DayIndex;
                BackgroundFor(rig, (long)(3 * GameCalendar.DaySeconds * 1000f));
                Assert.That(rig.Loop.DayIndex, Is.GreaterThan(day));
                Assert.That(rig.Get<PhoneView>("_phoneView").IsOpen, Is.False);
            }
        }

        [Test]
        public void OfflineTimePassesWhileAConfirmCardIsUp()
        {
            using (TownRig rig = WorkingRig())
            {
                rig.Call("OnMoneyJoin", 100_000);
                Assert.That(CardTitle(rig), Is.EqualTo("적금"));
                int day = rig.Loop.DayIndex;
                BackgroundFor(rig, (long)(3 * GameCalendar.DaySeconds * 1000f));
                Assert.That(rig.Loop.DayIndex, Is.GreaterThan(day));
                Assert.That(CardTitle(rig), Is.Not.EqualTo("적금"));
            }
        }

        // 핸드폰을 연 동안에는 뒤의 장소 단추가 안 눌려요 (게시판 3-5).
        [Test]
        public void PlaceButtonsBehindThePhoneIgnoreTaps()
        {
            using (TownRig rig = WorkingRig())
            {
                rig.Call("ShowPhone", PhoneApp.Home);
                rig.Call("OnPlaceTapped", Place.Playground);
                Assert.That(CardTitle(rig), Is.Null);
                rig.Get<PhoneView>("_phoneView").Close();
                rig.Call("OnPlaceTapped", Place.Playground);
                Assert.That(CardTitle(rig), Is.Not.Null, "닫으면 [취미]가 열려요");
            }
        }

        // [돈]을 열면 핸드폰을 접어요. 가려진 동안 온 글이 읽음이 되지 않아요 (게시판 3-5).
        [Test]
        public void MoneyMenuFoldsThePhone()
        {
            using (TownRig rig = WorkingRig())
            {
                rig.Call("ShowPhone", PhoneApp.Messenger);
                rig.Call("OpenMoneyMenu", MoneyTab.Saving);
                rig.Call("Update");
                Assert.That(rig.Get<PhoneView>("_phoneView").IsOpen, Is.False);
            }
        }

        // 직장 사건 말풍선에 가려진 동안에는 능력치 말풍선의 시간이 멈춰요 (결정 580).
        [Test]
        public void CoveredAbilityBubbleWaits()
        {
            using (TownRig rig = WorkingRig())
            {
                ShowEventBubble(rig, WorkEventKind.ForcedOvertime);
                SchoolEventFlowTests.ShowAbilityBubble(rig);
                float left = rig.Loop.Bubble.Remaining;
                rig.Frame(TownLoop.MaxStep);
                Assert.That(rig.Loop.Bubble.Remaining, Is.EqualTo(left));
                rig.Get<WorkSession>("_work").Events.Clear();
                rig.Frame(TownLoop.MaxStep);
                Assert.That(rig.Loop.Bubble.Remaining, Is.LessThan(left), "안 가려지면 흘러요");
            }
        }

        private static TownRig WorkingRig()
        {
            TownRig rig = HiredRig();
            rig.Call("OnMovePicked", HomeStage.Parents); // 첫 입사 이사 카드를 닫아요 (본가에 남기)
            double[] draws = Enumerable.Repeat(0.5, 21).ToArray();
            var finance = new FinanceSession(rig.Session, new FakeRandom(draws));
            finance.Housing.AskMove(); // 다시 붙인 돈 세션도 이사를 물은 판이에요
            rig.Call("AttachFinance", finance);
            return rig;
        }

        // 고졸로 E급 회사에 들어가 [첫 출근하기]를 누른 판이에요: 첫 입사 이사 카드가 떠 있어요 (구현계획_주거 H7).
        private static TownRig HiredRig(bool scheduleLeave = false)
        {
            JobPlay jobs = JobPlay.HighSchoolOnly("female");
            jobs.ReachSeason(Career.Office);
            Assert.That(jobs.ApplyAndDecide("E", true).Hired, Is.True);
            if (scheduleLeave)
            {
                jobs.School.ScheduleLeave(); // 첫 직장 칸이 입원 칸이에요 (취준 마지막 칸에 게이지가 0이 된 것과 같아요)
            }

            TownRig rig = TownRig.WithPlay(jobs);
            rig.Call("ShowJoin");
            rig.Call("StartWork");
            if (!scheduleLeave)
            {
                rig.StepMap();
            }

            return rig;
        }

        // 그 종류의 사건 말풍선 하나만 떠 있게 해요 (다른 일정·줄은 비움).
        private static void ShowEventBubble(TownRig rig, WorkEventKind kind)
        {
            WorkEvents events = rig.Get<WorkSession>("_work").Events;
            events.Clear();
            events.Restore(new WorkEventsSaveData
            {
                has_active = true, active_kind = (int)kind, active_remaining = WorkEvents.LifeSeconds,
            });
        }

        // 진로 성향 카드 가운데 첫 카드를 눌러요 (OnTrackPicked는 이름이 같은 메서드가 둘이라 반사로 부를 수 없어요).
        private static void PickFirstTrack(TownRig rig)
        {
            rig.Set("_locked", false);
            Transform list = rig.Get<TrackPickView>("_trackPick").GetComponentsInChildren<Transform>(true)
                .First(t => t.name == "Tracks");
            list.GetComponentInChildren<Button>().onClick.Invoke();
        }

        // 면접 문항에 모두 맞는 답(성향 문항은 회사 성향)을 컨트롤러로 골라요.
        private static void AnswerInterviewRight(TownRig rig, JobApplication app)
        {
            string title = JobPresenter.InterviewTitle(app.Company);
            while (!app.Interview.Done)
            {
                rig.Call("OnQuizAnswered", title, RightPick(app.Interview.Current, app.Company.Style));
                rig.Call("OnQuizNext", title);
            }
        }

        private static int RightPick(QuizItem item, string style)
        {
            for (var i = 0; i < item.Options.Count; i++)
            {
                if (item.IsStyle ? item.Styles[i] == style : i == item.AnswerIndex)
                {
                    return i;
                }
            }

            return 0;
        }
    }

    // Task 5b 리뷰 수정: 이어 하기 첫 화면이 저장한 뒤 오류가 나도 판을 버리고, 재입사 옮김 카드에서 꺼져도 이어져요.
    public sealed partial class JobFlowTests
    {
        // 이어 하기 첫 화면이 판을 저장(해 코인)한 뒤 오류가 나면, 저장으로 바뀐 지금 판을 버려요 (S9).
        [Test]
        public void ResumeErrorAfterSaveDropsLife()
        {
            using (TownRig saved = TownRig.Build())
            {
                EnterAfterHighSchool(saved, "female");
                saved.Get<AdmissionSession>("_admissionSession").ChooseTrack("science");
                saved.Call("SaveLife");
                saved.Saves.Data.life.life_coins.paid_years = 2; // 켜면 고3 코인을 주며 저장해요
                Assert.That(saved.Saves.Commit(), Is.True);
                using (TownRig resumed = TownRig.Build())
                {
                    resumed.Set("_saves", TownRig.NewSaves(saved.Files, true));
                    LifeData before = resumed.Saves.Data.life;
                    BreakExamResultView(resumed); // 코인 저장 뒤 첫 화면(수능 결과)에서 오류가 나게 해요
                    Assert.That((bool)resumed.Call("TryResumeLife"), Is.False);
                    Assert.That(resumed.Saves.Data.life, Is.Not.SameAs(before), "첫 화면이 판을 저장했어요");
                    Assert.That(saved.Reload().Data.life.in_progress, Is.False, "저장으로 바뀐 판도 버렸어요");
                }
            }
        }

        // 재입사 옮김 카드에서 저장한 뒤([확인] 전) 꺼져도, 켜면 새 회사로 직장 칸이 이어져요 (S12: _afterTransfer는 안 남김).
        [Test]
        public void ResumeAfterRejoinMoveCard()
        {
            JobPlay jobs = RejoinHiredPlay(out WorkSession work);
            using (TownRig saved = TownRig.WithPlay(jobs, work))
            {
                saved.Call("OnRejoinHired");
                Assert.That(CardTitle(saved), Is.Not.Empty, "옮김 카드");
                using (TownRig resumed = TownRig.Resumed(saved.Files))
                {
                    var again = resumed.Get<WorkSession>("_work");
                    Assert.That(resumed.Get<JobSearchSession>("_job").Phase, Is.EqualTo(JobPhase.Joined));
                    Assert.That(again.Resigned, Is.False);
                    Assert.That(again.CompanyGrade, Is.EqualTo("E"));
                    Assert.That(resumed.Loop.Slot, Is.Not.Null, "다음 직장 칸을 시작했어요 (StageStep → NextSlot)");
                    Assert.That(resumed.Grade.gameObject.activeSelf, Is.True);
                    string date = resumed.Loop.DateText;
                    resumed.StepMap();
                    resumed.PassDay();
                    Assert.That(resumed.Loop.DateText, Is.Not.EqualTo(date), "날짜가 흘러요");
                }
            }
        }

        // 수능 결과 화면의 점수 글자를 비워 Bind에서 오류가 나게 해요 (시작 화면으로 돌아가는 데는 쓰지 않는 화면).
        private static void BreakExamResultView(TownRig rig)
        {
            var view = rig.Get<ExamResultView>("_examResult");
            FieldInfo score = typeof(ExamResultView).GetField("_score", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(score, Is.Not.Null);
            score.SetValue(view, null);
        }

        // 사직서를 내고 결산한 뒤 취준 해에 E급에 다시 합격한 판이에요 (재입사 직전).
        private static JobPlay RejoinHiredPlay(out WorkSession work)
        {
            JobPlay jobs = JobPlay.HighSchoolOnly("female");
            work = HiredWork(jobs);
            work.Events.Clear();
            work.RequestResign();
            PrepSlots(jobs);
            Assert.That(work.Settle().Resigned, Is.True);
            jobs.Job.Rejoin(work.TotalYears);
            jobs.ReachSeason(Career.Office);
            Assert.That(jobs.ApplyAndDecide("E", true).Hired, Is.True);
            return jobs;
        }
    }

    // 최종 리뷰 수정: 새 판·버린 판(BuildSessions) 뒤에는 앞 판의 안내 팝업·이직 시즌 동작이 남지 않아요.
    public sealed partial class JobFlowTests
    {
        // 남은 _afterPopup은 새 판의 저장을 막고(CanSaveLife) 다음 팝업 [확인]에서 앞 판의 동작을 돌려요.
        [Test]
        public void BuildSessionsClearsLeftoverActions()
        {
            using (TownRig rig = TownRig.Build())
            {
                rig.Set("_afterPopup", (System.Action)(() => { }));
                rig.Set("_afterTransfer", (System.Action)(() => { }));
                rig.Call("BuildSessions");
                Assert.That(rig.Get<System.Action>("_afterPopup"), Is.Null, "안내 팝업 동작을 비워요");
                Assert.That(rig.Get<System.Action>("_afterTransfer"), Is.Null, "이직 시즌 동작을 비워요");
            }
        }
    }

    // 묶음 A 끝 (구현계획_주거 Task 6): 첫 입사 이사 카드, 이어 하기, 이사 뒤 저장.
    public sealed partial class JobFlowTests
    {
        private const string MoveTitle = "독립할까요?";

        // 카드의 그 글자 버튼을 눌러요. 입력 잠금(0.4초)은 시계를 앞으로 돌려 풀어요.
        private static void ClickCard(TownRig rig, string label)
        {
            var popup = rig.Get<WorkCardPopup>("_workCard");
            popup.Clock = () => s_cardNow += 10f;
            rig.Set("_locked", false);
            ClayButton button = popup.GetComponentsInChildren<ClayButton>()
                .First(b => b.GetComponentInChildren<TMP_Text>().text == label);
            button.GetComponentInChildren<Button>().onClick.Invoke();
        }

        private static float s_cardNow = 2e6f;

        // 보이는 카드 버튼 글자들이에요.
        private static string[] CardButtons(TownRig rig) => rig.Get<WorkCardPopup>("_workCard")
            .GetComponentsInChildren<ClayButton>().Select(b => b.GetComponentInChildren<TMP_Text>().text).ToArray();

        // 첫 출근하면 이사 카드가 떠서 날짜·돈이 흐르지 않아요.
        [Test]
        public void MoveCardAtFirstHire()
        {
            using (TownRig rig = HiredRig())
            {
                Assert.That(CardTitle(rig), Is.EqualTo(MoveTitle));
                string date = rig.Loop.DateText;
                long money = rig.Session.Money;
                Assert.That(rig.Get<FinanceSession>("_finance").Housing.MoveAsked, Is.False);
                for (var i = 0; i < 3; i++)
                {
                    if ((bool)rig.Call("TimeRuns")) // Update와 같은 문: 시간이 흐를 때만 한 프레임
                    {
                        rig.PassDay();
                    }
                }

                Assert.That((bool)rig.Call("TimeRuns"), Is.False, "카드가 떠 있으면 시간이 멈춰요");
                Assert.That(rig.Loop.DateText, Is.EqualTo(date));
                Assert.That(rig.Session.Money, Is.EqualTo(money));
            }
        }

        // [원룸 구하기]: 원룸으로 옮기고, 물은 것으로 적고, 카드를 닫고, 저장해요.
        [Test]
        public void PickOneRoomMoves()
        {
            using (TownRig rig = HiredRig())
            {
                long count = SavedCount(rig);
                ClickCard(rig, "원룸 구하기");
                HousingLedger housing = rig.Get<FinanceSession>("_finance").Housing;
                Assert.That(housing.Stage, Is.EqualTo(HomeStage.OneRoom));
                Assert.That(housing.MoveAsked, Is.True);
                Assert.That(CardTitle(rig), Is.Null, "카드가 닫혀요");
                Assert.That((bool)rig.Call("TimeRuns"), Is.True);
                Assert.That(SavedCount(rig), Is.GreaterThan(count), "저장해요");
                Assert.That(SavedLife(rig).housing.stage, Is.EqualTo((int)HomeStage.OneRoom));
            }
        }

        // 고른 집이 마을에 바로 보이고, 이어 하면 상자 없는 그 집이에요 (게시판 56).
        [Test]
        public void MovedHomeIsDrawnInTheTown()
        {
            using (TownRig rig = HiredRig())
            {
                rig.GoOffWork(); // 직장의 낮에는 회사 장면이에요 (E-01)
                rig.Map.JumpHome();
                Assert.That(rig.Map.CurrentScene, Is.EqualTo("home"));
                ClickCard(rig, "원룸 구하기");
                rig.Call("ShowDay");
                Assert.That(rig.Map.CurrentScene, Is.EqualTo("home_oneroom_boxes"));
                rig.Call("SaveLife");
                using (TownRig resumed = TownRig.Resumed(rig.Files))
                {
                    resumed.GoOffWork();
                    resumed.Map.JumpHome();
                    Assert.That(resumed.Map.CurrentScene, Is.EqualTo("home_oneroom"));
                }
            }
        }

        // 근무일 낮에 여행 칸을 이어 해도 여행지 그림이 회사 장면을 덮지 않아요 (게시판 3-2-1).
        [Test]
        public void ResumedOutingStaysAtTheOfficeByDay()
        {
            using (TownRig rig = HiredRig())
            {
                ClickCard(rig, "원룸 구하기");
                rig.Session.AddMoney(10_000_000);
                rig.Call("TapPlace", Place.Outing); // 진행 중인 칸이라 다음 칸 예약이에요
                rig.PassDaysUntil(() => rig.Loop.Slot == null);
                rig.WaitForNextSlot();
                rig.StepMap();
                Assert.That((rig.Loop.Place, rig.Loop.Arrived), Is.EqualTo((Place.Outing, true)));
                Assert.That(rig.Loop.Pick, Is.Not.Null);
                Assert.That(rig.Loop.ClockMinutes, Is.LessThan(18 * 60));
                rig.Call("SaveLife");
                using (TownRig resumed = TownRig.Resumed(rig.Files))
                {
                    resumed.Frame(0f);
                    Assert.That(resumed.Get<bool>("_atOffice"), Is.True);
                    Assert.That(resumed.Map.CurrentScene, Is.EqualTo("company"));
                }
            }
        }

        // 이사한 인생 다음의 새 인생은 상자 없는 본가에서 시작해요 (게시판 56).
        [Test]
        public void NextLifeStartsAtTheParentsHome()
        {
            using (TownRig rig = HiredRig())
            {
                ClickCard(rig, "원룸 구하기");
                rig.Call("ShowDay");
                rig.Call("BeginLife", 0, "female", TestData.GeneralHigh);
                Assert.That(rig.Map.CurrentScene, Is.EqualTo("home"));
                rig.Call("ShowDay");
                Assert.That(rig.Map.CurrentScene, Is.EqualTo("home"));
            }
        }

        // 컨트롤러가 만든 판의 발표자가 그 판의 대학 세션을 알아요. 모르면 대학생이 모두 사복이 돼요 (게시판 31).
        [Test]
        public void ControllerTellsThePresenterItsUniversity()
        {
            using (TownRig rig = TownRig.Build())
            {
                rig.Call("BeginLife", 0, "female", TestData.GeneralHigh);
                System.Reflection.FieldInfo field = typeof(PrototypePresenter).GetField("_university",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                Assert.That(field.GetValue(rig.Get<PrototypePresenter>("_presenter")),
                    Is.SameAs(rig.Get<UniversitySession>("_university")).And.Not.Null);
            }
        }

        // 인턴은 사복으로 사무실에서 하고, 끝나면 평가 한 줄이 그 칸에만 떠요 (게시판 8).
        [Test]
        public void InternWorksAtTheOfficeAndGetsAReview()
        {
            JobPlay jobs = JobPlay.HighSchoolOnly("female");
            jobs.Job.ChooseCareer(Career.Office);
            using (TownRig rig = TownRig.WithPlay(jobs))
            {
                StartInternSlot(rig);
                Assert.That(rig.Map.CurrentScene, Is.EqualTo("company"));
                Assert.That((rig.Map.Stage, rig.Map.Track), Is.EqualTo(("university", LookStage.Casual)));
                rig.DrainFloats(); // 앞서 뜬 도장·용돈 글자가 지나가요 (게시판 61)
                rig.PassDaysUntil(() => jobs.Job.InternDone);
                Assert.That(rig.Map.FloatText, Does.EndWith("인턴 평가 좋음"));
                PrototypePresenter town = rig.Get<PrototypePresenter>("_presenter");
                Assert.That(town.Result("인턴", "play").Title, Is.EqualTo("인턴 · 평가 좋음"), "카드로 고른 칸의 결과");
                jobs.Do(JobPrepRules.RestId);
                Assert.That(town.FloatText(), Does.Not.Contain("평가"), "다음 칸에는 없어요");
            }
        }

        private static void StartInternSlot(TownRig rig)
        {
            rig.Call("NextSlot"); // 새 해의 첫 칸은 카드로 골라요
            rig.Call("OnChoicePicked", rig.Loop.Slot.Affordable[0]);
            rig.StepMap();
            rig.PassDaysUntil(() => rig.Loop.Slot == null);
            rig.Call("OnResultConfirmed");
            rig.Call("TapPlace", Place.School);
            rig.WaitForNextSlot();
            rig.StepMap();
            rig.PassDay();
        }

        // [본가에 남기]도 물은 것으로 적고 카드를 닫아요 (주거는 그대로 본가).
        [Test]
        public void StayAtParentsClosesTheCard()
        {
            using (TownRig rig = HiredRig())
            {
                ClickCard(rig, "본가에 남기");
                HousingLedger housing = rig.Get<FinanceSession>("_finance").Housing;
                Assert.That(housing.Stage, Is.EqualTo(HomeStage.Parents));
                Assert.That(housing.MoveAsked, Is.True);
                Assert.That(CardTitle(rig), Is.Null);
            }
        }

        // 사직한 뒤 다시 들어가도 이사 카드는 없어요 (첫 입사에만, H7).
        [Test]
        public void NoMoveCardOnRejoin()
        {
            JobPlay jobs = RejoinHiredPlay(out WorkSession work);
            using (TownRig rig = TownRig.WithPlay(jobs, work))
            {
                // 물음을 안 한 돈 세션을 그대로 둬요 (AttachFinance는 AskMove를 대신 해 주는 테스트 도우미라 쓰지 않아요).
                // 재입사 경로(OnRejoinHired)는 이사 카드를 부르지 않아요. 물음을 안 한 판은 Update·이어 하기가 띄우는 것이
                // 설계이고, 실제 판의 재입사는 첫 입사에서 이미 물어서 카드가 없어요.
                var finance = new FinanceSession(rig.Session, new FakeRandom(Enumerable.Repeat(0.5, 21).ToArray()));
                rig.Set("_finance", finance);
                rig.Call("OnRejoinHired");
                Assert.That(finance.Housing.MoveAsked, Is.False);
                Assert.That(CardTitle(rig), Is.Not.EqualTo(MoveTitle), "재입사 경로는 이사 카드를 띄우지 않아요");
            }
        }

        // 취준 마지막 칸 끝에 입원이 잡힌 채 입사하면 입원 안내가 먼저 떠서 이사 카드가 밀려요. 안내를 확인하면 날이 흐르기
        // 전에(다음 Update에서) 이사 카드가 떠요 (H7).
        [Test]
        public void MoveCardAfterHospitalPopup()
        {
            using (TownRig rig = HiredRig(scheduleLeave: true))
            {
                Assert.That(rig.Get<ScreenView>("_hospital").gameObject.activeSelf, Is.True, "입원 안내가 먼저예요");
                Assert.That(CardTitle(rig), Is.Null);
                rig.Call("OnHospitalConfirmed");
                Assert.That(CardTitle(rig), Is.Null, "아직 Update가 안 돌았어요");
                string date = rig.Loop.DateText;
                rig.Call("Update");
                Assert.That(CardTitle(rig), Is.EqualTo(MoveTitle), "날이 흐르기 전에 이사 카드");
                Assert.That(rig.Loop.DateText, Is.EqualTo(date));
                Assert.That((bool)rig.Call("TimeRuns"), Is.False);
            }
        }

        // 카드가 떠 있는 채 저장하고 한 시간 뒤에 켜면 꺼 둔 진행 없이 카드부터 떠요 (H7).
        [Test]
        public void MoveCardShownAgainOnResume()
        {
            using (TownRig saved = HiredRig())
            {
                saved.Get<FakeClock>("_clock").UtcNow = TownRig.DefaultDay.AddHours(-1);
                saved.Call("OnApplicationPause", true);
                string date = saved.Loop.DateText;
                using (TownRig resumed = TownRig.Resumed(saved.Files))
                {
                    Assert.That(CardTitle(resumed), Is.EqualTo(MoveTitle));
                    Assert.That(FamilyTitle(resumed), Is.Null, "꺼 둔 진행 요약이 없어요");
                    Assert.That(resumed.Loop.DateText, Is.EqualTo(date), "꺼 둔 진행을 하지 않았어요");
                    ClickCard(resumed, "원룸 구하기");
                    Assert.That(CardTitle(resumed), Is.Null);
                }
            }
        }

        // 이사한 판을 저장하고 이어 하면 원룸 그대로이고 이사 카드가 다시 뜨지 않아요.
        [Test]
        public void MovedPlayerResumesWithoutCard()
        {
            using (TownRig saved = HiredRig())
            {
                ClickCard(saved, "원룸 구하기");
                saved.Call("SaveLife");
                using (TownRig resumed = TownRig.Resumed(saved.Files))
                {
                    HousingLedger housing = resumed.Get<FinanceSession>("_finance").Housing;
                    Assert.That(housing.Stage, Is.EqualTo(HomeStage.OneRoom));
                    Assert.That(housing.MoveAsked, Is.True);
                    Assert.That(CardTitle(resumed), Is.Null, "이사 카드가 다시 뜨지 않아요");
                }
            }
        }
    }


    // 묶음 B 끝 (구현계획_주거 Task 9): 집 사기·팔기 카드. 카드가 떠 있는 동안은 날이 흐르지 않아요.
    public sealed partial class JobFlowTests
    {
        private const string BuyTitle = "집 사기";
        private const string SellTitle = "집 팔기";

        // 돈을 넉넉히 둔 직장 판에서 [돈] 메뉴 [집] 탭을 열어요.
        private static TownRig HouseMenuRig()
        {
            TownRig rig = WorkingRig();
            rig.Session.AddMoney(200_000_000);
            rig.Call("OpenMoneyMenu", MoneyTab.House);
            return rig;
        }

        // [사기]를 누르면 메뉴가 가려지고 카드가 떠서 날짜가 멈춰요. 카드의 [사기]로 사면 내 집이고 메뉴가 [집] 탭으로 돌아와요.
        [Test]
        public void BuyCardStopsTime()
        {
            using (TownRig rig = HouseMenuRig())
            {
                rig.Call("OnHouseBuy");
                Assert.That(CardTitle(rig), Is.EqualTo(BuyTitle));
                Assert.That(rig.Get<MoneyMenuView>("_moneyMenu").gameObject.activeSelf, Is.False, "카드 아래에 메뉴가 없어요");
                string date = rig.Loop.DateText;
                long money = rig.Session.Money;
                for (var i = 0; i < 3; i++)
                {
                    if ((bool)rig.Call("TimeRuns"))
                    {
                        rig.PassDay();
                    }
                }

                Assert.That((bool)rig.Call("TimeRuns"), Is.False, "카드가 떠 있으면 시간이 멈춰요");
                Assert.That(rig.Loop.DateText, Is.EqualTo(date));
                ClickCard(rig, "사기");
                FinanceSession finance = rig.Get<FinanceSession>("_finance");
                Assert.That(finance.Housing.Stage, Is.EqualTo(HomeStage.Owned));
                Assert.That(rig.Session.Money, Is.EqualTo(money - 150_000_000));
                Assert.That(CardTitle(rig), Is.Null);
                Assert.That(rig.Get<MoneyMenuView>("_moneyMenu").gameObject.activeSelf, Is.True, "[집] 탭으로 돌아와요");
                Assert.That(rig.Get<MoneyTab>("_moneyTab"), Is.EqualTo(MoneyTab.House));
                Assert.That(SavedLife(rig).housing.stage, Is.EqualTo((int)HomeStage.Owned), "저장해요");
            }
        }

        // [그만두기]는 아무것도 사지 않고 메뉴로 돌아가요.
        [Test]
        public void BuyCardCancelKeepsMoney()
        {
            using (TownRig rig = HouseMenuRig())
            {
                long money = rig.Session.Money;
                rig.Call("OnHouseBuy");
                ClickCard(rig, "그만두기");
                Assert.That(rig.Get<FinanceSession>("_finance").Housing.Stage, Is.EqualTo(HomeStage.Parents));
                Assert.That(rig.Session.Money, Is.EqualTo(money));
                Assert.That(CardTitle(rig), Is.Null);
                Assert.That(rig.Get<MoneyMenuView>("_moneyMenu").gameObject.activeSelf, Is.True);
            }
        }

        // 산 집을 [팔기] 카드로 팔면 원룸이고, 받는 돈이 들어와요.
        [Test]
        public void SellCardSellsTheHouse()
        {
            using (TownRig rig = HouseMenuRig())
            {
                rig.Call("OnHouseBuy");
                ClickCard(rig, "사기");
                long money = rig.Session.Money;
                rig.Call("OnHouseSell");
                Assert.That(CardTitle(rig), Is.EqualTo(SellTitle));
                Assert.That((bool)rig.Call("TimeRuns"), Is.False);
                ClickCard(rig, "팔기");
                Assert.That(rig.Get<FinanceSession>("_finance").Housing.Stage, Is.EqualTo(HomeStage.OneRoom));
                Assert.That(rig.Session.Money, Is.EqualTo(money + 150_000_000), "대출을 갚고 계약금이 돌아와요");
                Assert.That(CardTitle(rig), Is.Null);
            }
        }

        // 집이 없거나 못 파는데 [팔기]·[사기]가 불려도 카드가 뜨지 않아요 (안 되는 일은 아무 일도 안 해요).
        [Test]
        public void HouseCardsNeedWhatTheyNeed()
        {
            using (TownRig rig = HouseMenuRig())
            {
                rig.Call("OnHouseSell");
                Assert.That(CardTitle(rig), Is.Null, "집이 없어요");
                rig.Session.AddMoney(-rig.Session.Money);
                rig.Call("OnHouseBuy");
                Assert.That(CardTitle(rig), Is.Null, "계약금이 모자라요");
                Assert.That(rig.Get<MoneyMenuView>("_moneyMenu").gameObject.activeSelf, Is.True);
            }
        }
    }

    // 묶음 A 끝 (구현계획_가족 Task 5): 직장 연애·청혼·결혼·비혼을 컨트롤러에 이어요 (결정 436·446·451·469).
    public sealed partial class JobFlowTests
    {
        private const string ProposalTitle = "프러포즈";
        private const string WeddingTitle = "결혼했어요!";
        private const string UnmarriedTitle = "비혼";

        // 대학에서 연애 중(이별 2번)으로 졸업해 입사하면 가족 장부가 그대로 이어받고, [가족] 메뉴가 "연애 중"이에요 (F3).
        [Test]
        public void UniversityLoveCarriesToWork()
        {
            JobPlay jobs = JobPlay.Graduated("female");
            var love = (FamilyEventDirector)typeof(UniversitySession)
                .GetField("_family", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(jobs.Univ);
            love.Restore(true, 2);
            jobs.ReachSeason(Career.Office);
            Assert.That(jobs.ApplyAndDecide("E", true).Hired, Is.True);
            using (TownRig rig = TownRig.WithPlay(jobs))
            {
                rig.Call("ShowJoin");
                rig.Call("StartWork");
                rig.Call("OnMovePicked", HomeStage.Parents); // 첫 입사 이사 카드
                FamilyLedger family = rig.Get<FinanceSession>("_finance").Family;
                Assert.That(family.Relation, Is.EqualTo(Relation.Dating));
                Assert.That(family.Breakups, Is.EqualTo(2));
                rig.Call("OpenMenu");
                ClickCard(rig, "가족");
                Assert.That(CardTitle(rig), Is.EqualTo("가족"));
                Assert.That(CardText(rig), Does.Contain("연애 중"));
            }
        }

        // 27세 연애 중, 한 해 마지막 칸 끝에 청혼 카드가 결산보다 먼저 떠요. 떠 있는 동안 날짜가 그대로예요. [결혼하기] →
        // 결혼 카드 → [신혼집으로 옮기기]면 본가에서 원룸이고 저장돼요. 카드를 닫으면 쉬는 시간 뒤 결산이에요 (결정 451·470).
        [Test]
        public void ProposalAtYearEnd()
        {
            using (TownRig rig = DatingRig(27))
            {
                ProposeAtYearEnd(rig);
                AssertCardHoldsTime(rig);
                ClickCard(rig, "결혼하기");
                Assert.That(CardTitle(rig), Is.EqualTo("결혼했어요!"));
                ClickCard(rig, "신혼집으로 옮기기");
                FinanceSession finance = rig.Get<FinanceSession>("_finance");
                Assert.That(finance.Family.Relation, Is.EqualTo(Relation.Married));
                Assert.That(finance.Housing.Stage, Is.EqualTo(HomeStage.OneRoom));
                Assert.That(CardTitle(rig), Is.Null);
                LifeData saved = SavedLife(rig);
                Assert.That(saved.family.relation, Is.EqualTo((int)Relation.Married), "저장해요");
                Assert.That(saved.housing.stage, Is.EqualTo((int)HomeStage.OneRoom));
                FramesUntil(rig, () => YearEndShown(rig));
            }
        }

        // [아직은]: 카드를 닫고 연애는 그대로예요. 다음 해 마지막 칸 끝에 다시 굴려 또 떠요 (결정 469).
        [Test]
        public void PostponeComesBackNextYear()
        {
            using (TownRig rig = DatingRig(27))
            {
                ProposeAtYearEnd(rig);
                ClickCard(rig, "아직은");
                FamilyLedger family = rig.Get<FinanceSession>("_finance").Family;
                Assert.That(family.ProposalDue, Is.False);
                Assert.That(family.Relation, Is.EqualTo(Relation.Dating));
                Assert.That(CardTitle(rig), Is.Null);
                FramesUntil(rig, () => YearEndShown(rig));
                rig.Call("OnYearEndConfirmed");
                rig.StepMap();
                ProposeAtYearEnd(rig);
            }
        }

        // [가족] 메뉴의 [비혼으로 살기]: 비혼이 되고 집 쉬기 덤이 +20%, 취미 해금이 한 점 싸요 (결정 469, 인생 초안 4-4).
        [Test]
        public void MenuUnmarried()
        {
            using (TownRig rig = WorkingRig())
            {
                rig.Call("OpenMenu");
                ClickCard(rig, "가족");
                ClickCard(rig, "비혼으로 살기");
                ClickCard(rig, "비혼으로 살기"); // 확인 카드 (결정 478)
                Assert.That(rig.Get<FinanceSession>("_finance").Family.Relation, Is.EqualTo(Relation.Unmarried));
                Assert.That(rig.Session.RecoveryBonusId, Is.EqualTo(WorkSession.RestId));
                Assert.That(rig.Session.RecoveryBonusPercent, Is.EqualTo(
                    HousingRules.RestBonusPercent[(int)HomeStage.Parents] + FamilyRules.RestBonusPercent));
                Assert.That(rig.Get<WorkSession>("_work").HobbyUnlockCost, Is.EqualTo(WorkRules.HobbyCost - 1));
                Assert.That(CardTitle(rig), Is.Null);
            }
        }

        // 청혼 카드가 떠 있는 채 저장하고 한 시간 뒤에 켜면 꺼 둔 진행 없이 카드부터 떠요 (이사 카드와 같아요).
        [Test]
        public void ProposalCardShownAgainOnResume()
        {
            using (TownRig saved = WorkingRig())
            {
                saved.Get<FinanceSession>("_finance").Family.Restore(new FamilySaveData
                {
                    has_family = true, relation = (int)Relation.Dating, proposal_due = true,
                });
                saved.Call("Update"); // 날이 흐르기 전에 카드를 띄워요
                Assert.That(CardTitle(saved), Is.EqualTo(ProposalTitle));
                saved.Get<FakeClock>("_clock").UtcNow = TownRig.DefaultDay.AddHours(-1);
                saved.Call("OnApplicationPause", true);
                string date = saved.Loop.DateText;
                using (TownRig resumed = TownRig.Resumed(saved.Files))
                {
                    Assert.That(CardTitle(resumed), Is.EqualTo(ProposalTitle));
                    Assert.That(FamilyTitle(resumed), Is.Null, "꺼 둔 진행 요약이 없어요");
                    Assert.That(resumed.Loop.DateText, Is.EqualTo(date), "꺼 둔 진행을 하지 않았어요");
                }
            }
        }

        // 결혼 카드가 떠 있는 채 저장하고 한 시간 뒤에 켜면 꺼 둔 진행 없이 결혼(신혼집) 카드부터 떠요. [지금 집에 살기]를
        // 고르면 신혼집 카드 표시가 꺼지고 저장돼요 (결정 476).
        [Test]
        public void WeddingCardShownAgainOnResume()
        {
            using (TownRig saved = WorkingRig())
            {
                saved.Get<FinanceSession>("_finance").Family.Restore(new FamilySaveData
                {
                    has_family = true, relation = (int)Relation.Dating, proposal_due = true,
                });
                saved.Call("Update");
                ClickCard(saved, "결혼하기");
                Assert.That(CardTitle(saved), Is.EqualTo(WeddingTitle));
                saved.Get<FakeClock>("_clock").UtcNow = TownRig.DefaultDay.AddHours(-1);
                saved.Call("OnApplicationPause", true);
                string date = saved.Loop.DateText;
                using (TownRig resumed = TownRig.Resumed(saved.Files))
                {
                    Assert.That(CardTitle(resumed), Is.EqualTo(WeddingTitle));
                    Assert.That(FamilyTitle(resumed), Is.Null, "꺼 둔 진행 요약이 없어요");
                    Assert.That(resumed.Loop.DateText, Is.EqualTo(date), "꺼 둔 진행을 하지 않았어요");
                    ClickCard(resumed, "지금 집에 살기");
                    FinanceSession finance = resumed.Get<FinanceSession>("_finance");
                    Assert.That(finance.Family.HoneymoonDue, Is.False);
                    Assert.That(finance.Housing.Stage, Is.EqualTo(HomeStage.Parents));
                    Assert.That(CardTitle(resumed), Is.Null);
                    Assert.That(SavedLife(resumed).family.honeymoon_due, Is.False, "저장해요");
                }
            }
        }

        // 칸 끝에 다른 카드(돈 소식 등)가 떠 있으면 연애 카드는 덮지 않고 기다렸다가, 카드가 닫힌 뒤 Update가 띄워요.
        [Test]
        public void LoveCardWaitsForOpenCard()
        {
            using (TownRig rig = WorkingRig())
            {
                rig.Call("OpenMenu");
                rig.Set("_familyRandom", new FakeRandom(0.0, 0.9)); // 만남, 사외
                rig.Call("FinishPlaceSlot", WorkNews.None);
                Assert.That(CardTitle(rig), Is.EqualTo("메뉴"), "떠 있던 카드를 덮지 않아요");
                ClickCard(rig, "닫기");
                Assert.That(CardTitle(rig), Is.Null);
                rig.Call("Update");
                Assert.That(CardTitle(rig), Is.EqualTo("새 인연"));
            }
        }

        // 사직한 뒤 취준 해에도 연애를 굴리지만 사내 연애는 없어요: 만나면 사외이고 사내 굴림을 하지 않아요 (결정 475).
        [Test]
        public void JobSearchYearLoveIsNeverOffice()
        {
            JobPlay jobs = JobPlay.HighSchoolOnly("female");
            WorkSession work = HiredWork(jobs);
            work.Events.Clear();
            work.RequestResign();
            PrepSlots(jobs);
            Assert.That(work.Settle().Resigned, Is.True);
            using (TownRig rig = TownRig.WithPlay(jobs, work))
            {
                var finance = new FinanceSession(rig.Session, new ConstantRandom(0.5));
                rig.Set("_finance", finance);
                var random = new FakeRandom(0.0, 0.0);
                rig.Set("_familyRandom", random);
                rig.Call("RollFamilyAtSlotEnd");
                Assert.That(rig.Get<Partner>("_partner").MeetMental, Is.GreaterThanOrEqualTo(0));
                Assert.That(finance.Family.Office, Is.False);
                Assert.That(random.Remaining, Is.EqualTo(1), "만남 굴림 하나만 써요");
            }
        }

        // [가족] 메뉴의 [비혼으로 살기]는 확인 카드를 먼저 띄워요. [취소]는 메뉴로 돌아가고 관계는 그대로예요 (결정 478).
        [Test]
        public void MenuUnmarriedCancelReturnsToMenu()
        {
            using (TownRig rig = WorkingRig())
            {
                rig.Call("OpenMenu");
                ClickCard(rig, "가족");
                ClickCard(rig, "비혼으로 살기");
                Assert.That(CardTitle(rig), Is.EqualTo(UnmarriedTitle));
                Assert.That(CardText(rig), Does.Contain("되돌릴 수 없어요"));
                ClickCard(rig, "취소");
                Assert.That(CardTitle(rig), Is.EqualTo("가족"));
                Assert.That(rig.Get<FinanceSession>("_finance").Family.Relation, Is.EqualTo(Relation.Single));
            }
        }

        // 청혼 카드의 [비혼으로 살기]도 확인을 받아요. [취소]면 청혼 카드로 돌아가고 카드는 남아 있어요. 확인 카드가 떠 있는 채
        // 껐다 켜도 청혼 카드가 다시 떠요. 확인하면 비혼이에요 (결정 478).
        [Test]
        public void ProposalUnmarriedNeedsConfirm()
        {
            using (TownRig saved = ProposalRig())
            {
                ClickCard(saved, "비혼으로 살기");
                Assert.That(CardTitle(saved), Is.EqualTo(UnmarriedTitle));
                ClickCard(saved, "취소");
                Assert.That(CardTitle(saved), Is.EqualTo(ProposalTitle));
                FamilyLedger family = saved.Get<FinanceSession>("_finance").Family;
                Assert.That(family.ProposalDue, Is.True);
                ClickCard(saved, "비혼으로 살기");
                saved.Call("OnApplicationPause", true);
                using (TownRig resumed = TownRig.Resumed(saved.Files))
                {
                    Assert.That(CardTitle(resumed), Is.EqualTo(ProposalTitle), "확인 전이라 청혼 카드부터예요");
                }

                ClickCard(saved, "비혼으로 살기");
                Assert.That(family.Relation, Is.EqualTo(Relation.Unmarried));
                Assert.That(family.ProposalDue, Is.False);
                Assert.That(CardTitle(saved), Is.Null);
            }
        }

        // 한 해 마지막 칸 끝에 막 만났으면 그 칸에는 청혼을 굴리지 않아요 (결정 479).
        [Test]
        public void NoProposalOnTheSlotYouMet()
        {
            using (TownRig rig = AgedRig(27))
            {
                ReachLastSlot(rig);
                var random = new FakeRandom(0.0, 0.9, 0.0); // 만남, 사외, (굴렸다면) 청혼
                rig.Set("_familyRandom", random);
                rig.PassDaysUntil(() => rig.Loop.Slot == null);
                FamilyLedger family = rig.Get<FinanceSession>("_finance").Family;
                Assert.That(family.Relation, Is.EqualTo(Relation.Dating));
                Assert.That(family.ProposalDue, Is.False);
                Assert.That(random.Remaining, Is.EqualTo(1), "청혼 굴림을 쓰지 않아요");
                Assert.That(CardTitle(rig), Is.EqualTo("새 인연"));
            }
        }

        // 청혼 카드가 떠 있는 직장 판이에요 (연애 중, 카드는 Update가 띄움).
        private static TownRig ProposalRig()
        {
            TownRig rig = WorkingRig();
            rig.Get<FinanceSession>("_finance").Family.Restore(new FamilySaveData
            {
                has_family = true, relation = (int)Relation.Dating, proposal_due = true,
            });
            rig.Call("Update");
            Assert.That(CardTitle(rig), Is.EqualTo(ProposalTitle));
            return rig;
        }

        // 결혼 코인은 판을 저장할 수 있을 때만 줘요: 받은 기록 없이 코인만 계정에 남지 않게요 (게시판 30).
        [TestCase(false, LifeCoins.MarriageBonus)]
        [TestCase(true, 0)]
        public void MarriageCoinComesWithTheSave(bool blocked, int coins)
        {
            using (TownRig rig = DatingRig(27))
            {
                ProposeAtYearEnd(rig);
                if (blocked)
                {
                    rig.Set("_afterPopup", (System.Action)(() => { }));
                }

                int before = rig.Saves.Data.account.closet.coins;
                ClickCard(rig, "결혼하기");
                Assert.That(CardTitle(rig), Is.EqualTo(WeddingTitle));
                Assert.That(rig.Saves.Data.account.closet.coins, Is.EqualTo(before + coins));
            }
        }

        // 고졸 직장 판을 그 나이까지 늘리고(휴직 해) 연애 중으로 둬요.
        private static TownRig DatingRig(int age)
        {
            TownRig rig = AgedRig(age);
            rig.Get<FinanceSession>("_finance").Family.TakeOver(true, 0);
            return rig;
        }

        // 고졸 직장 판을 그 나이까지 늘려요(휴직 해, 미혼). 돈 세션은 해마다 폭락 없는 해로 다시 붙이고(소식 카드가 끼지 않게)
        // 사건 일정은 비워요.
        private static TownRig AgedRig(int age)
        {
            TownRig rig = WorkingRig();
            rig.Call("AttachFinance", new FinanceSession(rig.Session, new ConstantRandom(0.5)));
            rig.Get<WorkSession>("_work").Events.Clear();
            for (var i = 0; i < 20 && rig.Session.Age < age; i++)
            {
                rig.Session.AddLeaveYear();
            }

            Assert.That(rig.Session.Age, Is.EqualTo(age));
            return rig;
        }

        // 해의 마지막 칸까지 가서(가족 굴림은 아무 일 없음) 그 칸 끝에 이별 없음·청혼을 굴려요. 결산보다 청혼 카드가 먼저예요.
        private static void ProposeAtYearEnd(TownRig rig)
        {
            ReachLastSlot(rig);
            rig.Set("_familyRandom", new FakeRandom(0.99, 0.0)); // 이별 없음, 청혼
            rig.PassDaysUntil(() => rig.Loop.Slot == null);
            Assert.That(CardTitle(rig), Is.EqualTo(ProposalTitle));
            Assert.That(YearEndShown(rig), Is.False, "결산은 카드 뒤예요");
            rig.Set("_familyRandom", new ConstantRandom(0.99)); // 결혼하면 배우자는 사무직이에요
        }

        // 해의 마지막 칸까지 가요 (가족 굴림은 그 전까지 아무 일 없음).
        private static void ReachLastSlot(TownRig rig)
        {
            for (var i = 0; i < GameCalendar.SlotsPerYear && !LastSlotOfYear(rig); i++)
            {
                rig.Refill();
                rig.PassDaysUntil(() => rig.Loop.Slot == null);
                if (CardTitle(rig) == "데이트")
                {
                    ClickCard(rig, "바쁘다고 하기"); // 게임에서는 답하기 전에 시간이 안 흘러요 (3-3-2)
                }

                rig.WaitForNextSlot();
                rig.StepMap();
            }

            Assert.That(LastSlotOfYear(rig), Is.True);
            rig.Refill();
        }

        private static bool LastSlotOfYear(TownRig rig) =>
            rig.Loop.Slot != null && rig.Session.SlotsDone % GameCalendar.SlotsPerYear == GameCalendar.SlotsPerYear - 1;

        // 카드가 떠 있으면 시간이 흐르지 않아요 (Update와 같은 문으로 프레임을 돌려요).
        private static void AssertCardHoldsTime(TownRig rig)
        {
            string date = rig.Loop.DateText;
            for (var i = 0; i < 3; i++)
            {
                if ((bool)rig.Call("TimeRuns"))
                {
                    rig.Frame(TownLoop.MaxStep);
                }
            }

            Assert.That((bool)rig.Call("TimeRuns"), Is.False);
            Assert.That(rig.Loop.DateText, Is.EqualTo(date));
            Assert.That(YearEndShown(rig), Is.False);
        }

        private static string CardText(TownRig rig) => string.Join("\n",
            rig.Get<WorkCardPopup>("_workCard").GetComponentsInChildren<TMP_Text>().Select(t => t.text));
    }

    // 묶음 B 끝 (구현계획_가족 Task 8): 아기 소식 → 이름 → 육아휴직 카드, 육아 칸, 자녀 나이 글자 (결정 437·472·473·480).
    public sealed partial class JobFlowTests
    {
        private const string BirthTitle = "아기 소식";
        private const string NameTitle = "이름 짓기";
        private const string LeaveTitle = "육아휴직";

        // 결혼한 30세, 한 해 마지막 칸 끝 출산 굴림 → 아기 소식 → 이름 → 육아휴직 [4개월] → 결산 뒤 다음 칸이 육아 칸이에요.
        // 첫만남이용권은 돈에 바로 더해지고 돈 칩 글자로 떠요 (결정 437·472·473).
        [Test]
        public void BirthFlow()
        {
            using (TownRig rig = MarriedRig(30))
            {
                BirthAtYearEnd(rig);
                AssertCardHoldsTime(rig);
                long before = rig.Session.Money;
                ClickCard(rig, "아이를 맞이하기");
                Assert.That(CardTitle(rig), Is.EqualTo(NameTitle));
                Assert.That(CardText(rig), Does.Contain("딸이에요"));
                ClickCard(rig, "다시 뽑기");
                ClickCard(rig, "하늘");
                Assert.That(rig.Get<FinanceSession>("_finance").Family.Children.Single().Name, Is.EqualTo("하늘"));
                Assert.That(rig.Session.Money - before, Is.EqualTo(FamilyRules.FirstMeetFirst));
                Assert.That(CardTitle(rig), Is.EqualTo(LeaveTitle));
                Assert.That(SavedLife(rig).family.leave_due, Is.True, "휴직 카드를 저장해요");
                AssertOneSlotTaken(rig);
            }
        }

        // 내 이름과 같은 이름은 아이 이름 후보에 안 나와요 (게시판 18).
        [Test]
        public void BabyNamesLeaveOutMyOwn()
        {
            using (TownRig rig = MarriedRig(30))
            {
                BirthAtYearEnd(rig);
                rig.Set("_name", "하늘");
                ClickCard(rig, "아이를 맞이하기");
                Assert.That(CardText(rig), Does.Contain("바다").And.Contain("보람").And.Not.Contain("하늘"));
            }
        }

        // [4개월](1칸)을 고르면(그 뒤 afterPick이 있으면 불러요) 휴직 카드가 끝나고 첫만남이용권 글자가 뜨고, 결산 뒤 다음 칸이
        // 육아 칸이에요.
        private static void AssertOneSlotTaken(TownRig rig, System.Action afterPick = null)
        {
            ClickCard(rig, "4개월");
            afterPick?.Invoke();
            Assert.That(rig.Get<WorkSession>("_work").ParentalSlotsLeft, Is.EqualTo(1));
            Assert.That(rig.Get<FinanceSession>("_finance").Family.LeaveDue, Is.False);
            Assert.That(CardTitle(rig), Is.Null);
            rig.Grade.Hud.ClearFloat();
            rig.Call("ShowDay");
            Assert.That(rig.Grade.Hud.MoneyFloatText, Is.EqualTo("첫만남이용권 +₩2,000,000"));
            FramesUntil(rig, () => YearEndShown(rig));
            rig.Call("OnYearEndConfirmed");
            Assert.That(rig.Loop.Kind, Is.EqualTo(SlotKind.Parenting), "다음 칸이 육아 칸이에요");
        }

        // 육아 칸은 보기 없이 집에서 흘러요: 직장 사건은 뜨지도 쌓이지도 않고(휴직 뒤에 한꺼번에 뜨지 않음), 실적이 그대로이고,
        // 주말 출근은 휴직이라 막혀요. 끝나면 다음 칸은 보통 장소 칸이에요 (결정 472).
        [Test]
        public void ParentingSlotFlowsWithoutWork()
        {
            using (TownRig rig = MarriedRig(30, child: true))
            {
                WorkSession work = LeaveWithEventAhead(rig);
                int performance = work.Performance;
                rig.WaitForNextSlot();
                Assert.That(rig.Loop.Kind, Is.EqualTo(SlotKind.Parenting));
                Assert.That(rig.Loop.Pick, Is.Null, "보기가 없어요");
                Assert.That(WorkFlow.OnLeave(rig.Loop.Kind), Is.True, "주말 출근은 휴직이라 막혀요");
                rig.StepMap();
                rig.Frame(TownLoop.MaxStep);
                Assert.That(rig.Grade.StatusText, Does.StartWith("<nobr>육아 중</nobr>"));
                rig.PassDaysUntil(() => rig.Loop.Slot == null);
                Assert.That(work.Events.Active, Is.Null, "사건이 뜨지 않아요");
                Assert.That(work.Events.Waiting, Is.EqualTo(0), "육아 칸의 사건은 버려져 뒤에 뜨지 않아요");
                Assert.That(work.Performance, Is.EqualTo(performance), "실적이 그대로예요");
                Assert.That(work.ParentalSlotsLeft, Is.EqualTo(0));
                rig.Refill();
                rig.WaitForNextSlot();
                Assert.That(rig.Loop.Kind, Is.EqualTo(SlotKind.Place), "다음 칸은 보통 칸이에요");
            }
        }

        // 자녀가 8세가 되는 칸 끝(월급날이 아니라)에 돈 칩 글자가 떠요 (결정 480).
        [Test]
        public void ChildAgeFloat()
        {
            WorkPlay play = WorkPlay.Tenured(4);
            using (TownRig rig = TownRig.AtWork(play))
            {
                var finance = new FinanceSession(rig.Session, new ConstantRandom(0.5));
                rig.Call("AttachFinance", finance);
                play.Work.Events.Clear();
                RestoreChild(finance, rig.Session.SlotsDone + 1 - 8 * GameCalendar.SlotsPerYear);
                rig.PassDaysUntil(() => rig.Loop.DayIndex == rig.Loop.DaysInSlot - 1);
                rig.Grade.Hud.ClearFloat();
                rig.Call("ShowDay");
                Assert.That(rig.Grade.Hud.MoneyFloatText, Does.Not.Contain("초등학교"), "칸이 끝나기 전에는 없어요");
                rig.PassDay();
                Assert.That(rig.Loop.Slot, Is.Null, "칸이 끝났어요");
                rig.Grade.Hud.ClearFloat();
                rig.Call("ShowDay");
                Assert.That(rig.Grade.Hud.MoneyFloatText, Is.EqualTo("하늘이 초등학교에 들어갔어요"));
            }
        }

        // 결산 전 입원이 잡혀 휴직이 여름방학 칸부터면 버튼이 [2개월][6개월][1년]이에요 (결정 486). 형제 이름은 다시
        // 나오지 않아요(하늘이 있으면 바다·나무·보람).
        [Test]
        public void LeaveCardAfterHospitalPush()
        {
            using (TownRig rig = MarriedRig(30, child: true))
            {
                BirthAtYearEnd(rig);
                rig.Session.ScheduleLeave();
                ClickCard(rig, "아이를 맞이하기");
                Assert.That(CardButtons(rig), Is.EqualTo(new[] { "바다", "나무", "보람", "다시 뽑기" }));
                ClickCard(rig, "바다");
                Assert.That(CardButtons(rig), Is.EqualTo(new[] { "쓰지 않기", "2개월", "6개월", "1년" }));
            }
        }

        // 남은 육아 칸이 있는 칸에서 누른 장소 예약은 다음 육아 칸에서 사라지지 않고 휴직 뒤 첫 장소 칸에서 써요
        // (입원 칸에서 누른 예약이 다음 칸에 쓰이는 것과 같아요).
        [Test]
        public void QueuedPlaceSurvivesParentingSlots()
        {
            using (TownRig rig = MarriedRig(30, child: true))
            {
                FinishYear(rig);
                rig.Refill();
                rig.PassDaysUntil(() => rig.Loop.Slot == null);
                rig.Get<WorkSession>("_work").StartParentalLeave(2);
                rig.Refill();
                rig.WaitForNextSlot();
                rig.StepMap(); // 첫 칸이 회사라 집까지 걸어가요 (게시판 55)
                Assert.That(rig.Loop.Tap(Place.School), Is.True);
                Place? queued = rig.Loop.Queued;
                Assert.That(queued, Is.Not.Null);
                ToNextSlot(rig);
                Assert.That(rig.Loop.Kind, Is.EqualTo(SlotKind.Parenting));
                Assert.That(rig.Loop.Queued, Is.EqualTo(queued), "육아 칸에서 사라지지 않아요");
                ToNextSlot(rig);
                Assert.That(rig.Loop.Kind, Is.EqualTo(SlotKind.Place));
                Assert.That(rig.Loop.Place, Is.EqualTo(queued.Value), "휴직 뒤 첫 장소 칸에서 써요");
            }
        }

        // 지금 칸을 끝내고 다음 칸을 시작해요.
        private static void ToNextSlot(TownRig rig)
        {
            rig.PassDaysUntil(() => rig.Loop.Slot == null);
            rig.Refill();
            rig.WaitForNextSlot();
        }

        // 휴직 앞 일하던 칸의 마지막 밤에 날짜가 된 사건은 육아 칸에서 버리지 않아요: 입원 칸처럼 기다렸다가 휴직이 끝난
        // 다음 칸에 떠요. 버리는 것은 육아 칸 날짜의 사건뿐이에요 (결정 472, Task 8 리뷰).
        [Test]
        public void EventBeforeLeaveIsKept()
        {
            using (TownRig rig = MarriedRig(30, child: true))
            {
                FinishYear(rig);
                var work = rig.Get<WorkSession>("_work");
                work.Events.Clear();
                int slot = rig.Session.SlotsDone % GameCalendar.SlotsPerYear;
                work.Events.Schedule(WorkEventKind.ForcedOvertime,
                    GameCalendar.DayOfYear(slot, GameCalendar.DaysIn(slot) - 1)); // 마지막 밤이라 기다려요
                rig.Refill();
                rig.PassDaysUntil(() => rig.Loop.Slot == null);
                work.StartParentalLeave(1);
                rig.Refill();
                rig.WaitForNextSlot();
                Assert.That(rig.Loop.Kind, Is.EqualTo(SlotKind.Parenting));
                rig.StepMap(); // 첫 칸이 회사라 집까지 걸어가요 (게시판 55)
                rig.PassDaysUntil(() => rig.Loop.Slot == null);
                Assert.That(work.Events.Waiting, Is.EqualTo(1), "육아 칸 동안 기다려요");
                rig.Refill();
                rig.WaitForNextSlot();
                rig.StepMap();
                rig.PassDay();
                Assert.That(work.Events.Active?.Kind, Is.EqualTo(WorkEventKind.ForcedOvertime), "휴직 뒤에 떠요");
            }
        }

        // 사직서를 낸 해에도 휴직 카드가 떠요. 결산 전에 사직서를 거두면(카드를 고르기 전이든 뒤든) 휴직이 그대로 이어져요.
        // 사직하면 결산에서 휴직이 사라져요 (F21 ③, Task 8 리뷰).
        [TestCase(true)]
        [TestCase(false)]
        public void LeaveCardWhileResignPending(bool cancelFirst)
        {
            using (TownRig rig = MarriedRig(30))
            {
                var work = rig.Get<WorkSession>("_work");
                work.RequestResign();
                BirthAtYearEnd(rig);
                ClickCard(rig, "아이를 맞이하기");
                ClickCard(rig, "하늘");
                Assert.That(CardTitle(rig), Is.EqualTo(LeaveTitle), "사직서를 냈어도 휴직 카드가 떠요");
                if (cancelFirst)
                {
                    work.CancelResign();
                }

                AssertOneSlotTaken(rig, cancelFirst ? null : (System.Action)work.CancelResign);
            }
        }

        // 사직한 뒤 취준 해(회사 없음)에도 자녀는 자라고 나이 글자가 떠요 (결정 480).
        [Test]
        public void ChildAgeFloatInJobSearchYear()
        {
            using (TownRig rig = JobSearchYearRig(out FinanceSession finance))
            {
                RestoreChild(finance, rig.Session.SlotsDone - 8 * GameCalendar.SlotsPerYear);
                rig.Call("RollFamilyAtSlotEnd");
                rig.Call("ShowDay");
                Assert.That(rig.Grade.Hud.MoneyFloatText, Is.EqualTo("하늘이 초등학교에 들어갔어요"));
            }
        }

        // 육아휴직 카드가 떠 있는 채 저장하고 한 시간 뒤에 켜면 꺼 둔 진행 없이 휴직 카드부터 떠요. 아기 소식(이름) 카드도
        // birth_due로 같아요 (F21 ①).
        [Test]
        public void LeaveCardShownAgainOnResume()
        {
            using (TownRig saved = MarriedRig(30))
            {
                BirthAtYearEnd(saved);
                AssertResumesWith(saved, BirthTitle);
                ClickCard(saved, "아이를 맞이하기");
                ClickCard(saved, "하늘");
                Assert.That(CardTitle(saved), Is.EqualTo(LeaveTitle));
                using (TownRig resumed = AssertResumesWith(saved, LeaveTitle))
                {
                    ClickCard(resumed, "6개월");
                    Assert.That(resumed.Get<WorkSession>("_work").ParentalSlotsLeft, Is.EqualTo(2));
                    Assert.That(SavedLife(resumed).family.leave_due, Is.False, "저장해요");
                }
            }
        }

        // 취준 해(회사 없음)에 출산 굴림이 되면 아기 소식·이름 카드는 뜨고 육아휴직 카드는 건너뛰어요 (F21 ②).
        [Test]
        public void NoLeaveCardWhenNotEmployed()
        {
            using (TownRig rig = JobSearchYearRig(out FinanceSession finance))
            {
                finance.Family.Restore(new FamilySaveData
                {
                    has_family = true, relation = (int)Relation.Married, spouse = (int)SpouseJob.Office,
                });
                AgeTo(rig, 30);
                Assert.That(rig.Session.IsYearComplete, Is.True);
                rig.Set("_familyRandom", new FakeRandom(0.0, 0.0)); // 출산, 딸
                rig.Call("RollFamilyAtSlotEnd");
                rig.Call("Update");
                Assert.That(CardTitle(rig), Is.EqualTo(BirthTitle));
                ClickCard(rig, "아이를 맞이하기");
                ClickCard(rig, "하늘");
                Assert.That(CardTitle(rig), Is.Null, "육아휴직 카드가 없어요");
                Assert.That(finance.Family.LeaveDue, Is.False);
                Assert.That(finance.Family.Children.Count, Is.EqualTo(1));
            }
        }

        // 카드 차례: 결혼(신혼집) → 아기 소식 → 육아휴직이에요. 앞 카드가 떠 있으면 덮지 않고 기다려요 (F10·F21).
        [Test]
        public void FamilyCardOrder()
        {
            using (TownRig rig = WorkingRig())
            {
                rig.Get<FinanceSession>("_finance").Family.Restore(new FamilySaveData
                {
                    has_family = true, relation = (int)Relation.Married, spouse = (int)SpouseJob.Office,
                    honeymoon_due = true, birth_due = true, leave_due = true,
                    children = new List<ChildSaveData> { new ChildSaveData { name = "하늘", born_slot = 0 } },
                });
                rig.Call("OpenMenu");
                rig.Call("Update");
                Assert.That(CardTitle(rig), Is.EqualTo("메뉴"), "떠 있던 카드를 덮지 않아요");
                ClickThenUpdate(rig, "닫기", WeddingTitle);
                ClickThenUpdate(rig, "지금 집에 살기", BirthTitle);
                ClickThenUpdate(rig, "지금은 아니에요", LeaveTitle);
                Assert.That(rig.Get<FinanceSession>("_finance").Family.BirthDue, Is.False);
            }
        }

        // 카드 버튼을 누르고 한 프레임(Update) 뒤에 다음 카드가 떠요.
        private static void ClickThenUpdate(TownRig rig, string label, string next)
        {
            ClickCard(rig, label);
            rig.Call("Update");
            Assert.That(CardTitle(rig), Is.EqualTo(next));
        }

        // 휴직 해를 더해 그 나이로 맞춰요 (나이만 늘어요).
        private static void AgeTo(TownRig rig, int age)
        {
            for (var i = 0; i < 20 && rig.Session.Age < age; i++)
            {
                rig.Session.AddLeaveYear();
            }

            Assert.That(rig.Session.Age, Is.EqualTo(age));
        }

        // 새 해 첫 칸을 마친 칸 사이에 1칸 육아휴직을 시작하고, 다음 칸(육아 칸) 넷째 날에 강제 야근 하나만 잡아요.
        private static WorkSession LeaveWithEventAhead(TownRig rig)
        {
            FinishYear(rig);
            rig.Refill();
            rig.PassDaysUntil(() => rig.Loop.Slot == null);
            var work = rig.Get<WorkSession>("_work");
            work.StartParentalLeave(1);
            int slotInYear = rig.Session.SlotsDone % GameCalendar.SlotsPerYear;
            work.Events.Clear();
            work.Events.Schedule(WorkEventKind.ForcedOvertime, GameCalendar.DayOfYear(slotInYear, 3));
            rig.Refill();
            return work;
        }

        // 그 나이의 결혼한 고졸 직장 판이에요 (child면 칸 0에 태어난 자녀 하나).
        private static TownRig MarriedRig(int age, bool child = false)
        {
            TownRig rig = AgedRig(age);
            var data = new FamilySaveData
            {
                has_family = true, relation = (int)Relation.Married, spouse = (int)SpouseJob.Office,
            };
            if (child)
            {
                data.children.Add(new ChildSaveData { name = "하늘", born_slot = 0 });
            }

            rig.Get<FinanceSession>("_finance").Family.Restore(data);
            return rig;
        }

        // 해의 마지막 칸 끝에 출산(딸)을 굴려요. 결산보다 아기 소식 카드가 먼저예요.
        private static void BirthAtYearEnd(TownRig rig)
        {
            ReachLastSlot(rig);
            rig.Set("_familyRandom", new FakeRandom(0.0, 0.0)); // 출산, 딸 (이름은 Next가 0이라 하늘·바다·나무)
            rig.PassDaysUntil(() => rig.Loop.Slot == null);
            Assert.That(CardTitle(rig), Is.EqualTo(BirthTitle));
            Assert.That(YearEndShown(rig), Is.False, "결산은 카드 뒤예요");
        }

        // 지금 해를 끝내고 결산한 뒤 새 해 첫 칸에 도착해요.
        private static void FinishYear(TownRig rig)
        {
            ReachLastSlot(rig);
            rig.PassDaysUntil(() => rig.Loop.Slot == null);
            FramesUntil(rig, () => YearEndShown(rig));
            rig.Call("OnYearEndConfirmed");
            rig.StepMap();
        }

        // 저장하고 한 시간 뒤에 켜면 꺼 둔 진행 없이 그 카드부터 떠요. 켠 판을 돌려줘요 (부르는 쪽이 닫아요).
        private static TownRig AssertResumesWith(TownRig saved, string title)
        {
            saved.Get<FakeClock>("_clock").UtcNow = TownRig.DefaultDay.AddHours(-1);
            saved.Call("OnApplicationPause", true);
            string date = saved.Loop.DateText;
            TownRig resumed = TownRig.Resumed(saved.Files);
            Assert.That(CardTitle(resumed), Is.EqualTo(title));
            Assert.That(FamilyTitle(resumed), Is.Null, "꺼 둔 진행 요약이 없어요");
            Assert.That(resumed.Loop.DateText, Is.EqualTo(date), "꺼 둔 진행을 하지 않았어요");
            return resumed;
        }

        // 결혼한 장부에 그 칸에 태어난 딸 하늘을 넣어요.
        private static void RestoreChild(FinanceSession finance, int bornSlot)
        {
            Assert.That(bornSlot, Is.GreaterThanOrEqualTo(0));
            finance.Family.Restore(new FamilySaveData
            {
                has_family = true, relation = (int)Relation.Married, spouse = (int)SpouseJob.Office,
                children = new List<ChildSaveData> { new ChildSaveData { name = "하늘", born_slot = bornSlot } },
            });
        }

        // 대학을 마치고 입사했다가 사직해 취준 해로 돌아간 판이에요 (칸 사이, 해가 끝난 때). 돈 세션을 붙여 돌려줘요.
        private static TownRig JobSearchYearRig(out FinanceSession finance)
        {
            JobPlay jobs = JobPlay.Graduated("female");
            WorkSession work = HiredWork(jobs);
            work.Events.Clear();
            work.RequestResign();
            PrepSlots(jobs);
            Assert.That(work.Settle().Resigned, Is.True);
            TownRig rig = TownRig.WithPlay(jobs, work);
            finance = new FinanceSession(rig.Session, new ConstantRandom(0.5));
            rig.Set("_finance", finance);
            return rig;
        }
    }
}
