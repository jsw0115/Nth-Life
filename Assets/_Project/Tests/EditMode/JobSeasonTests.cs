using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using NthLife.Core;
using NthLife.DataModels;
using NthLife.Gauges;
using NthLife.Life;

namespace NthLife.Tests
{
    /// <summary>
    /// 지원 시즌: 회사 고르기, 코딩 테스트, 면접, 결과, 재지원, 입사 확정 (취업 구현 계획 Task 6, R1·R10·R12,
    /// Review Focus 1·3·4·5).
    /// </summary>
    public sealed class JobSeasonTests
    {
        private const int Rich = 100000000;
        private const double Fail = 0.999;

        private SchoolLifeSession _school;
        private AdmissionSession _admission;
        private UniversitySession _univ;
        private JobSearchSession _job;
        private FakeRandom _random;

        private static ChoiceTable Table()
        {
            ChoiceTable table = TestTables.Uniform(0, new GaugeValues { stamina = 5, mental = 5, health = 5 });
            var all = new List<ChoiceData>(table.choices);
            all.AddRange(Array.FindAll(TestData.Choices().choices, choice => choice.stage == "jobprep"));
            table.choices = all.ToArray();
            return table;
        }

        private void PlaySlots(int count)
        {
            for (var i = 0; i < count; i++)
            {
                DrainCampus();
                _school.Choose(_school.BeginSlot().Affordable[0]);
            }
        }

