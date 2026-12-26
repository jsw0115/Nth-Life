using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using NthLife.Characters;
using NthLife.Core;
using NthLife.DataModels;
using NthLife.Gauges;
using NthLife.Life;
using NthLife.Tests;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;

namespace NthLife.UI.Tests
{
    /// <summary>
    /// 앱을 꺼 둔 동안 진행을 컨트롤러에 이은 것이에요 (구현계획_오프라인 Task 4, 결정 357·382·384). 켤 때(이어 하기 뒤)와
    /// 백그라운드에서 돌아올 때 지난 시간만큼 진행하고, 골라야 하는 곳에서 멈춘 채 요약 팝업을 띄워요.
    /// </summary>
    public sealed partial class JobFlowTests
    {
        private const long Minute = 60000L;

        // 결산 대기에서 멈춘 진행: 다음 칸을 시작하지 않고, 요약을 닫으면 연말 결산 카드예요 (O5).
        [Test]
        public void OfflineStopShowsStep()
        {
            using (TownRig rig = WorkingRig())
            {
                rig.Get<WorkSession>("_work").Events.Clear(); // 업무함이 비어야 바로 결산이에요 (결정 580)
                BackgroundFor(rig, 10 * Minute);
                Assert.That(FamilyTitle(rig), Is.EqualTo(OfflinePresenter.Title), "요약 팝업");
                Assert.That(WorkFlow.BeforeSlot(rig.Get<WorkSession>("_work")), Is.EqualTo(WorkStep.YearEnd));
                Assert.That(rig.Loop.Slot, Is.Null, "다음 칸을 시작하지 않았어요");
                Assert.That(string.Join("\n", rig.Get<FamilyEventPopup>("_familyEvent")
                    .GetComponentsInChildren<TMPro.TMP_Text>().Select(text => text.text)),
                    Does.Contain("연말 결산에서 멈췄어요")); // 게시판 79
                rig.Call("OnPopupConfirmed");
                Assert.That(rig.Get<YearEndView>("_yearEnd").gameObject.activeSelf, Is.True, "연말 결산 카드");
            }
        }

        // 고교·대학이 끝나 멈췄을 때도 무엇을 기다리는지 적어요 (게시판 79).
        [TestCase(false, "수능 준비")]
        [TestCase(true, "대학 졸업")]
        public void OfflineStopNamesTheEndOfSchool(bool university, string name)
        {
            using (TownRig rig = TownRig.Build())
            {
                if (university)
                {
                    EnterUniversity(rig, "female");
                    Graduate(rig);
                }
                else
                {
                    EnterAfterHighSchool(rig, "female");
                }

                rig.Set("_loop", rig.Call("NewLoop"));
                Assert.That(EndingFlowTests.OfflineStopName(rig), Is.EqualTo(name));
            }
        }

        // 사직 뒤 취준 해 끝에 은퇴할 사람은 "회사 지원"이 아니라 노후 앞이에요: NextSlot은 은퇴를 먼저 봐요 (게시판 79).
        [TestCase(true, "노후 계획")]
        [TestCase(false, "회사 지원")]
        public void OfflineStopNamesOldAgeWhenRetiring(bool retire, string name)
        {
            JobPlay jobs = EndingFlowTests.Hired(out WorkSession work);
            PrepSlots(jobs);
            work.RequestResign();
            work.Settle();
            jobs.Job.Rejoin(work.TotalYears);
            jobs.Job.ChooseCareer(Career.Office);
            PrepSlots(jobs);
            if (retire)
            {
                work.ReserveRetirement();
            }

            using (TownRig rig = EndingFlowTests.Rig(jobs, work))
            {
                Assert.That(EndingFlowTests.OfflineStopName(rig), Is.EqualTo(name));
                Assert.That(work.IsRetired, Is.False, "이름만 정하고 은퇴시키지 않아요");
            }
        }

        // 조기 종료로 끝났으면 뒤에 있는 화면(결산)의 이름을 대지 않아요 (게시판 79).
        [Test]
        public void OfflineStopHasNoNameAfterAnEarlyEnd()
        {
            JobPlay jobs = EndingFlowTests.Hired(out WorkSession work);
            PrepSlots(jobs);
            jobs.School.EndByDebt();
            using (TownRig rig = EndingFlowTests.Rig(jobs, work))
            {
                Assert.That(EndingFlowTests.OfflineStopName(rig), Is.Empty);
            }
        }

        // 번아웃으로 쉬는 칸 앞에서 멈췄으면 요약도 선택 기록도 "입원"이 아니라 "휴직"이에요 (게시판 83-1).
        [Test]
        public void OfflineCallsBurnoutLeaveByItsName()
        {
            WorkPlay play = WorkPlay.Begin();
            play.TiredSlots(WorkRules.BurnoutSlots);
            play.Work.Events.Clear();
            var finance = new FinanceSession(play.School, new FakeRandom(Enumerable.Repeat(0.5, 21).ToArray()));
            using (TownRig rig = TownRig.AtYearEnd(play, finance))
            {
                rig.Call("OnYearEndConfirmed");
                Assert.That(play.Work.PendingLeave, Is.EqualTo(LeaveCause.Burnout));
                OfflineReport report = (((OfflineReport, System.Action))rig.Call("RunOffline", Minute)).Item1;
                Assert.That(report.Stop, Is.EqualTo(OfflineStop.Hospital));
                Assert.That(OfflinePresenter.Summary(report).Message, Does.EndWith("휴직했어요"));
                rig.Call("OnHospitalConfirmed");
                rig.StepMap();
                rig.Refill();
                rig.PassDaysUntil(() => rig.Loop.Slot == null);
                Assert.That(play.School.History.Last().Label, Is.EqualTo("휴직"));
                Assert.That(SchoolLifeSession.IsForcedLabel("휴직"), Is.True, "고른 활동이 아니에요");
            }
        }

