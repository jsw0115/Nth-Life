using System;
using System.Collections.Generic;
using System.Linq;
using NthLife.Core;
using NthLife.DataModels;
using NthLife.Gauges;
using NthLife.Life;
using NUnit.Framework;

namespace NthLife.Tests
{
    /// <summary>
    /// 자영업 한 판 (게시판 13, 결정 655): 문 열기, 달마다의 돈, 가게 빚과 폐업, 연말, 60세, 저장. 무작위 0.5는 흔들림도 불경기도
    /// 없는 달, 0은 늘 불경기인 달이에요.
    /// </summary>
    public sealed class ShopSessionTests
    {
        private const long CafeLoss = 3_574_520; // 적자 1,556,200 + 생활비 1,565,410 + 납입 452,910
        private const int CafeOwn = 6_000_000;
        private static readonly (int slot, int day)[] s_paydays = Paydays();

        private PrototypeRulesData _rules;
        private int _month;

        [SetUp]
        public void SetUp()
        {
            _rules = TestData.Rules();
            _month = 0;
        }

        private static (int, int)[] Paydays()
        {
            var days = new List<(int, int)>();
            for (var slot = 0; slot < GameCalendar.SlotsPerYear; slot++)
            {
                for (var day = 0; day < GameCalendar.DaysIn(slot); day++)
                {
                    if (GameCalendar.Date(slot, day).day == WorkRules.PayDay)
                    {
                        days.Add((slot, day));
                    }
                }
            }

            return days.ToArray();
        }

        private ShopSession Opened(ShopKind kind, double roll, long money, out SchoolLifeSession school,
            LoanLedger loan = null)
        {
            school = WorkSessionTests.FinishedJobPrep(_rules);
            school.AddMoney(money - school.Money);
            school.Gauges.Set(ShopRules.Of(kind).Ability, 50);
            var shop = new ShopSession(school, loan ?? new LoanLedger(), new ConstantRandom(roll));
            shop.Open(kind);
            return shop;
        }

        private void Months(ShopSession shop, int count)
        {
            for (var i = 0; i < count; i++)
            {
                (int slot, int day) = s_paydays[_month++ % s_paydays.Length];
                Assert.That(shop.PassDay(slot, day), Is.Not.Null);
                shop.SettleDebt(); // 게임은 그 사이에 돈 세션의 월급날을 해요
            }
        }

        private static void Year(SchoolLifeSession school) => WorkSessionTests.Year(school, Place.Home);

        private static void Age(SchoolLifeSession school, int age)
        {
            while (school.Age < age)
            {
                school.AddLeaveYear();
            }
        }

        [Test]
        public void OpeningPaysOwnShareAndBorrowsTheRest()
        {
            ShopSession shop = Opened(ShopKind.Cafe, 0.5, 10_000_000, out SchoolLifeSession school);

            Assert.That((shop.State, school.Money, school.IsWorkPhase), Is.EqualTo((ShopState.Open, 4_000_000L, true)));
            Assert.That((shop.Startup.Balance, shop.Startup.MonthsLeft, shop.Debt), Is.EqualTo((24_000_000L, 60, 0L)));
            Assert.That(shop.Liabilities, Is.EqualTo(24_000_000L));
        }

        [Test]
        public void CannotOpenWithoutOwnShare()
        {
            SchoolLifeSession school = WorkSessionTests.FinishedJobPrep(_rules);
            school.AddMoney(CafeOwn - 1 - school.Money);
            var shop = new ShopSession(school, new LoanLedger(), new ConstantRandom(0.5));

            Assert.That(shop.CanAfford(ShopKind.Cafe), Is.False);
            Assert.Throws<InvalidOperationException>(() => shop.Open(ShopKind.Cafe));
            Assert.That((school.IsWorkPhase, shop.State), Is.EqualTo((false, ShopState.NotOpened)));
        }

        [Test]
        public void PaydayAddsProfitAndPaysLivingAndLoan()
        {
            ShopSession shop = Opened(ShopKind.Cafe, 0.5, 10_000_000, out SchoolLifeSession school);
            Assert.That(shop.PassDay(0, 0), Is.Null, "월급날이 아니에요");

            (int slot, int day) = s_paydays[0];
            ShopMonth month = shop.PassDay(slot, day).Value;

            Assert.That((month.Profit, month.Living, month.Installment), Is.EqualTo((3_350_000L, 2_345_000, 452_910L)));
            Assert.That(school.Money, Is.EqualTo(4_000_000 + 552_090));
        }

