using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using NthLife.DataModels;
using NthLife.Gauges;
using NthLife.Life;
using NthLife.Save;
using NUnit.Framework;

namespace NthLife.Tests
{
    /// <summary>노후 생활비 단계·돈이 떨어지는 나이·자녀 도움이에요 (게시판 77). 값은 모두 초안이에요.</summary>
    public sealed class RetirementSpendingTests
    {
        private const int Pay = 3_000_000;
        private const long Rich = 3_000_000_000L;

        private static readonly RetireActivity[] Hobbies =
            { RetireActivity.Hobby, RetireActivity.Hobby, RetireActivity.Hobby };

        private static readonly RetireActivity[] Paid =
            { RetireActivity.HealthCare, RetireActivity.HealthCare, RetireActivity.Hobby };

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

        private static RetirementSession Retire(SchoolLifeSession school, FinanceSession finance, int lastPay = Pay) =>
            new RetirementSession(
                school, finance, lastPay, school.FindChoice(WorkSession.RestId), new ConstantRandom(0.5));

        // 안 고르면 예전과 같은 월급의 70%이고, 고르면 그 생활비의 80%·60%예요.
        [TestCase(0, 2_100_000L)]
        [TestCase(1, 1_680_000L)]
        [TestCase(2, 1_260_000L)]
        public void LevelScalesTheRealDeduction(int level, long living)
        {
            var (school, finance) = At(65, Rich);
            Assert.That(finance.SpendingLevel, Is.Zero, "기본은 지금처럼 100%예요");
            finance.SetSpending(level);

            BundleReport report = Retire(school, finance).Pass(Hobbies);

            Assert.That(report.Living, Is.EqualTo(60 * living));
            Assert.That(report.MoneyChange, Is.EqualTo(60 * (900_000 - living)));
        }

        // 아끼면 해마다 멘탈이 1·2 줄어요: 5년이면 5·10이에요.
        [TestCase(0, 0)]
        [TestCase(1, 5)]
        [TestCase(2, 10)]
        public void SavingCostsALittleMental(int level, int cost)
        {
            var (school, finance) = At(65, Rich);
            finance.SetSpending(level);
            var care = new[] { RetireActivity.HealthCare, RetireActivity.HealthCare, RetireActivity.HealthCare };

            Assert.That(Retire(school, finance).Pass(care).MentalChange, Is.EqualTo(-cost));
        }

        [TestCase(-1)]
        [TestCase(3)]
        public void UnknownLevelThrows(int level)
        {
            var (_, finance) = At(65, Rich);
            Assert.Throws<ArgumentOutOfRangeException>(() => finance.SetSpending(level));
            Assert.That(finance.SpendingLevel, Is.Zero);
        }

        // 카드에 적는 나이는 실제로 보냈을 때 대출 카드가 뜨는(또는 마감에 끝나는) 나이와 같아요. 생활비 단계, 사는 곳(월세는
        // 생활비 안이에요), 전세·주택 대출, 생활비 대출, 신문, 돈이 드는 칸을 섞어 봐요.
        [Test]
        public void ForecastMatchesRealPlay(
            [Values(0, 1, 2)] int level,
            [Values(HomeStage.Parents, HomeStage.OneRoom, HomeStage.Jeonse, HomeStage.Owned)] HomeStage home,
            [Values(false, true)] bool loan, [Values(false, true)] bool paid)
        {
            var (school, finance) = At(63, Rich);
            Settle(school, finance, home, loan);
            finance.SetNewspaper(paid);
            finance.SetSpending(level);
            RetireActivity[] picks = paid ? Paid : Hobbies;
            int? forecast = Retire(school, finance).RunOutAge(picks);

            Assert.That(forecast, Is.InRange(64, 99), "중간에 떨어지는 판이에요");
            Assert.That(PlayUntilShort(school, finance, picks), Is.EqualTo(forecast));
        }

        private static void Settle(SchoolLifeSession school, FinanceSession finance, HomeStage home, bool loan)
        {
            if (home == HomeStage.Owned)
            {
                finance.Housing.BuyHome(100_000_000, 30_000_000);
            }
            else if (home != HomeStage.Parents)
            {
                school.AddMoney(home == HomeStage.Jeonse ? 60_000_000 - school.Money : 0);
                Assert.That(finance.MoveHome(home), Is.True);
            }

            if (loan)
            {
                finance.BorrowLiving(10_000_000);
            }

            school.AddMoney(150_000_000 - school.Money);
        }

