using System;
using System.Linq;
using NUnit.Framework;
using NthLife.Core;
using NthLife.DataModels;
using NthLife.Gauges;
using NthLife.Life;

namespace NthLife.Tests
{
    /// <summary>
    /// 대학 학과 면접이에요 (SCR-31, 결정 730). 전공 문제만 나오고, 등급이 문항 수·보기 수·난이도를 정해요. 합격률은 기본 합격률과
    /// 대입 가산에 맞은 문제 +4, 틀린 문제 −3을 더해 1~95%로 잘라요 (면접 설계 2~4장, 결정 253).
    /// </summary>
    public sealed class MajorInterviewTests
    {
        private const string Engineering = "major_engineering";

        // 능력치 30의 일반고는 수능 B등급이에요 (AdmissionSessionTests와 같아요).
        private static AdmissionSession AtPath(string schoolId, double roll)
        {
            var effects = new GaugeValues { stamina = 5, mental = 5, health = 5 };
            var school = new SchoolLifeSession(
                TestTables.Uniform(0, effects), TestData.Schools(), TestData.Rules(), new FakeRandom());
            school.Start(2, "male", schoolId);
            while (!school.IsSchoolLifeComplete)
            {
                school.Choose(school.BeginSlot().Affordable[0]);
            }

            foreach (GaugeType type in GaugeTypes.Abilities)
            {
                school.Gauges.Set(type, 30);
            }

            var admission = NewSession(school, roll);
            admission.ChooseTrack("science");
            admission.ContinueToPath();
            Assert.That(admission.Exam.Grade, Is.EqualTo("B"));
            return admission;
        }

        private static AdmissionSession NewSession(SchoolLifeSession school, double roll) => new AdmissionSession(
            school, TestData.Schools(), TestData.Universities(), new ConstantRandom(roll), new PlayRandom());

        private static void Begin(AdmissionSession admission, string universityId, string majorId = Engineering) =>
            admission.BeginInterview(universityId, majorId, TestData.Bank(), new SystemRandom(1));

        // 앞에서부터 right개는 맞고 나머지는 틀려요.
        private static void AnswerAll(InterviewSession run, int right)
        {
            while (!run.Done)
            {
                QuizItem item = run.Current;
                run.Answer(run.Index < right ? item.AnswerIndex : (item.AnswerIndex + 1) % item.Options.Count);
                run.Next();
            }
        }

        [TestCase("S", 5, 5, "hard,hard,hard,hard,hard")]
        [TestCase("A", 5, 4, "hard,hard,normal,normal,normal")]
        [TestCase("B", 4, 4, "normal,normal,normal,normal")]
        [TestCase("C", 4, 3, "normal,normal,easy,easy")]
        [TestCase("D", 3, 3, "easy,easy,easy")]
        [TestCase("E", 3, 2, "easy,easy,easy")]
        public void GradeDecidesQuestions(string grade, int questions, int options, string difficulties)
        {
            QuizBank bank = TestData.Bank();
            Assert.That(HiringRules.MajorDifficulties(grade), Is.EqualTo(difficulties.Split(',')));
            InterviewSession run = InterviewSession.MajorInterview(bank, Engineering, grade, new SystemRandom(7));
            Assert.That(run.Items.Count, Is.EqualTo(questions));
            Assert.That(run.Items.All(i => i.Options.Count == options && !i.IsStyle), Is.True, "성향 문항이 없어요");
            Assert.That(run.Items.All(i => i.QuestionId.StartsWith("IU-ENG-")), Is.True, "그 전공 문제만이에요");
            Assert.That(run.Items.Select(i => i.QuestionId).Distinct().Count(), Is.EqualTo(questions));
            Assert.That(run.CanRemove, Is.False, "보기 지우기는 없어요");
        }

        [Test]
        public void JuniorMixesEveryField()
        {
            var fields = Enumerable.Range(0, 40).SelectMany(seed =>
                InterviewSession.MajorInterview(TestData.Bank(), null, "E", new SystemRandom(seed)).Items);
            Assert.That(fields.Select(i => i.QuestionId.Substring(0, 6)).Distinct().Count(), Is.EqualTo(4));
        }

