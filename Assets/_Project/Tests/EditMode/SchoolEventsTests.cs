using System.Collections.Generic;
using System.Linq;
using NthLife.Core;
using NthLife.DataModels;
using NthLife.Gauges;
using NthLife.Life;
using NUnit.Framework;

namespace NthLife.Tests
{
    /// <summary>학교 사건과 고3 "수능 공부" 보기예요 (게시판 2, 3-1-1~6, E-06·E-07).</summary>
    public sealed class SchoolEventsTests
    {
        private SchoolEvents _events;

        [SetUp]
        public void Make() => _events = new SchoolEvents(new FakeRandom());

        [Test]
        public void TermPlansTwoEventsAndShowsEachForAWhile()
        {
            SchoolLifeSession school = School(0);
            PassDays(school, 0, 0);
            Assert.That(_events.Shown(1), Is.Null);
            Assert.That(_events.Shown(SchoolEvents.FirstDay).Kind, Is.EqualTo(SchoolEventKind.Class));
            Assert.That(_events.Shown(SchoolEvents.ExamDay).Kind, Is.EqualTo(SchoolEventKind.Exam));
            Assert.That(_events.Missed, Is.Empty);
        }

        [Test]
        public void SecondTermHasTheFestival()
        {
            SchoolLifeSession school = School(2);
            PassDays(school, 0, 0);
            Assert.That(_events.Shown(SchoolEvents.FirstDay).Kind, Is.EqualTo(SchoolEventKind.Festival));
        }

        [Test]
        public void UniversityHasGroupWorkAndExam()
        {
            SchoolLifeSession school = School(12);
            school.BeginUniversity(4);
            PassDays(school, 0, 0);
            Assert.That(_events.Shown(SchoolEvents.FirstDay).Kind, Is.EqualTo(SchoolEventKind.GroupWork));
            Assert.That(_events.Shown(SchoolEvents.ExamDay).Kind, Is.EqualTo(SchoolEventKind.Exam));
        }

        [TestCase(1, SlotKind.Place)]
        [TestCase(0, SlotKind.Hospital)]
        public void NothingInVacationOrHospital(int slot, SlotKind kind)
        {
            SchoolLifeSession school = School(slot);
            PassDays(school, 0, 0, kind);
            Assert.That(_events.ToSave(), Is.Empty);
        }

        [Test]
        public void NothingInARetakeYear()
        {
            SchoolLifeSession school = School(12);
            school.AddRetakeYear();
            PassDays(school, 0, 0);
            Assert.That(_events.ToSave(), Is.Empty);
        }

        [Test]
        public void UnansweredGoesToTheToDoList()
        {
            SchoolLifeSession school = School(0);
            PassDays(school, 0, SchoolEvents.FirstDay + SchoolEvents.ShowDays - 1);
            Assert.That(_events.Missed.Single().Kind, Is.EqualTo(SchoolEventKind.Class));
        }

        [Test] // 말풍선에 밀린 첫 사건이 시험을 덮어도, 시험의 24일은 보이기 시작한 날부터 세요 (게시판 2, 결정 580).
        public void HiddenExamWaitsForTheEarlierEvent()
        {
            _events.Restore(new List<int> { (int)SchoolEventKind.Class, 80, 0, 0, (int)SchoolEventKind.Exam, 90, 0, 0 });
            PassDays(School(0), 80, 103); // 수업이 80~103일에 보여요
            SchoolEvent shown = _events.Shown(104);
            Assert.That((shown.Kind, shown.Day), Is.EqualTo((SchoolEventKind.Exam, 104)));
        }

        [Test]
        public void TermEndFlushesAndYearEndClears()
        {
            SchoolLifeSession school = School(0);
            PassDays(school, 0, 0);
            _events.PassDay(GameCalendar.DaysIn(0) - 1, school, SlotKind.Place);
            Assert.That(_events.Missed.Count, Is.EqualTo(2));

            _events.PassDay(GameCalendar.DaysIn(3) - 1, School(3), SlotKind.Place);
            Assert.That(_events.ToSave(), Is.Empty);
        }

        [Test]
        public void ChoosingGivesTheRewardOnce()
        {
            SchoolLifeSession school = School(0);
            PassDays(school, 0, 0);
            SchoolEvent exam = _events.Shown(SchoolEvents.ExamDay);
            int language = school.Gauges.Get(GaugeType.Language);
            int stamina = school.Gauges.Get(GaugeType.Stamina);

            Assert.That(_events.Choose(exam, 0, school), Is.True);
            Assert.That(school.Gauges.Get(GaugeType.Language), Is.EqualTo(language + 1));
            Assert.That(school.Gauges.Get(GaugeType.Stamina), Is.EqualTo(stamina - 5));
            Assert.That(_events.Shown(SchoolEvents.ExamDay), Is.Null);
            Assert.That(_events.Choose(exam, 0, school), Is.False);
        }