        private void DrainCampus()
        {
            CampusStep step;
            while (_univ != null && (step = _univ.NextStep()) != CampusStep.None)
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

        private void FinishHighSchool(string gender)
        {
            _school = new SchoolLifeSession(Table(), TestData.Schools(), TestData.Rules(), new SystemRandom(7));
            _school.Start(4, gender, TestData.GeneralHigh);
            PlaySlots(3 * GameCalendar.SlotsPerYear);
            _admission = new AdmissionSession(_school, TestData.Schools(), TestData.Universities(),
                new FakeRandom(0.0), new PlayRandom());
            _admission.ChooseTrack("science");
            _admission.ContinueToPath();
        }

        private void NewJob(params double[] rolls)
        {
            _random = new FakeRandom(rolls);
            _job = new JobSearchSession(_school, _admission, _univ, TestData.Bank(), _random);
            _job.Begin();
        }

        private void HighSchoolOnly(string gender, params double[] rolls)
        {
            FinishHighSchool(gender);
            _admission.SkipCollege();
            _univ = new UniversitySession(_school, _admission, TestData.Universities(), new FakeRandom());
            NewJob(rolls);
        }

        // majorIndex: 0 공대, 2 인문·사회. universityId가 null이면 지원할 수 있는 첫 대학이에요.
        private void Graduated(string gender, int majorIndex, bool junior, string universityId, double[] rolls)
        {
            FinishHighSchool(gender);
            if (junior)
            {
                Assert.That(_admission.ApplyJuniorCollege().Admitted, Is.True);
            }
            else
            {
                MajorOption option = _admission.MajorOptions()[majorIndex];
                string id = universityId ?? option.Universities[0].id;
                Assert.That(option.Universities.Select(u => u.id), Does.Contain(id));
                Assert.That(_admission.Apply(id, option.Major.id).Admitted, Is.True);
            }

            _univ = new UniversitySession(_school, _admission, TestData.Universities(), new FakeRandom());
            _univ.Begin();
            PlaySlots((junior ? 2 : 4) * GameCalendar.SlotsPerYear);
            Assert.That(_univ.IsGraduated, Is.True);
            NewJob(rolls);
        }

        // 자영업은 가게 화면이 갖춰질 때까지 닫혀 있고, 병역을 안 마친 남자는 못 골라요 (게시판 13).
        [TestCase("female", true)]
        [TestCase("male", false)]
        public void ShopOpensOnlyWhenUnlockedAndServed(string gender, bool open)
        {
            HighSchoolOnly(gender);
            Assert.That(_job.CanChoose(Career.Shop), Is.False);

            _job.ShopUnlocked = true;

            Assert.That(_job.CanChoose(Career.Shop), Is.EqualTo(open));
        }

        // 가게는 지원 시즌 없이 열고, 직장에 다닌 적 없으면 접은 뒤 어느 진로든 다시 골라요. 다시 열 수도 있어요 (결정 655·696).
        [Test]
        public void ShopSkipsTheSeasonAndReturnsToAnyCareer()
        {
            HighSchoolOnly("female");
            _job.ShopUnlocked = true;
            _job.ChooseCareer(Career.Shop);
            for (var i = 0; i < GameCalendar.SlotsPerYear; i++)
            {
                Do(JobPrepRules.RestId);
            }

            _job.OpenShop();
            Assert.That(_school.FindChoice(JobPrepRules.RestId), Is.Not.Null);
            Assert.That(_job.ToSave().attached, Is.False, "가게의 보기 거르기가 덮이지 않게 떼요");
            var restored = new JobSearchSession(_school, _admission, _univ, TestData.Bank(), new FakeRandom());
            restored.Restore(_job.ToSave());
            Assert.That((restored.Phase, restored.HadShop), Is.EqualTo((JobPhase.Shop, true)));

            _job.LeaveShop();

            Assert.That((_job.Phase, _job.CareerFixed, _job.CanChoose(Career.Shop), _job.CanChoose(Career.Developer)),
                Is.EqualTo((JobPhase.PickCareer, false, true, true)));
        }

        private void GraduatedFemale(params double[] rolls) => Graduated("female", 0, false, null, rolls);

        // 진로를 고르고 한 해 칸 4개를 쉬기로 지나 지원 시즌을 열어요 (Task 5 도우미와 같은 칸 진행).
        private void ReachSeason(Career career)
        {
            _job.ChooseCareer(career);
            for (var i = 0; i < GameCalendar.SlotsPerYear; i++)
            {
                Do(JobPrepRules.RestId);
            }

            _job.OpenSeason();
        }

        // 칸 하나를 그 보기로 지나요. 오래 돌다 입원 칸이 오면 입원으로 지나요 (게임에서도 칸은 그대로 하나예요).
        private void Do(string id)
        {
            if (_school.BeginSlot().IsHospital)
            {
                _school.ConfirmHospital();
                return;
            }

            _school.AddMoney(Math.Max(0, Rich - _school.Money)); // 20해를 돌아도 int를 넘지 않게 채워요
            ChoiceData choice = Array.Find(TestData.Choices().choices, c => c.id == id);
            _school.ChooseAtPlace(Places.Of(choice), choice);
        }

        // 모든 문항에 정답(성향 문항은 회사 성향 보기)이나 오답(성향 문항은 회사 성향이 아닌 보기)을 골라요.
        private void AnswerAll(InterviewSession run, bool right)
        {
            string style = _job.Current.Company.Style;
            while (!run.Done)
            {
                QuizItem item = run.Current;
                int pick = 0;
                while (Good(item, pick, style) != right)
                {
                    pick++;
                }

                Assert.That(run.Answer(pick), Is.EqualTo(right));
            }
        }

        private static bool Good(QuizItem item, int option, string style) =>
            item.IsStyle ? item.Styles[option] == style : option == item.AnswerIndex;

        private CompanyOffer Offer(string grade) => _job.Offers().First(o => o.Company.Grade == grade);

        // 그 회사에 지원해 (개발자면 코딩 테스트를 거쳐) 면접을 모두 정답이나 오답으로 보고 결과를 받아요.
        private HireResult ApplyAndDecide(string grade, bool right)
        {
            JobApplication app = _job.Apply(grade);
            if (app.CodingTest != null)
            {
                AnswerAll(app.CodingTest, right);
                _job.FinishCodingTest();
                _job.StartInterview();
            }

            AnswerAll(app.Interview, right);
            return _job.Decide();
        }

        [Test]
        public void OffersShowSixCompanies()
        {
            GraduatedFemale();
            ReachSeason(Career.Developer);
            Assert.That(_job.Phase, Is.EqualTo(JobPhase.Season));
            IReadOnlyList<CompanyOffer> offers = _job.Offers();
            Assert.That(offers.Select(o => o.Company.Grade), Is.EqualTo(new[] { "S", "A", "B", "C", "D", "E" }));
            foreach (CompanyOffer offer in offers)
            {
                int expected = HiringRules.ShownRate(_job.Profile(), offer.Company.Grade, null);
                Assert.That(offer.ShownRate, Is.EqualTo(expected));
                Assert.That(offer.State, Is.EqualTo(OfferState.Open));
            }
        }

        [Test]
        public void OpenSeasonOnlyWhenReady()
        {
            GraduatedFemale();
            Assert.Throws<InvalidOperationException>(() => _job.OpenSeason());
            _job.ChooseCareer(Career.Office);
            Assert.Throws<InvalidOperationException>(() => _job.OpenSeason());
            Assert.Throws<InvalidOperationException>(() => _job.Offers());
            Assert.Throws<InvalidOperationException>(() => _job.Apply("E"));
        }

        [Test]
        public void HighSchoolLocksSAndA()
        {
            HighSchoolOnly("female");
            ReachSeason(Career.Office);
            Assert.That(Offer("S").State, Is.EqualTo(OfferState.LockedHighSchool));
            Assert.That(Offer("A").State, Is.EqualTo(OfferState.LockedHighSchool));
            Assert.That(Offer("B").State, Is.EqualTo(OfferState.Open));
            Assert.Throws<InvalidOperationException>(() => _job.Apply("S"));
            Assert.Throws<InvalidOperationException>(() => _job.Apply("A"));
            Assert.That(_job.Current, Is.Null);

            Graduated("female", 0, true, null, new double[0]);
            ReachSeason(Career.Office);
            Assert.That(_job.Offers().All(o => o.State == OfferState.Open), Is.True);
        }

        [Test]
        public void DeveloperTakesCodingTestFirst()
        {
            GraduatedFemale();
            ReachSeason(Career.Developer);
            _school.Gauges.Set(GaugeType.Coding, 50);
            JobApplication app = _job.Apply("C");
            Assert.That(_job.Current, Is.SameAs(app));
            Assert.That(app.Company.Grade, Is.EqualTo("C"));
            Assert.That(app.CodingTest, Is.Not.Null);
            Assert.That(app.CodingTest.Items.Count, Is.EqualTo(HiringRules.CodingQuestions));
            Assert.That(app.Interview, Is.Null);
            Assert.That(app.CodingScore, Is.Null);
            int before = app.ShownRate;
            Assert.That(before, Is.EqualTo(HiringRules.ShownRate(_job.Profile(), "C", null)));
            Assert.Throws<InvalidOperationException>(() => _job.StartInterview());
            Assert.Throws<InvalidOperationException>(() => _job.FinishCodingTest()); // 아직 다 풀지 않았어요
            Assert.Throws<InvalidOperationException>(() => _job.Apply("D")); // 지원 중에는 다른 회사 못 골라요
            AnswerAll(app.CodingTest, true);
            Assert.That(_job.FinishCodingTest(), Is.EqualTo(100));
            Assert.That(app.CodingScore, Is.EqualTo(100));
            Assert.That(app.ShownRate, Is.EqualTo(before + 10));
            InterviewAfterCodingTest(app);
        }

        private void InterviewAfterCodingTest(JobApplication app)
        {
            Assert.Throws<InvalidOperationException>(() => _job.FinishCodingTest());
            _job.StartInterview();
            Assert.That(app.Interview, Is.Not.Null);
            Assert.That(app.Interview.Items.Count, Is.EqualTo(HiringRules.InterviewQuestions("C")),
                "내 기록 질문이 성향 문항 자리예요 (결정 652)");
            Assert.Throws<InvalidOperationException>(() => _job.StartInterview());
            Assert.Throws<InvalidOperationException>(() => _job.Withdraw()); // 면접을 시작하면 물릴 수 없어요
        }

        [Test]
        public void CodingScoreAddsPracticeLevel()
        {
            GraduatedFemale();
            _job.ChooseCareer(Career.Developer);
            // 연습은 칸 날수에 비례해 올라요 (결정 397). 1학기(122일) 연습 한 번이 레벨 +1이에요.
            _school.BeginSlot();
            _school.AddMoney(Rich);
            ChoiceData practice = JobPrepRules.Practice(0, Career.Developer, Education.University);
            _school.ChooseAtPlace(Places.Of(practice), practice);
            Assert.That(_job.PracticeLevel, Is.EqualTo(1));
            for (var i = 0; i < GameCalendar.SlotsPerYear - 1; i++)
            {
                Do(JobPrepRules.RestId);
            }

            _job.OpenSeason();
            JobApplication app = _job.Apply("E");
            AnswerAll(app.CodingTest, false);
            Assert.That(_job.FinishCodingTest(), Is.EqualTo(HiringRules.PracticeCodingScore));
        }

        [Test]
        public void JobSeasonAfterFour()
        {
            GraduatedFemale();
            _job.ChooseCareer(Career.Office);
            for (var i = 0; i < GameCalendar.SlotsPerYear - 1; i++)
            {
                Do(JobPrepRules.RestId);
            }

            Assert.That(_job.SeasonReady, Is.False, "칸 3개로는 지원 시즌이 열리지 않아요");
            Assert.Throws<InvalidOperationException>(() => _job.OpenSeason());
            Do(JobPrepRules.RestId);
            Assert.That(_job.SeasonReady, Is.True, "겨울방학 칸까지 4개를 마치면 지원 시즌이에요");
            _job.OpenSeason();
            Assert.That(_job.Phase, Is.EqualTo(JobPhase.Season));
        }

        [Test]
        public void OfficeGoesStraightToInterview()
        {
            GraduatedFemale();
            ReachSeason(Career.Office);
            JobApplication app = _job.Apply("C");
            Assert.That(app.CodingTest, Is.Null);
            Assert.That(app.Interview, Is.Not.Null);
            Assert.That(app.ShownRate, Is.EqualTo(HiringRules.ShownRate(_job.Profile(), "C", null)));
            Assert.Throws<InvalidOperationException>(() => _job.FinishCodingTest());
            Assert.Throws<InvalidOperationException>(() => _job.StartInterview());
            Assert.Throws<InvalidOperationException>(() => _job.Withdraw());
            Assert.Throws<InvalidOperationException>(() => _job.Decide()); // 면접이 안 끝났어요
        }

        [Test]
        public void HireOnLowRoll()
        {
            GraduatedFemale(0.0);
            ReachSeason(Career.Office);
            HireResult result = ApplyAndDecide("C", true);
            Assert.That(result.Hired, Is.True);
            Assert.That(result.CompanyGrade, Is.EqualTo("C"));
            Assert.That(result.ShownRate, Is.EqualTo(HiringRules.ShownRate(_job.Profile(), "C", null)));
            Assert.That(result.FinalRate, Is.EqualTo(HiringRules.FinalRate(result.ShownRate, result.Tally)));
            Assert.That(result.Tally.KnownRight, Is.EqualTo(HiringRules.InterviewQuestions("C") - 1));
            Assert.That(result.Tally.StyleMatch, Is.EqualTo(1), "내 기록 질문 (결정 652)");
            Assert.That(_job.Phase, Is.EqualTo(JobPhase.Hired));
            Assert.That(_job.HiredCompany.Grade, Is.EqualTo("C"));
            Assert.Throws<InvalidOperationException>(() => _job.Decide()); // 두 번 눌러도 한 번만
            Assert.Throws<InvalidOperationException>(() => _job.Apply("E"));
            Assert.Throws<InvalidOperationException>(() => _job.EndSeason());
            RejectOnHighRoll();
        }

        private void RejectOnHighRoll()
        {
            GraduatedFemale(Fail);
            ReachSeason(Career.Office);
            HireResult result = ApplyAndDecide("C", true);
            Assert.That(result.Hired, Is.False);
            Assert.That(Offer("C").State, Is.EqualTo(OfferState.AppliedThisSeason));
            Assert.That(_job.Phase, Is.EqualTo(JobPhase.Season));
            Assert.That(_job.Current, Is.Null);
            Assert.That(_job.HiredCompany, Is.Null);
            Assert.Throws<InvalidOperationException>(() => _job.Apply("C"));
            Assert.Throws<InvalidOperationException>(() => _job.ConfirmHire());
        }

        [Test]
        public void WithdrawBlocksSameSeason()
        {
            GraduatedFemale();
            ReachSeason(Career.Developer);
            JobApplication app = _job.Apply("C");
            Assert.Throws<InvalidOperationException>(() => _job.Withdraw()); // 코딩 테스트를 마치기 전
            AnswerAll(app.CodingTest, true);
            _job.FinishCodingTest();
            _job.Withdraw();
            Assert.That(_job.Current, Is.Null);
            Assert.That(Offer("C").State, Is.EqualTo(OfferState.AppliedThisSeason));
            foreach (CompanyOffer offer in _job.Offers().Where(o => o.Company.Grade != "C"))
            {
                Assert.That(offer.State, Is.EqualTo(OfferState.Open));
            }

            Assert.Throws<InvalidOperationException>(() => _job.Apply("C"));
            Assert.That(_job.Apply("D").Company.Grade, Is.EqualTo("D"));
        }

        [Test]
        public void RejectedCompanyReopensNextSeason()
        {
            GraduatedFemale(Fail);
            ReachSeason(Career.Office);
            Assert.That(ApplyAndDecide("C", false).Hired, Is.False);
            Assert.That(Offer("C").State, Is.EqualTo(OfferState.AppliedThisSeason));
            _job.EndSeason();
            Assert.That(_job.Phase, Is.EqualTo(JobPhase.PickCareer));
            Assert.Throws<InvalidOperationException>(() => _job.Offers());
            ReachSeason(Career.Office);
            Assert.That(Offer("C").State, Is.EqualTo(OfferState.Open));
            Assert.That(_job.PrepYears, Is.EqualTo(2));
        }

        [Test]
        public void InterviewStudyLastsOneSeason()
        {
            GraduatedFemale();
            _job.ChooseCareer(Career.Office);
            Do(JobPrepRules.InterviewStudyId);
            for (var i = 0; i < GameCalendar.SlotsPerYear - 1; i++)
            {
                Do(JobPrepRules.RestId);
            }

            _job.OpenSeason();
            _school.Gauges.Set(GaugeType.Language, 50);
            int studied = Offer("C").ShownRate;
            Assert.That(studied, Is.EqualTo(HiringRules.ShownRate(_job.Profile(), "C", null)));
            _job.EndSeason();
            Assert.That(_job.InterviewStudyPending, Is.False);
            ReachSeason(Career.Office);
            _school.Gauges.Set(GaugeType.Language, 50);
            Assert.That(Offer("C").ShownRate, Is.EqualTo(studied - HiringRules.InterviewStudyBonus));
        }

        [Test]
        public void TwentyFailedYearsStillPlayable()
        {
            HighSchoolOnly("female", Enumerable.Repeat(Fail, 200).ToArray());
            int age = _school.Age;
            for (var year = 1; year <= 20; year++)
            {
                ReachSeason(year % 2 == 0 ? Career.Developer : Career.Office);
                foreach (CompanyOffer offer in _job.Offers().Where(o => o.State == OfferState.Open).ToList())
                {
                    Assert.That(ApplyAndDecide(offer.Company.Grade, false).Hired, Is.False);
                }

                Assert.That(_job.Offers().Any(o => o.State == OfferState.Open), Is.False);
                _job.EndSeason();
                Assert.That(_school.Age, Is.EqualTo(age + year), $"{year}번째 해");
            }

            Assert.That(_school.Age, Is.EqualTo(40));
            Assert.That(_job.PrepYears, Is.EqualTo(20));
            Assert.That(_job.Phase, Is.EqualTo(JobPhase.PickCareer));
        }

        [Test]
        public void HiredKeepsCompanyThroughMilitary()
        {
            Graduated("male", 0, false, null, new[] { 0.0, 0.5 });
            ReachSeason(Career.Office);
            Assert.That(_job.NeedsMilitary, Is.True);
            Assert.Throws<InvalidOperationException>(() => _univ.StartMilitaryService()); // 시즌 중 대학 쪽 길은 막혀요
            Assert.Throws<InvalidOperationException>(() => _job.StartMilitary());
            Assert.That(ApplyAndDecide("B", true).Hired, Is.True);
            Assert.That(_random.Remaining, Is.EqualTo(1));
            Assert.Throws<InvalidOperationException>(() => _job.ConfirmHire()); // POP-20
            Assert.Throws<InvalidOperationException>(() => _univ.StartMilitaryService());
            int age = _school.Age;
            SpanLoop span = _job.StartMilitary();
            Assert.Throws<InvalidOperationException>(() => _job.ConfirmHire());
            Assert.That(RunSpan(span), Is.EqualTo(Enumerable.Range(0, SpanLoop.DaysInSpan)));
            Assert.That(_job.NeedsMilitary, Is.False);
            Assert.That(_job.Phase, Is.EqualTo(JobPhase.Hired));
            ConfirmSameCompany("B", age + 1);
        }

        private void ConfirmSameCompany(string grade, int age)
        {
            HireRecord hire = _job.ConfirmHire();
            Assert.That(hire.CompanyGrade, Is.EqualTo(grade));
            Assert.That(hire.CompanyName, Is.EqualTo(Companies.Of(grade).Name));
            Assert.That(hire.AgeAtHire, Is.EqualTo(age));
            Assert.That(_random.Remaining, Is.EqualTo(1)); // 합격 굴림을 다시 쓰지 않았어요
            Assert.That(_job.Phase, Is.EqualTo(JobPhase.Joined));
            Assert.That(_job.Hire, Is.SameAs(hire));
            Assert.Throws<InvalidOperationException>(() => _job.ConfirmHire());
        }

        // 4배속에서 큰 Tick과 작은 Tick을 섞어 기간을 끝내고 지나간 날 번호를 돌려줘요.
        private static List<int> RunSpan(SpanLoop span)
        {
            span.Speed = 4f;
            var days = new List<int>();
            span.DayPassed += days.Add;
            var ticks = 0;
            while (!span.Tick(ticks % 3 == 0 ? 10f : 0.01f))
            {
                Assert.That(++ticks, Is.LessThan(100000));
            }

            return days;
        }

        [Test]
        public void ResearcherNeedsAFourYearDegree()
        {
            HighSchoolOnly("female");
            Assert.That(_job.CanChoose(Career.Researcher), Is.False);
            Assert.Throws<ArgumentException>(() => _job.ChooseCareer(Career.Researcher));

            Graduated("female", 1, true, null, new double[0]);
            Assert.That(_job.CanChoose(Career.Researcher), Is.False, "전문대졸은 안 돼요");
        }

        [Test]
        public void ResearcherIsHiredByALabAfterAnInterview()
        {
            Graduated("female", 1, false, "univ_c", new double[0]);
            ReachSeason(Career.Researcher);
            Assert.That(_job.Profile().MajorMatch, Is.True, "자연과학 전공이에요");
            JobApplication app = _job.Apply("C");
            Assert.That(app.CodingTest, Is.Null, "필기 없이 면접이에요");
            Assert.That(app.Interview.Items.Count, Is.EqualTo(HiringRules.InterviewQuestions("C")));
            AnswerAll(app.Interview, true);
            Assert.That(_job.Decide().Hired, Is.True);

            HireRecord hire = _job.ConfirmHire();

            Assert.That(hire.CompanyName, Is.EqualTo("다솜테크 연구소"));
            Assert.That(hire.Rank, Is.EqualTo("연구원"));
            Assert.That(hire.Career, Is.EqualTo(Career.Researcher));
            Assert.That(hire.MonthlyPay, Is.EqualTo(2_951_916), "첫 월급은 회사원과 같은 식이에요 (결정 653)");
        }

        [Test]
        public void HireRecordFields()
        {
            Graduated("female", 2, false, "univ_c", new double[0]);
            _univ.Loan.Borrow(3_500_000); // 넉넉한 집은 등록금을 집에서 내서, 대출 잔액을 보려고 빌려요 (결정 659)
            Assert.That(_job.UniversityGrade, Is.EqualTo("C"));
            ReachSeason(Career.Office);
            Assert.That(ApplyAndDecide("C", true).Hired, Is.True);
            Assert.That(_job.NeedsMilitary, Is.False);
            HireRecord hire = _job.ConfirmHire();
            Assert.That(hire.CompanyGrade, Is.EqualTo("C"));
            Assert.That(hire.CompanyName, Is.EqualTo("다솜테크"));
            Assert.That(hire.MonthlyPay, Is.EqualTo(2_951_916));
            Assert.That(hire.Rank, Is.EqualTo("사원"));
            Assert.That(hire.FirstPromotionYears, Is.EqualTo(4));
            Assert.That(_univ.Loan.Balance, Is.GreaterThan(0));
            Assert.That(hire.LoanBalance, Is.EqualTo(_univ.Loan.Balance));
            Assert.That(hire.AgeAtHire, Is.EqualTo(_school.Age));
            Assert.That(hire.Education, Is.EqualTo(Education.University));
            Assert.That(hire.Career, Is.EqualTo(Career.Office));
        }

        [Test]
        public void HighSchoolHireHasNoLoan()
        {
            HighSchoolOnly("female");
            ReachSeason(Career.Developer);
            Assert.That(ApplyAndDecide("E", true).Hired, Is.True);
            HireRecord hire = _job.ConfirmHire();
            Assert.That(hire.LoanBalance, Is.EqualTo(0));
            Assert.That(hire.FirstPromotionYears, Is.EqualTo(6));
            Assert.That(hire.MonthlyPay, Is.EqualTo(HiringRules.StartingPay("E", Education.HighSchool, null)));
        }

        [Test]
        public void NoSixthPlusApplications()
        {
            GraduatedFemale(Enumerable.Repeat(Fail, 10).ToArray());
            ReachSeason(Career.Office);
            foreach (string grade in new[] { "S", "A", "B", "C", "D", "E" })
            {
                Assert.That(ApplyAndDecide(grade, true).Hired, Is.False);
            }

            Assert.That(_job.Offers().Any(o => o.State == OfferState.Open), Is.False);
            Assert.That(_job.Offers().Count, Is.EqualTo(HiringRules.MaxApplicationsPerSeason));
            Assert.Throws<InvalidOperationException>(() => _job.Apply("E"));
        }

        [Test]
        public void UniversityMilitaryRefusedOnceJobPrepStarted()
        {
            Graduated("male", 0, false, null, new double[0]);
            Assert.That(_job.CanServeMilitaryNow, Is.True); // 취준 해 전에는 두 길 모두 열려 있어요
            ReachSeason(Career.Developer);
            _job.EndSeason();
            Assert.That(_job.CanServeMilitaryNow, Is.True);
            Assert.Throws<InvalidOperationException>(() => _univ.StartMilitaryService());
            _job.StartMilitary().RunToEnd();
            Assert.That(_univ.MilitaryServed, Is.True);
            Assert.That(_job.MilitaryServed, Is.True);
        }

        [Test]
        public void DetachStopsListening()
        {
            GraduatedFemale();
            _job.ChooseCareer(Career.Developer);
            Do(JobPrepRules.InterviewStudyId);
            Assert.That(_job.InterviewStudyPending, Is.True);
            _job.Detach();
            Do(JobPrepRules.CertificateId);
            Assert.That(_job.CertificateProgress, Is.EqualTo(0));
            _school.BeginSlot();
            _school.AddMoney(Rich);
            var ids = new HashSet<string>();
            for (var i = 0; i < 80; i++)
            {
                ids.Add(_school.PickForPlace(Place.Academy).id);
            }

            Assert.That(ids, Does.Contain(JobPrepRules.InterviewStudyId)); // 거르기도 풀려요
            _job.Detach(); // 두 번 불러도 괜찮아요
        }
    }
}