        // 꺼 둔 진행이 도는 동안 컨트롤러의 하루 처리(OnWorkDay)는 쉬어요: 월급은 한 번만 들어와요 (같은 날수를 화면에서
        // 흘린 판과 돈이 같아요).
        [Test]
        public void OfflinePaysOnce()
        {
            using (TownRig offline = WorkingRig())
            using (TownRig online = WorkingRig())
            {
                offline.Get<WorkSession>("_work").Events.Clear();
                online.Get<WorkSession>("_work").Events.Clear();
                long millis = (long)(30 * GameCalendar.DaySeconds * 1000f) + 1;
                var run = ((OfflineReport, System.Action))offline.Call("RunOffline", millis);
                OfflineReport report = run.Item1;
                PassDays(online, report.Days);
                Assert.That(report.Days, Is.EqualTo(30));
                Assert.That(report.Pays, Is.EqualTo(1), "25일에 한 번");
                Assert.That(offline.Session.Money, Is.EqualTo(online.Session.Money));
            }
        }

        // 월급날을 지나는 꺼 둔 진행에서도 청년월세 지원금이 한 번 들어와요: 본가와 달리 원룸은 돈이 20만원 더 늘고
        // 남은 달이 하나 줄어요 (OfflineRun의 날마다 호스트가 FinanceSession.PassDay를 불러요, 구현계획_주거 Task 6).
        [Test]
        public void OfflineSubsidyPaid()
        {
            using (TownRig room = WorkingRig())
            using (TownRig home = WorkingRig())
            {
                Assert.That(room.Get<FinanceSession>("_finance").MoveHome(HomeStage.OneRoom), Is.True);
                room.Get<WorkSession>("_work").Events.Clear();
                home.Get<WorkSession>("_work").Events.Clear();
                long roomStart = room.Session.Money;
                long homeStart = home.Session.Money;
                long millis = (long)(30 * GameCalendar.DaySeconds * 1000f) + 1;
                var roomRun = ((OfflineReport, System.Action))room.Call("RunOffline", millis);
                var homeRun = ((OfflineReport, System.Action))home.Call("RunOffline", millis);
                Assert.That(roomRun.Item1.Pays, Is.EqualTo(1), "25일에 한 번");
                Assert.That(homeRun.Item1.Pays, Is.EqualTo(1));
                Assert.That(home.Session.Money - homeStart, Is.GreaterThan(0), "순수입이 들어와요");
                Assert.That(room.Session.Money - roomStart - (home.Session.Money - homeStart),
                    Is.EqualTo(HousingRules.SubsidyMonthly), "지원금 한 달치");
                Assert.That(room.Get<FinanceSession>("_finance").Housing.SubsidyLeft,
                    Is.EqualTo(HousingRules.SubsidyMonths - 1));
            }
        }

        // 월급날을 지나는 꺼 둔 진행에서 대출 상환액만큼 돈이 줄고 요약에 상환·남은 대출 줄이 있어요. 지원금이 없는 본가·내 집이라
        // 둘의 차이는 상환액뿐이에요 (구현계획_주거 Task 9, H5).
        [Test]
        public void OfflineRepaysOnPayday()
        {
            using (TownRig owner = WorkingRig())
            using (TownRig renter = WorkingRig())
            {
                owner.Session.AddMoney(200_000_000);
                renter.Session.AddMoney(200_000_000);
                FinanceSession finance = owner.Get<FinanceSession>("_finance");
                Assert.That(finance.BuyHouse(), Is.True);
                long monthly = finance.Housing.Loan.Monthly;
                owner.Get<WorkSession>("_work").Events.Clear();
                renter.Get<WorkSession>("_work").Events.Clear();
                long ownerStart = owner.Session.Money;
                long renterStart = renter.Session.Money;
                long millis = (long)(30 * GameCalendar.DaySeconds * 1000f) + 1;
                var ownerRun = ((OfflineReport, System.Action))owner.Call("RunOffline", millis);
                var renterRun = ((OfflineReport, System.Action))renter.Call("RunOffline", millis);
                Assert.That(ownerRun.Item1.Pays, Is.EqualTo(1));
                long ownerGain = owner.Session.Money - ownerStart;
                long renterGain = renter.Session.Money - renterStart;
                Assert.That(renterGain - ownerGain, Is.EqualTo(monthly), "월급날 상환액만큼 덜 늘어요");
                long left = finance.Housing.LoanBalance;
                Assert.That(left, Is.LessThan(350_000_000L));
                Assert.That(ownerRun.Item1.Lines,
                    Does.Contain($"대출 상환 {UiText.Number(monthly)}원 · 남은 대출 {UiText.Number(left)}원"));
                Assert.That(renterRun.Item1.Lines.Any(l => l.StartsWith("대출")), Is.False);
            }
        }

