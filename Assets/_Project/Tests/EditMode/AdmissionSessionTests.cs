using System;
using System.Linq;
using NUnit.Framework;
using NthLife.DataModels;
using NthLife.Gauges;
using NthLife.Life;

namespace NthLife.Tests
{
    /// <summary>
    /// 졸업 뒤 흐름: 진로 성향 → 수능 → 지원 → 합격 판정 → 재수 (수능·대학 입학 설계 4-1~4-5).
    /// </summary>
    public sealed class AdmissionSessionTests
    {
        private static SchoolLifeSession FinishedSchool(string schoolId)
        {
            var effects = new GaugeValues { stamina = 5, mental = 5, health = 5 };
            var school = new SchoolLifeSession(TestTables.Uniform(0, effects), TestData.Schools(), TestData.Rules(), new FakeRandom());
            school.Start(2, "male", schoolId);
            while (!school.IsSchoolLifeComplete)
            {
                SlotStart slot = school.BeginSlot();
                school.Choose(slot.Affordable[0]);
            }

            return school;
        }

        private static void SetAbilities(SchoolLifeSession school, int language, int mathScience, int art, int sports)
        {
            foreach (GaugeType type in GaugeTypes.Abilities)
            {
                school.Gauges.Set(type, 0);
            }

            school.Gauges.Set(GaugeType.Language, language);
            school.Gauges.Set(GaugeType.MathScience, mathScience);
            school.Gauges.Set(GaugeType.Art, art);
            school.Gauges.Set(GaugeType.Sports, sports);
        }

        // [맡기기] 놀이 점수는 65로 보고, 합격 판정용 값을 줘요.
        private static AdmissionSession Admission(SchoolLifeSession school, params double[] afterExam)
        {
            return new AdmissionSession(
                school, TestData.Schools(), TestData.Universities(), new FakeRandom(afterExam), new PlayRandom());
        }

        [Test]
        public void DefaultTrackFollowsHighestAbility()
        {
            SchoolLifeSession school = FinishedSchool(TestData.GeneralHigh);
            AdmissionSession admission = Admission(school);
            SetAbilities(school, 10, 70, 0, 0);
            Assert.That(admission.DefaultTrack(), Is.EqualTo("science"));
            SetAbilities(school, 90, 10, 0, 0);
            Assert.That(admission.DefaultTrack(), Is.EqualTo("humanities"));
            SetAbilities(school, 10, 10, 95, 0);
            Assert.That(admission.DefaultTrack(), Is.EqualTo("arts"));
        }

        [Test]
        public void ChooseTrackTakesExamAndMovesToExamResult()
        {
            SchoolLifeSession school = FinishedSchool(TestData.GeneralHigh);
            SetAbilities(school, 30, 30, 30, 0);
            AdmissionSession admission = Admission(school);
            Assert.That(admission.Phase, Is.EqualTo(AdmissionPhase.PickTrack));
            admission.ChooseTrack("science");
            Assert.That(admission.Phase, Is.EqualTo(AdmissionPhase.ExamResult));
            Assert.That(admission.Track, Is.EqualTo("science"));
            Assert.That(admission.Exam.Grade, Is.EqualTo("B"));
            admission.ContinueToPath();
            Assert.That(admission.Phase, Is.EqualTo(AdmissionPhase.PickPath));
        }

        [Test]
        public void ChooseTrackBeforeSchoolEndsOrAfterEarlyEndThrows()
        {
            var running = new SchoolLifeSession(TestTables.Uniform(0, new GaugeValues()), TestData.Schools(), TestData.Rules(), new FakeRandom());
            running.Start(2, "male", TestData.GeneralHigh);
            AdmissionSession admission = Admission(running);
            Assert.Throws<System.InvalidOperationException>(() => admission.ChooseTrack("science"));
        }

        [Test]
        public void ScienceHighBonusRaisesOddsOnlyForScienceMajors()
        {
            SchoolLifeSession school = FinishedSchool("school_science_high");
            SetAbilities(school, 30, 30, 0, 0);
            AdmissionSession admission = Admission(school, 0.0);
            admission.ChooseTrack("science");
            admission.ContinueToPath();
            var options = admission.MajorOptions();
            Assert.That(options.First(o => o.Major.id == "major_engineering").Bonus, Is.EqualTo(3));
            Assert.That(options.First(o => o.Major.id == "major_humanities").Bonus, Is.EqualTo(0));
            ApplyResult result = admission.Apply("univ_b", "major_engineering");
            Assert.That(result.Odds, Is.EqualTo(UniversitySystem.SameGradeOdds + 3));
            Assert.That(result.Bonus, Is.EqualTo(3));
        }

