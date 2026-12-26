using System.Collections.Generic;
using NUnit.Framework;
using NthLife.DataModels;
using NthLife.Gauges;
using NthLife.Life;

namespace NthLife.Tests
{
    /// <summary>
    /// 마을 방치 진행 규칙이에요 (마을 방치 화면 설계 4장).
    /// </summary>
    public sealed class TownLoopTests
    {
        private PrototypeRulesData _rules;
        private SchoolLifeSession _session;
        private TownLoop _loop;

        [SetUp]
        public void SetUp()
        {
            _rules = TestData.RulesWithoutStartMoney();
            _session = new SchoolLifeSession(TestData.Choices(), TestData.Schools(), _rules, new FakeRandom());
            _session.Start(2, "male", TestData.GeneralHigh);
            _loop = new TownLoop(_session, _rules);
        }

        private void FinishChoiceSlot()
        {
            Assert.That(_loop.Begin(), Is.EqualTo(SlotKind.Choice));
            _session.Choose(_loop.Slot.Affordable[0]);
            _loop.Finish(Place.School);
        }

        private void StartPlaceSlot(Place place)
        {
            FinishChoiceSlot();
            _loop.Tap(place);
            Assert.That(_loop.Begin(), Is.EqualTo(SlotKind.Place));
            _loop.Arrive();
        }

        private bool Wait(float seconds)
        {
            for (float t = 0f; t < seconds; t += TownLoop.MaxStep)
            {
                if (_loop.Tick(TownLoop.MaxStep))
                {
                    return true;
                }
            }

            return false;
        }

        [Test] // 고른 할 일은 다음 장소 칸에서 해요. 못 하는 보기를 골라 두었으면 알아서 골라요 (게시판 1)
        public void ReservedPlanIsDoneInTheNextPlaceSlot()
        {
            _session.AddMoney(10_000_000);
            StartPlaceSlot(Place.Academy);
            _loop.TickDay(); // 하루가 흐른 칸은 지금 고른 것을 바꾸지 않아요
            List<ChoiceData> options = _loop.PlanOptions(Place.Academy);
            Assert.That(options.Count, Is.GreaterThan(1));
            _loop.Reserve(options[options.Count - 1]);
            Assert.That(Wait(_loop.SlotLength + 1f), Is.True);
            Assert.That(_loop.Begin(), Is.EqualTo(SlotKind.Place));
            _loop.Arrive();
            Assert.That(_loop.Pick.id, Is.EqualTo(options[options.Count - 1].id));
            _loop.TickDay();
            _loop.Reserve(new ChoiceData { id = "choice_none" });
            Assert.That(Wait(_loop.SlotLength + 1f), Is.True);
            Assert.That(_loop.Begin(), Is.EqualTo(SlotKind.Place));
            _loop.Arrive();
            Assert.That(_loop.Pick, Is.Not.Null);
        }

        [Test] // 해마다 시작 보기가 달라서, 늘 같은 보기만 나오거나 안 나오지 않아요 (게시판 1, 91차 666)
        public void SchoolPlanOptionsDifferEachYear()
        {
            PrototypeRulesData rules = TestData.Rules(); // 외고 입학금을 낼 형편이 있어요
            var session = new SchoolLifeSession(TestData.Choices(), TestData.Schools(), rules, new FakeRandom());
            session.Start(4, "male", "school_foreign_language_high");
            session.AddMoney(10_000_000);
            var loop = new TownLoop(session, rules);
            var shown = new List<List<string>>();
            foreach (int slot in new[] { 2, 6, 10 })
            {
                PassSlots(session, loop, slot);
                loop.Tap(Place.School);
                shown.Add(loop.PlanOptions(Place.School).ConvertAll(choice => choice.id));
            }

            Assert.That(shown.TrueForAll(ids => ids.Count == 3), Is.True);
            Assert.That(shown.Exists(ids => !ids.Contains("choice_high_reading")), Is.True);
            Assert.That(shown.Exists(ids => ids.Contains("choice_high_coding_club")), Is.True);
        }

