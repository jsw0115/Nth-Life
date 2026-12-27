using System;
using System.Linq;
using NUnit.Framework;
using NthLife.DataModels;
using NthLife.Gauges;
using NthLife.Life;

namespace NthLife.Tests
{
    /// <summary>
    /// 돈 세션에 주거를 이어요: 월급날 청년월세, 본가 월말, 이사, 쉬기 회복 배율, 순자산, 학자금 신용
    /// (결정 127·157·435·456·458·464, 구현계획_주거 Task 3). 값은 모두 초안이에요.
    /// </summary>
    public sealed class HousingFinanceTests
    {
        private const int Slot = 0;
        private const int Payday = 24;

        private PrototypeRulesData _rules;

        [SetUp]
        public void SetUp() => _rules = TestData.Rules();

        private FinanceSession Begin(long money, out SchoolLifeSession school)
        {
            return Begin(money, FinanceSessionTests.Year(), out school);
        }

        private FinanceSession Begin(long money, FakeRandom random, out SchoolLifeSession school)
        {
            school = WorkSessionTests.BeginWork(_rules, 50).school;
            school.AddMoney(money - school.Money);
            return new FinanceSession(school, random);
        }

        [Test]
        public void PaydaySubsidyBeforeSaving()
        {
            var finance = Begin(100_000, out var school);
            Assert.IsTrue(finance.MoveHome(HomeStage.OneRoom));
            Assert.IsTrue(finance.JoinSaving(300_000));

            finance.PassDay(Slot, Payday, true);

            Assert.AreEqual(0L, school.Money, "월세 지원 200,000이 먼저 들어와 적금 300,000을 낼 수 있어요");
            Assert.AreEqual(1, finance.Saving.MonthsPaid);
            Assert.AreEqual(23, finance.Housing.SubsidyLeft);
        }

        [Test]
        public void NoSubsidyAtParents()
        {
            var finance = Begin(100_000, out var school);

            finance.PassDay(Slot, Payday, true);

            Assert.AreEqual(100_000L, school.Money);
            Assert.AreEqual(24, finance.Housing.SubsidyLeft);
        }

        [Test]
        public void ParentsMonthEndGauges()
        {
            var finance = Begin(0, out var school);
            int stamina = school.Gauges.Get(GaugeType.Stamina);
            int mental = school.Gauges.Get(GaugeType.Mental);

            FinanceSessionTests.MonthEnds(finance, 3);

            Assert.AreEqual(stamina - 3, school.Gauges.Get(GaugeType.Stamina));
            Assert.AreEqual(mental - 2, school.Gauges.Get(GaugeType.Mental));
            Assert.AreEqual(HousingNote.Nag, finance.TakeHousingNote());
            Assert.AreEqual(HousingNote.None, finance.TakeHousingNote());
        }

        [Test]
        public void NoGaugeChangeOutsideParents()
        {
            var finance = Begin(0, out var school);
            Assert.IsTrue(finance.MoveHome(HomeStage.OneRoom));
            int stamina = school.Gauges.Get(GaugeType.Stamina);

            FinanceSessionTests.MonthEnds(finance, 3);

            Assert.AreEqual(stamina, school.Gauges.Get(GaugeType.Stamina));
            Assert.AreEqual(HousingNote.None, finance.TakeHousingNote());
        }

        [Test]
        public void MoveHomeMovesCash()
        {
            var finance = Begin(15_000_000, out var school);
            long before = finance.NetWorth(0);

            Assert.IsTrue(finance.MoveHome(HomeStage.Officetel));

            Assert.AreEqual(5_000_000L, school.Money);
            Assert.AreEqual(10_000_000L, finance.Housing.Deposit);
            Assert.AreEqual(before, finance.NetWorth(0), "보증금도 순자산이에요");
            Assert.AreEqual(5, school.RecoveryBonusPercent);
            Assert.AreEqual(WorkSession.RestId, school.RecoveryBonusId);
        }

        [Test]
        public void MoveHomeFailsQuietly()
        {
            var finance = Begin(9_999_999, out var school);

            Assert.IsFalse(finance.MoveHome(HomeStage.Officetel));

            Assert.AreEqual(9_999_999L, school.Money);
            Assert.AreEqual(HomeStage.Parents, finance.Housing.Stage);
            Assert.AreEqual(0L, finance.Housing.Deposit);
            Assert.AreEqual(0, school.RecoveryBonusPercent);
            Assert.IsFalse(finance.MoveHome(HomeStage.Parents), "같은 곳으로는 못 옮겨요");
            Assert.IsFalse(finance.MoveHome(HomeStage.Owned), "내 집은 사야 해요");
        }

        [Test]
        public void MoveRoundTripConserves()
        {
            var finance = Begin(15_000_000, out var school);
            Assert.IsTrue(finance.MoveHome(HomeStage.OneRoom));
            long start = school.Money;

            Assert.IsTrue(finance.MoveHome(HomeStage.Officetel));
            Assert.IsTrue(finance.MoveHome(HomeStage.OneRoom));

            Assert.AreEqual(start, school.Money);
            Assert.AreEqual(0L, finance.Housing.Deposit);
            Assert.AreEqual(0, school.RecoveryBonusPercent);
        }

        [Test]
        public void RecoveryBonusScalesOnlyGains()
        {
            var table = TestTables.Uniform(0, new GaugeValues { stamina = 10, mental = -4, health = 2, language = 3 });
            int[] plain = Year(table, 0, true);
            int[] boosted = Year(table, 50, true);

            // 칸 값은 한 해에 3배로 쌓여요 (결정 390): 체력 10 -> 15는 한 해 +15, 건강 2 -> 3은 +3.
            Assert.AreEqual(15, boosted[0] - plain[0], "체력 늘어난 몫 10 -> 15");
            Assert.AreEqual(3, boosted[1] - plain[1], "건강 늘어난 몫 2 -> 3");
            Assert.AreEqual(0, boosted[2] - plain[2], "줄어드는 멘탈은 그대로예요");
            Assert.AreEqual(0, boosted[3] - plain[3], "다른 능력치는 그대로예요");
        }

