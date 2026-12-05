using System.Linq;
using NUnit.Framework;
using NthLife.DataModels;
using NthLife.Gauges;
using NthLife.Life;

namespace NthLife.Tests
{
    /// <summary>
    /// 방학 칸에는 학교가 쉬어서(결정 312) 학교에 있던 캐릭터도 집으로 돌아가요. 칸이 이어져 흘러도(하루 흐름)
    /// 방학 62일을 학교에서 지내지 않아요.
    /// </summary>
    public sealed class VacationPlaceTests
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
            _loop = new TownLoop(_session, _rules, new FakeRandom());
        }

        [Test]
        public void VacationSlotAfterASchoolChoiceGoesHome()
        {
            RunSchoolChoice();
            Assert.That(_loop.Begin(), Is.EqualTo(SlotKind.Place));
            Assert.That(_session.IsVacation(_session.SlotsDone), Is.True);
            Assert.That(_loop.Place, Is.EqualTo(Place.Home), "방학에는 학교에서 집으로 가요");
            Assert.That(_loop.Arrived, Is.False, "집까지 걸어가요");
        }

        [Test]
        public void VacationDaysAllPassAtHomeWithoutBubbles()
        {
            RunSchoolChoice();
            _loop.Begin();
            _loop.Arrive();
            int days = 0;
            _loop.DayPassed += _ => days++;
            while (!_loop.Tick(GameCalendar.DaySeconds))
            {
                Assert.That(_loop.Place, Is.EqualTo(Place.Home));
                Assert.That(_loop.Bubble, Is.Null, "방학에는 수업 말풍선이 없어요");
            }

            Assert.That(days, Is.EqualTo(GameCalendar.DaysIn(SchoolLifeSession.VacationSlotInYear)));
        }

        [Test]
        public void QueuedPlaceStillWinsInTheVacation()
        {
            Assert.That(_loop.Begin(), Is.EqualTo(SlotKind.Choice));
            _loop.StartChosen(SchoolChoice());
            Assert.That(_loop.Tap(Place.Playground), Is.True);
            Assert.That(_loop.Queued, Is.EqualTo(Place.Playground));
            FinishSlot();
            _loop.Begin();
            Assert.That(_loop.Place, Is.EqualTo(Place.Playground));
        }

        [Test]
        public void SchoolChoiceInAVacationSlotStartsAtHome()
        {
            RunSchoolChoice();
            for (int i = 1; i < _rules.slots_per_year; i++)
            {
                _loop.Begin();
                if (i == _rules.slots_per_year - 1)
                {
                    _session.Gauges.Set(GaugeType.Stamina, -100); // 해 끝에 위험하면 다음 칸이 입원이에요
                }

                FinishSlot();
            }

            Assert.That(_loop.Begin(), Is.EqualTo(SlotKind.Hospital), "입원하면 다음 해 선택 칸이 방학으로 밀려요");
            _loop.StartHospital();
            FinishSlot();
            _session.Gauges.Set(GaugeType.Stamina, 80);
            Assert.That(_loop.Begin(), Is.EqualTo(SlotKind.Choice));
            Assert.That(_session.IsVacation(_session.SlotsDone), Is.True);
            ChoiceData school = SchoolChoice();
            _loop.StartChosen(school);
            Assert.That(_loop.Place, Is.EqualTo(Place.Home), "방학에는 학교 보기도 집에서 해요");
            Assert.That(_loop.Pick, Is.SameAs(school));
        }

        [Test]
        public void SecondTermPlaceSlotAtSchoolStaysAtSchool()
        {
            RunSchoolChoice();
            _loop.Begin();
            _loop.Arrive();
            Assert.That(_loop.Tap(Place.School), Is.True, "2학기 학교를 예약해요");
            FinishSlot();
            Assert.That(_loop.Begin(), Is.EqualTo(SlotKind.Place));
            Assert.That(_loop.Place, Is.EqualTo(Place.School));
        }

        // 1학기 선택 칸에서 학교에서 하는 보기를 골라 칸 끝까지 흘려요. 캐릭터는 학교에 남아 있어요.
        private void RunSchoolChoice()
        {
            Assert.That(_loop.Begin(), Is.EqualTo(SlotKind.Choice));
            _loop.StartChosen(SchoolChoice());
            FinishSlot();
            Assert.That(_loop.Place, Is.EqualTo(Place.School));
        }

        private ChoiceData SchoolChoice()
        {
            ChoiceData choice = _loop.Slot.Affordable.FirstOrDefault(c => Places.Of(c) == Place.School);
            Assert.That(choice, Is.Not.Null, "학교에서 하는 보기가 있어야 해요");
            return choice;
        }

        private void FinishSlot()
        {
            _loop.Arrive();
            while (!_loop.Tick(TownLoop.MaxStep))
            {
            }
        }
    }
}
