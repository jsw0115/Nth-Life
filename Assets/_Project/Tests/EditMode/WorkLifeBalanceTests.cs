using System;
using NUnit.Framework;
using NthLife.Core;
using NthLife.DataModels;
using NthLife.Gauges;
using NthLife.Life;

namespace NthLife.Tests
{
    /// <summary>
    /// 직장 평판·상사 호감·워라밸 포인트·취미·칼퇴 문화와 사건 결과 (구현계획_직장말풍선 Task 2, E3·E8~E12, 결정 342·343).
    /// </summary>
    public sealed class WorkLifeBalanceTests
    {
        private PrototypeRulesData _rules;

        [SetUp]
        public void SetUp() => _rules = TestData.Rules();

        private static WorkStart Start(Career career = Career.Office, int firstYears = 1)
        {
            return new WorkStart
            {
                CompanyGrade = "C", CompanyName = "테스트", Career = career, Education = Education.University,
                BasePay = 2000000, FirstPromotionYears = firstYears,
            };
        }

        private SchoolLifeSession FinishedJobPrep()
        {
            var session = new SchoolLifeSession(TestData.Choices(), TestData.Schools(), _rules, new FakeRandom());
            session.Start(4, "male", TestData.GeneralHigh);
            for (var i = 0; i < 3 * GameCalendar.SlotsPerYear; i++)
            {
                session.Choose(session.BeginSlot().Affordable[0]);
            }

            session.AddJobPrepYear();
            for (var i = 0; i < GameCalendar.SlotsPerYear; i++)
            {
                session.Choose(session.BeginSlot().Affordable[0]);
            }

            return session;
        }

        private (SchoolLifeSession school, WorkSession work) Begun(
            int ability = 40, Career career = Career.Office, int firstYears = 1)
        {
            SchoolLifeSession school = FinishedJobPrep();
            WorkStart start = Start(career, firstYears);
            Refill(school);
            GaugeType type = JobPrepRules.CareerAbility(start.Career, start.Education);
            school.AddGauge(type, ability - school.Gauges.Get(type));
            var work = new WorkSession(school, start, new LoanLedger(), new FakeRandom());
            work.Begin();
            return (school, work);
        }

        private static void Refill(SchoolLifeSession school)
        {
            foreach (GaugeType type in GaugeTypes.Survival)
            {
                school.Gauges.Set(type, 100);
            }
        }

        private static void SetGauge(SchoolLifeSession school, GaugeType type, int value) =>
            school.AddGauge(type, value - school.Gauges.Get(type));

        private static void Year(SchoolLifeSession school)
        {
            for (var i = 0; i < GameCalendar.SlotsPerYear; i++)
            {
                Refill(school);
                school.BeginSlot();
                school.ChooseAtPlace(Place.Home, school.PickForPlace(Place.Home));
            }
        }

        private static void Decline(WorkSession work, int times)
        {
            for (var i = 0; i < times; i++)
            {
                work.DeclineOvertime();
            }
        }

        private static void Accept(WorkSession work, int times)
        {
            for (var i = 0; i < times; i++)
            {
                work.AcceptOvertime(LateSnack.None);
            }
        }

        // 해마다 1년을 지나 결산해요 (칸 4개). 시험 해면 그해 실적을 시험 점수로 넣어요 (구현계획_승진시험 Task 3).
        private static YearEndReport Settle(SchoolLifeSession school, WorkSession work)
        {
            Year(school);
            return WorkSessionTests.SettleWithExam(work);
        }

        // 실적 84로 3단계까지 올라 둔 세션이에요 (2단계 승진은 4년 근속).
        private (SchoolLifeSession school, WorkSession work) AtLevel3()
        {
            (SchoolLifeSession school, WorkSession work) = Begun(84);
            Assert.That(Settle(school, work).Promotion, Is.EqualTo(PromotionOutcome.Promoted));
            for (var year = 0; year < 3; year++)
            {
                Assert.That(Settle(school, work).Promotion, Is.EqualTo(PromotionOutcome.NotYet));
            }

            Assert.That(Settle(school, work).Promotion, Is.EqualTo(PromotionOutcome.Promoted));
            Assert.That(work.Level, Is.EqualTo(3));
            return (school, work);
        }

