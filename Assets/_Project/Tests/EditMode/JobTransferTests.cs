using System;
using System.Linq;
using NUnit.Framework;
using NthLife.Core;
using NthLife.DataModels;
using NthLife.Life;

namespace NthLife.Tests
{
    /// <summary>
    /// 이직 시즌과 재취업 (구현계획_이직휴직 Task 4, C7·C11, 결정 93·156·328·374). 고졸 여성으로 첫 취업(C급 회사원)을
    /// 마친 판에서 시작해요. 첫 입사의 굴림은 0.0(합격)이에요.
    /// </summary>
    public sealed class JobTransferTests
    {
        private const double Fail = 0.999;

        private SchoolLifeSession _school;
        private JobSearchSession _job;
        private bool _studyFirst;

        [SetUp]
        public void SetUp() => _studyFirst = false;

        // 고교를 마치고 진학 안 함으로 취업을 시작해요. rolls는 합격 굴림을 차례로 정해요 (다 쓰면 0.0 합격).
        private void Hired(params double[] rolls)
        {
            _school = new SchoolLifeSession(TestData.Choices(), TestData.Schools(), TestData.Rules(), new FakeRandom());
            _school.Start(4, "female", TestData.GeneralHigh);
            for (var i = 0; i < 3 * GameCalendar.SlotsPerYear; i++)
            {
                _school.Choose(_school.BeginSlot().Affordable[0]);
            }

            _job = new JobSearchSession(_school, SkippedCollege(), null, TestData.Bank(), new FakeRandom(rolls));
            _job.Begin();
            _job.ChooseCareer(Career.Office);
            PrepYear();
            _job.OpenSeason();
            ApplyAndDecide("C", true);
            _job.ConfirmHire();
        }

        private AdmissionSession SkippedCollege()
        {
            var admission = new AdmissionSession(_school, TestData.Schools(), TestData.Universities(),
                new FakeRandom(0.0), new PlayRandom());
            admission.ChooseTrack("science");
            admission.ContinueToPath();
            admission.SkipCollege();
            return admission;
        }

        // 첫 취준 해의 첫 칸을 면접 스터디로 지나고 입사해요. 스터디 보정은 한 시즌만이라 입사 뒤엔 남지 않아야 해요.
        private void HiredAfterStudy()
        {
            _studyFirst = true;
            Hired();
        }

        private void PrepYear()
        {
            for (var i = 0; i < GameCalendar.SlotsPerYear; i++)
            {
                Do(i == 0 && _studyFirst ? JobPrepRules.InterviewStudyId : JobPrepRules.RestId);
            }
        }

        private void Do(string id)
        {
            WorkSessionTests.Refill(_school);
            _school.BeginSlot();
            ChoiceData choice = Array.Find(TestData.Choices().choices, c => c.id == id);
            _school.ChooseAtPlace(Places.Of(choice), choice);
        }

        // 모든 면접 문항에 정답(성향은 회사 성향)이나 오답(성향은 회사 성향이 아닌 보기)을 골라요.
        private void AnswerAll(InterviewSession run, bool right)
        {
            string style = _job.Current.Company.Style;
            while (!run.Done)
            {
                QuizItem item = run.Current;
                int pick = 0;
                while ((item.IsStyle ? item.Styles[pick] == style : pick == item.AnswerIndex) != right)
                {
                    pick++;
                }

                run.Answer(pick);
            }
        }

        private HireResult ApplyAndDecide(string grade, bool right)
        {
            AnswerAll(_job.Apply(grade).Interview, right);
            return _job.Decide();
        }

        private OfferState StateOf(string grade) => _job.Offers().First(o => o.Company.Grade == grade).State;

