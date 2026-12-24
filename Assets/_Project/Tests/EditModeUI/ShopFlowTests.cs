using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NthLife.Characters;
using NthLife.DataModels;
using NthLife.Gauges;
using NthLife.Life;
using NthLife.Tests;
using NUnit.Framework;
using UnityEngine.UI;
using static NthLife.UI.Tests.EndingFlowTests;

namespace NthLife.UI.Tests
{
    // 자영업의 화면 흐름이에요 (게시판 13, 결정 655). 카드는 직장과 같은 창을 써요.
    public sealed partial class ShopFlowTests
    {
        private const double Usual = 0.5; // 흔들림도 불경기도 없어요
        private const double Slump = 0.0; // 늘 불경기라 적자예요

        private const string PickTitle = "어떤 가게를 열까요?";
        private const string SpotTitle = "어디에 열까요?";
        private const string YearTitle = "올해 장사 결산";
        private const string MoveTitle = "독립할까요?";
        private const string LossTitle = "여섯 달 이어 적자예요";

        // 진로에서 자영업을 골라 취준 해를 마친 판이에요. 돈은 4,000만 원이에요.
        private static TownRig AtPick(double roll, out JobPlay jobs, bool graduated = false, string gender = "female")
        {
            jobs = graduated ? JobPlay.Graduated(gender, 0.0) : JobPlay.HighSchoolOnly(gender, 0.0);
            jobs.Job.ShopUnlocked = true;
            jobs.Job.ChooseCareer(Career.Shop);
            for (var i = 0; i < GameCalendar.SlotsPerYear; i++)
            {
                jobs.Do(JobPrepRules.RestId);
            }

            TownRig rig = TownRig.WithPlay(jobs);
            rig.Set("_shopRandom", new ConstantRandom(roll));
            rig.Set("_shopEventRandom", new ConstantRandom(roll)); // 가게 사건 날짜도 고정해요
            jobs.School.AddMoney(40_000_000 - jobs.School.Money);
            rig.Call("NextSlot");
            return rig;
        }

        // 종류를 고른 다음 자리를 골라요 (결정 701). 첫 단추를 누르는 시험 도구에 맡기면 골목이 되니 늘 자리를 눌러요.
        private static void PickShop(TownRig rig, string kind, string spot = "상가")
        {
            Click(rig, kind);
            Click(rig, spot);
        }

        private static void PlayUntil(TownRig rig, string title)
        {
            PlayUntil(rig, () => Title(rig) == title);
            Assert.That(Title(rig), Is.EqualTo(title));
        }

        // 조건이 될 때까지 하루씩 지나요. 게이지는 가득 채워 입원 칸이 끼지 않게 하고, 다른 안내는 첫 단추로 닫아요.
        // 연말 업무함은 [모두 정리]로 닫아요 (일을 열면 돈이 바뀌어요).
        private static void PlayUntil(TownRig rig, Func<bool> done)
        {
            for (var i = 0; i < 3000 && !done(); i++)
            {
                if (Title(rig) != null)
                {
                    string[] buttons = Buttons(rig);
                    Click(rig, buttons.Contains("모두 정리") ? "모두 정리" : buttons[0]);
                }

                foreach (GaugeType type in GaugeTypes.Survival)
                {
                    rig.Session.Gauges.Set(type, 100);
                }

                if (rig.Loop.Slot == null)
                {
                    rig.Frame(TownLoop.MaxStep);
                    continue;
                }

                if (!rig.Loop.Arrived)
                {
                    rig.StepMap();
                }

                rig.PassDay();
            }

            Assert.That(done(), Is.True);
        }

        // 카드를 띄운 채 저장하고 다시 켜면 같은 카드가 떠요.
        private static void AssertCardComesBack(TownRig rig, string title)
        {
            rig.Call("SaveLife");
            using (TownRig again = TownRig.Resumed(rig.Files))
            {
                PlayUntil(again, title);
            }
        }

        private static ShopSession Shop(TownRig rig) => rig.Get<ShopSession>("_shop");

        private static FinanceSession Finance(TownRig rig) => rig.Get<FinanceSession>("_finance");

