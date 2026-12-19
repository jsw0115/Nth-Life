using System;
using System.Linq;
using NUnit.Framework;
using NthLife.DataModels;
using NthLife.Gauges;
using NthLife.Life;

namespace NthLife.Tests
{
    /// <summary>
    /// 노후에서 돈이 모자랄 칸 앞에서 묶음을 멈추고 생활비 대출을 내놓아요. 받으면 이어 가고, 안 받거나 마감까지 못 갚으면
    /// 빚으로 끝나요 (결정 533~535, 구현계획_노후생활비 L5~L12). 칸은 122·62·122·59일이라 월급날이 4·2·4·2번이에요.
    /// 값은 모두 초안이에요.
    /// </summary>
    public sealed class RetirementLoanTests
    {
        private const int Pay = 3_000_000;
        private const long Pension = 900_000;
        private const long Living = 2_100_000; // 월급의 70% (결정 529)
        private const long Start = 10_000_000;
        private const long Rich = 1_000_000_000L;

        private static readonly RetireActivity[] Hobbies =
            { RetireActivity.Hobby, RetireActivity.Hobby, RetireActivity.Hobby };

        private PrototypeRulesData _rules;

        [SetUp]
        public void SetUp() => _rules = TestData.Rules();

        private (SchoolLifeSession school, FinanceSession finance) At(int age, long money)
        {
            SchoolLifeSession school = WorkSessionTests.FinishedJobPrep(_rules);
            while (school.Age < age)
            {
                school.AddLeaveYear();
            }

            WorkSessionTests.Refill(school);
            school.AddMoney(money - school.Money);
            return (school, new FinanceSession(school, new ConstantRandom(0.5)));
        }

        private static RetirementSession Retire(SchoolLifeSession school, FinanceSession finance, int lastPay = Pay)
        {
            ChoiceData rest = school.FindChoice(WorkSession.RestId);
            return new RetirementSession(school, finance, lastPay, rest, new ConstantRandom(0.5));
        }

        // 60세 1,000만 원: 0칸 월급날 넷(840만)은 되고 1칸 둘(420만)에서 모자라 그 칸 앞에서 멈춰요.
        [Test]
        public void PassStopsBeforeShortSlot()
        {
            var (school, finance) = At(60, Start);
            int slots = school.SlotsDone;

            BundleReport report = Retire(school, finance).Pass(Hobbies);

            Assert.That((school.SlotsDone - slots, report.ToAge, report.EndAge), Is.EqualTo((1, 60, 65)));
            Assert.That((report.MoneyChange, report.Living), Is.EqualTo((-4 * Living, 4 * Living)));
            LoanOffer offer = report.LoanOffer;
            long gap = 56 * Living + 4 * (Living - Pension); // 60세 남은 8번 + 61~64세 48번 + 65세 4번
            Assert.That(offer.Amount, Is.EqualTo(gap - (Start - 4 * Living)));
            double rate = HousingRules.RateFor(finance.Housing.Credit.Grade);
            Assert.That((offer.Months, offer.Rate), Is.EqualTo((LivingLoan.Months, rate)));
            Assert.That(offer.Monthly, Is.EqualTo(HomeLoan.MonthlyPayment(offer.Amount, rate, LivingLoan.Months)));
        }

        [Test]
        public void EnoughMoneyHasNoOffer()
        {
            var (school, finance) = At(60, Rich);

            BundleReport report = Retire(school, finance).Pass(Hobbies);

            Assert.That((report.LoanOffer, report.ToAge, report.DebtEnd), Is.EqualTo(((LoanOffer)null, 65, false)));
        }

        // 생활비 60달치보다 돈이 많아도 이번 칸 대출 납입이 모자라면 카드가 떠요. 금액은 이 칸의 부족분이고, 받은 뒤 늘어난
        // 월 납입까지 넣어서 합치기 전 납입으로 센 값보다 커요 (결정 535·547).
        [Test]
        public void OfferCoversSlotWhenOnlyLoanDueIsShort()
        {
            var (school, finance) = At(70, Rich);
            finance.BorrowLiving(600_000_000L);
            const long money = 20_000_000;
            school.AddMoney(money - school.Money);
            long due = finance.LivingLoan.Due;
            const int lastPay = 100_000; // 생활비 70,000 · 연금 30,000
            RetirementSession session = Retire(school, finance, lastPay);

            BundleReport stop = session.Pass(Hobbies);

            LoanOffer offer = stop.LoanOffer;
            Assert.That(offer.Amount, Is.GreaterThanOrEqualTo(4 * (due + 40_000) - money), "0칸 월급날 넷");
            Assert.That((offer.Months, offer.Rate), Is.EqualTo((LivingLoan.Months, finance.LivingLoan.Rate)));
            long balance = finance.LivingLoan.Balance + offer.Amount;
            long monthly = HomeLoan.MonthlyPayment(balance, finance.LivingLoan.Rate, LivingLoan.Months);
            Assert.That(offer.Monthly, Is.EqualTo(monthly), "합친 잔액으로 다시 계산해요 (L8)");
            AcceptAndPass(school, finance, session, stop, stop.EndAge);
        }

