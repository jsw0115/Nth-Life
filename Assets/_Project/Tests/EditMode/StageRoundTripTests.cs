using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using NthLife.Characters;
using NthLife.Core;
using NthLife.DataModels;
using NthLife.Gauges;
using NthLife.Life;
using NthLife.Save;

namespace NthLife.Tests
{
    /// <summary>
    /// 입시·대학·가족 이벤트·대출·겉모습·코인의 저장·되살리기 왕복이에요 (구현계획_저장 Task 3a, S5·S6·S14, 결정 382).
    /// 취준·시즌·시험 문항(Task 3b)은 <c>StageRoundTripTests.Job.cs</c>에 있어요.
    /// 값을 바꾼 세션을 저장해 새 세션에 되살리면 끊지 않은 세션과 같아야 해요.
    /// </summary>
    public sealed partial class StageRoundTripTests
    {
        // 학교·입시·대학이 한 판을 이루는 묶음이에요 (겉모습·코인은 컨트롤러가 들고 있던 값이라 같이 둬요).
        internal sealed class Stage
        {
            public SchoolLifeSession School;
            public AdmissionSession Admission;
            public UniversitySession University;
            public JobSearchSession Job;
            public ChoiceTable Table; // null이면 기본 표(취준 보기 없음)예요
            public Appearance Look = new Appearance();
            public LifeCoins Coins = new LifeCoins();
        }

        private static GaugeValues Effects() => new GaugeValues { stamina = 5, mental = 5, health = 5 };

        // 취준 보기를 더한 표를 받으면 무작위 보기를 고르는 판이라 시드를 줘요 (되살린 세션도 같은 표를 써요).
        private static SchoolLifeSession BlankSchool(ChoiceTable table = null) => new SchoolLifeSession(
            table ?? TestTables.Uniform(0, Effects()), TestData.Schools(), TestData.Rules(),
            table == null ? new FakeRandom() : (IRandom)new SystemRandom(7));

        private static SchoolLifeSession FinishedSchool(string gender = "male", ChoiceTable table = null)
        {
            SchoolLifeSession school = BlankSchool(table);
            school.Start(4, gender, TestData.GeneralHigh);
            for (int i = 0; i < 3 * GameCalendar.SlotsPerYear; i++)
            {
                school.Choose(school.BeginSlot().Affordable[0]);
            }

            return school;
        }

        // [맡기기] 놀이 점수는 65로 보고, 합격 판정용 값을 줘요.
        private static AdmissionSession NewAdmission(SchoolLifeSession school, params double[] afterExam)
        {
            return new AdmissionSession(
                school, TestData.Schools(), TestData.Universities(), new FakeRandom(afterExam), new PlayRandom());
        }

        private static UniversitySession NewUniversity(Stage stage, IRandom random = null) => new UniversitySession(
            stage.School, stage.Admission, TestData.Universities(), random ?? new FakeRandom());

        // 입학까지 마치고 대학을 시작한 판이에요. 합격하는 값(0.0)으로 첫 대학에 붙어요.
        private static Stage Enrolled(
            bool junior = false, string gender = "male", IRandom family = null, ChoiceTable table = null)
        {
            var stage = new Stage { School = FinishedSchool(gender, table), Table = table };
            stage.Admission = NewAdmission(stage.School, 0.0);
            stage.Admission.ChooseTrack("science");
            stage.Admission.ContinueToPath();
            if (junior)
            {
                stage.Admission.ApplyJuniorCollege();
            }
            else
            {
                MajorOption option = stage.Admission.MajorOptions()[0];
                stage.Admission.Apply(option.Universities[0].id, option.Major.id);
            }

            stage.University = NewUniversity(stage, family);
            stage.University.Begin();
            stage.Job = NewJobSession(stage);
            return stage;
        }

        private static JobSearchSession NewJobSession(Stage stage, IRandom random = null) => new JobSearchSession(
            stage.School, stage.Admission, stage.University, TestData.Bank(), random ?? new SystemRandom(7));

        internal static Stage Blank(ChoiceTable table = null)
        {
            var stage = new Stage { School = BlankSchool(table), Table = table };
            stage.Admission = new AdmissionSession(stage.School, TestData.Schools(), TestData.Universities(),
                new FakeRandom());
            stage.University = NewUniversity(stage);
            stage.Job = NewJobSession(stage);
            return stage;
        }

