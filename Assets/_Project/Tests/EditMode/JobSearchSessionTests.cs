using System;
using System.Collections.Generic;
using NUnit.Framework;
using NthLife.Core;
using NthLife.DataModels;
using NthLife.Gauges;
using NthLife.Life;

namespace NthLife.Tests
{
    /// <summary>
    /// 취업 준비 해와 진로·자격증·연습·병역 상태 (취업 구현 계획 Task 5, R2·R7·R15·R16, Review Focus 2·3).
    /// </summary>
    public sealed class JobSearchSessionTests
    {
        private const string Vocational = "school_vocational_high";
        private const int Rich = 100000000;

        private SchoolLifeSession _school;
        private AdmissionSession _admission;
        private UniversitySession _univ;
        private JobSearchSession _job;
        private PrototypeRulesData _rules;

        // 고교·대학 보기(모두 같은 효과)에 실제 취준 보기를 더한 표예요 (JobPrepPhaseTests와 같은 방식).
        private static ChoiceTable Table()
        {
            ChoiceTable table = TestTables.Uniform(0, new GaugeValues { stamina = 5, mental = 5, health = 5 });
            var all = new List<ChoiceData>(table.choices);
            all.AddRange(Array.FindAll(TestData.Choices().choices, choice => choice.stage == "jobprep"));
            table.choices = all.ToArray();
            return table;
        }

        private void NewSchool(string gender, string schoolId)
        {
            _rules = TestData.Rules();
            _school = new SchoolLifeSession(Table(), TestData.Schools(), _rules, new SystemRandom(7));
            _school.Start(4, gender, schoolId);
        }

        private void PlaySlots(int count)
        {
            for (var i = 0; i < count; i++)
            {
                DrainCampus();
                _school.Choose(_school.BeginSlot().Affordable[0]);
            }
        }

        // 대학 중이면 휴학은 거절하고 등록금은 대출로 내요.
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

        private void FinishHighSchool(string gender, string schoolId, int technicalBeforeLast = -1)
        {
            NewSchool(gender, schoolId);
            PlaySlots(3 * GameCalendar.SlotsPerYear - 1);
            if (technicalBeforeLast >= 0)
            {
                _school.Gauges.Set(GaugeType.Technical, technicalBeforeLast);
            }

            PlaySlots(1);
            _admission = new AdmissionSession(_school, TestData.Schools(), TestData.Universities(),
                new FakeRandom(0.0), new PlayRandom());
            _admission.ChooseTrack("science");
            _admission.ContinueToPath();
        }

        // 정장은 취업 준비 보기에서 빠지고 회사 고르기에서 바로 사요 (게시판 11). 옛 세이브의 정장 칸은 id로 되살아나요.
        [Test]
        public void SuitIsNeverOfferedAsAChoice()
        {
            HighSchoolOnly(TestData.GeneralHigh);
            _job.Begin();
            _job.ChooseCareer(Career.Developer);
            _school.BeginSlot();
            Assert.That(IdsAt(Place.Outing), Does.Not.Contain(JobPrepRules.SuitId));
            Assert.That(_school.FindChoice(JobPrepRules.SuitId).id, Is.EqualTo(JobPrepRules.SuitId));
        }

        [Test]
        public void SuitIsBoughtOnceWithMoney()
        {
            HighSchoolOnly(TestData.GeneralHigh);
            _job.Begin();
            _job.ChooseCareer(Career.Developer);
            _school.AddMoney(199999 - _school.Money);
            Assert.That(_job.BuySuit(), Is.False, "돈이 모자라요");
            Assert.That(_job.HasSuit, Is.False);
            _school.AddMoney(1);
            int before = HiringRules.ShownRate(_job.Profile(), "C", null);
            Assert.That(_job.BuySuit(), Is.True);
            Assert.That(_school.Money, Is.Zero);
            Assert.That(HiringRules.ShownRate(_job.Profile(), "C", null), Is.EqualTo(before + HiringRules.SuitBonus));
            _school.AddMoney(500000);
            Assert.That(_job.BuySuit(), Is.False, "한 번만 사요");
            Assert.That(_school.Money, Is.EqualTo(500000));
        }

        private JobSearchSession NewJob()
        {
            return new JobSearchSession(_school, _admission, _univ, TestData.Bank(), new FakeRandom());
        }