        // 카드 금액을 받고 endAge까지 이어 가요. 받은 장부가 카드와 같고, 지나간 월급날마다 생활비 대출을 다 낸 장부와 같아요
        // (Miss가 있으면 이자만큼 어긋나요). 전세(이자만 내는 장부)는 못 낸 달에 이자가 붙어 잔액이 늘어서 신용이 이미
        // 5등급이어도 잡혀요. 원리금 대출은 원금 상환이 가릴 수 있고, 주택 대출이 없으면 아무것도 안 봐요. 끝에 돈이 0 아래로
        // 안 가요 (월급날마다 보려면 운영 코드에 훅이 필요해요).
        private static void AcceptAndPass(SchoolLifeSession school, FinanceSession finance, RetirementSession session,
            BundleReport stop, int endAge)
        {
            LoanOffer offer = stop.LoanOffer;
            finance.BorrowLiving(offer.Amount);
            LivingLoan loan = finance.LivingLoan;
            Assert.That((loan.DueMonths, loan.Rate, loan.Monthly),
                Is.EqualTo((offer.Months, offer.Rate, offer.Monthly)));
            LivingLoan paid = LivingLoan.Restore(loan.Balance, loan.Rate, loan.DueMonths, loan.Monthly, loan.Defaulted);
            (long home, int grade) = (finance.Housing.LoanBalance, finance.Housing.Credit.Grade);

            BundleReport rest = session.Resume(Hobbies, endAge);

            Assert.That(finance.Housing.LoanBalance, Is.LessThanOrEqualTo(home), "주택·전세 상환을 못 낸 달이 있어요");
            Assert.That(rest.Living, Is.GreaterThan(0), "월급날이 지났어요");
            PayPaydays(paid, rest.Living / session.Living);
            Assert.That((loan.Balance, loan.DueMonths), Is.EqualTo((paid.Balance, paid.DueMonths)), "월급날마다 냈어요");
            Assert.That((finance.Housing.Credit.Grade, school.Money >= 0, rest.DebtEnd),
                Is.EqualTo((grade, true, false)));
        }

        private static void PayPaydays(LivingLoan loan, long count)
        {
            for (long i = 0; i < count; i++)
            {
                loan.Pay();
            }
        }

        // 이 칸 월급날 paydays번의 주택·전세 상환(H)은 낼 수 있고, 생활비 대출 납입(L)까지는 1원 모자라요. 생활비·연금은
        // 없어요(마지막 월급 0). 예전 어림은 L만 봐서 카드가 없었어요 (결정 547).
        private static void AssertShortByOneGetsCard(SchoolLifeSession school, FinanceSession finance, int paydays)
        {
            finance.BorrowLiving(Start);
            long home = paydays * finance.Housing.Loan.Due;
            long living = paydays * finance.LivingLoan.Due;
            school.AddMoney(home + living - 1 - school.Money);
            int slots = school.SlotsDone;

            BundleReport report = Retire(school, finance, 0).Pass(Hobbies);

            Assert.That((report.LoanOffer != null, school.SlotsDone), Is.EqualTo((true, slots)), "이 칸 앞에서 멈춰요");
            Assert.That(report.LoanOffer.Amount, Is.GreaterThanOrEqualTo(1));
        }

        // 70세 0칸(월급날 넷)이고 주택 대출을 다달이 갚아요.
        [Test]
        public void HomeLoanRepaymentTriggersOffer()
        {
            var (school, finance) = At(70, Rich);
            finance.Housing.BuyHome(500_000_000, 350_000_000);

            AssertShortByOneGetsCard(school, finance, 4);
        }

        // 65세 3칸(월급날 둘)이고 전세 대출 이자를 내요.
        [Test]
        public void JeonseInterestCounts()
        {
            var (school, finance) = JeonseAt65();

            AssertShortByOneGetsCard(school, finance, 2);
        }