        // 저장해 새 판에 되살려요 (S14 차례: 학교 → 입시 → 대학 → 대출 → 취준 → 학교 칸 중간).
        private static Stage Revive(Stage source, IRandom jobRandom = null)
        {
            Stage revived = ReviveBeforeJob(source, jobRandom);
            revived.Job.Restore(source.Job.ToSave());
            revived.School.RestoreSlot(source.School.ToSlotSave());
            return revived;
        }

        // 취준 앞까지(학교·입시·대학·대출) 되살린 판이에요. 취준 세션은 새로 만든 그대로예요.
        private static Stage ReviveBeforeJob(Stage source, IRandom jobRandom = null)
        {
            Stage revived = Blank(source.Table);
            revived.Job = NewJobSession(revived, jobRandom);
            revived.School.Restore(source.School.ToSave());
            revived.Admission.Restore(source.Admission.ToSave());
            revived.University.Restore(source.University.ToSave());
            revived.University.Loan.Restore(source.University.Loan.ToSave());
            return revived;
        }

        private static void AssertSameSave(object expected, object actual) => LifeSaveAssert.AreSame(expected, actual);

        private static void AssertSameStage(Stage expected, Stage actual)
        {
            AssertSameSave(expected.School.ToSave(), actual.School.ToSave());
            AssertSameSave(expected.School.ToSlotSave(), actual.School.ToSlotSave());
            AssertSameSave(expected.Admission.ToSave(), actual.Admission.ToSave());
            AssertSameSave(expected.University.ToSave(), actual.University.ToSave());
            AssertSameSave(expected.University.Loan.ToSave(), actual.University.Loan.ToSave());
            AssertSameSave(expected.Job.ToSave(), actual.Job.ToSave());
        }

        // 지금 처리할 휴학 제안은 거절하고 등록금은 대출(등록금·생활비)로 내요.
        private static void Drain(UniversitySession university)
        {
            CampusStep step;
            while ((step = university.NextStep()) != CampusStep.None)
            {
                if (step == CampusStep.LeaveOffer)
                {
                    university.DeclineLeave();
                }
                else
                {
                    university.SettleTerm(true, true);
                }
            }
        }

        private static void PlayCampusSlots(Stage stage, int count)
        {
            for (int i = 0; i < count; i++)
            {
                Drain(stage.University);
                stage.School.Choose(stage.School.BeginSlot().Affordable[0]);
            }
        }

        private static string Describe(MajorOption option)
        {
            string universities = string.Join(",", option.Universities.Select(u => u.id));
            return $"{option.Major.id}|{option.Grade}|{option.Score}|{option.Bonus}|{universities}";
        }

        private static AdmissionSession AtPhase(SchoolLifeSession school, AdmissionPhase phase)
        {
            AdmissionSession admission = NewAdmission(school);
            if (phase == AdmissionPhase.PickTrack)
            {
                return admission;
            }

            if (phase == AdmissionPhase.Exam)
            {
                return MidExam(admission);
            }

            admission.ChooseTrack("humanities");
            if (phase != AdmissionPhase.ExamResult)
            {
                admission.ContinueToPath();
                Leave(admission, phase);
            }

            return admission;
        }

        private static AdmissionSession MidExam(AdmissionSession admission)
        {
            admission.StartExam("humanities");
            admission.FinishArea(0, 60);
            return admission;
        }

        // 고르기(PickPath)에서 재수나 진학 안 함으로 넘어가요.
        private static void Leave(AdmissionSession admission, AdmissionPhase phase)
        {
            if (phase == AdmissionPhase.Retake)
            {
                admission.StartRetake();
            }
            else if (phase == AdmissionPhase.Result)
            {
                admission.SkipCollege();
            }
        }

        private static AdmissionSession ReviveAdmission(SchoolLifeSession school, AdmissionSession source)
        {
            SchoolLifeSession revivedSchool = BlankSchool();
            revivedSchool.Restore(school.ToSave());
            var revived = new AdmissionSession(revivedSchool, TestData.Schools(), TestData.Universities(),
                new FakeRandom());
            revived.Restore(source.ToSave());
            return revived;
        }

        // ---- 입시 ----