        // 진학 안 함으로 고교를 끝낸 판이에요.
        private void HighSchoolOnly(string schoolId, string gender = "male", int technicalBeforeLast = -1)
        {
            FinishHighSchool(gender, schoolId, technicalBeforeLast);
            _admission.SkipCollege();
            _univ = new UniversitySession(_school, _admission, TestData.Universities(), new FakeRandom());
            _job = NewJob();
        }

        // 4년제(majorIndex: 0 공대, 2 인문·사회) 또는 전문대에 들어가 졸업한 판이에요.
        private void Graduated(string gender, int majorIndex = 0, bool junior = false)
        {
            Enroll(gender, majorIndex, junior);
            PlaySlots((junior ? 2 : 4) * GameCalendar.SlotsPerYear);
            Assert.That(_univ.IsGraduated, Is.True);
            _job = NewJob();
        }

        private void Enroll(string gender, int majorIndex, bool junior)
        {
            FinishHighSchool(gender, TestData.GeneralHigh);
            if (junior)
            {
                Assert.That(_admission.ApplyJuniorCollege().Admitted, Is.True);
            }
            else
            {
                MajorOption option = _admission.MajorOptions()[majorIndex];
                Assert.That(_admission.Apply(option.Universities[0].id, option.Major.id).Admitted, Is.True);
            }

            _univ = new UniversitySession(_school, _admission, TestData.Universities(), new FakeRandom());
            _univ.Begin();
        }

        private void GraduatedMale() => Graduated("male");

        private void GraduatedFemale() => Graduated("female");

        private ChoiceData Find(string id)
        {
            for (var i = 0; i < JobPrepRules.PracticeIds.Count; i++)
            {
                if (JobPrepRules.PracticeIds[i] == id)
                {
                    return JobPrepRules.Practice(i, _job.Career, _job.Education);
                }
            }

            return id == JobPrepRules.AbilityStudyId
                ? JobPrepRules.AbilityStudy(_job.Career, _job.Education)
                : Array.Find(TestData.Choices().choices, choice => choice.id == id);
        }

        // 칸 하나를 시작해 그 보기로 끝까지 지나요.
        private void Do(string id)
        {
            _school.BeginSlot();
            Complete(id);
        }

        private void Complete(string id)
        {
            _school.AddMoney(Rich);
            ChoiceData choice = Find(id);
            _school.ChooseAtPlace(Places.Of(choice), choice);
        }

        // 시작한 칸에서 그 장소를 여러 번 뽑아 나온 보기 id를 모아요 (값은 바꾸지 않아요).
        private HashSet<string> IdsAt(Place place)
        {
            _school.AddMoney(Rich);
            var ids = new HashSet<string>();
            for (var i = 0; i < 80; i++)
            {
                ids.Add(_school.PickForPlace(place).id);
            }

            return ids;
        }

        // 지원 시즌을 열고 바로 끝낸 뒤 다음 취준 해의 진로를 골라요.
        private void NextYear(Career career)
        {
            _job.OpenSeason();
            _job.EndSeason();
            _job.ChooseCareer(career);
        }

        // 취준 한 해 칸 4개를 TownLoop(4배속, 큰 Tick)로 끝까지 지나고 칸마다 지나간 날 번호를 돌려줘요.
        private List<List<int>> RunYear()
        {
            var loop = new TownLoop(_school, _rules) { Speed = 4f };
            var slots = new List<List<int>>();
            loop.DayPassed += day => slots[slots.Count - 1].Add(day);
            for (var i = 0; i < GameCalendar.SlotsPerYear; i++)
            {
                slots.Add(new List<int>());
                StartSlot(loop);
                var ticks = 0;
                while (!loop.Tick(10f))
                {
                    Assert.That(++ticks, Is.LessThan(100000));
                }
            }

            return slots;
        }

        private static void StartSlot(TownLoop loop)
        {
            SlotKind kind = loop.Begin();
            if (kind == SlotKind.Choice)
            {
                loop.StartChosen(loop.Slot.Affordable[0]);
            }
            else if (kind == SlotKind.Hospital)
            {
                loop.StartHospital();
            }

            if (loop.Paused)
            {
                loop.Tap(Place.Home);
            }

            loop.Arrive();
        }

