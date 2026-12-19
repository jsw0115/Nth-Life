using System;
using System.Linq;
using NUnit.Framework;
using NthLife.Core;
using NthLife.DataModels;
using NthLife.Gauges;
using NthLife.Life;

namespace NthLife.Tests
{
    /// <summary>
    /// 노후 5년 묶음과 연금 (구현계획_엔딩대물림 Task 3 G7~G11, 결정 160·440). 시작 게이지는 생존 100이고, 본가에 살아도
    /// 노후에는 월말 소모가 없어요 (결정 502).
    /// </summary>
    public sealed class RetirementTests
    {
        private const int Pay = 3_000_000;
        private const int Pension = 900_000;
        private const int Living = 2_100_000; // 월급의 70% (결정 529)
        private const long Rich = 1_000_000_000L; // 생활비 60달치보다 많아서 칸 앞에서 멈추지 않아요 (결정 535)

        private static readonly RetireActivity[] Hobbies =
            { RetireActivity.Hobby, RetireActivity.Hobby, RetireActivity.Hobby };

        private static readonly RetireActivity[] Care =
            { RetireActivity.HealthCare, RetireActivity.HealthCare, RetireActivity.HealthCare };

        private static readonly RetireActivity[] Rests =
            { RetireActivity.HomeRest, RetireActivity.HomeRest, RetireActivity.HomeRest };

        private PrototypeRulesData _rules;

        [SetUp]
        public void SetUp() => _rules = TestData.Rules();

        // 휴직 해(나이만 늘어요)를 더해 그 나이로 맞춰요. 0.5만 내는 난수라 폭락도 흔들림도 없어요.
        private (SchoolLifeSession school, FinanceSession finance) At(
            int age, long money = 10_000_000, SchoolLifeSession school = null)
        {
            school = school ?? WorkSessionTests.FinishedJobPrep(_rules);
            while (school.Age < age)
            {
                school.AddLeaveYear();
            }

            WorkSessionTests.Refill(school);
            school.AddMoney(money - school.Money);
            return (school, new FinanceSession(school, new ConstantRandom(0.5)));
        }

        private static RetirementSession Retire(
            SchoolLifeSession school, FinanceSession finance, int lastPay = 0, IRandom random = null)
        {
            ChoiceData rest = school.FindChoice(WorkSession.RestId);
            return new RetirementSession(school, finance, lastPay, rest, random ?? new ConstantRandom(0.5));
        }

        // 결혼하고 slot 0에 낳은 자녀 하나를 넣어요.
        private static void AddChild(FinanceSession finance, int bornSlot, bool married)
        {
            var data = new FamilySaveData
            {
                has_family = true, relation = (int)Relation.Married, spouse = (int)SpouseJob.Office,
            };
            data.children.Add(new ChildSaveData
            {
                name = "하늘", born_slot = bornSlot, married = married, marry_rolled = married,
            });
            finance.RestoreFamily(data);
        }

        [Test]
        public void BundleIsFiveYears()
        {
            var (school, finance) = At(60);
            int slots = school.SlotsDone;
            RetirementSession session = Retire(school, finance);

            BundleReport report = session.Pass(Hobbies);

            Assert.That((report.FromAge, report.ToAge, school.Age), Is.EqualTo((60, 65, 65)));
            Assert.That(school.SlotsDone, Is.EqualTo(slots + 20));
            Assert.That(session.Over || report.SecondZero || report.Hospital, Is.False);
        }

        [Test]
        public void LastBundleStopsAt100()
        {
            var (school, finance) = At(98);
            int slots = school.SlotsDone;
            RetirementSession session = Retire(school, finance);
            Assert.That(session.Over, Is.False);

            BundleReport report = session.Pass(Hobbies);

            Assert.That(report.ToAge, Is.EqualTo(100));
            Assert.That(school.SlotsDone, Is.EqualTo(slots + 8));
            Assert.That(session.Over, Is.True);
            Assert.Throws<InvalidOperationException>(() => session.Pass(Hobbies));
        }

        // 끝 나이가 지금 나이 + 1이면 딱 한 해(칸 넷)만 보내요.
        [Test]
        public void PassOneYearEndsAtAgePlusOne()
        {
            var (school, finance) = At(60);
            int slots = school.SlotsDone;

            BundleReport report = Retire(school, finance).Pass(Hobbies, school.Age + 1);

            Assert.That((report.FromAge, report.ToAge, school.Age), Is.EqualTo((60, 61, 61)));
            Assert.That(school.SlotsDone, Is.EqualTo(slots + 4));
        }

