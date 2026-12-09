using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using NthLife.DataModels;
using NthLife.Gauges;
using NthLife.Life;

namespace NthLife.Tests
{
    /// <summary>
    /// 칸 안에서 하루씩 흐르고 효과가 날마다 쌓이는 규칙이에요 (하루 흐름 구현 계획 Task 2).
    /// </summary>
    public sealed class DayAccrualTests
    {
        private PrototypeRulesData _rules;
        private SchoolLifeSession _session;
        private TownLoop _loop;

        [SetUp]
        public void SetUp()
        {
            _rules = TestData.RulesWithoutStartMoney();
            _session = NewSession();
            _loop = new TownLoop(_session, _rules);
        }

        private SchoolLifeSession NewSession()
        {
            var session = new SchoolLifeSession(TestData.Choices(), TestData.Schools(), _rules, new FakeRandom());
            session.Start(2, "male", TestData.GeneralHigh);
            return session;
        }

        [Test]
        public void DailyAccrualEndsWithTheSameTotalsAsTheOldPath()
        {
            SchoolLifeSession old = NewSession();
            SchoolLifeSession daily = NewSession();
            while (!old.IsSchoolLifeComplete && !old.IsEarlyEnded)
            {
                PlayOld(old, old.BeginSlot());
                PlayDaily(daily, daily.BeginSlot());
                AssertSame(old, daily);
            }

            Assert.That(daily.IsSchoolLifeComplete, Is.EqualTo(old.IsSchoolLifeComplete));
        }

        private static void PlayOld(SchoolLifeSession session, SlotStart slot)
        {
            if (slot.IsHospital)
            {
                session.ConfirmHospital();
            }
            else if (slot.ForcedRestAvailable)
            {
                session.ChooseForcedRest();
            }
            else
            {
                session.Choose(slot.Affordable[0]);
            }
        }

        private void PlayDaily(SchoolLifeSession session, SlotStart slot)
        {
            int days = GameCalendar.DaysIn(session.SlotsDone % _rules.slots_per_year);
            if (slot.IsHospital)
            {
                session.BeginHospitalAccrual();
            }
            else if (slot.ForcedRestAvailable)
            {
                session.BeginForcedRestAccrual();
            }
            else
            {
                session.BeginAccrual(slot.Affordable[0]);
            }

            for (int day = 0; day < days; day++)
            {
                session.AccrueDay(day, days);
            }

            session.CompleteAccrual();
        }

        private static void AssertSame(SchoolLifeSession old, SchoolLifeSession daily)
        {
            foreach (GaugeType type in (GaugeType[])Enum.GetValues(typeof(GaugeType)))
            {
                Assert.That(daily.Gauges.Get(type), Is.EqualTo(old.Gauges.Get(type)), type.ToString());
            }

            Assert.That(daily.Money, Is.EqualTo(old.Money));
            Assert.That(daily.SlotsDone, Is.EqualTo(old.SlotsDone));
            Assert.That(daily.IsEarlyEnded, Is.EqualTo(old.IsEarlyEnded));
            Assert.That(daily.Tendency.Score, Is.EqualTo(old.Tendency.Score));
            Assert.That(daily.Tendency.TalentCount, Is.EqualTo(old.Tendency.TalentCount));
            string oldLabel = old.History[old.History.Count - 1].Label;
            Assert.That(daily.History[daily.History.Count - 1].Label, Is.EqualTo(oldLabel));
        }

        [Test]
        public void SummerPlaceSlotAccruesTheWeighedTotalDayByDay()
        {
            var session = new SchoolLifeSession(TestTables.Uniform(0, new GaugeValues { art = 10 }), TestData.Schools(),
                _rules, new FakeRandom());
            session.Start(2, "male", TestData.GeneralHigh);
            var loop = new TownLoop(session, _rules);
            loop.Begin();
            session.Choose(loop.Slot.Affordable.Find(choice => choice.category == "arts"));
            loop.Finish(Place.Home);
            int art = session.Gauges.Get(GaugeType.Art);
            Assert.That(art, Is.EqualTo(10 + 10), "122일 칸은 10 × 122 × 3 / 365 ≈ 10");
            loop.Tap(Place.Academy);
            Assert.That(loop.Begin(), Is.EqualTo(SlotKind.Place));
            loop.Arrive();
            while (!loop.TickDay())
            {
            }

            Assert.That(session.Gauges.Get(GaugeType.Art) - art, Is.EqualTo(5), "62일 칸은 앞 칸 나머지까지 더해 5 (결정 390)");
        }

