using System;
using NUnit.Framework;
using NthLife.DataModels;
using NthLife.Gauges;
using NthLife.Life;

namespace NthLife.Tests
{
    /// <summary>
    /// 입학 뒤 대학 칸 진행: SchoolLifeSession의 대학 단계 (대학 4년 설계 4-1·5장, 구현 계획 Task 3).
    /// </summary>
    public sealed class UniversityPhaseTests
    {
        private static SchoolLifeSession NewSession(GaugeValues effects, string schoolId = TestData.GeneralHigh)
        {
            var session = new SchoolLifeSession(TestTables.Uniform(0, effects), TestData.Schools(), TestData.Rules(), new FakeRandom());
            session.Start(4, "male", schoolId);
            return session;
        }

        private static void PlaySlots(SchoolLifeSession session, int count)
        {
            for (var i = 0; i < count; i++)
            {
                SlotStart slot = session.BeginSlot();
                session.Choose(slot.Affordable[0]);
            }
        }

        private static SchoolLifeSession FinishHighSchool(string schoolId = TestData.GeneralHigh)
        {
            SchoolLifeSession session = NewSession(new GaugeValues { stamina = 5, mental = 5, health = 5 }, schoolId);
            PlaySlots(session, 3 * GameCalendar.SlotsPerYear);
            return session;
        }

        [Test]
        public void BeginUniversityRequiresFinishedHighSchool()
        {
            SchoolLifeSession session = NewSession(new GaugeValues());
            PlaySlots(session, 3 * GameCalendar.SlotsPerYear - 1);
            Assert.Throws<InvalidOperationException>(() => session.BeginUniversity(4));
        }

        [Test]
        public void BeginUniversityTwiceThrows()
        {
            SchoolLifeSession session = FinishHighSchool();
            session.BeginUniversity(4);
            Assert.Throws<InvalidOperationException>(() => session.BeginUniversity(4));
        }

        [Test]
        public void StageTurnsUniversityAfterBegin()
        {
            SchoolLifeSession session = FinishHighSchool();
            Assert.That(session.Stage, Is.EqualTo("high"));
            Assert.That(session.IsSchoolLifeComplete, Is.True);
            session.BeginUniversity(4);
            Assert.That(session.Stage, Is.EqualTo("university"));
            Assert.That(session.IsUniversityPhase, Is.True);
            Assert.That(session.UniversityYears, Is.EqualTo(4));
            Assert.That(session.IsSchoolLifeComplete, Is.False);
            PlaySlots(session, 4 * GameCalendar.SlotsPerYear);
            Assert.That(session.IsSchoolLifeComplete, Is.True);
            Assert.That(session.SlotsDone, Is.EqualTo(7 * GameCalendar.SlotsPerYear));
        }

        [Test]
        public void UniversityAfterRetakeHasFourYears()
        {
            SchoolLifeSession session = FinishHighSchool();
            session.AddRetakeYear();
            PlaySlots(session, GameCalendar.SlotsPerYear);
            Assert.That(session.IsSchoolLifeComplete, Is.True);
            session.BeginUniversity(4);
            Assert.That(session.IsRetakeYear, Is.False);
            PlaySlots(session, 4 * GameCalendar.SlotsPerYear - 1);
            Assert.That(session.IsSchoolLifeComplete, Is.False);
            PlaySlots(session, 1);
            Assert.That(session.IsSchoolLifeComplete, Is.True);
            Assert.That(session.SlotsDone, Is.EqualTo(8 * GameCalendar.SlotsPerYear));
        }

