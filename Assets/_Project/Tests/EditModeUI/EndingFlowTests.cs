using System;
using System.Collections.Generic;
using System.Linq;
using NthLife.Characters;
using NthLife.Core;
using NthLife.DataModels;
using NthLife.Gauges;
using NthLife.Life;
using NthLife.Tests;
using NUnit.Framework;
using TMPro;
using UnityEngine.UI;

namespace NthLife.UI.Tests
{
    /// <summary>
    /// 엔딩 카드·노후 카드·은퇴가 게임 흐름에 이어졌는지 봐요 (구현계획_엔딩대물림 Task 5, 결정 439·440·494).
    /// </summary>
    public sealed class EndingFlowTests
    {
        private const string EndingTitle = "엔딩 조건을 채웠어요";
        private const string OldAgeTitle = "노후";
        private const long FireMoney = 600_000_000L;

        private static float s_now = 2e6f; // 카드마다 앞으로만 가는 시계 (입력 잠금 0.4초를 풀어요)

        [Test]
        public void FireCardHasThreeButtons()
        {
            JobPlay jobs = Hired(out WorkSession work);
            jobs.School.AddMoney(FireMoney);
            using (TownRig rig = Rig(jobs, work))
            {
                rig.Call("NextSlot");
                Assert.That(Title(rig), Is.EqualTo(EndingTitle));
                Assert.That(Message(rig), Does.Contain("파이어족"));
                Assert.That(Buttons(rig), Is.EqualTo(new[] { "여기서 끝내기", "은퇴하고 노후로", "계속 일하기" }));
                Assert.That(Ledger(rig).Filled, Is.Empty, "답하기 전에는 적지 않아요");
                Click(rig, "은퇴하고 노후로");
                Assert.That(work.RetirePending, Is.True);
                Assert.That(Ledger(rig).Filled, Is.EqualTo(new[] { EndingKind.Fire }));
                Assert.That(Achievements(rig), Does.Contain(AchievementTable.EnjoyRetirement), "결정 504");
                Assert.That(rig.Loop.Slot, Is.Not.Null, "답하면 다음 칸이에요");
            }
        }

        [Test]
        public void KeepWorkingDoesNotReserveOrAskAgain()
        {
            JobPlay jobs = Hired(out WorkSession work);
            jobs.School.AddMoney(FireMoney);
            using (TownRig rig = Rig(jobs, work))
            {
                rig.Call("NextSlot");
                Click(rig, "계속 일하기");
                Assert.That(work.RetirePending, Is.False);
                Assert.That(Ledger(rig).Filled, Is.EqualTo(new[] { EndingKind.Fire }));
                Assert.That(Title(rig), Is.Null);
                Assert.That(rig.Loop.Slot, Is.Not.Null);
                Assert.That(Achievements(rig), Does.Contain(AchievementTable.EnjoyRetirement), "결정 504");
            }
        }

        [Test]
        public void EndingCardTwoButtons()
        {
            JobPlay jobs = Hired(out WorkSession work, 50);
            for (var year = 0; year < 9; year++)
            {
                JobFlowTests.PrepSlots(jobs);
                work.Settle();
            }

            using (TownRig rig = Rig(jobs, work))
            {
                SettleYear(rig, jobs);
                Assert.That(Title(rig), Is.EqualTo(EndingTitle));
                Assert.That(Message(rig), Does.Contain("정년퇴직"));
                Assert.That(Buttons(rig), Is.EqualTo(new[] { "여기서 끝내기", "더 살아 보기" }));
                Click(rig, "더 살아 보기");
                Assert.That(Achievements(rig), Does.Contain(AchievementTable.EnjoyRetirement));
                Assert.That(Title(rig), Is.EqualTo(OldAgeTitle));
            }
        }

        [Test]
        public void EndingCardShownAgainOnResume()
        {
            JobPlay jobs = Hired(out WorkSession work);
            jobs.School.AddMoney(FireMoney);
            using (TownRig rig = Rig(jobs, work))
            {
                rig.Call("NextSlot");
                rig.Call("SaveLife");
                using (TownRig resumed = TownRig.Resumed(rig.Files))
                {
                    Assert.That(Title(resumed), Is.EqualTo(EndingTitle));
                    Assert.That(Buttons(resumed).Length, Is.EqualTo(3));
                    Assert.That(Ledger(resumed).Filled, Is.Empty);
                }
            }
        }

        [Test]
        public void StopHereGoesFinal()
        {
            JobPlay jobs = Hired(out WorkSession work);
            jobs.School.AddMoney(FireMoney);
            using (TownRig rig = Rig(jobs, work))
            {
                rig.Call("NextSlot");
                Click(rig, "여기서 끝내기");
                Assert.That(FinalTexts(rig), Does.Contain("인생 마무리").And.Contain("파이어족"));
                Assert.That(rig.Reload().Data.life.in_progress, Is.False);
            }
        }

        // 노후의 [돈] 메뉴는 닫히지 않아요. 카드를 다시 띄우는 Update가 메뉴를 창으로 봐야 해요.
        [Test]
        public void MoneyMenuStaysOpenInOldAge()
        {
            using (TownRig rig = Retired(out _, out _))
            {
                Click(rig, "돈 관리");
                rig.Call("Update");
                Assert.That(rig.Get<MoneyMenuView>("_moneyMenu").gameObject.activeSelf, Is.True);
            }
        }

