using System;
using System.Text;
using System.Text.RegularExpressions;
using NUnit.Framework;
using NthLife.DataModels;
using NthLife.Life;
using NthLife.Save;

namespace NthLife.Tests
{
    /// <summary>
    /// 생활비 대출 장부의 저장·되살리기예요 (구현계획_노후생활비 Task 7, 결정 534). 새 칸 하나(<c>life.finance.living_loan</c>)가
    /// 왕복하고, 예전 세이브(칸 없음)는 대출 없음으로 켜지고, 게임이 만들 수 없는 값은 판을 버려요 (S9, 결정 534 R14).
    /// </summary>
    public sealed class LivingLoanRoundTripTests
    {
        private const long Borrowed = 12_000_000L;

        private PrototypeRulesData _rules;

        [SetUp]
        public void SetUp() => _rules = TestData.Rules();

        private SchoolLifeSession NewSchool() =>
            new SchoolLifeSession(TestData.Choices(), TestData.Schools(), _rules, new FakeRandom());

        private sealed class Spy
        {
            public FinanceSession Finance;
        }

        private static LifeSections SectionsFor(SchoolLifeSession school, Spy spy)
        {
            var sections = new LifeSections();
            sections.Add(new SchoolSection(school));
            sections.Add(new FinanceSection(
                school, new ConstantRandom(0.5), () => spy.Finance, (f, d) => spy.Finance = f));
            return sections;
        }

        // 돈 세션이 있는 판에서 생활비 대출을 받아 석 달 냈어요. 마감을 넘긴 판이면 못 낸 달만 이어 가요 (Defaulted).
        private FinanceSession Loaned(out SchoolLifeSession school, bool defaulted)
        {
            school = WorkSessionTests.BeginWork(_rules, 50).school;
            var finance = new FinanceSession(school, new ConstantRandom(0.5));
            finance.BorrowLiving(Borrowed);
            for (int i = 0; i < 3; i++)
            {
                finance.LivingLoan.Pay();
            }

            for (int i = 0; defaulted && i < LivingLoan.Months; i++)
            {
                finance.LivingLoan.Miss();
            }

            return finance;
        }