        [Test]
        public void ShortfallBecomesDebtAndSixLossMonthsAsk()
        {
            ShopSession shop = Opened(ShopKind.Cafe, 0.0, CafeOwn, out SchoolLifeSession school);

            Months(shop, 5);
            Assert.That(shop.LossCard, Is.False);
            Months(shop, 1);

            Assert.That((shop.LossCard, school.Money, shop.Debt), Is.EqualTo((true, 0L, 6 * CafeLoss)));
            Assert.That(school.BeginSlot().Affordable, Is.Not.Empty, "돈이 0이어도 무료 보기는 있어요");
        }

        [Test]
        public void DebtOfStartingCostClosesWithoutAsking()
        {
            ShopSession shop = Opened(ShopKind.Cafe, 0.0, CafeOwn, out SchoolLifeSession school);
            Months(shop, 6);
            shop.KeepOpen();
            Months(shop, 2);
            Assert.That(shop.State, Is.EqualTo(ShopState.Open));

            Months(shop, 1); // 빚 32,170,680원이 창업 자금 3,000만 원을 넘어요

            Assert.That((shop.State, shop.LossCard, school.Money), Is.EqualTo((ShopState.Closed, false, 0L)));
            Assert.That(shop.Debt, Is.EqualTo(9 * CafeLoss - 9_000_000), "창업 자금의 30%로 빚부터 갚아요");
        }

        [Test]
        public void ClosedShopStillPaysLoanAndYearlyInterest()
        {
            ShopSession shop = Opened(ShopKind.Cafe, 0.0, CafeOwn, out _);
            Months(shop, 3);
            shop.Close();
            long debt = shop.Debt;

            Months(shop, 1);
            Assert.That(shop.Debt, Is.EqualTo(debt + 452_910), "벌지도 생활비를 쓰지도 않아요");
            Months(shop, 8);
            long carried = shop.Debt;
            Months(shop, 1);

            long interest = (long)Math.Round(carried * ShopRules.LoanRate);
            Assert.That(shop.Debt, Is.EqualTo(carried + interest + 452_910));
        }

        [Test]
        public void YearEndAfterClosingLeavesWork()
        {
            ShopSession shop = Opened(ShopKind.Cafe, 0.0, CafeOwn, out SchoolLifeSession school);
            Months(shop, 2);
            shop.Close();
            Assert.That(shop.YearEndPending, Is.False);
            Year(school);
            Assert.That(shop.YearEndPending, Is.True);

            shop.Settle();

            Assert.That((shop.State, school.IsWorkPhase, shop.YearEndPending),
                Is.EqualTo((ShopState.Left, false, false)));
            school.AddMoney(100_000_000);
            Months(shop, 1);
            Assert.That(shop.Debt, Is.Zero, "다른 일로 번 돈에서 가게 빚을 갚아요");
            Assert.That(shop.Startup.MonthsLeft, Is.EqualTo(57));
        }

        [Test]
        public void ClosingJustBeforeSixtyRetires()
        {
            ShopSession shop = Opened(ShopKind.Cafe, 0.5, 100_000_000, out SchoolLifeSession school);
            Age(school, 58);
            shop.Close();
            Year(school);

            shop.Settle();

            Assert.That((shop.State, shop.Startup.Balance), Is.EqualTo((ShopState.Retired, 0L)));
        }

        [Test]
        public void YearEndExpandsAndPaysForIt()
        {
            ShopSession shop = Opened(ShopKind.Cafe, 0.5, 30_000_000, out SchoolLifeSession school);
            Year(school);
            shop.Books.Stage = 1;
            shop.Books.Regulars = 84;
            shop.Books.YearProfit = 43_200_000;
            long money = school.Money;

            ShopYearReport report = shop.Settle();

            Assert.That((report.StageCost, report.Profit, shop.Books.Stage),
                Is.EqualTo((20_000_000, 43_200_000L, 2)));
            Assert.That(school.Money, Is.EqualTo(money - 20_000_000));
        }