        [Test]
        public void RecoveryBonusSkipsOtherChoices()
        {
            var table = TestTables.Uniform(0, new GaugeValues { stamina = 10, mental = -4, health = 2 });

            Assert.AreEqual(Year(table, 0, true), Year(table, 50, false), "다른 보기에 준 배율은 안 먹어요");
        }

        // 한 해 네 칸을 같은 첫 보기로 보내고 체력·건강 늘어난 합, 멘탈·언어 변화를 돌려줘요. onPick이면 그 보기에 배율을 줘요.
        private int[] Year(ChoiceTable table, int bonus, bool onPick)
        {
            var school = new SchoolLifeSession(table, TestData.Schools(), _rules, new FakeRandom());
            school.Start(2, "male", TestData.GeneralHigh);
            int mental = school.Gauges.Get(GaugeType.Mental);
            int language = school.Gauges.Get(GaugeType.Language);
            var gains = new int[2];
            for (int i = 0; i < GameCalendar.SlotsPerYear; i++)
            {
                int[] slot = PlaySlot(school, bonus, onPick);
                gains[0] += slot[0];
                gains[1] += slot[1];
            }

            int mentalChange = school.Gauges.Get(GaugeType.Mental) - mental;
            return new[] { gains[0], gains[1], mentalChange, school.Gauges.Get(GaugeType.Language) - language };
        }

        // 체력·건강을 40으로 맞추고 첫 보기를 고른 뒤 두 게이지가 늘어난 몫을 돌려줘요.
        private static int[] PlaySlot(SchoolLifeSession school, int bonus, bool onPick)
        {
            school.Gauges.Set(GaugeType.Stamina, 40);
            school.Gauges.Set(GaugeType.Health, 40);
            ChoiceData pick = school.BeginSlot().Affordable[0];
            school.SetRecoveryBonus(onPick ? pick.id : "other", bonus);
            school.Choose(pick);
            return new[] { school.Gauges.Get(GaugeType.Stamina) - 40, school.Gauges.Get(GaugeType.Health) - 40 };
        }

        [Test]
        public void RecoveryBonusRaisesRestAtWork()
        {
            int plain = RestGain(0, GaugeType.Stamina);
            int boosted = RestGain(40, GaugeType.Stamina);

            Assert.Greater(plain, 0);
            Assert.AreEqual(18, boosted - plain, "체력 15의 40%는 한 해에 3 x 15 x 40 / 100 = 18");
        }

        [Test]
        public void SmallRestBonusStillCounts()
        {
            int stamina = RestGain(5, GaugeType.Stamina) - RestGain(0, GaugeType.Stamina);
            int health = RestGain(15, GaugeType.Health) - RestGain(0, GaugeType.Health);

            Assert.AreEqual(2, stamina, "오피스텔 5%: 3 x 15 x 5 / 100 = 2.25 -> 2");
            Assert.AreEqual(1, health, "내 집 15%: 3 x 3 x 15 / 100 = 1.35 -> 1");
        }

        [Test]
        public void RecoveryExtraSplitsTheYear()
        {
            foreach (var (gain, percent) in new[] { (15, 5), (15, 10), (15, 15), (3, 15), (3, 5), (10, 50) })
            {
                int sum = 0;
                for (int slot = 0; slot < GameCalendar.SlotsPerYear; slot++)
                {
                    int upTo = ExpectedCumulative(gain, percent, slot + 1);
                    int expected = upTo - ExpectedCumulative(gain, percent, slot);
                    int extra = HousingRules.RecoveryExtra(gain, percent, slot);
                    Assert.AreEqual(expected, extra, $"{gain} {percent}% {slot}번 칸");
                    sum += extra;
                }

                Assert.AreEqual(3 * gain * percent / 100, sum, $"{gain} {percent}% 한 해 합");
            }
        }

        // 앞 slots칸까지 덤의 누적: 3 x gain x percent x (그 칸들의 날수 합) / (100 x 365)를 버려요.
        private static int ExpectedCumulative(int gain, int percent, int slots)
        {
            int days = 0;
            for (int i = 0; i < slots; i++)
            {
                days += GameCalendar.DaysIn(i);
            }

            return (int)(3L * gain * percent * days / (100L * 365));
        }

        [Test]
        public void RecoveryExtraIgnoresLossesAndZero()
        {
            Assert.AreEqual(0, HousingRules.RecoveryExtra(-5, 50, 0));
            Assert.AreEqual(0, HousingRules.RecoveryExtra(0, 50, 1));
            Assert.AreEqual(0, HousingRules.RecoveryExtra(15, 0, 2));
        }

        private int RestGain(int percent, GaugeType type)
        {
            SchoolLifeSession school = WorkSessionTests.BeginWork(_rules, 50).school;
            school.SetRecoveryBonus(WorkSession.RestId, percent);
            int gain = 0;
            for (int i = 0; i < GameCalendar.SlotsPerYear; i++)
            {
                school.Gauges.Set(type, 20);
                school.BeginSlot();
                ChoiceData rest = school.PickForPlace(Place.Home);
                Assert.AreEqual(WorkSession.RestId, rest.id);
                school.ChooseAtPlace(Place.Home, rest);
                gain += school.Gauges.Get(type) - 20;
            }

            return gain;
        }

