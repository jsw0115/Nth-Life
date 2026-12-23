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
        private PrototypeRulesData _rules;

        private void Enroll(string gender = "male", int tier = 4, bool junior = false, PrototypeRulesData rules = null)
        {
            var effects = new GaugeValues { stamina = 5, mental = 5, health = 5 };
            _rules = rules ?? TestData.Rules();
            _school = new SchoolLifeSession(TestTables.Uniform(0, effects), TestData.Schools(), _rules,
                new FakeRandom());
            _school.Start(tier, gender, TestData.GeneralHigh);
            for (var i = 0; i < 3 * GameCalendar.SlotsPerYear; i++)
            {
                _school.Choose(_school.BeginSlot().Affordable[0]);
            }

            _admission = new AdmissionSession(_school, TestData.Schools(), TestData.Universities(),
                new FakeRandom(0.0), new PlayRandom());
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

        private void SetMoney(long money) => _school.AddMoney(money - _school.Money);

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
                new FakeRandom(), new PlayRandom());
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
            Assert.That(_univ.NextStep(), Is.EqualTo(CampusStep.TermBill), "첫해에는 휴학을 묻지 않아요 (게시판 6)");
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
            Assert.That(rich.FamilyHelp, Is.EqualTo(3500000)); // 결정 659: 가장 넉넉한 집은 다 내 줘요
            Assert.That(rich.NetTuition, Is.EqualTo(0));
            Assert.That(rich.MaxLivingLoan, Is.EqualTo(2000000));
        }

        [Test]
        public void PayingCashReducesMoney()
        {
            Enroll(tier: 3); // 낼 돈이 있는 형편이에요 (결정 659)
            _univ.DeclineLeave();
            SetMoney(10000000);
            TermBill bill = _univ.CurrentBill();
            Assert.That(bill.MustBorrowTuition, Is.False);
            _univ.SettleTerm(false, false);
            Assert.That(_school.Money, Is.EqualTo(10000000 - bill.NetTuition));
            Assert.That(_univ.Loan.Borrowed, Is.EqualTo(0));
        }

        // 섞어 내기: 가진 돈을 먼저 내고 모자란 만큼만 대출이에요 (게시판 21).
        [Test]
        public void MixedPaymentUsesCashFirst()
        {
            Enroll(tier: 3); // 낼 돈이 있는 형편이에요 (결정 659)
            _univ.DeclineLeave();
            SetMoney(1000000);
            TermBill bill = _univ.CurrentBill();
            _univ.SettleTermMixed(false);
            Assert.That(_school.Money, Is.EqualTo(0));
            Assert.That(_univ.Loan.Borrowed, Is.EqualTo(bill.NetTuition - 1000000));
            Assert.That(_univ.NextStep(), Is.Not.EqualTo(CampusStep.TermBill));
        }

        [Test]
        public void BorrowingTuitionLeavesMoney()
        {
            Enroll(tier: 3); // 낼 돈이 있는 형편이에요 (결정 659)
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
            Enroll(tier: 3); // 낼 돈이 있는 형편이에요 (결정 659)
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
            long money = _school.Money;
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
            long money = _school.Money;
            int stamina = _school.Gauges.Get(GaugeType.Stamina);
            _univ.TakeLeave(LeaveKind.PartTimeYear);
            Assert.That(_school.Money, Is.EqualTo(money + UniversityRules.PartTimeYearPay));
            Assert.That(_school.Gauges.Get(GaugeType.Stamina), Is.EqualTo(stamina - 15));
        }

        // 첫해에는 안 묻고, 거절하면 한 해 쉬었다 물어요 (게시판 6). 거절한 해는 저장에 남아요.
        [Test]
        public void LeaveIsAskedFromTheSecondYearAndRestsAfterRefusal()
        {
            Enroll("female");
            var asked = new bool[4];
            for (var year = 0; year < asked.Length; year++)
            {
                asked[year] = _univ.NextStep() == CampusStep.LeaveOffer;
                PlaySlots(GameCalendar.SlotsPerYear);
            }

            Assert.That(asked, Is.EqualTo(new[] { false, true, false, true }));
        }

        [Test] // 1학기·2학기만 학점을 세요 (게시판 22)
        public void OnlyTermSlotsAreGraded()
        {
            Enroll("female");
            PlaySlots(GameCalendar.SlotsPerYear);
            Assert.That(_univ.ToSave().grade_terms, Is.EqualTo(2));
            Assert.That(_univ.Grade, Is.Not.Null);
        }

        [Test] // 바로 앞 학기가 A면 성적 장학금 50만 원이 따로 붙고, 아니면 안 붙어요 (91차 668)
        public void MeritScholarshipFollowsTheLastTermOnly()
        {
            Enroll("female", tier: 3); // 낼 돈이 남는 형편이에요 (결정 659)
            TermBill plain = _univ.CurrentBill();
            UniversitySaveData data = _univ.ToSave();
            data.grade_points = UniversityRules.GradeAPoints;
            data.grade_terms = 1;
            data.grade_last = UniversityRules.GradeAPoints;
            TermBill merit = Resumed(data).CurrentBill();
            Assert.That(merit.Merit, Is.EqualTo(500_000));
            Assert.That(merit.Scholarship, Is.EqualTo(plain.Scholarship), "국가장학금은 그대로예요");
            Assert.That(merit.NetTuition, Is.EqualTo(plain.NetTuition - 500_000));
            data.grade_last = UniversityRules.GradeAPoints - 1;
            TermBill other = Resumed(data).CurrentBill();
            Assert.That(other.Merit, Is.EqualTo(0));
            Assert.That(other.NetTuition, Is.EqualTo(plain.NetTuition));
        }

        // 집에서 내 주는 몫을 먼저 빼고, 성적 장학금은 남은 돈까지만 붙어요 (결정 659·668).
        [TestCase(0, 0, 500_000, 0)]
        [TestCase(3, 1_500_000, 500_000, 1_000_000)]
        [TestCase(4, 3_500_000, 0, 0)]
        public void FamilyShareComesBeforeTheMeritScholarship(int tier, int family, int merit, int net)
        {
            Enroll("female", tier: tier);
            UniversitySaveData data = _univ.ToSave();
            data.grade_points = data.grade_last = UniversityRules.GradeAPoints;
            data.grade_terms = 1;
            TermBill bill = Resumed(data).CurrentBill();
            Assert.That((bill.FamilyHelp, bill.Merit, bill.NetTuition), Is.EqualTo((family, merit, net)));
        }

        private UniversitySession Resumed(UniversitySaveData data)
        {
            var univ = new UniversitySession(_school, _admission, TestData.Universities(), new FakeRandom());
            univ.Restore(data);
            return univ;
        }

        [Test] // 전공 공부 A, 다른 공부 B, 그 밖 C. 평균 3.5부터 A, 2.5부터 B (91차 668)
        public void TermPointsAndLetters()
        {
            var major = new ChoiceData { id = "choice_univ_major_reading", category = "study" };
            Assert.That(UniversityRules.TermPoints(major), Is.EqualTo(UniversityRules.GradeAPoints));
            var other = new ChoiceData { category = "study" };
            Assert.That(UniversityRules.TermPoints(other), Is.EqualTo(UniversityRules.GradeBPoints));
            Assert.That(UniversityRules.TermPoints(null), Is.EqualTo(UniversityRules.GradeCPoints));
            Assert.That(UniversityRules.GradeLetter(3.5), Is.EqualTo('A'));
            Assert.That(UniversityRules.GradeLetter(2.5), Is.EqualTo('B'));
            Assert.That(UniversityRules.GradeLetter(2.4), Is.EqualTo('C'));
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
            PlaySlots(GameCalendar.SlotsPerYear);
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

        // 용돈이 0이라 돈 이월이 0에서 시작해요 (용돈과 비용이 같은 돈 이월을 써요).
        private static PrototypeRulesData NoAllowanceRules()
        {
            PrototypeRulesData rules = TestData.Rules();
            rules.allowance_per_slot = new int[rules.allowance_per_slot.Length];
            return rules;
        }

        private static int WinterShare(int value) =>
            (int)((long)value * SlotWeight.Numerator(GameCalendar.WinterSlot) / SlotWeight.Denominator
                / SlotWeight.MoneyUnit) * SlotWeight.MoneyUnit;

        // 대학 한 해의 칸 하나를 지나요. 겨울은 계절학기(seasonal)나 집을 골라요. 그 밖의 칸은 첫 보기예요.
        private int PlayUniversitySlots(int count, bool seasonal)
        {
            int bills = 0;
            for (int i = 0; i < count; i++)
            {
                bills += Drain();
                SetMoney(30000000);
                bool winter = _school.SlotInYear == GameCalendar.WinterSlot;
                SlotStart start = _school.BeginSlot();
                if (winter)
                {
                    PlayWinterSlot(seasonal);
                }
                else
                {
                    _school.Choose(start.Affordable[0]);
                }
            }

            return bills;
        }

        // 막 시작한 겨울 칸에서 계절학기(seasonal)나 집을 골라요.
        private void PlayWinterSlot(bool seasonal)
        {
            Place place = seasonal ? Place.School : Place.Home;
            ChoiceData pick = _school.PickForPlace(place);
            Assert.That(pick.id, Is.EqualTo(seasonal ? UniversityRules.SeasonalTermId : Places.FallbackId));
            _school.ChooseAtPlace(place, pick);
        }

        private static void FinishSlot(TownLoop loop)
        {
            loop.Arrive();
            while (!loop.TickDay())
            {
            }
        }

        // 대학 1년차 1학기(선택 칸)~2학기를 지나 겨울방학 칸 앞(칸 사이)에 서요. 2학기 칸은 캠퍼스에서 보내요.
        private TownLoop LoopBeforeWinter()
        {
            TownLoop loop = LoopInFall();
            FinishSlot(loop);
            Assert.That(_school.SlotInYear, Is.EqualTo(GameCalendar.WinterSlot));
            return loop;
        }

        // 대학 1년차 1학기(선택 칸)·여름을 지나 2학기 칸의 캠퍼스에 도착한 채로 돌려줘요 (칸이 진행 중).
        private TownLoop LoopInFall()
        {
            var loop = new TownLoop(_school, _rules, new FakeRandom());
            Drain();
            Assert.That(loop.Begin(), Is.EqualTo(SlotKind.Choice));
            loop.StartChosen(loop.Slot.Affordable[0]);
            FinishSlot(loop);
            Drain();
            loop.Begin();
            loop.Arrive();
            Assert.That(loop.Tap(Place.School), Is.True, "2학기 캠퍼스를 예약해요");
            FinishSlot(loop);
            Drain();
            loop.Begin();
            loop.Arrive();
            Assert.That(loop.Place, Is.EqualTo(Place.School));
            return loop;
        }

        // 2학기를 캠퍼스에서 보냈어도 겨울 칸은 예약하지 않으면 집에서 시작하고 계절학기를 내지 않아요 (결정 405).
        [Test]
        public void FallCampusGoesHomeInWinter()
        {
            Enroll(rules: NoAllowanceRules());
            TownLoop loop = LoopBeforeWinter();
            SetMoney(5000000);
            Assert.That(loop.Begin(), Is.EqualTo(SlotKind.Place));
            Assert.That(loop.Place, Is.EqualTo(Place.Home), "겨울은 예약하지 않으면 집이에요");
            loop.Arrive();
            Assert.That(loop.Pick.id, Is.Not.EqualTo(UniversityRules.SeasonalTermId));
            FinishSlot(loop);
            Assert.That(_school.Money, Is.EqualTo(5000000), "계절학기를 내지 않아요");
        }

        // 2학기 캠퍼스에서 겨울 캠퍼스를 누르면 "그대로"가 아니라 예약이에요. 예약한 겨울은 계절학기를 내요 (결정 405).
        [Test]
        public void BookedWinterCampusTakesSeasonal()
        {
            Enroll(rules: NoAllowanceRules());
            TownLoop loop = LoopInFall();
            Assert.That(loop.TargetSlotInYear, Is.EqualTo(GameCalendar.WinterSlot), "진행 중이면 다음 칸이 대상");
            Assert.That(loop.Tap(Place.School), Is.True);
            Assert.That(loop.Queued, Is.EqualTo(Place.School), "캠퍼스에 있어도 겨울 캠퍼스는 예약이에요");
            FinishSlot(loop);
            SetMoney(5000000);
            Assert.That(loop.Begin(), Is.EqualTo(SlotKind.Place));
            Assert.That(loop.Place, Is.EqualTo(Place.School));
            loop.Arrive();
            Assert.That(loop.Pick.id, Is.EqualTo(UniversityRules.SeasonalTermId));
            FinishSlot(loop);
            Assert.That(_school.Money, Is.EqualTo(5000000 - WinterShare(UniversityRules.SeasonalCost)));
        }

        // 예약한 겨울 캠퍼스를 다시 누르면 예약이 지워지고, 집을 누르면 예약할 것 없이 집이에요.
        [Test]
        public void WinterCampusBookingToggles()
        {
            Enroll();
            TownLoop loop = LoopInFall();
            loop.Tap(Place.School);
            Assert.That(loop.Tap(Place.School), Is.True);
            Assert.That(loop.Queued, Is.Null, "같은 곳을 다시 누르면 지워져요");
            Assert.That(loop.Tap(Place.Home), Is.True);
            Assert.That(loop.Queued, Is.Null, "겨울은 원래 집이라 예약이 없어요");
        }

        [Test]
        public void SeasonalOnlyInWinter()
        {
            Enroll();
            for (int slot = 0; slot < GameCalendar.SlotsPerYear; slot++)
            {
                Drain();
                SetMoney(30000000);
                _school.BeginSlot();
                string campus = _school.PickForPlace(Place.School).id;
                string expected = slot == GameCalendar.WinterSlot
                    ? "choice_univ_seasonal"
                    : "choice_univ_major_reading";
                Assert.That(campus, Is.EqualTo(expected), $"{slot}번째 칸 캠퍼스 보기");
                Assert.That(_school.PickForPlace(Place.Playground).id, Is.Not.EqualTo(Places.FallbackId),
                    "다른 곳은 그대로예요");
                _school.ChooseAtPlace(Place.Home, _school.PickForPlace(Place.Home));
            }
        }

        [Test]
        public void SeasonalMoneyCheckUsesTheTargetSlot()
        {
            Enroll();
            Drain();
            SetMoney(800000); // 겨울 칸 올림 몫(848,631원)보다 적어요
            int winter = _school.SlotsDone + GameCalendar.WinterSlot;
            Assert.That(_school.CanDoAt(Place.School, _school.SlotsDone), Is.True, "1학기 전공 공부는 돈이 안 들어요");
            Assert.That(_school.CanDoAt(Place.School, winter), Is.False, "계절학기는 돈이 모자라요");
            Assert.That(_school.CanDoAt(Place.Home, winter), Is.True);
            Assert.That(_school.CanDoAt(Place.Playground, winter), Is.True);
            SetMoney(SlotWeight.CeilingMoney(UniversityRules.SeasonalCost, GameCalendar.WinterSlot));
            Assert.That(_school.CanDoAt(Place.School, winter), Is.True);
        }

        [Test]
        public void SeasonalChargedByDays()
        {
            Enroll(rules: NoAllowanceRules());
            PlayUniversitySlots(GameCalendar.WinterSlot, seasonal: true);
            Drain();
            SetMoney(5000000);
            Assert.That(_school.SlotInYear, Is.EqualTo(GameCalendar.WinterSlot));
            _school.BeginSlot();
            Assert.That(_school.SlotAllowance, Is.EqualTo(0));
            ChoiceData pick = _school.PickForPlace(Place.School);
            Assert.That(pick.id, Is.EqualTo(UniversityRules.SeasonalTermId));
            _school.ChooseAtPlace(Place.School, pick);
            Assert.That(_school.Money, Is.EqualTo(5000000 - 848600), "1750000 × 177 ÷ 365의 몫 (100원 단위, 이월 0에서 시작)");
            Assert.That(WinterShare(UniversityRules.SeasonalCost), Is.EqualTo(848600));
        }

        [Test]
        public void SeasonalTakesNoScholarshipNorLoan()
        {
            Enroll(tier: 0);
            PlayUniversitySlots(GameCalendar.WinterSlot, seasonal: true);
            Drain();
            int borrowed = _univ.Loan.Borrowed;
            SetMoney(30000000);
            _school.BeginSlot();
            _school.ChooseAtPlace(Place.School, _school.PickForPlace(Place.School));
            Assert.That(_univ.Loan.Borrowed, Is.EqualTo(borrowed), "계절학기는 대출을 받지 않아요");
            Assert.That(_school.Money, Is.LessThan(30000000), "현금에서 나가요");
            Assert.That(_univ.NextStep(), Is.EqualTo(CampusStep.LeaveOffer), "다음 해 첫 칸에 휴학 제안이 와요");
        }

        [Test]
        public void SeasonalNeedsMoney()
        {
            Enroll();
            TownLoop loop = LoopBeforeWinter();
            SetMoney(800000);
            Assert.That(loop.CanDo(Place.School), Is.False, "돈이 모자라면 캠퍼스 버튼이 막혀요");
            Assert.That(loop.IsClosed(Place.School), Is.False, "방학이 아니라 '돈 부족'으로 보여요");
            Assert.That(loop.CanDo(Place.Home), Is.True);
            Assert.That(loop.CanDo(Place.Playground), Is.True);
            SetMoney(30000000);
            Assert.That(loop.CanDo(Place.School), Is.True);
        }

        [Test]
        public void SeasonalBubbles()
        {
            Enroll();
            TownLoop loop = LoopBeforeWinter();
            SetMoney(30000000);
            Assert.That(loop.Tap(Place.School), Is.True);
            Assert.That(loop.Begin(), Is.EqualTo(SlotKind.Place));
            loop.Arrive();
            Assert.That(loop.Place, Is.EqualTo(Place.School), "겨울에도 캠퍼스에 있어요");
            Assert.That(loop.Pick.id, Is.EqualTo(UniversityRules.SeasonalTermId));
            // 앞 칸의 말풍선 쉬는 시간(실제 시간)이 지나야 하니 며칠 흘려요.
            int days = 0;
            while (loop.Bubble == null && days < GameCalendar.DaysIn(GameCalendar.WinterSlot) - 1)
            {
                Assert.That(loop.TickDay(), Is.False);
                days++;
            }

            Assert.That(loop.Bubble, Is.Not.Null, "계절학기 칸에서 말풍선이 굴러요");
        }

        [Test]
        public void SeasonalOptional()
        {
            Enroll(rules: NoAllowanceRules());
            int end = _school.UniversityEndSlot;
            int bills = PlayUniversitySlots(3 * GameCalendar.SlotsPerYear, seasonal: false);
            Assert.That(_school.SlotsDone, Is.EqualTo(_school.UniversityEndSlot - GameCalendar.SlotsPerYear));
            // 2학년에 거절해서 한 해 쉬고 4학년에 다시 물어요 (게시판 6)
            Assert.That(_univ.NextStep(), Is.EqualTo(CampusStep.LeaveOffer), "집을 골라도 휴학 제안이 다시 와요");
            Assert.That(_univ.IsGraduated, Is.False);
            bills += PlayUniversitySlots(GameCalendar.SlotsPerYear, seasonal: false);
            Assert.That(bills, Is.EqualTo(8), "계절학기를 안 들어도 청구는 같아요");
            Assert.That(_school.UniversityEndSlot, Is.EqualTo(end));
            Assert.That(_school.SlotsDone, Is.EqualTo(end));
            Assert.That(_univ.IsGraduated, Is.True);
        }

        [Test]
        public void GraduationUnchanged()
        {
            Enroll();
            int end = _school.UniversityEndSlot;
            int bills = PlayUniversitySlots(4 * GameCalendar.SlotsPerYear, seasonal: true);
            Assert.That(bills, Is.EqualTo(8), "계절학기는 청구를 더하지 않아요");
            Assert.That(_school.UniversityEndSlot, Is.EqualTo(end), "졸업 칸이 안 밀려요");
            Assert.That(_school.SlotsDone, Is.EqualTo(end));
            Assert.That(_univ.IsGraduated, Is.True);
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