        // 끝 나이가 지금 나이 이하이거나 100을 넘으면 막고, 돈·나이는 그대로예요 (F6).
        [TestCase(0)]
        [TestCase(-1)]
        [TestCase(101)]
        public void PassRejectsEndAgeOutOfRange(int offset)
        {
            var (school, finance) = At(60);
            RetirementSession session = Retire(school, finance);
            int endAge = offset == 0 ? school.Age : offset < 0 ? school.Age - 1 : offset;
            (long money, int age) = (school.Money, school.Age);

            Assert.Throws<ArgumentOutOfRangeException>(() => session.Pass(Hobbies, endAge));
            Assert.Throws<ArgumentOutOfRangeException>(() => session.Resume(Hobbies, endAge));

            Assert.That((school.Money, school.Age), Is.EqualTo((money, age)));
        }

        // 끝 나이가 100이면 막지 않고 거기까지 보내요.
        [Test]
        public void PassAllowsEndAgeHundred()
        {
            var (school, finance) = At(95, Rich);

            BundleReport report = Retire(school, finance).Pass(Hobbies, RetirementRules.EndAge);

            Assert.That(report.ToAge, Is.EqualTo(RetirementRules.EndAge));
        }

        [TestCase(60, 0)]
        [TestCase(63, 36)]
        [TestCase(65, 60)]
        public void PensionStartsAt65(int age, int months)
        {
            var (school, finance) = At(age, Rich);
            RetirementSession session = Retire(school, finance, Pay);
            Assert.That(session.GapNotice, Is.EqualTo(age < 65));
            Assert.That(session.Pension, Is.EqualTo(age < 65 ? 0 : Pension));

            BundleReport report = session.Pass(Hobbies);

            Assert.That(report.PensionPaid, Is.EqualTo((long)Pension * months));
            long expected = (long)Pension * months - (long)Living * 60;
            Assert.That(report.MoneyChange, Is.EqualTo(expected), "연금은 65세부터, 생활비는 늘");
            Assert.That(session.Pension, Is.EqualTo(Pension));
        }

        [Test]
        public void LivingIsSeventyPercent()
        {
            var (school, finance) = At(60);

            Assert.That(Retire(school, finance, 2_236_300).Living, Is.EqualTo(1_565_410));
            Assert.That(Retire(school, finance).Living, Is.EqualTo(0));
        }

        // 월급날 12번에만 연금이 들어오고 생활비가 빠져요 (60세 한 해 대신 99세 마지막 한 해로 세요).
        [Test]
        public void LivingComesOutOnPayday()
        {
            var (school, finance) = At(99, Rich);

            BundleReport report = Retire(school, finance, Pay).Pass(Hobbies);

            Assert.That(report.MoneyChange, Is.EqualTo((Pension - Living) * 12L));
            Assert.That((report.Living, report.PensionPaid), Is.EqualTo((Living * 12L, Pension * 12L)));
        }

        [Test]
        public void LivingAppliesInGap()
        {
            var (school, finance) = At(60, Rich);

            BundleReport report = Retire(school, finance, Pay).Pass(Hobbies);

            Assert.That(report.MoneyChange, Is.EqualTo(-Living * 60L));
            Assert.That((report.Living, report.PensionPaid), Is.EqualTo((Living * 60L, 0L)));
        }

        [Test]
        public void PensionPaidNotNetted()
        {
            var (school, finance) = At(65, Rich);

            BundleReport report = Retire(school, finance, Pay).Pass(Hobbies);

            Assert.That(report.PensionPaid, Is.EqualTo(Pension * 60L));
            Assert.That(report.Living, Is.EqualTo(Living * 60L));
        }

        [Test]
        public void LateRetirePensionNextMonth()
        {
            var (school, finance) = At(99, Rich); // 한 해만 남아서 월급날 12번을 그대로 셀 수 있어요.

            BundleReport report = Retire(school, finance, Pay).Pass(Hobbies);

            Assert.That(report.MoneyChange, Is.EqualTo((Pension - Living) * 12L), "연금 - 생활비");
        }

        [TestCase(50, 0)]
        [TestCase(60, -15)]
        [TestCase(78, -21)]
        [TestCase(80, -25)]
        public void HealthDecay(int age, int change)
        {
            var (school, finance) = At(age);

            BundleReport report = Retire(school, finance).Pass(Hobbies);

            Assert.That(report.HealthChange, Is.EqualTo(change));
        }