        [Test]
        public void YearEndRepaysStudentLoan()
        {
            var loan = new LoanLedger();
            loan.Borrow(10_000_000);
            ShopSession shop = Opened(ShopKind.Cafe, 0.5, 30_000_000, out SchoolLifeSession school, loan);
            Year(school);
            int interest = (int)Math.Round(10_000_000 * loan.Rate);
            long money = school.Money;

            YearEndReport student = shop.Settle().Student;

            int wanted = Math.Min(WorkRules.RepayAmount(shop.LastPay, WorkRules.DefaultRepayPercent),
                10_000_000 + interest);
            Assert.That((student.Interest, student.Repaid, student.RepayShort), Is.EqualTo((interest, wanted, false)));
            Assert.That((loan.Balance, school.Money), Is.EqualTo((10_000_000 + interest - wanted, money - wanted)));
        }

        [Test]
        public void SixtyAsksOnceAndSellingPaysYearsOfBasePay()
        {
            ShopSession shop = Opened(ShopKind.Cafe, 0.5, 30_000_000, out SchoolLifeSession school);
            Months(shop, 12);
            Year(school);
            Age(school, 60);
            Assert.That(shop.AgeCard, Is.False, "결산이 먼저예요");
            shop.Settle();
            Assert.That(shop.AgeCard, Is.True);
            shop.KeepAfterSixty();
            Assert.That((shop.AgeCard, shop.CanSell, shop.SalePrice), Is.EqualTo((false, true, 3_350_000L)));
            long money = school.Money;
            long loan = shop.Startup.Balance;

            shop.Sell();

            Assert.That((shop.State, shop.Startup.Balance), Is.EqualTo((ShopState.Retired, 0L)));
            Assert.That(school.Money, Is.EqualTo(money + 3_350_000 - loan));
            Assert.That(shop.PassDay(s_paydays[0].slot, s_paydays[0].day), Is.Null);
        }

        // 빚 갚기는 돈 세션의 월급날 뒤예요. 먼저 갚으면 대출·적금을 낼 돈이 없어져요.
        [Test]
        public void PaydayLeavesMoneyForOtherBillsBeforeRepayingDebt()
        {
            ShopSession shop = Opened(ShopKind.Cafe, 0.0, CafeOwn, out SchoolLifeSession school);
            Months(shop, 3);
            shop.Close();
            long debt = shop.Debt;
            school.AddMoney(100_000_000);

            (int slot, int day) = s_paydays[3];
            shop.PassDay(slot, day);
            Assert.That(shop.Debt, Is.EqualTo(debt), "아직 안 갚아요");
            shop.SettleDebt();

            Assert.That(shop.Debt, Is.Zero);
        }

        // 해 중간에 넘기기로 하면 그해를 결산하고 넘겨요 (학자금·올해 순이익을 빼먹지 않아요).
        [Test]
        public void ReservedSaleHappensAtYearEnd()
        {
            ShopSession shop = Opened(ShopKind.Cafe, 0.5, 30_000_000, out SchoolLifeSession school);
            Assert.Throws<InvalidOperationException>(() => shop.ReserveSale(), "60세부터예요");
            Age(school, 60);
            Months(shop, 1);
            shop.ReserveSale();
            Assert.That((shop.State, shop.SalePending), Is.EqualTo((ShopState.Open, true)));
            Year(school);

            shop.Settle();

            Assert.That((shop.State, shop.Books.Years.Count, shop.Startup.Balance),
                Is.EqualTo((ShopState.Retired, 1, 0L)));
        }

        // 어떻게 은퇴하든 직장 은퇴처럼 일하는 해에 남고 보기 거르기도 같아요. 되살려도 그대로예요.
        [TestCase(true)]
        [TestCase(false)]
        public void RetiredShopRestoresTheSameWay(bool sold)
        {
            ShopSession shop = Opened(ShopKind.Cafe, 0.5, 100_000_000, out SchoolLifeSession school);
            Age(school, sold ? 60 : 59);
            if (!sold)
            {
                shop.Close();
            }

            Year(school);
            shop.Settle();
            if (sold)
            {
                shop.Sell();
            }

            Assert.That((shop.State, school.IsWorkPhase), Is.EqualTo((ShopState.Retired, true)));
            var life = new LifeData();
            shop.ToSave(life);
            var restored = new ShopSession(school, shop.StudentLoan, new ConstantRandom(0.5));
            restored.Restore(life);
            Assert.That(restored.State, Is.EqualTo(ShopState.Retired));
            Assert.That(school.OptionsAt(Place.Home, school.SlotsDone).Select(c => c.id),
                Is.EqualTo(new[] { WorkSession.RestId }));
        }

