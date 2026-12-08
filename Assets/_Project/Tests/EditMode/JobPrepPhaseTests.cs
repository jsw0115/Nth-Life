using System;
using System.Collections.Generic;
using NUnit.Framework;
using NthLife.Core;
using NthLife.DataModels;
using NthLife.Gauges;
using NthLife.Life;

namespace NthLife.Tests
{
    /// <summary>
    /// 취준 단계 칸 진행: SchoolLifeSession의 jobprep 단계와 대학 쪽 경계 (취업 구현 계획 Task 2, R4·R7·R15·R20).
    /// </summary>
    public sealed class JobPrepPhaseTests
    {
        private const string SuitId = "choice_job_suit";

        // 고교·대학 보기(모두 같은 효과)에 실제 취준 보기를 더한 표예요.
        private static ChoiceTable Table(GaugeValues effects)
        {
            ChoiceTable table = TestTables.Uniform(0, effects);
            var all = new List<ChoiceData>(table.choices);
            all.AddRange(Array.FindAll(TestData.Choices().choices, choice => choice.stage == "jobprep"));
            table.choices = all.ToArray();
            return table;
        }

        private static SchoolLifeSession NewSession(IRandom random = null, string schoolId = TestData.GeneralHigh,
            GaugeValues effects = null)
        {
            GaugeValues values = effects ?? new GaugeValues { stamina = 5, mental = 5, health = 5 };
            var session = new SchoolLifeSession(Table(values), TestData.Schools(), TestData.Rules(),
                random ?? new FakeRandom());
            session.Start(4, "male", schoolId);
            return session;
        }

        private static void PlaySlots(SchoolLifeSession session, int count)
        {
            for (var i = 0; i < count; i++)
            {
                session.Choose(session.BeginSlot().Affordable[0]);
            }
        }

        private static SchoolLifeSession FinishHighSchool(IRandom random = null)
        {
            SchoolLifeSession session = NewSession(random);
            PlaySlots(session, 3 * GameCalendar.SlotsPerYear);
            return session;
        }

        private static SchoolLifeSession GraduateUniversity()
        {
            SchoolLifeSession session = FinishHighSchool();
            session.BeginUniversity(4);
            PlaySlots(session, 4 * GameCalendar.SlotsPerYear);
            return session;
        }

        private static void RunMilitaryYear(SchoolLifeSession session)
        {
            new SpanLoop(session, EffectPlan.Of(0)).RunToEnd();
        }

        [Test]
        public void AddJobPrepYearNeedsFinishedLife()
        {
            SchoolLifeSession mid = NewSession();
            PlaySlots(mid, 2 * GameCalendar.SlotsPerYear - 1);
            Assert.Throws<InvalidOperationException>(() => mid.AddJobPrepYear());

            SchoolLifeSession early = NewSession();
            PlaySlots(early, 3 * GameCalendar.SlotsPerYear - 1);
            early.Gauges.Set(GaugeType.Stamina, -100);
            early.Gauges.Set(GaugeType.Mental, -100);
            PlaySlots(early, 1);
            Assert.That(early.IsEarlyEnded, Is.True);
            Assert.That(early.IsSchoolLifeComplete, Is.True);
            Assert.Throws<InvalidOperationException>(() => early.AddJobPrepYear());
        }

        [Test]
        public void JobPrepYearAddsOneYearOfSlots()
        {
            SchoolLifeSession session = GraduateUniversity();
            Assert.That(session.IsSchoolLifeComplete, Is.True);
            session.AddJobPrepYear();
            Assert.That(session.Stage, Is.EqualTo("jobprep"));
            Assert.That(session.IsJobPrepPhase, Is.True);
            Assert.That(session.JobPrepYears, Is.EqualTo(1));
            Assert.That(session.IsSchoolLifeComplete, Is.False);
            PlaySlots(session, GameCalendar.SlotsPerYear);
            Assert.That(session.IsSchoolLifeComplete, Is.True);
            Assert.That(session.SlotsDone, Is.EqualTo(8 * GameCalendar.SlotsPerYear));
            session.AddJobPrepYear();
            Assert.That(session.IsSchoolLifeComplete, Is.False);
            PlaySlots(session, GameCalendar.SlotsPerYear);
            Assert.That(session.IsSchoolLifeComplete, Is.True);
        }