        // 60세 1칸(월급날 둘): 돈이 생활비 두 번만큼이면 첫 월급날 뒤 남은 돈(생활비 한 번, 28,000원)으로는 적금(10만 원)도
        // 신문값(30,000원)도 못 내서 빠지고 카드도 없어요. 신문은 꺼져요. 다음 칸 앞에서 돈이 없어 멈춰요 (C2).
        [Test]
        public void NewspaperAndSavingAloneNeverAsk()
        {
            SchoolLifeSession school = WorkSessionTests.FinishedJobPrep(_rules);
            var finance = new FinanceSession(school, new ConstantRandom(0.5));
            Assert.That(finance.JoinSaving(FinanceRules.SavingStep), Is.True, "적금은 젊을 때만 들어요");
            finance.SetNewspaper(true);
            while (school.Age < 60)
            {
                school.AddLeaveYear();
            }

            WorkSessionTests.Refill(school);
            PassRetiredSlots(school, 1);
            school.AddMoney(2 * 28_000 - school.Money);
            int slots = school.SlotsDone;

            Retire(school, finance, 40_000).Pass(Hobbies); // 생활비 28,000원

            Assert.That((school.SlotsDone - slots, school.Money, finance.Newspaper), Is.EqualTo((1, 0L, false)));
            Assert.That(finance.Saving.MonthsPaid, Is.EqualTo(0));
        }

        // 60세 1칸(월급날 둘): 돈이 생활비 두 번 + 10,000원이라 첫 월급날 뒤 38,000원에서 신문값(30,000원)을 내고, 그 탓에
        // 둘째 월급날에 -20,000원이 돼요. 신문값을 안 빼면 10,000원이 남아 카드가 없어요 (C2).
        [Test]
        public void PaidNewspaperFeeMakesNextPaydayShort()
        {
            SchoolLifeSession school = WorkSessionTests.FinishedJobPrep(_rules);
            var finance = new FinanceSession(school, new ConstantRandom(0.5));
            finance.SetNewspaper(true);
            while (school.Age < 60)
            {
                school.AddLeaveYear();
            }

            WorkSessionTests.Refill(school);
            PassRetiredSlots(school, 1);
            school.AddMoney(2 * 28_000 + 10_000 - school.Money);
            int slots = school.SlotsDone;

            BundleReport report = Retire(school, finance, 40_000).Pass(Hobbies); // 생활비 28,000원

            Assert.That((report.LoanOffer != null, school.SlotsDone - slots), Is.EqualTo((true, 0)), "칸을 보내기 전에 떠요");
        }

        // 65세 3칸(월급날 둘): 전세 이자와 큰 생활비 대출 납입 때문에 칸 부족분이 금액을 정해요. 받고 그 칸을 보내면 못 낸
        // 달이 없어요 (결정 547).
        [Test]
        public void AcceptedOfferCoversTheSlot()
        {
            var (school, finance) = JeonseAt65();
            finance.BorrowLiving(600_000_000L);
            school.AddMoney(20_000_000 - school.Money);
            RetirementSession session = Retire(school, finance, 100_000);

            BundleReport stop = session.Pass(Hobbies);

            Assert.That(stop.LoanOffer, Is.Not.Null);
            AcceptAndPass(school, finance, session, stop, school.Age + 1);
        }

        // 70세 3칸(월급날 둘)에 남은 달 3: 합친 월 납입이 많이 늘어도 받은 칸에 못 낸 달이 없어요 (C3). 월급을 1만 원으로
        // 낮춰 60달 (생활비 − 연금) 합보다 칸 부족분이 금액을 정해요.
        [Test]
        public void ShortRemainingMonthsStillCovers()
        {
            var (school, finance) = LoanedAt70(3, 0);
            PassRetiredSlots(school, 3);
            RetirementSession session = Retire(school, finance, 10_000);

            BundleReport stop = session.Pass(Hobbies);

            Assert.That(stop.LoanOffer.Months, Is.EqualTo(3));
            AcceptAndPass(school, finance, session, stop, school.Age + 1);
        }

        // 카드의 기간·금리·월 납입은 받은 뒤 장부와 같아요 (Quote 대신 복사 장부에서 읽어요).
        [Test]
        public void OfferMatchesBorrow()
        {
            var (school, finance) = LoanedAt70(7, 0);
            LoanOffer offer = Retire(school, finance, 100_000).Pass(Hobbies).LoanOffer;

            finance.BorrowLiving(offer.Amount);

            LivingLoan loan = finance.LivingLoan;
            Assert.That((loan.DueMonths, loan.Rate, loan.Monthly),
                Is.EqualTo((offer.Months, offer.Rate, offer.Monthly)));
        }

