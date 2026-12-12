using System;
using NUnit.Framework;
using NthLife.Core;
using NthLife.DataModels;
using NthLife.Gauges;
using NthLife.Life;

namespace NthLife.Tests
{
    /// <summary>
    /// 직장 세션: 월급날·생활비·실적·연말 결산·승진·학자금·정년 (직장 뼈대 구현 계획 Task 4, 설계 3-2~3-7, 결정 333~335).
    /// </summary>
    public sealed class WorkSessionTests
    {
        internal const int Basic = 2000000;

        // 특급 주사위가 늘 떨어지는 값이에요 (확률은 많아야 30%).
        internal const double NeverSpecial = 0.99;
        private PrototypeRulesData _rules;

        [SetUp]
        public void SetUp() => _rules = TestData.Rules();

        internal static WorkStart Start(
            Career career = Career.Office, int firstYears = 4, string grade = "C",
            Education education = Education.University)
        {
            return new WorkStart
            {
                CompanyGrade = grade, CompanyName = "테스트", Career = career, Education = education,
                BasePay = Basic, FirstPromotionYears = firstYears,
            };
        }

        private SchoolLifeSession FinishedJobPrep() => FinishedJobPrep(_rules);

        // 고교 3년과 취준 한 해를 마친 세션이에요 (WorkPhaseTests와 같아요).
        internal static SchoolLifeSession FinishedJobPrep(PrototypeRulesData rules)
        {
            var session = new SchoolLifeSession(TestData.Choices(), TestData.Schools(), rules, new FakeRandom());
            session.Start(4, "male", TestData.GeneralHigh);
            PlayRandom(session, 3 * GameCalendar.SlotsPerYear);
            session.AddJobPrepYear();
            PlayRandom(session, GameCalendar.SlotsPerYear);
            return session;
        }

        private static void PlayRandom(SchoolLifeSession session, int count)
        {
            for (var i = 0; i < count; i++)
            {
                session.Choose(session.BeginSlot().Affordable[0]);
            }
        }

        private (SchoolLifeSession school, WorkSession work) Begun(
            int ability, WorkStart start = null, LoanLedger loan = null) => BeginWork(_rules, ability, start, loan);

        // 진로 능력치를 value로 맞추고 직장을 시작해요.
        internal static (SchoolLifeSession school, WorkSession work) BeginWork(
            PrototypeRulesData rules, int ability, WorkStart start = null, LoanLedger loan = null)
        {
            SchoolLifeSession school = FinishedJobPrep(rules);
            Refill(school);
            start = start ?? Start();
            GaugeType type = JobPrepRules.CareerAbility(start.Career, start.Education);
            school.AddGauge(type, ability - school.Gauges.Get(type));
            var work = new WorkSession(school, start, loan ?? new LoanLedger());
            work.Begin();
            return (school, work);
        }

        internal static void Refill(SchoolLifeSession school)
        {
            foreach (GaugeType type in GaugeTypes.Survival)
            {
                school.Gauges.Set(type, 100);
            }
        }

        internal static void Slot(SchoolLifeSession school, Place place)
        {
            Refill(school);
            school.BeginSlot();
            school.ChooseAtPlace(place, school.PickForPlace(place));
        }

        internal static void Year(SchoolLifeSession school, Place place)
        {
            for (var i = 0; i < GameCalendar.SlotsPerYear; i++)
            {
                Slot(school, place);
            }
        }

        internal static int PassWholeYear(WorkSession work)
        {
            int total = 0;
            for (var slot = 0; slot < GameCalendar.SlotsPerYear; slot++)
            {
                total += PassSlot(work, slot);
            }

            return total;
        }

        internal static int PassSlot(WorkSession work, int slot)
        {
            int total = 0;
            for (var day = 0; day < GameCalendar.DaysIn(slot); day++)
            {
                total += work.PassDay(slot, day);
            }

            return total;
        }

        private static void SetMoney(SchoolLifeSession school, long money) => school.AddMoney(money - school.Money);

        // 결산 앞에 고를 카드를 골라요: 트랙을 골라야 하면 track, 서버 증설 제안(구현계획_개발자특화 Q2 A)은 안 함
        // (장애 수가 그대로라 세션 난수 차례가 바뀌지 않아요).
        internal static void ChooseCards(WorkSession work, WorkTrack track)
        {
            if (work.TrackPending)
            {
                work.ChooseTrack(track);
            }

            if (work.ServerOfferPending)
            {
                work.ChooseServers(false);
            }
        }

