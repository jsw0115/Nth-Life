using System;
using NUnit.Framework;
using NthLife.DataModels;
using NthLife.Life;
using NthLife.Save;

namespace NthLife.Tests
{
    /// <summary>
    /// 가족 장부의 저장·되살리기 왕복이에요 (<c>life.family</c>, 구현계획_가족 Task 4, 결정 436·446·469~471, 저장 설계 family).
    /// 되살리면 끊지 않은 장부와 같아야 하고, 예전 세이브(<c>has_family</c> 거짓)는 대학의 연애 상태를 이어받아요. 값은 모두 초안이에요.
    /// </summary>
    public sealed class FamilyRoundTripTests
    {
        private sealed class Spy
        {
            public FinanceSession Finance;
        }

        private PrototypeRulesData _rules;

        [SetUp]
        public void SetUp() => _rules = TestData.Rules();

        private static SchoolLifeSession NewSchool() =>
            new SchoolLifeSession(TestData.Choices(), TestData.Schools(), TestData.Rules(), new FakeRandom());

        private FinanceSession Begin(long money, out SchoolLifeSession school, out WorkSession work)
        {
            (school, work) = WorkSessionTests.BeginWork(_rules, 50);
            school.AddMoney(money - school.Money);
            return new FinanceSession(school, FinanceSessionTests.Year());
        }

        // 아직 시작하지 않은 대학이에요 (대학을 안 간 판).
        internal static UniversitySession NoCampus(SchoolLifeSession school) =>
            new UniversitySession(school, new AdmissionSession(school, TestData.Schools(), TestData.Universities(),
                new FakeRandom()), TestData.Universities(), new FakeRandom());

        private static LifeSections FamilySectionsFor(SchoolLifeSession school, Spy spy, UniversitySession campus)
        {
            var sections = new LifeSections();
            sections.Add(new SchoolSection(school));
            sections.Add(new FinanceSection(school, new FakeRandom(), () => spy.Finance, (f, d) => spy.Finance = f));
            sections.Add(new HousingSection(school, () => spy.Finance));
            sections.Add(new FamilySection(() => spy.Finance, campus));
            return sections;
        }

        // 학교 칸 없이 돈·가족 섹션만 둬요 (학교 칸 값이 기본이라 되살리기가 걸리지 않게).
        private static LifeSections FinanceAndFamily(SchoolLifeSession school, Spy spy)
        {
            var sections = new LifeSections();
            sections.Add(new FinanceSection(school, new FakeRandom(), () => spy.Finance, (f, d) => spy.Finance = f));
            sections.Add(new FamilySection(() => spy.Finance, NoCampus(school)));
            return sections;
        }

        private static LifeData CaptureOf(SchoolLifeSession school, FinanceSession finance)
        {
            var life = new LifeData();
            FamilySectionsFor(school, new Spy { Finance = finance }, NoCampus(school)).CaptureAll(life);
            return life;
        }

        // 사내 연애를 두 번 하고 두 번 헤어진 뒤 세 번째 사내 연애에서 청혼 카드가 떠 있는 장부예요.
        private static void OfficeCourtship(FamilyLedger family)
        {
            for (int i = 0; i < 2; i++)
            {
                family.RollSlot(new FakeRandom(0.0, 0.0));
                family.RollSlot(new FakeRandom(0.0));
            }

            family.RollSlot(new FakeRandom(0.0, 0.0));
            Assert.That(family.RollProposal(30, new FakeRandom(0.0)), Is.True);
        }

        [Test]
        public void FamilyRoundTrip()
        {
            FinanceSession finance = Begin(0, out SchoolLifeSession school, out _);
            OfficeCourtship(finance.Family);
            LifeData life = CaptureOf(school, finance);
            Assert.That(life.family.has_family, Is.True);
            Assert.That(life.family.office && life.family.proposal_due, Is.True);
            Assert.That(life.family.breakups, Is.EqualTo(2));
            var target = new Spy();
            Assert.That(FamilySectionsFor(NewSchool(), target, NoCampus(school)).RestoreAll(life), Is.Null);
            LifeSaveAssert.AreSame(finance.Family.ToSave(), target.Finance.Family.ToSave());
            Assert.That(target.Finance.Family.Relation, Is.EqualTo(Relation.Dating));
            Assert.That(target.Finance.Family.Office, Is.True);
            Assert.That(target.Finance.Family.ProposalDue, Is.True);
        }

