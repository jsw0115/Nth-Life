using System;
using System.Collections.Generic;
using NUnit.Framework;
using NthLife.DataModels;
using NthLife.Gauges;
using NthLife.Life;

namespace NthLife.Tests
{
    /// <summary>
    /// 휴학·병역·어학연수·워킹홀리데이·유학 한 해도 365일을 하루씩 지나요 (하루 흐름 구현 계획 R3, Task 3).
    /// </summary>
    public sealed class SpanTests
    {
        private SchoolLifeSession _school;
        private UniversitySession _univ;

        private void Enroll(string gender)
        {
            var effects = new GaugeValues { stamina = 5, mental = 5, health = 5 };
            _school = new SchoolLifeSession(TestTables.Uniform(0, effects), TestData.Schools(), TestData.Rules(),
                new FakeRandom());
            _school.Start(4, gender, TestData.GeneralHigh);
            for (var i = 0; i < 9; i++)
            {
                _school.Choose(_school.BeginSlot().Affordable[0]);
            }

            var admission = new AdmissionSession(_school, TestData.Schools(), TestData.Universities(),
                new FakeRandom(0.5, 0.5, 0.5, 0.5, 0.0));
            admission.ChooseTrack("science");
            admission.ContinueToPath();
            MajorOption option = admission.MajorOptions()[0];
            admission.Apply(option.Universities[0].id, option.Major.id);
            _univ = new UniversitySession(_school, admission, TestData.Universities(), new FakeRandom());
            _univ.Begin();
            _school.AddMoney(30000000 - _school.Money);
            _school.Gauges.Set(GaugeType.Language, 10);
        }

        private static string GenderFor(LeaveKind kind) => kind == LeaveKind.Military ? "male" : "female";

        [Test]
        public void LeaveYearPassesEveryDayBeforeCounting()
        {
            Enroll("female");
            SpanLoop span = _univ.StartLeave(LeaveKind.PartTimeYear);
            Assert.That(SpanLoop.DaysInSpan, Is.EqualTo(GameCalendar.DaysInYear));
            for (int day = 0; day < SpanLoop.DaysInSpan - 1; day++)
            {
                Assert.That(span.Tick(GameCalendar.DaySeconds), Is.False);
                Assert.That(_school.LeaveYears, Is.EqualTo(0));
                Assert.That(_univ.LeaveCount, Is.EqualTo(0));
            }

            Assert.That(span.DayIndex, Is.EqualTo(SpanLoop.DaysInSpan - 1));
            Assert.That(span.Done, Is.False);
            Assert.That(span.Tick(GameCalendar.DaySeconds), Is.True);
            Assert.That(span.Done, Is.True);
            Assert.That(_school.LeaveYears, Is.EqualTo(1));
            Assert.That(_univ.LeaveCount, Is.EqualTo(1));
            Assert.That(span.Tick(GameCalendar.DaySeconds), Is.False, "끝난 뒤에는 더 지나지 않아요");
        }

        [TestCase(LeaveKind.Military)]
        [TestCase(LeaveKind.LanguageStudy)]
        [TestCase(LeaveKind.WorkingHoliday)]
        [TestCase(LeaveKind.StudyAbroad)]
        [TestCase(LeaveKind.PartTimeYear)]
        public void TickedLeaveEndsLikeTheImmediateLeave(LeaveKind kind)
        {
            Enroll(GenderFor(kind));
            SchoolLifeSession oldSchool = _school;
            UniversitySession oldUniv = _univ;
            oldUniv.TakeLeave(kind);
            Enroll(GenderFor(kind));
            SpanLoop span = _univ.StartLeave(kind);
            while (!span.Tick(TownLoop.MaxStep))
            {
            }

            AssertSame(oldSchool, oldUniv);
        }

        private void AssertSame(SchoolLifeSession old, UniversitySession oldUniv)
        {
            foreach (GaugeType type in (GaugeType[])Enum.GetValues(typeof(GaugeType)))
            {
                Assert.That(_school.Gauges.Get(type), Is.EqualTo(old.Gauges.Get(type)), type.ToString());
            }

            Assert.That(_school.Money, Is.EqualTo(old.Money));
            Assert.That(_school.LeaveYears, Is.EqualTo(old.LeaveYears));
            Assert.That(_school.SlotsDone, Is.EqualTo(old.SlotsDone));
            Assert.That(_univ.LeaveCount, Is.EqualTo(oldUniv.LeaveCount));
            Assert.That(_univ.MilitaryServed, Is.EqualTo(oldUniv.MilitaryServed));
            Assert.That(_univ.NextStep(), Is.EqualTo(oldUniv.NextStep()));
            old.AddGauge(GaugeType.Stamina, 1000);
            _school.AddGauge(GaugeType.Stamina, 1000);
            Assert.That(_school.Gauges.Get(GaugeType.Stamina), Is.EqualTo(old.Gauges.Get(GaugeType.Stamina)), "상한");
        }

        [Test]
        public void TickedLanguageStudyHasTheDesignedTotals()
        {
            Enroll("female");
            SpanLoop span = _univ.StartLeave(LeaveKind.LanguageStudy);
            while (!span.Tick(TownLoop.MaxStep))
            {
            }

            Assert.That(_school.Gauges.Get(GaugeType.Language), Is.EqualTo(40));
            Assert.That(_school.Money, Is.EqualTo(20000000));
        }

        [Test]
        public void EffectsAccrueDuringTheYear()
        {
            Enroll("female");
            SpanLoop span = _univ.StartLeave(LeaveKind.StudyAbroad);
            for (int day = 0; day < SpanLoop.DaysInSpan / 2; day++)
            {
                span.Tick(GameCalendar.DaySeconds);
            }

            Assert.That(_school.Money, Is.LessThan(30000000).And.GreaterThan(10000000));
            Assert.That(_school.Gauges.Get(GaugeType.Language), Is.GreaterThan(10).And.LessThan(50));
        }