        [TestCase(3, 122)]
        [TestCase(-6, 122)]
        [TestCase(0, 62)]
        [TestCase(250, 59)]
        [TestCase(-1000000, 62)]
        public void DailySharesAddUpToTheTotalWithoutOvershooting(int total, int days)
        {
            int sum = 0;
            for (int day = 0; day < days; day++)
            {
                int share = EffectPlan.Cumulative(total, day, days) - EffectPlan.Cumulative(total, day - 1, days);
                Assert.That(Math.Sign(share) * Math.Sign(total), Is.GreaterThanOrEqualTo(0), $"{day}일의 몫 부호");
                sum += share;
                Assert.That(Math.Abs(sum), Is.LessThanOrEqualTo(Math.Abs(total)));
            }

            Assert.That(sum, Is.EqualTo(total));
        }

        [Test]
        public void CumulativeShareBeforeTheFirstDayIsZero()
        {
            Assert.That(EffectPlan.Cumulative(10, -1, 5), Is.EqualTo(0));
            Assert.That(EffectPlan.Cumulative(10, 4, 5), Is.EqualTo(10));
        }

        private void FinishChoiceSlot()
        {
            Assert.That(_loop.Begin(), Is.EqualTo(SlotKind.Choice));
            _session.Choose(_loop.Slot.Affordable[0]);
            _loop.Finish(Place.Home);
        }

        private void StartPlaceSlot(Place place)
        {
            FinishChoiceSlot();
            _loop.Tap(place);
            Assert.That(_loop.Begin(), Is.EqualTo(SlotKind.Place));
            _loop.Arrive();
        }

        [Test]
        public void HugeTicksAtHighSpeedPassEveryDayOnceInOrder()
        {
            StartPlaceSlot(Place.Playground);
            var passed = new List<int>();
            _loop.DayPassed += day => passed.Add(day);
            _loop.Speed = DayClock.HighSpeed;
            int days = _loop.DaysInSlot;
            int ticks = 0;
            while (!_loop.Tick(10f))
            {
                ticks++;
                Assert.That(ticks, Is.LessThan(1000));
            }

            Assert.That(passed.Count, Is.EqualTo(days));
            for (int i = 0; i < days; i++)
            {
                Assert.That(passed[i], Is.EqualTo(i));
            }
        }

        [Test]
        public void OneHugeTickAtHighSpeedPassesSeveralDays()
        {
            StartPlaceSlot(Place.Playground);
            var passed = new List<int>();
            _loop.DayPassed += day => passed.Add(day);
            _loop.Speed = DayClock.HighSpeed;
            Assert.That(_loop.Tick(10f), Is.False);
            Assert.That(passed, Is.EqualTo(Enumerable.Range(0, DayClock.DaysPerHighSpeedTick)));
            Assert.That(_loop.DayIndex, Is.EqualTo(DayClock.DaysPerHighSpeedTick));
        }

        [Test]
        public void SlotEndsOnlyAfterEveryDayOfTheSlot()
        {
            StartPlaceSlot(Place.Playground);
            int days = _loop.DaysInSlot;
            Assert.That(days, Is.EqualTo(GameCalendar.DaysIn(1)));
            Assert.That(_loop.SlotLength, Is.EqualTo(GameCalendar.SlotSeconds(1)));
            for (int day = 0; day < days - 1; day++)
            {
                Assert.That(_loop.TickDay(), Is.False);
                Assert.That(_session.SlotsDone, Is.EqualTo(1));
            }

            Assert.That(_loop.DayIndex, Is.EqualTo(days - 1));
            Assert.That(_loop.TickDay(), Is.True);
            Assert.That(_session.SlotsDone, Is.EqualTo(2));
        }

