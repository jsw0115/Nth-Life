using System;
using NUnit.Framework;
using NthLife.Core;
using NthLife.DataModels;
using NthLife.Gauges;
using NthLife.Life;

namespace NthLife.Tests
{
    /// <summary>
    /// 주말 출근과 주말 수당 교환 (구현계획_주말출근 Task 2, 결정 133·347·376, 인생 초안 3-5). 세션 만들기는 뼈대
    /// WorkSessionTests의 도우미를 쓰고, 날짜는 늘 고정값이라 DateTime.Now를 읽지 않아요.
    /// </summary>
    public sealed class WorkWeekendTests
    {
        private static readonly DateTime s_sat = new DateTime(2026, 12, 12);
        private static readonly DateTime s_sun = new DateTime(2026, 12, 13);
        private static readonly DateTime s_mon = new DateTime(2026, 12, 14);

        // 수당 3개까지 쌓는 데 쓰는 서로 다른 토·일이에요.
        private static readonly DateTime[] s_days =
        {
            s_sat, s_sun, new DateTime(2026, 12, 19), new DateTime(2026, 12, 20),
        };

        private PrototypeRulesData _rules;

        [SetUp]
        public void SetUp() => _rules = TestData.Rules();

        private (SchoolLifeSession school, WorkSession work) Begun() => WorkSessionTests.BeginWork(_rules, 50);

        // 다른 주말 날짜에 출근해서 수당을 count개 모아요.
        private static void Earn(WorkSession work, int count)
        {
            for (var i = 0; i < count; i++)
            {
                Assert.That(work.WorkWeekend(s_days[i], false), Is.True);
            }
        }

        [Test]
        public void WeekendWork()
        {
            var (_, work) = Begun();
            int before = work.Performance;

            Assert.That(work.WeekendBlockOn(s_sat, false), Is.EqualTo(WeekendBlock.None));
            Assert.That(work.WorkWeekend(s_sat, false), Is.True);

            Assert.That(work.Performance, Is.EqualTo(before + WorkRules.WeekendPerformance));
            Assert.That(work.WeekendTokenCount, Is.EqualTo(WorkRules.WeekendTokens));
            Assert.That(work.WeekendWorkTotal, Is.EqualTo(1));
            Assert.That(work.LastWeekendWork, Is.EqualTo(s_sat));
        }

        [Test]
        public void NotOnWeekday()
        {
            var (_, work) = Begun();
            int before = work.Performance;

            Assert.That(work.WeekendBlockOn(s_mon, false), Is.EqualTo(WeekendBlock.NotWeekend));
            Assert.That(work.WorkWeekend(s_mon, false), Is.False);

            Assert.That(work.Performance, Is.EqualTo(before));
            Assert.That(work.WeekendTokenCount, Is.EqualTo(0));
            Assert.That(work.WeekendWorkTotal, Is.EqualTo(0));
            Assert.That(work.LastWeekendWork, Is.Null);
        }

        // 결정 376: 실제 토·일 하루에 한 번이에요. 같은 날은 막히고, 다른 날(일요일)은 돼요.
        [Test]
        public void OncePerDay()
        {
            var (_, work) = Begun();
            work.WorkWeekend(s_sat, false);
            int performance = work.Performance;

            Assert.That(work.WeekendBlockOn(s_sat, false), Is.EqualTo(WeekendBlock.DoneToday));
            Assert.That(work.WorkWeekend(s_sat, false), Is.False);
            Assert.That(work.Performance, Is.EqualTo(performance));
            Assert.That(work.WeekendTokenCount, Is.EqualTo(1));

            Assert.That(work.WorkWeekend(s_sun, false), Is.True);
            Assert.That(work.WeekendTokenCount, Is.EqualTo(2));
            Assert.That(work.WeekendWorkTotal, Is.EqualTo(2));
        }