        // 끝난 노후 판의 [메뉴]에는 [핸드폰]이 없어요. 직장은 남아 있어도 핸드폰은 판이 있을 때만 열어요.
        [Test]
        public void MenuAfterARetiredLifeHasNoPhone()
        {
            using (TownRig rig = Retired(out _, out _))
            {
                rig.Call("ShowFinal");
                rig.Call("OpenMenu");
                Assert.That(Title(rig), Is.EqualTo("메뉴"));
                Assert.That(Buttons(rig), Has.No.Member("핸드폰"));
            }
        }

        // 노후에도 핸드폰을 봐요 (설계 12장). [메뉴]의 [핸드폰]으로 열면 카드를 접고, 닫으면 카드가 돌아와요.
        [Test]
        public void OldAgeMenuOpensThePhone()
        {
            using (TownRig rig = Retired(out _, out _))
            {
                Click(rig, "메뉴");
                Click(rig, "핸드폰");
                rig.Call("Update");
                var view = rig.Get<PhoneView>("_phoneView");
                Assert.That(view.IsOpen, Is.True);
                Assert.That(Title(rig), Is.Null, "카드를 접어요");
                view.Close();
                rig.Call("Update");
                Assert.That(Title(rig), Is.EqualTo(OldAgeTitle));
            }
        }

        [Test]
        public void RetireAt60OpensOldAgeNotFinal()
        {
            using (TownRig rig = Retired(out _, out WorkSession work))
            {
                Assert.That(work.IsRetired, Is.True);
                Assert.That(Title(rig), Is.EqualTo(OldAgeTitle));
                Assert.That(HudTexts(rig), Does.Contain($"{rig.Session.Age}세 · 은퇴").And.Contain("본가"), "결정 522");
                Assert.That(rig.Get<FinalView>("_final").gameObject.activeSelf, Is.False);
                Assert.That(Buttons(rig), Is.EqualTo(new[]
                {
                    "1칸 · 건강 관리", "2칸 · 취미", "3칸 · 집 쉬기", SpendingButton(rig), "5년 보내기", "돈 관리", "메뉴",
                }));
                Assert.That(SpendingButton(rig), Does.StartWith("생활비 100% · "));
                Assert.That(Message(rig), Does.Contain("소득 공백").And.Contain("65세부터 연금이 나와요 (2026년 기준)"));
                rig.Call("CloseWorkCard");
                Assert.That((bool)rig.Call("TimeRuns"), Is.False, "노후에는 날이 흐르지 않아요");
            }
        }

        // 노후의 [돈] 메뉴에서 산 주식도 업적이에요 (ACH-07). 소식은 노후 카드에 보이고 묶음을 보내면 지워요 (결정 521).
        [Test]
        public void StockBoughtInOldAgeGrantsFirstStock()
        {
            using (TownRig rig = Retired(out JobPlay jobs, out _))
            {
                jobs.School.AddMoney(1_000_000L);
                Click(rig, "돈 관리");
                rig.Call("OnMoneyBuy", 100_000L);
                Assert.That(rig.Reload().Data.account.achievements, Does.Contain(AchievementTable.FirstStock));
                string news = UiText.AchievementFloat(AchievementTable.Find(AchievementTable.FirstStock));
                rig.Call("CloseMoneyMenu");
                rig.Call("Update");
                Assert.That(Message(rig), Does.Contain(news));
                Click(rig, Buttons(rig)[0]);
                Assert.That(Message(rig), Does.Contain(news), "칸을 바꿔 다시 그려도 남아요");
                Click(rig, "5년 보내기");
                CloseResult(rig);
                Assert.That(Message(rig), Does.Not.Contain(news).And.Not.Contain("도장"));
            }
        }

        // 카드에 보인 소식은 이 판을 포기해도 다음 인생에 다시 뜨지 않아요. 그 뒤에 쌓인 같은 글은 남아요 (결정 521).
        [Test]
        public void AbandonFromOldAgeDropsShownNews()
        {
            using (TownRig rig = Retired(out JobPlay jobs, out _))
            {
                jobs.School.AddMoney(1_000_000L);
                Click(rig, "돈 관리");
                rig.Call("OnMoneyBuy", 100_000L);
                string news = UiText.AchievementFloat(AchievementTable.Find(AchievementTable.FirstStock));
                string stamp = rig.Get<string>("_attendanceNews");
                rig.Call("CloseMoneyMenu");
                rig.Call("Update");
                Assert.That(Message(rig), Does.Contain(news).And.Contain(stamp).And.Contain("(1일째)"));
                Click(rig, "메뉴");
                Click(rig, "이 판 포기하기");
                Click(rig, "포기하기");
                Assert.That(rig.Get<List<string>>("_achievementNews"), Has.No.Member(news));
                Assert.That(rig.Get<string>("_attendanceNews"), Is.Empty);
                rig.Set("_attendanceNews", stamp); // 다음 인생에서 다시 1일째가 된 도장이에요
                rig.Call("AbandonLife");
                Assert.That(rig.Get<string>("_attendanceNews"), Is.EqualTo(stamp), "보인 적 없는 줄이에요");
            }
        }

