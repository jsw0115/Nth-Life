using NUnit.Framework;
using NthLife.DataModels;
using NthLife.Gauges;
using NthLife.Life;

namespace NthLife.Tests
{
    /// <summary>
    /// 기술 설계 7-2 "강제 휴식", "성향", "재능", "범위", "입원", "조기 종료", "한 판".
    /// </summary>
    public sealed class SessionRuleTests
    {
        private static SchoolLifeSession NewSession(ChoiceTable table)
        {
            var session = new SchoolLifeSession(table, TestData.Schools(), TestData.Rules(), new FakeRandom());
            session.Start(2, "male", TestData.GeneralHigh);
            return session;
        }

        [Test]
        public void ForcedRestKeepsMoneyTendencyTalent()
        {
            SchoolLifeSession session = NewSession(TestTables.Uniform(0, new GaugeValues()));
            session.Gauges.Set(GaugeType.Stamina, 20);
            SlotStart slot = session.BeginSlot();
            long money = session.Money;
            Assert.That(slot.ForcedRestAvailable, Is.True);
            session.ChooseForcedRest();
            Assert.That(session.Money, Is.EqualTo(money));
            Assert.That(session.Tendency.Score, Is.EqualTo(0));
            Assert.That(session.Tendency.TalentCount, Is.EqualTo(0));
            Assert.That(session.Gauges.Get(GaugeType.Stamina), Is.EqualTo(20 - 3 + 15));
        }

        [Test]
        public void AddMoneyPastIntMax()
        {
            SchoolLifeSession session = NewSession(TestTables.Uniform(0, new GaugeValues()));
            session.AddMoney(-session.Money);
            session.AddMoney(int.MaxValue);
            session.AddMoney(1000);
            Assert.That(session.Money, Is.EqualTo(2_147_484_647L));
        }

        [Test]
        public void TendencyMovesFromFirstSlot()
        {
            SchoolLifeSession session = NewSession(TestTables.Uniform(0, new GaugeValues()));
            Assert.That(session.Tendency.Score, Is.EqualTo(0));
            ChooseFirstStudy(session);
            Assert.That(session.Tendency.Score, Is.EqualTo(1));
        }

        [Test]
        public void MultipliersFollowTendencyAndTalent()
        {
            var applier = new EffectApplier(TestData.Rules());
            var tendency = new Tendency();
            for (var i = 0; i < 3; i++)
            {
                tendency.Move("diligent");
                tendency.AddTalent();
            }

            Assert.That(applier.Scaled(GaugeType.Language, 5, tendency), Is.EqualTo(6));
            Assert.That(applier.Scaled(GaugeType.Art, 10, tendency), Is.EqualTo(10));
            tendency.AddTalent();
            Assert.That(applier.Scaled(GaugeType.Art, 10, tendency), Is.EqualTo(12));
            Assert.That(applier.Scaled(GaugeType.Mental, -5, tendency), Is.EqualTo(-6));
        }

        [Test]
        public void FreeSpiritLowersAbilityGain()
        {
            var applier = new EffectApplier(TestData.Rules());
            var tendency = new Tendency();
            for (var i = 0; i < 3; i++)
            {
                tendency.Move("free");
            }

            Assert.That(applier.Scaled(GaugeType.Language, 5, tendency), Is.EqualTo(4));
            Assert.That(applier.Scaled(GaugeType.Mental, 5, tendency), Is.EqualTo(6));
        }

        [Test]
        public void GaugesAreClamped()
        {
            var effects = new GaugeValues { language = 500, stamina = 500 };
            SchoolLifeSession session = NewSession(TestTables.Uniform(0, effects));
            ChooseFirstStudy(session);
            Assert.That(session.Gauges.Get(GaugeType.Language), Is.EqualTo(100));
            Assert.That(session.Gauges.Get(GaugeType.Stamina), Is.EqualTo(100));
        }

        [Test]
        public void FirstZeroMeansHospitalNextSlot()
        {
            SchoolLifeSession session = NewSession(TestTables.Uniform(0, new GaugeValues()));
            session.Gauges.Set(GaugeType.Stamina, 3);
            ChooseFirstStudy(session);
            Assert.That(session.IsEarlyEnded, Is.False);
            long money = session.Money;
            int allowance = session.SlotMoney(TestData.Rules().allowance_per_slot[2]);
            SlotStart hospital = session.BeginSlot();
            Assert.That(hospital.IsHospital, Is.True);
            Assert.That(session.Money, Is.EqualTo(money + session.SlotAllowance));
            Assert.That(session.SlotAllowance,
                Is.EqualTo(allowance).Within(1), "용돈은 여름 칸 날수에 비례해요 (결정 390)");
            session.ConfirmHospital();
            int decay = session.SlotDecay(GaugeType.Stamina);
            Assert.That(session.Gauges.Get(GaugeType.Stamina), Is.EqualTo(0 - decay + 30), "입원 회복은 나누지 않아요");
        }