        [Test]
        public void AdmissionRoundTrip()
        {
            SchoolLifeSession school = FinishedSchool();
            AdmissionSession admission = NewAdmission(school, 0.99);
            admission.ChooseTrack("humanities");
            admission.ContinueToPath();
            MajorOption first = admission.MajorOptions()[0];
            Assert.That(admission.Apply(first.Universities[0].id, first.Major.id).Admitted, Is.False);
            AdmissionSession revived = ReviveAdmission(school, admission);
            Assert.That(revived.Phase, Is.EqualTo(AdmissionPhase.PickPath));
            AssertSameSave(admission.ToSave(), revived.ToSave());
            AssertSameExam(admission.Exam, revived.Exam);
            Assert.That(revived.MajorOptions().Select(Describe), Is.EqualTo(admission.MajorOptions().Select(Describe)));
            MajorOption again = revived.MajorOptions().Single(o => o.Major.id == first.Major.id);
            Assert.That(again.Universities.Any(u => u.id == first.Universities[0].id), Is.False, "떨어진 곳은 빠져요");
        }

        private static void AssertSameExam(SuneungResult expected, SuneungResult actual)
        {
            Assert.That(actual.Track, Is.EqualTo(expected.Track));
            Assert.That(new[] { actual.Korean, actual.Math, actual.English, actual.Inquiry },
                Is.EqualTo(new[] { expected.Korean, expected.Math, expected.English, expected.Inquiry }));
            Assert.That(actual.Score, Is.EqualTo(expected.Score));
            Assert.That(actual.Grade, Is.EqualTo(expected.Grade));
        }

        [TestCase(AdmissionPhase.PickTrack)]
        [TestCase(AdmissionPhase.ExamResult)]
        [TestCase(AdmissionPhase.PickPath)]
        [TestCase(AdmissionPhase.Retake)]
        [TestCase(AdmissionPhase.Result)]
        [TestCase(AdmissionPhase.Exam)]
        public void AdmissionPhaseSameAfterRestore(AdmissionPhase phase)
        {
            SchoolLifeSession school = FinishedSchool();
            AdmissionSession admission = AtPhase(school, phase);
            Assert.That(admission.Phase, Is.EqualTo(phase));
            AdmissionSession revived = ReviveAdmission(school, admission);
            Assert.That(revived.Phase, Is.EqualTo(phase));
            Assert.That(revived.Exam != null, Is.EqualTo(admission.Exam != null));
            Assert.That(revived.SkippedCollege, Is.EqualTo(admission.SkippedCollege));
            Assert.That(revived.RetakeCount, Is.EqualTo(admission.RetakeCount));
            AssertSameSave(admission.ToSave(), revived.ToSave());
        }

        [Test]
        public void AdmittedResultKeepsEnrollment()
        {
            Stage source = Enrolled();
            Stage revived = Revive(source);
            Assert.That(revived.Admission.Phase, Is.EqualTo(AdmissionPhase.Result));
            Assert.That(revived.Admission.EnrolledUniversityId, Is.EqualTo(source.Admission.EnrolledUniversityId));
            Assert.That(revived.Admission.EnrolledMajorId, Is.EqualTo(source.Admission.EnrolledMajorId));
            Assert.That(revived.Admission.EnrolledUniversityId, Is.Not.Null);
        }

        // ---- 대학 ----

        [Test]
        public void UniversityRoundTrip()
        {
            Stage source = Enrolled(family: new FakeRandom(0.0, 0.0, 0.0));
            source.University.TakeLeave(LeaveKind.WorkingHoliday);
            PlayCampusSlots(source, GameCalendar.SlotsPerYear);
            for (int i = 0; i < 3; i++)
            {
                source.University.RollFamily();
            }

            Assert.That(source.University.Dating && source.University.Breakups == 1, Is.True, "연애 중, 이별 1번");
            Assert.That(source.University.Loan.Borrowed, Is.GreaterThan(0));
            Stage revived = Revive(source);
            AssertSameCampus(source.University, revived.University);
            AssertSameStage(source, revived);
        }

        private static void AssertSameCampus(UniversitySession expected, UniversitySession actual)
        {
            Assert.That(actual.NextStep(), Is.EqualTo(expected.NextStep()));
            Assert.That(actual.LeaveCount, Is.EqualTo(expected.LeaveCount));
            Assert.That(actual.MilitaryServed, Is.EqualTo(expected.MilitaryServed));
            Assert.That(actual.Dating, Is.EqualTo(expected.Dating));
            Assert.That(actual.Breakups, Is.EqualTo(expected.Breakups));
            Assert.That(actual.University.id, Is.EqualTo(expected.University.id));
            Assert.That(actual.Major.id, Is.EqualTo(expected.Major.id));
            Assert.That(new[] { actual.Loan.Borrowed, actual.Loan.Balance, actual.Loan.Repaid },
                Is.EqualTo(new[] { expected.Loan.Borrowed, expected.Loan.Balance, expected.Loan.Repaid }));
        }