        [Test]
        public void RecoveryBonusRejectsNegative()
        {
            var school = WorkSessionTests.BeginWork(_rules, 50).school;

            Assert.Throws<ArgumentOutOfRangeException>(() => school.SetRecoveryBonus(WorkSession.RestId, -1));
            Assert.AreEqual(0, school.RecoveryBonusPercent);
        }

        // 새 인생(Start)은 집 쉬기 덤을 지워요: 앞 인생이 전세로 끝나도 다음 인생은 본가(0%)로 시작해요 (결정 456, 최종 리뷰 I-1).
        [Test]
        public void NewLifeClearsRecoveryBonus()
        {
            var school = WorkSessionTests.BeginWork(_rules, 50).school;
            school.SetRecoveryBonus(WorkSession.RestId, HousingRules.RestBonusPercent[(int)HomeStage.Jeonse]);
            Assert.AreEqual(10, school.RecoveryBonusPercent);

            school.Start(4, "female", TestData.GeneralHigh);

            Assert.AreEqual(0, school.RecoveryBonusPercent);
            Assert.IsNull(school.RecoveryBonusId);
        }

        [Test]
        public void PaydaySubsidyIsRemembered()
        {
            var finance = Begin(100_000, out _);
            Assert.IsTrue(finance.MoveHome(HomeStage.OneRoom));

            finance.PassDay(Slot, Payday, true);
            Assert.AreEqual(HousingRules.SubsidyMonthly, finance.PaydaySubsidy);

            finance.PassDay(Slot, Payday - 1, false);
            Assert.AreEqual(0, finance.PaydaySubsidy, "월급날이 아닌 날은 0이에요");
        }

        [Test]
        public void NetWorthCountsDeposit()
        {
            var finance = Begin(12_000_000, out _);
            Assert.IsTrue(finance.MoveHome(HomeStage.Officetel));

            Assert.AreEqual(12_000_000L - 3_000_000L, finance.NetWorth(3_000_000));
        }

        [Test]
        public void StudentLoanCredit()
        {
            var finance = Begin(0, out _);

            finance.StudentLoanSettled(new YearEndReport { RepayShort = true, LoanLeft = 500, Repaid = 100 });
            Assert.AreEqual(4, finance.Housing.Credit.Grade);
            Assert.AreEqual(HousingNote.CreditDown, finance.TakeHousingNote());

            finance = Begin(0, out _);
            finance.StudentLoanSettled(new YearEndReport { LoanLeft = 0, Repaid = 1000 });
            Assert.AreEqual(2, finance.Housing.Credit.Grade);
            Assert.AreEqual(HousingNote.CreditUp, finance.TakeHousingNote());

            finance = Begin(0, out _);
            finance.StudentLoanSettled(new YearEndReport { LoanLeft = 0, Repaid = 0 });
            Assert.AreEqual(3, finance.Housing.Credit.Grade);
            Assert.AreEqual(HousingNote.None, finance.TakeHousingNote());
        }

        [Test]
        public void StudentLoanCreditStopsAtEnds()
        {
            var finance = Begin(0, out _);
            for (int i = 0; i < 4; i++)
            {
                finance.StudentLoanSettled(new YearEndReport { RepayShort = true, LoanLeft = 1 });
            }

            Assert.AreEqual(5, finance.Housing.Credit.Grade);
            for (int i = 0; i < 2; i++)
            {
                Assert.AreNotEqual(HousingNote.None, finance.TakeHousingNote());
            }
        }

        [Test]
        public void StudentLoanSettledRejectsNull()
        {
            var finance = Begin(0, out _);

            Assert.Throws<ArgumentNullException>(() => finance.StudentLoanSettled(null));
        }

        // ---- 묶음 B: 집 사기·팔기, 전세 대출, 월급날 상환, 연말 집값 (구현계획_주거 Task 8) ----

        private const long Price = 500_000_000L;

        // 내 집 장부를 저장 칸으로 만들어요 (집값 price, 산 값 bought, 대출 잔액 balance와 남은 달, 3등급 금리 5%).
        private static HousingSaveData OwnedSave(long price, long bought, long balance, int monthsLeft = 360)
        {
            return new HousingSaveData
            {
                has_housing = true,
                stage = (int)HomeStage.Owned,
                has_loan = balance > 0,
                loan_balance = balance,
                loan_rate = 0.05,
                loan_months_left = monthsLeft,
                loan_monthly = 1_878_876,
                house_price = price,
                bought_price = bought,
            };
        }

        private static FinanceSession Owner(FinanceSession finance, HousingSaveData save)
        {
            finance.Housing.Restore(save, new CreditSaveData());
            return finance;
        }

        [Test]
        public void BuyHouse()
        {
            var finance = Begin(160_000_000, out var school);

            HousePurchase preview = finance.PreviewPurchase();
            Assert.IsTrue(preview.CanBuy);
            Assert.AreEqual(Price, preview.Price);
            Assert.AreEqual(150_000_000L, preview.Down);
            Assert.AreEqual(350_000_000L, preview.Loan);
            Assert.AreEqual(1_878_876L, preview.Monthly);
            Assert.AreEqual(0.05, preview.Rate, 1e-12);

            Assert.IsTrue(finance.BuyHouse());

            Assert.AreEqual(10_000_000L, school.Money);
            Assert.AreEqual(HomeStage.Owned, finance.Housing.Stage);
            Assert.AreEqual(1_878_876L, finance.Housing.Loan.Monthly);
            Assert.AreEqual(Price, finance.Housing.BoughtPrice);
            Assert.AreEqual(15, school.RecoveryBonusPercent);
            Assert.IsFalse(finance.PreviewPurchase().CanBuy, "한 판에 한 채예요");
            Assert.IsFalse(finance.BuyHouse());
        }

