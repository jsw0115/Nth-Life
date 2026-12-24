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
    /// 자영업 한 판 (게시판 13, 결정 655): 문 열기, 달마다의 돈, 가게 빚과 폐업, 연말, 100세, 저장. 무작위 0.5는 흔들림도 불경기도
    /// 없는 달, 0은 늘 불경기인 달이에요.
    /// </summary>
    public sealed partial class ShopSessionTests
    {
        private const long CafeLoss = 3_574_520; // 적자 1,556,200 + 생활비 1,565,410 + 납입 452,910
        private const int CafeOwn = 6_000_000;
        private static readonly (int slot, int day)[] s_paydays = Paydays();

        private PrototypeRulesData _rules;
        private int _month;
        private FinanceSession _finance;

        [SetUp]
        public void SetUp()
        {
            _rules = TestData.Rules();
            _month = 0;
            _finance = null;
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
            LoanLedger loan = null, ShopSpot spot = ShopSpot.Commercial)
        {
            school = WorkSessionTests.FinishedJobPrep(_rules);
            school.AddMoney(money - school.Money);
            school.Gauges.Set(ShopRules.Of(kind).Ability, 50);
            var shop = new ShopSession(school, loan ?? new LoanLedger(), new ConstantRandom(roll), () => _finance);
            shop.Open(kind, spot);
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

        // 병역 해의 월급날은 3월부터 2월까지 25일 열두 번이에요 (결정 698, Ruling R5).
        private static readonly int[] s_serviceDays = Enumerable.Range(0, SpanLoop.DaysInSpan)
            .Where(day => GameCalendar.DateOfYear(day).day == WorkRules.PayDay).ToArray();

        private static ShopMonth ServiceMonth(ShopSession shop, int month)
        {
            ShopMonth paid = shop.PassServiceDay(s_serviceDays[month % s_serviceDays.Length]).Value;
            shop.SettleDebt();
            return paid;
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

        // 예금을 든 돈 세션이에요. 가진 돈은 그대로 둬요.
        private FinanceSession Reserve(SchoolLifeSession school, long deposit)
        {
            _finance = new FinanceSession(school, FinanceSessionTests.Year());
            school.AddMoney(deposit);
            Assert.That(_finance.PutDeposit(deposit), Is.True);
            return _finance;
        }

        // 가게 빚이 창업 자금만큼 될 때만 예금을 깨서 갚고 장사를 이어 가요 (결정 702).
        [Test]
        public void OverDebtBreaksTheDepositInsteadOfClosing()
        {
            ShopSession shop = Opened(ShopKind.Cafe, 0.0, CafeOwn, out SchoolLifeSession school);
            FinanceSession finance = Reserve(school, 100_000_000);
            var used = new List<long>();
            shop.ReserveUsed += used.Add;

            Months(shop, 8);
            Assert.That((finance.Deposit.Balance, shop.Debt), Is.EqualTo((100_000_000L, 8 * CafeLoss)),
                "창업 자금보다 적으면 안 깨요");
            Months(shop, 1);

            Assert.That((shop.State, shop.Debt, school.Money), Is.EqualTo((ShopState.Open, 0L, 0L)));
            Assert.That(finance.Deposit.Balance, Is.EqualTo(100_000_000 - 9 * CafeLoss));
            Assert.That(used, Is.EqualTo(new[] { 9 * CafeLoss }));
        }

        [Test]
        public void OverDebtClosesWhenTheReserveIsNotEnough()
        {
            ShopSession shop = Opened(ShopKind.Cafe, 0.0, CafeOwn, out SchoolLifeSession school);
            FinanceSession finance = Reserve(school, 1_000_000);

            Months(shop, 9);

            Assert.That((shop.State, finance.Deposit.Balance), Is.EqualTo((ShopState.Closed, 0L)));
            Assert.That(shop.Debt, Is.EqualTo(9 * CafeLoss - 1_000_000 - 9_000_000));
        }

        // 손으로 접을 때와 접은 뒤의 월급날에는 안 깨요.
        [Test]
        public void ClosingByHandKeepsTheDeposit()
        {
            ShopSession shop = Opened(ShopKind.Cafe, 0.0, CafeOwn, out SchoolLifeSession school);
            FinanceSession finance = Reserve(school, 100_000_000);
            Months(shop, 3);

            shop.Close();
            Months(shop, 1);

            Assert.That((finance.Deposit.Balance, shop.Debt > 0), Is.EqualTo((100_000_000L, true)));
        }

        // 2호점(2,000만 원) 조건을 채운 해 끝의 카페예요. 가진 돈·예금·주식을 정해 줘요.
        private ShopSession ReadyToExpand(long cash, long deposit, long stocks, out SchoolLifeSession school)
        {
            ShopSession shop = Opened(ShopKind.Cafe, 0.5, CafeOwn, out school);
            Year(school);
            FinanceSession finance = Reserve(school, deposit);
            school.AddMoney(stocks);
            finance.BuyStock(0, stocks);
            school.AddMoney(cash - school.Money);
            shop.Books.Stage = 1;
            shop.Books.Regulars = 84;
            shop.Books.YearProfit = 43_200_000;
            return shop;
        }

        // 확장은 가진 돈 + 예금 + 주식 값으로 보고, 모자란 만큼만 예금 → 주식(한 주씩) 순으로 깨요.
        [Test]
        public void ExpansionBreaksOnlyWhatCashDoesNotCover()
        {
            ShopSession shop = ReadyToExpand(5_005_000, 8_000_000, 10_000_000, out SchoolLifeSession school);
            var used = new List<long>();
            shop.ReserveUsed += used.Add;

            ShopYearReport report = shop.Settle();

            Assert.That((report.StageCost, shop.Books.Stage), Is.EqualTo((20_000_000, 2)));
            Assert.That((_finance.Deposit.Balance, _finance.Market.Shares(0), school.Money),
                Is.EqualTo((0L, 300, 5_000L)));
            Assert.That(used, Is.EqualTo(new[] { 15_000_000L }));
        }

        [Test]
        public void ExpansionWaitsWhenEvenTheReserveIsShort()
        {
            ShopSession shop = ReadyToExpand(5_000_000, 8_000_000, 6_990_000, out SchoolLifeSession school);

            ShopYearReport report = shop.Settle();

            Assert.That((report.StageCost, shop.Books.Stage), Is.EqualTo((0, 1)));
            Assert.That((_finance.Deposit.Balance, _finance.Market.Shares(0), school.Money),
                Is.EqualTo((8_000_000L, 699, 5_000_000L)));
        }

        // 100세 결산에서는 바로 가게를 넘기고 넘기는 값은 단계를 안 봐요. 넓히지 않고 예금·주식도 그대로예요.
        [Test]
        public void FinalYearNeverExpands()
        {
            ShopSession shop = ReadyToExpand(5_000_000, 100_000_000, 10_000_000, out SchoolLifeSession school);
            Age(school, RetirementRules.EndAge);

            ShopYearReport report = shop.Settle();

            Assert.That((report.StageCost, shop.Books.Stage, shop.State),
                Is.EqualTo((0, 1, ShopState.Retired)));
            Assert.That((_finance.Deposit.Balance, _finance.Market.Shares(0)), Is.EqualTo((100_000_000L, 1000)));
        }

        [Test]
        public void ClosedShopStillPaysLoanAndYearlyInterest()
        {
            ShopSession shop = Opened(ShopKind.Cafe, 0.0, CafeOwn, out _);
            Months(shop, 3);
            shop.Close();
            long debt = shop.Debt;

            Months(shop, 1);
            long closed = 452_910 + ShopRules.Living(0); // 접은 해의 남은 달에도 생활비가 나가요 (93차 결정 690)
            Assert.That(shop.Debt, Is.EqualTo(debt + closed), "벌지는 않아요");
            Months(shop, 8);
            long carried = shop.Debt;
            Months(shop, 1);

            long interest = (long)Math.Round(carried * ShopRules.LoanRate);
            Assert.That(shop.Debt, Is.EqualTo(carried + interest + closed));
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
        public void ClosingJustBeforeSixtyRetiresAndLeavesTheLoan()
        {
            ShopSession shop = Opened(ShopKind.Cafe, 0.5, 100_000_000, out SchoolLifeSession school);
            Age(school, 58);
            shop.Close();
            Year(school);
            long money = school.Money;

            shop.Settle();

            // 은퇴해도 창업 대출은 저절로 안 갚아요 (결정 672, 93차 690).
            Assert.That((shop.State, shop.Startup.Balance, school.Money),
                Is.EqualTo((ShopState.Retired, 24_000_000L, money)));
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

        // 60세 카드도 넘기기도 없어요. 100세까지 장사해요 (결정 673).
        [Test]
        public void OwnerKeepsSellingPastSixty()
        {
            ShopSession shop = Opened(ShopKind.Cafe, 0.5, 30_000_000, out SchoolLifeSession school);
            Age(school, 60);
            Year(school);

            shop.Settle();

            Assert.That(shop.State, Is.EqualTo(ShopState.Open));
        }

        // 65세부터 기준 월급의 30%를 가게 월급날에 받아요. 순이익에는 안 들어가요 (93차 결정 677).
        [TestCase(64, 0)]
        [TestCase(65, 670_890)] // 아직 결산이 없어서 기준 월급은 최저임금 월 환산(2,236,300원)이에요
        public void PensionComesOnPaydayFromSixtyFive(int age, int pension)
        {
            ShopSession shop = Opened(ShopKind.Cafe, 0.5, 30_000_000, out SchoolLifeSession school);
            Age(school, age);
            long money = school.Money;

            (int slot, int day) = s_paydays[0];
            ShopMonth month = shop.PassDay(slot, day).Value;

            Assert.That((month.Pension, month.Profit), Is.EqualTo((pension, 3_350_000L)));
            Assert.That(school.Money, Is.EqualTo(money + 552_090 + pension));
        }

        // 가게 빚을 먼저, 그다음 창업 대출을 갚아요. 가진 돈까지만이에요 (93차 결정 676).
        [Test]
        public void PayDebtsTakesShopDebtBeforeStartupLoan()
        {
            ShopSession shop = Opened(ShopKind.Cafe, 0.0, CafeOwn, out SchoolLifeSession school);
            Months(shop, 1);
            long debt = shop.Debt;
            long loan = shop.Startup.Balance;
            school.AddMoney(debt + 1_000_000);

            Assert.That(shop.PayDebts(debt - 1), Is.EqualTo(debt - 1));
            Assert.That((shop.Debt, shop.Startup.Balance), Is.EqualTo((1L, loan)));

            Assert.That(shop.PayDebts(long.MaxValue), Is.EqualTo(1_000_001L));
            Assert.That((shop.Debt, shop.Startup.Balance, school.Money), Is.EqualTo((0L, loan - 1_000_000, 0L)));
        }

        // 가게 주인도 학자금 상환 비율을 골라요. 저장해서 되살려도 남아요 (93차 결정 687).
        [Test]
        public void OwnerPicksStudentLoanRepayPercent()
        {
            var loan = new LoanLedger();
            loan.Borrow(10_000_000);
            ShopSession shop = Opened(ShopKind.Cafe, 0.5, 30_000_000, out SchoolLifeSession school, loan);
            Assert.Throws<ArgumentOutOfRangeException>(() => shop.SetRepayPercent(15));
            shop.SetRepayPercent(20);
            var life = new LifeData();
            shop.ToSave(life);
            var restored = new ShopSession(school, loan, new ConstantRandom(0.5));
            restored.Restore(life);
            Year(school);

            int wanted = WorkRules.RepayAmount(restored.LastPay, 20);
            Assert.That((restored.RepayPercent, restored.PreviewStudentLoan().Repaid),
                Is.EqualTo((20, wanted)));
            Assert.That(restored.Settle().Student.Repaid, Is.EqualTo(wanted));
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

        // 어떻게 끝나든 직장 은퇴처럼 일하는 해에 남고 보기 거르기도 같아요. 되살려도 그대로예요.
        [TestCase(true)]
        [TestCase(false)]
        public void RetiredShopRestoresTheSameWay(bool hundred)
        {
            ShopSession shop = Opened(ShopKind.Cafe, 0.5, 100_000_000, out SchoolLifeSession school);
            Age(school, hundred ? 99 : 59);
            if (!hundred)
            {
                shop.Close();
            }

            Year(school);
            shop.Settle();

            Assert.That((shop.State, school.IsWorkPhase), Is.EqualTo((ShopState.Retired, true)));
            var life = new LifeData();
            shop.ToSave(life);
            var restored = new ShopSession(school, shop.StudentLoan, new ConstantRandom(0.5));
            restored.Restore(life);
            Assert.That(restored.State, Is.EqualTo(ShopState.Retired));
            Assert.That(school.OptionsAt(Place.Home, school.SlotsDone).Select(c => c.id),
                Is.EqualTo(new[] { WorkSession.RestId }));
        }

        // 100세에는 넘기는 값(기준 월급 × 장사 햇수)을 받고 남은 빚을 갚고 끝나요 (93차 결정 675).
        [Test]
        public void HundredYearsOldSellsAtYearEnd()
        {
            ShopSession shop = Opened(ShopKind.Cafe, 0.5, 30_000_000, out SchoolLifeSession school);
            Months(shop, 12);
            Age(school, 99);
            Year(school);
            long money = school.Money;
            long loan = shop.Startup.Balance;

            shop.Settle();

            Assert.That((shop.State, shop.Startup.Balance, shop.SalePrice),
                Is.EqualTo((ShopState.Retired, 0L, 3_350_000L)));
            Assert.That(school.Money, Is.EqualTo(money + 3_350_000 - loan));
            Assert.That(shop.PassDay(s_paydays[0].slot, s_paydays[0].day), Is.Null);
        }

        [TestCase(ShopKind.Snack, "choice_work_study_technical")]
        [TestCase(ShopKind.Cafe, "choice_work_study_language")]
        [TestCase(ShopKind.Workshop, "choice_work_study_art")]
        public void OwnerStudiesForTheShopAndHasNoOfficeChoices(ShopKind kind, string study)
        {
            ShopSession shop = Opened(kind, 0.5, 30_000_000, out SchoolLifeSession school);
            string[] work = TestData.Choices().choices.Where(c => c.stage == "work" && shop.Allows(c))
                .Select(c => c.id).ToArray();

            Assert.That(work, Is.EquivalentTo(new[]
            {
                WorkSession.RestId, study, "choice_work_hobby_exercise", "choice_work_hobby_instrument",
                "choice_work_hobby_reading",
            }));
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

        // 자리는 저장해요. 0은 상가라 옛 저장은 상가이고, 모르는 값은 거절해요 (결정 701).
        [TestCase(ShopSpot.Commercial, 0)]
        [TestCase(ShopSpot.Alley, 1)]
        [TestCase(ShopSpot.Station, 2)]
        public void SaveKeepsTheSpot(ShopSpot spot, int saved)
        {
            ShopSession shop = Opened(ShopKind.Cafe, 0.5, 10_000_000, out SchoolLifeSession school, spot: spot);
            var life = new LifeData();
            shop.ToSave(life);
            var restored = new ShopSession(school, shop.StudentLoan, new ConstantRandom(0.5));
            restored.Restore(life);

            Assert.That((life.shop_spot, restored.Books.Spot), Is.EqualTo((saved, spot)));
            life.shop_spot = 3;
            var other = new ShopSession(school, shop.StudentLoan, new ConstantRandom(0.5));
            Assert.Throws<ArgumentException>(() => other.Restore(life));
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

        [Test]
        public void ServicePaydayGivesShareOfProfitWithoutLivingCost()
        {
            ShopSession shop = Opened(ShopKind.Cafe, 0.5, 10_000_000, out SchoolLifeSession school);
            long money = school.Money;
            Assert.That(shop.PassServiceDay(s_serviceDays[0] - 1), Is.Null, "월급날이 아니에요");

            ShopMonth month = ServiceMonth(shop, 0);

            // 흑자 3,350,000의 30%를 받고 창업 대출만 내요
            Assert.That((month.Profit, month.Living, month.Pension, month.Installment),
                Is.EqualTo((1_005_000L, 0, 0, 452_910L)));
            Assert.That(school.Money, Is.EqualTo(money + 1_005_000 - 452_910));
        }

        [Test]
        public void ServiceYearLeavesTheBooksAlone()
        {
            ShopSession shop = Opened(ShopKind.Cafe, 0.5, 30_000_000, out _);
            Months(shop, 3);
            ShopBooks books = shop.Books;
            var before = (books.Regulars, books.LossStreak, books.YearProfit, books.Stage, books.Years.Count,
                shop.LastPay);

            for (var i = 0; i < s_serviceDays.Length; i++)
            {
                ServiceMonth(shop, i);
            }

            Assert.That((books.Regulars, books.LossStreak, books.YearProfit, books.Stage, books.Years.Count,
                shop.LastPay), Is.EqualTo(before));
            Assert.That((s_serviceDays.Length, shop.Startup.MonthsLeft), Is.EqualTo((12, 45)));
        }

        [Test]
        public void ServiceLossMonthGivesNothingAndShortfallIsDebtWithInterest()
        {
            ShopSession shop = Opened(ShopKind.Cafe, 0.0, CafeOwn, out _);

            ShopMonth month = ServiceMonth(shop, 0);

            Assert.That((month.Profit, shop.Debt, shop.Books.LossStreak), Is.EqualTo((0L, 452_910L, 0)));
            for (var i = 1; i <= 12; i++)
            {
                ServiceMonth(shop, i); // 열세 번째 월급날에 지난 열두 달의 빚 이자가 붙어요
            }

            Assert.That(shop.Debt, Is.EqualTo(13 * 452_910L + (long)Math.Round(12 * 452_910L * 0.05)));
        }

        [Test]
        public void DebtClosesTheShopDuringServiceWithoutLivingCost()
        {
            ShopSession shop = Opened(ShopKind.Cafe, 0.0, CafeOwn, out _);
            Months(shop, 8); // 빚 28,596,160
            for (var i = 0; i < 4; i++)
            {
                ServiceMonth(shop, i);
            }

            long left = 8 * CafeLoss + 4 * 452_910L - 9_000_000; // 접고 받은 900만 원으로 갚은 뒤예요
            Assert.That((shop.State, shop.Debt), Is.EqualTo((ShopState.Closed, left)));

            ShopMonth month = ServiceMonth(shop, 4);

            Assert.That((month.Profit, month.Living, month.Installment), Is.EqualTo((0L, 0, 452_910L)));
            Assert.That(shop.Debt, Is.EqualTo(22_931_100)); // 이자 1,070,390과 납입만 더해져요
        }
    }
}
