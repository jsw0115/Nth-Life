using System;
using System.Linq;
using NthLife.DataModels;
using NthLife.Gauges;
using NthLife.Life;
using NUnit.Framework;

namespace NthLife.Tests
{
    /// <summary>점심 룰렛과 퇴근길의 효과예요 (결정 227·229·751). 하루 한 번은 계정의 DailyPlan이 세요.</summary>
    public sealed class WorkCommuteTests
    {
        private SchoolLifeSession _school;
        private WorkSession _work;

        [SetUp]
        public void SetUp()
        {
            (_school, _work) = WorkSessionTests.BeginWork(TestData.Rules(), 40, WorkSessionTests.Start(firstYears: 1));
            foreach (GaugeType type in GaugeTypes.Survival)
            {
                _school.Gauges.Add(type, 50 - _school.Gauges.Get(type));
            }

            _school.AddMoney(1_000_000 - _school.Money);
        }

        private (int stamina, int mental, int health) Body() => (_school.Gauges.Get(GaugeType.Stamina),
            _school.Gauges.Get(GaugeType.Mental), _school.Gauges.Get(GaugeType.Health));

        [TestCase(LunchMenu.KimchiStew, 55, 50, 50, 0)]
        [TestCase(LunchMenu.PorkCutlet, 50, 50, 50, 2)]
        [TestCase(LunchMenu.Salad, 50, 50, 55, 0)]
        [TestCase(LunchMenu.RiceSoup, 50, 55, 50, 0)]
        public void LunchGivesItsBuff(LunchMenu menu, int stamina, int mental, int health, int performance)
        {
            int before = _work.Performance;
            _work.EatLunch(menu);
            Assert.That(Body(), Is.EqualTo((stamina, mental, health)));
            Assert.That(_work.Performance - before, Is.EqualTo(performance));
            Assert.That(_school.Money, Is.EqualTo(1_000_000), "점심값은 없어요");
        }

        [TestCase(CommuteStop.Store, 990_000, 55, 50, 50)]
        [TestCase(CommuteStop.Pub, 970_000, 50, 58, 50)]
        [TestCase(CommuteStop.Gym, 980_000, 47, 50, 55)]
        [TestCase(CommuteStop.Academy, 900_000, 50, 50, 50)]
        public void StopCostsMoneyAndGivesItsEffect(CommuteStop stop, long money, int stamina, int mental, int health)
        {
            Assert.That(_work.StopBy(stop), Is.True);
            Assert.That((_school.Money, Body()), Is.EqualTo((money, (stamina, mental, health))));
            Assert.That(_work.ExamBoost, Is.EqualTo(stop == CommuteStop.Academy ? 5 : 0));
        }

        [Test]
        public void ShortMoneyStopsNowhere()
        {
            _school.AddMoney(9_999 - _school.Money);
            foreach (CommuteStop stop in Enum.GetValues(typeof(CommuteStop)))
            {
                Assert.That((_work.CanStopBy(stop), _work.StopBy(stop)), Is.EqualTo((false, false)));
            }

            Assert.That((_school.Money, Body()), Is.EqualTo((9_999L, (50, 50, 50))));
        }

        [Test] // 시험을 보기 전에는 학원에 또 가도 쌓이지 않아서 다시 받지 않아요 (제안)
        public void AcademyBoostsOnlyTheNextExam()
        {
            _work.StopBy(CommuteStop.Academy);
            Assert.That((_work.CanStopBy(CommuteStop.Academy), _work.StopBy(CommuteStop.Academy)),
                Is.EqualTo((false, false)));
            WorkSessionTests.Year(_school, Place.Home);
            _work.RecordExam(60);
            Assert.That((_work.ExamScore, _work.ExamBoost), Is.EqualTo((65, 0)));
            Assert.That(_work.CanStopBy(CommuteStop.Academy), Is.True);
        }

        [Test]
        public void BoostedExamStopsAtHundred()
        {
            _work.StopBy(CommuteStop.Academy);
            WorkSessionTests.Year(_school, Place.Home);
            _work.RecordExam(98);
            Assert.That(_work.ExamScore, Is.EqualTo(100));
        }

        [TestCase(0.0, CommuteEvent.PackedTrain)]
        [TestCase(0.0999, CommuteEvent.PackedTrain)]
        [TestCase(0.1, CommuteEvent.BossCall)]
        [TestCase(0.2, CommuteEvent.Sunset)]
        [TestCase(0.2999, CommuteEvent.Sunset)]
        [TestCase(0.3, CommuteEvent.None)]
        [TestCase(0.9999, CommuteEvent.None)]
        public void EachEventIsTenPercent(double roll, CommuteEvent expected)
        {
            Assert.That(CommuteRules.EventOf(roll), Is.EqualTo(expected));
        }

        [Test]
        public void EventsMoveOnlyMental()
        {
            _work.MeetOnCommute(CommuteEvent.PackedTrain);
            Assert.That(Body(), Is.EqualTo((50, 47, 50)));
            _work.MeetOnCommute(CommuteEvent.Sunset);
            Assert.That(Body(), Is.EqualTo((50, 50, 50)));
            _work.MeetOnCommute(CommuteEvent.BossCall);
            _work.MeetOnCommute(CommuteEvent.None);
            Assert.That(Body(), Is.EqualTo((50, 50, 50)), "상사 전화는 야근 카드가 값을 바꿔요");
        }

        [Test]
        public void RetiredWorkerHasNoLunchOrCommute()
        {
            _work.Detach();
            Assert.That(_work.CanStopBy(CommuteStop.Store), Is.False);
            Assert.That(() => _work.EatLunch(LunchMenu.Salad), Throws.InvalidOperationException);
        }

        [TestCase(0, true)]
        [TestCase(5, true)]
        [TestCase(-1, false)]
        [TestCase(3, false)]
        public void ExamBoostIsSaved(int boost, bool valid)
        {
            var career = new CareerData();
            var life = new WorkLifeSaveData();
            var dev = new DevSaveData();
            _work.ToSave(career, life, dev);
            life.exam_boost = boost;
            var again = new WorkSession(_school, WorkStart.From(_work.StartToSave()), _work.Loan);
            _work.Detach();
            if (!valid)
            {
                Assert.That(() => again.Restore(career, life, dev), Throws.ArgumentException);
                return;
            }

            again.Restore(career, life, dev);
            Assert.That(again.ExamBoost, Is.EqualTo(boost));
        }
    }
}