        [Test]
        public void BuyNeedsTheDownPayment()
        {
            var finance = Begin(149_999_999, out var school);

            Assert.IsFalse(finance.PreviewPurchase().CanBuy);
            Assert.IsFalse(finance.BuyHouse());
            Assert.AreEqual(149_999_999L, school.Money);
            Assert.AreEqual(HomeStage.Parents, finance.Housing.Stage);
            Assert.IsNull(finance.Housing.Loan);
        }

        [Test]
        public void BuyFromJeonse()
        {
            var finance = Begin(50_000_000, out var school);
            finance.Housing.Restore(new HousingSaveData
            {
                has_housing = true, stage = (int)HomeStage.Jeonse, deposit = 200_000_000,
                has_loan = true, loan_balance = 100_000_000, loan_rate = 0.05, loan_interest_only = true,
                loan_monthly = 416_667, house_price = Price,
            }, new CreditSaveData());

            Assert.IsTrue(finance.BuyHouse());

            Assert.AreEqual(0L, school.Money, "보증금 2억 - 전세 대출 1억 + 가진 돈 5천만 = 계약금 1.5억");
            Assert.AreEqual(0L, finance.Housing.Deposit);
            Assert.IsFalse(finance.Housing.Loan.InterestOnly, "전세 대출은 갚고 주택 대출만 남아요");
            Assert.AreEqual(350_000_000L, finance.Housing.Loan.Balance);
        }

        [Test]
        public void PaydayRepays()
        {
            var finance = Begin(160_000_000, out var school);
            Assert.IsTrue(finance.BuyHouse());
            school.AddMoney(2_000_000 - school.Money);

            finance.PassDay(Slot, Payday, true);

            Assert.AreEqual(2_000_000L - 1_878_876L, school.Money);
            Assert.AreEqual(1, finance.Housing.Credit.Streak);
            Assert.AreEqual(359, finance.Housing.Loan.MonthsLeft);
        }

        [Test]
        public void PaydayShortMisses()
        {
            var finance = Begin(160_000_000, out var school);
            Assert.IsTrue(finance.BuyHouse());
            school.AddMoney(1_000_000 - school.Money);

            finance.PassDay(Slot, Payday, true);

            Assert.AreEqual(1_000_000L, school.Money, "못 낸 달은 돈이 그대로예요");
            Assert.AreEqual(4, finance.Housing.Credit.Grade);
            Assert.AreEqual(350_000_000L + 1_458_333L, finance.Housing.Loan.Balance, "이자만 더해져요");
            Assert.AreEqual(360, finance.Housing.Loan.MonthsLeft);
            Assert.AreEqual(HousingNote.CreditDown, finance.TakeHousingNote());
        }

        [Test]
        public void TwelvePaymentsRaise()
        {
            var finance = Begin(160_000_000, out var school);
            Assert.IsTrue(finance.BuyHouse());

            for (int i = 0; i < HousingRules.OnTimeMonths; i++)
            {
                school.AddMoney(2_000_000 - school.Money);
                finance.PassDay(Slot, Payday, true);
            }

            Assert.AreEqual(2, finance.Housing.Credit.Grade);
            Assert.AreEqual(HousingNote.CreditUp, finance.TakeHousingNote());
        }

        [Test]
        public void LastPaymentClearsTheLoan()
        {
            var finance = Owner(Begin(5_000_000, out var school), OwnedSave(Price, Price, 1_000_000, 1));

            finance.PassDay(Slot, Payday, true);

            Assert.IsNull(finance.Housing.Loan);
            Assert.AreEqual(5_000_000L - 1_004_167L, school.Money);
            Assert.AreEqual(HousingNote.LoanPaidOff, finance.TakeHousingNote());
            Assert.AreEqual(HomeStage.Owned, finance.Housing.Stage);
            finance.PassDay(Slot, Payday, true);
            Assert.AreEqual(5_000_000L - 1_004_167L, school.Money, "빚이 없으면 더 안 내요");
        }

        [Test]
        public void CreditNoteKeepsTheGradeOfTheMoment()
        {
            var finance = Begin(160_000_000, out var school);
            Assert.IsTrue(finance.BuyHouse());
            school.AddMoney(-school.Money);

            finance.PassDay(Slot, Payday, true);
            finance.PassDay(Slot, Payday, true);

            Assert.AreEqual(5, finance.Housing.Credit.Grade);
            Assert.AreEqual(4, finance.Housing.PeekGrade(), "첫 쪽지는 4등급으로 내려갈 때 값이에요");
            Assert.AreEqual(HousingNote.CreditDown, finance.TakeHousingNote());
            Assert.AreEqual(5, finance.Housing.PeekGrade());
            Assert.AreEqual(HousingNote.CreditDown, finance.TakeHousingNote());
        }

        [Test]
        public void SellHouse()
        {
            var finance = Owner(Begin(1_000_000, out var school), OwnedSave(600_000_000, Price, 340_000_000));

            HouseSale sale = finance.PreviewSale();
            Assert.AreEqual(20_000_000L, sale.Tax);
            Assert.AreEqual(340_000_000L, sale.LoanLeft);
            Assert.AreEqual(240_000_000L, sale.Receive);
            Assert.IsTrue(sale.CanSell);

            Assert.IsTrue(finance.SellHouse());

            Assert.AreEqual(241_000_000L, school.Money);
            Assert.AreEqual(HomeStage.OneRoom, finance.Housing.Stage);
            Assert.IsNull(finance.Housing.Loan);
            Assert.AreEqual(0, school.RecoveryBonusPercent);
            Assert.IsNull(finance.PreviewSale());
            Assert.IsFalse(finance.SellHouse());
        }