        [Test]
        public void DateTextFollowsTheDays()
        {
            StartPlaceSlot(Place.Playground);
            Assert.That(_loop.DateText, Is.EqualTo("7월 1일"));
            _loop.TickDay();
            Assert.That(_loop.DateText, Is.EqualTo("7월 2일"));
        }

        [Test]
        public void GaugesMoveDuringTheSlot()
        {
            StartPlaceSlot(Place.Playground);
            long money = _session.Money;
            int[] before = Values(_session.Gauges);
            for (int day = 0; day < _loop.DaysInSlot / 2; day++)
            {
                _loop.TickDay();
            }

            bool moved = _session.Money != money;
            int[] after = Values(_session.Gauges);
            for (int i = 0; i < after.Length; i++)
            {
                moved |= after[i] != before[i];
            }

            Assert.That(moved, Is.True, "칸 도중에도 게이지나 돈이 조금씩 바뀌어요");
            Assert.That(_session.SlotsDone, Is.EqualTo(1));
        }

        private static int[] Values(GaugeSet gauges)
        {
            var types = (GaugeType[])Enum.GetValues(typeof(GaugeType));
            var values = new int[types.Length];
            for (int i = 0; i < types.Length; i++)
            {
                values[i] = gauges.Get(types[i]);
            }

            return values;
        }

        [Test]
        public void PausedLoopPassesNoDays()
        {
            FinishChoiceSlot();
            _session.Gauges.Set(GaugeType.Mental, 20);
            _loop.Tap(Place.Academy);
            _loop.Begin();
            _loop.Arrive();
            Assert.That(_loop.Paused, Is.True);
            var passed = new List<int>();
            _loop.DayPassed += day => passed.Add(day);
            for (int i = 0; i < 100; i++)
            {
                Assert.That(_loop.TickDay(), Is.False);
            }

            Assert.That(passed, Is.Empty);
            Assert.That(_loop.DayIndex, Is.EqualTo(0));
        }

        [Test]
        public void ChosenSlotPassesItsDaysBeforeFinishing()
        {
            Assert.That(_loop.Begin(), Is.EqualTo(SlotKind.Choice));
            ChoiceData choice = _loop.Slot.Affordable[0];
            _loop.StartChosen(choice);
            Assert.That(_session.SlotsDone, Is.EqualTo(0), "고른 뒤 곧바로 칸이 끝나지 않아요");
            Assert.That(_loop.Place, Is.EqualTo(Places.Of(choice)));
            Assert.That(_loop.Pick, Is.SameAs(choice));
            Assert.That(_loop.SlotLocked, Is.True);
            _loop.Arrive();
            int days = _loop.DaysInSlot;
            Assert.That(days, Is.EqualTo(GameCalendar.DaysIn(0)));
            int ticks = 0;
            while (!_loop.TickDay())
            {
                ticks++;
            }

            Assert.That(ticks, Is.EqualTo(days - 1));
            Assert.That(_session.SlotsDone, Is.EqualTo(1));
            Assert.That(_session.History[0].Label, Is.EqualTo(choice.title));
            Assert.That(_loop.Slot, Is.Null);
        }

        [Test]
        public void ChosenSlotEndsWithTheSameTotalsAsChoose()
        {
            SchoolLifeSession old = NewSession();
            var oldLoop = new TownLoop(old, _rules);
            oldLoop.Begin();
            old.Choose(oldLoop.Slot.Affordable[0]);
            _loop.Begin();
            _loop.StartChosen(_loop.Slot.Affordable[0]);
            _loop.Arrive();
            while (!_loop.TickDay())
            {
            }

            AssertSame(old, _session);
        }