        [Test]
        public void HundredYearsOldSellsAtYearEnd()
        {
            ShopSession shop = Opened(ShopKind.Cafe, 0.5, 30_000_000, out SchoolLifeSession school);
            Age(school, 99);
            Year(school);

            shop.Settle();

            Assert.That(shop.State, Is.EqualTo(ShopState.Retired));
        }

        [TestCase(ShopKind.Snack, "choice_work_study_technical")]
        [TestCase(ShopKind.Cafe, "choice_work_study_language")]
        [TestCase(ShopKind.Workshop, "choice_work_study_art")]
        public void OwnerStudiesForTheShopAndHasNoOfficeChoices(ShopKind kind, string study)
        {
            ShopSession shop = Opened(kind, 0.5, 30_000_000, out SchoolLifeSession school);
            string[] work = TestData.Choices().choices.Where(c => c.stage == "work" && shop.Allows(c))
                .Select(c => c.id).ToArray();

            Assert.That(work, Is.EquivalentTo(new[] { WorkSession.RestId, study }));
            Assert.That(school.OptionsAt(Place.Home, school.SlotsDone), Is.Not.Empty);
        }

        // 저장해서 되살린 가게는 같은 무작위를 주면 똑같이 흘러가요. 적자 중, 카드가 뜬 채, 접은 해, 가게를 떠난 뒤.
        [TestCase(3, 0)]
        [TestCase(6, 0)]
        [TestCase(9, 6)]
        [TestCase(12, 2)]
        public void SaveAndRestoreKeepsEveryState(int months, int closeAt)
        {
            ShopSession shop = Opened(ShopKind.Cafe, 0.0, 20_000_000, out SchoolLifeSession school);
            Months(shop, closeAt);
            if (closeAt > 0)
            {
                shop.Close();
            }

            Months(shop, months - closeAt);
            if (months == 12)
            {
                Year(school);
                shop.Settle();
            }

            var life = new LifeData();
            shop.ToSave(life);
            var restored = new ShopSession(school, shop.StudentLoan, new ConstantRandom(0.0));
            restored.Restore(life);

            var again = new LifeData();
            restored.ToSave(again);
            var serializer = new TestSaveSerializer();
            Assert.That(serializer.ToJson(new SaveData { life = again }),
                Is.EqualTo(serializer.ToJson(new SaveData { life = life })));
            Assert.That((restored.LossCard, restored.LastPay, restored.Liabilities),
                Is.EqualTo((shop.LossCard, shop.LastPay, shop.Liabilities)));
        }

        // 나중에 적자 달 수나 대출 달 수를 줄여도 저장한 판은 버리지 않아요.
        [Test]
        public void SaveBoundsDoNotFollowTheDraftNumbers()
        {
            ShopSession shop = Opened(ShopKind.Cafe, 0.5, 10_000_000, out SchoolLifeSession school);
            var life = new LifeData();
            shop.ToSave(life);
            life.shop_loss_streak = ShopRules.AskMonths;
            life.shop_loan_months = ShopRules.LoanMonths + 1;
            var restored = new ShopSession(school, shop.StudentLoan, new ConstantRandom(0.5));

            restored.Restore(life);

            Assert.That(restored.Startup.MonthsLeft, Is.EqualTo(ShopRules.LoanMonths + 1));
        }

        [Test]
        public void YearEndNeverRepaysANegativeAmount()
        {
            var loan = new LoanLedger();
            loan.Borrow(10_000_000);
            ShopSession shop = Opened(ShopKind.Cafe, 0.5, 30_000_000, out SchoolLifeSession school, loan);
            Year(school);
            school.AddMoney(-school.Money - 1_000_000);

            YearEndReport student = shop.Settle().Student;

            Assert.That((student.Repaid, school.Money), Is.EqualTo((0, -1_000_000L)));
        }

        [Test]
        public void SaveWithoutShopRestoresNothingAndBadValuesAreRefused()
        {
            var shop = new ShopSession(WorkSessionTests.FinishedJobPrep(_rules), new LoanLedger(),
                new ConstantRandom(0.5));
            var life = new LifeData();
            shop.ToSave(life);
            Assert.That(life.shop_state, Is.Zero);

            life.shop_state = 1; // 장사 중이라는데 일하는 해가 아니에요
            Assert.Throws<ArgumentException>(() => shop.Restore(life));
        }
    }
}
