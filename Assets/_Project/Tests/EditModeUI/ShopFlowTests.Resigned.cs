using System.Linq;
using NthLife.Characters;
using NthLife.DataModels;
using NthLife.Life;
using NthLife.Tests;
using NUnit.Framework;
using static NthLife.UI.Tests.EndingFlowTests;

namespace NthLife.UI.Tests
{
    // 사직한 사람의 개업과 다시 개업이에요 (결정 693~696·703, Ruling R2~R4).
    public sealed partial class ShopFlowTests
    {
        // 고졸 회사원으로 다니다 사직 결산을 마친 판이에요. 자영업을 열 수 있어 진로 고르기가 떠요.
        private static TownRig ResignedAtPick(out JobPlay jobs, out WorkSession work, double roll = Usual,
            int age = 21, long loan = 0)
        {
            jobs = Hired(out work, age);
            jobs.Job.ShopUnlocked = true;
            TownRig rig = Rig(jobs, work);
            jobs.Job.ShopOwed = () => Shop(rig)?.Liabilities ?? 0;
            rig.Set("_shopRandom", new ConstantRandom(roll));
            rig.Set("_shopEventRandom", new ConstantRandom(roll));
            if (loan > 0)
            {
                Finance(rig).BorrowLiving(loan);
            }

            work.Events.Clear();
            work.RequestResign();
            SettleOnly(rig, jobs);
            return rig;
        }

        // 그 진로로 취준 해를 보내요.
        private static void PrepYear(TownRig rig, JobPlay jobs, Career career)
        {
            jobs.Job.ChooseCareer(career);
            JobFlowTests.PrepSlots(jobs);
            rig.Call("NextSlot");
        }

        private static void OpenShop(TownRig rig, JobPlay jobs, string kind, string spot = "상가")
        {
            PrepYear(rig, jobs, Career.Shop);
            PickShop(rig, kind, spot);
        }

        private static void CloseShop(TownRig rig)
        {
            PlayUntil(rig, LossTitle);
            Click(rig, "가게 접기");
            AssertResumesAs(rig, Career.Shop, ShopState.Closed);
            AssertNotTheOldEmployee(rig);
            PlayUntil(rig, YearTitle);
            Click(rig, "확인");
        }

        // 시작한 칸을 쉬기로 마치고 남은 세 칸을 지나요.
        private static void FinishRunningYear(TownRig rig, JobPlay jobs)
        {
            ChoiceData rest = jobs.School.FindChoice(JobPrepRules.RestId);
            jobs.School.ChooseAtPlace(Places.Of(rest), rest);
            rig.Loop.Finish(Place.Home);
            for (var i = 1; i < GameCalendar.SlotsPerYear; i++)
            {
                jobs.Do(JobPrepRules.RestId);
            }

            rig.Call("NextSlot");
        }

        private static void AssertPickOffersOldCareerAndShop(TownRig rig)
        {
            CareerPickScreenData data = rig.Get<JobPresenter>("_jobPresenter").CareerPick(career => { }, () => { });
            Assert.That(rig.Get<JobSearchSession>("_job").Phase, Is.EqualTo(JobPhase.PickCareer));
            Assert.That(rig.Get<CareerPickView>("_careerPick").gameObject.activeSelf, Is.True);
            Assert.That(data.Options.Select(o => o.Career), Is.EqualTo(new[] { Career.Office, Career.Shop }));
            Assert.That(data.Locked, Is.Empty);
        }

        // [돈]을 열어 [가게 빚 갚기] 줄의 남은 빚을 읽어요 (0이면 줄이 없어요).
        private static long ShopRow(TownRig rig)
        {
            rig.Call("OpenMoneyMenu", MoneyTab.House);
            Assert.That(rig.Get<MoneyMenuView>("_moneyMenu").gameObject.activeSelf, Is.True);
            long owed = rig.Get<MoneyPresenter>("_moneyPresenter").ShopOwed;
            rig.Call("CloseMoneyMenu");
            return owed;
        }