        [TestCase(0, CampusStep.LeaveOffer)]
        [TestCase(1, CampusStep.TermBill)]
        [TestCase(2, CampusStep.None)]
        [TestCase(3, CampusStep.TermBill)]
        public void CampusStepSameAfterRestore(int progress, CampusStep expected)
        {
            Stage source = Enrolled();
            Reach(source, progress);
            Assert.That(source.University.NextStep(), Is.EqualTo(expected));
            Stage revived = Revive(source);
            Assert.That(revived.University.NextStep(), Is.EqualTo(expected));
            AssertSameStage(source, revived);
        }

        // 휴학은 첫해에 묻지 않아서(게시판 6) 한 해를 지난 2학년 처음부터 봐요. 1: 휴학 거절, 2: 등록금도 냄, 3: 그 칸과 여름 칸을 지나 2학기 앞.
        private static void Reach(Stage stage, int progress)
        {
            for (int i = 0; i < GameCalendar.SlotsPerYear; i++)
            {
                stage.School.Choose(stage.School.BeginSlot().Affordable[0]);
            }

            if (progress >= 1)
            {
                stage.University.DeclineLeave();
            }

            if (progress >= 2)
            {
                stage.University.SettleTerm(true, false);
            }

            for (int i = 3; i <= progress; i++)
            {
                stage.School.Choose(stage.School.BeginSlot().Affordable[0]);
                stage.School.Choose(stage.School.BeginSlot().Affordable[0]);
            }
        }

        [Test]
        public void UniversityChoiceMidSlot()
        {
            Stage control = Enrolled();
            Stage cut = Enrolled();
            StartMajorStudy(control, 10);
            StartMajorStudy(cut, 10);
            Stage revived = Revive(cut);
            Assert.That(revived.School.IsAccruing, Is.True);
            AssertSameStage(cut, revived);
            Assert.That(cut.School.ToSlotSave().plan_choice_id, Is.EqualTo(MajorStudyId(cut)));
            FinishAccrual(control.School);
            FinishAccrual(revived.School);
            AssertSameStage(control, revived);
        }

        private static string MajorStudyId(Stage stage) =>
            UniversityRules.MajorStudy(stage.University.University, stage.University.Major).id;

        // 대학 칸에서 전공 공부를 골라 쌓기를 시작하고 days일을 쌓아요.
        private static void StartMajorStudy(Stage stage, int days)
        {
            Drain(stage.University);
            stage.School.BeginSlot();
            stage.School.BeginAccrualAt(Place.School, stage.School.FindChoice(MajorStudyId(stage)));
            for (int day = 0; day < days; day++)
            {
                stage.School.AccrueDay(day, stage.School.DaysInCurrentSlot);
            }
        }

        private static void FinishAccrual(SchoolLifeSession school)
        {
            int days = school.DaysInCurrentSlot;
            for (int day = 0; day < days; day++)
            {
                school.AccrueDay(day, days);
            }

            school.CompleteAccrual();
        }

        [Test]
        public void SlotRestoredBeforeUniversityThrowsKeyNotFound()
        {
            Stage cut = Enrolled();
            StartMajorStudy(cut, 5);
            Stage early = Blank();
            early.School.Restore(cut.School.ToSave());
            early.Admission.Restore(cut.Admission.ToSave());
            Assert.Throws<KeyNotFoundException>(() => early.School.RestoreSlot(cut.School.ToSlotSave()));
            early.University.Restore(cut.University.ToSave());
            Assert.DoesNotThrow(() => early.School.RestoreSlot(cut.School.ToSlotSave()));
            Assert.That(early.School.FindChoice(MajorStudyId(cut)).title, Is.EqualTo("전공 공부"));
        }

        // 겨울 칸 앞(칸 사이)까지 지나요. 휴학은 거절해요.
        private static Stage BeforeWinter()
        {
            Stage stage = Enrolled();
            PlayCampusSlots(stage, GameCalendar.WinterSlot);
            Assert.That(stage.School.SlotInYear, Is.EqualTo(GameCalendar.WinterSlot));
            return stage;
        }