        [Test]
        public void BeginRequiresFinishedLife()
        {
            NewSchool("male", TestData.GeneralHigh);
            PlaySlots(2 * GameCalendar.SlotsPerYear - 1);
            _admission = new AdmissionSession(_school, TestData.Schools(), TestData.Universities(), new FakeRandom());
            Assert.Throws<InvalidOperationException>(() => NewJob().Begin());

            Enroll("male", 0, false);
            PlaySlots(4);
            Assert.Throws<InvalidOperationException>(() => NewJob().Begin());

            HighSchoolOnly(TestData.GeneralHigh);
            _job.Begin();
            Assert.Throws<InvalidOperationException>(() => _job.Begin());
        }

        [Test]
        public void BeginRefusesEarlyEndedLife()
        {
            NewSchool("male", TestData.GeneralHigh);
            PlaySlots(3 * GameCalendar.SlotsPerYear - 1);
            _school.Gauges.Set(GaugeType.Stamina, -100);
            _school.Gauges.Set(GaugeType.Mental, -100);
            PlaySlots(1);
            Assert.That(_school.IsEarlyEnded, Is.True);
            _admission = new AdmissionSession(_school, TestData.Schools(), TestData.Universities(), new FakeRandom());
            _univ = new UniversitySession(_school, _admission, TestData.Universities(), new FakeRandom());
            Assert.Throws<InvalidOperationException>(() => NewJob().Begin());
        }

        [Test]
        public void HighSchoolGraduateStartsJobSearch()
        {
            HighSchoolOnly(TestData.GeneralHigh);
            Assert.That(_job.Phase, Is.EqualTo(JobPhase.NotStarted));
            _job.Begin();
            Assert.That(_job.Phase, Is.EqualTo(JobPhase.PickCareer));
            Assert.That(_job.Education, Is.EqualTo(Education.HighSchool));
            Assert.That(_job.UniversityGrade, Is.Null);
            Assert.That(_job.HasCareer, Is.False);
            Assert.That(_job.PrepYears, Is.EqualTo(0));
            Assert.That(_job.Profile().MajorMatch, Is.False);
        }

        [Test]
        public void HighSchoolGraduateAfterRetakeStartsJobSearch()
        {
            FinishHighSchool("female", TestData.GeneralHigh);
            _admission.StartRetake();
            PlaySlots(GameCalendar.SlotsPerYear);
            _admission.FinishRetake();
            _admission.ChooseTrack("science");
            _admission.ContinueToPath();
            _admission.SkipCollege();
            _job = NewJob();
            _job.Begin();
            Assert.That(_job.Phase, Is.EqualTo(JobPhase.PickCareer));
            Assert.That(_job.Education, Is.EqualTo(Education.HighSchool));
        }

        [Test]
        public void JuniorCollegeIsItsOwnEducation()
        {
            Graduated("female", 0, true);
            _job.Begin();
            _job.ChooseCareer(Career.Developer);
            Assert.That(_job.Education, Is.EqualTo(Education.JuniorCollege));
            Assert.That(_job.UniversityGrade, Is.EqualTo("E"));
            Assert.That(_univ.Major.id, Is.EqualTo("major_engineering")); // 공대 성향이어도 전공 일치는 없어요 (R16)
            HireProfile profile = _job.Profile();
            Assert.That(profile.MajorMatch, Is.False);
            Assert.That(profile.Education, Is.EqualTo(Education.JuniorCollege));
        }

        [Test]
        public void JuniorCollegeRateIsBaseMinusTenWithoutLock()
        {
            Graduated("female", 0, true);
            _job.Begin();
            _job.ChooseCareer(Career.Developer);
            _school.Gauges.Set(GaugeType.Coding, 50); // 능력치 보정 0
            HireProfile profile = _job.Profile();
            Assert.That(profile.Ability, Is.EqualTo(50));
            int grade = profile.GradeA ? HiringRules.GradeABonus : 0; // 학점 A면 +2 (게시판 22)
            Assert.That(HiringRules.ShownRate(profile, "E", null), Is.EqualTo(85 - 10 + grade));
            Assert.That(HiringRules.ShownRate(profile, "C", null), Is.EqualTo(50 - 10 + grade));
            Assert.That(HiringRules.LockedForFirstJob(profile.Education, "S", profile.CareerYears), Is.False);
            Assert.That(HiringRules.LockedForFirstJob(profile.Education, "A", profile.CareerYears), Is.False);
        }