        // 돈이 모자라 멈추거나 빚 마감에 끝날 때까지 보낸 나이예요. 100세까지 가면 null이에요.
        private static int? PlayUntilShort(
            SchoolLifeSession school, FinanceSession finance, IReadOnlyList<RetireActivity> picks)
        {
            RetirementSession session = Retire(school, finance);
            while (!session.Over)
            {
                WorkSessionTests.Refill(school);
                BundleReport report = session.Pass(picks);
                if (report.LoanOffer != null || report.DebtEnd)
                {
                    return school.Age;
                }
            }

            return null;
        }

        [Test]
        public void EnoughMoneyNeverRunsOut()
        {
            var (school, finance) = At(65, Rich);
            Assert.That(Retire(school, finance).RunOutAge(Paid), Is.Null);
            Assert.That(PlayUntilShort(school, finance, Paid), Is.Null);
        }

        // 어림은 아무것도 바꾸지 않아요 (대출·전세 장부도 복사해요).
        [Test]
        public void ForecastChangesNothing()
        {
            var (school, finance) = At(65, Rich);
            Settle(school, finance, HomeStage.Jeonse, true);
            var before = (school.Money, finance.LivingLoan.Balance, finance.LivingLoan.DueMonths,
                finance.Housing.LoanBalance, school.SlotsDone);

            Retire(school, finance).RunOutAge(Paid, 2);

            Assert.That((school.Money, finance.LivingLoan.Balance, finance.LivingLoan.DueMonths,
                finance.Housing.LoanBalance, school.SlotsDone), Is.EqualTo(before));
        }

        // tools/prototype_sim/living_loan_calc.py를 params_life_draft_v7.json으로 돌린 표와 같아요 (0은 안 떨어짐).
        // help는 자녀 도움을 받은 줄이에요: 이자가 없어서 처음부터 그만큼 더 있던 것과 같아요.
        [TestCase(65, 1_360_000_000L, 8_855_748, false, new[] { 96, 0, 0 }, TestName = "대표 13.6억 (게시판 77)")]
        [TestCase(65, 1_360_000_000L, 8_855_748, true, new[] { 97, 0, 0 }, TestName = "대표 13.6억, 도움")]
        [TestCase(60, 0L, 7_084_598, false, new[] { 60, 60, 60 }, TestName = "0원")]
        [TestCase(60, 0L, 7_084_598, true, new[] { 60, 60, 60 }, TestName = "0원, 도움")]
        [TestCase(60, 100_000_000L, 7_084_598, false, new[] { 61, 62, 62 }, TestName = "1억")]
        [TestCase(60, 100_000_000L, 7_084_598, true, new[] { 62, 62, 63 }, TestName = "1억, 도움")]
        [TestCase(60, 300_000_000L, 7_084_598, false, new[] { 65, 67, 76 }, TestName = "3억")]
        [TestCase(60, 300_000_000L, 7_084_598, true, new[] { 65, 69, 79 }, TestName = "3억, 도움")]
        [TestCase(60, 500_000_000L, 7_084_598, false, new[] { 70, 76, 96 }, TestName = "5억")]
        [TestCase(60, 500_000_000L, 7_084_598, true, new[] { 71, 78, 99 }, TestName = "5억, 도움")]
        [TestCase(60, 1_000_000_000L, 7_084_598, false, new[] { 85, 99, 0 }, TestName = "10억")]
        [TestCase(60, 1_000_000_000L, 7_084_598, true, new[] { 86, 0, 0 }, TestName = "10억, 도움")]
        [TestCase(60, 1_400_000_000L, 7_084_598, false, new[] { 97, 0, 0 }, TestName = "14억")]
        [TestCase(60, 1_400_000_000L, 7_084_598, true, new[] { 98, 0, 0 }, TestName = "14억, 도움")]
        [TestCase(60, 1_500_000_000L, 7_084_598, false, new[] { 0, 0, 0 }, TestName = "15억")]
        [TestCase(60, 1_644_133_772L, 7_084_598, false, new[] { 0, 0, 0 }, TestName = "C급 대졸 대표 경로")]
        [TestCase(60, 1_596_526_661L, 5_367_120, false, new[] { 0, 0, 0 }, TestName = "E급 고졸 대표 경로")]
        public void AgesMatchPythonTable(int age, long cash, int lastPay, bool help, int[] expected)
        {
            var (school, finance) = At(age, cash + (help ? RetirementRules.ChildHelp : 0));
            RetirementSession session = Retire(school, finance, lastPay);
            for (var level = 0; level < expected.Length; level++)
            {
                int? runOut = session.RunOutAge(Hobbies, level);
                Assert.That(runOut ?? 0, Is.EqualTo(expected[level]), $"{RetirementRules.SpendingPercents[level]}%");
            }
        }