        private static string SchoolPickAfterDrain(Stage stage)
        {
            Drain(stage.University);
            stage.School.AddMoney(30000000L - stage.School.Money);
            stage.School.BeginSlot();
            return stage.School.PickForPlace(Place.School).id;
        }

        [Test]
        public void CampusFilterReapplied()
        {
            Stage winter = BeforeWinter();
            Stage winterRevived = Revive(winter);
            Assert.That(SchoolPickAfterDrain(winter), Is.EqualTo(UniversityRules.SeasonalTermId));
            Assert.That(SchoolPickAfterDrain(winterRevived), Is.EqualTo(UniversityRules.SeasonalTermId));
            Stage spring = Enrolled();
            Stage springRevived = Revive(spring);
            string control = SchoolPickAfterDrain(spring);
            Assert.That(control, Is.Not.EqualTo(UniversityRules.SeasonalTermId), "계절 학기는 겨울에만 나와요");
            Assert.That(SchoolPickAfterDrain(springRevived), Is.EqualTo(control));
        }

        // ---- 휴학·병역 기간 ----

        private static SpanLoop StartSpan(Stage stage, bool military)
        {
            if (military)
            {
                PlayCampusSlots(stage, stage.School.UniversityYears * GameCalendar.SlotsPerYear);
                return stage.University.StartMilitaryService();
            }

            stage.School.AddMoney(UniversityRules.LanguageStudyCost * 2L);
            return stage.University.StartLeave(LeaveKind.LanguageStudy);
        }

        private static void RunDays(SpanLoop span, int days)
        {
            for (int day = 0; day < days; day++)
            {
                span.TickDay();
            }
        }

        private static void FinishSpan(SpanLoop span)
        {
            for (int i = 0; i < SpanLoop.DaysInSpan + 2 && !span.Done; i++)
            {
                span.TickDay();
            }

            Assert.That(span.Done, Is.True, "기간이 끝나야 해요");
        }

        [TestCase(false)]
        [TestCase(true)]
        public void LeaveSpanResumes(bool military)
        {
            Stage control = Enrolled(junior: military);
            Stage cut = Enrolled(junior: military);
            SpanLoop whole = StartSpan(control, military);
            SpanLoop part = StartSpan(cut, military);
            RunDays(part, 100);
            SpanSaveData saved = part.ToSave();
            Assert.That(saved.day_index, Is.EqualTo(100));
            SpanOwner owner = military ? SpanOwner.UniversityMilitary : SpanOwner.UniversityLeave;
            LeaveKind kind = military ? LeaveKind.Military : LeaveKind.LanguageStudy;
            Assert.That(new[] { saved.owner, saved.leave_kind }, Is.EqualTo(new[] { (int)owner, (int)kind }));
            Stage revived = Revive(cut);
            SpanLoop resumed = revived.University.ResumeSpan(owner, kind, saved);
            AssertSameSave(saved, resumed.ToSave());
            FinishBoth(whole, resumed, revived, control, military);
        }

        // 끝 동작(대학의 휴학·병역 처리)이 이어 간 기간에서도 정확히 한 번 일어나는지 봐요.
        private static void FinishBoth(SpanLoop whole, SpanLoop resumed, Stage revived, Stage control, bool military)
        {
            Assert.That(revived.University.LeaveCount, Is.EqualTo(0), "끝나기 전에는 세지 않아요");
            Assert.That(revived.University.MilitaryServed, Is.False);
            FinishSpan(whole);
            FinishSpan(resumed);
            resumed.TickDay();
            Assert.That(revived.University.LeaveCount, Is.EqualTo(military ? 0 : 1), "휴학 횟수는 한 번만 올라요");
            Assert.That(revived.University.MilitaryServed, Is.EqualTo(military));
            Assert.That(control.University.MilitaryServed, Is.EqualTo(military));
            AssertSameStage(control, revived);
        }

        // ---- 겉모습·코인 ----

        [Test]
        public void LookRoundTrip()
        {
            OutfitTable table = TestData.Outfits();
            string hair = table.hairstyles.First(style => !style.senior).id;
            var look = new Appearance { Skin = 2, Hair = hair, HairColor = 3, Top = 1, Glasses = true };
            Appearance revived = Appearance.From(look.ToSave());
            AssertSameSave(look.ToSave(), revived.ToSave());
            Assert.That(revived.SkinColor(table), Is.EqualTo(look.SkinColor(table)));
            Assert.That(revived.HairColorOf(table, "adult"), Is.EqualTo(look.HairColorOf(table, "adult")));
            Assert.That(revived.Style(table, "male", "high").id, Is.EqualTo(look.Style(table, "male", "high").id));
            Assert.That(revived.Glasses, Is.True);
            Assert.That(Appearance.From(new Appearance().ToSave()).Hair, Is.Null, "머리 모양이 없으면 빈 글자가 되돌아와요");
        }

