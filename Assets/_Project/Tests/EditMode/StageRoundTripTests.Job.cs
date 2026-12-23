using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using NthLife.Core;
using NthLife.DataModels;
using NthLife.Gauges;
using NthLife.Life;
using NthLife.Save;

namespace NthLife.Tests
{
    /// <summary>
    /// 취업 준비·지원 시즌·시험 문항·취준 병역의 저장·되살리기 왕복이에요 (구현계획_저장 Task 3b, S12·S14·S16, 결정 382·386).
    /// 값을 바꾼 세션을 저장해 새 세션에 되살리면 끊지 않은 세션과 같아야 해요.
    /// </summary>
    public sealed partial class StageRoundTripTests
    {
        private const long Rich = 100000000L;

        // 고교·대학 보기(모두 같은 효과)에 실제 취준 보기를 더한 표예요.
        private static ChoiceTable JobTable()
        {
            ChoiceTable table = TestTables.Uniform(0, Effects());
            var all = new List<ChoiceData>(table.choices);
            all.AddRange(Array.FindAll(TestData.Choices().choices, choice => choice.stage == "jobprep"));
            table.choices = all.ToArray();
            return table;
        }

        // 취업을 시작한 판이에요. 대졸이면 대학 4년(등록금은 대출)을 마치고, 아니면 고교 뒤 진학 안 함이에요.
        private static Stage JobStage(string gender = "female", bool graduate = false, IRandom random = null)
        {
            Stage stage = graduate ? Graduated(gender) : HighSchoolOnly(gender);
            stage.Job = NewJobSession(stage, random);
            stage.Job.Begin();
            return stage;
        }

        private static Stage Graduated(string gender)
        {
            Stage stage = Enrolled(gender: gender, table: JobTable());
            PlayCampusSlots(stage, 4 * GameCalendar.SlotsPerYear);
            Assert.That(stage.University.IsGraduated, Is.True);
            return stage;
        }

        private static Stage HighSchoolOnly(string gender)
        {
            ChoiceTable table = JobTable();
            var stage = new Stage { School = FinishedSchool(gender, table), Table = table };
            stage.Admission = AtPhase(stage.School, AdmissionPhase.Result);
            stage.University = NewUniversity(stage);
            return stage;
        }

        private static ChoiceData ChoiceOf(Stage stage, string id)
        {
            int practice = JobPrepRules.PracticeIds.ToList().IndexOf(id);
            if (id == JobPrepRules.AbilityStudyId)
            {
                return JobPrepRules.AbilityStudy(stage.Job.Career, stage.Job.Education);
            }

            return practice >= 0
                ? JobPrepRules.Practice(practice, stage.Job.Career, stage.Job.Education)
                : Array.Find(TestData.Choices().choices, choice => choice.id == id);
        }

        // 칸을 시작하고(입원이면 입원으로 마쳐요) 끝내는 보기를 돈 걱정 없이 골라요.
        private static void DoSlot(Stage stage, string id)
        {
            if (StartSlot(stage))
            {
                FinishSlot(stage, id);
            }
        }

        private static bool StartSlot(Stage stage)
        {
            if (stage.School.BeginSlot().IsHospital)
            {
                stage.School.ConfirmHospital();
                return false;
            }

            stage.School.AddMoney(Math.Max(0L, Rich - stage.School.Money));
            return true;
        }

        private static void FinishSlot(Stage stage, string id)
        {
            ChoiceData choice = ChoiceOf(stage, id);
            stage.School.ChooseAtPlace(Places.Of(choice), choice);
        }

        private static void ReachSeason(Stage stage, Career career)
        {
            stage.Job.ChooseCareer(career);
            for (int i = 0; i < GameCalendar.SlotsPerYear; i++)
            {
                DoSlot(stage, JobPrepRules.RestId);
            }

            stage.Job.OpenSeason();
        }

        // 시작한 칸에서 그 보기들이 나오는 장소를 여러 번 뽑아, 그 보기들 가운데 나온 id를 모아요 (칸 값은 안 바뀌어요).
        private static HashSet<string> IdsAt(Stage stage, params string[] ids)
        {
            var found = new HashSet<string>();
            foreach (Place place in ids.Select(id => Places.Of(ChoiceOf(stage, id))).Distinct())
            {
                for (int i = 0; i < 80; i++)
                {
                    found.Add(stage.School.PickForPlace(place).id);
                }
            }

            found.IntersectWith(ids);
            return found;
        }