        private static void AssertShopOwner(TownRig rig)
        {
            ShopSession shop = Shop(rig);
            Assert.That((shop.State, shop.Books.Stage, shop.Books.Regulars), Is.EqualTo((ShopState.Open, 0, 0)));
            Assert.That(shop.StudentLoan, Is.SameAs(rig.Get<WorkSession>("_work").Loan), "학자금 장부는 직장의 것");
            AssertNotTheOldEmployee(rig);
            Assert.That(rig.Get<PrototypePresenter>("_presenter").Grade(false).Track,
                Is.EqualTo(CareerTable.Of(Career.Shop).Outfit));
        }

        // 장사 중이든 접었든 은퇴했든, 사직한 직장이 아니라 가게 주인이에요.
        private static void AssertNotTheOldEmployee(TownRig rig)
        {
            Assert.That((bool)rig.Call("get_JobSeekingYear"), Is.False);
            Assert.That(((EndingFacts)rig.Call("Facts")).Career, Is.EqualTo(Career.Shop));
            Assert.That(rig.Call("RetireMenuButton"), Is.Null);
            Assert.That(((SettlementInput)rig.Call("SettlementFacts", 0L)).Rank,
                Is.EqualTo(ShopPresenter.StageName(Shop(rig).Books)));
        }

        [Test]
        public void ResignedOwnerPicksTheSameCareerOrAShop()
        {
            using (TownRig rig = ResignedAtPick(out _, out _))
            {
                AssertPickOffersOldCareerAndShop(rig);
                rig.Call("SaveLife");
                using (TownRig again = TownRig.Resumed(rig.Files))
                {
                    AssertPickOffersOldCareerAndShop(again);
                }
            }
        }

        [Test]
        public void ResignedShopOwnerIsNotTheOldEmployee()
        {
            using (TownRig rig = ResignedAtPick(out JobPlay jobs, out _))
            {
                FinanceSession finance = Finance(rig);
                PrepYear(rig, jobs, Career.Shop);
                Assert.That(Title(rig), Is.EqualTo(PickTitle));
                AssertResumesAs(rig, Career.Shop, null);

                PickShop(rig, "카페");

                Assert.That(Finance(rig), Is.SameAs(finance), "돈 세션은 이어 써요");
                AssertShopOwner(rig);
                AssertResumesAs(rig, Career.Shop, ShopState.Open);
            }
        }

        private static void AssertResumesAs(TownRig rig, Career career, ShopState? state)
        {
            rig.Call("SaveLife");
            using (TownRig again = TownRig.Resumed(rig.Files))
            {
                var job = again.Get<JobSearchSession>("_job");
                Assert.That((job.Career, job.FixedCareer), Is.EqualTo((career, Career.Office)));
                Assert.That(Shop(again)?.State, Is.EqualTo(state));
                if (state == ShopState.Open)
                {
                    AssertShopOwner(again);
                }
                else if (state == ShopState.Closed)
                {
                    AssertNotTheOldEmployee(again);
                }
                else if (state == null)
                {
                    Assert.That(Title(again), Is.EqualTo(PickTitle));
                }
            }
        }

        [Test]
        public void ClosedShopReturnsToTheOldCareerUntilTheDebtIsPaid()
        {
            using (TownRig rig = ResignedAtPick(out JobPlay jobs, out WorkSession work, Slump))
            {
                OpenShop(rig, jobs, "카페");
                ShopSession first = Shop(rig);
                CloseShop(rig);

                AssertOldCareerWithDebt(rig, jobs);
                RejoinAndPayOff(rig, jobs, work);

                work.Events.Clear();
                work.RequestResign();
                FinishRunningYear(rig, jobs);
                rig.Call("OnYearEndConfirmed");
                AssertPickOffersOldCareerAndShop(rig);
                OpenShop(rig, jobs, "공방", "골목");

                Assert.That(Shop(rig).Books.Spot, Is.EqualTo(ShopSpot.Alley), "다시 열 때도 자리를 골라요");
                Assert.That(Shop(rig), Is.Not.SameAs(first), "새 가게예요");
                AssertShopOwner(rig);
            }
        }