        // 결정 420: 출근한 날짜를 모두 기억해요. 시계를 되돌려 다른 날로 갔다 와도 같은 날은 다시 못 해요.
        [Test]
        public void ClockBackSameDay()
        {
            var (_, work) = Begun();
            Assert.That(work.WorkWeekend(s_sun, false), Is.True);

            Assert.That(work.WorkWeekend(s_sat, false), Is.True, "더 이른 다른 날이에요");
            Assert.That(work.LastWeekendWork, Is.EqualTo(s_sat));
            Assert.That(work.WorkedWeekendOn(s_sat), Is.True);
            Assert.That(work.WorkedWeekendOn(s_sun), Is.True);
            Assert.That(work.WorkedWeekendOn(s_mon), Is.False);

            Assert.That(work.WeekendBlockOn(s_sun, false), Is.EqualTo(WeekendBlock.DoneToday));
            Assert.That(work.WorkWeekend(s_sun, false), Is.False);
            Assert.That(work.WeekendBlockOn(s_sat, false), Is.EqualTo(WeekendBlock.DoneToday));
            Assert.That(work.WorkWeekend(s_sat, false), Is.False);
            Assert.That(work.WeekendTokenCount, Is.EqualTo(2));
            Assert.That(work.WeekendWorkTotal, Is.EqualTo(2));
        }

        [Test]
        public void PerformanceClamps()
        {
            // 진로 능력치 99로 시작하면 실적도 99예요.
            var (_, work) = WorkSessionTests.BeginWork(_rules, 99);
            Assert.That(work.Performance, Is.EqualTo(99));

            work.WorkWeekend(s_sat, false);

            Assert.That(work.Performance, Is.EqualTo(100));
        }

        [Test]
        public void BlockedOnLeave()
        {
            var (_, work) = Begun();
            int before = work.Performance;

            Assert.That(work.WeekendBlockOn(s_sat, true), Is.EqualTo(WeekendBlock.OnLeave));
            Assert.That(work.WorkWeekend(s_sat, true), Is.False);

            Assert.That(work.Performance, Is.EqualTo(before));
            Assert.That(work.WeekendTokenCount, Is.EqualTo(0));
            Assert.That(work.LastWeekendWork, Is.Null);
        }

        [Test]
        public void BlockedAfterResign()
        {
            var (school, work) = Begun();
            WorkSessionTests.Year(school, Place.Home);
            work.RequestResign();
            WorkSessionTests.SettleWithExam(work);
            Assert.That(work.Resigned, Is.True);

            Assert.That(work.WeekendBlockOn(s_sat, false), Is.EqualTo(WeekendBlock.NotWorking));
            Assert.That(work.WorkWeekend(s_sat, false), Is.False);
            Assert.That(work.WeekendTokenCount, Is.EqualTo(0));
        }

        [Test]
        public void BlockedAfterRetire()
        {
            SchoolLifeSession school = WorkSessionTests.FinishedJobPrep(_rules);
            for (var i = 0; i < 38; i++)
            {
                school.AddLeaveYear();
            }

            school.AddGauge(GaugeType.Language, 50 - school.Gauges.Get(GaugeType.Language));
            var work = new WorkSession(school, WorkSessionTests.Start(), new LoanLedger());
            work.Begin();
            WorkSessionTests.Year(school, Place.Home);
            work.Settle();
            Assert.That(work.IsRetired, Is.True);

            Assert.That(work.WeekendBlockOn(s_sat, false), Is.EqualTo(WeekendBlock.NotWorking));
            Assert.That(work.WorkWeekend(s_sat, false), Is.False);
        }

        [Test]
        public void ExchangeNeedsTokens()
        {
            var (school, work) = Begun();
            Earn(work, 2);
            school.Gauges.Set(GaugeType.Stamina, 50);
            school.Gauges.Set(GaugeType.Mental, 50);

            Assert.That(work.CanExchange(WeekendItem.RestTicket), Is.False);
            Assert.That(work.Exchange(WeekendItem.RestTicket), Is.False);
            Assert.That(work.WeekendTokenCount, Is.EqualTo(2));
            Assert.That(school.Gauges.Get(GaugeType.Mental), Is.EqualTo(50));

            Assert.That(work.CanExchange(WeekendItem.Vitamin), Is.True);
            Assert.That(work.Exchange(WeekendItem.Vitamin), Is.True);
            Assert.That(school.Gauges.Get(GaugeType.Stamina), Is.EqualTo(50 + WorkRules.VitaminStamina));
            Assert.That(work.WeekendTokenCount, Is.EqualTo(0));
        }

