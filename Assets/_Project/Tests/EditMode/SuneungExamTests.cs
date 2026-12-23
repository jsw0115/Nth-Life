using System;
using System.Collections.Generic;
using System.Linq;
using NthLife.Core;
using NthLife.DataModels;
using NthLife.Gauges;
using NthLife.Life;
using NUnit.Framework;

namespace NthLife.Tests
{
    /// <summary>
    /// 수능을 영역마다 보는 규칙이에요 (게시판 14): 놀이 점수, 맡기기, 끝낸 영역 저장, 다시 못 함, 재수, 옛 세이브.
    /// </summary>
    public sealed class SuneungExamTests
    {
        private static SchoolLifeSession FinishedSchool(IReadOnlyList<GaugeType> talents = null)
        {
            var effects = new GaugeValues { stamina = 5, mental = 5, health = 5 };
            var school = new SchoolLifeSession(
                TestTables.Uniform(0, effects), TestData.Schools(), TestData.Rules(), new FakeRandom());
            school.Start(2, "male", TestData.GeneralHigh, talents);
            Finish(school);
            return school;
        }

        private static void Finish(SchoolLifeSession school)
        {
            while (!school.IsSchoolLifeComplete)
            {
                school.Choose(school.BeginSlot().Affordable[0]);
            }
        }

        private static void SetAbilities(SchoolLifeSession school, int value)
        {
            foreach (GaugeType type in GaugeTypes.Abilities)
            {
                school.Gauges.Set(type, value);
            }
        }

        private static AdmissionSession Admission(SchoolLifeSession school) => new AdmissionSession(
            school, TestData.Schools(), TestData.Universities(), new FakeRandom(), new PlayRandom());

        private static AdmissionSession Revive(SchoolLifeSession school, AdmissionSaveData data)
        {
            AdmissionSession revived = Admission(school);
            revived.Restore(data);
            return revived;
        }

        [Test]
        public void PlayScoreMixesHalfWithAbility()
        {
            SchoolLifeSession school = FinishedSchool();
            SetAbilities(school, 30);
            Assert.That(SuneungSystem.AreaScore(school.Gauges, SuneungRules.Science, 0, 80), Is.EqualTo(55));
            Assert.That(SuneungSystem.AreaScore(school.Gauges, SuneungRules.Science, 0, 0), Is.EqualTo(15));
        }

        [Test]
        public void AreasFinishInOrderAndOnlyOnce()
        {
            SchoolLifeSession school = FinishedSchool();
            SetAbilities(school, 30);
            AdmissionSession admission = Admission(school);
            admission.StartExam(SuneungRules.Humanities);
            Assert.That(admission.Phase, Is.EqualTo(AdmissionPhase.Exam));
            Assert.That(admission.Exam, Is.Null);
            admission.FinishArea(0, 70);
            Assert.Throws<InvalidOperationException>(() => admission.FinishArea(0, 100), "끝낸 영역은 다시 못 해요");
            Assert.Throws<InvalidOperationException>(() => admission.FinishArea(2, 100), "건너뛸 수 없어요");
            Assert.That(admission.ExamScores, Is.EqualTo(new[] { 50 }));
            admission.FinishArea(1, 90);
            admission.FinishArea(2, 50);
            admission.FinishArea(3, 30);
            Assert.That(admission.Phase, Is.EqualTo(AdmissionPhase.ExamResult));
            SuneungResult exam = admission.Exam;
            Assert.That(new[] { exam.Korean, exam.Math, exam.English, exam.Inquiry },
                Is.EqualTo(new[] { 50, 60, 40, 30 }));
            Assert.That(exam.Score, Is.EqualTo(45.0).Within(0.001));
            Assert.Throws<InvalidOperationException>(() => admission.FinishArea(3, 100), "마지막 영역도 한 번이에요");
        }

        [Test]
        public void UnknownTrackChangesNothing()
        {
            AdmissionSession admission = Admission(FinishedSchool());
            Assert.Throws<ArgumentException>(() => admission.StartExam("none"));
            Assert.That(admission.Phase, Is.EqualTo(AdmissionPhase.PickTrack));
            Assert.That(admission.Track, Is.Null);
        }

        // 도중에 꺼도 끝낸 영역은 남고, 하던 영역(점수 없음)부터 다시 봐요.
        [TestCase(0)]
        [TestCase(1)]
        [TestCase(3)]
        public void QuitKeepsFinishedAreas(int finished)
        {
            SchoolLifeSession school = FinishedSchool();
            AdmissionSession admission = Admission(school);
            admission.StartExam(SuneungRules.Arts);
            for (int area = 0; area < finished; area++)
            {
                admission.FinishArea(area, 60);
            }

            AdmissionSession revived = Revive(school, admission.ToSave());
            LifeSaveAssert.AreSame(admission.ToSave(), revived.ToSave());
            Assert.That(revived.Phase, Is.EqualTo(AdmissionPhase.Exam));
            Assert.That(revived.Track, Is.EqualTo(SuneungRules.Arts));
            Assert.That(revived.ExamScores.Count, Is.EqualTo(finished));
            for (int area = finished; area < SuneungRules.Areas; area++)
            {
                revived.FinishArea(area, 60);
            }

            Assert.That(revived.Phase, Is.EqualTo(AdmissionPhase.ExamResult));
        }