        [Test]
        public void PostGraduationMilitaryPassesTheYearDayByDay()
        {
            Enroll("male");
            while (!_school.IsSchoolLifeComplete)
            {
                DrainCampus();
                _school.Choose(_school.BeginSlot().Affordable[0]);
            }

            int money = _school.Money;
            SpanLoop span = _univ.StartMilitaryService();
            Assert.That(_univ.MilitaryServed, Is.False);
            Assert.That(_univ.NeedsMilitary, Is.True);
            while (!span.Tick(TownLoop.MaxStep))
            {
            }

            Assert.That(span.DayIndex, Is.EqualTo(SpanLoop.DaysInSpan));
            Assert.That(_univ.MilitaryServed, Is.True);
            Assert.That(_school.LeaveYears, Is.EqualTo(1));
            Assert.That(_school.Money, Is.EqualTo(money + UniversityRules.MilitaryPay));
            Assert.That(_univ.LeaveCount, Is.EqualTo(0), "졸업 뒤 병역은 휴학으로 세지 않아요");
        }

        private void DrainCampus()
        {
            CampusStep step;
            while ((step = _univ.NextStep()) != CampusStep.None)
            {
                if (step == CampusStep.LeaveOffer)
                {
                    _univ.DeclineLeave();
                }
                else
                {
                    _univ.SettleTerm(true, false);
                }
            }
        }

        [Test]
        public void HugeTicksAtFourTimesSpeedPassEveryDayOnceInOrder()
        {
            Enroll("female");
            SpanLoop span = _univ.StartLeave(LeaveKind.WorkingHoliday);
            var passed = new List<int>();
            span.DayPassed += day => passed.Add(day);
            span.Speed = 4f;
            Assert.That(span.Tick(10f), Is.False);
            Assert.That(passed, Is.EqualTo(new[] { 0, 1, 2, 3 }));
            int ticks = 0;
            while (!span.Tick(10f))
            {
                ticks++;
                Assert.That(ticks, Is.LessThan(1000));
            }

            Assert.That(passed.Count, Is.EqualTo(SpanLoop.DaysInSpan));
            for (int i = 0; i < passed.Count; i++)
            {
                Assert.That(passed[i], Is.EqualTo(i));
            }
        }

        [Test]
        public void DateTextRunsThroughEveryDayFromMarchToFebruary()
        {
            Enroll("female");
            SpanLoop span = _univ.StartLeave(LeaveKind.PartTimeYear);
            var texts = new List<string> { span.DateText };
            span.DayPassed += day => texts.Add(span.DateText);
            while (!span.Tick(GameCalendar.DaySeconds))
            {
            }

            texts.RemoveAt(texts.Count - 1);
            Assert.That(texts, Is.EqualTo(ExpectedYear()));
        }

        // 3월 1일부터 다음 해 2월 28일까지 하루도 빠지지 않은 365일.
        private static List<string> ExpectedYear()
        {
            int[] monthDays = { 31, 30, 31, 30, 31, 31, 30, 31, 30, 31, 31, 28 };
            var days = new List<string>();
            for (int i = 0; i < monthDays.Length; i++)
            {
                for (int day = 1; day <= monthDays[i]; day++)
                {
                    days.Add($"{(i + 2) % 12 + 1}월 {day}일");
                }
            }

            Assert.That(days.Count, Is.EqualTo(GameCalendar.DaysInYear));
            return days;
        }

        [Test]
        public void SlotsCannotStartWhileASpanRuns()
        {
            Enroll("female");
            SpanLoop span = _univ.StartLeave(LeaveKind.PartTimeYear);
            span.Tick(GameCalendar.DaySeconds);
            Assert.That(_school.IsSpanRunning, Is.True);
            Assert.Throws<InvalidOperationException>(() => _school.BeginSlot());
            Assert.Throws<InvalidOperationException>(() => _school.BeginSpanAccrual(EffectPlan.Of(1)));
            Assert.That(_univ.NextStep(), Is.EqualTo(CampusStep.None));
            Assert.Throws<InvalidOperationException>(() => _univ.StartLeave(LeaveKind.PartTimeYear));
            Assert.Throws<InvalidOperationException>(() => _school.AccrueDay(1, 122));
            span.RunToEnd();
            Assert.That(_school.IsSpanRunning, Is.False);
            Assert.That(_univ.NextStep(), Is.EqualTo(CampusStep.TermBill));
            Assert.That(_school.SlotsDone, Is.EqualTo(9), "휴학 한 해는 칸을 쓰지 않아요");
        }

        [Test]
        public void SpanCannotStartInsideASlot()
        {
            Enroll("female");
            _univ.DeclineLeave();
            _univ.SettleTerm(true, false);
            _school.BeginSlot();
            Assert.Throws<InvalidOperationException>(() => new SpanLoop(_school, EffectPlan.Of(1)));
        }

        [Test]
        public void SpanAccrualRefusesADifferentDayCount()
        {
            Enroll("female");
            _school.BeginSpanAccrual(EffectPlan.Of(GaugeType.Stamina, -15, 3000000));
            _school.AccrueSpanDay(0, SpanLoop.DaysInSpan);
            Assert.Throws<ArgumentException>(() => _school.AccrueSpanDay(1, 122));
            _school.CompleteSpan();
            Assert.That(_school.LeaveYears, Is.EqualTo(1));
            Assert.That(_school.Money, Is.EqualTo(33000000));
        }
    }
}