        [Test]
        public void NewAndResumedLivesCanChooseTheShop()
        {
            using (TownRig rig = TownRig.AtAcademy())
            {
                Assert.That(rig.Get<JobSearchSession>("_job").CanChoose(Career.Shop), Is.True);
                rig.Call("SaveLife");
                using (TownRig again = TownRig.Resumed(rig.Files))
                {
                    Assert.That(again.Get<JobSearchSession>("_job").CanChoose(Career.Shop), Is.True);
                }
            }
        }

        // 못 고를 때는 까닭을 적어요: 남은 가게 빚이 있어요 (결정 694). 병역 전에도 열 수 있어요 (결정 697).
        [Test]
        public void CareerPickSaysWhyTheShopIsClosed()
        {
            JobPlay male = JobPlay.HighSchoolOnly("male");
            male.Job.ShopUnlocked = true;
            Assert.That(Locked(male), Has.None.StartsWith("자영업"));

            JobPlay again = JobPlay.HighSchoolOnly("female");
            again.Job.ShopUnlocked = true;
            again.Job.ChooseCareer(Career.Shop);
            for (var i = 0; i < GameCalendar.SlotsPerYear; i++)
            {
                again.Do(JobPrepRules.RestId);
            }

            again.Job.OpenShop();
            again.Job.LeaveShop();
            Assert.That(Locked(again), Has.None.StartsWith("자영업"), "다시 열 수 있어요 (결정 696)");

            again.Job.ShopOwed = () => 1;
            Assert.That(Locked(again), Does.Contain("자영업 · 남은 가게 빚을 갚아야 열려요"));
        }

        private static List<string> Locked(JobPlay play) =>
            play.Presenter().CareerPick(career => { }, () => { }).Locked;

        [Test]
        public void PickCardListsShopsAndNextYearGoesBackToCareers()
        {
            using (TownRig rig = AtPick(Usual, out JobPlay jobs))
            {
                Assert.That(Title(rig), Is.EqualTo(PickTitle));
                Assert.That(Buttons(rig), Is.EqualTo(new[] { "분식집", "카페", "공방", "다음 해로" }));

                Click(rig, "다음 해로");

                Assert.That(jobs.Job.Phase, Is.EqualTo(JobPhase.PickCareer));
                Assert.That(Shop(rig), Is.Null);
            }
        }

        // 자리를 고르기 전에는 돈도 가게도 그대로예요. 되돌아가거나 이어 하면 종류부터 다시 골라요 (결정 701, R7).
        [Test]
        public void PickingAKindAsksForTheSpotBeforeSpendingAnything()
        {
            using (TownRig rig = AtPick(Usual, out JobPlay jobs))
            {
                Click(rig, "카페");

                Assert.That(Title(rig), Is.EqualTo(SpotTitle));
                Assert.That(Buttons(rig), Is.EqualTo(new[] { "골목", "상가", "역세권", "다시 고를게요" }));
                Assert.That((Shop(rig), rig.Session.Money, jobs.Job.Phase),
                    Is.EqualTo(((ShopSession)null, 40_000_000L, JobPhase.Preparing)));
                AssertCardComesBack(rig, PickTitle);
                Click(rig, "다시 고를게요");
                Assert.That(Title(rig), Is.EqualTo(PickTitle));
                Assert.That((Shop(rig), rig.Session.Money), Is.EqualTo(((ShopSession)null, 40_000_000L)));
            }
        }

        [TestCase("골목", ShopSpot.Alley)]
        [TestCase("역세권", ShopSpot.Station)]
        public void TheYearEndCardNamesThePickedSpot(string label, ShopSpot spot)
        {
            using (TownRig rig = AtPick(Usual, out _))
            {
                PickShop(rig, "카페", label);
                Assert.That(Shop(rig).Books.Spot, Is.EqualTo(spot));

                PlayUntil(rig, YearTitle);

                Assert.That(Message(rig), Does.StartWith($"카페 · 작은 가게 · {label}"));
                AssertCardComesBack(rig, YearTitle);
            }
        }