        [Test]
        public void SellAtALossPaysNoTax()
        {
            var finance = Owner(Begin(0, out var school), OwnedSave(450_000_000, Price, 300_000_000));

            Assert.AreEqual(0L, finance.PreviewSale().Tax);
            Assert.IsTrue(finance.SellHouse());
            Assert.AreEqual(150_000_000L, school.Money);
        }

        [Test]
        public void SellFailsWhenTheLoanIsBiggerThanThePrice()
        {
            var finance = Owner(Begin(0, out var school), OwnedSave(300_000_000, Price, 340_000_000));

            Assert.IsFalse(finance.PreviewSale().CanSell, "받는 돈이 음수인데 가진 돈이 모자라요");
            Assert.IsFalse(finance.SellHouse());
            Assert.AreEqual(0L, school.Money);
            Assert.AreEqual(HomeStage.Owned, finance.Housing.Stage);
        }

        // 받는 돈이 음수여도 가진 돈으로 메우면 팔 수 있어요 (CanSell은 SellHouse와 같은 규칙).
        [Test]
        public void CanSellCountsTheCashOnHand()
        {
            var finance = Owner(Begin(40_000_000, out var school), OwnedSave(300_000_000, Price, 340_000_000));

            Assert.IsTrue(finance.PreviewSale().CanSell);
            Assert.IsTrue(finance.SellHouse());
            Assert.AreEqual(0L, school.Money);
        }

        [Test]
        public void BuySellSameYearConserves()
        {
            var finance = Begin(160_000_000, out var school);

            Assert.IsTrue(finance.BuyHouse());
            Assert.IsTrue(finance.SellHouse());

            Assert.AreEqual(160_000_000L, school.Money);
            Assert.AreEqual(HomeStage.OneRoom, finance.Housing.Stage);
        }

        [Test]
        public void CannotMoveAwayFromOwnedHouse()
        {
            var finance = Begin(160_000_000, out var school);
            Assert.IsTrue(finance.BuyHouse());

            Assert.IsFalse(finance.MoveHome(HomeStage.OneRoom), "집은 팔아야 나가요");
            Assert.AreEqual(HomeStage.Owned, finance.Housing.Stage);
        }

        // 해 시작 뽑기 21개 + 그다음 해 계획 21개 + 집값 뽑기 하나예요 (22번째, H13).
        private static FakeRandom TwoYears(double house)
        {
            double[] next = FinanceSessionTests.YearValues(0.5).Concat(new[] { house }).ToArray();
            return FinanceSessionTests.Year(0.5, next);
        }

        [Test]
        public void SettleRollsHouse()
        {
            var random = TwoYears(8.0 / 13);
            var finance = Begin(1_000_000, random, out _);
            Assert.AreEqual(Price, finance.Housing.House.Price, "생성자는 집값을 안 움직여요");
            Assert.AreEqual(22, random.Remaining);

            finance.Settle("없는회사", 50);

            Assert.AreEqual(515_000_000L, finance.Housing.House.Price);
            Assert.AreEqual(0, random.Remaining, "다음 해 계획 21번 뒤에 집값 한 번이에요");
            Assert.IsFalse(finance.Market.CrashYear, "21번 차례는 그대로예요");
        }

        [Test]
        public void NetWorthWithHouse()
        {
            var finance = Owner(Begin(10_000_000, out _), OwnedSave(600_000_000, Price, 340_000_000));
            finance.PutDeposit(2_000_000);

            long expected = 8_000_000L + 2_000_000L + 600_000_000L - 340_000_000L - 1_000_000L;
            Assert.AreEqual(expected, finance.NetWorth(1_000_000));
        }

        [Test]
        public void JeonseLoanInterestOnly()
        {
            var finance = Begin(60_000_000, out var school);

            Assert.IsTrue(finance.MoveHome(HomeStage.Jeonse));

            Assert.AreEqual(0L, school.Money);
            Assert.AreEqual(200_000_000L, finance.Housing.Deposit);
            Assert.AreEqual(140_000_000L, finance.Housing.Loan.Balance);
            Assert.IsTrue(finance.Housing.Loan.InterestOnly);
            school.AddMoney(1_000_000);

            finance.PassDay(Slot, Payday, true);

            Assert.AreEqual(1_000_000L - 583_333L, school.Money);
            Assert.AreEqual(140_000_000L, finance.Housing.Loan.Balance, "이자만 내서 원금은 그대로예요");
        }

        [Test]
        public void JeonseBorrowsOnlyUpToSeventyPercent()
        {
            var finance = Begin(59_999_999, out var school);

            Assert.IsFalse(finance.MoveHome(HomeStage.Jeonse));
            Assert.AreEqual(59_999_999L, school.Money);
            Assert.IsNull(finance.Housing.Loan);
        }

        [Test]
        public void LeavingJeonseRepaysTheLoan()
        {
            var finance = Begin(60_000_000, out var school);
            long before = finance.NetWorth(0);
            Assert.IsTrue(finance.MoveHome(HomeStage.Jeonse));
            Assert.AreEqual(before, finance.NetWorth(0), "보증금은 자산, 전세 대출은 빚이에요");

            Assert.IsTrue(finance.MoveHome(HomeStage.OneRoom));

            Assert.AreEqual(60_000_000L, school.Money);
            Assert.IsNull(finance.Housing.Loan);
            Assert.AreEqual(0L, finance.Housing.Deposit);
        }

        // ---- 신생아 특례 (인생 초안 4-2, 결정 480, 구현계획_가족 Task 7) ----

