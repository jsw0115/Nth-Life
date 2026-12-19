using NUnit.Framework;
using NthLife.DataModels;
using NthLife.Gauges;
using NthLife.Life;

namespace NthLife.Tests
{
    /// <summary>
    /// 돈 세션에 가족을 이어요: 쉬기 덤 합치기, 결혼·비혼 효과, 신혼 이사 (결정 30·456·470·474, 인생 초안 4-4,
    /// 구현계획_가족 Task 2). 값은 모두 초안이에요.
    /// </summary>
    public sealed class FamilyFinanceTests
    {
        private PrototypeRulesData _rules;

        [SetUp]
        public void SetUp() => _rules = TestData.Rules();

        private FinanceSession Begin(long money, out SchoolLifeSession school, out WorkSession work)
        {
            (school, work) = WorkSessionTests.BeginWork(_rules, 50);
            school.AddMoney(money - school.Money);
            return new FinanceSession(school, FinanceSessionTests.Year());
        }

        private static void Wed(FinanceSession finance, WorkSession work)
        {
            finance.Family.TakeOver(true, 0);
            finance.Marry(work, new FakeRandom(0.0));
        }

        [Test]
        public void RestBonusAddsHousingAndFamily()
        {
            var finance = Begin(60_000_000, out var school, out var work);
            Assert.IsTrue(finance.MoveHome(HomeStage.Jeonse));
            Assert.AreEqual(10, school.RecoveryBonusPercent);

            Wed(finance, work);

            Assert.AreEqual(30, school.RecoveryBonusPercent, "전세 10% + 결혼 20%");
            Assert.AreEqual(WorkSession.RestId, school.RecoveryBonusId);
            Assert.IsTrue(finance.MoveHome(HomeStage.OneRoom));
            Assert.AreEqual(20, school.RecoveryBonusPercent, "원룸 0% + 결혼 20%");
        }

        [Test]
        public void ChairAddsToRestBonusAndSurvivesRemoval()
        {
            var finance = Begin(60_000_000, out var school, out var work);
            Assert.IsTrue(finance.MoveHome(HomeStage.Jeonse));
            Wed(finance, work);

            finance.SetTeamRestPercent(10);

            Assert.AreEqual(40, school.RecoveryBonusPercent, "전세 10% + 결혼 20% + 의자 10%");
            finance.SetTeamRestPercent(0);
            Assert.AreEqual(30, school.RecoveryBonusPercent, "의자를 비우면 30%로 돌아와요");
        }

        [Test]
        public void ChairKeepsAfterMovingAndMarrying()
        {
            var finance = Begin(60_000_000, out var school, out var work);
            finance.SetTeamRestPercent(10);
            Assert.AreEqual(10, school.RecoveryBonusPercent);

            Assert.IsTrue(finance.MoveHome(HomeStage.Jeonse));
            Assert.AreEqual(20, school.RecoveryBonusPercent, "이사해도 의자 10%가 남아요");
            Wed(finance, work);

            Assert.AreEqual(40, school.RecoveryBonusPercent, "결혼해도 의자 10%가 남아요");
            Assert.AreEqual(10, finance.TeamRestPercent);
        }

        [Test]
        public void NegativeChairIsRejected()
        {
            var finance = Begin(0, out _, out _);

            Assert.Throws<System.ArgumentOutOfRangeException>(() => finance.SetTeamRestPercent(-1));
            Assert.AreEqual(0, finance.TeamRestPercent);
        }

        [Test]
        public void UnmarriedSameBonus()
        {
            var finance = Begin(0, out var school, out var work);

            finance.StayUnmarried(work);

            Assert.AreEqual(20, school.RecoveryBonusPercent);
        }

        [Test]
        public void MarryGivesAbility()
        {
            var finance = Begin(0, out var school, out var work);
            int coding = school.Gauges.Get(GaugeType.Coding);
            int language = school.Gauges.Get(GaugeType.Language);
            finance.Family.TakeOver(true, 0);

            finance.Marry(work, new FakeRandom(0.0)); // 사외 연애, 0.0 < 0.5라 개발자

            Assert.AreEqual(SpouseJob.Developer, finance.Family.Spouse);
            Assert.AreEqual(coding + FamilyRules.SpouseAbility, school.Gauges.Get(GaugeType.Coding));
            Assert.AreEqual(language, school.Gauges.Get(GaugeType.Language));

            var other = Begin(0, out var school2, out var work2);
            int language2 = school2.Gauges.Get(GaugeType.Language);
            other.Family.TakeOver(true, 0);
            other.Marry(work2, new FakeRandom(0.9));

            Assert.AreEqual(SpouseJob.Office, other.Family.Spouse);
            Assert.AreEqual(language2 + FamilyRules.SpouseAbility, school2.Gauges.Get(GaugeType.Language));
        }