        // 노후 카드를 띄운 채 다음 날 돌아와 찍은 도장은 다음 노후 카드에 보여요 (보이지 않은 줄은 지우지 않아요).
        [Test]
        public void StampAfterOldAgeCardShowsOnTheNextCard()
        {
            using (TownRig rig = Retired(out _, out _))
            {
                Assert.That(Message(rig), Does.Contain("(1일째)"));
                rig.Get<FakeClock>("_clock").Today = TownRig.DefaultDay.AddDays(1);
                rig.Call("OnApplicationPause", false);
                Click(rig, "5년 보내기");
                CloseResult(rig);
                Assert.That(Message(rig), Does.Contain("(2일째)").And.Not.Contain("(1일째)"));
            }
        }

        // 은퇴한 판을 다음 날 켜면 첫 노후 카드에 오늘 도장이 보여요. 학교도 직장도 아닌 말이에요 (게시판 83-7).
        [Test]
        public void LaunchStampInOldAgeIsNeitherSchoolNorWork()
        {
            using (TownRig saved = Retired(out _, out _))
            {
                saved.Call("OnApplicationPause", true);
                var clock = new FakeClock { Today = TownRig.DefaultDay.AddDays(1), UtcNow = TownRig.DefaultDay };
                using (TownRig rig = TownRig.Build(saved.Files, clock))
                {
                    Assert.That(Message(rig), Does.Contain("출석 도장 · 환생석 +1 (2일째)"));
                }
            }
        }

        [Test]
        public void SlotButtonCyclesWithoutGrandchild()
        {
            using (TownRig rig = Retired(out _, out _))
            {
                foreach (string label in new[] { "취미", "집 쉬기", "건강 관리" })
                {
                    Click(rig, Buttons(rig)[0]);
                    Assert.That(Buttons(rig)[0], Is.EqualTo("1칸 · " + label), "손주는 아직 못 골라요");
                }
            }
        }

        [Test]
        public void GapNoteOnlyOnFirstCard()
        {
            JobPlay jobs = Hired(out WorkSession work, 30);
            work.ReserveRetirement();
            using (TownRig rig = Rig(jobs, work))
            {
                SettleYear(rig, jobs);
                Assert.That(Message(rig), Does.Contain("65세부터"));
                Click(rig, "5년 보내기");
                Assert.That(Title(rig), Is.EqualTo("31세 → 36세"));
                Assert.That(Message(rig), Does.Contain("현금"));
                CloseResult(rig);
                Assert.That(Message(rig), Does.Contain("소득 공백").And.Not.Contain("65세부터"));
            }
        }

        [Test]
        public void LotteryFireAfterMoneyCard()
        {
            JobPlay jobs = Hired(out WorkSession work);
            var finance = new FinanceSession(
                jobs.School, new FakeRandom(Enumerable.Repeat(0.5, 21).ToArray()));
            using (TownRig rig = TownRig.WithPlay(jobs, work))
            {
                rig.Call("AttachFinance", finance);
                Assert.That(finance.BuyTicket(), Is.True);
                int slot = GameCalendar.SlotsPerYear - 1;
                rig.Call("ShowLotteryResult", finance.PassDay(slot, GameCalendar.DaysIn(slot) - 1, false));
                rig.Call("NextSlot"); // 칸의 마지막 날 추첨: 칸 사이에 소식이 남아 있어요
                Assert.That(Title(rig), Is.EqualTo("복권 1등 당첨!"));
                Click(rig, "확인");
                Assert.That(Title(rig), Is.EqualTo(EndingTitle));
                Assert.That(Buttons(rig).Length, Is.EqualTo(3));
            }
        }

        [Test]
        public void OldAgeToHundredGoesFinal()
        {
            using (TownRig rig = Retired(out JobPlay jobs, out _))
            {
                jobs.School.AddMoney(1_000_000_000L);
                for (var i = 0; i < 8 && Title(rig) == OldAgeTitle; i++)
                {
                    Click(rig, "5년 보내기");
                    CloseResult(rig);
                }

                Assert.That(jobs.School.Age, Is.EqualTo(100));
                Assert.That(Ledger(rig).Filled, Does.Contain(EndingKind.HappyOld));
                Assert.That(FinalTexts(rig), Does.Contain("인생 마무리").And.Contain("행복한 노후"));
                Assert.That(rig.Reload().Data.life.in_progress, Is.False);
            }
        }

        [Test]
        public void SecondZeroGoesFinalWithoutHappyOld()
        {
            using (TownRig rig = Retired(out JobPlay jobs, out _))
            {
                Click(rig, "1칸 · 건강 관리"); // 집 쉬기가 체력을 채우지 않게 취미·취미·취미
                Click(rig, "3칸 · 집 쉬기");
                Click(rig, "3칸 · 건강 관리");
                jobs.School.Gauges.Set(GaugeType.Stamina, 0);
                Click(rig, "5년 보내기");
                CloseResult(rig);
                while (jobs.School.Age < 99)
                {
                    jobs.School.AddLeaveYear();
                }

                foreach (GaugeType type in GaugeTypes.Survival)
                {
                    jobs.School.Gauges.Set(type, type == GaugeType.Stamina ? 0 : 100);
                }

                Click(rig, "5년 보내기");
                Assert.That(Message(rig), Does.Contain("두 번째"));
                Click(rig, "확인");
                Assert.That(jobs.School.Age, Is.EqualTo(100));
                Assert.That(Ledger(rig).Filled, Has.No.Member(EndingKind.HappyOld));
                Assert.That(FinalTexts(rig), Does.Contain("인생 마무리").And.Contain("100세 인생"));
            }
        }