        [Test]
        public void OpeningStartsFinanceAndSurvivesReload()
        {
            using (TownRig rig = AtPick(Usual, out _))
            {
                PickShop(rig, "카페");
                Click(rig, "본가에 남기");

                Assert.That((Shop(rig).State, rig.Loop.Slot != null, Finance(rig) != null),
                    Is.EqualTo((ShopState.Open, true, true)));
                using (TownRig again = TownRig.Resumed(rig.Files))
                {
                    Assert.That((Shop(again).State, Finance(again) != null), Is.EqualTo((ShopState.Open, true)));
                    again.Call("OpenMoneyMenu", MoneyTab.Saving);
                    Assert.That(again.Get<MoneyMenuView>("_moneyMenu").gameObject.activeSelf, Is.True);
                }
            }
        }

        // 직장의 낮처럼 낮에는 내 가게 장면이에요 (설계 18장).
        [Test]
        public void DaytimeShowsMyShop()
        {
            using (TownRig rig = AtPick(Usual, out _))
            {
                PickShop(rig, "공방");
                rig.StepMap();
                rig.Frame(0f);

                Assert.That(rig.Map.CurrentScene, Is.EqualTo("shop"));
                rig.GoOffWork();
                Assert.That(rig.Map.CurrentScene, Is.Not.EqualTo("shop"));
            }
        }

        // 대학을 나온 사람은 학자금 대출이 대학 쪽이에요. 가게를 열고 한 해를 결산해도 이어 해져요.
        [Test]
        public void GraduateRunsAShopYear()
        {
            using (TownRig rig = AtPick(Usual, out JobPlay jobs, true))
            {
                jobs.Univ.Loan.Borrow(3_000_000);
                PickShop(rig, "공방");
                PlayUntil(rig, "올해 장사 결산");
                Click(rig, "확인");
                int left = rig.Get<ShopSession>("_shop").StudentLoan.Balance;
                Assert.That(left, Is.LessThan(3_000_000), "결산 때 갚아요");
                rig.Call("SaveLife");
                using (TownRig again = TownRig.Resumed(rig.Files))
                {
                    ShopSession shop = again.Get<ShopSession>("_shop");
                    Assert.That((shop.State, shop.StudentLoan.Balance), Is.EqualTo((ShopState.Open, left)));
                }
            }
        }

        [Test]
        public void PaydaysRunTheShopUntilTheYearEndCard()
        {
            using (TownRig rig = AtPick(Usual, out _))
            {
                PickShop(rig, "카페");

                PlayUntil(rig, YearTitle);

                Assert.That((Shop(rig).Startup.MonthsLeft, Shop(rig).Books.Years.Count), Is.EqualTo((48, 0)));
                Click(rig, "확인");
                Assert.That((Shop(rig).State, Shop(rig).Books.Years.Count, rig.Loop.Slot != null),
                    Is.EqualTo((ShopState.Open, 1, true)));
            }
        }