        [Test]
        public void StartsAtFifty()
        {
            var (_, work) = Begun();
            Assert.That(work.Reputation, Is.EqualTo(50));
            Assert.That(work.BossFavor, Is.EqualTo(50));
            Assert.That(work.LifePoints, Is.EqualTo(0));
            Assert.That(work.LifePointsEarned, Is.EqualTo(0));
            Assert.That(work.Hobbies, Is.Empty);
            Assert.That(work.MissedOvertime, Is.EqualTo(OvertimeAnswer.Decline));
            Assert.That(work.KaltoeUnlocked, Is.False);
            Assert.That(work.KaltoeNewsPending, Is.False);
        }

        [Test]
        public void AcceptOvertimeWithChicken()
        {
            var (school, work) = Begun(40);
            SetGauge(school, GaugeType.Mental, 50);
            long money = school.Money;
            work.AcceptOvertime(LateSnack.Chicken);
            Assert.That(work.Performance, Is.EqualTo(43));
            Assert.That(school.Gauges.Get(GaugeType.Mental), Is.EqualTo(47), "-8 + 5");
            Assert.That(work.BossFavor, Is.EqualTo(52));
            Assert.That(school.Money - money, Is.EqualTo(30000));
        }

        [Test]
        public void AcceptOvertimeWithPizzaAndRamen()
        {
            var (school, work) = Begun(40);
            SetGauge(school, GaugeType.Stamina, 50);
            SetGauge(school, GaugeType.Mental, 50);
            SetGauge(school, GaugeType.Health, 50);
            work.AcceptOvertime(LateSnack.Pizza);
            Assert.That(school.Gauges.Get(GaugeType.Stamina), Is.EqualTo(55));
            Assert.That(school.Gauges.Get(GaugeType.Mental), Is.EqualTo(42));
            work.AcceptOvertime(LateSnack.CupRamen);
            Assert.That(school.Gauges.Get(GaugeType.Mental), Is.EqualTo(36), "42 - 8 + 2");
            Assert.That(school.Gauges.Get(GaugeType.Stamina), Is.EqualTo(57));
            Assert.That(school.Gauges.Get(GaugeType.Health), Is.EqualTo(48));
        }

        [Test]
        public void DeclineOvertime()
        {
            var (school, work) = Begun(40);
            long money = school.Money;
            work.DeclineOvertime();
            Assert.That(work.BossFavor, Is.EqualTo(45));
            Assert.That(work.LifePoints, Is.EqualTo(1));
            Assert.That(work.LifePointsEarned, Is.EqualTo(1));
            Assert.That(work.Performance, Is.EqualTo(40));
            Assert.That(school.Money, Is.EqualTo(money));
        }

        [Test]
        public void MissOvertimeUsesSetting()
        {
            var (school, work) = Begun(40);
            work.MissOvertime();
            Assert.That(work.BossFavor, Is.EqualTo(45), "기본은 거절과 같아요");
            Assert.That(work.LifePoints, Is.EqualTo(1));

            SetGauge(school, GaugeType.Mental, 50);
            SetGauge(school, GaugeType.Stamina, 50);
            long money = school.Money;
            work.MissedOvertime = OvertimeAnswer.Accept;
            work.MissOvertime();
            Assert.That(work.Performance, Is.EqualTo(43));
            Assert.That(work.BossFavor, Is.EqualTo(47), "45에서 받기 +2");
            Assert.That(school.Gauges.Get(GaugeType.Mental), Is.EqualTo(42));
            Assert.That(school.Gauges.Get(GaugeType.Stamina), Is.EqualTo(50), "야식 효과 없음");
            Assert.That(school.Money - money, Is.EqualTo(30000));
            Assert.That(work.LifePoints, Is.EqualTo(1), "받으면 포인트가 없어요");
        }