        // C7: 지금 회사 카드는 닫히고, 고졸 S·A는 전체 근속 3년부터 열려요 (결정 156).
        [Test]
        public void TransferOffers()
        {
            Hired();
            _job.OpenTransfer(2, "C");
            Assert.That(_job.Phase, Is.EqualTo(JobPhase.Season));
            Assert.That(_job.IsTransfer, Is.True);
            Assert.That(_job.CareerYears, Is.EqualTo(2));
            Assert.That(_job.Offers().Select(o => o.State), Is.EqualTo(new[]
            {
                OfferState.LockedHighSchool, OfferState.LockedHighSchool, OfferState.Open,
                OfferState.CurrentCompany, OfferState.Open, OfferState.Open,
            }));
            Assert.Throws<InvalidOperationException>(() => _job.Apply("C"));
            _job.EndSeason();
            _job.OpenTransfer(3, "C");
            Assert.That(StateOf("S"), Is.EqualTo(OfferState.Open));
            Assert.That(StateOf("A"), Is.EqualTo(OfferState.Open));
        }

        [Test]
        public void TransferOnlyAfterJoined()
        {
            Hired();
            Assert.Throws<ArgumentOutOfRangeException>(() => _job.OpenTransfer(-1, "C"));
            _job.OpenTransfer(2, "C");
            Assert.Throws<InvalidOperationException>(() => _job.OpenTransfer(2, "C"), "이미 시즌이에요");
        }

        [Test]
        public void TransferRateUsesYears()
        {
            Hired();
            _job.OpenTransfer(0, "C");
            int none = _job.Offers().First(o => o.Company.Grade == "D").ShownRate;
            _job.EndSeason();
            _job.OpenTransfer(5, "C");
            int five = _job.Offers().First(o => o.Company.Grade == "D").ShownRate;
            Assert.That(five - none, Is.EqualTo(5 * HiringRules.CareerPerYear));
            Assert.That(_job.Profile().CareerYears, Is.EqualTo(5));
        }

        // 지원 → 면접 → 합격이면 새 등급으로 입사하고, 불합격이면 그 회사는 이번 시즌에 지원한 것이에요 (결정 93).
        [Test]
        public void TransferHire()
        {
            Hired(0.0, Fail);
            _job.OpenTransfer(3, "C");
            Assert.That(ApplyAndDecide("B", true).Hired, Is.False);
            Assert.That(StateOf("B"), Is.EqualTo(OfferState.AppliedThisSeason));
            Assert.That(_job.Phase, Is.EqualTo(JobPhase.Season));
            Assert.That(ApplyAndDecide("A", true).Hired, Is.True);
            Assert.That(_job.Phase, Is.EqualTo(JobPhase.Hired));
            HireRecord hire = _job.ConfirmHire();
            Assert.That(hire.CompanyGrade, Is.EqualTo("A"));
            Assert.That(hire.MonthlyPay, Is.EqualTo(HiringRules.StartingPay("A", Education.HighSchool, null)));
            Assert.That(_job.Phase, Is.EqualTo(JobPhase.Joined));
            Assert.That(_job.IsTransfer, Is.False);
        }

        // 면접 스터디 보정은 한 시즌만이라 몇 해 뒤 이직 시즌의 합격률에 남지 않아요 (설계 4-2).
        [Test]
        public void TransferDropsStudyBonus()
        {
            HiredAfterStudy();
            _job.OpenTransfer(2, "C");
            Assert.That(_job.InterviewStudyPending, Is.False);
            Assert.That(_job.Profile().InterviewStudy, Is.False);
        }

        [Test]
        public void TransferClose()
        {
            Hired();
            _job.OpenTransfer(3, "C");
            _job.EndSeason();
            Assert.That(_job.Phase, Is.EqualTo(JobPhase.Joined));
            Assert.That(_job.IsTransfer, Is.False);
            Assert.That(_job.Hire.CompanyGrade, Is.EqualTo("C"), "옛 회사 그대로예요");
            Assert.Throws<InvalidOperationException>(() => _job.EndSeason());
        }

        // 한 해 일하고 사직 결산까지 가서 취준 단계로 돌아가요 (같은 학교 세션).
        private void ResignFromWork()
        {
            _job.Detach();
            HireRecord hire = _job.Hire;
            var start = new WorkStart
            {
                CompanyGrade = hire.CompanyGrade, CompanyName = hire.CompanyName, Career = hire.Career,
                Education = hire.Education, BasePay = hire.MonthlyPay, FirstPromotionYears = hire.FirstPromotionYears,
            };
            var work = new WorkSession(_school, start, new LoanLedger(), new FakeRandom());
            work.Begin();
            work.RequestResign();
            WorkSessionTests.Year(_school, Place.Home);
            WorkSessionTests.SettleWithExam(work);
            Assert.That(work.Resigned, Is.True);
            Assert.That(_school.Stage, Is.EqualTo("jobprep"));
        }