        [Test]
        public void JobPrepYearCannotStartDuringSpan()
        {
            SchoolLifeSession session = FinishHighSchool();
            var span = new SpanLoop(session, EffectPlan.Of(0));
            Assert.Throws<InvalidOperationException>(() => session.AddJobPrepYear());
            span.RunToEnd();
            Assert.DoesNotThrow(() => session.AddJobPrepYear());
        }

        [Test]
        public void HighSchoolGraduateCanPrepWithoutUniversity()
        {
            SchoolLifeSession session = FinishHighSchool();
            Assert.That(session.UniversityComplete, Is.False);
            session.AddJobPrepYear();
            Assert.That(session.Stage, Is.EqualTo("jobprep"));
            Assert.That(session.UniversityComplete, Is.False);
            Assert.That(session.UniversityEndSlot, Is.EqualTo(3 * GameCalendar.SlotsPerYear));
            PlaySlots(session, GameCalendar.SlotsPerYear);
            Assert.That(session.IsSchoolLifeComplete, Is.True);
        }

        [Test]
        public void UniversityComplete_FollowsUniversityEndSlot()
        {
            SchoolLifeSession session = FinishHighSchool();
            session.BeginUniversity(4);
            Assert.That(session.UniversityEndSlot, Is.EqualTo(7 * GameCalendar.SlotsPerYear));
            Assert.That(session.UniversityComplete, Is.False);
            PlaySlots(session, 4 * GameCalendar.SlotsPerYear);
            Assert.That(session.UniversityComplete, Is.True);
            session.AddJobPrepYear();
            Assert.That(session.UniversityComplete, Is.True);
        }

        [Test]
        public void RetakeAndUniversityAreBlockedAfterJobPrep()
        {
            SchoolLifeSession session = FinishHighSchool();
            session.AddJobPrepYear();
            PlaySlots(session, GameCalendar.SlotsPerYear);
            Assert.Throws<InvalidOperationException>(() => session.AddRetakeYear());
            Assert.Throws<InvalidOperationException>(() => session.BeginUniversity(4));
        }

        [Test]
        public void GraduationStaysTrueDuringJobPrep()
        {
            var random = new FakeRandom(0.1, 0.2);
            SchoolLifeSession school = FinishHighSchool();
            var admission = new AdmissionSession(school, TestData.Schools(), TestData.Universities(),
                new FakeRandom(0.5, 0.5, 0.5, 0.5, 0.0));
            admission.ChooseTrack("science");
            admission.ContinueToPath();
            MajorOption option = admission.MajorOptions()[0];
            admission.Apply(option.Universities[0].id, option.Major.id);
            var univ = new UniversitySession(school, admission, TestData.Universities(), random);
            univ.Begin();
            PlaySlots(school, 4 * GameCalendar.SlotsPerYear);
            Assert.That(univ.IsGraduated, Is.True);

            school.AddJobPrepYear();
            Assert.That(school.IsSchoolLifeComplete, Is.False);
            Assert.That(univ.IsGraduated, Is.True);
            Assert.That(univ.NextStep(), Is.EqualTo(CampusStep.None));
            Assert.That(univ.RollFamily(), Is.EqualTo(FamilyEvent.None));
            Assert.That(random.NextDouble(), Is.EqualTo(0.1));
        }

        [Test]
        public void AgeCountsJobPrepAndLeave()
        {
            SchoolLifeSession session = FinishHighSchool();
            Assert.That(session.Age, Is.EqualTo(20));
            session.AddJobPrepYear();
            PlaySlots(session, GameCalendar.SlotsPerYear);
            Assert.That(session.Age, Is.EqualTo(21));
            RunMilitaryYear(session);
            Assert.That(session.LeaveYears, Is.EqualTo(1));
            Assert.That(session.Age, Is.EqualTo(22));
        }

        [Test]
        public void ChoiceCompletedFiresOnce()
        {
            SchoolLifeSession session = FinishHighSchool();
            session.AddJobPrepYear();
            var fired = new List<ChoiceData>();
            session.ChoiceCompleted += fired.Add;

            SlotStart slot = session.BeginSlot();
            ChoiceData pick = slot.Affordable[0];
            session.BeginAccrual(pick);
            int days = session.DaysInCurrentSlot;
            for (var day = 0; day < days; day++)
            {
                session.AccrueDay(day, days);
            }

            Assert.That(fired, Is.Empty);
            session.CompleteAccrual();
            Assert.That(fired.Count, Is.EqualTo(1));
            Assert.That(fired[0], Is.SameAs(pick));
        }