        [Test]
        public void MarriedJeonseKeepsRestBonusAndSpouseDeposit()
        {
            FinanceSession finance = Begin(10_000_000, out SchoolLifeSession school, out WorkSession work);
            Assert.That(finance.MoveHome(HomeStage.Officetel), Is.True);
            finance.Family.TakeOver(true, 0);
            finance.Marry(work, new FakeRandom(0.0));
            Assert.That(finance.HoneymoonMove(), Is.True);
            Assert.That(school.RecoveryBonusPercent, Is.EqualTo(30), "전세 10% + 결혼 20%");
            LifeData life = CaptureOf(school, finance);
            Assert.That(life.housing.spouse_deposit, Is.EqualTo(190_000_000L));
            SchoolLifeSession fresh = NewSchool();
            var target = new Spy();
            Assert.That(FamilySectionsFor(fresh, target, NoCampus(fresh)).RestoreAll(life), Is.Null);
            LifeSaveAssert.AreSame(finance.Family.ToSave(), target.Finance.Family.ToSave());
            LifeSaveAssert.AreSame(finance.Housing.ToSave(), target.Finance.Housing.ToSave());
            Assert.That(target.Finance.Housing.SpouseDeposit, Is.EqualTo(190_000_000L));
            Assert.That(target.Finance.Family.Spouse, Is.EqualTo(SpouseJob.Developer));
            Assert.That(fresh.RecoveryBonusId, Is.EqualTo(WorkSession.RestId));
            Assert.That(fresh.RecoveryBonusPercent, Is.EqualTo(30), "주거 섹션 뒤에 가족 덤을 다시 합쳐요");
        }

        [Test]
        public void OldSaveWithoutFamilyTakesOverTheCampus()
        {
            FinanceSession finance = Begin(0, out SchoolLifeSession school, out _);
            var life = new LifeData();
            FamilySectionsFor(school, new Spy { Finance = finance }, NoCampus(school)).CaptureAll(life);
            life.family = new FamilySaveData(); // 예전 세이브는 가족 칸이 없어요
            UniversitySession campus = FamilyEventTests.EnrollWith(new FakeRandom(0.0, 0.0, 0.0), out _);
            for (int i = 0; i < 3; i++)
            {
                campus.RollFamily();
            }

            Assert.That(campus.Dating && campus.Breakups == 1, Is.True);
            var target = new Spy();
            Assert.That(FamilySectionsFor(NewSchool(), target, campus).RestoreAll(life), Is.Null);
            Assert.That(target.Finance.Family.Relation, Is.EqualTo(Relation.Dating));
            Assert.That(target.Finance.Family.Breakups, Is.EqualTo(1));
            Assert.That(target.Finance.Family.Office, Is.False, "대학 연애는 사외 연애로 이어요");
        }

        [Test]
        public void OldSaveWithoutCampusIsSingle()
        {
            FinanceSession finance = Begin(0, out SchoolLifeSession school, out _);
            var life = new LifeData();
            FamilySectionsFor(school, new Spy { Finance = finance }, NoCampus(school)).CaptureAll(life);
            life.family = new FamilySaveData();
            var target = new Spy();
            SchoolLifeSession fresh = NewSchool();
            Assert.That(FamilySectionsFor(fresh, target, NoCampus(fresh)).RestoreAll(life), Is.Null);
            Assert.That(target.Finance.Family.Relation, Is.EqualTo(Relation.Single));
            Assert.That(target.Finance.Family.Breakups, Is.EqualTo(0));
        }

