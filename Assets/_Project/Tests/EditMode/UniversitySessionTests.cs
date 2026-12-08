using System;
using System.Linq;
using NUnit.Framework;
using NthLife.DataModels;
using NthLife.Gauges;
using NthLife.Life;

namespace NthLife.Tests
{
    /// <summary>
    /// 대학 상태: 학기 청구, 휴학, 병역, 졸업 (대학 4년 설계 4-3~4-6, 구현 계획 Task 5). 모든 값은 초안이에요.
    /// </summary>
    public sealed class UniversitySessionTests
    {
        private SchoolLifeSession _school;
        private AdmissionSession _admission;
        private UniversitySession _univ;

        private void Enroll(string gender = "male", int tier = 4, bool junior = false)
        {
            var effects = new GaugeValues { stamina = 5, mental = 5, health = 5 };
            _school = new SchoolLifeSession(TestTables.Uniform(0, effects), TestData.Schools(), TestData.Rules(), new FakeRandom());
            _school.Start(tier, gender, TestData.GeneralHigh);
            for (var i = 0; i < 3 * GameCalendar.SlotsPerYear; i++)
            {
                _school.Choose(_school.BeginSlot().Affordable[0]);
            }

            _admission = new AdmissionSession(_school, TestData.Schools(), TestData.Universities(),
                new FakeRandom(0.5, 0.5, 0.5, 0.5, 0.0));
            _admission.ChooseTrack("science");
            _admission.ContinueToPath();
            if (junior)
            {
                _admission.ApplyJuniorCollege();
            }
            else
            {
                MajorOption option = _admission.MajorOptions()[0];
                _admission.Apply(option.Universities[0].id, option.Major.id);
            }

            _univ = new UniversitySession(_school, _admission, TestData.Universities(), new FakeRandom());
            _univ.Begin();
        }

        // 지금 처리할 일(휴학 제안·등록금)을 모두 처리하고 청구 횟수를 돌려줘요. 휴학은 거절, 등록금은 대출로 내요.
        private int Drain()
        {
            var bills = 0;
            CampusStep step;
            while ((step = _univ.NextStep()) != CampusStep.None)
            {
                if (step == CampusStep.LeaveOffer)
                {
                    _univ.DeclineLeave();
                    continue;
                }

                _univ.SettleTerm(true, false);
                bills++;
            }

            return bills;
        }

        private int PlaySlots(int count)
        {
            var bills = 0;
            for (var i = 0; i < count; i++)
            {
                bills += Drain();
                _school.Choose(_school.BeginSlot().Affordable[0]);
            }

            return bills;
        }

        private void SetMoney(int money) => _school.AddMoney(money - _school.Money);

        [Test]
        public void BeginRequiresAdmission()
        {
            var skipped = new SchoolLifeSession(TestTables.Uniform(0, new GaugeValues()), TestData.Schools(),
                TestData.Rules(), new FakeRandom());
            skipped.Start(2, "male", TestData.GeneralHigh);
            for (var i = 0; i < 3 * GameCalendar.SlotsPerYear; i++)
            {
                skipped.Choose(skipped.BeginSlot().Affordable[0]);
            }

            var admission = new AdmissionSession(skipped, TestData.Schools(), TestData.Universities(),
                new FakeRandom(0.5, 0.5, 0.5, 0.5));
            admission.ChooseTrack("science");
            admission.ContinueToPath();
            var early = new UniversitySession(skipped, admission, TestData.Universities(), new FakeRandom());
            Assert.Throws<InvalidOperationException>(() => early.Begin());
            admission.SkipCollege();
            Assert.Throws<InvalidOperationException>(() => early.Begin());
        }

        [Test]
        public void BeginStartsUniversityWithMajorStudy()
        {
            Enroll();
            Assert.That(_univ.Started, Is.True);
            Assert.That(_school.Stage, Is.EqualTo("university"));
            Assert.That(_school.UniversityYears, Is.EqualTo(4));
            Assert.That(_univ.University.id, Is.EqualTo(_admission.EnrolledUniversityId));
            Assert.That(_univ.Major.id, Is.EqualTo(_admission.EnrolledMajorId));
            _school.BeginSlot();
            Assert.That(_school.PickForPlace(Place.School).id, Is.EqualTo("choice_univ_major_reading"));
        }