        [Test]
        public void ChoiceCompletedSkipsForcedRest()
        {
            SchoolLifeSession session = FinishHighSchool();
            session.AddJobPrepYear();
            var fired = new List<ChoiceData>();
            session.ChoiceCompleted += fired.Add;
            session.Gauges.Set(GaugeType.Mental, 10);
            Assert.That(session.BeginSlot().ForcedRestAvailable, Is.True);
            session.ChooseForcedRest();
            Assert.That(fired, Is.Empty);
        }

        [Test]
        public void ChoiceCompletedFiresForFallback()
        {
            SchoolLifeSession session = FinishHighSchool();
            session.AddJobPrepYear();
            var fired = new List<ChoiceData>();
            session.ChoiceCompleted += fired.Add;
            session.BeginSlot();
            session.AddMoney(-session.Money);
            ChoiceData pick = session.PickForPlace(Place.Outing);
            Assert.That(pick.id, Is.EqualTo(Places.FallbackId));
            session.ChooseAtPlace(Place.Outing, pick);
            Assert.That(fired.Count, Is.EqualTo(1));
            Assert.That(fired[0].id, Is.EqualTo(Places.FallbackId));
        }

        [Test]
        public void FilterHidesChoices()
        {
            SchoolLifeSession open = FinishHighSchool(new FakeRandom(0.0));
            open.AddJobPrepYear();
            open.BeginSlot();
            open.AddMoney(10000000);
            Assert.That(open.PickForPlace(Place.Outing).id, Is.EqualTo(SuitId)); // 거르기 전에는 정장이 나와요

            var rolls = new List<double>();
            for (var i = 0; i < 20; i++)
            {
                rolls.Add(i / 20.0);
            }

            SchoolLifeSession session = FinishHighSchool(new FakeRandom(rolls.ToArray()));
            session.AddJobPrepYear();
            session.SetChoiceFilter(choice => choice.id != SuitId);
            SlotStart slot = session.BeginSlot();
            session.AddMoney(10000000);
            for (var i = 0; i < 20; i++)
            {
                Assert.That(session.PickForPlace(Place.Outing).id, Is.Not.EqualTo(SuitId));
            }

            Assert.That(slot.Options.Count, Is.LessThanOrEqualTo(2));
            Assert.That(slot.Options.ConvertAll(choice => choice.category), Is.EqualTo(new[] { "study", "play" }));
        }

        [Test]
        public void NullFilterAllowsEverythingAndStartClearsIt()
        {
            SchoolLifeSession session = FinishHighSchool(new FakeRandom(0.0, 0.0, 0.0));
            session.AddJobPrepYear();
            session.SetChoiceFilter(choice => false);
            session.SetChoiceFilter(null);
            session.BeginSlot();
            session.AddMoney(10000000);
            Assert.That(session.PickForPlace(Place.Outing).id, Is.EqualTo(SuitId));

            session.SetChoiceFilter(choice => choice.id != SuitId);
            session.Start(4, "male", TestData.GeneralHigh);
            PlaySlots(session, 3 * GameCalendar.SlotsPerYear);
            session.AddJobPrepYear();
            session.BeginSlot();
            session.AddMoney(10000000);
            Assert.That(session.PickForPlace(Place.Outing).id, Is.EqualTo(SuitId));
        }

        [Test]
        public void TechnicalRecordedAtGraduation()
        {
            SchoolLifeSession session = NewSession(null, "school_vocational_high",
                new GaugeValues { technical = 3, stamina = 5, mental = 5, health = 5 });
            Assert.That(session.TechnicalAtGraduation, Is.EqualTo(-1));
            PlaySlots(session, 3 * GameCalendar.SlotsPerYear - 1);
            Assert.That(session.TechnicalAtGraduation, Is.EqualTo(-1));
            PlaySlots(session, 1);
            int atGraduation = session.Gauges.Get(GaugeType.Technical);
            Assert.That(session.TechnicalAtGraduation, Is.EqualTo(atGraduation));

            session.AddRetakeYear();
            PlaySlots(session, GameCalendar.SlotsPerYear);
            Assert.That(session.Gauges.Get(GaugeType.Technical), Is.Not.EqualTo(atGraduation));
            Assert.That(session.TechnicalAtGraduation, Is.EqualTo(atGraduation));
        }
    }
}