        [Test]
        public void ClosingAfterLossesGoesBackToJobsAndHiringKeepsTheFinance()
        {
            using (TownRig rig = AtPick(Slump, out JobPlay jobs))
            {
                PickShop(rig, "카페");
                FinanceSession finance = Finance(rig);
                Assert.That(finance.PutDeposit(1_000_000), Is.True);

                PlayUntil(rig, LossTitle);
                AssertCardComesBack(rig, LossTitle);
                Click(rig, "가게 접기");
                Assert.That(Shop(rig).State, Is.EqualTo(ShopState.Closed));
                using (TownRig again = TownRig.Resumed(rig.Files))
                {
                    Assert.That(Shop(again).State, Is.EqualTo(ShopState.Closed));
                }

                PlayUntil(rig, YearTitle);
                AssertCardComesBack(rig, YearTitle);
                Assert.That(Message(rig), Does.Contain("가게 문을 닫았어요"));
                Click(rig, "확인");

                Assert.That((Shop(rig).State, jobs.Job.Phase), Is.EqualTo((ShopState.Left, JobPhase.PickCareer)));
                long deposit = finance.Deposit.Balance; // 결산에서 이자가 붙었어요
                using (TownRig again = TownRig.Resumed(rig.Files))
                {
                    Assert.That((Shop(again).State, Finance(again).Deposit.Balance),
                        Is.EqualTo((ShopState.Left, deposit)));
                }

                jobs.ReachSeason(Career.Office);
                Assert.That(jobs.ApplyAndDecide("C", true).Hired, Is.True);
                rig.Call("ShowJoin");
                rig.Call("StartWork");

                Assert.That(Finance(rig), Is.SameAs(finance), "돈 세션은 이어 써요");
                Assert.That(finance.Deposit.Balance, Is.EqualTo(deposit));
                Assert.That(rig.Get<WorkSession>("_work"), Is.Not.Null);
                using (TownRig again = TownRig.Resumed(rig.Files))
                {
                    Assert.That((Shop(again).State, again.Get<WorkSession>("_work") != null),
                        Is.EqualTo((ShopState.Left, true)));
                }

                long left = Shop(rig).Startup.Balance;
                PlayUntil(rig, () => Shop(rig).Startup.Balance < left); // 취업한 뒤에도 남은 창업 대출을 갚아요
                Assert.That(Finance(rig), Is.SameAs(finance));
            }
        }

        // 60세 카드도 [가게 넘기기]도 없어요. 100세 결산에서 가게를 넘기고 인생이 끝나요 (결정 673·675).
        [Test]
        public void BrandOwnerKeepsSellingUntilAHundred()
        {
            using (TownRig rig = AtPick(Usual, out _))
            {
                PickShop(rig, "카페");
                Shop(rig).Books.Stage = 3; // 브랜드
                PlayUntil(rig, "엔딩 조건을 채웠어요");
                Assert.That(Message(rig), Does.StartWith("우리 동네 브랜드"));
                Assert.That(Buttons(rig), Is.EqualTo(new[] { "여기서 끝내기", "더 살아 보기" }));
                Click(rig, "더 살아 보기");
                while (rig.Session.Age < 60)
                {
                    rig.Session.AddLeaveYear();
                }

                PlayUntil(rig, YearTitle);
                Click(rig, "확인");
                Assert.That(Shop(rig).State, Is.EqualTo(ShopState.Open), "60세에도 그대로 장사해요");
                rig.Call("OpenMenu");
                Assert.That(Buttons(rig), Has.None.EqualTo("가게 넘기기"));
                Click(rig, "닫기");

                while (rig.Session.Age < 99)
                {
                    rig.Session.AddLeaveYear();
                }

                PlayUntil(rig, () => Shop(rig).State == ShopState.Retired);
                Assert.That(rig.Get<FinalView>("_final").gameObject.activeSelf, Is.True);
            }
        }

        // 첫 입사처럼 이사 카드가 뜨고, 첫 취업 코인은 없어요 (93차 결정 689).
        [Test]
        public void OpeningAsksAboutMovingAndPaysNoHireCoin()
        {
            using (TownRig rig = AtPick(Usual, out _))
            {
                PickShop(rig, "카페");

                Assert.That(Title(rig), Is.EqualTo(MoveTitle));
                Assert.That(rig.Get<LifeCoins>("_coins").ForMoment(CoinMoment.Hired), Is.EqualTo(LifeCoins.MomentBonus),
                    "첫 취업 코인을 아직 안 줬어요");
                AssertCardComesBack(rig, MoveTitle);
            }
        }

        // 결산 바로 뒤에 접으면 접은 해의 남은 달이 없어요. 바로 취업 준비예요 (결정 655).
        [Test]
        public void ClosingRightAfterTheYearEndGoesStraightToJobs()
        {
            using (TownRig rig = AtPick(Usual, out JobPlay jobs))
            {
                PickShop(rig, "카페");
                PlayUntil(rig, YearTitle);
                ShopBooks books = Shop(rig).Books;
                books.Restore(false, 0, true, false, new List<long>(books.Years));
                Click(rig, "확인");
                Assert.That(Title(rig), Is.EqualTo(LossTitle));
                int slots = rig.Session.SlotsDone;

                Click(rig, "가게 접기");

                Assert.That((Shop(rig).State, jobs.Job.Phase, rig.Session.SlotsDone),
                    Is.EqualTo((ShopState.Left, JobPhase.PickCareer, slots)));
                using (TownRig again = TownRig.Resumed(rig.Files))
                {
                    Assert.That(Shop(again).State, Is.EqualTo(ShopState.Left));
                }
            }
        }