        [Test]
        public void MajorMatchOnlyForFourYearMatchingMajor()
        {
            Graduated("female", 0);
            _job.Begin();
            _job.ChooseCareer(Career.Developer);
            Assert.That(_job.Profile().MajorMatch, Is.True);
            Assert.That(_job.Profile().UniversityGrade, Is.EqualTo(_univ.University.grade));
            NextYearAfterSlots(Career.Office);
            Assert.That(_job.Profile().MajorMatch, Is.False);

            Graduated("female", 2);
            _job.Begin();
            _job.ChooseCareer(Career.Office);
            Assert.That(_job.Profile().MajorMatch, Is.True);
            NextYearAfterSlots(Career.Developer);
            Assert.That(_job.Profile().MajorMatch, Is.False);
        }

        private void NextYearAfterSlots(Career career)
        {
            for (var i = 0; i < GameCalendar.SlotsPerYear; i++)
            {
                Do(JobPrepRules.RestId);
            }

            NextYear(career);
        }

        [Test]
        public void ChooseCareerStartsPrepYear()
        {
            GraduatedFemale();
            _job.Begin();
            _job.ChooseCareer(Career.Developer);
            Assert.That(_job.Phase, Is.EqualTo(JobPhase.Preparing));
            Assert.That(_job.HasCareer, Is.True);
            Assert.That(_job.PrepYears, Is.EqualTo(1));
            Assert.That(_school.Stage, Is.EqualTo("jobprep"));
            ChoiceData study = JobPrepRules.AbilityStudy(Career.Developer, Education.University);
            Assert.That(study.title, Is.EqualTo("코딩 공부"));
            Assert.That(study.effects.coding, Is.EqualTo(15));
            Assert.That(JobPrepRules.AbilityStudy(Career.Office, Education.University).title, Is.EqualTo("언어 공부"));
            _school.BeginSlot();
            Assert.That(IdsAt(Places.Of(study)), Does.Contain(JobPrepRules.AbilityStudyId));
            Assert.That(IdsAt(Place.HomeStudy), Is.SupersetOf(JobPrepRules.PracticeIds));
        }

        [Test]
        public void HighSchoolCareerUsesTechnical()
        {
            HighSchoolOnly(TestData.GeneralHigh);
            _job.Begin();
            _job.ChooseCareer(Career.Developer);
            ChoiceData study = JobPrepRules.AbilityStudy(Career.Developer, Education.HighSchool);
            Assert.That(study.title, Is.EqualTo("기술 공부"));
            Assert.That(study.effects.technical, Is.EqualTo(JobPrepRules.AbilityStudyGain));
            Assert.That(study.effects.mental, Is.EqualTo(JobPrepRules.AbilityStudyMental));
            Assert.That(study.cost.money, Is.EqualTo(JobPrepRules.AbilityStudyCost));
            ChoiceData practice = JobPrepRules.Practice(0, Career.Developer, Education.HighSchool);
            Assert.That(practice.effects.technical, Is.EqualTo(JobPrepRules.PracticeAbilityGain));
            Assert.That(practice.effects.coding, Is.EqualTo(0));
            GaugeType officeAbility = JobPrepRules.CareerAbility(Career.Office, Education.HighSchool);
            Assert.That(officeAbility, Is.EqualTo(GaugeType.Technical));
            int before = _school.Gauges.Get(GaugeType.Technical);
            Do(JobPrepRules.PracticeIds[0]);
            // 능력치 효과는 성향 배율(EffectApplier)을 받아서 +3보다 클 수 있어요.
            Assert.That(_school.Gauges.Get(GaugeType.Technical), Is.GreaterThanOrEqualTo(before + 3));
            Assert.That(_job.Profile().Ability, Is.EqualTo(_school.Gauges.Get(GaugeType.Technical)));
        }

        [Test]
        public void PracticeTitlesFollowCareer()
        {
            Assert.That(PracticeTitle(0, Career.Developer), Is.EqualTo("코딩 테스트 연습"));
            Assert.That(PracticeTitle(1, Career.Developer), Is.EqualTo("포트폴리오 만들기"));
            Assert.That(PracticeTitle(0, Career.Office), Is.EqualTo("업무 상식 공부"));
            Assert.That(PracticeTitle(1, Career.Office), Is.EqualTo("문서·발표 연습"));
            ChoiceData office = JobPrepRules.Practice(1, Career.Office, Education.JuniorCollege);
            Assert.That(office.effects.language, Is.EqualTo(3));
            Assert.That(office.cost.money, Is.EqualTo(0));
            Assert.That(office.category, Is.EqualTo("study"));
            Assert.That(office.stage, Is.EqualTo("jobprep"));
            Assert.That(Places.Of(office), Is.EqualTo(Place.HomeStudy));
            var ids = new[] { "choice_job_practice_1", "choice_job_practice_2" };
            Assert.That(JobPrepRules.PracticeIds, Is.EqualTo(ids));
        }