        [Test]
        public void BillAtTermStartsOnly()
        {
            Enroll();
            Assert.That(_univ.NextStep(), Is.EqualTo(CampusStep.LeaveOffer));
            _univ.DeclineLeave();
            Assert.That(_univ.NextStep(), Is.EqualTo(CampusStep.TermBill));
            _univ.SettleTerm(false, false);
            Assert.That(_univ.NextStep(), Is.EqualTo(CampusStep.None));
            _school.Choose(_school.BeginSlot().Affordable[0]);
            Assert.That(_univ.NextStep(), Is.EqualTo(CampusStep.None));
            _school.Choose(_school.BeginSlot().Affordable[0]);
            Assert.That(_univ.NextStep(), Is.EqualTo(CampusStep.TermBill));
        }

        [Test]
        public void WinterNoTuition()
        {
            Enroll();
            var steps = new CampusStep[GameCalendar.SlotsPerYear];
            for (var slot = 0; slot < GameCalendar.SlotsPerYear; slot++)
            {
                if (_univ.NextStep() == CampusStep.LeaveOffer)
                {
                    _univ.DeclineLeave();
                }

                steps[slot] = _univ.NextStep();
                PlaySlots(1);
            }

            Assert.That(steps, Is.EqualTo(new[]
            {
                CampusStep.TermBill, CampusStep.None, CampusStep.TermBill, CampusStep.None,
            }), "학기 칸(0·2칸) 시작에만 청구서가 와요. 겨울방학(3칸)에는 없어요");
        }

        [Test]
        public void WinterOpensCampus()
        {
            Enroll();
            int yearStart = _school.SlotsDone;
            Assert.That(_school.Stage, Is.EqualTo("university"));
            Assert.That(_school.SchoolClosedIn(yearStart + GameCalendar.SummerSlot), Is.True, "여름방학은 캠퍼스도 쉬어요");
            Assert.That(_school.SchoolClosedIn(yearStart + GameCalendar.WinterSlot), Is.False, "겨울은 계절학기 칸이에요");
            Assert.That(_school.SchoolClosedIn(yearStart), Is.False);
            Assert.That(_school.IsVacation(yearStart + GameCalendar.WinterSlot), Is.True, "이름표는 겨울방학이에요");
        }

        [Test]
        public void SettlingWithoutABillThrows()
        {
            Enroll();
            Drain();
            Assert.Throws<InvalidOperationException>(() => _univ.SettleTerm(false, false));
            Assert.Throws<InvalidOperationException>(() => _univ.DeclineLeave());
        }

        [Test]
        public void BillAmountsFollowTier()
        {
            Enroll(tier: 0);
            _univ.DeclineLeave();
            TermBill poor = _univ.CurrentBill();
            Assert.That(poor.Tuition, Is.EqualTo(3500000));
            Assert.That(poor.Scholarship, Is.EqualTo(3000000));
            Assert.That(poor.NetTuition, Is.EqualTo(500000));
            Enroll(tier: 4);
            _univ.DeclineLeave();
            TermBill rich = _univ.CurrentBill();
            Assert.That(rich.Scholarship, Is.EqualTo(0));
            Assert.That(rich.NetTuition, Is.EqualTo(3500000));
            Assert.That(rich.MaxLivingLoan, Is.EqualTo(2000000));
        }

        [Test]
        public void PayingCashReducesMoney()
        {
            Enroll();
            _univ.DeclineLeave();
            SetMoney(10000000);
            TermBill bill = _univ.CurrentBill();
            Assert.That(bill.MustBorrowTuition, Is.False);
            _univ.SettleTerm(false, false);
            Assert.That(_school.Money, Is.EqualTo(10000000 - bill.NetTuition));
            Assert.That(_univ.Loan.Borrowed, Is.EqualTo(0));
        }

        [Test]
        public void BorrowingTuitionLeavesMoney()
        {
            Enroll();
            _univ.DeclineLeave();
            SetMoney(10000000);
            TermBill bill = _univ.CurrentBill();
            _univ.SettleTerm(true, true);
            Assert.That(_school.Money, Is.EqualTo(12000000));
            Assert.That(_univ.Loan.Borrowed, Is.EqualTo(bill.NetTuition + 2000000));
        }

        [Test]
        public void ShortCashForcesTuitionLoan()
        {
            Enroll();
            _univ.DeclineLeave();
            SetMoney(0);
            TermBill bill = _univ.CurrentBill();
            Assert.That(bill.MustBorrowTuition, Is.True);
            _univ.SettleTerm(false, false);
            Assert.That(_school.Money, Is.EqualTo(0));
            Assert.That(_univ.Loan.Borrowed, Is.EqualTo(bill.NetTuition));
        }