        // 시험 해면 그해 실적을 시험 점수로 넣고 결산해요 (뼈대의 "시험 자리에 실적"과 같은 값, 구현계획_승진시험 Task 3).
        // 특급 주사위는 늘 떨어져서 승진 시험이 생기기 전 테스트의 기대값이 그대로예요.
        internal static YearEndReport SettleWithExam(WorkSession work)
        {
            if (work.ExamDue)
            {
                work.RecordExam(work.Performance, new FakeRandom(NeverSpecial));
            }

            return work.Settle();
        }

        // 칸 하나를 마을 진행(TownLoop)으로 끝까지 지나요.
        private static void RunTown(SchoolLifeSession school, TownLoop loop, Place place)
        {
            Refill(school);
            Assert.That(loop.Tap(place), Is.True);
            loop.Begin();
            loop.Arrive();
            for (var i = 0; i < 2000 && !loop.TickDay(); i++)
            {
            }

            Assert.That(loop.Slot, Is.Null, "칸이 끝났어요");
        }

        [Test]
        public void BeginEntersWork()
        {
            var (school, work) = Begun(40);
            Assert.That(school.Stage, Is.EqualTo("work"));
            Assert.That(work.Level, Is.EqualTo(1));
            Assert.That(work.RankName, Is.EqualTo("사원"));
            Assert.That(work.Performance, Is.EqualTo(school.Gauges.Get(GaugeType.Language)));
            Assert.That(work.Performance, Is.EqualTo(40));
            Assert.Throws<InvalidOperationException>(() => work.Begin());
        }

        [Test]
        public void PaydayOnlyOn25th()
        {
            var (school, work) = Begun(40);
            long before = school.Money;
            int paid = 0;
            for (var d = 0; d < 122; d++)
            {
                int net = work.PassDay(0, d);
                if (net != 0)
                {
                    paid++;
                    Assert.That(net, Is.EqualTo(600000));
                }
            }

            Assert.That(paid, Is.EqualTo(4));
            Assert.That(school.Money - before, Is.EqualTo(2400000));
        }

        [Test]
        public void TwelvePaydaysPerYear()
        {
            var (_, work) = Begun(40);
            int paid = 0;
            for (var slot = 0; slot < GameCalendar.SlotsPerYear; slot++)
            {
                for (var d = 0; d < GameCalendar.DaysIn(slot); d++)
                {
                    paid += work.PassDay(slot, d) != 0 ? 1 : 0;
                }
            }

            Assert.That(paid, Is.EqualTo(12));
            Assert.That(work.PassDay(0, 0), Is.EqualTo(0));
        }

        [Test]
        public void OvertimeAndTripMovePerformance()
        {
            var (school, work) = Begun(98);
            SetMoney(school, 1000000);
            var loop = new TownLoop(school, _rules);
            RunTown(school, loop, Place.School);
            Assert.That(work.Performance, Is.EqualTo(100), "100에서 잘려요");
            // 여름 칸(62일)의 [여행]은 −5를 칸 날수에 비례해 나눠요: (−5 × 186 + 앞 칸 나머지 5) ÷ 365 → −2 (결정 397).
            RunTown(school, loop, Place.Outing);
            Assert.That(work.Performance, Is.EqualTo(98));
            RunTown(school, loop, Place.Home);
            Assert.That(work.Performance, Is.EqualTo(98));
        }

        [Test]
        public void PerformanceSplitByDays()
        {
            var (school, work) = Begun(40);
            var changes = new int[GameCalendar.SlotsPerYear];
            for (var slot = 0; slot < GameCalendar.SlotsPerYear; slot++)
            {
                int before = work.Performance;
                Slot(school, Place.Work);
                changes[slot] = work.Performance - before;
            }

            Assert.That(changes, Is.EqualTo(new[] { 5, 2, 5, 3 }), "칸 날수에 비례해요 (122·62·122·59일)");
            Assert.That(work.Performance, Is.EqualTo(40 + 3 * WorkRules.OvertimePerformance), "한 해 합계는 +15 그대로");
        }

        [Test]
        public void TripSplitByDays()
        {
            var (school, work) = Begun(60);
            SetMoney(school, 100000000);
            Year(school, Place.Outing);
            Assert.That(work.Performance, Is.EqualTo(60 + 3 * WorkRules.TripPerformance), "한 해 합계는 −15 그대로");
        }

        [Test]
        public void PerformanceCarryResetsEachYear()
        {
            var (school, work) = Begun(40);
            var deltas = new int[2];
            for (var year = 0; year < deltas.Length; year++)
            {
                int start = work.Performance;
                Slot(school, Place.Work);
                Slot(school, Place.Work);
                Slot(school, Place.Home);
                Slot(school, Place.Home);
                deltas[year] = work.Performance - start;
                work.Settle();
            }

            Assert.That(deltas[1], Is.EqualTo(deltas[0]), "실적은 해마다 새로 시작해서 앞 해의 나머지를 받지 않아요");
        }