        [Test]
        public void AcceptLoanContinuesBundle()
        {
            var (school, finance) = At(60, Start);
            RetirementSession session = Retire(school, finance);
            BundleReport stop = session.Pass(Hobbies);
            finance.BorrowLiving(stop.LoanOffer.Amount);
            long monthly = finance.LivingLoan.Monthly;
            int slots = school.SlotsDone;

            BundleReport rest = session.Resume(Hobbies, stop.EndAge);

            int paydays = (int)(rest.Living / Living);
            Assert.That(school.SlotsDone, Is.GreaterThan(slots));
            Assert.That((rest.EndAge, finance.LivingLoan.IsOpen), Is.EqualTo((65, true)));
            Assert.That(finance.LivingLoan.DueMonths, Is.EqualTo(LivingLoan.Months - paydays), "월급날마다 한 번");
            Assert.That(rest.MoneyChange, Is.EqualTo(-(Living + monthly) * paydays), "생활비와 월 납입이 빠져요");
        }

        [Test]
        public void DeclineEndsLife()
        {
            var (school, finance) = At(60, Start);
            RetirementSession session = Retire(school, finance);
            Assert.That(session.Pass(Hobbies).LoanOffer, Is.Not.Null);

            school.EndByDebt();

            Assert.That((session.Over, school.IsEarlyEnded, school.EndedByDebt), Is.EqualTo((true, true, true)));
            Assert.That(school.ZeroLimitReached, Is.False);
            Assert.Throws<InvalidOperationException>(() => session.Pass(Hobbies));
            var again = new SchoolLifeSession(TestData.Choices(), TestData.Schools(), _rules, new FakeRandom());
            again.Restore(school.ToSave());
            Assert.That(again.EndedByDebt, Is.True, "저장 칸을 더하지 않아도 다시 켜면 빚 종료예요");
        }

        // 59달을 낸 뒤 마감 달: 돈이 없으면 그 월급날에 끝나고, [돈 관리]처럼 먼저 갚아 두면 안 끝나요.
        [TestCase(false)]
        [TestCase(true)]
        public void DefaultEndsAtDeadline(bool payOff)
        {
            var (school, finance) = At(70, Rich);
            finance.BorrowLiving(Start);
            PassPaydays(finance, LivingLoan.Months - 1);
            finance.PayOffLivingLoan(payOff ? long.MaxValue : 0);
            school.AddMoney(payOff ? 0 : -school.Money); // 마감 달에 낼 돈이 없어요

            RetirementSession session = Retire(school, finance, 0);
            BundleReport report = session.Resume(Hobbies, 71); // 첫 칸은 다시 묻지 않고 보내요
            Assert.That((report.DebtEnd, session.Over, school.EndedByDebt), Is.EqualTo((!payOff, !payOff, !payOff)));
            Assert.That(report.ToAge, Is.EqualTo(payOff ? 71 : 70));
        }

        private static void PassPaydays(FinanceSession finance, int count)
        {
            for (var i = 0; i < count; i++)
            {
                finance.PassDay(0, 0, true, retired: true);
            }
        }

        [Test]
        public void PayOffNeedsMoney()
        {
            var (school, finance) = At(70, Start);
            finance.BorrowLiving(Start);
            school.AddMoney(3_000_000 - school.Money);

            Assert.That(finance.PayOffLivingLoan(long.MaxValue), Is.EqualTo(3_000_000));
            Assert.That((school.Money, finance.LivingLoan.Balance), Is.EqualTo((0L, Start - 3_000_000)));
        }