        [Test]
        public void FestivalFoodPaysMoney()
        {
            SchoolLifeSession school = School(2);
            PassDays(school, 0, 0);
            long money = school.Money;
            _events.Choose(_events.Shown(SchoolEvents.FirstDay), 1, school);
            Assert.That(school.Money, Is.EqualTo(money + SchoolEvents.FestivalMoney));
        }

        [Test]
        public void LateRewardIsHalfRoundedUp()
        {
            var late = new SchoolEvent { Kind = SchoolEventKind.Exam, Subject = GaugeType.Language, Missed = true };
            SchoolReward night = SchoolEvents.RewardOf(late, 0);
            Assert.That(night.Ability, Is.EqualTo(GaugeType.Language));
            var onTime = new SchoolEvent { Kind = SchoolEventKind.Exam, Subject = GaugeType.Language };
            Assert.That(night.Stamina, Is.EqualTo(SchoolEvents.RewardOf(onTime, 0).Stamina), "비용은 그대로예요");
            Assert.That(SchoolEvents.RewardOf(late, 1).Mental, Is.EqualTo(2));
            var fair = new SchoolEvent { Kind = SchoolEventKind.Festival, Missed = true };
            Assert.That(SchoolEvents.RewardOf(fair, 1).Money, Is.EqualTo(SchoolEvents.FestivalMoney / 2));
        }

        [Test]
        public void EveryOptionGivesSomething()
        {
            foreach (SchoolEventKind kind in System.Enum.GetValues(typeof(SchoolEventKind)))
            {
                var e = new SchoolEvent { Kind = kind, Subject = GaugeType.Language };
                for (int i = 0; i < SchoolEvents.OptionCount(kind); i++)
                {
                    SchoolReward r = SchoolEvents.RewardOf(e, i);
                    bool gives = r.Ability.HasValue || r.Stamina > 0 || r.Mental > 0 || r.Money > 0;
                    Assert.That(gives, Is.True, kind + " " + i);
                }
            }
        }

        [Test]
        public void SaveRoundTripSkipsBrokenEntries()
        {
            SchoolLifeSession school = School(0);
            PassDays(school, 0, SchoolEvents.FirstDay + SchoolEvents.ShowDays - 1);
            List<int> saved = _events.ToSave();

            var again = new SchoolEvents(new FakeRandom());
            again.Restore(saved);
            Assert.That(again.ToSave(), Is.EqualTo(saved));

            again.Restore(new List<int> { 99, 1, 0, 0, 0, -1, 0, 0, 0, 1, 7, 0, 1 });
            Assert.That(again.ToSave(), Is.Empty);
            again.Restore(null);
            Assert.That(again.ToSave(), Is.Empty);
        }

        [Test]
        public void ThirdYearCardOffersSuneungStudy()
        {
            SchoolLifeSession school = School(8);
            SlotStart slot = school.BeginSlot();
            ChoiceData study = slot.Affordable.Single(c => c.id == ChoiceSystem.SuneungStudyId);
            Assert.That(study.title, Is.EqualTo("수능 공부"));
            Assert.That(school.FindChoice(ChoiceSystem.SuneungStudyId), Is.SameAs(study));
        }

        [TestCase(0)]
        [TestCase(9)]
        [TestCase(10)]
        public void OtherSlotsDoNotOfferSuneungStudy(int slotsDone)
        {
            SchoolLifeSession school = School(slotsDone);
            SlotStart slot = school.BeginSlot();
            Assert.That(slot.Options.Any(c => c.id == ChoiceSystem.SuneungStudyId), Is.False);
            foreach (Place place in new[] { Place.HomeStudy, Place.Academy, Place.School })
            {
                for (int i = 0; i < 30; i++)
                {
                    Assert.That(school.PickForPlace(place).id, Is.Not.EqualTo(ChoiceSystem.SuneungStudyId));
                }
            }
        }

        private void PassDays(SchoolLifeSession school, int from, int to, SlotKind kind = SlotKind.Place)
        {
            for (int day = from; day <= to; day++)
            {
                _events.PassDay(day, school, kind);
            }
        }

        // 일반고에서 그만큼 칸을 끝낸 판이에요.
        private static SchoolLifeSession School(int slotsDone)
        {
            var session = new SchoolLifeSession(
                TestData.Choices(), TestData.Schools(), TestData.Rules(), new SystemRandom(5));
            session.Start(4, "female", TestData.GeneralHigh);
            while (session.SlotsDone < slotsDone)
            {
                SlotStart slot = session.BeginSlot();
                if (slot.IsHospital)
                {
                    session.ConfirmHospital();
                }
                else
                {
                    session.Choose(slot.Affordable[0]);
                }
            }

            return session;
        }
    }
}