        // 결산 때 59세 이상이면 바로 은퇴해요. 해 중간에 접으면 결산 때 한 살 더 먹어요.
        [TestCase(58, false, "다시 취업")]
        [TestCase(59, false, "은퇴")]
        [TestCase(57, true, "다시 취업")]
        [TestCase(58, true, "은퇴")]
        public void LossCardSaysWhatClosingLeadsTo(int age, bool midYear, string expected)
        {
            using (TownRig rig = AtPick(Usual, out _))
            {
                PickShop(rig, "카페");
                if (midYear)
                {
                    PlayUntil(rig, () => !rig.Session.IsYearComplete);
                }

                while (rig.Session.Age < age)
                {
                    rig.Session.AddLeaveYear();
                }

                Assert.That(ShopPresenter.Loss(Shop(rig), () => { }, () => { }).Message, Does.Contain(expected));
            }
        }

        // 은퇴한 뒤에는 돈이 생겨도 저절로 안 갚아요. [돈]의 [가게 빚 갚기]로 갚아요 (결정 672, 93차 676).
        [Test]
        public void RetiredOwnerRepaysShopDebtWithTheButton()
        {
            using (TownRig rig = AtPick(Slump, out _))
            {
                PickShop(rig, "카페");
                Assert.That(Finance(rig).PutDeposit(30_000_000), Is.True);
                rig.Session.AddMoney(-rig.Session.Money);
                PlayUntil(rig, LossTitle);
                while (rig.Session.Age < 59)
                {
                    rig.Session.AddLeaveYear();
                }

                Click(rig, "가게 접기");
                PlayUntil(rig, () => Shop(rig).State == ShopState.Retired);
                long owed = Shop(rig).Liabilities;
                Assert.That((Shop(rig).Debt > 0, rig.Session.Money), Is.EqualTo((true, 0L)), "빚이 남고 현금은 없어요");

                rig.Call("OnMoneyTake", 30_000_000L);
                Assert.That(Shop(rig).Liabilities, Is.EqualTo(owed), "저절로 안 갚아요");

                rig.Call("OnMoneyPayShop", 1_000_000L);

                Assert.That((Shop(rig).Liabilities, rig.Session.Money),
                    Is.EqualTo((owed - 1_000_000, 29_000_000L)));
            }
        }

        private static HudBar Hud(TownRig rig) => rig.Get<GradeView>("_grade").Hud;

        // 가게 주인은 직장인이 아니에요: 동료 문자, 늘 닫힌 직장 버튼이 없고, [돈] 말풀이는 가게 월급날 뒤에 나와요.
        [Test]
        public void OwnerIsNotAnEmployee()
        {
            using (TownRig rig = AtPick(Usual, out _))
            {
                PickShop(rig, "카페");
                Assert.That(Private<PhoneStage>(rig.Controller, "CurrentPhoneStage"), Is.EqualTo(PhoneStage.Free));
                Button[] places = Private<Button[]>(rig.Map, "_places");
                Assert.That(places.Select(p => p.gameObject.activeSelf),
                    Is.EqualTo(new[] { true, true, false, false, false, true }));
                Assert.That(MoneyWordMet(rig), Is.False);

                PlayUntil(rig, () => Shop(rig).Startup.MonthsLeft == 59);

                Assert.That(MoneyWordMet(rig), Is.True);
            }
        }

        private static bool MoneyWordMet(TownRig rig) =>
            (((bool met, string text))rig.Call("NewWord", 4, new AccountData())).met;

        private static T Private<T>(object target, string name)
        {
            const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Instance;
            FieldInfo field = target.GetType().GetField(name, flags);
            return (T)(field != null ? field.GetValue(target)
                : target.GetType().GetProperty(name, flags).GetValue(target));
        }