        // 멈추고 대출 없이 이어 가도, 돈이 넉넉해 멈추지 않은 판과 현금 변화·건강·멘탈·칸이 같아요. 78세에 시작해서 건강 감소가
        // 80세 앞뒤로 달라지고, 멘탈을 40으로 낮춰 첫 해들이 100에 눌리지 않게 해요: 나이나 멘탈 계산이 이어 가는 길에서 어긋나면 보여요.
        [Test]
        public void ResumeEqualsUninterrupted()
        {
            var (school, finance) = At(78, Start);
            var (rich, richFinance) = At(78, Rich);
            school.Gauges.Set(GaugeType.Mental, 40);
            rich.Gauges.Set(GaugeType.Mental, 40);
            RetirementSession stopping = Retire(school, finance);
            BundleReport report = stopping.Pass(Hobbies);
            Assert.That(school.SlotInYear, Is.Not.EqualTo(0), "한 해 중간에서 멈췄어요");
            while (report.LoanOffer != null)
            {
                report = stopping.Resume(Hobbies, report.EndAge);
            }

            Retire(rich, richFinance).Pass(Hobbies);

            Assert.That((school.SlotsDone, school.Age), Is.EqualTo((rich.SlotsDone, rich.Age)));
            Assert.That(school.Age, Is.EqualTo(83));
            Assert.That(school.Money - Start, Is.EqualTo(rich.Money - Rich));
            Assert.That(Survival(school), Is.EqualTo(Survival(rich)), "체력·멘탈·건강");
        }

        private static int[] Survival(SchoolLifeSession school) =>
            GaugeTypes.Survival.Select(type => school.Gauges.Get(type)).ToArray();

        // 65세 3칸(1·2월 월급날 둘)만 보내요. 전세 대출 1억 4천만 원은 이자만 내요.
        private (SchoolLifeSession school, FinanceSession finance) JeonseAt65()
        {
            var (school, finance) = At(65, 60_000_000);
            Assert.That(finance.MoveHome(HomeStage.Jeonse), Is.True);
            for (var i = 0; i < GameCalendar.SlotsPerYear - 1; i++)
            {
                school.PassRetiredSlot();
            }

            return (school, finance);
        }

        // 월급날 차례 잠금 ① 생활비 − 가 주택 상환보다 먼저예요. 연금을 넣으면 딱 상환액이지만 생활비를 빼면 모자라요.
        // 연금 + 와 생활비 − 는 둘 다 늘 일어나서 둘 사이 차례는 돈으로 볼 수 없어요 (R10).
        [Test]
        public void PaydayTakesLivingBeforeHomeLoan()
        {
            var (school, finance) = JeonseAt65();
            long loan = finance.Housing.LoanBalance;
            long due = finance.Housing.Loan.Due;
            school.AddMoney(due - Pension - school.Money);

            Retire(school, finance).Resume(Hobbies, school.Age + 1);

            Assert.That(finance.Housing.LoanBalance, Is.GreaterThan(loan + due), "두 달 다 못 냈어요");
        }

        // 월급날 차례 잠금 ② (마감 달 말고) 주택 상환이 생활비 대출 납입보다 먼저예요. 생활비 뒤 남은 돈은 둘 중 하나만 낼 수 있어요.
        [Test]
        public void PaydayRepaysHomeLoanBeforeLivingLoan()
        {
            var (school, finance) = JeonseAt65();
            finance.BorrowLiving(100_000_000L);
            long balance = finance.LivingLoan.Balance;
            long home = finance.Housing.Loan.Due;
            school.AddMoney(finance.LivingLoan.Due + home / 2 + Living - Pension - school.Money);

            Retire(school, finance).Resume(Hobbies, school.Age + 1);

            Assert.That(finance.LivingLoan.Balance, Is.GreaterThan(balance), "생활비 대출은 이자만 붙었어요");
            Assert.That(finance.LivingLoan.DueMonths, Is.EqualTo(LivingLoan.Months - 2));
        }

        // 노후에서도 마감 달에는 생활비 대출이 먼저예요 (결정 545): 주택 상환과 마지막 납입을 더한 돈에 1원이 모자라도 안 끝나요.
        [Test]
        public void RetiredDeadlineMonthGapGoesOn()
        {
            var (school, finance) = JeonseAt65();
            school.AddMoney(Rich);
            finance.BorrowLiving(Start);
            PassPaydays(finance, LivingLoan.Months - 1);
            Assert.That(finance.LivingLoan.DueMonths, Is.EqualTo(1));
            school.AddMoney(finance.Housing.Loan.Due + finance.LivingLoan.Due - 1 - school.Money);
            int slots = school.SlotsDone;

            BundleReport report = Retire(school, finance, 0).Pass(Hobbies);

            Assert.That((report.DebtEnd, school.EndedByDebt), Is.EqualTo((false, false)));
            Assert.That(finance.LivingLoan.IsOpen, Is.False);
            Assert.That(school.SlotsDone, Is.GreaterThan(slots), "마감 달이 낀 칸을 지났어요");
        }