        [Test]
        public void MaleSeesMilitaryFemaleDoesNot()
        {
            Enroll("male");
            SetMoney(30000000);
            Assert.That(_univ.LeaveOptions(), Has.Member(LeaveKind.Military));
            Assert.That(_univ.LeaveOptions().Count, Is.EqualTo(5));
            Enroll("female");
            SetMoney(30000000);
            Assert.That(_univ.LeaveOptions(), Has.No.Member(LeaveKind.Military));
            Assert.That(_univ.LeaveOptions(), Has.Member(LeaveKind.PartTimeYear));
            Assert.That(_univ.LeaveOptions().Count, Is.EqualTo(4));
        }

        [Test]
        public void MilitaryLeaveEffects()
        {
            Enroll("male");
            int money = _school.Money;
            _univ.TakeLeave(LeaveKind.Military);
            Assert.That(_school.Money, Is.EqualTo(money + 13050000));
            Assert.That(_univ.MilitaryServed, Is.True);
            Assert.That(_univ.NeedsMilitary, Is.False);
            Assert.That(_school.LeaveYears, Is.EqualTo(1));
            Assert.That(_univ.LeaveCount, Is.EqualTo(1));
            Assert.That(_school.SlotsDone, Is.EqualTo(3 * GameCalendar.SlotsPerYear));
            _school.Gauges.Set(GaugeType.Stamina, 109);
            _school.Choose(_school.BeginSlot().Affordable[0]);
            Assert.That(_school.Gauges.Get(GaugeType.Stamina), Is.EqualTo(110));
        }

        [Test]
        public void LanguageLeavesCostAndGain()
        {
            Enroll("female");
            SetMoney(30000000);
            _school.Gauges.Set(GaugeType.Language, 10);
            _univ.TakeLeave(LeaveKind.LanguageStudy);
            Assert.That(_school.Gauges.Get(GaugeType.Language), Is.EqualTo(40));
            Assert.That(_school.Money, Is.EqualTo(20000000));
            Enroll("female");
            SetMoney(30000000);
            _school.Gauges.Set(GaugeType.Language, 10);
            _univ.TakeLeave(LeaveKind.StudyAbroad);
            Assert.That(_school.Gauges.Get(GaugeType.Language), Is.EqualTo(50));
            Assert.That(_school.Money, Is.EqualTo(10000000));
            Enroll("female");
            SetMoney(0);
            _school.Gauges.Set(GaugeType.Language, 95);
            _univ.TakeLeave(LeaveKind.WorkingHoliday);
            Assert.That(_school.Gauges.Get(GaugeType.Language), Is.EqualTo(100));
            Assert.That(_school.Money, Is.EqualTo(13050000));
        }

        [Test]
        public void ExpensiveLeavesAreHiddenWhenMoneyIsShort()
        {
            Enroll("female");
            SetMoney(9999999);
            Assert.That(_univ.LeaveOptions(), Has.No.Member(LeaveKind.LanguageStudy));
            Assert.That(_univ.LeaveOptions(), Has.No.Member(LeaveKind.StudyAbroad));
            Assert.That(_univ.LeaveOptions(), Has.Member(LeaveKind.WorkingHoliday));
            Assert.Throws<ArgumentException>(() => _univ.TakeLeave(LeaveKind.StudyAbroad));
            SetMoney(10000000);
            Assert.That(_univ.LeaveOptions(), Has.Member(LeaveKind.LanguageStudy));
            Assert.That(_univ.LeaveOptions(), Has.No.Member(LeaveKind.StudyAbroad));
        }

        [Test]
        public void PartTimeYearGivesMoneyAndCostsStamina()
        {
            Enroll("female");
            int money = _school.Money;
            int stamina = _school.Gauges.Get(GaugeType.Stamina);
            _univ.TakeLeave(LeaveKind.PartTimeYear);
            Assert.That(_school.Money, Is.EqualTo(money + 3000000));
            Assert.That(_school.Gauges.Get(GaugeType.Stamina), Is.EqualTo(stamina - 15));
        }

        [Test]
        public void LeaveLimitIsTwo()
        {
            Enroll("female");
            _univ.TakeLeave(LeaveKind.PartTimeYear);
            PlaySlots(GameCalendar.SlotsPerYear);
            Assert.That(_univ.NextStep(), Is.EqualTo(CampusStep.LeaveOffer));
            _univ.TakeLeave(LeaveKind.PartTimeYear);
            PlaySlots(GameCalendar.SlotsPerYear);
            Assert.That(_univ.LeaveCount, Is.EqualTo(2));
            Assert.That(_univ.NextStep(), Is.EqualTo(CampusStep.TermBill));
        }

