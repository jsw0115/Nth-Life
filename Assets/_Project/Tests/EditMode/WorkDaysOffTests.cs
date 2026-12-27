using System.Linq;
using NthLife.Characters;
using NthLife.DataModels;
using NthLife.Gauges;
using NthLife.Life;
using NUnit.Framework;

namespace NthLife.Tests
{
    /// <summary>연차예요: 한 번에 3일, 한 해 5번 (결정 750). 효과는 여행 칸과 같아요 (제안).</summary>
    public sealed class WorkDaysOffTests
    {
        private SchoolLifeSession _school;
        private WorkSession _work;

        [SetUp]
        public void SetUp()
        {
            (_school, _work) = WorkSessionTests.BeginWork(TestData.Rules(), 40, WorkSessionTests.Start(firstYears: 1));
            _school.Gauges.Add(GaugeType.Mental, 20 - _school.Gauges.Get(GaugeType.Mental));
        }

        [Test]
        public void DaysOffRestTheMindAndCostPerformance()
        {
            int before = _work.Performance;

            Assert.That(_work.TakeDaysOff(false), Is.True);

            Assert.That(_school.Gauges.Get(GaugeType.Mental), Is.EqualTo(35));
            Assert.That(_work.Performance, Is.EqualTo(before - 5));
            Assert.That(_work.DaysOffLeft, Is.EqualTo(4));
        }

        // 지친 칸이 이어지고 있어도 연차를 쓰면 번아웃을 처음부터 세요.
        [Test]
        public void DaysOffClearTheBurnoutStreak()
        {
            WorkSessionTests.Slot(_school, Place.Home);
            Assume.That(_work.BurnoutStreak, Is.EqualTo(1));

            _work.TakeDaysOff(false);

            Assert.That(_work.BurnoutStreak, Is.EqualTo(0));
        }

        [Test]
        public void FiveTimesAYearThenNextYearAgain()
        {
            Assert.That(Enumerable.Range(0, 6).Select(_ => _work.TakeDaysOff(false)),
                Is.EqualTo(new[] { true, true, true, true, true, false }));
            Assert.That(AchievementJudge.Work(_work), Does.Contain(AchievementTable.LeaveMaster));

            WorkSessionTests.Year(_school, Place.Home);
            _work.RecordExam(60);
            _work.Settle();

            Assert.That(_work.DaysOffLeft, Is.EqualTo(5));
            Assert.That(AchievementJudge.Work(_work), Does.Not.Contain(AchievementTable.LeaveMaster));
        }

        // 휴직·입원·육아 칸과 일하지 않는 때에는 못 써요.
        [Test]
        public void NoDaysOffOnLeaveOrAfterWork()
        {
            Assert.That(_work.TakeDaysOff(true), Is.False);
            _work.Detach();
            Assert.That(_work.TakeDaysOff(false), Is.False);
            Assert.That(_work.DaysOffLeft, Is.EqualTo(5));
        }

        [TestCase(0, true)]
        [TestCase(5, true)]
        [TestCase(-1, false)]
        [TestCase(6, false)]
        public void UsedCountIsSaved(int used, bool valid)
        {
            var (career, life, dev) = (new CareerData(), new WorkLifeSaveData(), new DevSaveData());
            _work.ToSave(career, life, dev);
            Assert.That(life.days_off_used, Is.EqualTo(0));
            life.days_off_used = used;
            var loaded = new WorkSession(_school, WorkStart.From(_work.StartToSave()), _work.Loan);
            _work.Detach();

            if (valid)
            {
                loaded.Restore(career, life, dev);
                Assert.That(loaded.DaysOffLeft, Is.EqualTo(5 - used));
            }
            else
            {
                Assert.That(() => loaded.Restore(career, life, dev), Throws.ArgumentException);
            }
        }
    }
}
