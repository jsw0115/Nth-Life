using System;
using NUnit.Framework;
using NthLife.Core;
using NthLife.DataModels;
using NthLife.Gauges;
using NthLife.Life;

namespace NthLife.Tests
{
    /// <summary>
    /// 직장 단계: SchoolLifeSession의 work 단계와 TownLoop의 칸 종류 (직장 뼈대 설계 3-8, 결정 336·337).
    /// </summary>
    public sealed class WorkPhaseTests
    {
        private PrototypeRulesData _rules;

        [SetUp]
        public void SetUp() => _rules = TestData.Rules();

        private SchoolLifeSession NewSession()
        {
            var session = new SchoolLifeSession(TestData.Choices(), TestData.Schools(), _rules, new FakeRandom());
            session.Start(4, "male", TestData.GeneralHigh);
            return session;
        }

        private static void PlaySlots(SchoolLifeSession session, int count)
        {
            for (var i = 0; i < count; i++)
            {
                session.Choose(session.BeginSlot().Affordable[0]);
            }
        }

        // 고교 3년을 마치고 취준 한 해까지 끝낸 세션이에요.
        private SchoolLifeSession FinishJobPrepYear()
        {
            SchoolLifeSession session = NewSession();
            PlaySlots(session, 3 * GameCalendar.SlotsPerYear);
            session.AddJobPrepYear();
            PlaySlots(session, GameCalendar.SlotsPerYear);
            return session;
        }

        [Test]
        public void BeginWorkNeedsFinishedJobPrep()
        {
            SchoolLifeSession plain = NewSession();
            PlaySlots(plain, 3 * GameCalendar.SlotsPerYear);
            Assert.Throws<InvalidOperationException>(() => plain.BeginWork());

            SchoolLifeSession mid = NewSession();
            PlaySlots(mid, 3 * GameCalendar.SlotsPerYear);
            mid.AddJobPrepYear();
            PlaySlots(mid, GameCalendar.SlotsPerYear - 1);
            Assert.Throws<InvalidOperationException>(() => mid.BeginWork());

            SchoolLifeSession early = NewSession();
            PlaySlots(early, 3 * GameCalendar.SlotsPerYear);
            early.AddJobPrepYear();
            PlaySlots(early, GameCalendar.SlotsPerYear - 1);
            early.Gauges.Set(GaugeType.Stamina, -100);
            early.Gauges.Set(GaugeType.Mental, -100);
            PlaySlots(early, 1);
            Assert.That(early.IsEarlyEnded, Is.True);
            Assert.Throws<InvalidOperationException>(() => early.BeginWork());
        }

        [Test]
        public void WorkStageComesFirst()
        {
            SchoolLifeSession session = FinishJobPrepYear();
            Assert.That(session.IsSchoolLifeComplete, Is.True);
            session.BeginWork();
            Assert.That(session.Stage, Is.EqualTo("work"));
            Assert.That(session.IsWorkPhase, Is.True);
            Assert.That(session.IsSchoolLifeComplete, Is.False);
            Assert.DoesNotThrow(() => session.BeginSlot());
        }

        [Test]
        public void WorkStartSlotIsWhereWorkBegan()
        {
            SchoolLifeSession session = FinishJobPrepYear();
            Assert.That(session.WorkStartSlot, Is.EqualTo(-1), "직장 전에는 -1이에요");
            int expected = session.SlotsDone;
            session.BeginWork();
            Assert.That(session.WorkStartSlot, Is.EqualTo(expected));
            session.Start(4, "male", TestData.GeneralHigh);
            Assert.That(session.WorkStartSlot, Is.EqualTo(-1), "새 인생에서는 다시 -1이에요");
        }

        [Test]
        public void NoAllowanceAtWork()
        {
            SchoolLifeSession session = FinishJobPrepYear();
            session.BeginWork();
            long before = session.Money;
            session.BeginSlot();
            Assert.That(session.Money, Is.EqualTo(before));
        }

        [Test]
        public void StartResetsWorkStage()
        {
            SchoolLifeSession session = FinishJobPrepYear();
            session.BeginWork();
            session.Start(4, "male", TestData.GeneralHigh);
            Assert.That(session.Stage, Is.EqualTo("high"));
            Assert.That(session.IsWorkPhase, Is.False);
        }

        [Test]
        public void WorkSlotsAreAllPlaceSlots()
        {
            SchoolLifeSession session = FinishJobPrepYear();
            session.BeginWork();
            var loop = new TownLoop(session, _rules);
            Assert.That(loop.Begin(), Is.EqualTo(SlotKind.Place));
        }

        [Test]
        public void WorkHospitalSlotStaysHospital()
        {
            SchoolLifeSession session = FinishJobPrepYear();
            session.BeginWork();
            session.Gauges.Set(GaugeType.Stamina, -100);
            PlaySlots(session, 1);
            var loop = new TownLoop(session, _rules);
            Assert.That(loop.Begin(), Is.EqualTo(SlotKind.Hospital));
        }
    }
}