        // slot번 칸 앞까지 지나요. 게이지는 입원하지 않게 채워 둬요.
        private static void PassSlots(SchoolLifeSession session, TownLoop loop, int slot)
        {
            while (session.SlotsDone < slot)
            {
                session.Gauges.Set(GaugeType.Stamina, 100);
                session.Gauges.Set(GaugeType.Mental, 100);
                session.Gauges.Set(GaugeType.Health, 100);
                SlotKind kind = loop.Begin();
                if (kind == SlotKind.Choice)
                {
                    session.Choose(loop.Slot.Affordable[0]);
                    loop.Finish(Place.Home);
                    continue;
                }

                loop.Arrive();
                while (!loop.Tick(TownLoop.MaxStep))
                {
                }
            }
        }

        [Test]
        public void ChoiceComesOnceAYear()
        {
            int choices = 0;
            while (!_session.IsSchoolLifeComplete && !_session.IsEarlyEnded)
            {
                SlotKind kind = _loop.Begin();
                if (kind == SlotKind.Hospital)
                {
                    _session.ConfirmHospital();
                    _loop.Finish(Place.Home);
                }
                else if (kind == SlotKind.Choice)
                {
                    choices++;
                    _session.Choose(_loop.Slot.Affordable[0]);
                    _loop.Finish(Place.Home);
                }
                else
                {
                    _loop.Tap(Place.Home);
                    _loop.Arrive();
                    Assert.That(Wait(_loop.SlotLength + 1f), Is.True);
                }
            }

            Assert.That(choices, Is.EqualTo(_rules.years));
        }

        [Test]
        public void HospitalFirstSlotMovesChoiceToNextSlot()
        {
            FinishChoiceSlot();
            FinishPlaceSlot(Place.School);
            _session.Gauges.Set(GaugeType.Stamina, 1);
            FinishPlaceSlot(Place.School);
            Assert.That(_loop.Begin(), Is.EqualTo(SlotKind.Hospital));
            _session.ConfirmHospital();
            _loop.Finish(Place.Home);
            Assert.That(_loop.Begin(), Is.EqualTo(SlotKind.Choice));
        }

        // 위험해서 멈추면 같은 곳을 다시 눌러요.
        private void FinishPlaceSlot(Place place)
        {
            _loop.Tap(place);
            Assert.That(_loop.Begin(), Is.EqualTo(SlotKind.Place));
            _loop.Arrive();
            _loop.Tap(place);
            Assert.That(Wait(_loop.SlotLength + 1f), Is.True);
        }

        [TestCase(Place.Playground, "play")]
        public void PlaceDecidesCategory(Place place, string category)
        {
            StartPlaceSlot(place);
            Assert.That(_loop.Pick.category, Is.EqualTo(category));
            Assert.That(Places.Of(_loop.Pick), Is.EqualTo(place));
        }

        [Test]
        public void SlotFinishesAfterSlotSecondsOnlyWhenArrived()
        {
            FinishChoiceSlot();
            _loop.Tap(Place.Academy);
            _loop.Begin();
            Assert.That(Wait(20f), Is.False);
            _loop.Arrive();
            Assert.That(Wait(_loop.SlotLength - 0.5f), Is.False);
            Assert.That(Wait(1f), Is.True);
            Assert.That(_session.SlotsDone, Is.EqualTo(2));
        }

        [Test]
        public void HugeStepDoesNotFinishSlot()
        {
            StartPlaceSlot(Place.School);
            Assert.That(_loop.Tick(3600f), Is.False);
            Assert.That(_loop.Elapsed, Is.EqualTo(TownLoop.MaxStep));
        }

        [Test]
        public void TappingSamePlaceKeepsTimer()
        {
            StartPlaceSlot(Place.Academy);
            Wait(4f);
            float before = _loop.Elapsed;
            _loop.Tap(Place.Academy);
            Assert.That(_loop.Elapsed, Is.EqualTo(before));
        }