        // 생활비 대출을 받고 남은 달이 left달인 70세 판이에요 (월급 10만 원: 생활비 7만 · 연금 3만).
        private (SchoolLifeSession school, FinanceSession finance) LoanedAt70(int left, long money)
        {
            var (school, finance) = At(70, Rich);
            finance.BorrowLiving(Start);
            PassPaydays(finance, LivingLoan.Months - left);
            school.AddMoney(money - school.Money);
            return (school, finance);
        }

        // 이 칸 월급날 안에 마감 달 월급날이 끼면 칸 앞에서 카드도 없고 아무것도 안 바꿔요 (결정 543): 인생은 그 월급날에 직장과
        // 같은 길(PayLivingLoan → Miss → Defaulted)로 끝나요. 칸은 하나도 지나지 않아요. 월급날이 4번인 칸(0)은 남은 달 1·3·4,
        // 2번인 칸(1)은 남은 달 2가 마감 달 월급날이에요.
        [TestCase(0, 1)]
        [TestCase(0, 3)]
        [TestCase(0, 4)]
        [TestCase(1, 2)]
        public void DeadlineInSlotShortEndsAtPaydayWithoutCard(int slotInYear, int left)
        {
            var (school, finance) = LoanedAt70(left, 0);
            PassRetiredSlots(school, slotInYear);
            int slots = school.SlotsDone;
            RetirementSession session = Retire(school, finance, 100_000);

            BundleReport report = session.Pass(Hobbies);

            Assert.That((report.LoanOffer, report.DebtEnd, report.ToAge), Is.EqualTo(((LoanOffer)null, true, 70)));
            Assert.That((school.SlotsDone, session.Over, school.EndedByDebt), Is.EqualTo((slots, true, true)));
            Assert.That(report.Living, Is.EqualTo(left * 70_000L), "마감 달 월급날까지 월급날이 지나요");
        }

        // 마감 달 월급날이 이 칸 뒤에 있으면 모자랄 때 카드가 떠요: 월급날 4번인 칸에 남은 달 5, 2번인 칸에 남은 달 3이 경계예요.
        // 합친 장부의 남은 달 그대로예요 (L8).
        [TestCase(0, 5)]
        [TestCase(0, 7)]
        [TestCase(1, 3)]
        public void DeadlineBeyondSlotShortGetsCard(int slotInYear, int left)
        {
            var (school, finance) = LoanedAt70(left, 0);
            PassRetiredSlots(school, slotInYear);

            BundleReport report = Retire(school, finance, 100_000).Pass(Hobbies);

            Assert.That((report.DebtEnd, school.IsEarlyEnded), Is.EqualTo((false, false)));
            Assert.That(report.LoanOffer, Is.Not.Null);
            Assert.That(report.LoanOffer.Months, Is.EqualTo(left));
        }

        private static void PassRetiredSlots(SchoolLifeSession school, int count)
        {
            for (var i = 0; i < count; i++)
            {
                school.PassRetiredSlot();
            }
        }

        // 마감 달에 낼 돈이 있으면 안 끝나요: 마감 달 월급날이 낀 칸은 카드 없이 지나고(돈이 모자랄 듯해도 실제 월급날에 봐요),
        // 마감 뒤의 모자람은 다음 칸 앞에서 새 60달 대출로 봐요.
        [Test]
        public void DeadlineMonthWithMoneyPassesWithoutCardAndLaterShortWaitsForNextSlot()
        {
            var (school, finance) = LoanedAt70(1, 0);
            long last = finance.LivingLoan.Due;
            school.AddMoney(last + 200_000);
            int slots = school.SlotsDone;

            BundleReport report = Retire(school, finance, 100_000).Pass(Hobbies);

            Assert.That(school.SlotsDone - slots, Is.EqualTo(1), "마감 달이 낀 첫 칸은 카드 없이 지나요");
            Assert.That((finance.LivingLoan.IsOpen, report.DebtEnd), Is.EqualTo((false, false)));
            Assert.That(report.LoanOffer, Is.Not.Null, "다음 칸 앞에서 새 대출이에요");
            Assert.That(report.LoanOffer.Months, Is.EqualTo(LivingLoan.Months));
        }

        // 빌린 돈은 현금과 빚이 같이 늘어서 순자산(유산·파이어족)은 그대로예요.
        [Test]
        public void NetWorthSubtractsLivingLoan()
        {
            var (_, finance) = At(70, Start);
            long before = finance.NetWorth(0);

            finance.BorrowLiving(Start);

            Assert.That(finance.NetWorth(0), Is.EqualTo(before));
        }
    }
}