        // 꺼 둔 진행이 멈춘 곳의 이름도 같은 차례예요: 결산을 기다리면 엔딩을 채웠어도 결산이에요 (결정 506, 게시판 79).
        [Test]
        public void OfflineStopNamesTheYearEndBeforeTheEnding()
        {
            JobPlay jobs = Hired(out WorkSession work);
            jobs.School.AddMoney(FireMoney);
            using (TownRig rig = Rig(jobs, work))
            {
                Assert.That(OfflineStopName(rig), Is.EqualTo("엔딩"));
                JobFlowTests.PrepSlots(jobs);
                work.Miss(new WorkEvent(WorkEventKind.ForcedOvertime, 300));
                Assert.That(OfflineStopName(rig), Is.EqualTo("업무함 정리"));
                work.ClearInbox();
                Assert.That(OfflineStopName(rig), Is.EqualTo("연말 결산"));
            }
        }

        internal static string OfflineStopName(TownRig rig) =>
            (((OfflineReport, Action))rig.Call("RunOffline", 60000L)).Item1.StopName;

        // 한 해의 마지막 칸 뒤에는 결산이 먼저고, 엔딩 카드는 결산 바로 뒤예요 (결정 506).
        [Test]
        public void EndingWaitsForYearEnd()
        {
            JobPlay jobs = Hired(out WorkSession work);
            jobs.School.AddMoney(FireMoney);
            using (TownRig rig = Rig(jobs, work))
            {
                JobFlowTests.PrepSlots(jobs);
                work.ClearInbox(); // 업무함 정리가 결산보다 먼저예요 (결정 580)
                rig.Call("NextSlot");
                Assert.That(Title(rig), Is.Null, "결산이 먼저예요");
                Assert.That(rig.Get<YearEndView>("_yearEnd").gameObject.activeSelf, Is.True);
                rig.Call("OnYearEndConfirmed");
                Assert.That(Title(rig), Is.EqualTo(EndingTitle));
                Assert.That(rig.Loop.Slot, Is.Null, "다음 칸 전이에요");
                Click(rig, "여기서 끝내기");
                Assert.That(work.TotalYears, Is.EqualTo(1), "그해 결산이 들어가요");
                Assert.That(FinalTexts(rig), Does.Contain("인생 마무리"));
            }
        }

        // 결산 뒤에 뜬 카드의 [은퇴하고 노후로]는 다음 해 결산에 은퇴해요 (결정 506).
        [Test]
        public void RetireFromCardTakesEffectAtNextSettle()
        {
            JobPlay jobs = Hired(out WorkSession work);
            jobs.School.AddMoney(FireMoney);
            using (TownRig rig = Rig(jobs, work))
            {
                SettleYear(rig, jobs);
                Click(rig, "은퇴하고 노후로");
                Assert.That((work.IsRetired, work.TotalYears), Is.EqualTo((false, 1)));
                FinishYearFromRunningSlot(rig, jobs);
                Assert.That((work.IsRetired, work.TotalYears), Is.EqualTo((true, 2)));
                Click(rig, "고마웠어요"); // 송별회 (게시판 76)
                Assert.That(Title(rig), Is.EqualTo(OldAgeTitle));
            }
        }

        // 결산으로 은퇴한 판(회사에 남은 채)도 한 묶음 뒤에 다시 켜면 같은 노후예요.
        [Test]
        public void RetiredBySettleResumesAfterBundle()
        {
            using (TownRig rig = Retired(out JobPlay jobs, out WorkSession work))
            {
                Assert.That(work.Resigned, Is.False);
                Click(rig, "5년 보내기");
                CloseResult(rig);
                rig.Call("SaveLife");
                using (TownRig resumed = TownRig.Resumed(rig.Files))
                {
                    var school = resumed.Get<SchoolLifeSession>("_session");
                    Assert.That((school.Age, school.Money), Is.EqualTo((jobs.School.Age, jobs.School.Money)));
                    Assert.That((Title(resumed), Message(resumed)), Is.EqualTo((OldAgeTitle, Message(rig))));
                }
            }
        }

        // 복권 당첨 줄은 당첨한 묶음의 결과 카드에만 있어요 (결정 508).
        [Test]
        public void ResultCardShowsLotteryLineOnlyForWin()
        {
            Assert.That(ResultMessage(1_020_000L), Does.Contain("\n복권 당첨 +1,020,000원\n"));
            Assert.That(ResultMessage(0), Does.Not.Contain("복권"));
        }

        private static string ResultMessage(long prize) => EndingPresenter.Result(new BundleReport
        {
            FromAge = 60, ToAge = 65, LotteryPrize = prize, Notes = Array.Empty<(Child, FamilyNote)>(),
        }, () => { }).Message;

        // 결과 카드: 현금 줄 아래에 생활비·연금 줄, 그 아래에 복권 당첨 줄이에요 (결정 508·532).
        [Test]
        public void ResultShowsLivingLine()
        {
            var report = new BundleReport
            {
                FromAge = 60, ToAge = 65, MoneyChange = -3_500_000L, Living = 4_200_000L, PensionPaid = 700_000L,
                LotteryPrize = 1_020_000L, Notes = Array.Empty<(Child, FamilyNote)>(),
            };
            string[] lines = EndingPresenter.Result(report, () => { }).Message.Split('\n');
            Assert.That(lines[0], Is.EqualTo("현금 −3,500,000원"));
            Assert.That(lines[1], Is.EqualTo("생활비 −4,200,000원 · 연금 +700,000원"));
            Assert.That(lines[2], Is.EqualTo("복권 당첨 +1,020,000원"));
        }