        [Test]
        public void TappingAnotherPlaceDuringASlotOnlyQueuesIt()
        {
            StartPlaceSlot(Place.Playground);
            Wait(4f);
            float before = _loop.Elapsed;
            long money = _session.Money;
            Pick();
            Assert.That(_loop.SlotLocked, Is.True);
            Assert.That(_loop.Tap(Place.Academy), Is.True);
            Assert.That(_loop.Queued, Is.EqualTo(Place.Academy));
            Assert.That(_loop.Place, Is.EqualTo(Place.Playground));
            Assert.That(_loop.Elapsed, Is.EqualTo(before), "진행 중인 칸의 타이머는 그대로예요");
            Assert.That(_loop.Arrived, Is.True);
            Assert.That(_session.Money, Is.EqualTo(money));
        }

        private void Pick()
        {
            Assert.That(_loop.Pick, Is.Not.Null);
        }

        [Test]
        public void QueuedPlaceStartsTheNextPlaceSlotAndTappingAgainClearsIt()
        {
            StartPlaceSlot(Place.School);
            _loop.Tap(Place.Playground);
            _loop.Tap(Place.Playground);
            Assert.That(_loop.Queued, Is.Null, "같은 장소를 다시 누르면 예약이 지워져요");
            _loop.Tap(Place.Academy);
            Assert.That(Wait(_loop.SlotLength + 1f), Is.True);
            Assert.That(_loop.Begin(), Is.EqualTo(SlotKind.Place));
            Assert.That(_loop.Place, Is.EqualTo(Place.Academy));
            Assert.That(_loop.Arrived, Is.False, "예약한 장소로 걸어가요");
            Assert.That(_loop.Queued, Is.Null);
        }

        [Test]
        public void TappingTheCurrentPlaceClearsTheQueue()
        {
            StartPlaceSlot(Place.Playground);
            _loop.Tap(Place.Academy);
            _loop.Tap(Place.Playground);
            Assert.That(_loop.Queued, Is.Null);
        }

        [Test]
        public void DateFollowsTheSlotsAcrossTheYear()
        {
            Assert.That(_loop.Begin(), Is.EqualTo(SlotKind.Choice));
            Assert.That(_loop.DateText, Is.EqualTo("3월 1일"));
            _session.Choose(_loop.Slot.Affordable[0]);
            _loop.Finish(Place.School);
            Assert.That(_loop.DateText, Is.EqualTo("7월 1일"));
            _loop.Begin();
            _loop.Arrive();
            Wait(GameCalendar.DaySeconds * 10f);
            Assert.That(_loop.DateText, Is.EqualTo("7월 11일"));
            Wait(_loop.SlotLength);
            Assert.That(_loop.DateText, Is.EqualTo("9월 1일"));
            FinishPlaceSlot(Place.School);
            Assert.That(_loop.DateText, Is.EqualTo("1월 1일"));
            FinishPlaceSlot(Place.Home); // 고교는 겨울방학에 학교가 쉬어요 (결정 394)
            Assert.That(_session.IsYearComplete, Is.True);
            Assert.That(_loop.DateText, Is.EqualTo("3월 1일"));
        }

        [Test]
        public void SchoolIsClosedInTheSummerVacationSlot()
        {
            FinishChoiceSlot();
            Assert.That(_session.IsVacation(_session.SlotsDone), Is.True);
            Assert.That(_loop.IsClosed(Place.School), Is.True);
            Assert.That(_loop.CanDo(Place.School), Is.False);
            Assert.That(_loop.Tap(Place.School), Is.False, "방학이라 학교는 쉬어요");
            Assert.That(_loop.Place, Is.EqualTo(Place.Home), "고른 곳이 학교여도 방학에는 집으로 가요");
            Assert.That(_loop.CanDo(Place.Playground), Is.True);
        }

        [Test]
        public void SchoolOpensAgainInTheSecondTerm()
        {
            FinishChoiceSlot();
            FinishPlaceSlot(Place.Playground);
            Assert.That(_session.IsVacation(_session.SlotsDone), Is.False);
            Assert.That(_loop.CanDo(Place.School), Is.True);
            Assert.That(_loop.Tap(Place.School), Is.True);
            Assert.That(_loop.Begin(), Is.EqualTo(SlotKind.Place));
            _loop.Arrive();
            Assert.That(_loop.Place, Is.EqualTo(Place.School));
            Assert.That(_loop.Pick.category, Is.EqualTo("study"));
        }