        // 앞에서부터 count개(음수면 끝까지) 문항에 정답(성향 문항은 회사 성향 보기)이나 오답을 골라요.
        private static void AnswerQuiz(InterviewSession run, string style, int count, bool right)
        {
            for (int i = 0; i != count && !run.Done; i++)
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

        private static void AssertSamePrep(JobSearchSession expected, JobSearchSession actual)
        {
            Assert.That(actual.Phase, Is.EqualTo(expected.Phase));
            Assert.That(actual.Career, Is.EqualTo(expected.Career));
            Assert.That(actual.Education, Is.EqualTo(expected.Education));
            Assert.That(actual.UniversityGrade, Is.EqualTo(expected.UniversityGrade));
            Assert.That(actual.PrepYears, Is.EqualTo(expected.PrepYears));
            Assert.That(actual.Certificates, Is.EqualTo(expected.Certificates));
            Assert.That(actual.CertificateProgress, Is.EqualTo(expected.CertificateProgress));
            Assert.That(actual.PracticeLevel, Is.EqualTo(expected.PracticeLevel));
            Assert.That(actual.InterviewStudyPending, Is.EqualTo(expected.InterviewStudyPending));
            Assert.That(actual.HasSuit, Is.EqualTo(expected.HasSuit));
            Assert.That(actual.InternDone, Is.EqualTo(expected.InternDone));
        }

        // ---- 취업 준비 ----

        // 진로를 고르고 칸 2개: 연습(1학기: 레벨 +1, 나머지 1)과 자격증 공부(여름: 단계 +0, 나머지 186).
        private static Stage TwoPrepSlots()
        {
            Stage stage = JobStage(graduate: true);
            stage.Job.ChooseCareer(Career.Developer);
            DoSlot(stage, JobPrepRules.PracticeIds[0]);
            DoSlot(stage, JobPrepRules.CertificateId);
            return stage;
        }

        [Test]
        public void JobPrepRoundTrip()
        {
            Stage cut = TwoPrepSlots();
            JobSaveData saved = cut.Job.ToSave();
            Assert.That(saved.practice_level, Is.EqualTo(1));
            Assert.That(saved.practice_carry, Is.Not.EqualTo(0), "연습 나머지");
            Assert.That(saved.certificate_carry, Is.Not.EqualTo(0), "자격증 나머지");
            Assert.That(saved.attached && saved.has_career && saved.education == (int)Education.University, Is.True);
            Stage revived = Revive(cut);
            AssertSameStage(cut, revived);
            AssertSamePrep(cut.Job, revived.Job);
            Assert.That(revived.Job.UniversityGrade, Is.Not.Null.And.EqualTo(cut.University.University.grade));
        }

        [Test]
        public void JobPrepContinuesLikeTheOriginal()
        {
            Stage control = TwoPrepSlots();
            Stage revived = Revive(TwoPrepSlots());
            for (int i = 0; i < 2; i++)
            {
                DoSlot(control, i == 0 ? JobPrepRules.PracticeIds[0] : JobPrepRules.CertificateId);
                DoSlot(revived, i == 0 ? JobPrepRules.PracticeIds[0] : JobPrepRules.CertificateId);
            }

            Assert.That(control.Job.PracticeLevel, Is.EqualTo(2), "다음 연습이 레벨을 올려요");
            AssertSameSave(control.Job.ToSave(), revived.Job.ToSave());
            AssertSamePrep(control.Job, revived.Job);
        }

        // 정장·면접 공부·인턴을 한 판 (한 번만 하는 표시).
        private static Stage OneTimePrep()
        {
            Stage stage = JobStage(graduate: true);
            stage.Job.ChooseCareer(Career.Office);
            DoSlot(stage, JobPrepRules.SuitId);
            DoSlot(stage, JobPrepRules.InterviewStudyId);
            DoSlot(stage, JobPrepRules.InternId);
            return stage;
        }

        [Test]
        public void OneTimePrepIsKeptAndStaysHidden()
        {
            Stage cut = OneTimePrep();
            Assert.That(cut.Job.HasSuit && cut.Job.InterviewStudyPending && cut.Job.InternDone, Is.True);
            Stage revived = Revive(cut);
            AssertSameStage(cut, revived);
            AssertSamePrep(cut.Job, revived.Job);
            string[] once = { JobPrepRules.SuitId, JobPrepRules.InterviewStudyId, JobPrepRules.InternId };
            cut.School.BeginSlot();
            revived.School.BeginSlot();
            Assert.That(IdsAt(cut, once), Is.Empty, "한 번 한 보기는 거르기가 숨겨요");
            Assert.That(IdsAt(revived, once), Is.Empty, "되살려도 거르기를 다시 붙여요");
        }

        [Test]
        public void FilterIsReattachedForTheNextSlot()
        {
            Stage cut = TwoPrepSlots();
            Stage revived = Revive(cut);
            cut.School.BeginSlot();
            revived.School.BeginSlot();
            string[] watched = { JobPrepRules.CertificateId, JobPrepRules.SuitId, JobPrepRules.AbilityStudyId };
            Assert.That(IdsAt(revived, watched), Is.EquivalentTo(IdsAt(cut, watched)));
            Assert.That(IdsAt(revived, watched), Does.Contain(JobPrepRules.AbilityStudyId), "진로 보기가 다시 붙어요");
        }

        // ---- 지원 시즌 ----

        // 개발자: E에 지원해 코딩 테스트를 마치고 물렸고(점수 있음), D의 코딩 테스트를 마쳐 면접 2문항을 푼 판이에요.
        private static Stage SeasonStage()
        {
            Stage stage = JobStage(graduate: true);
            ReachSeason(stage, Career.Developer);
            JobApplication first = stage.Job.Apply("E");
            AnswerQuiz(first.CodingTest, first.Company.Style, -1, true);
            stage.Job.FinishCodingTest();
            stage.Job.Withdraw();
            JobApplication second = stage.Job.Apply("D");
            AnswerQuiz(second.CodingTest, second.Company.Style, -1, true);
            stage.Job.FinishCodingTest();
            stage.Job.StartInterview();
            AnswerQuiz(second.Interview, second.Company.Style, 2, true);
            return stage;
        }

        private static string Describe(CompanyOffer offer) => $"{offer.Company.Grade}|{offer.ShownRate}|{offer.State}";

        [Test]
        public void JobSeasonRoundTrip()
        {
            Stage cut = SeasonStage();
            Stage revived = Revive(cut);
            JobSearchSession source = cut.Job;
            JobSearchSession job = revived.Job;
            AssertSameStage(cut, revived);
            Assert.That(job.Phase, Is.EqualTo(JobPhase.Season));
            Assert.That(job.Current.Company.Grade, Is.EqualTo(source.Current.Company.Grade));
            Assert.That(job.Current.ShownRate, Is.EqualTo(source.Current.ShownRate));
            Assert.That(job.Current.CodingScore, Is.EqualTo(source.Current.CodingScore).And.Not.Null);
            Assert.That(job.Current.Interview.Index, Is.EqualTo(2));
            Assert.That(job.Offers().Select(Describe), Is.EqualTo(source.Offers().Select(Describe)));
            OfferState applied = job.Offers().Single(o => o.Company.Grade == "E").State;
            Assert.That(applied, Is.EqualTo(OfferState.AppliedThisSeason));
        }

        [Test]
        public void SeasonContinuesLikeTheOriginal()
        {
            Stage control = SeasonStage();
            Stage revived = Revive(SeasonStage(), new FakeRandom(0.0));
            JobSearchSession[] jobs = { control.Job, revived.Job };
            foreach (JobSearchSession job in jobs)
            {
                AnswerQuiz(job.Current.Interview, job.Current.Company.Style, -1, true);
            }

            Assert.That(revived.Job.Current.Interview.Score, Is.EqualTo(control.Job.Current.Interview.Score));
            AssertSameSave(control.Job.ToSave(), revived.Job.ToSave());
            Assert.That(revived.Job.Decide().FinalRate, Is.EqualTo(control.Job.Decide().FinalRate));
        }

        // 사무직으로 E에 합격해 입사한 판이에요 (합격 굴림은 0.0).
        internal static Stage JoinedStage(string gender = "female")
        {
            Stage stage = JobStage(gender, true, new FakeRandom(0.0));
            ReachSeason(stage, Career.Office);
            JobApplication app = stage.Job.Apply("E");
            AnswerQuiz(app.Interview, app.Company.Style, -1, true);
            Assert.That(stage.Job.Decide().Hired, Is.True);
            stage.Job.ConfirmHire();
            return stage;
        }

        [Test]
        public void HireRecordsKept()
        {
            Stage joined = JoinedStage();
            Assert.That(joined.Job.Hire.LoanBalance, Is.GreaterThan(0));
            JobSaveData saved = joined.Job.ToSave();
            JobSeasonSaveData season = saved.season;
            Assert.That(season.has_hire && season.has_first_hire && season.has_hired_company, Is.True);
            JobSearchSession job = Revive(joined).Job;
            Assert.That(job.Phase, Is.EqualTo(JobPhase.Joined));
            Assert.That(job.HiredCompany.Grade, Is.EqualTo(joined.Job.HiredCompany.Grade));
            AssertSameSave(saved.season.hire, job.ToSave().season.hire);
            AssertSameSave(saved.season.first_hire, job.ToSave().season.first_hire);
            Assert.That(job.Hire.MonthlyPay, Is.EqualTo(joined.Job.Hire.MonthlyPay));
            Assert.That(job.FirstHire.CompanyName, Is.EqualTo(joined.Job.FirstHire.CompanyName));
            Assert.That(job.Hire.LoanBalance, Is.EqualTo(joined.Job.Hire.LoanBalance));
        }

        [Test]
        public void NoHireStaysNull()
        {
            Stage season = JobStage(graduate: true);
            ReachSeason(season, Career.Office);
            JobSaveData saved = season.Job.ToSave();
            JobSeasonSaveData flags = saved.season;
            Assert.That(flags.has_hire || flags.has_first_hire || flags.has_hired_company, Is.False);
            JobSearchSession job = Revive(season).Job;
            Assert.That(job.Hire, Is.Null);
            Assert.That(job.FirstHire, Is.Null);
            Assert.That(job.HiredCompany, Is.Null);
            AssertSameSave(saved, job.ToSave());
        }

        [Test]
        public void TransferSeasonNotSaved()
        {
            Stage joined = JoinedStage();
            joined.Job.OpenTransfer(5, "E");
            JobApplication app = joined.Job.Apply("D");
            AnswerQuiz(app.Interview, app.Company.Style, 1, true);
            JobSaveData saved = joined.Job.ToSave();
            Assert.That(saved.season.has_current, Is.False, "고르던 회사·면접은 안 담아요 (S12)");
            JobSeasonSaveData season = saved.season;
            Assert.That(season.is_transfer && season.has_hire && season.current_grade == "E", Is.True);
            JobSearchSession job = Revive(joined).Job;
            Assert.That(job.IsTransfer && job.Current == null && job.Phase == JobPhase.Season, Is.True);
            Assert.That(job.Offers().Single(o => o.Company.Grade == "E").State, Is.EqualTo(OfferState.CurrentCompany));
            job.EndSeason();
            Assert.That(job.Phase, Is.EqualTo(JobPhase.Joined), "컨트롤러가 닫으면 그대로 다녀요");
        }

        // ---- 시험 문항 ----

        private static void AssertSameQuiz(InterviewSession expected, InterviewSession actual)
        {
            Assert.That(actual.Index, Is.EqualTo(expected.Index));
            Assert.That(actual.CorrectCount, Is.EqualTo(expected.CorrectCount));
            Assert.That(actual.Tally.KnownRight, Is.EqualTo(expected.Tally.KnownRight));
            Assert.That(actual.Tally.KnownWrong, Is.EqualTo(expected.Tally.KnownWrong));
            Assert.That(actual.Tally.StyleMatch, Is.EqualTo(expected.Tally.StyleMatch));
            Assert.That(actual.Tally.StyleMiss, Is.EqualTo(expected.Tally.StyleMiss));
            Assert.That(actual.HelpsLeft, Is.EqualTo(expected.HelpsLeft));
            Assert.That(actual.Picked, Is.EqualTo(expected.Picked));
            Assert.That(actual.Items.Count, Is.EqualTo(expected.Items.Count));
            for (int i = 0; i < expected.Items.Count; i++)
            {
                Assert.That(actual.Items[i].QuestionId, Is.EqualTo(expected.Items[i].QuestionId));
                Assert.That(actual.Items[i].Text, Is.EqualTo(expected.Items[i].Text));
                Assert.That(actual.Items[i].Options, Is.EqualTo(expected.Items[i].Options), "보기 차례 " + i);
                Assert.That(actual.Items[i].AnswerIndex, Is.EqualTo(expected.Items[i].AnswerIndex));
                Assert.That(actual.Items[i].Styles, Is.EqualTo(expected.Items[i].Styles));
                Assert.That(actual.Items[i].Removed, Is.EqualTo(expected.Items[i].Removed), "지운 보기 " + i);
            }
        }

        [Test]
        public void QuizResumesAtNext()
        {
            Stage control = JobStage(graduate: true);
            ReachSeason(control, Career.Developer);
            InterviewSession test = control.Job.Apply("C").CodingTest;
            for (int i = 0; i < 4; i++)
            {
                test.Answer(i % 2);
            }

            InterviewSession revived = Revive(control).Job.Current.CodingTest;
            Assert.That(revived.Index, Is.EqualTo(4));
            AssertSameQuiz(test, revived);
            while (!test.Done)
            {
                Assert.That(revived.Answer(0), Is.EqualTo(test.Answer(0)));
            }

            Assert.That(revived.Done && revived.Score == test.Score, Is.True);
            AssertSameQuiz(test, revived);
        }

        // 진로 능력치로 받은 도움과 공개한 정답은 껐다 켜도 그대로예요. 다시 차거나 답을 바꿀 수 없어요 (게시판 9).
        [Test]
        public void QuizHelpAndRevealKept()
        {
            Stage control = JobStage(graduate: true);
            control.School.Gauges.Set(JobPrepRules.CareerAbility(Career.Developer, Education.University), 100);
            ReachSeason(control, Career.Developer);
            InterviewSession test = control.Job.Apply("B").CodingTest;
            Assert.That(test.HelpsLeft, Is.GreaterThan(0), "지원할 때 진로 능력치를 넘겨요");
            int helps = test.HelpsLeft;
            Assert.That(test.RemoveWrong(new SystemRandom(3)), Is.True);
            InterviewSession helped = Revive(control).Job.Current.CodingTest;
            Assert.That(helped.HelpsLeft, Is.EqualTo(helps - 1));
            AssertSameQuiz(test, helped);
            while (!test.Done)
            {
                int wrong = Enumerable.Range(0, test.Current.Options.Count)
                    .First(i => i != test.Current.AnswerIndex && !test.Current.Removed.Contains(i));
                Assert.That(test.TryAnswer(test.Index % 2 == 0 ? wrong : test.Current.AnswerIndex), Is.True);
                InterviewSession revived = Revive(control).Job.Current.CodingTest;
                AssertSameQuiz(test, revived);
                Assert.That(revived.Revealed && !revived.TryAnswer(0), Is.True, "켠 뒤에도 답을 못 바꿔요");
                test.Next();
            }

            AssertSameQuiz(test, Revive(control).Job.Current.CodingTest);
        }

        [Test]
        public void StyleQuizKept()
        {
            Stage control = JobStage(graduate: true);
            ReachSeason(control, Career.Office);
            JobApplication app = control.Job.Apply("B");
            AnswerQuiz(app.Interview, app.Company.Style, 2, true);
            InterviewSession revived = Revive(control).Job.Current.Interview;
            AssertSameQuiz(app.Interview, revived);
            QuizItem style = revived.Items[0]; // 기록 질문이 성향 문항이에요 (결정 652)
            Assert.That(style.IsStyle && style.AnswerIndex == -1 && style.Styles.Count == style.Options.Count, Is.True);
            AnswerQuiz(app.Interview, app.Company.Style, -1, true);
            AnswerQuiz(revived, app.Company.Style, -1, true);
            Assert.That(revived.Tally.StyleMatch, Is.EqualTo(1), "회사 성향을 그대로 기억해요");
            AssertSameQuiz(app.Interview, revived);
        }

        [Test]
        public void PromotionExamKept()
        {
            InterviewSession exam = InterviewSession.PromotionExam(
                TestData.Bank(), Career.Office, "C", 2, new SystemRandom(3));
            AnswerQuiz(exam, null, 3, true);
            InterviewSession revived = InterviewSession.Restore(exam.ToSave());
            AssertSameQuiz(exam, revived);
            AssertSameSave(exam.ToSave(), revived.ToSave());
            AnswerQuiz(exam, null, -1, false);
            AnswerQuiz(revived, null, -1, false);
            Assert.That(revived.Score, Is.EqualTo(exam.Score));
            Assert.That(revived.Tally.KnownWrong, Is.EqualTo(exam.Tally.KnownWrong));
        }

        // ---- 취준 병역 ----

        [Test]
        public void JobMilitaryResumes()
        {
            Stage control = JobStage("male");
            Stage cut = JobStage("male");
            SpanLoop whole = control.Job.StartMilitary();
            SpanLoop part = cut.Job.StartMilitary();
            Assert.That(part.Owner, Is.EqualTo(SpanOwner.JobMilitary));
            RunDays(part, 100);
            SpanSaveData saved = part.ToSave();
            Assert.That(new[] { saved.day_index, saved.owner }, Is.EqualTo(new[] { 100, (int)SpanOwner.JobMilitary }));
            Stage revived = Revive(cut);
            SpanLoop resumed = revived.Job.ResumeMilitary(saved);
            AssertSameSave(saved, resumed.ToSave());
            Assert.That(revived.Job.MilitaryServed, Is.False, "끝나기 전에는 마친 게 아니에요");
            FinishOnce(whole, control);
            FinishOnce(resumed, revived);
            AssertSameStage(control, revived);
        }

        // 기간을 끝까지 지나요. 끝 동작(체력 상한 +10, 병역을 마침)이 정확히 한 번만 일어나요.
        private static void FinishOnce(SpanLoop span, Stage stage)
        {
            int finishes = 0;
            for (int i = 0; i < SpanLoop.DaysInSpan + 5; i++)
            {
                finishes += span.TickDay() ? 1 : 0;
            }

            Assert.That(finishes, Is.EqualTo(1), "끝 동작은 한 번");
            int cap = TestData.Rules().gauge_max + UniversityRules.MilitaryStaminaMax;
            Assert.That(stage.School.Gauges.MaxOf(GaugeType.Stamina, TestData.Rules().gauge_max), Is.EqualTo(cap));
            Assert.That(stage.Job.MilitaryServed, Is.True);
            Assert.That(stage.Job.ToSave().served_here, Is.True);
        }

        [Test]
        public void ResumeMilitaryChecksOwnerPhaseAndUniversity()
        {
            Stage cut = JobStage("male");
            SpanSaveData saved = cut.Job.StartMilitary().ToSave();
            Stage revived = Revive(cut);
            JobSearchSession job = revived.Job;
            Assert.Throws<ArgumentException>(() => job.ResumeMilitary(null));
            Assert.Throws<ArgumentException>(() => job.ResumeMilitary(Respan(saved, d => d.owner = 2)));
            Assert.Throws<ArgumentException>(() => job.ResumeMilitary(Respan(saved, d => d.leave_kind = 1)));
            Stage fresh = ReviveBeforeJob(cut);
            Assert.Throws<InvalidOperationException>(() => fresh.Job.ResumeMilitary(saved), "취준이 시작 전이에요");
            Stage college = JobStage("male", true);
            Assert.Throws<InvalidOperationException>(() => college.Job.ResumeMilitary(saved), "대학 쪽 병역이에요");
            Assert.DoesNotThrow(() => job.ResumeMilitary(saved));
        }

        private static SpanSaveData Respan(SpanSaveData source, Action<SpanSaveData> change)
        {
            SpanSaveData copy = JsonCopy(source);
            change(copy);
            return copy;
        }

        private static SpanSaveData JsonCopy(SpanSaveData source) => new SpanSaveData
        {
            has_span = source.has_span, elapsed = source.elapsed, day_index = source.day_index, done = source.done,
            owner = source.owner, leave_kind = source.leave_kind,
        };

        // ---- 섹션 ----

        [Test]
        public void JobSectionRoundTripsThroughLifeData()
        {
            Stage source = SeasonStage();
            var life = new LifeData();
            SectionsFor(source).CaptureAll(life);
            Assert.That(life.job.season.has_current && life.job.season.current.has_interview, Is.True);
            Stage target = Blank(source.Table);
            Assert.That(SectionsFor(target).RestoreAll(life), Is.Null);
            var again = new LifeData();
            SectionsFor(target).CaptureAll(again);
            AssertSameSave(life.job, again.job);
            AssertSameSave(life.school, again.school);
        }

        [Test]
        public void BadJobSectionIsNamed()
        {
            Assert.That(RestoreSpoiled(life => life.job.phase = 99), Is.EqualTo("취준"));
            Assert.That(RestoreSpoiled(life => life.job.season.applied_this_season.Add("Z")), Is.EqualTo("취준"));
        }

        // ---- 나쁜 값 (S9) ----

        private static TestDelegate JobRestoreOf(Stage source, Action<JobSaveData> spoil)
        {
            return () =>
            {
                Stage target = ReviveBeforeJob(source);
                JobSaveData data = source.Job.ToSave();
                spoil(data);
                target.Job.Restore(data);
            };
        }

        [Test]
        public void BadJobDataIsReportedAsArgumentExceptions()
        {
            Stage source = SeasonStage();
            Assert.DoesNotThrow(JobRestoreOf(source, data => { }));
            Assert.Throws<ArgumentException>(JobRestoreOf(source, data => data.phase = 99));
            Assert.Throws<ArgumentException>(JobRestoreOf(source, data => data.career = 99));
            Assert.Throws<ArgumentException>(JobRestoreOf(source, data => data.education = 99));
            Assert.Throws<ArgumentException>(JobRestoreOf(source, data => data.has_career = false));
            Assert.Throws<ArgumentException>(JobRestoreOf(source, data => data.phase = 0));
            Assert.Throws<ArgumentException>(JobRestoreOf(source, data => data.prep_years = -1));
            Assert.Throws<ArgumentException>(JobRestoreOf(source, data => data.season = null));
            Assert.Throws<ArgumentException>(JobRestoreOf(source, data => data.university_grade = string.Empty));
            Assert.Throws<ArgumentException>(JobRestoreOf(source, data => data.university_grade = null));
        }

        [Test]
        public void BadPrepCountsAreReportedAsArgumentExceptions()
        {
            Stage source = SeasonStage();
            int limit = JobPrepRules.MaxCertificates + 1;
            Assert.Throws<ArgumentException>(JobRestoreOf(source, data => data.certificates = limit));
            Assert.Throws<ArgumentException>(JobRestoreOf(source, data => data.certificates = -1));
            int steps = JobPrepRules.CertificateStepsPerCert;
            Assert.Throws<ArgumentException>(JobRestoreOf(source, data => data.certificate_progress = steps));
            int level = JobPrepRules.MaxPracticeLevel + 1;
            Assert.Throws<ArgumentException>(JobRestoreOf(source, data => data.practice_level = level));
            int carry = SlotWeight.Denominator;
            Assert.Throws<ArgumentException>(JobRestoreOf(source, data => data.practice_carry = carry));
            Assert.Throws<ArgumentException>(JobRestoreOf(source, data => data.certificate_carry = -carry));
            Assert.DoesNotThrow(JobRestoreOf(source, data => data.practice_carry = carry - 1));
        }

        [Test]
        public void BadSeasonDataIsReportedAsArgumentExceptions()
        {
            Stage source = SeasonStage();
            Assert.Throws<ArgumentException>(JobRestoreOf(source, data => data.season.applied_this_season = null));
            Assert.Throws<ArgumentException>(JobRestoreOf(source, data => data.season.applied_this_season.Add("Z")));
            Assert.Throws<ArgumentException>(JobRestoreOf(source, data => data.season.applied_this_season.Add("E")));
            Assert.Throws<ArgumentException>(JobRestoreOf(source, data => data.season.applied_this_season.Add(null)));
            Assert.Throws<ArgumentException>(JobRestoreOf(source, data => data.season.career_years = -1));
            Assert.Throws<ArgumentException>(JobRestoreOf(source, data => data.season.current_grade = "Z"));
            Assert.Throws<ArgumentException>(JobRestoreOf(source, data => data.season.has_hired_company = true));
            Assert.Throws<ArgumentException>(JobRestoreOf(source, data => data.season.has_hire = true));
            Assert.Throws<ArgumentException>(JobRestoreOf(source, data => data.phase = (int)JobPhase.Joined));
            Assert.Throws<ArgumentException>(JobRestoreOf(source, data => data.phase = (int)JobPhase.Preparing));
        }

        [Test]
        public void BadApplicationDataIsReportedAsArgumentExceptions()
        {
            Stage source = SeasonStage();
            Assert.Throws<ArgumentException>(JobRestoreOf(source, data => data.season.current.company_grade = "Z"));
            Assert.Throws<ArgumentException>(JobRestoreOf(source, data => data.season.current.coding_score = -2));
            Assert.Throws<ArgumentException>(JobRestoreOf(source, data => data.season.current.coding_score = -1));
            Assert.Throws<ArgumentException>(JobRestoreOf(source, data => data.season.current.shown_rate = -1));
            Assert.Throws<ArgumentException>(JobRestoreOf(source, data => data.season.current.has_coding_test = false));
            Assert.Throws<ArgumentException>(JobRestoreOf(source, data => data.season.current.coding_test.index = 3));
            Assert.Throws<ArgumentException>(JobRestoreOf(source, data => data.season.current.interview.index = 99));
        }

        [Test]
        public void ApplicationOfTheOtherCareerIsRejected()
        {
            Stage office = JobStage(graduate: true);
            ReachSeason(office, Career.Office);
            office.Job.Apply("E");
            Assert.DoesNotThrow(JobRestoreOf(office, data => { }));
            Assert.Throws<ArgumentException>(JobRestoreOf(office, data => data.season.current.has_coding_test = true));
            Assert.Throws<ArgumentException>(JobRestoreOf(office, data => data.season.current.has_interview = false));
            Assert.Throws<ArgumentException>(JobRestoreOf(office, data => data.season.current.coding_score = 50));
        }

        private static TestDelegate QuizRestoreOf(Action<QuizSaveData> spoil)
        {
            return () =>
            {
                Company company = Companies.Of("B");
                InterviewSession run = InterviewSession.Interview(
                    TestData.Bank(), Career.Office, company, new SystemRandom(5));
                AnswerQuiz(run, company.Style, 2, true);
                QuizSaveData data = run.ToSave();
                spoil(data);
                InterviewSession.Restore(data);
            };
        }

        [Test]
        public void BadQuizDataIsReportedAsArgumentExceptions()
        {
            Assert.DoesNotThrow(QuizRestoreOf(data => { }));
            Assert.Throws<ArgumentException>(QuizRestoreOf(data => data.items.Clear()));
            Assert.Throws<ArgumentException>(QuizRestoreOf(data => data.items = null));
            Assert.Throws<ArgumentException>(QuizRestoreOf(data => data.items.Add(null)));
            Assert.Throws<ArgumentException>(QuizRestoreOf(data => data.index = data.items.Count + 1));
            Assert.Throws<ArgumentException>(QuizRestoreOf(data => data.index = -1));
            Assert.Throws<ArgumentException>(QuizRestoreOf(data => data.company_style = null));
            Assert.Throws<ArgumentException>(QuizRestoreOf(data => data.company_style = string.Empty));
            Assert.Throws<ArgumentNullException>(() => InterviewSession.Restore(null));
        }

        [Test]
        public void BadQuizItemsAndTalliesAreReportedAsArgumentExceptions()
        {
            Assert.Throws<ArgumentException>(QuizRestoreOf(data => data.items[0].answer_index = 99));
            Assert.Throws<ArgumentException>(QuizRestoreOf(data => data.items[0].answer_index = -2));
            Assert.Throws<ArgumentException>(QuizRestoreOf(data => data.items[0].options.Clear()));
            Assert.Throws<ArgumentException>(QuizRestoreOf(data => data.items[0].options[0] = null));
            Assert.Throws<ArgumentException>(QuizRestoreOf(data => data.items[0].styles.Add("cooperation")));
            Assert.Throws<ArgumentException>(QuizRestoreOf(data => data.items[0].question_id = null));
            Assert.Throws<ArgumentException>(QuizRestoreOf(data => data.items[0].text = null));
            Assert.Throws<ArgumentException>(QuizRestoreOf(data => data.correct_count++));
            Assert.Throws<ArgumentException>(QuizRestoreOf(data => data.known_right++));
            Assert.Throws<ArgumentException>(QuizRestoreOf(data => data.style_miss = -1));
        }

        // 보기 5개인 승진 시험에서 보기 하나를 지우고 정답(보여 주는 중)까지 저장한 값을 망가뜨려요 (게시판 9).
        private static TestDelegate HelpRestoreOf(Action<QuizSaveData> spoil)
        {
            return () =>
            {
                InterviewSession run = InterviewSession.PromotionExam(
                    TestData.Bank(), Career.Office, "S", 2, new SystemRandom(5), 90);
                run.RemoveWrong(new SystemRandom(1));
                run.Answer(run.Current.AnswerIndex);
                QuizSaveData data = run.ToSave();
                spoil(data);
                InterviewSession.Restore(data);
            };
        }

        [Test]
        public void BadQuizHelpIsReportedAsArgumentExceptions()
        {
            Assert.DoesNotThrow(HelpRestoreOf(data => { }));
            Assert.DoesNotThrow(HelpRestoreOf(data => data.items[0].removed = null), "없는 목록은 지운 적이 없는 것이에요");
            Assert.DoesNotThrow(HelpRestoreOf(data => data.items[0].explanation = null));
            Assert.Throws<ArgumentException>(HelpRestoreOf(data => data.helps_left = -1));
            Assert.Throws<ArgumentException>(HelpRestoreOf(data => data.helps_left = 4));
            Assert.Throws<ArgumentException>(HelpRestoreOf(data => data.picked = 5));
            Assert.Throws<ArgumentException>(HelpRestoreOf(data => data.picked = -1));
            Assert.Throws<ArgumentException>(HelpRestoreOf(data => data.picked = data.items[0].removed[0]));
            Assert.Throws<ArgumentException>(HelpRestoreOf(d => d.items[0].removed.Add(d.items[0].removed[0])));
            Assert.Throws<ArgumentException>(HelpRestoreOf(d => d.items[1].removed.Add(d.items[1].answer_index)));
            Assert.Throws<ArgumentException>(HelpRestoreOf(data => data.items[1].removed.Add(9)));
            Assert.Throws<ArgumentException>(HelpRestoreOf(d => d.items[1].removed.AddRange(new[] { 0, 1, 2, 3 })));
            Assert.Throws<ArgumentException>(HelpRestoreOf(data =>
            {
                data.index = 0;
                data.correct_count = data.known_right = 0;
            }), "답한 문항이 없는데 정답을 보여 줄 수 없어요");
        }

        [Test]
        public void JobRestoreNeedsAFreshMatchingSession()
        {
            Stage source = SeasonStage();
            Assert.Throws<InvalidOperationException>(() => source.Job.Restore(source.Job.ToSave()));
            Assert.Throws<ArgumentNullException>(() => ReviveBeforeJob(source).Job.Restore(null));
            Assert.Throws<InvalidOperationException>(JobRestoreOf(source, data => data.university_grade = "Z"));
            int junior = (int)Education.JuniorCollege;
            Assert.Throws<InvalidOperationException>(JobRestoreOf(source, data => data.education = junior));
            Stage noCampus = Blank(source.Table);
            noCampus.School.Restore(source.School.ToSave());
            noCampus.Admission.Restore(source.Admission.ToSave());
            Assert.Throws<InvalidOperationException>(() => noCampus.Job.Restore(source.Job.ToSave()), "대학이 없어요");
        }

        [Test]
        public void FailedJobRestoreLeavesTheSessionFresh()
        {
            Stage source = SeasonStage();
            Stage target = ReviveBeforeJob(source);
            JobSaveData bad = source.Job.ToSave();
            bad.season.current.interview.index = 99;
            Assert.Throws<ArgumentException>(() => target.Job.Restore(bad));
            LifeSaveAssert.IsFresh(target.Job.ToSave());
            Assert.That(target.Job.Phase, Is.EqualTo(JobPhase.NotStarted));
            Assert.DoesNotThrow(() => target.Job.Restore(source.Job.ToSave()), "그다음 맞는 값은 되살려져요");
            AssertSameSave(source.Job.ToSave(), target.Job.ToSave());
        }

        [Test]
        public void UnstartedJobSaveKeepsTheSessionFresh()
        {
            Stage target = Blank();
            target.Job.Restore(new JobSaveData());
            LifeSaveAssert.IsFresh(target.Job.ToSave());
            Assert.Throws<ArgumentException>(() => Blank().Job.Restore(new JobSaveData { attached = true }));
            Assert.Throws<ArgumentException>(() => Blank().Job.Restore(new JobSaveData { has_career = true }));
        }
    }
}