        // 상환·지원금 합계 줄은 줄 맨 앞이에요: 사건이 많아 "그 밖에 N건"으로 잘려도 이 줄은 남아요. 전세 대출은 이자만 내서
        // "대출 이자"예요 (최종 리뷰 B M-1, Task 9 M-3).
        [TestCase(HomeStage.Owned, "대출 상환")]
        [TestCase(HomeStage.Jeonse, "대출 이자")]
        public void OfflineLoanLineComesFirst(HomeStage stage, string word)
        {
            using (TownRig rig = WorkingRig())
            {
                long cash = stage == HomeStage.Owned ? 300_000_000 : 100_000_000; // 전세는 모자란 만큼 빌려요
                rig.Session.AddMoney(-rig.Session.Money + cash);
                FinanceSession finance = rig.Get<FinanceSession>("_finance");
                Assert.That(stage == HomeStage.Owned ? finance.BuyHouse() : finance.MoveHome(HomeStage.Jeonse), Is.True);
                rig.Get<WorkSession>("_work").Events.Clear();
                long millis = (long)(30 * GameCalendar.DaySeconds * 1000f) + 1;
                var run = ((OfflineReport, System.Action))rig.Call("RunOffline", millis);
                OfflineReport report = run.Item1;
                Assert.That(report.Lines, Has.Some.StartsWith(word + " "));
                var many = new OfflineReport { Days = 30 };
                for (int i = 0; i < 10; i++)
                {
                    many.Lines.Add("놓친 사건 " + i);
                }

                rig.Call("AddHousingLines", many); // 꺼 둔 진행이 남긴 상환 합계를 앞에 더해요
                Assert.That(many.Lines[0], Does.StartWith(word + " "));
                Assert.That(OfflinePresenter.Summary(many).Message, Does.Contain(word + " "), "그 밖에 N건에 잘리지 않아요");
            }
        }

        // 월급날 낼 돈이 모자라면 꺼 둔 진행이 그 월급날에서 멈추고(받거나 끝내지 않음) 요약 앞쪽에 까닭이 있어요(상환·지원금 줄이 없으면 맨 앞). 신용은 그대로예요.
        // 켜서 요약을 닫으면 온라인과 같은 대출 카드가 떠요 (결정 536이 결정 458을 좁힘, 결정 357). 예전 이름
        // OfflineMissedPaymentLowersCredit(신용 4등급)을 바꿨어요.
        [Test]
        public void OfflineStopsAtShortPayday()
        {
            using (TownRig rig = WorkingRig())
            {
                rig.Session.AddMoney(200_000_000);
                FinanceSession finance = rig.Get<FinanceSession>("_finance");
                Assert.That(finance.BuyHouse(), Is.True);
                rig.Session.AddMoney(-rig.Session.Money); // 월급 말고는 돈이 없어요
                rig.Get<WorkSession>("_work").Events.Clear();
                long millis = (long)(30 * GameCalendar.DaySeconds * 1000f) + 1;
                var run = ((OfflineReport, System.Action))rig.Call("RunOffline", millis);
                Assert.That(run.Item1.Stop, Is.EqualTo(OfflineStop.Popup));
                Assert.That(rig.Loop.Held, Is.True);
                Assert.That(finance.Housing.Credit.Grade, Is.EqualTo(3), "못 낸 달 −1 대신 멈춰요");
                Assert.That(run.Item1.Lines[0], Does.StartWith("월급날 대출 상환에 "));
                Assert.That(OfflinePresenter.Summary(run.Item1).Message, Does.Contain("월급날 대출 상환에 "));
                run.Item2?.Invoke();
                rig.Frame(TownLoop.MaxStep);
                Assert.That(CardTitle(rig), Is.EqualTo("월급날 대출 상환이 모자라요"));
            }
        }

        // 꺼 둔 동안 받은 청년월세 지원금도 요약 줄이에요 (본가는 줄이 없어요).
        [Test]
        public void OfflineSubsidyLine()
        {
            using (TownRig room = WorkingRig())
            using (TownRig home = WorkingRig())
            {
                Assert.That(room.Get<FinanceSession>("_finance").MoveHome(HomeStage.OneRoom), Is.True);
                room.Get<WorkSession>("_work").Events.Clear();
                home.Get<WorkSession>("_work").Events.Clear();
                long millis = (long)(30 * GameCalendar.DaySeconds * 1000f) + 1;
                var roomRun = ((OfflineReport, System.Action))room.Call("RunOffline", millis);
                var homeRun = ((OfflineReport, System.Action))home.Call("RunOffline", millis);
                Assert.That(roomRun.Item1.Lines, Does.Contain("청년월세 지원 +200,000원"));
                Assert.That(homeRun.Item1.Lines.Any(l => l.StartsWith("청년월세")), Is.False);
            }
        }

        // 이사 카드를 못 본 채(카드만 닫힌 판) 백그라운드에서 돌아오면 꺼 둔 진행을 하지 않고 카드부터 띄워요 (H7).
        [Test]
        public void OfflineWaitsForMoveCard()
        {
            using (TownRig rig = HiredRig())
            {
                rig.Get<WorkCardPopup>("_workCard").Hide(); // 카드만 가려져 있고 물음은 아직이에요
                string date = rig.Loop.DateText;
                BackgroundFor(rig, 10 * Minute);
                Assert.That(CardTitle(rig), Is.EqualTo(MoveTitle));
                Assert.That(FamilyTitle(rig), Is.Null, "꺼 둔 진행 요약이 없어요");
                Assert.That(rig.Loop.DateText, Is.EqualTo(date));
            }
        }