        [Test]
        public void Deadline()
        {
            var (school, work) = Begun(40);
            long money = school.Money;
            work.FinishDeadline(true, LateSnack.None);
            Assert.That(work.Performance, Is.EqualTo(48));
            Assert.That(school.Money - money, Is.EqualTo(530000));
            Assert.That(work.BossFavor, Is.EqualTo(53));

            money = school.Money;
            work.FinishDeadline(false, LateSnack.None);
            Assert.That(work.Performance, Is.EqualTo(43));
            Assert.That(work.Reputation, Is.EqualTo(47));
            Assert.That(school.Money - money, Is.EqualTo(30000));
            Assert.That(work.BossFavor, Is.EqualTo(53));
        }

        [Test]
        public void DeadlineSnackApplies()
        {
            var (school, work) = Begun(40);
            SetGauge(school, GaugeType.Stamina, 50);
            work.FinishDeadline(false, LateSnack.Pizza);
            Assert.That(school.Gauges.Get(GaugeType.Stamina), Is.EqualTo(55));
        }

        [Test]
        public void Outage()
        {
            var (school, work) = Begun(40, Career.Developer);
            SetGauge(school, GaugeType.Mental, 50);
            work.HandleOutage();
            Assert.That(work.Performance, Is.EqualTo(43));
            Assert.That(work.Reputation, Is.EqualTo(52));
            work.MissOutage();
            Assert.That(work.Performance, Is.EqualTo(38));
            Assert.That(school.Gauges.Get(GaugeType.Mental), Is.EqualTo(45));
        }

        [Test]
        public void LedgersClamp()
        {
            var (_, work) = Begun(40);
            Decline(work, 11);
            Assert.That(work.BossFavor, Is.EqualTo(0), "-5가 아니라 0에서 멈춰요");
            Accept(work, 30);
            Assert.That(work.BossFavor, Is.EqualTo(60));
            Accept(work, 30);
            Assert.That(work.BossFavor, Is.EqualTo(100));
            Assert.That(work.Performance, Is.EqualTo(100));
        }

        [Test]
        public void GaugesStayInRange()
        {
            var (school, work) = Begun(40);
            SetGauge(school, GaugeType.Mental, 3);
            work.MissedOvertime = OvertimeAnswer.Accept;
            work.MissOvertime();
            Assert.That(school.Gauges.Get(GaugeType.Mental), Is.EqualTo(0));
        }

        // 멘탈 -8과 야식을 게이지마다 합쳐 한 번에 더해요. 0에서 자른 뒤 야식을 더하지 않아요 (최종 리뷰 Minor 3).
        [Test]
        public void SnackNetsWithOvertimeMental()
        {
            var (school, work) = Begun(40);
            SetGauge(school, GaugeType.Mental, 3);
            work.AcceptOvertime(LateSnack.Chicken);
            Assert.That(school.Gauges.Get(GaugeType.Mental), Is.EqualTo(0), "3 - 8 + 5 = 0에서 멈춰요");
            SetGauge(school, GaugeType.Mental, 8);
            work.AcceptOvertime(LateSnack.Chicken);
            Assert.That(school.Gauges.Get(GaugeType.Mental), Is.EqualTo(5), "8 - 8 + 5");
        }

        // 사건 효과는 그 게이지만 자르고, 칸 도중에 범위를 벗어난 다른 게이지는 건드리지 않아요 (최종 리뷰 Minor 4).
        [Test]
        public void EventEffectsClampOnlyTouchedGauge()
        {
            var (school, work) = Begun(40);
            SetGauge(school, GaugeType.Mental, 95);
            school.Gauges.Set(GaugeType.Stamina, 120);
            school.Gauges.Set(GaugeType.Language, 130);
            work.DeclineOvertime();
            Assert.That(work.SpendPoint(), Is.True);
            Assert.That(school.Gauges.Get(GaugeType.Mental), Is.EqualTo(100), "멘탈은 상한에서 멈춰요");
            work.AcceptOvertime(LateSnack.Chicken);
            Assert.That(school.Gauges.Get(GaugeType.Mental), Is.EqualTo(97));
            Assert.That(school.Gauges.Get(GaugeType.Stamina), Is.EqualTo(120), "다른 생존 게이지는 그대로");
            Assert.That(school.Gauges.Get(GaugeType.Language), Is.EqualTo(130), "능력치도 그대로");
        }