        // 월급날 글자는 생활비와 창업 대출까지 뺀 실제 증감이에요. 돈이 없어 빚이 늘어도 보여요.
        [TestCase(Usual, "가게 +₩")]
        [TestCase(Slump, "가게 빚 +₩")]
        public void PaydayTextShowsWhatReallyChanged(double roll, string start)
        {
            using (TownRig rig = AtPick(roll, out _))
            {
                PickShop(rig, "카페");
                rig.Session.AddMoney(-rig.Session.Money);

                PlayUntil(rig, () => Shop(rig).Startup.MonthsLeft == 59);

                Assert.That(Hud(rig).MoneyFloatText, Does.StartWith(start));
            }
        }

        // 칸 끝 글자는 직장 월급처럼 가게 월급날의 돈을 빼요 (결정 411).
        [Test]
        public void SlotEndTextLeavesOutShopPay()
        {
            using (TownRig rig = AtPick(Usual, out _))
            {
                PickShop(rig, "카페");
                var presenter = rig.Get<PrototypePresenter>("_presenter");
                presenter.Snapshot();
                int slot = rig.Session.SlotsDone % GameCalendar.SlotsPerYear;
                int payday = Enumerable.Range(0, GameCalendar.DaysIn(slot))
                    .First(d => GameCalendar.Date(slot, d).day == WorkRules.PayDay);

                rig.Call("PassFreeDay", payday);

                Assert.That(Shop(rig).Startup.MonthsLeft, Is.EqualTo(59));
                Assert.That(presenter.FloatText(), Does.Not.Contain("돈"));
                rig.Call("SaveLife"); // 뺀 값이 음수로 저장돼도 이어 해요
                using (TownRig again = TownRig.Resumed(rig.Files))
                {
                    Assert.That(Shop(again).Startup.MonthsLeft, Is.EqualTo(59));
                    Assert.That(again.Get<PrototypePresenter>("_presenter").FloatText(), Does.Not.Contain("돈"));
                }
            }
        }

        // 가게를 접은 해의 남은 달에는 창업 대출을 다 갚았어도 생활비가 나가고 그만큼 글자로 떠요 (93차 결정 690).
        [Test]
        public void ClosedShopPaydayShowsTheLivingCost()
        {
            using (TownRig rig = AtPick(Usual, out _))
            {
                PickShop(rig, "카페");
                Shop(rig).Close();
                Shop(rig).Startup.PayOff(Shop(rig).Startup.Balance);
                int slot = rig.Session.SlotsDone % GameCalendar.SlotsPerYear;
                int payday = Enumerable.Range(0, GameCalendar.DaysIn(slot))
                    .First(d => GameCalendar.Date(slot, d).day == WorkRules.PayDay);

                rig.Call("PassFreeDay", payday);

                Assert.That(Hud(rig).MoneyFloatText, Does.StartWith("가게 −₩"));
            }
        }

        // 값이 없는 단골집 확장도 알려요. "−₩0"은 안 붙여요 (결정 704).
        [TestCase(1, 84, "가게를 넓혔어요 (2호점) −₩20,000,000")]
        [TestCase(0, 36, "가게를 넓혔어요 (단골집)")]
        public void ExpandingSaysSo(int stage, int regulars, string line)
        {
            using (TownRig rig = AtPick(Usual, out _))
            {
                PickShop(rig, "카페");
                PlayUntil(rig, YearTitle);
                ShopBooks books = Shop(rig).Books;
                books.Stage = stage;
                books.Regulars = regulars;
                books.YearProfit = 43_200_000;
                rig.Session.AddMoney(30_000_000);
                Hud(rig).DropFloat(); // 시험에서는 앞 월급날 글자가 시간이 지나도 안 사라져요

                Click(rig, "확인");
                PlayUntil(rig, () =>
                {
                    if (Hud(rig).MoneyFloatText.Contains("넓혔어요"))
                    {
                        return true;
                    }

                    Hud(rig).DropFloat(); // 다른 글자가 먼저 뜨면 시험에서는 안 사라져 확장 안내를 막아요
                    return false;
                });

                Assert.That(Hud(rig).MoneyFloatText, Is.EqualTo(line));
            }
        }