        [Test]
        public void TwoZerosInOneSlotEndEarly()
        {
            SchoolLifeSession session = NewSession(TestTables.Uniform(0, new GaugeValues()));
            session.Gauges.Set(GaugeType.Stamina, 3);
            session.Gauges.Set(GaugeType.Mental, 2);
            ChooseFirstStudy(session);
            Assert.That(session.IsEarlyEnded, Is.True);
        }

        [Test]
        public void SchoolLifeLastsThreeYears()
        {
            SchoolLifeSession session = NewSession(TestTables.Uniform(0, new GaugeValues { stamina = 5, mental = 5 }));
            while (!session.IsSchoolLifeComplete)
            {
                ChooseFirstStudy(session);
            }

            Assert.That(session.History.Count, Is.EqualTo(3 * GameCalendar.SlotsPerYear));
            Assert.That(session.IsEarlyEnded, Is.False);
            Assert.That(session.Stage, Is.EqualTo("high"));
        }

        [Test]
        public void YearCompletesAfterItsLastSlot()
        {
            SchoolLifeSession session = NewSession(TestTables.Uniform(0, new GaugeValues { stamina = 5, mental = 5 }));
            for (int slot = 1; slot <= 3 * GameCalendar.SlotsPerYear; slot++)
            {
                ChooseFirstStudy(session);
                Assert.That(session.IsYearComplete, Is.EqualTo(slot % GameCalendar.SlotsPerYear == 0), $"{slot}칸");
            }
        }

        [Test]
        public void StartPaysTuitionFromStartMoney()
        {
            SchoolLifeSession session = NewSession(TestTables.Uniform(0, new GaugeValues()));
            session.Start(2, "male", "school_science_high");
            Assert.That(session.EnrolledSchoolId, Is.EqualTo("school_science_high"));
            Assert.That(session.Money, Is.EqualTo(2000000 - 1500000));
            session.Start(2, "male", TestData.GeneralHigh);
            Assert.That(session.Money, Is.EqualTo(2000000), "일반고는 입학금이 없어요");
            Assert.That(session.Gauges.Get(GaugeType.MathScience), Is.EqualTo(10), "시작 능력치는 모두 같아요");
        }

        [Test]
        public void StartWithUnknownOrUnaffordableSchoolThrowsAndKeepsState()
        {
            SchoolLifeSession session = NewSession(TestTables.Uniform(0, new GaugeValues()));
            ChooseFirstStudy(session);
            int done = session.SlotsDone;
            Assert.Throws<System.ArgumentException>(() => session.Start(2, "male", "school_nowhere"));
            Assert.Throws<System.ArgumentException>(() => session.Start(2, "male", null));
            Assert.Throws<System.ArgumentException>(() => session.Start(0, "male", "school_gifted_high"));
            Assert.That(session.SlotsDone, Is.EqualTo(done));
            Assert.That(session.EnrolledSchoolId, Is.EqualTo(TestData.GeneralHigh));
        }

        [Test]
        public void ScienceHighGrowthStacksYearByYear()
        {
            SchoolLifeSession session = NewSession(TestTables.Uniform(0, new GaugeValues { math_science = 8 }));
            session.Start(2, "male", "school_science_high");
            for (int slot = 0; slot < 3 * GameCalendar.SlotsPerYear; slot++)
            {
                ChooseArts(session);
            }

            // 칸 날수 비례로 한 해 8×3=24 (결정 390). 기본 24×3=72, 상승률 합 = 24×(0.02+0.04+0.06) = 2.88 → 정수 2
            Assert.That(session.Gauges.Get(GaugeType.MathScience), Is.EqualTo(10 + 72 + 2));
            Assert.That(session.Gauges.Get(GaugeType.Language), Is.EqualTo(10), "상승률은 정해진 능력치에만 붙어요");
        }

        [Test]
        public void GeneralHighGrowsEveryAbilityBySmallerRate()
        {
            SchoolLifeSession session = NewSession(TestTables.Uniform(0, new GaugeValues { math_science = 8 }));
            for (int slot = 0; slot < 3 * GameCalendar.SlotsPerYear; slot++)
            {
                ChooseArts(session);
            }

            // 한 해 8×3=24 (결정 390), 24×(0.01+0.02+0.03) = 1.44 → 정수 1
            Assert.That(session.Gauges.Get(GaugeType.MathScience), Is.EqualTo(10 + 72 + 1));
        }