        // 같은 등급 60% + 4문항 (+4 / −3). 합격은 굴림이 합격률보다 작을 때예요.
        [TestCase(4, 76)]
        [TestCase(2, 62)]
        [TestCase(0, 48)]
        public void AnswersChangeTheOdds(int right, int odds)
        {
            AdmissionSession admission = AtPath(TestData.GeneralHigh, (odds - 1) / 100.0);
            Begin(admission, "univ_b");
            Assert.That(admission.Phase, Is.EqualTo(AdmissionPhase.Interview));
            AnswerAll(admission.Interview, right);
            ApplyResult result = admission.FinishInterview();
            Assert.That((result.BaseOdds, result.Bonus, result.AnswerAdjust, result.Odds),
                Is.EqualTo((60, 0, odds - 60, odds)));
            Assert.That((result.Admitted, admission.Phase), Is.EqualTo((true, AdmissionPhase.Result)));
            Assert.That(admission.EnrolledUniversityId, Is.EqualTo("univ_b"));
            Assert.That(admission.EnrolledMajorId, Is.EqualTo(Engineering));
            Assert.That(admission.Interview, Is.Null);
        }

        // 한 등급 위 A대학은 5문항을 모두 맞혀도 45%예요 (면접 설계 11장).
        [Test]
        public void UpperGradeWithAllRightIs45()
        {
            AdmissionSession admission = AtPath(TestData.GeneralHigh, 0.45);
            Begin(admission, "univ_a");
            AnswerAll(admission.Interview, 5);
            ApplyResult result = admission.FinishInterview();
            Assert.That((result.BaseOdds, result.Odds, result.Admitted), Is.EqualTo((25, 45, false)),
                "45%에 45가 나오면 불합격이에요");
        }

        [Test]
        public void SchoolBonusCounts()
        {
            AdmissionSession admission = AtPath("school_science_high", 0.0);
            Begin(admission, "univ_b");
            Assert.That(admission.InterviewOdds, Is.EqualTo(63), "아직 답하지 않았어요");
            InterviewSession run = admission.Interview;
            run.Answer(run.Current.AnswerIndex);
            run.Next();
            Assert.That(admission.InterviewOdds, Is.EqualTo(67), "답할 때마다 바뀌어요");
            AnswerAll(run, 4);
            ApplyResult result = admission.FinishInterview();
            Assert.That((result.BaseOdds, result.Bonus, result.Odds), Is.EqualTo((60, 3, 79)));
        }

        // 떨어지면 그 학과는 재수 전까지 닫히고 다른 곳은 바로 지원해요 (결정 254).
        [Test]
        public void RejectedGoesBackToPath()
        {
            AdmissionSession admission = AtPath(TestData.GeneralHigh, 0.99);
            Begin(admission, "univ_b");
            AnswerAll(admission.Interview, 4);
            Assert.That(admission.FinishInterview().Admitted, Is.False);
            Assert.That(admission.Phase, Is.EqualTo(AdmissionPhase.PickPath));
            Assert.That(admission.Interview, Is.Null);
            Assert.Throws<ArgumentException>(() => Begin(admission, "univ_b"));
            Begin(admission, "univ_b", "major_humanities");
            Assert.That(admission.Interview.Items.All(i => i.QuestionId.StartsWith("IU-HUM-")), Is.True);
        }

        // 전문대는 E 규칙(3문항, 보기 2개)에 기본 85%예요 (결정 268).
        [Test]
        public void JuniorCollegeInterview()
        {
            AdmissionSession admission = AtPath(TestData.GeneralHigh, 0.99);
            admission.BeginJuniorInterview(TestData.Bank(), new SystemRandom(1));
            Assert.That((admission.InterviewOdds, admission.Interview.Items.Count), Is.EqualTo((85, 3)));
            Assert.That(admission.AppliedMajorId, Is.Null);
            AnswerAll(admission.Interview, 3);
            ApplyResult result = admission.FinishInterview();
            Assert.That((result.Odds, result.Admitted, admission.JuniorCollegeRejected), Is.EqualTo((95, false, true)));
            Assert.Throws<InvalidOperationException>(
                () => admission.BeginJuniorInterview(TestData.Bank(), new SystemRandom(1)));
        }