        // 생활비·연금이 모두 0이면 줄이 없어요 (예전 세이브, 짧은 묶음).
        [Test]
        public void ResultOmitsLineWhenZero()
        {
            Assert.That(ResultMessage(1_020_000L), Does.Not.Contain("생활비"));
            Assert.That(ResultMessage(0), Does.Not.Contain("생활비").And.Not.Contain("연금"));
        }

        // 대출 카드의 기간 글자: 새 대출(60달)만 "5년"이고, 합친 대출은 12의 배수여도(48달) 남은 달이에요.
        [TestCase(60, "5년")]
        [TestCase(59, "남은 59달")]
        [TestCase(48, "남은 48달")]
        [TestCase(12, "남은 12달")]
        public void LoanCardTermText(int months, string term)
        {
            var offer = new LoanOffer { Amount = 1_000_000, Months = months, Rate = 0.05, Monthly = 20_000 };

            WorkCardData card = EndingPresenter.LoanCard(offer, () => { }, () => { });

            Assert.That(card.Message, Does.Contain($" · {term} · 연 5.0% · "));
            Assert.That(card.Title, Is.EqualTo("생활비가 모자라요"), "제목을 안 주면 노후 제목이에요");
        }

        // 남은 1달이면 "남은 1달 · 월 N원" 대신 마지막 납입을 적어요 (결정 544, C8).
        [Test]
        public void LoanCardLastMonthText()
        {
            var offer = new LoanOffer { Amount = 1_000_000, Months = 1, Rate = 0.05, Monthly = 1_234_567 };

            WorkCardData card = EndingPresenter.LoanCard(offer, () => { }, () => { });

            Assert.That(card.Message, Does.StartWith("대출 1,000,000원 · 다음 월급날에 1,234,567원을 모두 갚아요 · 연 5.0%"));
            Assert.That(card.Message, Does.Not.Contain("남은 1달").And.Not.Contain(" · 월 "));
            Assert.That(card.Message, Does.EndWith("\n안 받으면 여기서 인생이 끝나요"));
        }

        // 한 칸도 못 보내고(또는 한 해 안에서) 멈춘 결과 카드는 나이가 같아서 제목에 나이를 하나만 적어요.
        [TestCase(60, 60, "60세")]
        [TestCase(60, 65, "60세 → 65세")]
        public void ResultTitleNamesSingleAge(int from, int to, string title)
        {
            var report = new BundleReport { FromAge = from, ToAge = to, Notes = Array.Empty<(Child, FamilyNote)>() };

            Assert.That(EndingPresenter.Result(report, () => { }).Title, Is.EqualTo(title));
        }

        // 노후 카드 머리 줄: 생활비는 65세 전에도 보이고, 연금은 65세부터예요 (결정 532).
        [Test]
        public void OldAgeHeadShowsLiving()
        {
            WorkPlay play = WorkPlay.Begin();
            var session = new RetirementSession(play.School, new FinanceSession(play.School, new FakeRandom()),
                3_000_000, play.School.FindChoice(WorkSession.RestId), new FakeRandom());
            Assert.That(OldAgeHead(session, play.School), Does.Contain("생활비 월 2,100,000원 · 소득 공백"));
            while (play.School.Age < RetirementRules.PensionAge)
            {
                play.School.AddLeaveYear();
            }

            string pension = $"연금 월 {UiText.Number(session.Pension)}원";
            Assert.That(OldAgeHead(session, play.School), Does.Contain($"생활비 월 2,100,000원 · {pension}"));
        }

        private static string OldAgeHead(RetirementSession session, SchoolLifeSession school)
        {
            Action none = () => { };
            RetireActivity[] picks = { RetireActivity.HealthCare, RetireActivity.HealthCare, RetireActivity.HomeRest };
            return EndingPresenter.OldAge(session, picks, school, false, i => { }, none, none, none, none).Message;
        }

        // 대표도 100세가 되는 결산에서 은퇴해 곧바로 마무리예요. 카드 없이 적고 정년퇴직은 아니에요 (결정 507).
        [Test]
        public void CeoRetiresAt100StraightToFinal()
        {
            JobPlay jobs = CeoAt99(out WorkSession work);
            Assert.That(work.FullTenure, Is.True, "정년퇴직을 뺄 근속이에요");
            using (TownRig rig = Rig(jobs, work))
            {
                JobFlowTests.PrepSlots(jobs);
                jobs.School.Gauges.Set(GaugeType.Health, 100);
                jobs.School.Gauges.Set(GaugeType.Mental, 100);
                rig.Call("NextSlot");
                rig.Call("OnYearEndConfirmed");
                Assert.That(work.IsRetired && !work.Resigned, Is.True);
                Assert.That(jobs.School.Age, Is.EqualTo(100));
                Assert.That(Title(rig), Is.Null, "끝난 판은 묻지 않아요");
                Assert.That(Ledger(rig).Filled, Is.EqualTo(new[] { EndingKind.Ceo, EndingKind.HappyOld }));
                Assert.That(FinalTexts(rig), Does.Contain("인생 마무리").And.Contain("대표"));
                Assert.That(rig.Reload().Data.life.in_progress, Is.False);
            }
        }