        [Test]
        public void BrokenExamSavesAreRejected()
        {
            SchoolLifeSession school = FinishedSchool();
            AdmissionSession admission = Admission(school);
            admission.StartExam(SuneungRules.Science);
            admission.FinishArea(0, 60);
            var breaks = new Action<AdmissionSaveData>[]
            {
                d => d.exam_scores = null, d => d.exam_scores.AddRange(new[] { 1, 2, 3 }), d => d.exam_scores[0] = 101,
                d => d.exam_scores[0] = -1, d => d.track = string.Empty, d => d.has_exam = true,
                d => d.phase = (int)AdmissionPhase.PickTrack, d => d.area_starts = -1,
            };
            foreach (Action<AdmissionSaveData> change in breaks)
            {
                AdmissionSaveData data = admission.ToSave();
                change(data);
                Assert.Throws<ArgumentException>(() => Revive(school, data));
            }
        }

        // 새 칸(exam_scores, new_cuts)이 없는 옛 세이브는 옛 단계와 옛 등급 그대로 이어져요.
        [TestCase(AdmissionPhase.ExamResult)]
        [TestCase(AdmissionPhase.PickPath)]
        [TestCase(AdmissionPhase.Retake)]
        public void OldSaveKeepsItsGrades(AdmissionPhase phase)
        {
            SchoolLifeSession school = FinishedSchool();
            SetAbilities(school, 30);
            string json = "{\"life\":{\"education\":{\"admission\":{\"phase\":" + (int)phase
                + ",\"track\":\"arts\",\"has_exam\":true,\"exam\":{\"track\":\"arts\",\"korean\":30,\"math\":30,"
                + "\"english\":30,\"inquiry\":30,\"score\":30.0,\"grade\":\"B\"}}}}}";
            AdmissionSaveData old = new TestSaveSerializer().FromJson(json).life.education.admission;
            AdmissionSession revived = Revive(school, old);
            Assert.That(revived.Phase, Is.EqualTo(phase));
            Assert.That(revived.Exam.Grade, Is.EqualTo("B"));
            Assert.That(revived.Exam.CutVersion, Is.EqualTo(SuneungRules.OldScaleCuts));
            Assert.That(Revive(school, revived.ToSave()).Exam.CutVersion, Is.EqualTo(SuneungRules.OldScaleCuts),
                "다시 저장해도 옛 수능이에요");
            if (phase == AdmissionPhase.PickPath)
            {
                MajorOption arts = revived.MajorOptions().Single(o => o.Major.id == "major_arts");
                Assert.That(arts.Grade, Is.EqualTo("A"), "예체능도 옛 컷이에요 (30점, A 29.0)");
            }
        }

        [Test]
        public void AreaStartsSurviveSaveAndResetPerArea()
        {
            SchoolLifeSession school = FinishedSchool();
            AdmissionSession admission = Admission(school);
            admission.StartExam(SuneungRules.Science);
            admission.StartArea();
            Assert.That(Revive(school, admission.ToSave()).AreaStarts, Is.EqualTo(1));
            admission.FinishArea(0, 60);
            Assert.That(admission.AreaStarts, Is.Zero);
        }

        // 시험 중에 저장한 옛 세이브에는 area_starts 칸이 없어요.
        [Test]
        public void OldExamSaveStartsAreaFresh()
        {
            SchoolLifeSession school = FinishedSchool();
            string json = "{\"life\":{\"education\":{\"admission\":{\"phase\":" + (int)AdmissionPhase.Exam
                + ",\"track\":\"science\",\"exam_scores\":[60]}}}}";
            AdmissionSession revived = Revive(school, new TestSaveSerializer().FromJson(json).life.education.admission);
            Assert.That(revived.AreaStarts, Is.Zero);
            Assert.That(revived.ExamScores, Is.EqualTo(new[] { 60 }));
        }

        [Test]
        public void NewExamKeepsTheNewestCutsAfterRestore()
        {
            SchoolLifeSession school = FinishedSchool();
            AdmissionSession admission = Admission(school);
            admission.ChooseTrack(SuneungRules.Science);
            Assert.That(Revive(school, admission.ToSave()).Exam.CutVersion, Is.EqualTo(SuneungRules.NewestCuts));
        }