        [Test]
        public void UniversitySlotsDoNotGrowAbilities()
        {
            SchoolLifeSession session = NewSession(new GaugeValues { math_science = 50 }, "school_science_high");
            PlaySlots(session, 3 * GameCalendar.SlotsPerYear);
            session.Gauges.Set(GaugeType.MathScience, 10);
            session.BeginUniversity(4);
            SlotStart slot = session.BeginSlot();
            session.Choose(slot.Affordable[0]);
            int scaled = new EffectApplier(TestData.Rules()).Scaled(GaugeType.MathScience, 50, session.Tendency);
            // 칸 날수 비례 몫은 앞 칸 나머지에 따라 반올림 값과 1까지 달라요 (결정 390). 상승률이 붙으면 4 이상 커요.
            int expected = SlotWeight.Preview(scaled, 0);
            Assert.That(session.Gauges.Get(GaugeType.MathScience) - 10, Is.InRange(expected - 1, expected + 1));
        }

        [Test]
        public void AddRetakeYearIsBlockedAfterUniversity()
        {
            SchoolLifeSession session = FinishHighSchool();
            session.BeginUniversity(4);
            Assert.Throws<InvalidOperationException>(() => session.AddRetakeYear());
            PlaySlots(session, 4 * GameCalendar.SlotsPerYear);
            Assert.Throws<InvalidOperationException>(() => session.AddRetakeYear());
        }

        [Test]
        public void RaiseMaxLetsStaminaPassHundred()
        {
            SchoolLifeSession session = NewSession(new GaugeValues { stamina = 30, mental = 30, health = 30 });
            PlaySlots(session, 3 * GameCalendar.SlotsPerYear);
            session.BeginUniversity(4);
            session.RaiseMax(GaugeType.Stamina, 10);
            session.Gauges.Set(GaugeType.Stamina, 108);
            PlaySlots(session, 1);
            Assert.That(session.Gauges.Get(GaugeType.Stamina), Is.EqualTo(110));
            Assert.That(session.Gauges.Get(GaugeType.Mental), Is.LessThanOrEqualTo(100));
        }

        [Test]
        public void AddGaugeClampsAtTheCapAndAtZero()
        {
            SchoolLifeSession session = NewSession(new GaugeValues { stamina = 30, mental = 30, health = 30 });
            PlaySlots(session, 3 * GameCalendar.SlotsPerYear);
            session.BeginUniversity(4);
            session.Gauges.Set(GaugeType.Language, 80);
            session.AddGauge(GaugeType.Language, 30);
            Assert.That(session.Gauges.Get(GaugeType.Language), Is.EqualTo(100));
            session.Gauges.Set(GaugeType.Language, 10);
            session.AddGauge(GaugeType.Language, -15);
            Assert.That(session.Gauges.Get(GaugeType.Language), Is.EqualTo(0));
        }

        [Test]
        public void StaminaStaysCappedAtHundredWithoutRaiseMax()
        {
            SchoolLifeSession session = NewSession(new GaugeValues { stamina = 30, mental = 30, health = 30 });
            PlaySlots(session, 3 * GameCalendar.SlotsPerYear);
            session.BeginUniversity(4);
            session.Gauges.Set(GaugeType.Stamina, 108);
            PlaySlots(session, 1);
            Assert.That(session.Gauges.Get(GaugeType.Stamina), Is.EqualTo(100));
        }

        [Test]
        public void AddedChoiceCanBePickedAtPlace()
        {
            SchoolLifeSession session = FinishHighSchool();
            session.BeginUniversity(4);
            session.AddChoice(new ChoiceData
            {
                id = "choice_univ_major_reading", category = "study", stage = "university", title = "전공 공부", weight = 1,
            });
            session.BeginSlot();
            Assert.That(session.PickForPlace(Place.School).id, Is.EqualTo("choice_univ_major_reading"));
        }

        [Test]
        public void MoneyAndLeaveYearsAreAdjustedOnlyThroughMethods()
        {
            SchoolLifeSession session = FinishHighSchool();
            session.BeginUniversity(4);
            long before = session.Money;
            session.AddMoney(13050000);
            session.AddMoney(-3000000);
            Assert.That(session.Money, Is.EqualTo(before + 10050000));
            Assert.That(session.LeaveYears, Is.EqualTo(0));
            session.AddLeaveYear();
            Assert.That(session.LeaveYears, Is.EqualTo(1));
        }
    }
}