        [Test]
        public void CoffeeHeals()
        {
            var (school, work) = Begun();
            Earn(work, 2);
            school.Gauges.Set(GaugeType.Stamina, 50);

            Assert.That(work.Exchange(WeekendItem.Coffee), Is.True);
            Assert.That(school.Gauges.Get(GaugeType.Stamina), Is.EqualTo(50 + WorkRules.CoffeeStamina));
            Assert.That(work.WeekendTokenCount, Is.EqualTo(2 - WorkRules.CoffeeCost));

            school.Gauges.Set(GaugeType.Stamina, 98);
            Assert.That(work.Exchange(WeekendItem.Coffee), Is.True);
            Assert.That(school.Gauges.Get(GaugeType.Stamina), Is.EqualTo(school.MaxOf(GaugeType.Stamina)));
            Assert.That(work.WeekendTokenCount, Is.EqualTo(0));
        }

        [Test]
        public void RestTicketEasesBurnout()
        {
            var (school, work) = Begun();
            Earn(work, 3);
            WorkLeaveTests.EndSlot(school, Place.Home, WorkRules.BurnoutMental - 1);
            WorkLeaveTests.EndSlot(school, Place.Home, WorkRules.BurnoutMental - 1);
            Assert.That(work.BurnoutStreak, Is.EqualTo(2));
            int mental = school.Gauges.Get(GaugeType.Mental);

            Assert.That(work.Exchange(WeekendItem.RestTicket), Is.True);

            Assert.That(work.BurnoutStreak, Is.EqualTo(1));
            Assert.That(work.Burnout, Is.EqualTo(BurnoutStage.Tired));
            Assert.That(school.Gauges.Get(GaugeType.Mental), Is.EqualTo(mental + WorkRules.RestTicketMental));
            Assert.That(work.WeekendTokenCount, Is.EqualTo(0));
        }

        [Test]
        public void RestTicketAtZero()
        {
            var (school, work) = Begun();
            Earn(work, 3);
            school.Gauges.Set(GaugeType.Mental, 50);
            Assert.That(work.BurnoutStreak, Is.EqualTo(0));

            Assert.That(work.Exchange(WeekendItem.RestTicket), Is.True);

            Assert.That(work.BurnoutStreak, Is.EqualTo(0));
            Assert.That(school.Gauges.Get(GaugeType.Mental), Is.EqualTo(50 + WorkRules.RestTicketMental));
        }

        [Test]
        public void TokensSurviveTransfer()
        {
            var (school, work) = Begun();
            Earn(work, 3);
            WorkSessionTests.Year(school, Place.Home); // 이직은 결산을 한 번 마쳐야 알아볼 수 있어요
            WorkSessionTests.SettleWithExam(work);

            work.BeginTransfer();
            work.ChangeCompany(WorkSessionTests.Start(Career.Office, 1, "A"));

            Assert.That(work.WeekendTokenCount, Is.EqualTo(3));
            Assert.That(work.WeekendWorkTotal, Is.EqualTo(3));
            Assert.That(work.WorkedWeekendOn(s_sat), Is.True);
        }

        // 사직 → 취준 해 → 재입사를 해도 수당·누적 횟수·출근한 날짜 기록이 그대로예요 (W8, 결정 420).
        [Test]
        public void TokensSurviveRejoin()
        {
            var (school, work) = Begun();
            Earn(work, 2);
            WorkSessionTests.Year(school, Place.Home);
            work.RequestResign();
            WorkSessionTests.SettleWithExam(work);
            Assert.That(work.Resigned, Is.True);
            school.AddJobPrepYear();
            WorkSessionTests.Year(school, Place.Home);

            work.Rejoin(WorkSessionTests.Start(Career.Office, 1, "E"));

            Assert.That(work.Resigned, Is.False);
            Assert.That(work.WeekendTokenCount, Is.EqualTo(2 * WorkRules.WeekendTokens));
            Assert.That(work.WeekendWorkTotal, Is.EqualTo(2));
            Assert.That(work.WorkedWeekendOn(s_sat), Is.True);
            Assert.That(work.WorkedWeekendOn(s_sun), Is.True);
        }
    }
}