        [Test]
        public void YearEndAfterFourSlots()
        {
            var (school, work) = Begun(40);
            for (var i = 0; i < GameCalendar.SlotsPerYear - 1; i++)
            {
                Slot(school, Place.Home);
            }

            Assert.That(work.YearEndPending, Is.False, "칸 3개로는 해가 끝나지 않아요");
            Slot(school, Place.Home);
            Assert.That(work.YearEndPending, Is.True, "겨울 칸까지 4개를 마치면 결산이에요");
        }

        [Test]
        public void WorkHasNoWinterVacation()
        {
            var (school, work) = Begun(40);
            for (var i = 0; i < GameCalendar.WinterSlot; i++)
            {
                Slot(school, Place.Home);
            }

            var loop = new TownLoop(school, _rules);
            Assert.That(school.IsVacation(school.SlotsDone), Is.True, "겨울 칸이에요");
            Assert.That(loop.IsClosed(Place.School), Is.False, "회사는 방학이 없어요");
            Assert.That(loop.Tap(Place.School), Is.True);
            Assert.That(loop.Place, Is.EqualTo(Place.Work));
            Assert.That(work.YearEndPending, Is.False);
        }

        [Test]
        public void TripClampsAtZero()
        {
            var (school, work) = Begun(2);
            SetMoney(school, 1000000);
            Slot(school, Place.Outing);
            Assert.That(work.Performance, Is.EqualTo(0));
        }

        [Test]
        public void HospitalDaysStillPay()
        {
            var (school, work) = Begun(40);
            school.Gauges.Set(GaugeType.Stamina, -100);
            school.Choose(school.BeginSlot().Affordable[0]);
            int performance = work.Performance;
            Assert.That(school.BeginSlot().IsHospital, Is.True);
            long before = school.Money;
            Assert.That(PassSlot(work, 0), Is.EqualTo(2400000));
            school.ConfirmHospital();
            Assert.That(school.Money - before, Is.EqualTo(2400000));
            Assert.That(work.Performance, Is.EqualTo(performance));
        }

        [Test]
        public void CareerFilter()
        {
            var (office, _) = Begun(40);
            Assert.That(office.HasAnyAt(Place.Academy, "work"), Is.False);
            office.BeginSlot();
            Assert.That(office.PickForPlace(Place.HomeStudy).id, Is.EqualTo(WorkSession.StudyLanguageId));

            var (developer, _) = Begun(40, Start(Career.Developer));
            Assert.That(developer.HasAnyAt(Place.Academy, "work"), Is.True);
            developer.BeginSlot();
            Assert.That(developer.PickForPlace(Place.HomeStudy).id, Is.EqualTo(WorkSession.StudyCodingId));
            Assert.That(developer.PickForPlace(Place.Academy).id, Is.EqualTo(WorkSession.SideJobId));
        }

        [Test]
        public void DevChoicesFilter()
        {
            string[] ids = { WorkSession.RefactorId, WorkSession.BlogId, WorkSession.AppId };
            var (officeSchool, office) = Begun(40);
            var (_, developer) = Begun(40, Start(Career.Developer));
            Assert.That(officeSchool.HasAnyAt(Place.Academy, "work"), Is.False);
            foreach (string id in ids)
            {
                ChoiceData choice = Array.Find(TestData.Choices().choices, c => c.id == id);
                Assert.That(office.Allows(choice), Is.False, id);
                Assert.That(developer.Allows(choice), Is.True, id);
            }

            ChoiceData language = Array.Find(TestData.Choices().choices, c => c.id == WorkSession.StudyLanguageId);
            Assert.That(developer.Allows(language), Is.False);
        }

        [Test]
        public void StudyMatchesCareerAbility()
        {
            Assert.That(Begun(40).work.StudyId, Is.EqualTo(WorkSession.StudyLanguageId));
            Assert.That(Begun(40, Start(Career.Developer)).work.StudyId, Is.EqualTo(WorkSession.StudyCodingId));
            var (highOffice, work) = Begun(40, Start(Career.Office, education: Education.HighSchool));
            Assert.That(work.StudyId, Is.EqualTo(WorkSession.StudyTechnicalId));
            highOffice.BeginSlot();
            Assert.That(highOffice.PickForPlace(Place.HomeStudy).id, Is.EqualTo(WorkSession.StudyTechnicalId));
            // 결정 364: 고졸 개발자도 기술 공부예요.
            var (highDeveloper, devWork) = Begun(40, Start(Career.Developer, education: Education.HighSchool));
            Assert.That(devWork.StudyId, Is.EqualTo(WorkSession.StudyTechnicalId));
            highDeveloper.BeginSlot();
            Assert.That(highDeveloper.PickForPlace(Place.HomeStudy).id, Is.EqualTo(WorkSession.StudyTechnicalId));
            Assert.That(highDeveloper.PickForPlace(Place.Academy).id, Is.EqualTo(WorkSession.SideJobId));
        }