        // Q2 A·결정 374: 재취업은 같은 진로로만. 보기 거르기·칸 알림이 다시 붙어 칸 4개 뒤 지원 시즌이에요.
        [Test]
        public void RejoinFixedCareer()
        {
            Hired();
            Assert.Throws<InvalidOperationException>(() => _job.ChooseCareer(Career.Office), "입사 상태에선 못 골라요");
            ResignFromWork();
            _job.Rejoin(4);
            Assert.That(_job.Phase, Is.EqualTo(JobPhase.PickCareer));
            Assert.That(_job.CareerFixed, Is.True);
            Assert.That(_job.CareerYears, Is.EqualTo(4));
            Assert.That(_job.Current, Is.Null, "지난 입사 지원서가 남으면 첫 지원이 막혀요 (Task 6)");
            Assert.Throws<ArgumentException>(() => _job.ChooseCareer(Career.Developer));
            Assert.That(_job.Phase, Is.EqualTo(JobPhase.PickCareer));
            _job.ChooseCareer(Career.Office);
            Assert.That(_job.Phase, Is.EqualTo(JobPhase.Preparing));
            AssertPrepYear();
        }

        // 결정 693·703: 사직한 사람은 사직 전 진로와 자영업만 골라요. 가게를 접어도 사직 전 진로로만 돌아와요.
        [Test]
        public void ResignedPicksTheSameCareerOrAShop()
        {
            RejoinedWithShop();
            Assert.That(Choices(), Is.EqualTo((true, false, true)), "회사원, 개발자, 자영업");
            _job.ChooseCareer(Career.Shop);
            PrepYear();
            _job.OpenShop();
            _job.LeaveShop();

            Assert.That((_job.FixedCareer, Choices()), Is.EqualTo((Career.Office, (true, false, true))));
            Assert.Throws<ArgumentException>(() => _job.ChooseCareer(Career.Developer));
            _job.ChooseCareer(Career.Office);
            Assert.That((_job.Phase, _job.Career), Is.EqualTo((JobPhase.Preparing, Career.Office)));
        }

        // 사직 전 진로는 저장해요. 지금 진로와 같으면 빈 칸(0)이라 옛 세이브와 같아요.
        [Test]
        public void ResignedCareerSurvivesSaving()
        {
            RejoinedWithShop();
            Assert.That(_job.ToSave().resigned_career, Is.Zero);
            _job.ChooseCareer(Career.Shop);

            var restored = new JobSearchSession(_school, null, null, TestData.Bank(), new FakeRandom());
            restored.Restore(_job.ToSave());

            Assert.That((restored.Career, restored.FixedCareer, restored.CareerFixed),
                Is.EqualTo((Career.Shop, Career.Office, true)));
        }

        // 결정 694·696: 남은 가게 빚이 있으면 못 열고, 다 갚으면 몇 번이든 다시 열어요.
        [Test]
        public void ShopWaitsUntilTheMoneyIsPaid()
        {
            RejoinedWithShop();
            long owed = 1;
            _job.ShopOwed = () => owed;
            Assert.That((_job.CanChoose(Career.Shop), _job.OwesShopMoney), Is.EqualTo((false, true)));
            Assert.Throws<ArgumentException>(() => _job.ChooseCareer(Career.Shop));

            owed = 0;
            for (var i = 0; i < 2; i++)
            {
                _job.ChooseCareer(Career.Shop);
                PrepYear();
                _job.OpenShop();
                _job.LeaveShop();
            }

            Assert.That(_job.CanChoose(Career.Shop), Is.True);
        }

        private void RejoinedWithShop()
        {
            Hired();
            ResignFromWork();
            _job.Rejoin(4);
            _job.ShopUnlocked = true;
        }

        private (bool, bool, bool) Choices() => (_job.CanChoose(Career.Office), _job.CanChoose(Career.Developer),
            _job.CanChoose(Career.Shop));