        private static string PracticeTitle(int index, Career career) =>
            JobPrepRules.Practice(index, career, Education.University).title;

        [Test]
        public void PrepYearPassesEveryDay()
        {
            HighSchoolOnly(TestData.GeneralHigh);
            _job.Begin();
            _job.ChooseCareer(Career.Office);
            Assert.That(_job.SeasonReady, Is.False);
            List<List<int>> slots = RunYear();
            var total = 0;
            for (var slot = 0; slot < GameCalendar.SlotsPerYear; slot++)
            {
                int days = GameCalendar.DaysIn(slot);
                Assert.That(slots[slot].Count, Is.EqualTo(days), $"칸 {slot}");
                for (var day = 0; day < days; day++)
                {
                    Assert.That(slots[slot][day], Is.EqualTo(day));
                }

                total += slots[slot].Count;
            }

            Assert.That(total, Is.EqualTo(365));
            Assert.That(_job.SeasonReady, Is.True);
        }

        [Test]
        public void CertificateSplitByDays()
        {
            GraduatedFemale();
            _job.Begin();
            _job.ChooseCareer(Career.Developer);
            // 자격증 공부 단계는 칸 날수에 비례해 쌓여요(결정 397): 1학기 +1, 여름 +0, 2학기 +1, 겨울 +1.
            Assert.That(StudyCertificateYear(), Is.EqualTo(new[] { 1, 1, 2, 3 }));
            Assert.That(_job.Certificates, Is.EqualTo(1));
            NextYear(Career.Developer);
            StudyCertificateYear();
            Assert.That(_job.Certificates, Is.EqualTo(JobPrepRules.MaxCertificates), "두 해 8칸 = 단계 6 = 자격증 3개");
            Assert.That(_job.Profile().Certificates, Is.EqualTo(3));
            NextYear(Career.Developer);
            _school.BeginSlot();
            Assert.That(IdsAt(Place.HomeStudy), Does.Not.Contain(JobPrepRules.CertificateId));
            Complete(JobPrepRules.CertificateId); // 숨겨져도 들어오면 3개를 넘지 않아요
            Assert.That(_job.Certificates, Is.EqualTo(3));
        }

        // 한 해 4칸 모두 자격증 공부를 하고, 칸마다 끝난 뒤의 단계 합(자격증 × 단계 + 진행)을 돌려줘요.
        private List<int> StudyCertificateYear()
        {
            var steps = new List<int>();
            for (var slot = 0; slot < GameCalendar.SlotsPerYear; slot++)
            {
                RefillSurvival(); // 공부만 8칸 이어 해도 입원 칸이 되지 않게요
                Do(JobPrepRules.CertificateId);
                steps.Add(_job.Certificates * JobPrepRules.CertificateStepsPerCert + _job.CertificateProgress);
            }

            return steps;
        }

        private void RefillSurvival()
        {
            foreach (GaugeType type in GaugeTypes.Survival)
            {
                _school.Gauges.Set(type, 100);
            }
        }

        [Test]
        public void PracticeSplitByDays()
        {
            GraduatedFemale();
            _job.Begin();
            _job.ChooseCareer(Career.Developer);
            _school.BeginSlot();
            Assert.That(IdsAt(Place.HomeStudy), Does.Contain(JobPrepRules.CertificateId));
            Assert.That(PracticeYear(), Is.EqualTo(new[] { 1, 1, 2, 3 }), "칸마다 +1·+0·+1·+1 (칸 날수 비례, 결정 397)");
            NextYear(Career.Developer);
            Assert.That(_job.PracticeLevel, Is.EqualTo(JobPrepRules.MaxPracticeLevel));
            _school.BeginSlot();
            HashSet<string> ids = IdsAt(Place.HomeStudy);
            Assert.That(ids, Does.Not.Contain(JobPrepRules.PracticeIds[0]));
            Assert.That(ids, Does.Not.Contain(JobPrepRules.PracticeIds[1]));
            Complete(JobPrepRules.PracticeIds[0]); // 숨겨져도 들어오면 3을 넘지 않아요
            Assert.That(_job.PracticeLevel, Is.EqualTo(3));
            NextYearAfterRest(Career.Office, GameCalendar.SlotsPerYear - 1);
            Assert.That(_job.PracticeLevel, Is.EqualTo(0), "진로를 바꾸면 0이에요");
            Assert.That(_job.Profile().PracticeLevel, Is.EqualTo(0));
        }