        [Test]
        public void LeaveYearDoesNotSkipBill()
        {
            Enroll("female");
            Assert.That(_univ.NextStep(), Is.EqualTo(CampusStep.LeaveOffer));
            _univ.TakeLeave(LeaveKind.PartTimeYear);
            Assert.That(_univ.NextStep(), Is.EqualTo(CampusStep.TermBill));
            _univ.SettleTerm(true, false);
            Assert.That(_univ.NextStep(), Is.EqualTo(CampusStep.None));
            Assert.Throws<InvalidOperationException>(() => _univ.TakeLeave(LeaveKind.PartTimeYear));
        }

        [Test]
        public void LeaveBeforeLastYearStillGraduates()
        {
            Enroll("female");
            int bills = PlaySlots(3 * GameCalendar.SlotsPerYear);
            Assert.That(_univ.NextStep(), Is.EqualTo(CampusStep.LeaveOffer));
            _univ.TakeLeave(LeaveKind.PartTimeYear);
            bills += PlaySlots(GameCalendar.SlotsPerYear);
            Assert.That(_univ.IsGraduated, Is.True);
            Assert.That(bills, Is.EqualTo(8));
            Assert.That(_school.UniversityYears, Is.EqualTo(4));
            Assert.That(_school.LeaveYears, Is.EqualTo(1));
        }

        [Test]
        public void FourYearCollegeBillsEightTimes()
        {
            Enroll("female");
            Assert.That(PlaySlots(4 * GameCalendar.SlotsPerYear), Is.EqualTo(8));
            Assert.That(_univ.IsGraduated, Is.True);
            Assert.That(_univ.NextStep(), Is.EqualTo(CampusStep.None));
        }

        [Test]
        public void JuniorCollegeGraduatesAfterTwoYears()
        {
            Enroll("female", junior: true);
            Assert.That(_school.UniversityYears, Is.EqualTo(2));
            Assert.That(PlaySlots(2 * GameCalendar.SlotsPerYear - 1), Is.EqualTo(4));
            Assert.That(_univ.IsGraduated, Is.False);
            Assert.That(PlaySlots(1), Is.EqualTo(0), "겨울방학 칸에는 등록금이 없어요");
            Assert.That(_univ.IsGraduated, Is.True);
            Assert.That(_univ.Major, Is.Not.Null);
        }

        [Test]
        public void NeedsMilitaryUntilServed()
        {
            Enroll("male");
            PlaySlots(4 * GameCalendar.SlotsPerYear);
            Assert.That(_univ.IsGraduated, Is.True);
            Assert.That(_univ.NeedsMilitary, Is.True);
            _univ.ServeMilitary();
            Assert.That(_univ.NeedsMilitary, Is.False);
            Assert.That(_univ.MilitaryServed, Is.True);
            Assert.That(_school.LeaveYears, Is.EqualTo(1));
            Assert.Throws<InvalidOperationException>(() => _univ.ServeMilitary());
        }

        [Test]
        public void FemaleNeverNeedsMilitary()
        {
            Enroll("female");
            PlaySlots(4 * GameCalendar.SlotsPerYear);
            Assert.That(_univ.NeedsMilitary, Is.False);
            Assert.Throws<InvalidOperationException>(() => _univ.ServeMilitary());
        }

        [Test]
        public void MaleWhoServedDuringLeaveDoesNotNeedMilitary()
        {
            Enroll("male");
            _univ.TakeLeave(LeaveKind.Military);
            PlaySlots(4 * GameCalendar.SlotsPerYear);
            Assert.That(_univ.IsGraduated, Is.True);
            Assert.That(_univ.NeedsMilitary, Is.False);
        }

        [Test]
        public void MilitaryIsNotAnOptionTwiceOrAfterServing()
        {
            Enroll("male");
            _univ.TakeLeave(LeaveKind.Military);
            Assert.That(_univ.LeaveOptions(), Has.No.Member(LeaveKind.Military));
        }

        [Test]
        public void EarlyEndIsNotGraduation()
        {
            Enroll("female");
            Drain();
            _school.Gauges.Set(GaugeType.Stamina, -100);
            _school.Gauges.Set(GaugeType.Mental, -100);
            _school.Choose(_school.BeginSlot().Affordable[0]);
            Assert.That(_school.IsEarlyEnded, Is.True);
            Assert.That(_univ.IsGraduated, Is.False);
            Assert.That(_univ.NextStep(), Is.EqualTo(CampusStep.None));
            Assert.That(_univ.NeedsMilitary, Is.False);
        }
    }
}
