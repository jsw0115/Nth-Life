using NUnit.Framework;
using NthLife.Core;
using NthLife.DataModels;
using NthLife.Gauges;
using NthLife.Life;

namespace NthLife.Tests
{
    /// <summary>
    /// 직장 쓰러짐·번아웃 휴직 (구현계획_이직휴직 Task 2, 결정 7·238·346·401). 세션 만들기는 뼈대 WorkSessionTests의
    /// 도우미를 써요.
    /// </summary>
    public sealed class WorkLeaveTests
    {
        private PrototypeRulesData _rules;

        [SetUp]
        public void SetUp() => _rules = TestData.Rules();

        private (SchoolLifeSession school, WorkSession work) Begun() => WorkSessionTests.BeginWork(_rules, 50);

        // 게이지를 채우고 그 장소에서 칸 하나를 끝내요. 끝나기 직전에 멘탈과 체력을 값으로 맞춰서 칸 끝 값을 정확히 정해요.
        internal static void EndSlot(SchoolLifeSession school, Place place, int mental, int stamina = 100)
        {
            WorkSessionTests.Refill(school);
            school.BeginSlot();
            school.BeginAccrualAt(place, school.PickForPlace(place));
            int days = GameCalendar.DaysIn(school.SlotInYear);
            for (var day = 0; day < days; day++)
            {
                school.AccrueDay(day, days);
            }

            school.Gauges.Set(GaugeType.Mental, mental);
            school.Gauges.Set(GaugeType.Stamina, stamina);
            school.CompleteAccrual();
        }

        // 멘탈 29로 끝난 [집] 칸을 count개 지나요.
        private static void TiredSlots(SchoolLifeSession school, int count)
        {
            for (var i = 0; i < count; i++)
            {
                EndSlot(school, Place.Home, WorkRules.BurnoutMental - 1);
            }
        }

        private static int Paydays(int slotInYear)
        {
            var count = 0;
            for (var day = 0; day < GameCalendar.DaysIn(slotInYear); day++)
            {
                count += GameCalendar.Date(slotInYear, day).day == WorkRules.PayDay ? 1 : 0;
            }

            return count;
        }

        [Test]
        public void BurnoutBoundary()
        {
            (SchoolLifeSession school, WorkSession work) = Begun();
            for (var i = 1; i <= 3; i++)
            {
                TiredSlots(school, 1);
                Assert.That(work.BurnoutStreak, Is.EqualTo(i));
            }

            Assert.That(work.Burnout, Is.EqualTo(BurnoutStage.Exhausted));
            TiredSlots(school, 1);
            Assert.That(work.PendingLeave, Is.EqualTo(LeaveCause.Burnout));
            Assert.That(work.BurnoutStreak, Is.EqualTo(0));
            Assert.That(school.BeginSlot().IsHospital, Is.True, "다음 칸이 휴직이에요");

            (SchoolLifeSession other, WorkSession otherWork) = Begun();
            TiredSlots(other, 3);
            EndSlot(other, Place.Home, WorkRules.BurnoutMental);
            Assert.That(otherWork.BurnoutStreak, Is.EqualTo(0), "멘탈 30은 기준 미만이 아니에요");
            Assert.That(otherWork.PendingLeave, Is.EqualTo(LeaveCause.None));
            Assert.That(other.HospitalPending, Is.False);
        }

        [Test]
        public void BurnoutLeaveIsNotZero()
        {
            (SchoolLifeSession school, WorkSession work) = Begun();
            TiredSlots(school, WorkRules.BurnoutSlots);
            Assert.That(school.BeginSlot().IsHospital, Is.True);
            school.ConfirmHospital();
            Assert.That(work.PendingLeave, Is.EqualTo(LeaveCause.None));
            EndSlot(school, Place.Home, 50, stamina: 0);
            Assert.That(school.IsEarlyEnded, Is.False, "번아웃 휴직 뒤 첫 0은 조기 종료가 아니에요");
            Assert.That(work.PendingLeave, Is.EqualTo(LeaveCause.Collapse));
            Assert.That(school.HospitalPending, Is.True);
        }

        [Test]
        public void CollapseResetsStreak()
        {
            (SchoolLifeSession school, WorkSession work) = Begun();
            TiredSlots(school, 3);
            Assert.That(work.BurnoutStreak, Is.EqualTo(3));
            EndSlot(school, Place.Home, WorkRules.BurnoutMental - 1, stamina: 0);
            Assert.That(work.PendingLeave, Is.EqualTo(LeaveCause.Collapse));
            Assert.That(work.BurnoutStreak, Is.EqualTo(0));
            Assert.That(work.Burnout, Is.EqualTo(BurnoutStage.Normal));
        }

        [Test]
        public void LeaveRecovers()
        {
            (SchoolLifeSession school, WorkSession work) = Begun();
            TiredSlots(school, WorkRules.BurnoutSlots);
            Assert.That(school.BeginSlot().IsHospital, Is.True);
            school.Gauges.Set(GaugeType.Stamina, 40);
            school.Gauges.Set(GaugeType.Mental, 40);
            school.Gauges.Set(GaugeType.Health, 40);
            int slot = school.SlotInYear;
            int pay = WorkSessionTests.PassSlot(work, slot);
            school.ConfirmHospital();
            Assert.That(school.Gauges.Get(GaugeType.Stamina), Is.EqualTo(70));
            Assert.That(school.Gauges.Get(GaugeType.Mental), Is.EqualTo(70));
            Assert.That(school.Gauges.Get(GaugeType.Health), Is.EqualTo(60));
            Assert.That(Paydays(slot), Is.GreaterThan(0));
            Assert.That(pay, Is.EqualTo(WorkRules.NetPay(work.MonthlyPay) * Paydays(slot)), "휴직 칸에도 월급이 그대로예요");
            Assert.That(work.PendingLeave, Is.EqualTo(LeaveCause.None));
            Assert.That(work.BurnoutStreak, Is.EqualTo(0), "휴직 칸은 연속에 안 들어가요");
        }