        [Test]
        public void RetakeYearPlaysAgain()
        {
            SchoolLifeSession school = FinishedSchool();
            AdmissionSession admission = Admission(school);
            admission.ChooseTrack(SuneungRules.Science);
            admission.ContinueToPath();
            admission.StartRetake();
            Finish(school);
            admission.FinishRetake();
            admission.StartExam(SuneungRules.Science);
            Assert.That(admission.ExamScores, Is.Empty);
            admission.FinishArea(0, 90);
            Assert.That(admission.ExamScores.Count, Is.EqualTo(1));
        }

        [Test]
        public void StartAbilityCountsTalentsAndSurvivesSave()
        {
            SchoolLifeSession school = FinishedSchool(new[] { GaugeType.Art });
            int start = TestData.Rules().start_ability;
            Assert.That(school.StartAbility(GaugeType.Art), Is.EqualTo(start + LegacyRules.TalentBonus));
            Assert.That(school.StartAbility(GaugeType.Language), Is.EqualTo(start));
            SchoolLifeSession revived = ReviveSchool(school.ToSave());
            Assert.That(revived.StartAbility(GaugeType.Art), Is.EqualTo(start + LegacyRules.TalentBonus));
            SchoolSaveData old = school.ToSave();
            old.talents = new SchoolSaveData().talents; // 새 칸이 없던 세이브
            Assert.That(ReviveSchool(old).StartAbility(GaugeType.Art), Is.EqualTo(start));
        }

        private static SchoolLifeSession ReviveSchool(SchoolSaveData data)
        {
            var revived = new SchoolLifeSession(
                TestTables.Uniform(0, new GaugeValues()), TestData.Schools(), TestData.Rules(), new FakeRandom());
            revived.Restore(data);
            return revived;
        }

        // 컷 올리기 전(놀이는 있던) 수능은 cut_version 칸이 없고 new_cuts만 참이에요 (91차 665).
        [Test]
        public void PlayCutsExamKeepsItsCuts()
        {
            SchoolLifeSession school = FinishedSchool();
            SetAbilities(school, 30);
            string json = "{\"life\":{\"education\":{\"admission\":{\"phase\":" + (int)AdmissionPhase.PickPath
                + ",\"track\":\"arts\",\"has_exam\":true,\"exam\":{\"track\":\"arts\",\"korean\":30,\"math\":30,"
                + "\"english\":30,\"inquiry\":30,\"score\":40.4,\"grade\":\"C\",\"new_cuts\":true}}}}}";
            AdmissionSaveData old = new TestSaveSerializer().FromJson(json).life.education.admission;
            AdmissionSession revived = Revive(school, old);
            Assert.That(revived.Exam.CutVersion, Is.EqualTo(SuneungRules.PlayCuts));
            MajorOption arts = revived.MajorOptions().Single(o => o.Major.id == "major_arts");
            Assert.That(arts.Grade, Is.EqualTo("C"), "실기와 섞은 35.2점은 그때 C, 새 컷(B 35.0)이면 B");
            AdmissionSaveData again = revived.ToSave();
            Assert.That((again.exam.new_cuts, again.exam.cut_version), Is.EqualTo((true, 0)));
        }

        // 맡긴 놀이 점수는 시험마다 한 번만 뽑고 저장해요 (91차 670).
        [Test]
        public void DelegatedPlayIsDrawnOncePerExam()
        {
            SchoolLifeSession school = FinishedSchool();
            SetAbilities(school, 30);
            var plays = new PlayRandom();
            var admission = new AdmissionSession(
                school, TestData.Schools(), TestData.Universities(), new FakeRandom(), plays);
            admission.StartExam(SuneungRules.Science);
            admission.FinishArea(0, null);
            AdmissionSaveData mid = admission.ToSave();
            Assert.That(mid.delegate_play, Is.EqualTo(65));
            var revived = new AdmissionSession(
                school, TestData.Schools(), TestData.Universities(), new FakeRandom(), plays);
            revived.Restore(mid);
            for (int area = 1; area < SuneungRules.Areas; area++)
            {
                revived.FinishArea(area, null);
            }

            Assert.That(plays.Calls, Is.EqualTo(1));
            Assert.That((revived.Exam.Korean, revived.Exam.Math), Is.EqualTo((48, 48)), "(65 + 30) ÷ 2");
        }

        [Test]
        public void RivalSharesTheExamScale()
        {
            Rival rival = Rival.From(new RivalSaveData { name = "바다", score = 40 });
            Assert.That(rival.ExamScore(SuneungRules.OldScaleCuts), Is.EqualTo(40), "옛 수능 옆에는 옛 점수예요");
            Assert.That(rival.ExamScore(SuneungRules.PlayCuts), Is.EqualTo(55), "그때 본 수능 옆에는 그때 식이에요");
            Assert.That(rival.ExamScore(SuneungRules.NewestCuts), Is.EqualTo(53));
            Assert.That(rival.MockScore, Is.EqualTo(SuneungSystem.Estimate(28)));
        }
    }
}