        // 결혼하고 아이 한 명이 태어난 판이에요 (첫만남이용권 200만이 돈에 더해져요).
        private static void HaveBaby(FinanceSession finance)
        {
            finance.Family.TakeOver(true, 0);
            finance.Family.Marry(Career.Office, new FakeRandom(0.9));
            Assert.IsTrue(finance.Family.RollBirth(30, new FakeRandom(0.0, 0.4)));
            finance.AcceptBirth("하늘");
        }

        // 막내가 2세가 되기 전에는 주택 대출 금리가 1.0%p 낮아요: 3등급 5.0 → 4.0%.
        [Test]
        public void NewbornRateCut()
        {
            var finance = Begin(158_000_000, out var school);
            HaveBaby(finance);

            Assert.AreEqual(0.04, finance.PreviewPurchase().Rate, 1e-12, "0세");
            WorkSessionTests.Year(school, Place.Home);
            HousePurchase preview = finance.PreviewPurchase();
            Assert.AreEqual(0.04, preview.Rate, 1e-12, "1세");
            long monthly = HomeLoan.MonthlyPayment(350_000_000L, preview.Rate, HousingRules.LoanMonths);
            Assert.AreEqual(monthly, preview.Monthly);
            WorkSessionTests.Year(school, Place.Home);
            Assert.AreEqual(0.05, finance.PreviewPurchase().Rate, 1e-12, "2세");
        }

        [Test]
        public void NewbornBuysAtCutRate()
        {
            var finance = Begin(158_000_000, out _);
            HaveBaby(finance);
            HousePurchase preview = finance.PreviewPurchase();

            Assert.IsTrue(finance.BuyHouse());

            Assert.AreEqual(preview.Rate, finance.Housing.Loan.Rate, 1e-12);
            Assert.AreEqual(preview.Monthly, finance.Housing.Loan.Monthly);
        }

        // 전세 대출은 신생아 특례가 없어요.
        [Test]
        public void NewbornKeepsJeonseRate()
        {
            var finance = Begin(60_000_000, out _);
            HaveBaby(finance);

            Assert.IsTrue(finance.MoveHome(HomeStage.Jeonse));
            Assert.IsNotNull(finance.Housing.Loan);

            Assert.AreEqual(0.05, finance.Housing.Loan.Rate, 1e-12);
        }

        // 내 집 대출(월 1,878,876원)이 있고 가진 돈이 100만 원인 월급날 직전이에요.
        private FinanceSession ShortOwner(out SchoolLifeSession school)
        {
            var finance = Begin(160_000_000, out school);
            Assert.IsTrue(finance.BuyHouse());
            school.AddMoney(1_000_000 - school.Money);
            return finance;
        }

        // 직장 월급날 상환이 가진 돈보다 크면 상환 전에 부족분만큼 대출 제안이 서요. 묻기만 해서 신용·빚은 그대로예요
        // (결정 536, L13: "못 낸 달 −1"이 안 생겨요).
        [Test]
        public void PaydayShortRepayOffersLoan()
        {
            var finance = ShortOwner(out _);

            Assert.AreEqual(878_876L, finance.PaydayShort);
            LoanOffer offer = finance.PaydayOffer();

            Assert.AreEqual(878_876L, offer.Amount);
            Assert.AreEqual(LivingLoan.Months, offer.Months);
            Assert.AreEqual(HousingRules.RateFor(3), offer.Rate, 1e-12);
            Assert.AreEqual(HomeLoan.MonthlyPayment(878_876, offer.Rate, LivingLoan.Months), offer.Monthly);
            Assert.AreEqual(3, finance.Housing.Credit.Grade);
            Assert.AreEqual(350_000_000L, finance.Housing.Loan.Balance);
            Assert.IsFalse(finance.LivingLoan.IsOpen);
        }

        // [대출 받기]: 모자란 만큼만 받아 그 월급날 상환을 내요. 새 돈의 첫 납입은 다음 월급날이고 카드 글자와 장부가 같아요.
        [Test]
        public void AcceptPaysRepayment()
        {
            var finance = ShortOwner(out var school);
            LoanOffer offer = finance.PaydayOffer();

            finance.PassPaydayWithLoan(Slot, Payday);

            Assert.AreEqual(0L, school.Money);
            Assert.AreEqual(1_878_876L, finance.PaydayRepaid);
            Assert.AreEqual(1, finance.Housing.Credit.Streak);
            Assert.AreEqual(3, finance.Housing.Credit.Grade);
            Assert.AreEqual(359, finance.Housing.Loan.MonthsLeft);
            Assert.AreEqual(HousingNote.None, finance.TakeHousingNote());
            Assert.AreEqual(offer.Amount, finance.LivingLoan.Balance);
            Assert.AreEqual(offer.Months, finance.LivingLoan.DueMonths);
            Assert.AreEqual(offer.Monthly, finance.LivingLoan.Monthly);
        }

        // 낼 수 있으면 제안이 없어요 (돈 세션의 월급날은 그대로, 기존 PaydayRepays).
        [Test]
        public void NoOfferWhenAffordable()
        {
            var finance = ShortOwner(out var school);
            school.AddMoney(878_876);
            Assert.AreEqual(0L, finance.PaydayShort);

            Assert.AreEqual(0L, Begin(0, out _).PaydayShort, "대출이 없으면 낼 돈이 없어요");
        }

        // 생활비 대출 납입도 부족분에 넣어요: 받으면 이번 달 납입을 내고 장부에 합쳐요. 남은 달은 하나 줄고 마감은 그대로예요 (L8).
        [Test]
        public void PaydayShortCoversLivingLoanDue()
        {
            var finance = Begin(0, out var school);
            finance.BorrowLiving(6_000_000);
            school.AddMoney(finance.LivingLoan.Due - 100 - school.Money);
            Assert.AreEqual(100L, finance.PaydayShort);
            LoanOffer offer = finance.PaydayOffer();

            finance.PassPaydayWithLoan(Slot, Payday);

            Assert.AreEqual(0L, school.Money);
            Assert.AreEqual(59, finance.LivingLoan.DueMonths);
            Assert.AreEqual(59, offer.Months);
            Assert.AreEqual(offer.Monthly, finance.LivingLoan.Monthly);
        }