        // 연애 카드는 꺼 둔 진행을 멈추지 않아요 (E-08). 만남 뒤에 칸이 더 지나면 답 없이 사귀는 중이라 만남 카드는 없어요.
        [Test]
        public void OfflineDoesNotStopAtLove()
        {
            using (TownRig rig = WorkingRig())
            {
                rig.Get<WorkSession>("_work").Events.Clear();
                rig.Set("_familyRandom", new FakeRandom(0.0, 0.9, 0.99, 0.99, 0.99, 0.99, 0.99, 0.99, 0.99, 0.99));
                int slots = rig.Session.SlotsDone;
                long days = rig.Loop.DaysInSlot * 2 + 5; // 두 칸 남짓
                BackgroundFor(rig, (long)(days * GameCalendar.DaySeconds * 1000f));
                Assert.That(FamilyTitle(rig), Is.EqualTo(OfflinePresenter.Title), "요약이 먼저예요");
                Assert.That(rig.Session.SlotsDone, Is.GreaterThan(slots + 1), "만남에서 멈추지 않았어요");
                rig.Call("OnPopupConfirmed");
                rig.Call("Update");
                Assert.That(CardTitle(rig), Is.Not.EqualTo("새 인연"));
                Assert.That(rig.Get<FinanceSession>("_finance").Family.Relation, Is.EqualTo(Relation.Dating));
                Assert.That(rig.Get<Partner>("_partner").MeetMental, Is.EqualTo(-1));
            }
        }

        // 자녀 0세로 월급날을 지나는 꺼 둔 진행은 요약에 부모급여 줄이 있어요(월급날마다 그날 나이로). 한 해 마지막 칸 끝에
        // 출산 굴림이 나오면 그 칸 끝에서 멈추고, 요약을 닫으면 아기 소식 카드예요 (결정 437·480, 구현계획_가족 Task 8).
        [Test]
        public void OfflineBenefitAndStop()
        {
            using (TownRig rig = AgedRig(30))
            {
                rig.Get<WorkSession>("_work").Events.Clear();
                ReachLastSlot(rig);
                RestoreChild(rig.Get<FinanceSession>("_finance"), rig.Session.SlotsDone); // 이 칸에 태어난 0세
                long millis = (long)(30 * GameCalendar.DaySeconds * 1000f) + 1;
                var run = ((OfflineReport, System.Action))rig.Call("RunOffline", millis);
                Assert.That(run.Item1.Pays, Is.EqualTo(1), "25일에 한 번");
                Assert.That(run.Item1.Lines, Does.Contain("부모급여 +1,000,000원"));
                rig.Set("_familyRandom", new FakeRandom(0.0, 0.0)); // 출산, 딸
                int slots = rig.Session.SlotsDone;
                BackgroundFor(rig, 10 * Minute);
                Assert.That(FamilyTitle(rig), Is.EqualTo(OfflinePresenter.Title), "요약이 먼저예요");
                Assert.That(rig.Session.SlotsDone, Is.EqualTo(slots + 1), "그 칸 끝에서 멈췄어요");
                Assert.That(rig.Loop.Slot, Is.Null);
                rig.Call("OnPopupConfirmed");
                Assert.That(CardTitle(rig), Is.EqualTo("아기 소식"));
            }
        }

        // 꺼 둔 진행도 육아 칸을 멈추지 않고 지나요: 그 칸의 직장 사건은 놓친 줄 없이 버려지고, 다음 칸까지 가요 (결정 472).
        [Test]
        public void OfflinePassesParentingSlot()
        {
            using (TownRig rig = MarriedRig(30, child: true))
            {
                WorkSession work = LeaveWithEventAhead(rig);
                int slots = rig.Session.SlotsDone;
                rig.Set("_delay", 0f);
                long millis = (long)((GameCalendar.DaysIn(slots % 4) + 10) * GameCalendar.DaySeconds * 1000f);
                var run = ((OfflineReport, System.Action))rig.Call("RunOffline", millis);
                Assert.That(run.Item1.Stop, Is.EqualTo(OfflineStop.TimeUsed));
                Assert.That(rig.Session.SlotsDone, Is.EqualTo(slots + 1), "육아 칸을 지나 다음 칸이에요");
                Assert.That(rig.Loop.Kind, Is.EqualTo(SlotKind.Place));
                Assert.That(run.Item1.Lines.Any(l => l.Contains("야근")), Is.False, "육아 칸 사건은 놓친 것도 아니에요");
                Assert.That(work.Events.Waiting, Is.EqualTo(0));
            }
        }

        // 켤 때: 저장한 뒤 지난 시간만큼 진행해요. 학원 칸이 끝나면 결과 화면 앞에서 멈추고, 요약을 띄운 뒤 저장해요.
        [Test]
        public void ResumeRunsOffline()
        {
            using (TownRig saved = TownRig.AtAcademy())
            {
                saved.Get<FakeClock>("_clock").UtcNow = TownRig.DefaultDay.AddMinutes(-3);
                saved.Call("OnApplicationPause", true);
                using (TownRig resumed = TownRig.Resumed(saved.Files))
                {
                    Assert.That(FamilyTitle(resumed), Is.EqualTo(OfflinePresenter.Title), "요약 팝업");
                    Assert.That(resumed.Loop.Slot, Is.Null, "학원 칸이 끝났어요");
                    long now = new System.DateTimeOffset(System.DateTime.SpecifyKind(
                        TownRig.DefaultDay, System.DateTimeKind.Utc)).ToUnixTimeMilliseconds();
                    Assert.That(saved.Reload().Data.header.settled_until, Is.EqualTo(now), "진행한 뒤 저장해요");
                    resumed.Call("OnPopupConfirmed");
                    Assert.That(resumed.Get<ScreenView>("_result").gameObject.activeSelf, Is.True, "결과 화면");
                }
            }
        }