        [Test]
        public void HighSchoolStudyRaisesPerformanceBase()
        {
            var (school, work) = Begun(40, Start(Career.Office, education: Education.HighSchool));
            var gains = new int[GameCalendar.SlotsPerYear];
            for (var slot = 0; slot < gains.Length; slot++)
            {
                int before = school.Gauges.Get(GaugeType.Technical);
                Slot(school, Place.HomeStudy);
                gains[slot] = school.Gauges.Get(GaugeType.Technical) - before;
            }

            Assert.That(gains, Is.EqualTo(new[] { 2, 1, 2, 1 }), "칸 날수에 비례해요 (결정 390)");
            Assert.That(school.Gauges.Get(GaugeType.Technical), Is.EqualTo(46), "앞 3칸 +5, 4칸 +6");
            work.Settle();
            Assert.That(work.Performance, Is.EqualTo(school.Gauges.Get(GaugeType.Technical)), "다음 해 시작 실적");
        }

        [Test]
        public void YearEndShowsOnce()
        {
            var (school, work) = Begun(40);
            Assert.That(work.YearEndPending, Is.False);
            Year(school, Place.Home);
            Assert.That(work.YearEndPending, Is.True);
            work.Settle();
            Assert.That(work.YearEndPending, Is.False);
            Assert.Throws<InvalidOperationException>(() => work.Settle());
            Slot(school, Place.Home);
            Assert.That(work.YearEndPending, Is.False);
        }

        [Test]
        public void PreviewDoesNotChange()
        {
            var loan = new LoanLedger();
            loan.Borrow(10000000);
            var (school, work) = Begun(90, null, loan);
            Year(school, Place.Home);
            PassWholeYear(work);
            long money = school.Money;
            YearEndReport first = work.Preview();
            YearEndReport second = work.Preview();
            Assert.That(school.Money, Is.EqualTo(money));
            Assert.That(work.Level, Is.EqualTo(1));
            Assert.That(loan.Balance, Is.EqualTo(10000000));
            AssertSame(first, second);
            Assert.That(first.Bonus, Is.EqualTo(1500000));
            Assert.That(first.YearPay, Is.EqualTo(24000000));
            Assert.That(first.YearLiving, Is.EqualTo(16800000));
            AssertSame(first, work.Settle());
        }

        private static void AssertSame(YearEndReport a, YearEndReport b)
        {
            Assert.That(b.Bonus, Is.EqualTo(a.Bonus));
            Assert.That(b.Promotion, Is.EqualTo(a.Promotion));
            Assert.That(b.NewRank, Is.EqualTo(a.NewRank));
            Assert.That(b.Learning, Is.EqualTo(a.Learning));
            Assert.That(b.Interest, Is.EqualTo(a.Interest));
            Assert.That(b.Repaid, Is.EqualTo(a.Repaid));
            Assert.That(b.LoanLeft, Is.EqualTo(a.LoanLeft));
            Assert.That(b.YearPay, Is.EqualTo(a.YearPay));
            Assert.That(b.YearLiving, Is.EqualTo(a.YearLiving));
            Assert.That(b.Severance, Is.EqualTo(a.Severance));
            Assert.That(b.Retired, Is.EqualTo(a.Retired));
        }

        [Test]
        public void PromotedAfterMinYears()
        {
            var (school, work) = Begun(84);
            for (var year = 1; year <= 3; year++)
            {
                Year(school, Place.Home);
                Assert.That(SettleWithExam(work).Promotion, Is.EqualTo(PromotionOutcome.NotYet), $"{year}번째");
            }

            Year(school, Place.Home);
            YearEndReport report = SettleWithExam(work);
            Assert.That(report.Promotion, Is.EqualTo(PromotionOutcome.Promoted));
            Assert.That(report.NewRank, Is.EqualTo("대리"));
            Assert.That(work.Level, Is.EqualTo(2));
            Assert.That(work.RankName, Is.EqualTo("대리"));
            Assert.That(work.YearsInRank, Is.EqualTo(0));
            Assert.That(work.MonthlyPay, Is.EqualTo(2500000));
        }

        [Test]
        public void PromotionPayStartsNextYear()
        {
            var (school, work) = Begun(84, Start(firstYears: 1));
            Year(school, Place.Home);
            Assert.That(PassWholeYear(work), Is.EqualTo(12 * 600000));
            Assert.That(SettleWithExam(work).Promotion, Is.EqualTo(PromotionOutcome.Promoted));
            Year(school, Place.Home);
            Assert.That(PassWholeYear(work), Is.EqualTo(12 * 750000));
        }