        [Test]
        public void QueuingSchoolDuringVacationSlotIsAllowedForTheSecondTerm()
        {
            StartPlaceSlot(Place.Playground);
            Assert.That(_loop.SlotLocked, Is.True);
            Assert.That(_loop.IsClosed(Place.School), Is.False, "예약하는 칸은 2학기예요");
            Assert.That(_loop.Tap(Place.School), Is.True);
            Assert.That(_loop.Queued, Is.EqualTo(Place.School));
        }

        [Test]
        public void PlaceWithNothingAffordableIsRefused()
        {
            _session.Start(0, "male", TestData.GeneralHigh);
            Assert.That(_session.Money, Is.EqualTo(0));
            Assert.That(_loop.Tap(Place.Outing), Is.False, "돈이 없으면 놀러가기는 못 가요");
            Assert.That(_loop.Tap(Place.Academy), Is.False);
            Assert.That(_loop.Tap(Place.HomeStudy), Is.False);
            Assert.That(_loop.Tap(Place.Home), Is.True, "집에서 쉬기는 늘 할 수 있어요");
            Assert.That(_loop.Tap(Place.Playground), Is.True, "돈 안 드는 놀기는 할 수 있어요");
        }

        [Test]
        public void TapBetweenSlotsMovesOnly()
        {
            FinishChoiceSlot();
            _loop.Tap(Place.Academy);
            Assert.That(_session.SlotsDone, Is.EqualTo(1));
            _loop.Begin();
            _loop.Arrive();
            Assert.That(Places.Of(_loop.Pick), Is.EqualTo(Place.Academy));
        }

        [Test]
        public void NoMoneyPicksFreeChoice()
        {
            _session.Start(0, "male", TestData.GeneralHigh);
            StartPlaceSlot(Place.Academy);
            int cost = SlotWeight.CeilingMoney(_loop.Pick.cost.money, _session.SlotInYear); // 칸 날수 비례 (결정 390)
            Assert.That(cost, Is.LessThanOrEqualTo(_session.Money));
        }

        [Test]
        public void DangerAwayFromHomePausesUntilTap()
        {
            FinishChoiceSlot();
            _session.Gauges.Set(GaugeType.Mental, 20);
            _loop.Tap(Place.Academy);
            _loop.Begin();
            _loop.Arrive();
            Assert.That(_loop.Paused, Is.True);
            Assert.That(Wait(20f), Is.False);
            _loop.Tap(Place.Academy);
            Assert.That(_loop.Paused, Is.False);
            Assert.That(Wait(_loop.SlotLength + 1f), Is.True);
        }

        [Test]
        public void DangerAtHomeAppliesForcedRest()
        {
            FinishChoiceSlot();
            _session.Gauges.Set(GaugeType.Mental, 20);
            _loop.Tap(Place.Home);
            _loop.Begin();
            _loop.Arrive();
            Assert.That(_loop.Paused, Is.False);
            Assert.That(_loop.Resting, Is.True);
            Wait(_loop.SlotLength + 1f);
            Assert.That(_session.History[_session.History.Count - 1].Label, Is.EqualTo("강제 휴식"));
        }

        [Test]
        public void NightKeepsSlotTotal()
        {
            var old = new SchoolLifeSession(TestData.Choices(), TestData.Schools(), _rules, new FakeRandom());
            old.Start(2, "male", TestData.GeneralHigh);
            var oldLoop = new TownLoop(old, _rules);
            oldLoop.Begin();
            old.Choose(oldLoop.Slot.Affordable[0]);
            oldLoop.Finish(Place.School);
            oldLoop.Tap(Place.Academy);
            oldLoop.Begin();
            oldLoop.Arrive();
            StartPlaceSlot(Place.Academy);
            Assert.That(_loop.Pick.id, Is.EqualTo(oldLoop.Pick.id));
            old.ChooseAtPlace(oldLoop.Place, oldLoop.Pick);
            Assert.That(RunCountingNights(), Is.EqualTo(2 * GameCalendar.NightDays - 1), "7월 밤 7일과 8월 밤 6일");
            Assert.That(EffectPlan.Snapshot(_session.Gauges), Is.EqualTo(EffectPlan.Snapshot(old.Gauges)));
            Assert.That(_session.Money, Is.EqualTo(old.Money));
        }