        // 하루도 안 지났으면 진행은 하되 요약은 띄우지 않아요. 지난 시간이 0이면 아무것도 하지 않아요 (O10).
        [TestCase(0L)]
        [TestCase(100L)]
        public void ShortResumeNoSummary(long millis)
        {
            using (TownRig saved = TownRig.AtAcademy())
            {
                saved.Get<FakeClock>("_clock").UtcNow = TownRig.DefaultDay.AddMilliseconds(-millis);
                saved.Call("OnApplicationPause", true);
                float elapsed = saved.Loop.Elapsed;
                using (TownRig resumed = TownRig.Resumed(saved.Files))
                {
                    Assert.That(FamilyTitle(resumed), Is.Null, "요약 팝업이 없어요");
                    Assert.That(resumed.Loop.Elapsed, Is.EqualTo(elapsed + millis / 1000f).Within(1e-3f));
                }
            }
        }

        // 직접 연 카드([메뉴]·상점)는 띄운 채 앱을 내리면 접고 꺼 둔 시간을 흘려요 (93차 결정 681).
        [Test]
        public void OpenedMenuFoldsAndTimeRuns()
        {
            using (TownRig rig = TownRig.AtAcademy())
            {
                (float, int) before = (rig.Loop.Elapsed, rig.Session.SlotsDone);
                rig.Call("OnApplicationPause", true);
                rig.Call("OpenMenu");
                rig.Get<FakeClock>("_clock").UtcNow = TownRig.DefaultDay.AddMinutes(3);
                rig.Call("OnApplicationPause", false);
                Assert.That((rig.Loop.Elapsed, rig.Session.SlotsDone), Is.Not.EqualTo(before));
            }
        }

        // 팝업이 떠 있던 채 돌아오면 시간이 멈춘 화면이라 진행하지 않아요. 백그라운드로 간 적 없이 온 알림도 그래요.
        [Test]
        public void PopupOpenStopsOfflineRun()
        {
            using (TownRig rig = TownRig.AtAcademy())
            {
                float elapsed = rig.Loop.Elapsed;
                rig.Call("OnApplicationPause", true);
                rig.Call("ShowCard", new WorkCardData
                {
                    Title = "알림", Message = string.Empty, Buttons = new List<CardButton>(),
                });
                rig.Get<FakeClock>("_clock").UtcNow = TownRig.DefaultDay.AddMinutes(3);
                rig.Call("OnApplicationPause", false);
                Assert.That(rig.Loop.Slot, Is.Not.Null, "카드가 떠 있었어요");
                Assert.That(rig.Loop.Elapsed, Is.EqualTo(elapsed), "카드가 떠 있었어요");
                Assert.That(FamilyTitle(rig), Is.Null);
                rig.Get<WorkCardPopup>("_workCard").Hide();
                rig.Get<FakeClock>("_clock").UtcNow = TownRig.DefaultDay.AddMinutes(6);
                rig.Call("OnApplicationPause", false);
                Assert.That(rig.Loop.Elapsed, Is.EqualTo(elapsed), "백그라운드로 간 적이 없어요");
                Assert.That(FamilyTitle(rig), Is.Null);
            }
        }

        // 휴학 기간이 꺼 둔 동안 끝나면 기간의 끝 동작은 한 번이고, 요약을 닫으면 휴학 안내 팝업이에요.
        [Test]
        public void OfflineSpanEndsOnce()
        {
            using (TownRig rig = SpanRig(SpanEnd.LeavePopup))
            {
                int leaves = rig.Get<UniversitySession>("_university").LeaveCount;
                BackgroundFor(rig, 6 * Minute); // 한 해(300초, 결정 722)보다 길게 꺼 둬요
                Assert.That(rig.Get<SpanLoop>("_span"), Is.Null, "기간이 끝났어요");
                Assert.That(FamilyTitle(rig), Is.EqualTo(OfflinePresenter.Title), "요약 팝업");
                Assert.That(rig.Get<UniversitySession>("_university").LeaveCount, Is.EqualTo(leaves + 1));
                rig.Call("OnPopupConfirmed");
                Assert.That(FamilyTitle(rig), Is.Not.Null.And.Not.EqualTo(OfflinePresenter.Title), "휴학 안내");
                Assert.That(rig.Get<System.Action>("_afterPopup"), Is.Not.Null, "확인하면 대학으로 돌아가요");
            }
        }

        // 켤 때 꺼 둔 진행이 오류를 내도 판은 버리지 않아요: 오류 로그를 남기고 진행 없이 저장한 판 그대로 이어 해요.
        [Test]
        public void OfflineErrorKeepsLifeOnResume()
        {
            using (TownRig saved = TownRig.AtAcademy())
            {
                saved.Get<FakeClock>("_clock").UtcNow = TownRig.DefaultDay.AddMinutes(-3);
                saved.Call("OnApplicationPause", true);
                var clock = new ArmedClock();
                using (TownRig rig = TownRig.Build(null, clock))
                {
                    rig.Set("_saves", TownRig.NewSaves(saved.Files, true));
                    clock.Armed = true;
                    LogAssert.Expect(LogType.Error, new Regex("꺼 둔 진행에서 오류"));
                    Assert.That((bool)rig.Call("TryResumeLife"), Is.True, "이어 해요");
                    Assert.That(rig.Get<bool>("_lifeActive"), Is.True);
                    Assert.That(rig.Loop.Elapsed, Is.EqualTo(saved.Loop.Elapsed), "진행 없이 저장한 판 그대로");
                    Assert.That(FamilyTitle(rig), Is.Null, "요약 팝업이 없어요");
                    Assert.That(saved.Reload().Data.life.in_progress, Is.True, "저장한 판을 버리지 않아요");
                }
            }
        }