        [Test]
        public void RollFamilySlotChangesMental()
        {
            var finance = Begin(0, out var school, out _);
            school.Gauges.Set(GaugeType.Mental, 50);

            Assert.AreEqual(FamilyNote.Met, finance.RollFamilySlot(new FakeRandom(0.0, 0.9)));
            Assert.AreEqual(60, school.Gauges.Get(GaugeType.Mental));
            Assert.AreEqual(FamilyNote.BrokeUp, finance.RollFamilySlot(new FakeRandom(0.0)));
            Assert.AreEqual(45, school.Gauges.Get(GaugeType.Mental));
            Assert.AreEqual(FamilyNote.None, finance.RollFamilySlot(new FakeRandom(0.99)));
            Assert.AreEqual(45, school.Gauges.Get(GaugeType.Mental));
        }

        [Test]
        public void HoneymoonMoveCreatesNoMoney()
        {
            var finance = Begin(0, out var school, out var work);
            Wed(finance, work);

            Assert.IsTrue(finance.HoneymoonMove());
            Assert.AreEqual(HomeStage.OneRoom, finance.Housing.Stage);
            Assert.AreEqual(0L, school.Money);

            var rich = Begin(10_000_000, out var school2, out var work2);
            Assert.IsTrue(rich.MoveHome(HomeStage.Officetel));
            long before = rich.NetWorth(0);
            Wed(rich, work2);

            Assert.IsTrue(rich.HoneymoonMove());
            Assert.AreEqual(HomeStage.Jeonse, rich.Housing.Stage);
            Assert.AreEqual(0L, school2.Money);
            Assert.AreEqual(190_000_000L, rich.Housing.SpouseDeposit);
            Assert.AreEqual(10_000_000L, rich.Housing.Deposit, "내 보증금은 그대로");
            Assert.AreEqual(before, rich.NetWorth(0));
            Assert.AreEqual(30, school2.RecoveryBonusPercent, "전세 10% + 결혼 20%");

            Assert.IsTrue(rich.MoveHome(HomeStage.OneRoom));
            Assert.AreEqual(10_000_000L, school2.Money, "내 몫만 돌려받아요");
            Assert.AreEqual(190_000_000L, rich.Housing.SpouseDeposit);
            Assert.LessOrEqual(rich.NetWorth(0), before);
        }

        // 결혼할 때 신혼 이사를 할 수 있으면 신혼집 카드 표시가 켜지고, 이사하면 꺼져요 (결정 476).
        [Test]
        public void MarryMarksHoneymoonDue()
        {
            var finance = Begin(0, out _, out var work);
            Wed(finance, work);
            Assert.IsTrue(finance.Family.HoneymoonDue);

            Assert.IsTrue(finance.HoneymoonMove());
            Assert.IsFalse(finance.Family.HoneymoonDue);

            var jeonse = Begin(60_000_000, out _, out var work2);
            Assert.IsTrue(jeonse.MoveHome(HomeStage.Jeonse));
            Wed(jeonse, work2);
            Assert.IsFalse(jeonse.Family.HoneymoonDue, "전세에서는 옮길 곳이 없어요");
        }

        // 취준 해(직장이 없음)의 만남은 사외예요 (결정 475).
        [Test]
        public void RollFamilySlotWithoutJobMeetsOutside()
        {
            var finance = Begin(0, out _, out _);
            var random = new FakeRandom(0.0, 0.0);

            Assert.AreEqual(FamilyNote.Met, finance.RollFamilySlot(random, false));
            Assert.AreEqual(1, random.Remaining);
        }

        [Test]
        public void NoHoneymoonFromJeonseOrOwned()
        {
            var finance = Begin(60_000_000, out _, out var work);
            Assert.IsTrue(finance.MoveHome(HomeStage.Jeonse));
            Assert.IsFalse(finance.CanHoneymoonMove, "아직 결혼 전이에요");
            Wed(finance, work);

            Assert.IsFalse(finance.CanHoneymoonMove);
            Assert.IsFalse(finance.HoneymoonMove());
            Assert.AreEqual(HomeStage.Jeonse, finance.Housing.Stage);
        }

        [Test]
        public void HobbyCheaperWhenUnmarried()
        {
            var finance = Begin(0, out _, out var work);
            work.DeclineOvertime();
            work.DeclineOvertime();
            Assert.AreEqual(2, work.LifePoints);
            Assert.IsFalse(work.CanUnlockHobby(WorkSession.HobbyReadingId));

            finance.StayUnmarried(work);

            Assert.IsTrue(work.CanUnlockHobby(WorkSession.HobbyReadingId));
            Assert.IsTrue(work.UnlockHobby(WorkSession.HobbyReadingId));
            Assert.AreEqual(0, work.LifePoints);
            Assert.Throws<System.ArgumentOutOfRangeException>(() => work.HobbyCostCut = 2);
        }

        [Test]
        public void YearEndHobbyOnlyUnmarried()
        {
            var finance = Begin(0, out var school, out var work);
            school.Gauges.Set(GaugeType.Mental, 50);
            Assert.AreEqual(0, finance.YearEndHobby());
            Wed(finance, work);
            Assert.AreEqual(0, finance.YearEndHobby());
            Assert.AreEqual(50, school.Gauges.Get(GaugeType.Mental));

            var single = Begin(0, out var school2, out var work2);
            school2.Gauges.Set(GaugeType.Mental, 50);
            single.StayUnmarried(work2);

            Assert.AreEqual(8, single.YearEndHobby());
            Assert.AreEqual(58, school2.Gauges.Get(GaugeType.Mental));
        }