        [Test]
        public void ArtsMajorUsesArtsGrade()
        {
            SchoolLifeSession school = FinishedSchool(TestData.GeneralHigh);
            SetAbilities(school, 30, 30, 30, 90);
            AdmissionSession admission = Admission(school);
            admission.ChooseTrack("arts");
            admission.ContinueToPath();
            var options = admission.MajorOptions();
            Assert.That(options.First(o => o.Major.id == "major_engineering").Grade, Is.EqualTo("B"));
            Assert.That(options.First(o => o.Major.id == "major_arts").Grade, Is.EqualTo("S"));
        }

        [Test]
        public void ApplyRejectedStaysOnPickPathAndCanTryAgain()
        {
            SchoolLifeSession school = FinishedSchool(TestData.GeneralHigh);
            SetAbilities(school, 30, 30, 0, 0);
            AdmissionSession admission = Admission(school, 0.99);
            admission.ChooseTrack("humanities");
            admission.ContinueToPath();
            ApplyResult first = admission.Apply("univ_b", "major_humanities");
            Assert.That(first.Admitted, Is.False);
            Assert.That(admission.Phase, Is.EqualTo(AdmissionPhase.PickPath));
            Assert.That(admission.EnrolledUniversityId, Is.Null);
            ApplyResult second = admission.Apply("univ_c", "major_humanities");
            Assert.That(second.Admitted, Is.True);
        }

        [Test]
        public void ApplyAdmittedMovesToResultWithIds()
        {
            SchoolLifeSession school = FinishedSchool(TestData.GeneralHigh);
            SetAbilities(school, 30, 30, 0, 0);
            AdmissionSession admission = Admission(school, 0.0);
            admission.ChooseTrack("science");
            admission.ContinueToPath();
            admission.Apply("univ_b", "major_engineering");
            Assert.That(admission.Phase, Is.EqualTo(AdmissionPhase.Result));
            Assert.That(admission.EnrolledUniversityId, Is.EqualTo("univ_b"));
            Assert.That(admission.EnrolledMajorId, Is.EqualTo("major_engineering"));
        }

        [Test]
        public void ApplyOutsideRangeThrows()
        {
            SchoolLifeSession school = FinishedSchool(TestData.GeneralHigh);
            SetAbilities(school, 30, 30, 0, 0);
            AdmissionSession admission = Admission(school);
            admission.ChooseTrack("science");
            admission.ContinueToPath();
            Assert.Throws<System.ArgumentException>(() => admission.Apply("univ_s", "major_engineering"));
        }

        // 맡기면 능력치 0이어도 D라서, 직접 풀어 모두 틀려요 (게시판 14).
        private static void FailExam(AdmissionSession admission)
        {
            admission.StartExam("humanities");
            for (int area = 0; area < SuneungRules.Areas; area++)
            {
                admission.FinishArea(area, 0);
            }
        }

        [Test] // 취업학교만 수능 없이 [바로 취업]으로 가고, 저장해도 이어져요 (게시판 82)
        public void VocationalSchoolCanGoStraightToWork()
        {
            AdmissionSession general = Admission(FinishedSchool(TestData.GeneralHigh));
            Assert.That(general.CanGoStraightToWork, Is.False);
            Assert.Throws<InvalidOperationException>(() => general.GoStraightToWork());

            SchoolLifeSession school = FinishedSchool(AdmissionSession.VocationalSchoolId);
            AdmissionSession admission = Admission(school);
            admission.GoStraightToWork();
            Assert.That(admission.Phase, Is.EqualTo(AdmissionPhase.Result));
            Assert.That(admission.SkippedCollege, Is.True);
            Assert.That(admission.Exam, Is.Null);

            AdmissionSession resumed = Admission(school);
            resumed.Restore(admission.ToSave());
            Assert.That(resumed.Phase, Is.EqualTo(AdmissionPhase.Result));
            Assert.That(resumed.SkippedCollege, Is.True);
        }