        // 생활비 대출 마감 달과 끝난 판에는 제안이 없어요: 마지막 납입(남은 빚 전부)을 빌려 갚으면 새 60달로 마감을 피해서예요 (L8·L9).
        [Test]
        public void NoOfferAtDeadlineOrAfterDebtEnd()
        {
            var finance = Begin(0, out var school);
            finance.BorrowLiving(6_000_000);
            school.AddMoney(-school.Money);
            for (var i = 0; i < LivingLoan.Months - 1; i++)
            {
                school.AddMoney(finance.LivingLoan.Due);
                finance.PassDay(Slot, Payday, true);
            }

            Assert.AreEqual(1, finance.LivingLoan.DueMonths);
            Assert.AreEqual(0L, finance.PaydayShort, "마감 달");

            var ended = ShortOwner(out var endedSchool);
            endedSchool.EndByDebt();
            Assert.AreEqual(0L, ended.PaydayShort, "끝난 판");
        }

        // 낼 게 하나도 없으면 돈이 마이너스여도 제안이 없어요 (대출이 없고 생활비 대출 납입도 0인 월급날).
        [Test]
        public void NoOfferWhenNothingDueEvenIfMoneyNegative()
        {
            var finance = Begin(0, out var school);
            school.AddMoney(-5_000_000 - school.Money);

            Assert.AreEqual(0L, finance.LivingLoan.Due);
            Assert.AreEqual(0L, finance.PaydayShort, "받을 까닭이 없어요");
        }

        // 생활비 대출 마감 달(남은 1달)이고 내 집 대출이 있는 월급날 직전이에요. 돈은 0이에요.
        private FinanceSession OwnerAtDeadlineMonth(out SchoolLifeSession school)
        {
            var finance = Begin(0, out school);
            finance.BorrowLiving(6_000_000);
            school.AddMoney(-school.Money);
            for (var i = 0; i < LivingLoan.Months - 1; i++)
            {
                school.AddMoney(finance.LivingLoan.Due);
                finance.PassDay(Slot, Payday, true);
            }

            school.AddMoney(160_000_000);
            Assert.IsTrue(finance.BuyHouse());
            school.AddMoney(-school.Money);
            Assert.AreEqual(1, finance.LivingLoan.DueMonths);
            return finance;
        }

        // 마감 달의 틈 (결정 541·545): 마지막 납입은 낼 수 있지만 주택 상환까지는 못 내는 돈이면 카드가 없고, 주택 상환을
        // 못 낸 달이 되어 신용 −1이에요. 생활비 대출은 그 달에 다 갚아 마감을 넘기지 않아요.
        [Test]
        public void DeadlineMonthGapHasNoOfferAndLowersCredit()
        {
            var finance = OwnerAtDeadlineMonth(out var school);
            long last = finance.LivingLoan.Due;
            school.AddMoney(last + 100_000);
            Assert.Less(school.Money, finance.Housing.Loan.Due + last, "주택 상환까지는 못 내요");

            Assert.AreEqual(0L, finance.PaydayShort, "마감 달이라 카드가 없어요");
            finance.PassDay(Slot, Payday, true);

            Assert.AreEqual(4, finance.Housing.Credit.Grade, "못 낸 달 −1");
            Assert.AreEqual(HousingNote.CreditDown, finance.TakeHousingNote());
            Assert.IsFalse(finance.LivingLoan.IsOpen, "마지막 납입은 냈어요");
            Assert.IsFalse(school.EndedByDebt);
            Assert.AreEqual(100_000L, school.Money);
        }

        // 주택 상환을 낼 수 있어도 마감 달에는 생활비 대출이 먼저예요 (결정 545): 남은 돈이 1원 모자라 주택 상환을 못 내요.
        [Test]
        public void DeadlineMonthGapPaysLivingLoanFirst()
        {
            var finance = OwnerAtDeadlineMonth(out var school);
            long last = finance.LivingLoan.Due;
            long home = finance.Housing.Loan.Due;
            school.AddMoney(home + last - 1);

            Assert.AreEqual(0L, finance.PaydayShort, "마감 달이라 카드가 없어요");
            finance.PassDay(Slot, Payday, true);

            Assert.IsFalse(finance.LivingLoan.IsOpen, "마지막 납입을 먼저 냈어요");
            Assert.AreEqual(0L, finance.PaydayRepaid, "주택 상환은 못 냈어요");
            Assert.AreEqual(4, finance.Housing.Credit.Grade, "못 낸 달 −1");
            Assert.AreEqual(HousingNote.CreditDown, finance.TakeHousingNote());
            Assert.IsFalse(school.EndedByDebt);
            Assert.AreEqual(home - 1, school.Money);
        }

        // 먼저 내도 마지막 납입에 모자라면 그대로 빚으로 끝나요 (결정 534·545).
        [Test]
        public void DeadlineMonthShortOfLivingStillEnds()
        {
            var finance = OwnerAtDeadlineMonth(out var school);
            school.AddMoney(finance.LivingLoan.Due - 1);

            finance.PassDay(Slot, Payday, true);

            Assert.IsTrue(finance.LivingLoan.Defaulted, "마지막 납입에 1원이 모자라요");
            Assert.IsTrue(school.EndedByDebt);
        }