        private static SaveData ThroughJson(SaveData data)
        {
            var serializer = new TestSaveSerializer();
            return serializer.FromJson(serializer.ToJson(data));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void RoundTripKeepsLivingLoan(bool defaulted)
        {
            FinanceSession finance = Loaned(out SchoolLifeSession school, defaulted);
            var data = new SaveData();
            SectionsFor(school, new Spy { Finance = finance }).CaptureAll(data.life);
            var target = new Spy();

            Assert.That(SectionsFor(NewSchool(), target).RestoreAll(ThroughJson(data).life), Is.Null);

            LivingLoan expected = finance.LivingLoan;
            LivingLoan actual = target.Finance.LivingLoan;
            Assert.That(actual.Balance, Is.EqualTo(expected.Balance).And.GreaterThan(0));
            Assert.That((actual.DueMonths, actual.Monthly, actual.Rate, actual.Defaulted),
                Is.EqualTo((expected.DueMonths, expected.Monthly, expected.Rate, defaulted)));
            Assert.That(actual.Due, Is.EqualTo(expected.Due));
            LifeSaveAssert.AreSame(finance.ToSave(), target.Finance.ToSave());
        }

        // 예전 빌드가 쓴 파일처럼 living_loan 칸이 없는 JSON이에요.
        private sealed class OldBuildSerializer : ISaveSerializer
        {
            private readonly TestSaveSerializer _inner = new TestSaveSerializer();

            public string ToJson(SaveData data) =>
                Regex.Replace(_inner.ToJson(data), "\"living_loan\":\\{[^}]*\\},?", string.Empty);

            public SaveData FromJson(string json) => _inner.FromJson(json);
        }

        [Test]
        public void OldSaveHasNoLoan()
        {
            FinanceSession finance = Loaned(out SchoolLifeSession school, false);
            var data = new SaveData();
            SectionsFor(school, new Spy { Finance = finance }).CaptureAll(data.life);
            var files = new MemorySaveStore();
            SaveKeys keys = SaveKeys.FromSecret(Encoding.UTF8.GetBytes("test-secret"));
            new SaveSystem(files, new OldBuildSerializer(), keys).Save(data);

            SaveLoadResult loaded = new SaveSystem(files, new TestSaveSerializer(), keys).Load();

            Assert.That(loaded.Status, Is.EqualTo(SaveLoadStatus.Loaded), "체크섬·읽기가 걸리지 않아요");
            var target = new Spy();
            Assert.That(SectionsFor(NewSchool(), target).RestoreAll(loaded.Data.life), Is.Null);
            Assert.That(target.Finance.LivingLoan.IsOpen, Is.False);
            Assert.That(target.Finance.LivingLoan.Monthly, Is.Zero);
            Assert.That(target.Finance.ToSave().living_loan.balance, Is.Zero);
        }

        // 저장한 장부 값을 edit로 바꾼 판을 되살려요. 실패한 섹션 이름(없으면 null)을 돌려줘요.
        private string RestoreEdited(Action<LivingLoanSaveData> edit) => RestoreEdited(edit, new Spy());

        private string RestoreEdited(Action<LivingLoanSaveData> edit, Spy target)
        {
            FinanceSession finance = Loaned(out SchoolLifeSession school, false);
            var data = new SaveData();
            SectionsFor(school, new Spy { Finance = finance }).CaptureAll(data.life);
            edit(data.life.finance.living_loan);
            return SectionsFor(NewSchool(), target).RestoreAll(ThroughJson(data).life);
        }

        [TestCase(-1L, 0.05, 40, 200_000L, false, TestName = "음수 빚")]
        [TestCase(1_000L, 0.05, 61, 200_000L, false, TestName = "남은 달 61")]
        [TestCase(1_000L, 0.05, -1, 200_000L, false, TestName = "남은 달 음수")]
        [TestCase(1_000L, 0.05, 40, -1L, false, TestName = "음수 월 납입")]
        [TestCase(1_000L, 1.5, 40, 200_000L, false, TestName = "금리 1 넘음")]
        [TestCase(1_000L, -0.01, 40, 200_000L, false, TestName = "금리 음수")]
        [TestCase(1_000L, 0.0, 40, 200_000L, false, TestName = "빚이 있는데 금리 0")]
        [TestCase(1_000L, 0.05, 0, 200_000L, false, TestName = "빚이 있는데 남은 달 0이고 마감 아님")]
        [TestCase(1_000L, 0.05, 40, 200_000L, true, TestName = "빚이 있고 Defaulted인데 남은 달이 있음")]
        public void CorruptLoanRejected(long balance, double rate, int months, long monthly, bool defaulted)
        {
            string failed = RestoreEdited(loan =>
            {
                loan.balance = balance;
                loan.rate = rate;
                loan.due_months = months;
                loan.monthly = monthly;
                loan.defaulted = defaulted;
            });

            Assert.That(failed, Is.EqualTo("돈"), "판을 버려요 (S9)");
        }

        // 게임이 실제로 남기는 값은 막지 않아요: 갚아서 닫힌 장부의 찌꺼기, 마감을 넘긴 장부, 월 납입이 0으로 반올림된 작은 빚.
        [TestCase(0L, 0.05, 0, 200_000L, true, TestName = "닫힌 장부에 월 납입과 Defaulted가 남음")]
        [TestCase(1_000L, 0.05, 0, 200_000L, true, TestName = "마감을 넘긴 빚")]
        [TestCase(5L, 0.04, 60, 0L, false, TestName = "월 납입이 0으로 반올림된 작은 빚")]
        public void RealLoanStatesLoad(long balance, double rate, int months, long monthly, bool defaulted)
        {
            var target = new Spy();
            string failed = RestoreEdited(loan =>
            {
                loan.balance = balance;
                loan.rate = rate;
                loan.due_months = months;
                loan.monthly = monthly;
                loan.defaulted = defaulted;
            }, target);

            Assert.That(failed, Is.Null);
            LivingLoan actual = target.Finance.LivingLoan;
            Assert.That((actual.Balance, actual.Rate, actual.DueMonths, actual.Monthly, actual.Defaulted),
                Is.EqualTo((balance, rate, months, monthly, defaulted)), "닫힌 장부의 찌꺼기도 그대로 돌아와요");
        }

        [Test]
        public void TinyLoanIsReachableInPlay()
        {
            SchoolLifeSession school = WorkSessionTests.BeginWork(_rules, 50).school;
            var finance = new FinanceSession(school, new ConstantRandom(0.5));
            finance.BorrowLiving(5);
            Assert.That((finance.LivingLoan.Balance, finance.LivingLoan.Monthly), Is.EqualTo((5L, 0L)));
            LivingLoan tiny = finance.LivingLoan;
            Assert.That(() => LivingLoan.Restore(tiny.Balance, tiny.Rate, tiny.DueMonths, tiny.Monthly, tiny.Defaulted),
                Throws.Nothing, "월급날 카드가 장부를 복사하는 Restore가 이 장부를 받아야 해요");
            Assert.That(() => FinanceSession.Resume(NewSchool(), new ConstantRandom(0.5), finance.ToSave()),
                Throws.Nothing);
        }
    }
}