        [Test]
        public void SkipCollegeAndJuniorCollegeWorkForLowestGrade()
        {
            SchoolLifeSession school = FinishedSchool(TestData.GeneralHigh);
            SetAbilities(school, 0, 0, 0, 0);
            AdmissionSession admission = Admission(school, 0.0);
            FailExam(admission);
            Assert.That(admission.Exam.Grade, Is.EqualTo("E"));
            admission.ContinueToPath();
            Assert.That(admission.MajorOptions().All(o => o.Universities.Count > 0), Is.True);
            ApplyResult junior = admission.ApplyJuniorCollege();
            Assert.That(junior.Admitted, Is.True);
            Assert.That(admission.EnrolledUniversityId, Is.EqualTo("univ_junior"));

            AdmissionSession skipper = Admission(FinishedSchool(TestData.GeneralHigh));
            skipper.ChooseTrack("science");
            skipper.ContinueToPath();
            skipper.SkipCollege();
            Assert.That(skipper.Phase, Is.EqualTo(AdmissionPhase.Result));
            Assert.That(skipper.EnrolledUniversityId, Is.Null);
            Assert.That(skipper.SkippedCollege, Is.True);
        }

        [Test]
        public void RetakeBringsBackToPickTrackAfterOneYear()
        {
            SchoolLifeSession school = FinishedSchool(TestData.GeneralHigh);
            AdmissionSession admission = Admission(school);
            Assert.Throws<System.InvalidOperationException>(() => admission.StartRetake());
            admission.ChooseTrack("science");
            admission.ContinueToPath();
            admission.StartRetake();
            Assert.That(admission.Phase, Is.EqualTo(AdmissionPhase.Retake));
            Assert.That(admission.RetakeCount, Is.EqualTo(1));
            Assert.That(school.IsSchoolLifeComplete, Is.False);
            while (!school.IsSchoolLifeComplete)
            {
                school.Choose(school.BeginSlot().Affordable[0]);
            }

            admission.FinishRetake();
            Assert.That(admission.Phase, Is.EqualTo(AdmissionPhase.PickTrack));
            Assert.That(admission.Exam, Is.Null);
            Assert.That(school.History.Count, Is.EqualTo(4 * GameCalendar.SlotsPerYear));
        }

        [Test]
        public void RejectedUniversityAndMajorCannotBeAppliedAgain()
        {
            SchoolLifeSession school = FinishedSchool(TestData.GeneralHigh);
            SetAbilities(school, 30, 30, 0, 0);
            AdmissionSession admission = Admission(school, 0.99);
            admission.ChooseTrack("humanities");
            admission.ContinueToPath();
            Assert.That(admission.Apply("univ_b", "major_humanities").Admitted, Is.False);
            Assert.Throws<System.ArgumentException>(() => admission.Apply("univ_b", "major_humanities"));
            MajorOption humanities = admission.MajorOptions().Single(o => o.Major.id == "major_humanities");
            Assert.That(humanities.Universities.Any(u => u.id == "univ_b"), Is.False);
            Assert.That(humanities.Universities.Any(u => u.id == "univ_c"), Is.True);
            MajorOption engineering = admission.MajorOptions().Single(o => o.Major.id == "major_engineering");
            Assert.That(engineering.Universities.Any(u => u.id == "univ_b"), Is.True);
        }

        [Test]
        public void RejectedJuniorCollegeCannotBeAppliedAgain()
        {
            SchoolLifeSession school = FinishedSchool(TestData.GeneralHigh);
            AdmissionSession admission = Admission(school, 0.99);
            admission.ChooseTrack("science");
            admission.ContinueToPath();
            Assert.That(admission.JuniorCollegeRejected, Is.False);
            Assert.That(admission.ApplyJuniorCollege().Admitted, Is.False);
            Assert.That(admission.JuniorCollegeRejected, Is.True);
            Assert.Throws<System.InvalidOperationException>(() => admission.ApplyJuniorCollege());
        }

        [Test]
        public void RetakeYearClearsRejectedApplications()
        {
            SchoolLifeSession school = FinishedSchool(TestData.GeneralHigh);
            SetAbilities(school, 30, 30, 0, 0);
            AdmissionSession admission = Admission(school, 0.99, 0.0);
            admission.ChooseTrack("humanities");
            admission.ContinueToPath();
            Assert.That(admission.Apply("univ_b", "major_humanities").Admitted, Is.False);
            admission.StartRetake();
            while (!school.IsSchoolLifeComplete)
            {
                school.Choose(school.BeginSlot().Affordable[0]);
            }

            SetAbilities(school, 30, 30, 0, 0);
            admission.FinishRetake();
            admission.ChooseTrack("humanities");
            admission.ContinueToPath();
            Assert.That(admission.Apply("univ_b", "major_humanities").Admitted, Is.True);
        }
    }
}