        [Test]
        public void CannotFinishOrLeaveInTheMiddle()
        {
            AdmissionSession admission = AtPath(TestData.GeneralHigh, 0.0);
            Assert.Throws<InvalidOperationException>(() => admission.FinishInterview());
            Begin(admission, "univ_b");
            Assert.Throws<InvalidOperationException>(() => admission.FinishInterview(), "아직 다 답하지 않았어요");
            Assert.Throws<InvalidOperationException>(() => Begin(admission, "univ_c"));
            Assert.Throws<InvalidOperationException>(() => admission.SkipCollege());
            Assert.That(admission.CanRetake, Is.False);
        }

        // ---- 저장 ----

        private static AdmissionSession Revive(
            AdmissionSession source, double roll, Action<AdmissionSaveData> edit = null)
        {
            var school = new SchoolLifeSession(
                TestTables.Uniform(0, new GaugeValues()), TestData.Schools(), TestData.Rules(), new FakeRandom());
            school.Start(2, "male", TestData.GeneralHigh);
            AdmissionSession revived = NewSession(school, roll);
            AdmissionSaveData data = source.ToSave();
            edit?.Invoke(data);
            revived.Restore(data);
            return revived;
        }

        // 껐다 켜도 문항·보기 차례·답한 수가 같고, 남은 문항부터 이어 풀어요 (결정 386과 같은 방식).
        [Test]
        public void SaveKeepsTheSameQuestions()
        {
            AdmissionSession admission = AtPath(TestData.GeneralHigh, 0.0);
            Begin(admission, "univ_b");
            admission.Interview.TryAnswer(admission.Interview.Current.AnswerIndex);
            AdmissionSession revived = Revive(admission, 0.0);
            LifeSaveAssert.AreSame(admission.ToSave(), revived.ToSave());
            Assert.That((revived.AppliedUniversityId, revived.AppliedMajorId), Is.EqualTo(("univ_b", Engineering)));
            Assert.That((revived.Interview.Index, revived.Interview.Revealed), Is.EqualTo((1, true)));
            revived.Interview.Next();
            AnswerAll(revived.Interview, 4);
            Assert.That(revived.FinishInterview().Admitted, Is.True);
        }

        [Test]
        public void JuniorInterviewSurvivesSaving()
        {
            AdmissionSession admission = AtPath(TestData.GeneralHigh, 0.0);
            admission.BeginJuniorInterview(TestData.Bank(), new SystemRandom(1));
            AdmissionSession revived = Revive(admission, 0.0);
            Assert.That((revived.InterviewOdds, revived.AppliedMajorId), Is.EqualTo((85, (string)null)));
        }

        [Test]
        public void BadInterviewSaveIsReported()
        {
            AdmissionSession admission = AtPath(TestData.GeneralHigh, 0.0);
            Begin(admission, "univ_b");
            foreach (Action<AdmissionSaveData> edit in new Action<AdmissionSaveData>[]
            {
                d => d.applied_university_id = "없는 대학", d => d.applied_university_id = string.Empty,
                d => d.applied_major_id = "없는 전공", d => d.applied_major_id = string.Empty,
                d => d.applied_university_id = "univ_s", // 두 등급 위라 지원할 수 없어요
                d => d.rejected.Add("univ_b|" + Engineering), d => d.interview = null,
                d => d.interview.items.Clear(),
            })
            {
                Assert.Throws<ArgumentException>(() => Revive(admission, 0.0, edit));
            }
        }

        // 면접이 없던 때의 세이브에는 새 칸이 없어서 빈 값이에요.
        [Test]
        public void OldSaveWithoutInterviewLoads()
        {
            AdmissionSession admission = AtPath(TestData.GeneralHigh, 0.0);
            AdmissionSaveData data = admission.ToSave();
            Assert.That((data.applied_university_id, data.applied_major_id, data.interview.items.Count),
                Is.EqualTo((string.Empty, string.Empty, 0)));
            Assert.That(Revive(admission, 0.0).Phase, Is.EqualTo(AdmissionPhase.PickPath));
        }

        // 입시 단계는 정수로 저장해서 앞 단계의 번호가 바뀌면 안 돼요.
        [Test]
        public void PhaseNumbersStay()
        {
            Assert.That(new[]
            {
                (int)AdmissionPhase.PickTrack, (int)AdmissionPhase.ExamResult, (int)AdmissionPhase.PickPath,
                (int)AdmissionPhase.Retake, (int)AdmissionPhase.Result, (int)AdmissionPhase.Exam,
                (int)AdmissionPhase.Interview,
            }, Is.EqualTo(Enumerable.Range(0, 7)));
        }
    }
}