        // 휴직 칸 안에서 게이지가 0이 되면 그 칸이 끝날 때 다음 칸 휴직 까닭은 쓰러짐이에요 (Task 2 리뷰).
        [Test]
        public void CollapseDuringLeave()
        {
            (SchoolLifeSession school, WorkSession work) = Begun();
            TiredSlots(school, WorkRules.BurnoutSlots);
            Assert.That(school.BeginSlot().IsHospital, Is.True);
            school.BeginHospitalAccrual();
            int days = GameCalendar.DaysIn(school.SlotInYear);
            for (var day = 0; day < days; day++)
            {
                school.AccrueDay(day, days);
            }

            school.Gauges.Set(GaugeType.Stamina, 0);
            school.CompleteAccrual();
            Assert.That(school.IsEarlyEnded, Is.False);
            Assert.That(school.HospitalPending, Is.True);
            Assert.That(work.PendingLeave, Is.EqualTo(LeaveCause.Collapse));
        }

        [Test]
        public void TripResetsBurnout()
        {
            (SchoolLifeSession school, WorkSession work) = Begun();
            TiredSlots(school, 3);
            Assert.That(work.BurnoutStreak, Is.EqualTo(3));
            EndSlot(school, Place.Outing, WorkRules.BurnoutMental - 1);
            Assert.That(work.BurnoutStreak, Is.EqualTo(0));
            Assert.That(work.PendingLeave, Is.EqualTo(LeaveCause.None));
            Assert.That(school.HospitalPending, Is.False);
        }

        // 쓰러진 칸이 [여행]이어도 쓰러짐이 먼저라 다음 칸 휴직이 잡혀요 (OnSlotCompleted의 순서).
        [Test]
        public void CollapseBeatsTrip()
        {
            (SchoolLifeSession school, WorkSession work) = Begun();
            TiredSlots(school, 3);
            EndSlot(school, Place.Outing, WorkRules.BurnoutMental - 1, stamina: 0);
            Assert.That(work.PendingLeave, Is.EqualTo(LeaveCause.Collapse));
            Assert.That(work.BurnoutStreak, Is.EqualTo(0));
            Assert.That(school.HospitalPending, Is.True);
        }

        // 강제 휴식 칸을 멘탈 29로 끝내요. 칸 끝 값은 EndSlot처럼 끝나기 직전에 맞춰요.
        private static void EndForcedRest(SchoolLifeSession school)
        {
            WorkSessionTests.Refill(school);
            school.Gauges.Set(GaugeType.Stamina, 20);
            Assert.That(school.BeginSlot().ForcedRestAvailable, Is.True);
            school.BeginForcedRestAccrual();
            int days = GameCalendar.DaysIn(school.SlotInYear);
            for (var day = 0; day < days; day++)
            {
                school.AccrueDay(day, days);
            }

            school.Gauges.Set(GaugeType.Mental, WorkRules.BurnoutMental - 1);
            school.Gauges.Set(GaugeType.Stamina, 100);
            school.CompleteAccrual();
        }

        [Test]
        public void ForcedRestCountsBurnout()
        {
            (SchoolLifeSession school, WorkSession work) = Begun();
            TiredSlots(school, 1);
            EndForcedRest(school);
            Assert.That(work.BurnoutStreak, Is.EqualTo(2));
        }

        [Test]
        public void SecondBurnout()
        {
            (SchoolLifeSession school, WorkSession work) = Begun();
            TiredSlots(school, WorkRules.BurnoutSlots);
            Assert.That(school.BeginSlot().IsHospital, Is.True);
            school.ConfirmHospital();
            for (var i = 1; i < WorkRules.BurnoutSlots; i++)
            {
                TiredSlots(school, 1);
                Assert.That(work.BurnoutStreak, Is.EqualTo(i));
            }

            TiredSlots(school, 1);
            Assert.That(work.PendingLeave, Is.EqualTo(LeaveCause.Burnout));
            Assert.That(school.HospitalPending, Is.True);
        }

        [Test]
        public void SchoolSlotsDontCount()
        {
            SchoolLifeSession school = WorkSessionTests.FinishedJobPrep(_rules);
            school.Gauges.Set(GaugeType.Mental, 10);
            var work = new WorkSession(school, WorkSessionTests.Start(), new LoanLedger());
            work.Begin();
            Assert.That(work.BurnoutStreak, Is.EqualTo(0));
            Assert.That(work.Burnout, Is.EqualTo(BurnoutStage.Normal));
            Assert.That(work.PendingLeave, Is.EqualTo(LeaveCause.None));
        }

        [Test]
        public void DetachStopsCounting()
        {
            (SchoolLifeSession school, WorkSession work) = Begun();
            TiredSlots(school, 1);
            work.Detach();
            TiredSlots(school, 1);
            Assert.That(work.BurnoutStreak, Is.EqualTo(1));
        }
    }
}