        // 백그라운드에서 돌아와 꺼 둔 진행이 칸 끝에서 오류를 내면(반쯤 진행한 판) 마지막 저장(백그라운드로 갈 때)에서 다시
        // 되살려요. 진행 표시와 배속도 돌아와요.
        [Test]
        public void OfflineErrorKeepsLifeOnReturn()
        {
            using (TownRig rig = WorkingRig())
            {
                rig.Call("OnApplicationPause", true);
                long money = rig.Session.Money;
                float elapsed = rig.Loop.Elapsed;
                rig.Set("_university", null); // 칸이 끝나 가족 사건을 굴릴 때 오류가 나요
                rig.Get<FakeClock>("_clock").UtcNow = TownRig.DefaultDay.AddMinutes(10);
                LogAssert.Expect(LogType.Error, new Regex("꺼 둔 진행에서 오류"));
                rig.Call("OnApplicationPause", false);
                Assert.That(rig.Get<UniversitySession>("_university"), Is.Not.Null, "판을 다시 되살렸어요");
                Assert.That(rig.Get<bool>("_lifeActive"), Is.True);
                Assert.That(rig.Session.Money, Is.EqualTo(money), "진행 없이 백그라운드로 갈 때 그대로");
                Assert.That(rig.Loop.Elapsed, Is.EqualTo(elapsed));
                Assert.That(rig.Get<bool>("_offlineRunning"), Is.False);
                Assert.That(rig.Loop.Speed, Is.EqualTo((float)rig.Get<int>("_speed")));
                Assert.That(FamilyTitle(rig), Is.Null);
                Assert.That(SavedLife(rig).in_progress, Is.True, "저장한 판을 버리지 않아요");
            }
        }

        // 켜 두면 UtcNow를 한 번 읽을 때 오류를 내는 시계예요 (꺼 둔 진행이 맨 먼저 읽어요).
        private sealed class ArmedClock : IClock
        {
            public bool Armed { get; set; }

            public System.DateTime Today => TownRig.DefaultDay;

            public System.DateTime UtcNow
            {
                get
                {
                    if (!Armed)
                    {
                        return TownRig.DefaultDay;
                    }

                    Armed = false;
                    throw new System.InvalidOperationException("시험용 오류");
                }
            }
        }

        // 새 해의 선택 칸에서 멈춤: 요약을 닫으면 선택 화면이고, 칸은 한 번만 시작해요 (프레임이 흘러도 다시 뽑지 않아요).
        [Test]
        public void OfflineChoiceStopShowsChoice()
        {
            using (TownRig rig = AcademyDoneRig(null))
            {
                rig.Refill();
                BackgroundFor(rig, OfflineRules.CapMillis);
                Assert.That(rig.Loop.Kind, Is.EqualTo(SlotKind.Choice));
                Assert.That(FamilyTitle(rig), Is.EqualTo(OfflinePresenter.Title), "요약이 먼저예요");
                SlotStart slot = rig.Loop.Slot;
                int done = rig.Session.SlotsDone;
                rig.Call("OnPopupConfirmed");
                Assert.That(rig.Get<ScreenView>("_choice").gameObject.activeSelf, Is.True, "선택 화면");
                rig.Frame(TownLoop.MaxStep);
                rig.Frame(TownLoop.MaxStep);
                Assert.That(rig.Loop.Slot, Is.SameAs(slot), "칸을 다시 시작하지 않아요");
                Assert.That(rig.Session.SlotsDone, Is.EqualTo(done));
            }
        }

        // 입원 칸에서 멈춤: 입원 안내가 떠요.
        [Test]
        public void OfflineHospitalStopShowsHospital()
        {
            using (TownRig rig = AcademyDoneRig(GaugeType.Health))
            {
                BackgroundFor(rig, Minute);
                Assert.That(rig.Loop.Kind, Is.EqualTo(SlotKind.Hospital));
                Assert.That(rig.Get<ScreenView>("_hospital").gameObject.activeSelf, Is.True, "입원 안내");
                Assert.That(FamilyTitle(rig), Is.Null, "하루도 안 지나 요약이 없어요");
            }
        }

        // 위험으로 멈춘 장소 칸: 마을에서 장소를 누르기를 기다려요 (시간이 멈춤).
        [Test]
        public void OfflinePausedStopWaitsInTown()
        {
            using (TownRig rig = AcademyDoneRig(null))
            {
                rig.Call("TapPlace", Place.Academy);
                rig.Session.Gauges.Set(GaugeType.Stamina, 1);
                BackgroundFor(rig, Minute);
                Assert.That(rig.Loop.Paused, Is.True);
                Assert.That(rig.Grade.gameObject.activeSelf, Is.True, "마을이에요");
                Assert.That(rig.Get<ScreenView>("_choice").gameObject.activeSelf, Is.False);
            }
        }

        // 대학에서 꺼 둔 동안의 연애 사건은 진행을 멈추지 않고, 답을 기다려요 (E-08). 가짜 난수가 값을 다 쓰면
        // 0이라 굴릴 때마다 연애 사건이 나요.
        [Test]
        public void OfflineLoveEventWaitsForTown()
        {
            using (TownRig rig = UniversityPlaceRig())
            {
                if (CardTitle(rig) != null)
                {
                    ClickCard(rig, "만나 보기"); // 앞 칸의 만남 카드
                }

                int slots = rig.Session.SlotsDone;
                long days = rig.Loop.DaysInSlot * 2;
                BackgroundFor(rig, (long)(days * GameCalendar.DaySeconds * 1000f));
                Assert.That(FamilyTitle(rig), Is.EqualTo(OfflinePresenter.Title), "요약이 먼저예요");
                Assert.That(rig.Session.SlotsDone, Is.GreaterThan(slots), "학기 끝까지는 칸이 지나가요");
                // 학기 끝 화면에서 멈춰서 카드는 마을로 돌아오면 떠요. 그때까지 위기는 남아 있어요.
                Assert.That(rig.Get<Partner>("_partner").CrisisSlot, Is.GreaterThanOrEqualTo(0), "연애 사건");
            }
        }