        // 꺼 둔 동안은 결산 앞에서 멈춰서 100세를 넘지 않아요 (결정 507).
        [Test]
        public void OfflineStopsBeforeThe100YearSettle()
        {
            JobPlay jobs = CeoAt99(out WorkSession work);
            using (TownRig rig = Rig(jobs, work))
            {
                Ledger(rig).Record(new[] { EndingKind.Ceo }); // 안 답한 카드가 진행을 막지 않게
                AwayForEightHours(rig);
                AwayForEightHours(rig);
                Assert.That(work.YearEndPending, Is.True);
                Assert.That(jobs.School.Age, Is.EqualTo(100));
                rig.Call("OnYearEndConfirmed");
                Assert.That(FinalTexts(rig), Does.Contain("인생 마무리"));
            }
        }

        // 돈 세션이 없는 예전 직장 세이브는 노후 대신 마무리예요.
        [Test]
        public void RetiredWithoutFinanceGoesFinal()
        {
            JobPlay jobs = Hired(out WorkSession work, 59);
            using (TownRig rig = TownRig.WithPlay(jobs, work))
            {
                SettleYear(rig, jobs);
                Assert.That(FinalTexts(rig), Does.Contain("인생 마무리").And.Contain("60세 인생"));
                Assert.That(() => rig.Call("Update"), Throws.Nothing);
            }
        }

        // 끝난 판(100세·두 번째 0)은 묻지 않고 남은 엔딩을 적어요 (G12).
        [Test]
        public void LifeOverSettlesWithoutCard()
        {
            JobPlay jobs = Ceo(out WorkSession work);
            while (jobs.School.Age < 99)
            {
                jobs.School.AddLeaveYear();
            }

            using (TownRig rig = Rig(jobs, work))
            {
                work.ReserveRetirement();
                SettleYear(rig, jobs); // 100세에 은퇴
                Assert.That(jobs.School.Age, Is.EqualTo(100));
                Assert.That(Ledger(rig).Filled, Has.Member(EndingKind.Ceo));
                Assert.That(Title(rig), Is.Null);
                Assert.That(FinalTexts(rig), Does.Contain("인생 마무리").And.Contain("대표"));
            }
        }

        [Test]
        public void OfflineDoesNothingWhenRetired()
        {
            using (TownRig rig = Retired(out JobPlay jobs, out _))
            {
                rig.Call("CloseWorkCard");
                Assert.That((bool)rig.Call("TimeRuns"), Is.False);
                int slots = jobs.School.SlotsDone;
                long money = jobs.School.Money;
                AwayForEightHours(rig);
                Assert.That(jobs.School.SlotsDone, Is.EqualTo(slots));
                Assert.That(jobs.School.Money, Is.EqualTo(money));
            }
        }

        [Test]
        public void OfflineStopsAtUnansweredEnding()
        {
            JobPlay jobs = Hired(out WorkSession work);
            jobs.School.AddMoney(FireMoney);
            using (TownRig rig = Rig(jobs, work))
            {
                int slots = jobs.School.SlotsDone;
                AwayForEightHours(rig);
                Assert.That(jobs.School.SlotsDone, Is.EqualTo(slots));
                Assert.That(Title(rig), Is.EqualTo(EndingTitle));
            }
        }

        [Test]
        public void CeoRetireButtonOnlyForCeo()
        {
            JobPlay jobs = Ceo(out WorkSession work);
            using (TownRig rig = Rig(jobs, work))
            {
                rig.Call("OpenMenu");
                Click(rig, "은퇴하기");
                Click(rig, "은퇴 예약하기");
                Assert.That(work.RetirePending, Is.True);
                rig.Call("OpenMenu");
                Assert.That(Buttons(rig), Does.Not.Contain("은퇴하기"));
                Click(rig, "은퇴 취소");
                Assert.That(work.RetirePending, Is.False);
                Assert.That(Buttons(rig), Does.Contain("은퇴하기"));
            }
        }

        [Test]
        public void MenuCancelShowsForFireReservationOnly()
        {
            JobPlay jobs = Hired(out WorkSession work);
            using (TownRig rig = Rig(jobs, work))
            {
                rig.Call("OpenMenu");
                Assert.That(Buttons(rig), Does.Not.Contain("은퇴하기").And.Not.Contain("은퇴 취소"));
                work.ReserveRetirement();
                rig.Call("OpenMenu");
                Assert.That(Buttons(rig), Does.Contain("은퇴 취소"));
            }
        }

        [Test]
        public void JobPrepAt60GoesOldAge()
        {
            JobPlay jobs = Hired(out WorkSession work, 58);
            JobFlowTests.PrepSlots(jobs);
            work.RequestResign();
            work.Settle();
            jobs.Job.Rejoin(work.TotalYears);
            jobs.Job.ChooseCareer(Career.Office);
            JobFlowTests.PrepSlots(jobs);
            using (TownRig rig = Rig(jobs, work))
            {
                rig.Call("NextSlot");
                Assert.That(work.IsRetired && work.Resigned, Is.True);
                Assert.That(Title(rig), Is.EqualTo(OldAgeTitle));
                Assert.That(HudTexts(rig), Does.Contain($"{rig.Session.Age}세 · 은퇴").And.Contain("본가"), "결정 522");
                Assert.That(Ledger(rig).Filled, Is.Empty, "취준 해의 은퇴는 정년퇴직이 아니에요");
                CheckMoneyAndMenuComeBack(rig);
                Click(rig, "5년 보내기");
                CloseResult(rig);
                rig.Call("SaveLife");
                using (TownRig resumed = TownRig.Resumed(rig.Files))
                {
                    Assert.That(Title(resumed), Is.EqualTo(OldAgeTitle));
                }
            }
        }