        [Test]
        public void FamilyWithoutFinanceFails()
        {
            var life = new LifeData();
            life.family.has_family = true;
            var none = new Spy();
            Assert.That(FinanceAndFamily(NewSchool(), none).RestoreAll(life), Is.EqualTo("가족"));
            life.family.has_family = false;
            Assert.That(FinanceAndFamily(NewSchool(), none).RestoreAll(life), Is.Null, "돈 세션이 없으면 건너뛰어요");
            Assert.That(none.Finance, Is.Null);
        }

        [Test]
        public void NoFinanceCapturesDefaultFamily()
        {
            SchoolLifeSession school = NewSchool();
            var life = new LifeData();
            life.family.has_family = true;
            new FamilySection(() => null, NoCampus(school)).Capture(life);
            LifeSaveAssert.IsFresh(life.family);
        }

        private static TestDelegate SpoiledFamily(Action<FamilySaveData> spoil)
        {
            var ledger = new FamilyLedger();
            ledger.TakeOver(true, 1);
            FamilySaveData data = ledger.ToSave();
            spoil(data);
            return () => new FamilyLedger().Restore(data);
        }

        [Test]
        public void BadFamilyDataIsReported()
        {
            Assert.DoesNotThrow(SpoiledFamily(f => { }));
            Assert.DoesNotThrow(SpoiledFamily(f => f.proposal_due = true), "연애 중이면 청혼 카드가 떠 있어도 돼요");
            Assert.DoesNotThrow(SpoiledFamily(f => f.office = true));
            Assert.Throws<ArgumentException>(SpoiledFamily(f => f.has_family = false));
            Assert.Throws<ArgumentException>(SpoiledFamily(f => f.relation = 9));
            Assert.Throws<ArgumentException>(SpoiledFamily(f => f.relation = -1));
            Assert.Throws<ArgumentException>(SpoiledFamily(f => f.breakups = -1));
            Assert.Throws<ArgumentException>(SpoiledFamily(f => f.spouse = 9));
            Assert.Throws<ArgumentException>(SpoiledFamily(f => f.relation = (int)Relation.Married));
            Assert.Throws<ArgumentException>(SpoiledFamily(f => f.spouse = (int)SpouseJob.Office));
            Assert.Throws<ArgumentException>(SpoiledFamily(f =>
            {
                f.relation = (int)Relation.Single;
                f.proposal_due = true;
            }));
            Assert.Throws<ArgumentException>(SpoiledFamily(f =>
            {
                f.relation = (int)Relation.Unmarried;
                f.proposal_due = true;
            }));
            Assert.Throws<ArgumentException>(SpoiledFamily(f => f.honeymoon_due = true), "결혼 전에는 신혼집 카드가 없어요");
        }

        [Test]
        public void MarriedDataRestoresAndUsedLedgerRefuses()
        {
            var married = new FamilyLedger();
            married.TakeOver(true, 0);
            married.Marry(Career.Office, new FakeRandom(0.9));
            married.SetHoneymoonDue(true);
            var revived = new FamilyLedger();
            revived.Restore(married.ToSave());
            Assert.That(revived.HoneymoonDue, Is.True, "신혼집 카드도 되살려요 (결정 476)");
            Assert.That(revived.Relation, Is.EqualTo(Relation.Married));
            Assert.That(revived.Spouse, Is.EqualTo(SpouseJob.Office));
            Assert.Throws<InvalidOperationException>(() => revived.Restore(married.ToSave()));
        }

        [Test]
        public void BadFamilyDataLeavesLedgerUntouched()
        {
            var ledger = new FamilyLedger();
            var bad = new FamilySaveData { has_family = true, relation = 9 };
            Assert.Throws<ArgumentException>(() => ledger.Restore(bad));
            LifeSaveAssert.AreSame(new FamilyLedger().ToSave(), ledger.ToSave());
        }

        [Test]
        public void NegativeSpouseDepositIsReported()
        {
            var ledger = new HousingLedger();
            HousingSaveData housing = ledger.ToSave();
            Assert.DoesNotThrow(() => new HousingLedger().Restore(housing, ledger.Credit.ToSave()));
            housing.spouse_deposit = -1;
            Assert.Throws<ArgumentException>(() => new HousingLedger().Restore(housing, ledger.Credit.ToSave()));
        }
    }
}