        // 화면 없이 사직 전 진로로 취준 해를 시작하고, [돈]의 [가게 빚 갚기]가 남아요. 이어 해도 같아요.
        private static void AssertOldCareerWithDebt(TownRig rig, JobPlay jobs)
        {
            Assert.That((Shop(rig).State, jobs.Job.Phase, jobs.Job.Career),
                Is.EqualTo((ShopState.Left, JobPhase.Preparing, Career.Office)));
            Assert.That((bool)rig.Call("get_JobSeekingYear"), Is.True);
            Assert.That(rig.Grade.Hud.MoneyButtonOn, Is.True, "생활비 대출이 없어도 가게 빚이 있으면 켜요");
            rig.Call("SaveLife");
            using (TownRig again = TownRig.Resumed(rig.Files))
            {
                var job = again.Get<JobSearchSession>("_job");
                Assert.That((job.Career, job.CanChoose(Career.Shop), job.OwesShopMoney),
                    Is.EqualTo((Career.Office, false, true)));
                Assert.That(again.Grade.Hud.MoneyButtonOn, Is.True);
                Assert.That(Shop(again).Liabilities, Is.EqualTo(Shop(rig).Liabilities));
            }

            rig.Call("ShowOnly", rig.Grade); // [돈]은 마을에서 열려요 (칸은 안 골라요)
            rig.Session.AddMoney(2_000_000 - rig.Session.Money);
            long owed = ShopRow(rig);
            Assert.That(owed, Is.EqualTo(Shop(rig).Liabilities).And.GreaterThan(1_000_000));
            rig.Call("OnMoneyPayShop", 1_000_000L);
            Assert.That(Shop(rig).Liabilities, Is.EqualTo(owed - 1_000_000));
        }

        // 같은 진로로 재입사해 다니면서 남은 빚을 다 갚아요 (결정 694).
        private static void RejoinAndPayOff(TownRig rig, JobPlay jobs, WorkSession work)
        {
            FinishRunningYear(rig, jobs);
            Assert.That(jobs.ApplyAndDecide("E", true).Hired, Is.True);
            rig.Call("ShowJoin");
            Click(rig, Buttons(rig)[0]); // 다시 들어간 회사 카드
            Assert.That((work.Resigned, jobs.Job.Career), Is.EqualTo((false, Career.Office)));

            Assert.That(ShopRow(rig), Is.EqualTo(Shop(rig).Liabilities).And.GreaterThan(0));
            rig.Session.AddMoney(100_000_000);
            rig.Call("OnMoneyPayShop", Shop(rig).Liabilities);
            Assert.That(ShopRow(rig), Is.Zero);
        }

        // 사직 뒤 연 가게는 정년이 없어요 (결정 673, R4). 사직한 직장의 정년으로 은퇴시키지 않아요.
        [Test]
        public void ResignedOwnerPastSixtyKeepsSelling()
        {
            using (TownRig rig = ResignedAtPick(out JobPlay jobs, out WorkSession work, age: 58))
            {
                PrepYear(rig, jobs, Career.Shop);
                Assert.That((rig.Session.Age >= 60, Title(rig)), Is.EqualTo((true, PickTitle)));
                PickShop(rig, "카페");
                PlayUntil(rig, YearTitle);
                Click(rig, "확인");

                Assert.That((Shop(rig).State, work.IsRetired), Is.EqualTo((ShopState.Open, false)));
            }
        }

        // 59세 뒤에 접으면 다시 취업하지 않고 은퇴해요 (결정 655). 사직한 직장이 아니라 가게의 노후예요.
        [Test]
        public void ResignedOwnerWhoClosesLateRetiresFromTheShop()
        {
            using (TownRig rig = ResignedAtPick(out JobPlay jobs, out _, Slump, age: 58))
            {
                OpenShop(rig, jobs, "카페");
                PlayUntil(rig, LossTitle);
                Click(rig, "가게 접기");
                PlayUntil(rig, () => Shop(rig).State == ShopState.Retired);
                AssertShopRetired(rig);
                rig.Call("SaveLife");
                using (TownRig again = TownRig.Resumed(rig.Files))
                {
                    AssertShopRetired(again);
                }
            }
        }

        private static void AssertShopRetired(TownRig rig)
        {
            var work = rig.Get<WorkSession>("_work");
            Assert.That((Shop(rig).State, work.Resigned, work.IsRetired),
                Is.EqualTo((ShopState.Retired, true, false)));
            AssertNotTheOldEmployee(rig);
            Assert.That((int)rig.Call("get_RetiredPay"), Is.EqualTo(Shop(rig).LastPay));
            Assert.That(Title(rig), Is.EqualTo("노후"));
        }