        [Test]
        public void RetirementWordingForReservedAndCeo()
        {
            JobPlay jobs = Hired(out WorkSession work, 40);
            for (var year = 0; year < 10; year++)
            {
                JobFlowTests.PrepSlots(jobs);
                work.Settle();
            }

            work.ReserveRetirement();
            JobFlowTests.PrepSlots(jobs);
            var presenter = new WorkPresenter(jobs.School, work, jobs.Rules);
            string reserved = presenter.ResignConfirm(() => { }, () => { }).Message;
            Assert.That(reserved, Does.Contain("은퇴").And.Not.Contain("정년퇴직은"));
            string yearEnd = string.Join("\n", presenter.YearEnd(p => { }, () => { }).Lines);
            Assert.That(yearEnd, Does.Contain("은퇴예요").And.Not.Contain("정년퇴직"));
            JobPlay ceo = CeoAt99(out WorkSession boss);
            string resign = new WorkPresenter(ceo.School, boss, ceo.Rules).ResignConfirm(() => { }, () => { }).Message;
            Assert.That(resign, Does.Contain("대표는 정년이 없어요").And.Not.Contain("정년퇴직은"));
            boss.RequestResign();
            JobFlowTests.PrepSlots(ceo);
            YearEndReport last = boss.Preview();
            Assert.That(last.Retired && !last.Resigned, Is.True, "100세에는 사직이 아니라 은퇴예요");
            var bossPresenter = new WorkPresenter(ceo.School, boss, ceo.Rules);
            string lastYear = string.Join("\n", bossPresenter.YearEnd(p => { }, () => { }).Lines);
            Assert.That(lastYear, Does.Contain("은퇴예요").And.Not.Contain("정년퇴직"));
        }

        private static void CheckMoneyAndMenuComeBack(TownRig rig)
        {
            var money = rig.Get<MoneyMenuView>("_moneyMenu");
            Click(rig, "돈 관리");
            Assert.That(money.gameObject.activeSelf, Is.True);
            rig.Call("CloseMoneyMenu");
            rig.Call("Update");
            Assert.That(Title(rig), Is.EqualTo(OldAgeTitle), "[돈]을 닫으면 돌아와요");
            Click(rig, "메뉴");
            Assert.That(Title(rig), Is.EqualTo("메뉴"));
            Click(rig, "닫기");
            rig.Call("Update");
            Assert.That(Title(rig), Is.EqualTo(OldAgeTitle), "[메뉴]를 닫으면 돌아와요");
        }

        // ---- 판 만들기 ----

        // 고졸로 ageAtHire세에 사원으로 입사한 판이에요. 첫 승진이 멀어서(20년) 시험이 끼지 않아요.
        internal static JobPlay Hired(out WorkSession work, int ageAtHire = 21, Career career = Career.Office,
            int firstYears = 20)
        {
            JobPlay jobs = JobPlay.HighSchoolOnly("female");
            for (var age = 21; age < ageAtHire; age++)
            {
                jobs.School.AddLeaveYear();
            }

            jobs.ReachSeason(career);
            Assert.That(jobs.ApplyAndDecide("E", true).Hired, Is.True);
            WorkStart start = WorkStart.From(jobs.Job.ConfirmHire());
            start.FirstPromotionYears = firstYears;
            jobs.School.AddGauge(JobPrepRules.CareerAbility(career, Education.HighSchool), 100);
            work = new WorkSession(jobs.School, start, new LoanLedger());
            WorkFlow.Start(jobs.Job, work);
            return jobs;
        }

        // 해마다 시험 만점으로 대표(관리 트랙 6단계)가 된 판이에요.
        internal static JobPlay Ceo(out WorkSession work)
        {
            JobPlay jobs = Hired(out work, career: Career.Developer, firstYears: 1);
            for (var year = 0; year < 40 && !work.IsCeo; year++)
            {
                CeoYear(jobs, work);
            }

            Assert.That(work.IsCeo && !work.IsRetired, Is.True);
            return jobs;
        }

        internal static JobPlay CeoAt99(out WorkSession work)
        {
            JobPlay jobs = Ceo(out work);
            while (jobs.School.Age < 99)
            {
                jobs.School.AddLeaveYear();
            }

            return jobs;
        }

        private static void CeoYear(JobPlay jobs, WorkSession work)
        {
            foreach (GaugeType type in GaugeTypes.Survival)
            {
                jobs.School.Gauges.Set(type, 100); // 40년 동안 0이 쌓여 입원 칸·조기 종료가 되지 않게
            }

            JobFlowTests.PrepSlots(jobs);
            if (work.ExamDue)
            {
                work.RecordExam(100);
            }

            work.Settle();
            if (work.TrackPending)
            {
                work.ChooseTrack(WorkTrack.Management);
            }

            if (work.ServerOfferPending)
            {
                work.ChooseServers(false);
            }
        }

        internal static TownRig Rig(JobPlay jobs, WorkSession work)
        {
            TownRig rig = TownRig.WithPlay(jobs, work);
            rig.Call("AttachFinance", new FinanceSession(jobs.School, new SystemRandom(1)));
            return rig;
        }