        // 멘탈이 이미 최대면 포인트를 쓰지 않아요 (최종 리뷰 Minor 5).
        [Test]
        public void SpendRefusedAtMaxMental()
        {
            var (school, work) = Begun(40);
            work.DeclineOvertime();
            SetGauge(school, GaugeType.Mental, 100);
            Assert.That(work.CanSpendPoint, Is.False);
            Assert.That(work.SpendPoint(), Is.False);
            Assert.That(work.LifePoints, Is.EqualTo(1));
            SetGauge(school, GaugeType.Mental, 99);
            Assert.That(work.CanSpendPoint, Is.True);
        }

        [Test]
        public void SpendNeedsPoint()
        {
            var (school, work) = Begun(40);
            SetGauge(school, GaugeType.Mental, 50);
            Assert.That(work.SpendPoint(), Is.False);
            Assert.That(school.Gauges.Get(GaugeType.Mental), Is.EqualTo(50));
            work.DeclineOvertime();
            Assert.That(work.SpendPoint(), Is.True);
            Assert.That(school.Gauges.Get(GaugeType.Mental), Is.EqualTo(60));
            Assert.That(work.LifePoints, Is.EqualTo(0));
            Assert.That(work.LifePointsEarned, Is.EqualTo(1));
        }

        [Test]
        public void UnlockHobby()
        {
            var (_, work) = Begun(40);
            Decline(work, 2);
            Assert.That(work.CanUnlockHobby(WorkSession.HobbyReadingId), Is.False);
            Assert.That(work.UnlockHobby(WorkSession.HobbyReadingId), Is.False);
            work.DeclineOvertime();
            Assert.That(work.CanUnlockHobby(WorkSession.HobbyReadingId), Is.True);
            Assert.That(work.UnlockHobby(WorkSession.HobbyReadingId), Is.True);
            Assert.That(work.LifePoints, Is.EqualTo(0));
            Assert.That(work.Hobbies, Is.EquivalentTo(new[] { WorkSession.HobbyReadingId }));
            Decline(work, 3);
            Assert.That(work.CanUnlockHobby(WorkSession.HobbyReadingId), Is.False, "이미 열었어요");
            Assert.That(work.UnlockHobby(WorkSession.HobbyReadingId), Is.False);
            Assert.That(work.LifePoints, Is.EqualTo(3));
            Assert.Throws<ArgumentException>(() => work.UnlockHobby("choice_unknown"));
            Assert.That(WorkSession.HobbyIds.Count, Is.EqualTo(3));
            Assert.That(WorkSession.HobbyIds, Is.Not.InstanceOf<string[]>(), "고칠 수 없는 목록이에요");
        }

        [Test]
        public void HobbyFilter()
        {
            var (school, work) = Begun(40);
            var loop = new TownLoop(school, _rules);
            Assert.That(loop.ClosedForStage(Place.Playground), Is.True);
            Decline(work, 3);
            Assert.That(work.UnlockHobby(WorkSession.HobbyReadingId), Is.True);
            Assert.That(loop.ClosedForStage(Place.Playground), Is.False);
            for (var i = 0; i < GameCalendar.SlotsPerYear; i++)
            {
                Refill(school);
                school.BeginSlot();
                Assert.That(school.PickForPlace(Place.Playground).id, Is.EqualTo(WorkSession.HobbyReadingId));
                school.ChooseAtPlace(Place.Home, school.PickForPlace(Place.Home));
            }
        }