        // 칸이 끝날 때까지 하루씩 흘리고, 칸을 끝내지 않은 밤에 게이지·돈이 그대로인지 보며 그 밤의 수를 세요.
        private int RunCountingNights()
        {
            int nights = 0;
            while (true)
            {
                bool night = _loop.Asleep;
                int[] gauges = EffectPlan.Snapshot(_session.Gauges);
                long money = _session.Money;
                if (_loop.TickDay())
                {
                    return nights;
                }

                if (night)
                {
                    nights++;
                    Assert.That(EffectPlan.Snapshot(_session.Gauges), Is.EqualTo(gauges), "밤에는 게이지가 그대로예요");
                    Assert.That(_session.Money, Is.EqualTo(money), "밤에는 돈이 그대로예요");
                }
            }
        }

        [Test]
        public void SleepChangedFires()
        {
            var changes = new System.Collections.Generic.List<bool>();
            _loop.SleepChanged += changes.Add;
            Assert.That(_loop.Begin(), Is.EqualTo(SlotKind.Choice));
            _loop.StartChosen(_loop.Slot.Affordable[0]);
            _loop.Arrive();
            Assert.That(_loop.ClockMinutes, Is.EqualTo(GameCalendar.WakeMinutes));
            while (!_loop.TickDay())
            {
                Assert.That(_loop.Asleep, Is.EqualTo(GameCalendar.IsNight(GameCalendar.DayOfYear(0, _loop.DayIndex))));
            }

            Assert.That(changes, Is.EqualTo(new[] { true, false, true, false, true, false, true }), "1학기 4달");
            Assert.That(_loop.Asleep, Is.True, "칸 사이에는 아직 자요");
            Assert.That(_loop.ClockMinutes, Is.EqualTo(GameCalendar.BedMinutes), "칸 사이는 앞 칸의 마지막 밤 (게시판 64)");
            _loop.Finish(Place.Home);
            _loop.Begin();
            Assert.That(changes[changes.Count - 1], Is.False, "마지막 아침은 다음 칸 시작");
            Assert.That(_loop.Asleep, Is.False);
        }

        [Test]
        public void WakeSeesTheQueuedPlace()
        {
            StartPlaceSlot(Place.Playground);
            Assert.That(_loop.Tap(Place.Academy), Is.True);
            Assert.That(Wait(_loop.SlotLength + 1f), Is.True);
            Place? seen = null;
            _loop.SleepChanged += asleep => seen = asleep ? seen : _loop.Place;
            _loop.Begin();
            Assert.That(seen, Is.EqualTo(Place.Academy), "깰 때 이미 새 칸의 장소예요");
        }

        [Test]
        public void WakeSeesTheNewSlotPick()
        {
            StartPlaceSlot(Place.Playground);
            Assert.That(Wait(_loop.SlotLength + 1f), Is.True);
            _session.Gauges.Set(GaugeType.Mental, 20); // 경고 아래라 새 칸은 집 밖에서 멈춰요
            ChoiceData seen = null;
            bool paused = false;
            _loop.SleepChanged += asleep =>
            {
                seen = asleep ? seen : _loop.Pick;
                paused = _loop.Paused;
            };
            _loop.Begin();
            Assert.That(seen, Is.Not.Null, "깰 때 새 칸의 보기가 있어요");
            Assert.That(Places.Of(seen), Is.EqualTo(Place.Playground));
            Assert.That(_loop.Paused, Is.True, "새 칸은 멈춰 있어요");
            Assert.That(paused, Is.True, "깰 때 이미 새 칸의 멈춤이에요");
        }

        // float로 시간을 쌓는 반올림 몫 (초). 한 칸 약 100초를 1/60초씩 쌓을 때의 오차보다 넉넉해요.
        private const double FloatSlack = 0.05;

