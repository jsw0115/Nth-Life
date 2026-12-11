using System;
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
            school = WorkSessionTests.BeginWork(_rules, 50).school;
            school.AddMoney(money - school.Money);
            return new FinanceSession(school, FinanceSessionTests.Year());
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
    }
}