        // 이미 시작한 첫 칸부터 한 해 4칸 모두 연습을 하고(두 연습을 번갈아), 칸마다 끝난 뒤의 연습 단계를 돌려줘요.
        private List<int> PracticeYear()
        {
            var levels = new List<int>();
            for (var slot = 0; slot < GameCalendar.SlotsPerYear; slot++)
            {
                if (slot > 0)
                {
                    _school.BeginSlot();
                }

                Complete(JobPrepRules.PracticeIds[slot % 2]);
                levels.Add(_job.PracticeLevel);
            }

            return levels;
        }

        [Test]
        public void PracticeCarryResetsOnCareerChange()
        {
            GraduatedFemale();
            _job.Begin();
            _job.ChooseCareer(Career.Developer);
            Do(JobPrepRules.PracticeIds[0]);
            Do(JobPrepRules.PracticeIds[1]); // 여름 칸 몫(+0)은 나머지로 남아요
            Do(JobPrepRules.RestId);
            Do(JobPrepRules.RestId);
            NextYear(Career.Office);
            Assert.That(_job.PracticeLevel, Is.EqualTo(0));
            Do(JobPrepRules.PracticeIds[0]);
            Do(JobPrepRules.PracticeIds[1]);
            Assert.That(_job.PracticeLevel, Is.EqualTo(1), "새 진로는 앞 진로의 나머지 없이 처음부터 세요 (+1·+0)");
        }

        [Test]
        public void OneTimeNotSplit()
        {
            GraduatedFemale();
            _job.Begin();
            _job.ChooseCareer(Career.Office);
            Do(JobPrepRules.RestId);
            Assert.That(_school.SlotInYear, Is.EqualTo(GameCalendar.SummerSlot));
            Do(JobPrepRules.SuitId);
            Assert.That(_job.HasSuit, Is.True, "정장은 짧은 여름 칸에 골라도 바로 표시돼요 (한 번만 하는 표시, C7)");
        }

        private void NextYearAfterRest(Career career, int slots)
        {
            for (var i = 0; i < slots; i++)
            {
                Do(JobPrepRules.RestId);
            }

            NextYear(career);
        }

        [Test]
        public void OneTimeChoicesHide()
        {
            GraduatedFemale();
            _job.Begin();
            _job.ChooseCareer(Career.Office);
            _school.BeginSlot();
            Assert.That(_school.HasAnyAt(Place.Work, "jobprep"), Is.True);
            Assert.That(IdsAt(Place.Outing), Does.Not.Contain(JobPrepRules.SuitId)); // 회사 고르기에서 사요 (게시판 11)
            Complete(JobPrepRules.InterviewStudyId);
            Assert.That(_job.InterviewStudyPending, Is.True);
            _school.BeginSlot();
            Assert.That(IdsAt(Place.Academy), Does.Not.Contain(JobPrepRules.InterviewStudyId));
            Complete(JobPrepRules.SuitId);
            Do(JobPrepRules.InternId);
            Assert.That(_job.HasSuit, Is.True);
            Assert.That(_job.InternDone, Is.True);
            Assert.That(_job.Profile().Suit && _job.Profile().Intern && _job.Profile().InterviewStudy, Is.True);
            Do(JobPrepRules.RestId);
            NextYear(Career.Office);
            _school.BeginSlot();
            Assert.That(_school.HasAnyAt(Place.Work, "jobprep"), Is.False);
            Assert.That(IdsAt(Place.Outing), Does.Not.Contain(JobPrepRules.SuitId));
        }