        // 공방은 늘 불경기면 넷째 달에 빚이 창업 자금을 넘어요. 예금을 깨고 장사를 이어 가며 알려 줘요 (결정 702).
        private static FinanceSession BrokeWorkshopWithDeposit(TownRig rig)
        {
            PickShop(rig, "공방");
            Click(rig, "본가에 남기");
            Assert.That(Finance(rig).PutDeposit(30_000_000), Is.True);
            rig.Session.AddMoney(-rig.Session.Money);
            return Finance(rig);
        }

        private const string Broke = "예금·주식 ₩";

        [Test]
        public void DebtOverTheLineBreaksTheDepositAndSaysSo()
        {
            using (TownRig rig = AtPick(Slump, out _))
            {
                FinanceSession finance = BrokeWorkshopWithDeposit(rig);

                PlayUntil(rig, () =>
                {
                    if (Hud(rig).MoneyFloatText.StartsWith(Broke))
                    {
                        return true;
                    }

                    Hud(rig).DropFloat();
                    return false;
                });

                Assert.That(Hud(rig).MoneyFloatText, Does.EndWith("으로 메웠어요"));
                Assert.That((Shop(rig).State, finance.Deposit.Balance < 30_000_000),
                    Is.EqualTo((ShopState.Open, true)));
            }
        }

        [Test]
        public void OfflineSummarySaysTheDepositWasBroken()
        {
            using (TownRig rig = AtPick(Slump, out _))
            {
                FinanceSession finance = BrokeWorkshopWithDeposit(rig);
                var clock = (FakeClock)rig.Get<Core.IClock>("_clock");

                rig.Call("OnApplicationPause", true);
                clock.UtcNow = clock.UtcNow.AddHours(8);
                rig.Call("OnApplicationPause", false);

                string popup = string.Join("\n", rig.Get<FamilyEventPopup>("_familyEvent")
                    .GetComponentsInChildren<TMPro.TMP_Text>().Select(text => text.text));
                Assert.That(popup, Does.Contain(Broke));
                Assert.That(finance.Deposit.Balance, Is.LessThan(30_000_000));
            }
        }

        // 가게가 돈 세션보다 먼저 되살아나도 이어 한 판의 확장은 예금을 써요.
        [Test]
        public void ResumedShopExpandsWithTheDeposit()
        {
            using (TownRig rig = AtPick(Usual, out _))
            {
                PickShop(rig, "카페");
                PlayUntil(rig, YearTitle);
                rig.Session.AddMoney(25_000_000 - rig.Session.Money);
                Assert.That(Finance(rig).PutDeposit(25_000_000), Is.True);
                ShopBooks books = Shop(rig).Books;
                books.Stage = 1;
                books.Regulars = 84;
                books.YearProfit = 43_200_000;
                rig.Call("SaveLife");

                using (TownRig again = TownRig.Resumed(rig.Files))
                {
                    PlayUntil(again, YearTitle);
                    Click(again, "확인");

                    Assert.That((Shop(again).Books.Stage, Finance(again).Deposit.Balance),
                        Is.EqualTo((2, 5_000_000L)));
                }
            }
        }

        [Test]
        public void OfflineTimeRunsTheShopMonths()
        {
            using (TownRig rig = AtPick(Slump, out _))
            {
                PickShop(rig, "카페");
                Click(rig, "본가에 남기");
                var clock = (FakeClock)rig.Get<Core.IClock>("_clock");

                rig.Call("OnApplicationPause", true);
                clock.UtcNow = clock.UtcNow.AddHours(8);
                rig.Call("OnApplicationPause", false);

                Assert.That(Shop(rig).Startup.MonthsLeft, Is.LessThan(60));
                using (TownRig again = TownRig.Resumed(rig.Files))
                {
                    Assert.That(Shop(again).Startup.MonthsLeft, Is.EqualTo(Shop(rig).Startup.MonthsLeft));
                }
            }
        }
    }
}