        // 가게를 열지 않고 [다음 해로]를 누르면 취준 해를 보낸 거예요. 60세면 은퇴해요 (결정 491, R4).
        [TestCase(58, true)]
        [TestCase(21, false)]
        public void PassingTheShopRetiresAResignedPersonAtSixty(int age, bool retired)
        {
            using (TownRig rig = ResignedAtPick(out JobPlay jobs, out WorkSession work, age: age))
            {
                PrepYear(rig, jobs, Career.Shop);
                Click(rig, "다음 해로");

                Assert.That(work.IsRetired, Is.EqualTo(retired));
                using (TownRig again = TownRig.Resumed(rig.Files))
                {
                    Assert.That(again.Get<WorkSession>("_work").IsRetired, Is.EqualTo(retired));
                }
            }
        }

        // 월급날에 남은 가게 빚을 저절로 다 갚으면, 생활비 대출이 없는 취준 해는 돈 칩이 꺼져요 (C5).
        [Test]
        public void PaydayThatClearsTheShopDebtTurnsTheMoneyChipOff()
        {
            using (TownRig rig = ResignedAtPick(out JobPlay jobs, out _, Slump))
            {
                OpenShop(rig, jobs, "카페");
                CloseShop(rig);
                rig.Session.AddMoney(-rig.Session.Money);
                PassPayDay(rig); // 못 낸 창업 대출 납입은 가게 빚이에요
                Shop(rig).Startup.PayOff(Shop(rig).Startup.Balance);
                Assert.That((Shop(rig).Debt > 0, rig.Grade.Hud.MoneyButtonOn), Is.EqualTo((true, true)));

                rig.Session.AddMoney(100_000_000);
                PassPayDay(rig);

                Assert.That((Shop(rig).Liabilities, rig.Grade.Hud.MoneyButtonOn), Is.EqualTo((0L, false)));
            }
        }

        // 지금 칸의 월급날 하루를 지나요.
        private static void PassPayDay(TownRig rig)
        {
            int slot = rig.Session.SlotsDone % GameCalendar.SlotsPerYear;
            rig.Call("PassFreeDay",
                Enumerable.Range(0, 100).First(day => GameCalendar.Date(slot, day).day == WorkRules.PayDay));
        }

        // 가게를 준비하는 해에 예약한 은퇴는 그해 끝에 지켜요 (결정 439·491).
        [Test]
        public void ReservedRetirementStillHappensInTheShopPrepYear()
        {
            using (TownRig rig = ResignedAtPick(out JobPlay jobs, out WorkSession work))
            {
                jobs.Job.ChooseCareer(Career.Shop);
                work.ReserveRetirement();
                JobFlowTests.PrepSlots(jobs);
                rig.Call("NextSlot");

                Assert.That((work.IsRetired, Shop(rig)), Is.EqualTo((true, (ShopSession)null)));
            }
        }

        // 꺼 둔 동안에도 생활비 대출은 월급날에 한 번만 내요: 장사하는 해는 사직자도 취준 해가 아니에요.
        [Test]
        public void OfflineResignedShopOwnerPaysTheLivingLoanOnce()
        {
            using (TownRig rig = ResignedAtPick(out JobPlay jobs, out _, loan: 6_000_000))
            {
                OpenShop(rig, jobs, "카페");
                int months = Shop(rig).Startup.MonthsLeft;
                int due = Finance(rig).LivingLoan.DueMonths;

                PlayUntil(rig, () => Shop(rig).Startup.MonthsLeft == months - 1);
                Assert.That(due - Finance(rig).LivingLoan.DueMonths, Is.EqualTo(1), "화면");

                var clock = (FakeClock)rig.Get<Core.IClock>("_clock");
                rig.Call("OnApplicationPause", true);
                clock.UtcNow = clock.UtcNow.AddHours(8);
                rig.Call("OnApplicationPause", false);

                int passed = months - Shop(rig).Startup.MonthsLeft;
                Assert.That(passed, Is.GreaterThan(1), "꺼 둔 동안 월급날이 지났어요");
                Assert.That(due - Finance(rig).LivingLoan.DueMonths, Is.EqualTo(passed), "꺼 둔 동안");
            }
        }
    }
}