        [Test]
        public void RestartDropsPreviousGrowth()
        {
            SchoolLifeSession session = NewSession(TestTables.Uniform(0, new GaugeValues { math_science = 8 }));
            session.Start(2, "male", "school_science_high");
            ChooseFirstStudy(session);
            session.Start(2, "male", TestData.GeneralHigh);
            Assert.That(session.Gauges.Get(GaugeType.MathScience), Is.EqualTo(10));
            Assert.That(session.Money, Is.EqualTo(2000000));
        }

        [Test]
        public void AddRetakeYearExtendsThreeYearsToFour()
        {
            SchoolLifeSession session = NewSession(TestTables.Uniform(0, new GaugeValues { stamina = 5, mental = 5 }));
            while (!session.IsSchoolLifeComplete)
            {
                ChooseFirstStudy(session);
            }

            session.AddRetakeYear();
            Assert.That(session.IsSchoolLifeComplete, Is.False);
            Assert.That(session.RetakeYears, Is.EqualTo(1));
            for (int slot = 0; slot < GameCalendar.SlotsPerYear; slot++)
            {
                Assert.That(session.IsRetakeYear, Is.True);
                ChooseFirstStudy(session);
            }

            Assert.That(session.IsSchoolLifeComplete, Is.True);
            Assert.That(session.History.Count, Is.EqualTo(4 * GameCalendar.SlotsPerYear));
        }

        [Test]
        public void AddRetakeYearBeforeCompleteOrAfterEarlyEndThrows()
        {
            SchoolLifeSession session = NewSession(TestTables.Uniform(0, new GaugeValues()));
            Assert.Throws<System.InvalidOperationException>(() => session.AddRetakeYear());
            session.Gauges.Set(GaugeType.Stamina, 3);
            session.Gauges.Set(GaugeType.Mental, 2);
            ChooseFirstStudy(session);
            Assert.That(session.IsEarlyEnded, Is.True);
            Assert.Throws<System.InvalidOperationException>(() => session.AddRetakeYear());
        }

        [Test]
        public void RetakeYearDoesNotApplySchoolGrowth()
        {
            var effects = new GaugeValues { math_science = 4, stamina = 5, mental = 5, health = 5 };
            SchoolLifeSession session = NewSession(TestTables.Uniform(0, effects));
            session.Start(2, "male", "school_science_high");
            while (!session.IsSchoolLifeComplete)
            {
                ChooseArts(session);
            }

            // 한 해 4×3=12 (결정 390). 기본 12×3=36, 상승률 합 = 12×(0.02+0.04+0.06) = 1.44 → 정수 1
            Assert.That(session.Gauges.Get(GaugeType.MathScience), Is.EqualTo(10 + 36 + 1));
            session.AddRetakeYear();
            for (int slot = 0; slot < GameCalendar.SlotsPerYear; slot++)
            {
                ChooseArts(session);
            }

            Assert.That(session.Gauges.Get(GaugeType.MathScience), Is.EqualTo(10 + 36 + 1 + 12), "재수 해에는 상승률이 없어요");
        }

        [Test]
        public void StartResetsRetakeYears()
        {
            SchoolLifeSession session = NewSession(TestTables.Uniform(0, new GaugeValues { stamina = 5, mental = 5 }));
            while (!session.IsSchoolLifeComplete)
            {
                ChooseFirstStudy(session);
            }

            session.AddRetakeYear();
            session.Start(2, "male", TestData.GeneralHigh);
            Assert.That(session.RetakeYears, Is.EqualTo(0));
            Assert.That(session.IsRetakeYear, Is.False);
        }

        [Test]
        public void SlotCompletedFiresForHospital()
        {
            SchoolLifeSession session = NewSession(TestTables.Uniform(0, new GaugeValues()));
            var log = new System.Collections.Generic.List<string>();
            session.ChoiceCompleted += choice => log.Add("choice");
            session.SlotCompleted += choice => log.Add(choice == null ? "slot-null" : "slot");
            // 앞 조건: 첫 칸이 체력 0으로 끝나 다음 칸에 입원이 잡혀야 해요. 자연 감소 값에 기대지 않게 음수로 맞춰요.
            session.Gauges.Set(GaugeType.Stamina, -100);
            ChooseFirstStudy(session);
            Assert.That(session.HospitalPending, Is.True, "앞 조건: 입원이 잡혔어요");
            Assert.That(log, Is.EqualTo(new[] { "choice", "slot" }), "보기 칸은 ChoiceCompleted 뒤에 한 번이에요");
            log.Clear();
            Assert.That(session.BeginSlot().IsHospital, Is.True);
            session.ConfirmHospital();
            Assert.That(log, Is.EqualTo(new[] { "slot-null" }));
        }

        [Test]
        public void SlotCompletedFiresForForcedRest()
        {
            SchoolLifeSession session = NewSession(TestTables.Uniform(0, new GaugeValues()));
            ChoiceData seen = new ChoiceData();
            var count = 0;
            session.SlotCompleted += choice =>
            {
                seen = choice;
                count++;
            };
            session.Gauges.Set(GaugeType.Stamina, 20);
            session.BeginSlot();
            session.ChooseForcedRest();
            Assert.That(count, Is.EqualTo(1));
            Assert.That(seen, Is.Null);
        }