        // 59세에 입사해 첫 결산(60세)에 정년 나이로 은퇴한 판이에요 (근속 1년이라 뱃지는 없어요).
        internal static TownRig Retired(out JobPlay jobs, out WorkSession work)
        {
            jobs = Hired(out work, 59);
            TownRig rig = Rig(jobs, work);
            SettleYear(rig, jobs);
            return rig;
        }

        // 한 해를 결산하고, 은퇴한 해면 송별회 카드(게시판 76)를 닫아요.
        internal static void SettleYear(TownRig rig, JobPlay jobs)
        {
            SettleOnly(rig, jobs);
            if (Title(rig) == "송별회")
            {
                Click(rig, "고마웠어요");
            }
        }

        // 결산만 하고 뜬 카드는 그대로 둬요.
        internal static void SettleOnly(TownRig rig, JobPlay jobs)
        {
            JobFlowTests.PrepSlots(jobs);
            rig.Call("NextSlot");
            rig.Call("OnYearEndConfirmed");
        }

        // 카드에 답해 이미 시작한 칸을 마치고 남은 세 칸을 지나 결산해요.
        private static void FinishYearFromRunningSlot(TownRig rig, JobPlay jobs)
        {
            ChoiceData rest = jobs.School.FindChoice(JobPrepRules.RestId);
            jobs.School.ChooseAtPlace(Places.Of(rest), rest);
            rig.Loop.Finish(Place.Home);
            for (var i = 1; i < GameCalendar.SlotsPerYear; i++)
            {
                jobs.Do(JobPrepRules.RestId);
            }

            rig.Call("NextSlot");
            rig.Call("OnYearEndConfirmed");
        }

        // 노후에 핸드폰 뒤의 장소 단추는 안 눌려요: 직장용 워라밸 카드가 열리지 않아요 (게시판 3-5).
        [Test]
        public void RetiredTownPlacesIgnoreTaps()
        {
            using (TownRig rig = Retired(out _, out _))
            {
                Popup(rig).Hide();
                rig.Call("ShowPhone", PhoneApp.Home);
                rig.Call("OnPlaceTapped", Place.Playground);
                Assert.That(Title(rig), Is.Null);
                rig.Get<PhoneView>("_phoneView").Close();
                rig.Call("OnPlaceTapped", Place.Playground);
                Assert.That(Title(rig), Is.Null, "핸드폰을 닫아도 은퇴한 판이에요");
            }
        }

        internal static void AwayForEightHours(TownRig rig)
        {
            var clock = (FakeClock)rig.Get<IClock>("_clock");
            rig.Call("OnApplicationPause", true);
            clock.UtcNow = clock.UtcNow.AddHours(8);
            rig.Call("OnApplicationPause", false);
        }

        // ---- 카드 읽기 ----

        private static WorkCardPopup Popup(TownRig rig) => rig.Get<WorkCardPopup>("_workCard");

        internal static string Title(TownRig rig) => Text(rig, 0);

        internal static string Message(TownRig rig) => Text(rig, 1);

        private static string Text(TownRig rig, int index) => Popup(rig).gameObject.activeSelf
            ? Popup(rig).GetComponentsInChildren<TMP_Text>()[index].text : null;

        internal static string[] Buttons(TownRig rig) => Popup(rig).GetComponentsInChildren<ClayButton>()
            .Select(b => b.GetComponentInChildren<TMP_Text>().text).ToArray();

        internal static void Click(TownRig rig, string label)
        {
            Popup(rig).Clock = () => s_now += 10f;
            rig.Set("_locked", false);
            ClayButton button = Popup(rig).GetComponentsInChildren<ClayButton>()
                .FirstOrDefault(b => b.GetComponentInChildren<TMP_Text>().text == label);
            Assert.That(button, Is.Not.Null, $"[{label}] 버튼이 없어요: {Title(rig)}");
            button.GetComponentInChildren<Button>().onClick.Invoke();
        }

        // 생활비 단계 버튼의 글자예요. 돈이 떨어지는 나이가 붙어요 (게시판 77).
        internal static string SpendingButton(TownRig rig) => Buttons(rig).Single(b => b.StartsWith("생활비 "));

        // 묶음을 끝까지 보낸 결과 카드를 닫고, 이어 뜬 이야기(게시판 76)에서 첫 고르기를 눌러요.
        internal static void CloseResult(TownRig rig)
        {
            Click(rig, "확인");
            Assert.That(Buttons(rig).Length, Is.EqualTo(2), "이야기 카드예요");
            Click(rig, Buttons(rig)[0]);
        }

        private static string[] HudTexts(TownRig rig) =>
            rig.Grade.Hud.GetComponentsInChildren<TMP_Text>().Select(t => t.text).ToArray();

        internal static EndingLedger Ledger(TownRig rig) => rig.Get<EndingLedger>("_endings");

        internal static string[] Achievements(TownRig rig) => rig.Saves.Data.account.achievements.ToArray();

        internal static string FinalTexts(TownRig rig)
        {
            var final = rig.Get<FinalView>("_final");
            Assert.That(final.gameObject.activeSelf, Is.True, "마무리 화면이에요");
            return string.Join("\n", final.GetComponentsInChildren<TMP_Text>().Select(t => t.text));
        }
    }
}