        // 이직·재취업으로 입사 기록이 바뀌거나 비어도 첫 입사 기록은 그대로예요 (WU-03 최종 리뷰).
        [Test]
        public void FirstHireStays()
        {
            Hired();
            HireRecord first = _job.FirstHire;
            Assert.That(first, Is.SameAs(_job.Hire));
            _job.OpenTransfer(3, "C");
            Assert.That(ApplyAndDecide("A", true).Hired, Is.True);
            _job.ConfirmHire();
            Assert.That(_job.Hire.CompanyGrade, Is.EqualTo("A"));
            Assert.That(_job.FirstHire, Is.SameAs(first));
            ResignFromWork();
            _job.Rejoin(4);
            Assert.That(_job.Hire, Is.Null);
            Assert.That(_job.FirstHire, Is.SameAs(first));
            Assert.That(first.CompanyGrade, Is.EqualTo("C"));
        }

        // 재취업 취준 해에는 면접 스터디를 다시 고를 수 있어요 (보기 거르기가 보정 대기 중이면 숨겨요).
        [Test]
        public void RejoinStudyAgain()
        {
            HiredAfterStudy();
            ResignFromWork();
            _job.Rejoin(4);
            Assert.That(_job.InterviewStudyPending, Is.False);
            _job.ChooseCareer(Career.Office);
            Do(JobPrepRules.InterviewStudyId);
            Assert.That(_job.InterviewStudyPending, Is.True);
        }

        [Test]
        public void RejoinOnlyWhenJoined()
        {
            Hired();
            _job.OpenTransfer(2, "C");
            Assert.Throws<InvalidOperationException>(() => _job.Rejoin(4), "이직 시즌");
            Assert.That(_job.Phase, Is.EqualTo(JobPhase.Season));
            Assert.That(_job.CareerFixed, Is.False);
            _job.EndSeason();
            _job.Rejoin(4);
            Assert.Throws<InvalidOperationException>(() => _job.Rejoin(5), "이미 재취업 중");
            Assert.That(_job.CareerYears, Is.EqualTo(4));
        }

        // 재직 중 보기 거르기는 직장 세션 것이에요. 이직 시즌을 열어도 취업 준비 거르기로 바꾸지 않아요.
        [Test]
        public void TransferKeepsWorkFilter()
        {
            Hired();
            _job.Detach();
            var work = new WorkSession(_school, WorkStart.From(_job.Hire), new LoanLedger(), new FakeRandom());
            work.Begin();
            Assert.That(_school.HasAnyAt(Place.Academy, "work"), Is.False);
            _job.OpenTransfer(2, "C");
            Assert.That(_school.HasAnyAt(Place.Academy, "work"), Is.False);
        }

        // Detach 없이 Rejoin해도 칸 알림은 한 번만 붙어요. 두 번 붙으면 자격증 단계가 두 배로 올라요.
        [Test]
        public void RejoinSubscribesOnce()
        {
            Hired();
            _job.Rejoin(1);
            _job.ChooseCareer(Career.Office);
            _school.AddMoney(100000000);
            for (var i = 0; i < GameCalendar.SlotsPerYear; i++)
            {
                Do(JobPrepRules.CertificateId);
            }

            int steps = _job.Certificates * JobPrepRules.CertificateStepsPerCert + _job.CertificateProgress;
            Assert.That(steps, Is.EqualTo(3), "한 해 합은 3단계예요 (결정 397)");
        }

        private void AssertPrepYear()
        {
            Do(JobPrepRules.InterviewStudyId);
            Assert.That(_job.InterviewStudyPending, Is.True, "칸 알림을 다시 들어요");
            for (var i = 1; i < GameCalendar.SlotsPerYear; i++)
            {
                Assert.That(_job.SeasonReady, Is.False);
                Do(JobPrepRules.RestId);
            }

            Assert.That(_job.SeasonReady, Is.True);
            _job.OpenSeason();
            Assert.That(_job.IsTransfer, Is.False);
            Assert.That(StateOf("S"), Is.EqualTo(OfferState.Open), "전체 근속 4년이라 고졸도 S가 열려요");
        }
    }
}