        [Test]
        public void MissedBelowLine()
        {
            var (school, work) = Begun(83, Start(firstYears: 1));
            Year(school, Place.Home);
            YearEndReport report = SettleWithExam(work);
            Assert.That(report.Promotion, Is.EqualTo(PromotionOutcome.Missed));
            Assert.That(work.Level, Is.EqualTo(1));
            Assert.That(report.NewRank, Is.EqualTo("사원"));
            Assert.That(work.YearsInRank, Is.EqualTo(1));
        }

        [Test]
        public void LearningRaisesCareerAbility()
        {
            var (school, work) = Begun(50);
            Year(school, Place.Home);
            YearEndReport report = work.Settle();
            Assert.That(report.Learning, Is.EqualTo(2));
            Assert.That(school.Gauges.Get(GaugeType.Language), Is.EqualTo(52));
            Assert.That(work.Performance, Is.EqualTo(52));
        }

        [Test]
        public void RepayWithInterest()
        {
            var loan = new LoanLedger();
            loan.Borrow(10000000);
            var (school, work) = Begun(50, null, loan);
            Year(school, Place.Home);
            SetMoney(school, 5000000);
            YearEndReport report = work.Settle();
            Assert.That(report.Interest, Is.EqualTo(170000));
            Assert.That(report.Repaid, Is.EqualTo(2400000));
            Assert.That(report.LoanLeft, Is.EqualTo(7770000));
            Assert.That(loan.Balance, Is.EqualTo(7770000));
            Assert.That(school.Money, Is.EqualTo(2600000));
        }

        [Test]
        public void RepayPercentChangesAmount()
        {
            var loan = new LoanLedger();
            loan.Borrow(10000000);
            var (school, work) = Begun(50, null, loan);
            work.SetRepayPercent(20);
            Year(school, Place.Home);
            SetMoney(school, 9000000);
            Assert.That(work.Settle().Repaid, Is.EqualTo(4800000));
            Assert.Throws<ArgumentOutOfRangeException>(() => work.SetRepayPercent(15));
            Assert.That(work.RepayPercent, Is.EqualTo(20));
        }

        [Test]
        public void RepayNeverMakesMoneyNegative()
        {
            var loan = new LoanLedger();
            loan.Borrow(10000000);
            var (school, work) = Begun(50, null, loan);
            Year(school, Place.Home);
            SetMoney(school, 100000);
            YearEndReport report = work.Settle();
            Assert.That(report.Repaid, Is.EqualTo(100000));
            Assert.That(school.Money, Is.EqualTo(0));
            Assert.That(loan.Balance, Is.EqualTo(10070000));
            Assert.That(report.LoanLeft, Is.EqualTo(10070000));
        }

        [TestCase(0L, true)]
        [TestCase(5000000L, false)]
        public void RepayShortFlag(long money, bool expectShort)
        {
            var loan = new LoanLedger();
            loan.Borrow(10000000);
            var (school, work) = Begun(50, null, loan);
            Year(school, Place.Home);
            SetMoney(school, money);
            Assert.That(work.Preview().RepayShort, Is.EqualTo(expectShort), "미리 보기도 같은 값이에요");
            Assert.That(work.Settle().RepayShort, Is.EqualTo(expectShort));
        }

        [Test]
        public void RepayShortIsFalseWithoutLoan()
        {
            var (school, work) = Begun(50);
            Year(school, Place.Home);
            SetMoney(school, 0);
            Assert.That(work.Settle().RepayShort, Is.False);
        }

        [Test]
        public void RetireAt60()
        {
            SchoolLifeSession school = FinishedJobPrep();
            for (var i = 0; i < 38; i++)
            {
                school.AddLeaveYear();
            }

            school.AddGauge(GaugeType.Language, 50 - school.Gauges.Get(GaugeType.Language));
            var work = new WorkSession(school, Start(), new LoanLedger());
            work.Begin();
            Assert.That(school.Age, Is.EqualTo(59));
            Year(school, Place.Home);
            Assert.That(school.Age, Is.EqualTo(60));
            long before = school.Money;
            YearEndReport report = work.Settle();
            Assert.That(report.Retired, Is.True);
            Assert.That(work.IsRetired, Is.True);
            Assert.That(report.Severance, Is.EqualTo(work.MonthlyPay * work.TotalYears));
            Assert.That(school.Money - before, Is.EqualTo(report.Severance));
            Assert.That(work.YearEndPending, Is.False);
            Assert.That(work.PassDay(0, 24), Is.EqualTo(0));
        }