        [Test]
        public void PicksApplyYearly()
        {
            var (school, finance) = At(60);
            school.Gauges.Set(GaugeType.Health, 20);

            BundleReport report = Retire(school, finance).Pass(Care);

            Assert.That(report.HealthChange, Is.EqualTo((15 - 3) * 5));
            Assert.That(report.MoneyChange, Is.EqualTo(-4_500_000));
        }

        [Test]
        public void NoMoneyNoEffect()
        {
            var (school, finance) = At(60, 500_000);
            school.Gauges.Set(GaugeType.Health, 50);

            BundleReport report = Retire(school, finance).Pass(Care);

            Assert.That(report.HealthChange, Is.EqualTo(5 - 15), "첫해 한 칸만 돼요");
            Assert.That(report.MoneyChange, Is.EqualTo(-300_000));
        }

        [Test]
        public void GrandchildOnlyWhenOpen()
        {
            var picks = new[] { RetireActivity.Grandchild, RetireActivity.HealthCare, RetireActivity.HealthCare };
            var (school, finance) = At(60);
            RetirementSession closed = Retire(school, finance);
            Assert.That(closed.CanPick(RetireActivity.Grandchild), Is.False);
            Assert.Throws<ArgumentException>(() => closed.Pass(picks));
            Assert.Throws<ArgumentException>(() => closed.Pass(new[] { RetireActivity.Hobby }));
            Assert.That(school.Age, Is.EqualTo(60), "틀린 고르기는 아무것도 바꾸지 않아요");

            AddChild(finance, 0, true);
            school.Gauges.Set(GaugeType.Mental, 50);
            school.Gauges.Set(GaugeType.Health, 30);
            RetirementSession open = Retire(school, finance);
            Assert.That(open.CanPick(RetireActivity.Grandchild), Is.True);
            BundleReport report = open.Pass(picks);

            Assert.That(report.MentalChange, Is.EqualTo(10 * 5));
            Assert.That(report.MoneyChange, Is.EqualTo(-800_000 * 5));
        }

        [TestCase(false, 0)]
        [TestCase(true, 40)]
        public void UnmarriedExtraHobby(bool unmarried, int change)
        {
            var (school, finance) = At(60);
            school.Gauges.Set(GaugeType.Mental, 50);
            if (unmarried)
            {
                finance.Family.StayUnmarried();
            }

            BundleReport report = Retire(school, finance).Pass(Care);

            Assert.That(report.MentalChange, Is.EqualTo(change), "비혼 취미 +8/해");
        }

        [TestCase(0, (3 * 3 - 3) * 5)]
        [TestCase(100, (6 * 3 - 3) * 5)]
        public void HomeRestUsesRecoveryBonus(int percent, int change)
        {
            var (school, finance) = At(60);
            school.Gauges.Set(GaugeType.Health, 20);
            school.SetRecoveryBonus(WorkSession.RestId, percent);

            BundleReport report = Retire(school, finance).Pass(Rests);

            Assert.That(report.HealthChange, Is.EqualTo(change));
        }

        [Test]
        public void FirstZeroHospital()
        {
            var (school, finance) = At(80);
            school.Gauges.Set(GaugeType.Health, 10);
            int slots = school.SlotsDone;
            RetirementSession session = Retire(school, finance);

            BundleReport report = session.Pass(Hobbies);

            Assert.That((report.Hospital, report.SecondZero, session.Over), Is.EqualTo((true, false, false)));
            Assert.That(school.Gauges.Get(GaugeType.Health), Is.EqualTo(20 - 5 * 3), "둘째 해에 0 → +20");
            Assert.That(school.SlotsDone, Is.EqualTo(slots + 20), "입원은 칸을 쓰지 않아요");
            Assert.That(school.HospitalPending, Is.False);
        }

        [Test]
        public void SecondZeroAfterRetireEnds()
        {
            SchoolSaveData data = WorkSessionTests.FinishedJobPrep(_rules).ToSave();
            data.zero_count = 1; // 은퇴 전에 이미 한 번 0이었어요.
            var restored = NewSchool();
            restored.Restore(data);
            var (school, finance) = At(80, school: restored);
            school.Gauges.Set(GaugeType.Health, 5);
            RetirementSession session = Retire(school, finance);

            BundleReport report = session.Pass(Hobbies);

            Assert.That((report.SecondZero, report.Hospital, report.ToAge), Is.EqualTo((true, false, 81)));
            Assert.That(session.Over, Is.True);
            Assert.That(school.IsEarlyEnded, Is.False, "조기 종료가 아니라 그 나이에 정산해요");

            var again = NewSchool();
            again.Restore(school.ToSave());
            Assert.That(Retire(again, finance).Over, Is.True, "다시 켜도 끝난 판이에요");
        }

