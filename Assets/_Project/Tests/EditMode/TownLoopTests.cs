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
                    Assert.That(Wait(TownLoop.SlotSeconds + 1f), Is.True);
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
            Assert.That(Wait(TownLoop.SlotSeconds + 1f), Is.True);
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
            Assert.That(Wait(TownLoop.SlotSeconds - 0.5f), Is.False);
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
            int money = _session.Money;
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
            Assert.That(Wait(TownLoop.SlotSeconds + 1f), Is.True);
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
        public void ClockRunsFromMorningToBedtimeAcrossTheYear()
        {
            Assert.That(_loop.Begin(), Is.EqualTo(SlotKind.Choice));
            Assert.That(_loop.ClockMinutes, Is.EqualTo(GameClock.WakeMinutes));
            _session.Choose(_loop.Slot.Affordable[0]);
            _loop.Finish(Place.School);
            Assert.That(_loop.ClockMinutes, Is.EqualTo(11 * 60));
            _loop.Begin();
            _loop.Arrive();
            Wait(TownLoop.SlotSeconds / 2f);
            Assert.That(_loop.ClockMinutes, Is.InRange(12 * 60 + 55, 13 * 60 + 5));
            Wait(TownLoop.SlotSeconds);
            FinishPlaceSlot(Place.School);
            Assert.That(_session.IsYearComplete, Is.True);
            Assert.That(_loop.ClockMinutes, Is.EqualTo(GameClock.DayEndMinutes));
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
        public void GoingToBedSendsHomeAndDropsTheQueue()
        {
            StartPlaceSlot(Place.Playground);
            _loop.Tap(Place.Academy);
            _loop.GoToBed();
            Assert.That(_loop.Queued, Is.Null);
            Assert.That(_loop.Place, Is.EqualTo(Place.Home));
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
            Assert.That(_loop.Pick.cost.money, Is.LessThanOrEqualTo(_session.Money));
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
            Assert.That(Wait(TownLoop.SlotSeconds + 1f), Is.True);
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
            Wait(TownLoop.SlotSeconds + 1f);
            Assert.That(_session.History[_session.History.Count - 1].Label, Is.EqualTo("강제 휴식"));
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