        [Test]
        public void MilitaryOnlyAtYearStart()
        {
            GraduatedMale();
            _job.Begin();
            Assert.That(_job.NeedsMilitary, Is.True);
            Assert.That(_job.CanServeMilitaryNow, Is.True);
            _job.ChooseCareer(Career.Developer);
            Assert.That(_job.CanServeMilitaryNow, Is.False);
            Assert.Throws<InvalidOperationException>(() => _job.StartMilitary());
            Do(JobPrepRules.RestId);
            Assert.That(_job.CanServeMilitaryNow, Is.False);
            Assert.Throws<InvalidOperationException>(() => _job.StartMilitary());
            Assert.Throws<InvalidOperationException>(() => _univ.StartMilitaryService()); // 칸 사이에도 대학 쪽은 막혀요
            Do(JobPrepRules.RestId);
            Do(JobPrepRules.RestId);
            Do(JobPrepRules.RestId);
            Assert.That(_job.SeasonReady, Is.True);
            Assert.That(_job.CanServeMilitaryNow, Is.False);
            _job.OpenSeason();
            Assert.That(_job.CanServeMilitaryNow, Is.False);
            _job.EndSeason();
            Assert.That(_job.CanServeMilitaryNow, Is.True);
        }

        [Test]
        public void FemaleNeverNeedsMilitary()
        {
            GraduatedFemale();
            _job.Begin();
            Assert.That(_job.NeedsMilitary, Is.False);
            Assert.That(_job.CanServeMilitaryNow, Is.False);
            Assert.Throws<InvalidOperationException>(() => _job.StartMilitary());
            _job.ChooseCareer(Career.Office);
            Assert.That(_job.CanServeMilitaryNow, Is.False);
        }

        [Test]
        public void MilitaryYearKeepsSlotsAndAddsAge()
        {
            GraduatedMale();
            _job.Begin();
            int slots = _school.SlotsDone;
            int age = _school.Age;
            SpanLoop span = _job.StartMilitary();
            Assert.That(_job.CanServeMilitaryNow, Is.False);
            Assert.Throws<InvalidOperationException>(() => _job.ChooseCareer(Career.Developer));
            Assert.Throws<InvalidOperationException>(() => _job.StartMilitary());
            span.RunToEnd();
            Assert.That(_school.SlotsDone, Is.EqualTo(slots));
            Assert.That(_school.Age, Is.EqualTo(age + 1));
            Assert.That(_job.MilitaryServed, Is.True);
            Assert.That(_job.NeedsMilitary, Is.False);
            Assert.That(_univ.MilitaryServed, Is.True);
            Assert.That(_school.Gauges.MaxOf(GaugeType.Stamina, _rules.gauge_max), Is.EqualTo(110));
            Assert.That(_job.Phase, Is.EqualTo(JobPhase.PickCareer));
            Assert.Throws<InvalidOperationException>(() => _job.StartMilitary());
            _job.ChooseCareer(Career.Developer);
            Assert.That(_job.Phase, Is.EqualTo(JobPhase.Preparing));
        }

        [Test]
        public void HighSchoolMaleServesThroughJobSearch()
        {
            HighSchoolOnly(TestData.GeneralHigh);
            _job.Begin();
            int age = _school.Age;
            long money = _school.Money;
            _job.StartMilitary().RunToEnd();
            Assert.That(_job.MilitaryServed, Is.True);
            Assert.That(_school.Age, Is.EqualTo(age + 1));
            Assert.That(_school.Money, Is.EqualTo(money + UniversityRules.MilitaryPay));
            Assert.That(_school.Gauges.MaxOf(GaugeType.Stamina, _rules.gauge_max), Is.EqualTo(110));
            Assert.That(_job.Phase, Is.EqualTo(JobPhase.PickCareer));
        }

        [Test]
        public void ServedInUniversityCarriesOver()
        {
            GraduatedMale();
            _univ.ServeMilitary();
            _job.Begin();
            Assert.That(_job.MilitaryServed, Is.True);
            Assert.That(_job.NeedsMilitary, Is.False);
            Assert.That(_job.CanServeMilitaryNow, Is.False);
        }

        [Test]
        public void VocationalPreferredNeedsTechnical70()
        {
            HighSchoolOnly(Vocational, "male", 70);
            Assert.That(_school.TechnicalAtGraduation, Is.EqualTo(70));
            _job.Begin();
            Assert.That(_job.Profile().VocationalPreferred, Is.True);

            HighSchoolOnly(Vocational, "male", 69);
            Assert.That(_school.TechnicalAtGraduation, Is.EqualTo(69));
            _job.Begin();
            Assert.That(_job.Profile().VocationalPreferred, Is.False);

            HighSchoolOnly(TestData.GeneralHigh, "male", 90);
            _job.Begin();
            Assert.That(_job.Profile().VocationalPreferred, Is.False);
        }
    }
}