        [Test]
        public void CoinsRoundTrip()
        {
            var coins = new LifeCoins();
            Assert.That(coins.ForYears(3), Is.EqualTo(30));
            LifeCoinsSaveData saved = coins.ToSave();
            Assert.That(saved.paid_years, Is.EqualTo(3));
            Assert.That(saved.ending_paid, Is.False);
            var revived = new LifeCoins(saved.paid_years, saved.ending_paid);
            Assert.That(revived.ForYears(3), Is.EqualTo(0), "받은 3년은 다시 주지 않아요");
            Assert.That(revived.ForYears(4), Is.EqualTo(LifeCoins.PerYear));
            Assert.That(revived.ForEnding(), Is.EqualTo(LifeCoins.EndingBonus));
            Assert.That(new LifeCoins(0, true).ForEnding(), Is.EqualTo(0), "받은 엔딩은 다시 주지 않아요");
        }

        // ---- 섹션 ----

        private static LifeSections SectionsFor(Stage stage)
        {
            var sections = new LifeSections();
            sections.Add(new SchoolSection(stage.School));
            sections.Add(new AdmissionSection(stage.Admission));
            sections.Add(new UniversitySection(stage.University));
            sections.Add(new LoanSection(stage.University.Loan));
            sections.Add(new JobSection(stage.Job));
            sections.Add(new SlotSection(stage.School));
            sections.Add(new LookSection(() => stage.Look, look => stage.Look = look));
            sections.Add(new CoinsSection(() => stage.Coins, coins => stage.Coins = coins));
            return sections;
        }

        private static LifeData CapturedLife()
        {
            Stage source = Enrolled();
            PlayCampusSlots(source, 3);
            source.Look = new Appearance { Skin = 1, Hair = "bob", HairColor = 2, Top = 3, Glasses = true };
            source.Coins.ForYears(2);
            var life = new LifeData();
            SectionsFor(source).CaptureAll(life);
            return life;
        }

        [Test]
        public void EducationSectionsRoundTripThroughLifeData()
        {
            LifeData life = CapturedLife();
            Assert.That(life.education.university.started, Is.True);
            Stage target = Blank();
            Assert.That(SectionsFor(target).RestoreAll(life), Is.Null);
            var again = new LifeData();
            SectionsFor(target).CaptureAll(again);
            AssertSameSave(life.education, again.education);
            AssertSameSave(life.loans, again.loans);
            AssertSameSave(life.job, again.job);
            AssertSameSave(life.look, again.look);
            AssertSameSave(life.life_coins, again.life_coins);
            Assert.That(life.life_coins.paid_years, Is.EqualTo(2));
        }

        [Test]
        public void BadEducationSectionIsNamed()
        {
            Assert.That(RestoreSpoiled(life => life.education.admission.phase = 99), Is.EqualTo("입시"));
            Assert.That(RestoreSpoiled(life => life.education.university.university_id = "없는_대학"), Is.EqualTo("대학"));
            Assert.That(RestoreSpoiled(life => life.loans.balance = -1), Is.EqualTo("대출"));
            Assert.That(RestoreSpoiled(life => life.look.top = -1), Is.EqualTo("겉모습"));
            Assert.That(RestoreSpoiled(life => life.life_coins.paid_years = -1), Is.EqualTo("코인"));
            Assert.That(RestoreSpoiled(life => { }), Is.Null);
        }

        private static string RestoreSpoiled(Action<LifeData> spoil)
        {
            LifeData life = CapturedLife();
            spoil(life);
            return SectionsFor(Blank()).RestoreAll(life);
        }

        [Test]
        public void SectionsRejectMissingTargets()
        {
            Stage stage = Blank();
            Assert.Throws<ArgumentNullException>(() => new AdmissionSection(null));
            Assert.Throws<ArgumentNullException>(() => new UniversitySection(null));
            Assert.Throws<ArgumentNullException>(() => new LoanSection(null));
            Assert.Throws<ArgumentNullException>(() => new JobSection(null));
            Assert.Throws<ArgumentNullException>(() => new LookSection(null, look => { }));
            Assert.Throws<ArgumentNullException>(() => new LookSection(() => stage.Look, null));
            Assert.Throws<ArgumentNullException>(() => new CoinsSection(null, coins => { }));
            Assert.Throws<ArgumentNullException>(() => new CoinsSection(() => stage.Coins, null));
        }