        [Test]
        public void KaltoeNeedsLevelAndPoints()
        {
            var (school, work) = Begun(84);
            Assert.That(Settle(school, work).Promotion, Is.EqualTo(PromotionOutcome.Promoted));
            Decline(work, 10);
            Assert.That(work.LifePointsEarned, Is.EqualTo(10));
            Assert.That(work.KaltoeUnlocked, Is.False, "2단계는 안 열려요");

            (SchoolLifeSession school3, WorkSession work3) = AtLevel3();
            Decline(work3, 9);
            Assert.That(work3.KaltoeUnlocked, Is.False);
            work3.DeclineOvertime();
            Assert.That(work3.KaltoeUnlocked, Is.True);
            Assert.That(work3.KaltoeNewsPending, Is.True);
            work3.AckKaltoe();
            Assert.That(work3.KaltoeNewsPending, Is.False);
            Assert.That(work3.KaltoeUnlocked, Is.True);
            work3.DeclineOvertime();
            Assert.That(work3.KaltoeNewsPending, Is.False, "처음 한 번만 알려요");
            Assert.That(school3.Stage, Is.EqualTo("work"));
        }

        [Test]
        public void SpentPointsCountToward()
        {
            var (school, work) = AtLevel3();
            SetGauge(school, GaugeType.Mental, 0); // 멘탈이 최대면 포인트를 쓰지 않아요
            Decline(work, 5);
            for (var i = 0; i < 5; i++)
            {
                Assert.That(work.SpendPoint(), Is.True);
            }

            Assert.That(work.LifePoints, Is.EqualTo(0));
            Assert.That(work.KaltoeUnlocked, Is.False);
            Decline(work, 5);
            Assert.That(work.KaltoeUnlocked, Is.True);
        }

        [Test]
        public void KaltoeOnPromotion()
        {
            var (school, work) = Begun(84);
            Assert.That(Settle(school, work).Promotion, Is.EqualTo(PromotionOutcome.Promoted));
            for (var year = 0; year < 3; year++)
            {
                Settle(school, work);
            }

            Decline(work, 10);
            Accept(work, 50);
            Assert.That(work.KaltoeUnlocked, Is.False);
            Assert.That(Settle(school, work).Promotion, Is.EqualTo(PromotionOutcome.Promoted));
            Assert.That(work.Level, Is.EqualTo(3));
            Assert.That(work.KaltoeUnlocked, Is.True);
            Assert.That(work.KaltoeNewsPending, Is.True);
        }

        [Test]
        public void PromotionUsesLedgers()
        {
            var (school, work) = Begun(84);
            Decline(work, 10);
            Assert.That(work.BossFavor, Is.EqualTo(0));
            Assert.That(Settle(school, work).Promotion, Is.EqualTo(PromotionOutcome.Missed));
            Assert.That(work.Level, Is.EqualTo(1));
        }

        [Test]
        public void PlansEventsEachYear()
        {
            var (school, office) = Begun(40);
            Assert.That(office.Events.Waiting, Is.EqualTo(6), "강제 4 + 마감 2, 장애 0");
            office.Events.Clear();
            Year(school);
            WorkSessionTests.SettleWithExam(office);
            Assert.That(office.Events.Waiting, Is.EqualTo(6), "다음 해 일정");

            var (_, developer) = Begun(40, Career.Developer);
            Assert.That(developer.Events.Waiting, Is.EqualTo(8), "장애 2번이 더해져요");
        }

        [Test]
        public void KaltoeLowersForcedFromNextYear()
        {
            var (school, work) = AtLevel3();
            work.Events.Clear();
            int before = work.Events.Waiting;
            Decline(work, 10);
            Assert.That(work.KaltoeUnlocked, Is.True);
            Assert.That(work.Events.Waiting, Is.EqualTo(before), "이미 뽑은 일정은 그대로예요");
            Year(school);
            work.Settle();
            Assert.That(work.Events.Waiting, Is.EqualTo(4), "강제 2 + 마감 2");
        }

        [Test]
        public void DetachClearsEvents()
        {
            var (_, work) = Begun(40);
            work.Events.PassDay(0, true);
            work.Events.PassDay(364, true);
            Assert.That(work.Events.Active, Is.Not.Null);
            Assert.That(work.Events.Waiting, Is.GreaterThan(0));
            work.Detach();
            Assert.That(work.Events.Active, Is.Null);
            Assert.That(work.Events.Waiting, Is.EqualTo(0));
        }
    }
}