        [Test]
        public void DetachStopsListening()
        {
            var (school, work) = Begun(40);
            Assert.That(school.HasAnyAt(Place.Academy, "work"), Is.False);
            work.Detach();
            Assert.That(school.HasAnyAt(Place.Academy, "work"), Is.True, "거르기가 풀려요");
            Slot(school, Place.Work);
            Assert.That(work.Performance, Is.EqualTo(40));
            work.Dispose();
        }

        [Test]
        public void PlaysToRetirement()
        {
            SchoolLifeSession school = FinishedJobPrep();
            for (var i = 0; i < 3; i++)
            {
                school.AddLeaveYear();
            }

            var work = new WorkSession(school, Start(), new LoanLedger());
            work.Begin();
            Assert.That(school.Age, Is.EqualTo(24));
            for (var year = 0; year < 50 && !work.IsRetired; year++)
            {
                Year(school, Place.Work);
                PassWholeYear(work);
                Assert.DoesNotThrow(() => SettleWithExam(work));
            }

            Assert.That(work.IsRetired, Is.True);
            Assert.That(work.TotalYears, Is.EqualTo(36));
            Assert.That(work.Level, Is.GreaterThanOrEqualTo(2));
            Assert.That(school.Money, Is.GreaterThan(0));
        }

        [Test]
        public void CreditDoesNotClamp()
        {
            var (school, work) = Begun(40);
            SetMoney(school, int.MaxValue - 100L);
            int net = 0;
            for (var d = 0; d < 122 && net == 0; d++)
            {
                net = work.PassDay(0, d);
            }

            Assert.That(net, Is.GreaterThan(100), "월급날이 있어요");
            Assert.That(school.Money, Is.EqualTo(int.MaxValue - 100L + net));
            Assert.That(school.Money, Is.GreaterThan((long)int.MaxValue));
        }

        [Test]
        public void RepayCappedWithLongMoney()
        {
            var loan = new LoanLedger();
            loan.Borrow(10000000);
            var (school, work) = Begun(50, null, loan);
            Year(school, Place.Home);
            SetMoney(school, 3000000000L);
            YearEndReport report = work.Preview();
            int wanted = WorkRules.RepayAmount(work.MonthlyPay, work.RepayPercent);
            Assert.That(report.Repaid, Is.EqualTo(Math.Min(wanted, 10000000 + report.Interest)));
            Assert.That(report.Repaid, Is.EqualTo(2400000));
            SetMoney(school, 0);
            Assert.That(work.Preview().Bonus, Is.EqualTo(0));
            Assert.That(work.Preview().Repaid, Is.EqualTo(0), "돈 0·성과급 0이면 갚지 않아요");
        }

        [Test]
        public void OfficeBreakupCutsNextSlot()
        {
            var (school, work) = Begun(40);
            var changes = new int[GameCalendar.SlotsPerYear];
            for (var slot = 0; slot < GameCalendar.SlotsPerYear; slot++)
            {
                int before = work.Performance;
                if (slot == 0)
                {
                    work.OfficeBreakup();
                }

                Slot(school, Place.Work);
                changes[slot] = work.Performance - before;
            }

            Assert.That(changes, Is.EqualTo(new[] { 4, 2, 5, 3 }), "다음 한 칸만 +5가 +4로 줄어요 (정수 버림)");
        }

        [Test]
        public void MoneyPassesIntMaxOnBestPath()
        {
            WorkStart best = Start(Career.Developer, 4, "S");
            best.BasePay = 5367120;
            var (school, work) = Begun(100, best);
            for (var i = 0; i < 3; i++)
            {
                school.AddLeaveYear();
            }

            for (var year = 0; year < 50 && !work.IsRetired; year++)
            {
                Year(school, Place.Work);
                PassWholeYear(work);
                ChooseCards(work, WorkTrack.Tech); // 기술 트랙이라야 5단계 CTO 3.0이에요
                SettleWithExam(work);
            }

            Assert.That(work.IsRetired, Is.True);
            Assert.That(work.Level, Is.EqualTo(WorkRules.TopLevel));
            Assert.That(school.Money, Is.GreaterThan(0));
            Assert.That(school.Money, Is.GreaterThan((long)int.MaxValue), "int 최댓값에서 멈추지 않아요 (결정 355)");
        }

        // ---- 육아휴직 칸 (결정 472·481, F21, 구현계획_가족 Task 7) ----

        // 보기 없이 흐르는 육아 칸 하나를 지나요.
        internal static void ParentingSlot(SchoolLifeSession school)
        {
            Assert.That(school.BeginSlot().IsParenting, Is.True, "육아 칸이에요");
            school.ConfirmParenting();
        }