        // ---- 나쁜 값 (S9) ----

        private static TestDelegate AdmissionRestoreOf(Action<AdmissionSaveData> spoil)
        {
            return () =>
            {
                SchoolLifeSession school = FinishedSchool();
                AdmissionSession source = AtPhase(school, AdmissionPhase.PickPath);
                AdmissionSaveData data = source.ToSave();
                spoil(data);
                SchoolLifeSession revivedSchool = BlankSchool();
                revivedSchool.Restore(school.ToSave());
                new AdmissionSession(revivedSchool, TestData.Schools(), TestData.Universities(), new FakeRandom())
                    .Restore(data);
            };
        }

        [Test]
        public void BadAdmissionDataIsReportedAsArgumentExceptions()
        {
            Assert.DoesNotThrow(AdmissionRestoreOf(data => { }));
            Assert.Throws<ArgumentException>(AdmissionRestoreOf(data => data.phase = 99));
            Assert.Throws<ArgumentException>(AdmissionRestoreOf(data => data.phase = (int)AdmissionPhase.PickTrack));
            Assert.Throws<ArgumentException>(AdmissionRestoreOf(data => data.has_exam = false));
            Assert.Throws<ArgumentException>(AdmissionRestoreOf(data => data.exam.grade = "Z"));
            Assert.Throws<ArgumentException>(AdmissionRestoreOf(data => data.exam.score = double.NaN));
            Assert.Throws<ArgumentException>(AdmissionRestoreOf(data => data.track = "없는_성향"));
            Assert.Throws<ArgumentException>(AdmissionRestoreOf(data => data.exam.track = "science"));
            Assert.Throws<ArgumentException>(AdmissionRestoreOf(data => data.retake_count = -1));
            Assert.Throws<ArgumentException>(AdmissionRestoreOf(data => data.rejected = null));
            Assert.Throws<ArgumentException>(AdmissionRestoreOf(data => data.rejected.Add(null)));
        }

        [Test]
        public void BadEnrollmentIsReportedAsArgumentExceptions()
        {
            Assert.Throws<ArgumentException>(AdmissionRestoreOf(data => data.enrolled_university_id = "univ_a"));
            Assert.Throws<ArgumentException>(AdmissionRestoreOf(data => data.skipped_college = true));
            TestDelegate result = AdmissionRestoreOf(data =>
            {
                data.phase = (int)AdmissionPhase.Result;
                data.enrolled_university_id = "없는_대학";
            });
            Assert.Throws<ArgumentException>(result);
            Assert.Throws<ArgumentException>(AdmissionRestoreOf(data => data.phase = (int)AdmissionPhase.Result));
        }

        [Test]
        public void AdmissionRestoreHasKnownFailureModes()
        {
            SchoolLifeSession school = FinishedSchool();
            AdmissionSession admission = AtPhase(school, AdmissionPhase.PickPath);
            Assert.Throws<ArgumentNullException>(() => ReviveAdmission(school, admission).Restore(null));
            Assert.Throws<InvalidOperationException>(() => admission.Restore(admission.ToSave()));
            AdmissionSession fresh = Blank().Admission;
            Assert.Throws<ArgumentException>(() => fresh.Restore(admission.ToSave()), "학교를 되살리기 전이에요");
            Assert.That(fresh.Phase, Is.EqualTo(AdmissionPhase.PickTrack), "실패하면 세션이 바뀌지 않아요");
            Assert.That(fresh.Exam, Is.Null);
        }

        private static TestDelegate UniversityRestoreOf(Action<UniversitySaveData> spoil, bool schoolFirst = true)
        {
            return () =>
            {
                Stage source = Enrolled();
                UniversitySaveData data = source.University.ToSave();
                spoil(data);
                Stage target = Blank();
                if (schoolFirst)
                {
                    target.School.Restore(source.School.ToSave());
                }

                target.University.Restore(data);
            };
        }