        // 취준 해 월급날 (결정 548): 생활비 대출 납입만 내요. 주택 상환·신문값은 멈춰요. 모자라면 카드 없이 이자만 붙고 남은 달 −1이에요.
        [Test]
        public void JobSeekingPaydayPaysOnlyLivingLoan()
        {
            var finance = ShortOwner(out var school);
            finance.BorrowLiving(6_000_000);
            finance.SetNewspaper(true);
            school.AddMoney(10_000_000 - school.Money);
            long due = finance.LivingLoan.Due;
            long home = finance.Housing.LoanBalance;

            finance.PassLivingLoanPayday();

            Assert.AreEqual(10_000_000 - due, school.Money, "생활비 대출 납입만 나가요");
            Assert.AreEqual(59, finance.LivingLoan.DueMonths);
            Assert.AreEqual(home, finance.Housing.LoanBalance, "주택 상환은 멈춰요");
            Assert.AreEqual(0L, finance.PaydayRepaid);

            AssertShortPaydayOnlyAddsInterest(finance, school);
        }

        // 돈을 다 쓰고 맞은 두 번째 월급날: 카드 없이 이자만 붙고 남은 달이 줄어요.
        private static void AssertShortPaydayOnlyAddsInterest(FinanceSession finance, SchoolLifeSession school)
        {
            school.AddMoney(-school.Money);
            long balance = finance.LivingLoan.Balance;
            finance.PassLivingLoanPayday();

            Assert.AreEqual(58, finance.LivingLoan.DueMonths, "못 낸 달도 남은 달이 줄어요");
            Assert.Greater(finance.LivingLoan.Balance, balance, "이자만 붙어요");
            Assert.AreEqual(0L, school.Money);
            Assert.IsFalse(school.EndedByDebt);
        }

        // 취준 해에도 마감 달에 다 못 내면 빚으로 끝나요 (결정 534·548).
        [Test]
        public void JobSeekingDeadlineEndsByDebt()
        {
            var finance = Begin(0, out var school);
            finance.BorrowLiving(6_000_000);
            for (var i = 0; i < LivingLoan.Months - 1; i++)
            {
                school.AddMoney(finance.LivingLoan.Due - school.Money);
                finance.PassLivingLoanPayday();
            }

            Assert.AreEqual(1, finance.LivingLoan.DueMonths);
            school.AddMoney(finance.LivingLoan.Due - 1 - school.Money);
            finance.PassLivingLoanPayday();

            Assert.IsTrue(finance.LivingLoan.Defaulted, "마지막 납입에 1원이 모자라요");
            Assert.IsTrue(school.EndedByDebt);
        }

        // 직장 칸 중간에 빚으로 끝나도 칸 끝(FinishSlot)이 조기 종료를 지우지 않아요 (Task 5 보고 걱정 3a).
        [Test]
        public void DebtEndSurvivesSlotEnd()
        {
            var school = new SchoolLifeSession(TestData.Choices(), TestData.Schools(), _rules, new FakeRandom());
            school.Start(2, "male", TestData.GeneralHigh);
            SlotStart slot = school.BeginSlot();

            school.EndByDebt();
            school.Choose(slot.Affordable[0]);

            Assert.IsTrue(school.IsEarlyEnded);
            Assert.IsTrue(school.EndedByDebt);
        }

        // ---- 인테리어: 침대·소파·조명 (결정 225·231) ----

        // 하나씩 한 번만 사고, 하나마다 [집 쉬기]가 5% 늘어요. 이사해도 그대로예요.
        [Test]
        public void FurnitureRaisesRestOnce()
        {
            var finance = Begin(2_000_000, out var school);

            Assert.IsTrue(finance.BuyFurniture(Furniture.Bed));
            Assert.IsFalse(finance.BuyFurniture(Furniture.Bed), "같은 것은 한 번만 사요");
            Assert.AreEqual((1_000_000L, 5), (school.Money, school.RecoveryBonusPercent));
            Assert.IsTrue(finance.BuyFurniture(Furniture.Sofa));
            Assert.IsTrue(finance.BuyFurniture(Furniture.Lamp));

            Assert.AreEqual((300_000L, 15), (school.Money, school.RecoveryBonusPercent));
            Assert.IsTrue(finance.MoveHome(HomeStage.OneRoom));
            Assert.AreEqual(15, school.RecoveryBonusPercent);
        }

        [Test]
        public void FurnitureNeedsMoney()
        {
            var finance = Begin(199_999, out var school);

            Assert.IsFalse(finance.BuyFurniture(Furniture.Lamp));

            Assert.AreEqual((199_999L, 0), (school.Money, school.RecoveryBonusPercent));
            Assert.IsFalse(finance.Housing.Has(Furniture.Lamp));
        }

        // 저장했다 되살려도 산 가구가 남고, 예전 세이브는 하나도 없어요.
        [Test]
        public void FurnitureIsSaved()
        {
            var finance = Begin(2_000_000, out _);
            finance.BuyFurniture(Furniture.Sofa);

            FinanceSession loaded = Owner(Begin(0, out var school), finance.Housing.ToSave());
            loaded.ApplyRestBonus();

            Assert.AreEqual((false, true, false), (loaded.Housing.Has(Furniture.Bed),
                loaded.Housing.Has(Furniture.Sofa), loaded.Housing.Has(Furniture.Lamp)));
            Assert.AreEqual(5, school.RecoveryBonusPercent);
            Assert.IsEmpty(new HousingSaveData().interior);
        }

        [TestCase(3)]
        [TestCase(-1)]
        [TestCase(0, 0)]
        public void BadFurnitureSaveThrows(params int[] kinds)
        {
            var save = new HousingSaveData { has_housing = true };
            save.interior.AddRange(kinds);

            Assert.Throws<ArgumentException>(() => new HousingLedger().Restore(save, new CreditSaveData()));
        }
    }
}