        // 그 칸의 월급날마다 받은 순수입이에요.
        private static System.Collections.Generic.List<int> Paydays(WorkSession work, int slot)
        {
            var pays = new System.Collections.Generic.List<int>();
            for (var d = 0; d < GameCalendar.DaysIn(slot); d++)
            {
                int net = work.PassDay(slot, d);
                if (net > 0)
                {
                    pays.Add(net);
                }
            }

            return pays;
        }

        // 휴직 동안 월급날에는 월급 대신 휴직 급여(월 상한, 월급보다 많지 않게)를 받고 생활비 70%도 거기서 떼요.
        [Test]
        public void LeaveReplacesSalary()
        {
            WorkStart start = Start();
            start.BasePay = 3_000_000;
            var (school, work) = Begun(50, start);
            work.StartParentalLeave(0);
            Assert.That(work.OnParentalLeave, Is.False, "0칸이면 아무것도 안 해요");

            work.StartParentalLeave(2);
            Assert.That(work.ParentalSlotsLeft, Is.EqualTo(2));
            school.BeginSlot();
            Assert.Throws<InvalidOperationException>(() => work.StartParentalLeave(1), "칸 사이에만");
            Assert.That(Paydays(work, 0), Is.EqualTo(new[] { 750_000, 750_000, 750_000, 600_000 }),
                "1~3달 250만, 4달 200만의 30%");
            school.ConfirmParenting();
            ParentingSlot(school);
            Assert.That(work.OnParentalLeave, Is.False);
            Assert.That(PassSlot(work, 2), Is.EqualTo(4 * WorkRules.NetPay(3_000_000)), "2칸 뒤 다시 월급");
        }

        // 결정 472: 육아 칸은 게이지 자연 감소만 있고 회복·실적·번아웃 세기가 없어요.
        [Test]
        public void LeaveSlotNoRecovery()
        {
            var (school, work) = Begun(50);
            Refill(school);
            school.Gauges.Set(GaugeType.Mental, WorkRules.BurnoutMental - 10);
            work.StartParentalLeave(1);
            int performance = work.Performance;
            int ability = school.Gauges.Get(GaugeType.Language);

            SlotStart slot = school.BeginSlot();
            Assert.That(slot.IsParenting && slot.Options.Count == 0, Is.True);
            Assert.That(work.OnParentalLeave, Is.True, "이 칸에는 직장 사건을 띄우지 않아요");
            int stamina = school.Gauges.Get(GaugeType.Stamina);
            Assert.That(stamina, Is.LessThan(100), "자연 감소");
            school.ConfirmParenting();

            Assert.That(school.Gauges.Get(GaugeType.Stamina), Is.EqualTo(stamina), "회복 없음");
            Assert.That(work.Performance, Is.EqualTo(performance));
            Assert.That(school.Gauges.Get(GaugeType.Language), Is.EqualTo(ability));
            Assert.That(work.BurnoutStreak, Is.EqualTo(0), "육아 칸은 번아웃을 세지 않아요");
            Assert.That(work.ParentalSlotsLeft, Is.EqualTo(0));
            Assert.That(school.BeginSlot().IsParenting, Is.False);
        }

        private const int LeaveExam = 50;

        // 시험을 50점으로 보고, 그 해 심사에 쓰인 실적이 performance일 때의 점수와 같은지 봐요.
        private static void AssertReviewedWith(WorkSession work, int performance)
        {
            work.RecordExam(LeaveExam, new FakeRandom(NeverSpecial));
            double expected = WorkRules.PromotionScore(performance, work.Reputation, work.BossFavor, LeaveExam);
            Assert.That(work.Preview().Score, Is.EqualTo(expected));
        }

        // 결정 481: 일한 칸 2 + 육아 칸 2이면 심사는 그 해 쌓인 몫(실적 − 시작값)을 2배로 봐요. 결정 483: 성과급은 늘리지
        // 않은 실적으로 셈해요.
        [Test]
        public void LeaveYearReviewScaled()
        {
            var (school, work) = Begun(60, Start(firstYears: 1));
            Slot(school, Place.Work);
            Slot(school, Place.Work);
            int gain = work.Performance - 60;
            Assert.That(gain, Is.GreaterThan(0));
            work.StartParentalLeave(2);
            ParentingSlot(school);
            ParentingSlot(school);

            Assert.That(work.Preview().Bonus, Is.EqualTo(WorkRules.Bonus(work.MonthlyPay, work.Performance)));
            AssertReviewedWith(work, 60 + gain * 2);
        }