        [Test]
        public void SpouseDepositCutsMyNeed()
        {
            var finance = Begin(0, out _, out var work);
            Wed(finance, work);
            Assert.IsTrue(finance.HoneymoonMove());
            Assert.IsTrue(finance.HoneymoonMove());
            Assert.IsTrue(finance.HoneymoonMove());
            Assert.AreEqual(HomeStage.Jeonse, finance.Housing.Stage);
            Assert.AreEqual(200_000_000L, finance.Housing.SpouseDeposit);

            Assert.IsTrue(finance.MoveHome(HomeStage.Officetel));
            Assert.IsTrue(finance.MoveHome(HomeStage.Jeonse), "배우자 몫이 있어 내 보증금이 0이에요");
            Assert.AreEqual(0L, finance.Housing.Deposit);
        }

        // ---- 출산·부모급여 (구현계획_가족 Task 7, 결정 437·480) ----

        // 결혼하고 아이 한 명이 태어난 판이에요 (장부에서 30세로 굴려요).
        private FinanceSession WithBaby(long money, out SchoolLifeSession school, out WorkSession work)
        {
            var finance = Begin(money, out school, out work);
            Wed(finance, work);
            Assert.IsTrue(finance.Family.RollBirth(30, new FakeRandom(0.0, 0.4)));
            finance.AcceptBirth("하늘");
            return finance;
        }

        // 돈 세션의 출산 굴림은 지금 나이로 해요: 28세 전에는 굴리지 않아요 (결정 446).
        [Test]
        public void RollBirthUsesAge()
        {
            var finance = Begin(0, out var school, out var work);
            Wed(finance, work);
            var random = new FakeRandom(0.0, 0.4);
            Assert.Less(school.Age, FamilyRules.BirthMinAge);
            Assert.IsFalse(finance.RollBirth(random));
            Assert.AreEqual(2, random.Remaining);
            while (school.Age < FamilyRules.BirthMinAge)
            {
                school.AddLeaveYear();
            }

            Assert.IsTrue(finance.RollBirth(random));
            finance.DeclineBirth();
            Assert.IsFalse(finance.Family.BirthDue);
        }

        [Test]
        public void AcceptBirthPaysVoucher()
        {
            var finance = WithBaby(0, out var school, out _);

            Assert.AreEqual(2_000_000L, school.Money);
            Assert.AreEqual(1, finance.Family.Children.Count);
            Assert.AreEqual(school.SlotsDone, finance.Family.Children[0].BornSlot);
            Assert.IsFalse(finance.Family.BirthDue);
        }

        // 월급날 하루에 직장 월급(순수입) 말고 더 늘어난 돈이에요. 직장 월급이 없으면 돈 세션 월급날도 없어요.
        private static long PaydayExtra(SchoolLifeSession school, WorkSession work, FinanceSession finance)
        {
            long before = school.Money;
            int net = work.PassDay(school.SlotInYear, 24);
            finance.PassDay(school.SlotInYear, 24, net > 0);
            return school.Money - before - net;
        }

        // 결정 480: 부모급여는 월급날에 그날 칸의 아이 나이로 줘요. 생활비를 거치지 않아요 (결정 437).
        [Test]
        public void PaydayParentBenefit()
        {
            var finance = WithBaby(0, out var school, out var work);

            Assert.AreEqual(1_000_000L, PaydayExtra(school, work, finance), "0세");
            Assert.AreEqual(1_000_000, finance.PaydayParentBenefit);
            WorkSessionTests.Year(school, Place.Home);
            Assert.AreEqual(500_000L, PaydayExtra(school, work, finance), "1세");
            WorkSessionTests.Year(school, Place.Home);
            Assert.AreEqual(0L, PaydayExtra(school, work, finance), "2세");
            Assert.AreEqual(0, finance.PaydayParentBenefit);
        }

        // 취준 해처럼 월급이 없는 날은 월급날이 아니라서 부모급여도 없어요 (결정 480).
        [Test]
        public void NoParentBenefitWithoutPayday()
        {
            var finance = WithBaby(0, out var school, out _);
            long before = school.Money;

            finance.PassDay(school.SlotInYear, 24, false);

            Assert.AreEqual(0, finance.PaydayParentBenefit);
            Assert.AreEqual(before, school.Money);
        }

        // 칸 끝 자녀 쪽지를 장부에서 그대로 넘겨줘요: 8세가 되는 칸 끝이에요.
        [Test]
        public void PassChildSlotPassesNotes()
        {
            var finance = WithBaby(0, out var school, out _);
            for (int year = 0; year < 8; year++)
            {
                WorkSessionTests.Year(school, Place.Home);
            }

            var notes = finance.PassChildSlot(new FakeRandom());
            Assert.AreEqual(1, notes.Count);
            Assert.AreEqual(FamilyNote.ChildAge, notes[0].note);
        }
    }
}