        [Test]
        public void ScheduleLeaveKeepsZeroCount()
        {
            (SchoolLifeSession school, WorkSession _) = WorkSessionTests.BeginWork(TestData.Rules(), 50);
            WorkSessionTests.Refill(school);
            Assert.That(school.HospitalPending, Is.False);
            school.ScheduleLeave();
            Assert.That(school.HospitalPending, Is.True);
            Assert.That(school.BeginSlot().IsHospital, Is.True);
            Assert.Throws<System.InvalidOperationException>(() => school.ScheduleLeave());
            school.ConfirmHospital();
            Assert.That(school.HospitalPending, Is.False);
            school.BeginSlot();
            school.Gauges.Set(GaugeType.Stamina, -100);
            school.ChooseAtPlace(Place.Work, school.PickForPlace(Place.Work));
            Assert.That(school.IsEarlyEnded, Is.False, "휴직은 0 횟수를 세지 않아요");
            Assert.That(school.HospitalPending, Is.True, "첫 0은 입원이에요");
        }

        [Test]
        public void EndWorkThenPrepYear()
        {
            (SchoolLifeSession school, WorkSession _) = WorkSessionTests.BeginWork(TestData.Rules(), 50);
            WorkSessionTests.Year(school, Place.Work);
            WorkSessionTests.Year(school, Place.Work);
            Assert.That(school.IsSchoolLifeComplete, Is.False);
            school.EndWork();
            Assert.That(school.Stage, Is.EqualTo("jobprep"));
            Assert.That(school.IsSchoolLifeComplete, Is.True);
            school.AddJobPrepYear();
            Assert.That(school.IsSchoolLifeComplete, Is.False);
            WorkSessionTests.Year(school, Place.Home);
            Assert.That(school.IsSchoolLifeComplete, Is.True);
            school.BeginWork();
            Assert.That(school.Stage, Is.EqualTo("work"));
        }

        [Test]
        public void EndWorkOnlyAtYearBoundary()
        {
            (SchoolLifeSession school, WorkSession _) = WorkSessionTests.BeginWork(TestData.Rules(), 50);
            WorkSessionTests.Year(school, Place.Work);
            WorkSessionTests.Year(school, Place.Work);
            WorkSessionTests.Slot(school, Place.Work);
            Assert.Throws<System.InvalidOperationException>(() => school.EndWork());
        }

        [Test]
        public void EndWorkOutsideWorkThrows()
        {
            SchoolLifeSession school = WorkSessionTests.FinishedJobPrep(TestData.Rules());
            Assert.Throws<System.InvalidOperationException>(() => school.EndWork(), "직장을 시작하기 전");
            school.BeginWork();
            WorkSessionTests.Year(school, Place.Home);
            school.EndWork();
            Assert.Throws<System.InvalidOperationException>(() => school.EndWork(), "이미 끝냈어요");
            Assert.That(school.WorkSlots, Is.EqualTo(GameCalendar.SlotsPerYear));
        }

        // 그 장소의 보기가 아니면 ChooseAtPlace는 칸을 끝내지 않아 SlotCompleted도 없어요. 맞으면 한 번 와요.
        [Test]
        public void SlotCompletedViaChooseAtPlace()
        {
            (SchoolLifeSession school, WorkSession _) = WorkSessionTests.BeginWork(TestData.Rules(), 50);
            var log = new System.Collections.Generic.List<ChoiceData>();
            school.SlotCompleted += log.Add;
            school.BeginSlot();
            ChoiceData pick = school.PickForPlace(Place.Work);
            Assert.That(pick.id, Is.Not.EqualTo(Places.FallbackId), "어디서나 되는 보기가 아니어야 해요");
            Assert.Throws<System.ArgumentException>(() => school.ChooseAtPlace(Place.Home, pick));
            Assert.That(log, Is.Empty);
            school.ChooseAtPlace(Place.Work, pick);
            Assert.That(log, Is.EqualTo(new[] { pick }));
        }

        // 예체능 계열은 성향을 움직이지 않아서 배율 없이 효과 그대로 들어가요.
        private static void ChooseArts(SchoolLifeSession session)
        {
            SlotStart slot = session.BeginSlot();
            session.Choose(slot.Affordable.Find(choice => choice.category == "arts"));
        }

        private static void ChooseFirstStudy(SchoolLifeSession session)
        {
            SlotStart slot = session.BeginSlot();
            session.Choose(slot.Affordable.Find(choice => choice.category == "study") ?? slot.Affordable[0]);
        }
    }
}