        // 해를 넘는 휴직은 해마다 따로 세요: 두 칸씩 나뉘면 두 해 모두 2배예요 (첫해는 특급 심사 해, 둘째 해는 정규 해).
        [Test]
        public void LeaveAcrossYearsCountsEachYear()
        {
            var (school, work) = Begun(60, Start(firstYears: 2));
            Slot(school, Place.Work);
            Slot(school, Place.Work);
            work.StartParentalLeave(4);
            ParentingSlot(school);
            ParentingSlot(school);
            AssertReviewedWith(work, 60 + (work.Performance - 60) * 2);
            Assert.That(work.Settle().Promotion, Is.EqualTo(PromotionOutcome.NotYet));

            int start = work.Performance;
            ParentingSlot(school);
            ParentingSlot(school);
            Slot(school, Place.Work);
            Slot(school, Place.Work);
            AssertReviewedWith(work, start + (work.Performance - start) * 2);
        }

        // 네 칸 모두 육아 칸이면 그 해 심사가 없어요: 시험도 없고 직급·근속·연속 누락·독기가 그대로예요 (결정 418과 같음).
        // 결정 483: 그 해 성과급은 0이에요 (실적 80이라 보통 해면 성과급이 있고 승진해요).
        [Test]
        public void AllParentingYearHasNoReview()
        {
            var (school, work) = Begun(80, Start(firstYears: 1));
            work.StartParentalLeave(4);
            for (var i = 0; i < GameCalendar.SlotsPerYear; i++)
            {
                ParentingSlot(school);
            }

            Assert.That(work.YearEndPending && !work.ExamDue, Is.True);
            YearEndReport report = work.Settle();
            Assert.That(report.Bonus, Is.EqualTo(0));
            Assert.That(report.Promotion, Is.EqualTo(PromotionOutcome.NotYet));
            Assert.That(report.Score, Is.EqualTo(0));
            Assert.That(work.Level, Is.EqualTo(1));
            Assert.That(work.YearsInRank, Is.EqualTo(0));
            Assert.That(work.MissStreak, Is.EqualTo(0));
            Assert.That(work.Grit, Is.False);
        }

        // 결정 482: 휴직을 고른 칸 끝에 입원이 잡혔으면 입원 칸이 먼저예요. 그 칸 월급날은 월급이고 휴직 달 수를 세지 않아요.
        // 휴직은 입원 칸 뒤에 이어지고 그때 첫 달부터 250만 상한이에요.
        [Test]
        public void HospitalSlotPaysSalaryDuringLeave()
        {
            WorkStart start = Start();
            start.BasePay = 3_000_000;
            var (school, work) = Begun(50, start);
            school.ScheduleLeave();
            work.StartParentalLeave(1);

            Assert.That(school.BeginSlot().IsHospital, Is.True);
            Assert.That(Paydays(work, 0), Is.EqualTo(new[] { 900_000, 900_000, 900_000, 900_000 }), "월급 300만의 30%");
            school.ConfirmHospital();
            Assert.That(work.ParentalSlotsLeft, Is.EqualTo(1));
            Assert.That(school.BeginSlot().IsParenting, Is.True);
            Assert.That(Paydays(work, 1), Is.EqualTo(new[] { 750_000, 750_000 }), "휴직 1·2달 250만의 30%");
            school.ConfirmParenting();
            Assert.That(work.OnParentalLeave, Is.False);
        }

        // 결정 484: 육아휴직을 시작하면 번아웃 연속이 0이에요 (여행과 같아요).
        [Test]
        public void LeaveResetsBurnout()
        {
            var (school, work) = Begun(50);
            WorkLeaveTests.EndSlot(school, Place.Home, WorkRules.BurnoutMental - 1);
            Assert.That(work.BurnoutStreak, Is.EqualTo(1));
            work.StartParentalLeave(0);
            Assert.That(work.BurnoutStreak, Is.EqualTo(1), "0칸이면 아무것도 안 해요");

            work.StartParentalLeave(1);

            Assert.That(work.BurnoutStreak, Is.EqualTo(0));
        }

        // F21 ③: 육아 칸이 남은 채 사직하면 남은 칸을 비워요. 재입사해도 돌아오지 않아요.
        [Test]
        public void ResignDropsLeave()
        {
            var (school, work) = Begun(50);
            for (var i = 0; i < 3; i++)
            {
                Slot(school, Place.Home);
            }

            work.StartParentalLeave(2);
            ParentingSlot(school);
            work.RequestResign();
            SettleWithExam(work);

            Assert.That(work.Resigned, Is.True);
            Assert.That(work.ParentalSlotsLeft, Is.EqualTo(0));
            Assert.That(work.OnParentalLeave, Is.False);
            Assert.That(school.ParentingPending, Is.False);
            school.AddJobPrepYear();
            Year(school, Place.Home);
            work.Rejoin(Start(grade: "E"));
            Assert.That(work.ParentalSlotsLeft, Is.EqualTo(0));
            Assert.That(school.BeginSlot().IsParenting, Is.False);
        }
    }
}