        [Test]
        public void BadUniversityDataIsReportedAsKnownExceptions()
        {
            Assert.DoesNotThrow(UniversityRestoreOf(data => { }));
            Assert.Throws<ArgumentException>(UniversityRestoreOf(data => data.university_id = "없는_대학"));
            Assert.Throws<ArgumentException>(UniversityRestoreOf(data => data.major_id = "없는_전공"));
            int tooMany = UniversityRules.MaxLeaves + 1;
            Assert.Throws<ArgumentException>(UniversityRestoreOf(data => data.leave_count = tooMany));
            Assert.Throws<ArgumentException>(UniversityRestoreOf(data => data.leave_count = -1));
            Assert.Throws<ArgumentException>(UniversityRestoreOf(data => data.breakups = -1));
            Assert.Throws<ArgumentException>(UniversityRestoreOf(data => data.bill_slot = -2));
            Assert.Throws<ArgumentException>(UniversityRestoreOf(data => data.offer_slot = -2));
            Assert.Throws<ArgumentException>(UniversityRestoreOf(data => data.started = false));
            Assert.Throws<InvalidOperationException>(UniversityRestoreOf(data => { }, false));
        }

        [Test]
        public void UniversityRestoreWithoutStartKeepsTheSessionFresh()
        {
            Stage target = Blank();
            target.University.Restore(new UniversitySaveData());
            Assert.That(target.University.Started, Is.False);
            Assert.Throws<ArgumentNullException>(() => target.University.Restore(null));
            Stage source = Enrolled();
            Assert.Throws<InvalidOperationException>(() => source.University.Restore(source.University.ToSave()));
            LifeSaveAssert.IsFresh(Blank().University.ToSave());
        }

        [Test]
        public void ResumeSpanChecksOwnerKindAndStart()
        {
            Stage source = Enrolled();
            source.School.AddMoney(UniversityRules.LanguageStudyCost * 2L);
            SpanLoop span = source.University.StartLeave(LeaveKind.LanguageStudy);
            SpanSaveData saved = span.ToSave();
            Stage revived = Revive(source);
            UniversitySession univ = revived.University;
            LeaveKind study = LeaveKind.LanguageStudy;
            SpanOwner leave = SpanOwner.UniversityLeave;
            Assert.Throws<ArgumentException>(() => univ.ResumeSpan(SpanOwner.JobMilitary, study, saved));
            Assert.Throws<ArgumentException>(() => univ.ResumeSpan(SpanOwner.None, study, saved));
            LeaveKind other = LeaveKind.PartTimeYear;
            Assert.Throws<ArgumentException>(() => univ.ResumeSpan(leave, other, saved));
            Assert.Throws<ArgumentException>(() => univ.ResumeSpan(SpanOwner.UniversityMilitary, study, saved));
            Assert.Throws<ArgumentException>(() => univ.ResumeSpan(leave, study, null));
            UniversitySession unstarted = Blank().University;
            Assert.Throws<InvalidOperationException>(() => unstarted.ResumeSpan(leave, study, saved));
            Assert.DoesNotThrow(() => univ.ResumeSpan(leave, study, saved));
        }

        [Test]
        public void BadLoanLookCoinsAndFamilyAreReportedAsKnownExceptions()
        {
            var loan = new LoanLedger();
            Assert.Throws<ArgumentNullException>(() => loan.Restore(null));
            Assert.Throws<ArgumentException>(() => loan.Restore(new LoanSaveData { repaid = -1 }));
            loan.Restore(new LoanSaveData { borrowed = 100, balance = 60, repaid = 40 });
            Assert.That(new[] { loan.Borrowed, loan.Balance, loan.Repaid }, Is.EqualTo(new[] { 100, 60, 40 }));
            Assert.Throws<InvalidOperationException>(() => loan.Restore(new LoanSaveData()));
            Assert.Throws<ArgumentNullException>(() => Appearance.From(null));
            Assert.Throws<ArgumentException>(() => Appearance.From(new LookSaveData { skin = -1 }));
            Assert.Throws<ArgumentException>(() => Appearance.From(new LookSaveData { hair_color = int.MinValue }));
            Assert.Throws<ArgumentOutOfRangeException>(() => new LifeCoins(-1, false));
            var family = new FamilyEventDirector(new FakeRandom(), 0.1, 0.1);
            Assert.Throws<ArgumentOutOfRangeException>(() => family.Restore(true, -1));
            family.Restore(true, 2);
            Assert.That(family.Dating && family.Breakups == 2, Is.True);
        }
    }
}