        [Test]
        public void HospitalSlotPassesItsDaysAtHome()
        {
            _session.Gauges.Set(GaugeType.Stamina, -100);
            FinishChoiceSlot();
            Assert.That(_session.SlotsDone, Is.EqualTo(1));
            Assert.That(_loop.Begin(), Is.EqualTo(SlotKind.Hospital));
            _loop.StartHospital();
            Assert.That(_loop.Place, Is.EqualTo(Place.Home));
            Assert.That(_loop.Pick, Is.Null, "입원 칸은 보기가 없어서 쉬는 모습이에요");
            Assert.That(_session.SlotsDone, Is.EqualTo(1));
            _loop.Arrive();
            Assert.That(_loop.Pick, Is.Null);
            while (!_loop.TickDay())
            {
            }

            Assert.That(_session.SlotsDone, Is.EqualTo(2));
            Assert.That(_session.History[1].Label, Is.EqualTo("입원"));
        }

        [Test]
        public void ForcedRestPickedInTheChoiceSlotPassesItsDaysAtHome()
        {
            _session.Gauges.Set(GaugeType.Mental, 20);
            Assert.That(_loop.Begin(), Is.EqualTo(SlotKind.Choice));
            Assert.That(_loop.Slot.ForcedRestAvailable, Is.True);
            _loop.StartForcedRest();
            Assert.That(_loop.Place, Is.EqualTo(Place.Home));
            Assert.That(_loop.Pick, Is.Null, "강제 휴식은 보기가 없어서 쉬는 모습이에요");
            Assert.That(_session.SlotsDone, Is.EqualTo(0));
            _loop.Arrive();
            Assert.That(_loop.Pick, Is.Null);
            while (!_loop.TickDay())
            {
            }

            Assert.That(_session.History[0].Label, Is.EqualTo("강제 휴식"));
        }

        [Test]
        public void DateValuesStartOverBetweenSlots()
        {
            StartPlaceSlot(Place.Playground);
            while (!_loop.TickDay())
            {
            }

            Assert.That(_loop.DayIndex, Is.EqualTo(0));
            Assert.That(_loop.Elapsed, Is.EqualTo(0f));
            Assert.That(_loop.DateText, Is.EqualTo("9월 1일"), "칸 사이에는 다음 칸의 첫날이에요");
        }

        [Test]
        public void AccrualRefusesADifferentDayCount()
        {
            SlotStart slot = _session.BeginSlot();
            _session.BeginAccrual(slot.Affordable[0]);
            _session.AccrueDay(0, 122);
            Assert.Throws<ArgumentException>(() => _session.AccrueDay(1, 62));
            Assert.Throws<ArgumentException>(() => _session.AccrueDay(0, 62));
            _session.AccrueDay(1, 122);
        }

        [Test]
        public void PlaceSlotThroughTheLoopEndsLikeChooseAtPlace()
        {
            SchoolLifeSession old = NewSession();
            var oldLoop = new TownLoop(old, _rules);
            StartPlaceSlotOn(oldLoop, old);
            StartPlaceSlot(Place.Playground);
            Assert.That(_loop.Pick.id, Is.EqualTo(oldLoop.Pick.id));
            old.ChooseAtPlace(oldLoop.Place, oldLoop.Pick);
            while (!_loop.TickDay())
            {
            }

            AssertSame(old, _session);
        }

        private static void StartPlaceSlotOn(TownLoop loop, SchoolLifeSession session)
        {
            loop.Begin();
            session.Choose(loop.Slot.Affordable[0]);
            loop.Finish(Place.Home);
            loop.Tap(Place.Playground);
            loop.Begin();
            loop.Arrive();
        }

        [Test]
        public void NegativeSecondsAreIgnored()
        {
            StartPlaceSlot(Place.Playground);
            Assert.That(_loop.Tick(-10f), Is.False);
            Assert.That(_loop.Elapsed, Is.EqualTo(0f));
            _loop.TickDay();
            Assert.That(_loop.DayIndex, Is.EqualTo(1));
        }

        [Test]
        public void ChoosingTwiceInOneSlotIsRefused()
        {
            SlotStart slot = _session.BeginSlot();
            _session.BeginAccrual(slot.Affordable[0]);
            Assert.Throws<InvalidOperationException>(() => _session.BeginAccrual(slot.Affordable[0]));
            Assert.Throws<InvalidOperationException>(() => _session.Choose(slot.Affordable[0]));
        }
    }
}