        // 어른 자녀만, 한 번만 도와줘요.
        [Test]
        public void OnlyAnAdultChildHelpsOnce()
        {
            var (school, finance) = At(60, 0);
            for (var i = 0; i < 21 * GameCalendar.SlotsPerYear; i++)
            {
                school.PassRetiredSlot(); // 휴직 해는 칸이 안 늘어서, 자녀가 자랄 칸을 보내요
            }

            RetirementSession session = Retire(school, finance);
            Assert.That(session.Helper, Is.Null, "자녀가 없어요");
            int adult = school.SlotsDone - RetirementRules.HelperAge * GameCalendar.SlotsPerYear;
            var young = new FinanceSession(school, new ConstantRandom(0.5));
            AddChildren(young, adult + 1);
            Assert.That(Retire(school, young).Helper, Is.Null, "아직 19세예요");
            AddChildren(finance, adult, adult + 1);
            Assert.That(session.Helper?.Name, Is.EqualTo("하늘"));

            finance.TakeChildHelp();

            Assert.That((school.Money, session.Helper), Is.EqualTo(((long)RetirementRules.ChildHelp, (Child)null)));
            Assert.Throws<InvalidOperationException>(finance.TakeChildHelp);
        }

        private static void AddChildren(FinanceSession finance, params int[] bornSlots)
        {
            var data = new FamilySaveData
            {
                has_family = true, relation = (int)Relation.Married, spouse = (int)SpouseJob.Office,
            };
            string[] names = { "하늘", "바다", "가람" };
            for (var i = 0; i < bornSlots.Length; i++)
            {
                data.children.Add(new ChildSaveData { name = names[i], born_slot = bornSlots[i] });
            }

            finance.RestoreFamily(data);
        }

        // 갚을 수 있는 빚(생활비 대출, 주택·전세 대출)이 남았는지예요.
        [Test]
        public void DebtIsLivingOrHomeLoan()
        {
            var (_, finance) = At(65, Rich);
            Assert.That(finance.HasDebt, Is.False);
            finance.BorrowLiving(1_000_000);
            Assert.That(finance.HasDebt, Is.True);
            finance.PayOffLivingLoan(long.MaxValue);
            Assert.That(finance.HasDebt, Is.False);
            finance.Housing.BuyHome(100_000_000, 30_000_000);
            Assert.That(finance.HasDebt, Is.True);
        }

        [Test]
        public void SpendingSurvivesSave()
        {
            var (school, finance) = At(65, Rich);
            finance.SetSpending(2);
            finance.TakeChildHelp();

            FinanceSession again = FinanceSession.Resume(school, new ConstantRandom(0.5), ThroughJson(finance, false));

            Assert.That((again.SpendingLevel, again.ChildHelped), Is.EqualTo((2, true)));
        }

        // 두 칸이 없는 예전 세이브는 100%이고 아직 도움을 안 받았어요.
        [Test]
        public void OldSaveKeepsFullSpending()
        {
            var (school, finance) = At(65, Rich);
            finance.SetSpending(2);
            finance.TakeChildHelp();

            FinanceSession again = FinanceSession.Resume(school, new ConstantRandom(0.5), ThroughJson(finance, true));

            Assert.That((again.SpendingLevel, again.ChildHelped), Is.EqualTo((0, false)));
        }

        private static FinanceSaveData ThroughJson(FinanceSession finance, bool old)
        {
            var data = new SaveData();
            data.life.finance = finance.ToSave();
            ISaveSerializer serializer = new TestSaveSerializer();
            string json = serializer.ToJson(data);
            if (old)
            {
                string cut = Regex.Replace(json, "\"(spending_level|child_helped)\":[^,}]*,?", string.Empty);
                Assert.That(cut, Is.Not.EqualTo(json), "칸이 있던 자리예요");
                json = cut;
            }

            return serializer.FromJson(json).life.finance;
        }

        [TestCase(-1)]
        [TestCase(3)]
        public void CorruptLevelRejected(int level)
        {
            var (school, finance) = At(65, Rich);
            FinanceSaveData data = finance.ToSave();
            data.spending_level = level;
            Assert.Throws<ArgumentException>(() => FinanceSession.Resume(school, new ConstantRandom(0.5), data));
        }
    }
}