        // 쉬는 시간이 남은 시간보다 큰 걸음으로 끝나도 _delay는 0 밑으로 안 내려가요. 음수로 남으면 그 칸 동안의 저장이 이어 하기
        // 검사(delay >= 0)에서 거부돼 켤 때 판이 버려져요 (4배속 직접 플레이 확인: 휴학 중 재시작).
        [Test]
        public void RestOvershootKeepsDelayNonNegativeAndResumes()
        {
            using (TownRig rig = UniversityRestRig())
            {
                rig.Set("_delay", 0.05f);
                rig.Frame(TownLoop.MaxStep);
                Assert.That(rig.Loop.Slot, Is.Not.Null, "쉬는 시간이 끝나 다음 칸이 시작돼요");
                Assert.That(rig.Get<float>("_delay"), Is.GreaterThanOrEqualTo(0f), "쉬는 시간은 0에서 멈춰요");
                rig.Call("SaveLife");
                using (TownRig.Resumed(rig.Files))
                {
                }
            }
        }

        // 대학 첫 해의 선택 칸을 화면에서 마치고 다음 장소 칸에 도착해요 (휴학은 거절).
        private static TownRig UniversityPlaceRig()
        {
            TownRig rig = UniversityRestRig();
            rig.WaitForNextSlot();
            Assert.That(rig.Loop.Kind, Is.EqualTo(SlotKind.Place));
            rig.StepMap();
            return rig;
        }

        // 대학 첫 해의 선택 칸을 마치고 칸 사이 쉬는 시간에 있어요 (휴학은 거절).
        private static TownRig UniversityRestRig()
        {
            TownRig rig = TownRig.Build();
            EnterUniversity(rig, "female");
            rig.Call("OnLeaveDeclined");
            rig.Call("OnTermSettled", true, true);
            Assert.That(rig.Loop.Kind, Is.EqualTo(SlotKind.Choice), "새 해의 선택 칸");
            rig.Call("OnChoicePicked", rig.Loop.Slot.Affordable[0]);
            rig.StepMap();
            rig.Refill();
            rig.PassDaysUntil(() => rig.Loop.Slot == null);
            rig.Call("OnResultConfirmed");
            if (FamilyTitle(rig) != null)
            {
                rig.Call("OnPopupConfirmed");
            }

            return rig;
        }

        // 앞 진행이 결과 화면 전에 끝나 남은 칸 이름·결과 계열은 다음 칸을 시작할 때 비워요 (StartSlot과 같음).
        [Test]
        public void OfflineBeginClearsStaleResult()
        {
            using (TownRig rig = TownRig.AtAcademy())
            {
                rig.Call("RunOffline", 3 * Minute);
                Assert.That(rig.Get<string>("_resultCategory"), Is.Not.Null, "결과 화면을 기다려요");
                rig.Call("RunOffline", Minute);
                Assert.That(rig.Loop.Slot, Is.Not.Null, "새 칸을 시작했어요");
                Assert.That(rig.Get<string>("_resultCategory"), Is.Null);
            }
        }

        // 해 코인은 진행이 끝난 뒤에 줘요: 해를 넘긴 뒤 오류가 나 판을 다시 되살려도 코인이 늘지 않아요 (두 번 받지 않게).
        [Test]
        public void OfflineErrorKeepsCoins()
        {
            using (TownRig rig = WorkingRig())
            {
                int slot = rig.Session.SlotsDone % GameCalendar.SlotsPerYear;
                int days = 5;
                for (int k = slot; k < GameCalendar.SlotsPerYear - 1; k++)
                {
                    days += GameCalendar.DaysIn(k);
                }

                rig.Call("RunOffline", (long)(days * GameCalendar.DaySeconds * 1000f));
                Assert.That(rig.Session.SlotsDone % GameCalendar.SlotsPerYear, Is.EqualTo(3), "해의 마지막 칸");
                rig.Call("OnApplicationPause", true);
                int coins = rig.Get<Closet>("_closet").Coins;
                rig.Set("_university", null); // 해의 마지막 칸이 끝나 가족 사건을 굴릴 때 오류가 나요
                rig.Get<FakeClock>("_clock").UtcNow = TownRig.DefaultDay.AddMinutes(10);
                LogAssert.Expect(LogType.Error, new Regex("꺼 둔 진행에서 오류"));
                rig.Call("OnApplicationPause", false);
                Assert.That(rig.Get<Closet>("_closet").Coins, Is.EqualTo(coins));
            }
        }

        // 하루도 안 지난 짧은 다녀옴은 마을을 다시 그리지 않아요: 걷던 길이 이어져요.
        [Test]
        public void ShortReturnKeepsWalk()
        {
            using (TownRig rig = TownRig.AtAcademy())
            {
                rig.Map.WalkTo(Place.Home);
                Assert.That(rig.Map.Walking, Is.True);
                BackgroundFor(rig, 100);
                Assert.That(rig.Map.Walking, Is.True, "순간 이동하지 않아요");
            }
        }