        private SchoolLifeSession NewSchool()
        {
            return new SchoolLifeSession(TestData.Choices(), TestData.Schools(), _rules, new FakeRandom());
        }

        [Test]
        public void PendingHospitalHealsFirst()
        {
            var (school, finance) = At(60);
            school.ScheduleLeave(); // 마지막 직장 칸에 잡힌 입원이 남은 채로 은퇴해요.
            school.Gauges.Set(GaugeType.Health, 1);

            BundleReport report = Retire(school, finance).Pass(Hobbies);

            Assert.That((report.Hospital, report.HealthChange), Is.EqualTo((true, 20 - 15)));
            Assert.That(school.HospitalPending, Is.False);
        }

        [Test]
        public void ChildTurns30DuringBundle()
        {
            SchoolLifeSession young = WorkSessionTests.FinishedJobPrep(_rules);
            int born = young.SlotsDone;
            for (var i = 0; i < 29 * GameCalendar.SlotsPerYear; i++)
            {
                young.PassRetiredSlot();
            }

            var (school, finance) = At(60, school: young);
            AddChild(finance, born, false);
            RetirementSession session = Retire(school, finance, random: new FakeRandom(0.0));
            Assert.That(session.CanPick(RetireActivity.Grandchild), Is.False);

            BundleReport report = session.Pass(Hobbies);

            Assert.That(report.Notes.Single().note, Is.EqualTo(FamilyNote.Grandchild));
            Assert.That(report.Notes.Single().child.Name, Is.EqualTo("하늘"));
            Assert.That(session.CanPick(RetireActivity.Grandchild), Is.True);
        }

        [Test]
        public void ParentsHomeCostsNothing()
        {
            var (school, finance) = At(60);
            int stamina = school.Gauges.Get(GaugeType.Stamina);
            Assert.That(finance.Housing.Stage, Is.EqualTo(HomeStage.Parents));

            BundleReport report = Retire(school, finance).Pass(Care);

            Assert.That(school.Gauges.Get(GaugeType.Stamina), Is.EqualTo(stamina));
            Assert.That(report.MentalChange, Is.EqualTo(0));
            Assert.That(finance.Housing.ParentMonths, Is.EqualTo(0), "월 수가 안 늘어서 잔소리도 없어요");
        }

        // 노후에도 복권을 팔고, 묶음 동안 받은 상금만 따로 알려요 (결정 508).
        [Test]
        public void LotteryWinIsReported()
        {
            var (school, _) = At(60);
            var finance = new FinanceSession(school, new ConstantRandom(0.0)); // 늘 1등
            Assert.That(finance.BuyTicket(), Is.True);
            finance.PassDay(0, GameCalendar.DaysIn(0) - 1, false, retired: true); // 묶음 전 상금은 빼요
            Assert.That(finance.BuyTicket() && finance.BuyTicket(), Is.True);
            long money = school.Money;

            BundleReport report = Retire(school, finance).Pass(Hobbies);

            Assert.That(report.LotteryPrize, Is.EqualTo(2 * FinanceRules.RankPrize[0]));
            Assert.That(school.Money - money, Is.EqualTo(report.LotteryPrize));
        }

        [Test]
        public void LosingTicketsReportNoPrize()
        {
            var (school, finance) = At(60); // 0.5는 꽝
            Assert.That(finance.BuyTicket(), Is.True);

            Assert.That(Retire(school, finance).Pass(Hobbies).LotteryPrize, Is.EqualTo(0));
        }

        [Test]
        public void MoneyKeepsRunning()
        {
            var (school, finance) = At(60);
            Assert.That(finance.PutDeposit(1_000_000), Is.True);
            finance.Housing.Note(HousingNote.CreditDown);

            Retire(school, finance).Pass(Hobbies);

            Assert.That(finance.Deposit.Balance, Is.GreaterThan(1_000_000), "해마다 이자가 붙어요");
            Assert.That(finance.Deposit.Accrued, Is.EqualTo(0));
            Assert.That(finance.TakeHousingNote(), Is.EqualTo(HousingNote.None));
            Assert.That(finance.TakeNews(), Is.EqualTo(FinanceNews.None));
        }
    }
}