        // 1배속에서 1/60초 틱으로 한 해 4칸을 지나면 날이 365번 지나고, 실제 시간은 한 해 300초(칸마다 마지막 틱이
        // 넘친 몫까지)예요 (결정 385·722, 달력 개편 Task 1에서 미룬 테스트).
        [Test]
        public void RealTimeYearAtOneX()
        {
            const float frame = 1f / 60f;
            int days = 0;
            _loop.DayPassed += _ => days++;
            double real = 0;
            double year = 0;
            for (int slot = 0; slot < GameCalendar.SlotsPerYear; slot++)
            {
                year += GameCalendar.DaysIn(slot) * (double)GameCalendar.DaySeconds;
                real += RunWholeSlot(frame);
            }

            Assert.That(days, Is.EqualTo(GameCalendar.DaysInYear));
            Assert.That(real, Is.InRange(year - FloatSlack, year + GameCalendar.SlotsPerYear * frame + FloatSlack));
        }

        // 다음 칸을 시작해(선택 칸이면 첫 보기) 끝날 때까지 frame초씩 흘리고, 흐른 실제 시간을 돌려줘요. 끝나면 집으로 가요.
        private double RunWholeSlot(float frame)
        {
            foreach (GaugeType type in GaugeTypes.Survival)
            {
                _session.Gauges.Set(type, 100); // 멈추거나 입원하지 않게요
            }

            SlotKind kind = _loop.Begin();
            if (kind == SlotKind.Choice)
            {
                _loop.StartChosen(_loop.Slot.Affordable[0]);
            }

            _loop.Arrive();
            double real = TickUntilDone(frame);
            _loop.Finish(Place.Home);
            return real;
        }

        private double TickUntilDone(float frame)
        {
            double real = 0;
            for (int i = 0; i < 100000; i++)
            {
                real += frame;
                if (_loop.Tick(frame))
                {
                    return real;
                }
            }

            Assert.Fail("칸이 끝나요");
            return real;
        }

        [Test]
        public void ClockFollowsTheDay()
        {
            StartPlaceSlot(Place.Playground);
            int day = 0;
            while (!_loop.Asleep && day < _loop.DaysInSlot)
            {
                Assert.That(_loop.ClockMinutes, Is.InRange(GameCalendar.WakeMinutes, GameCalendar.BedMinutes));
                _loop.TickDay();
                day++;
            }

            Assert.That(day, Is.EqualTo(31 - GameCalendar.NightDays), "7월 1~24일 뒤 25일에 잠들어요");
            Assert.That(_loop.ClockMinutes, Is.GreaterThanOrEqualTo(GameCalendar.BedMinutes));
        }

        [Test]
        public void BigTickPassesEveryDay()
        {
            StartPlaceSlot(Place.Academy);
            var passed = new System.Collections.Generic.List<int>();
            _loop.DayPassed += passed.Add;
            int sleeps = 0;
            _loop.SleepChanged += asleep => sleeps += asleep ? 1 : 0;
            _loop.Speed = 4f;
            int days = _loop.DaysInSlot;
            int ticks = 0;
            while (!_loop.Tick(10f))
            {
                ticks++;
                Assert.That(ticks, Is.LessThan(1000));
            }

            Assert.That(ticks, Is.GreaterThan(days / 2), "한 번에 하루 넘게 지나지만 두 날을 넘지 않아요");
            Assert.That(passed, Is.EqualTo(System.Linq.Enumerable.Range(0, days)), "빠진 날 없이 차례로");
            Assert.That(sleeps, Is.EqualTo(2), "7월·8월에 한 번씩 잠들어요");
        }

        [TestCase("choice_high_art_lesson", "draw")]
        [TestCase("choice_high_gym", "sports")]
        public void AcademyActionFollowsPick(string id, string action)
        {
            ChoiceData pick = System.Array.Find(TestData.Choices().choices, c => c.id == id);
            Assert.That(Places.ActionFor(Place.Academy, pick), Is.EqualTo(action));
        }

        [Test]
        public void FrameKeysFallBackFromTrackToStage()
        {
            Assert.That(
                Characters.CharacterKeys.ActionBases("female", "high", "science", "study"),
                Is.EqualTo(new[] { "female_high_science_study", "female_high_study" }));
            Assert.That(
                Characters.CharacterKeys.ActionBases("male", "middle", null, "walk"),
                Is.EqualTo(new[] { "male_middle_walk" }));
        }
    }
}