        // 학원 칸을 화면에서 끝내고 결과를 확인해 칸 사이 쉬는 시간이에요. gauge를 주면 칸이 끝나기 전에 0으로 만들어요(입원).
        private static TownRig AcademyDoneRig(GaugeType? zero)
        {
            TownRig rig = TownRig.AtAcademy();
            TownLoop loop = rig.Loop;
            rig.PassDaysUntil(() => loop.DayIndex == loop.DaysInSlot - 1);
            if (zero.HasValue)
            {
                rig.Session.Gauges.Set(zero.Value, 0);
            }

            rig.PassDaysUntil(() => loop.Slot == null);
            rig.Call("OnResultConfirmed");
            rig.StepMap();
            Assert.That(rig.Loop.Slot, Is.Null, "칸 사이 쉬는 시간");
            return rig;
        }

        // 백그라운드로 갔다가 그만큼 지나 돌아와요.
        // 꺼 둔 진행이 새 칸을 시작하고 멈추면, 결과의 바뀐 값은 화면처럼 칸을 시작한 뒤부터예요 (용돈이 섞이지 않아요).
        [Test]
        public void OfflineNewSlotSnapshotsAfterTheAllowance()
        {
            using (TownRig rig = TownRig.AtAcademy())
            {
                rig.PassDaysUntil(() => rig.Loop.Slot == null);
                rig.Call("OnResultConfirmed");
                long before = rig.Session.Money;
                rig.Call("RunOffline", 5000L); // 새 칸 하나만 시작해요
                Assert.That(rig.Session.SlotAllowance, Is.GreaterThan(0));
                var data = new DayFlowSaveData();
                rig.Get<PrototypePresenter>("_presenter").CaptureSlotStart(data);
                Assert.That((long)data.money_before, Is.EqualTo(before + rig.Session.SlotAllowance));
            }
        }

        // 연애 카드, 답장 고르기, 주식 확인 카드, [돈] 메뉴를 연 채 다녀와도 시간은 흐르고 요약 팝업 하나만 떠요 (E-08, E-10).
        [TestCase("love")]
        [TestCase("reply")]
        [TestCase("stock")]
        [TestCase("money")]
        [TestCase("propose")]
        [TestCase("rejected")]
        public void OfflineSummaryComesAloneOverAnOpenScreen(string open)
        {
            using (TownRig rig = DatingRig(30))
            {
                rig.Get<WorkSession>("_work").Events.Clear();
                OpenBeforeLeaving(rig, open);
                (int slots, int day) = (rig.Session.SlotsDone, rig.Loop.DayIndex);
                BackgroundFor(rig, (long)(rig.Loop.DaysInSlot * 2 * GameCalendar.DaySeconds * 1000f));
                Assert.That((rig.Session.SlotsDone, rig.Loop.DayIndex), Is.Not.EqualTo((slots, day)), "시간이 흘렀어요");
                Assert.That(FamilyTitle(rig), Is.EqualTo(OfflinePresenter.Title), "요약 팝업");
                Assert.That(CardTitle(rig), Is.Null, "다른 카드는 접혀요");
                Assert.That(rig.Get<MoneyMenuView>("_moneyMenu").gameObject.activeSelf, Is.False, "[돈] 메뉴");
                var phone = rig.Get<PhoneView>("_phoneView");
                Assert.That(phone == null || !phone.IsOpen, Is.True, "핸드폰");
            }
        }

        private static void OpenBeforeLeaving(TownRig rig, string open)
        {
            if (open == "love")
            {
                SetSlotsDone(rig, rig.Session.SlotsDone / 4 * 4 + 1); // 첫째 칸 끝
                rig.Set("_familyRandom", new ConstantRandom(0.99));
                rig.Call("RollFamilyAtSlotEnd");
                rig.Call("ShowFamilyCards");
                Assert.That(CardTitle(rig), Is.EqualTo("데이트"));
            }
            else if (open == "propose")
            {
                rig.Call("ShowFamilyAtHome"); // 상대 이름은 마을을 그릴 때 정해져요
                rig.Call("OnProposeMenu");
                Assert.That(CardTitle(rig), Is.Not.Null, "청혼 장소 카드");
            }
            else if (open == "rejected")
            {
                rig.Call("ShowFamilyAtHome");
                rig.Set("_loveRandom", new ConstantRandom(0.99));
                rig.Call("OnProposed");
                Assert.That(CardTitle(rig), Is.EqualTo("아직은 아니래요"));
            }
            else if (open == "reply")
            {
                for (int i = 0; i < Phone.MessageGap; i++)
                {
                    rig.Get<Phone>("_phone").PassDay(PhoneStage.Working, false, false);
                }

                rig.Call("ShowPhone", PhoneApp.Messenger);
                Assert.That((bool)rig.Call("TimeRuns"), Is.False, "답장을 고르는 중이에요");
            }
            else if (open == "stock")
            {
                rig.Call("ShowPhone", PhoneApp.Stock);
                rig.Call("ConfirmMockTrade", 0, true);
                Assert.That(CardTitle(rig), Is.EqualTo("모의 투자"));
            }
            else
            {
                rig.Call("OpenMoneyMenu", MoneyTab.Saving);
                Assert.That(rig.Get<MoneyMenuView>("_moneyMenu").gameObject.activeSelf, Is.True);
            }
        }

        private static void BackgroundFor(TownRig rig, long millis)
        {
            var clock = rig.Get<FakeClock>("_clock");
            rig.Call("OnApplicationPause", true);
            clock.UtcNow = clock.UtcNow.AddMilliseconds(millis);
            rig.Call("OnApplicationPause", false);
        }

        private static string FamilyTitle(TownRig rig)
        {
            var popup = rig.Get<FamilyEventPopup>("_familyEvent");
            return popup.gameObject.activeSelf ? popup.GetComponentsInChildren<TMP_Text>()[0].text : null;
        }
    }
}
