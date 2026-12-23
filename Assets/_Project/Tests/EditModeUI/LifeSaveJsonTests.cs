using System;
using System.Linq;
using NUnit.Framework;
using NthLife.Core;
using NthLife.DataModels;
using NthLife.Gauges;
using NthLife.Life;
using NthLife.Tests;

namespace NthLife.UI.Tests
{
    /// <summary>
    /// 판 세이브 칸이 JsonUtility를 거쳐도 그대로 돌아오는지 확인해요 (구현계획_저장 S15).
    /// 중첩 칸은 null이 될 수 없고, 있고 없음은 has_* 표시로, 긴 정수·배열은 길이를 지켜야 해요.
    /// </summary>
    public sealed class LifeSaveJsonTests
    {
        private static SaveData RoundTrip(SaveData data)
        {
            var serializer = new UnitySaveSerializer();
            return serializer.FromJson(serializer.ToJson(data));
        }

        [Test]
        public void NestedSlotsThroughJson()
        {
            SaveData loaded = RoundTrip(new SaveData());
            Assert.That(loaded.life.job.season.has_current, Is.False);
            Assert.That(loaded.life.town.queued, Is.EqualTo(-1));
            Assert.That(loaded.life.work_life.last_weekend_work, Is.EqualTo(""));
            Assert.That(loaded.life.job.season.current, Is.Not.Null);
            LifeSaveAssert.IsFresh(loaded.life);
        }

        [Test]
        public void MissingLifeFieldsDefault()
        {
            var serializer = new UnitySaveSerializer();
            SaveData old = serializer.FromJson("{\"life\":{\"age\":17,\"career\":{\"performance\":5}}}");
            Assert.That(old.life.age, Is.EqualTo(17));
            Assert.That(old.life.career.performance, Is.EqualTo(5L));
            Assert.That(old.life.in_progress, Is.False);
            Assert.That(old.life.town.queued, Is.EqualTo(-1));
            LifeSaveAssert.IsFresh(old.life.school_slot);
            LifeSaveAssert.IsFresh(old.life.finance);
        }

        [Test]
        public void LongsAndArraysThroughJson()
        {
            var data = new SaveData();
            data.life.school.money = 3_000_000_000L;
            data.life.school.growth_carry[8] = 0.25;
            data.life.finance.stock.closed[129] = 4_000_000_000L;
            data.life.work_life.weekend_days.AddRange(new[] { "2026-12-05", "2026-12-06" });
            SaveData loaded = RoundTrip(data);
            Assert.That(loaded.life.school.money, Is.EqualTo(3_000_000_000L));
            Assert.That(loaded.life.school.growth_carry, Has.Length.EqualTo(9));
            Assert.That(loaded.life.school.growth_carry[8], Is.EqualTo(0.25));
            Assert.That(loaded.life.finance.stock.closed, Has.Length.EqualTo(130));
            Assert.That(loaded.life.finance.stock.closed[129], Is.EqualTo(4_000_000_000L));
            Assert.That(loaded.life.work_life.weekend_days, Is.EqualTo(new[] { "2026-12-05", "2026-12-06" }));
        }

        [Test]
        public void FlagsAndListsThroughJson()
        {
            var data = new SaveData();
            data.life.in_progress = true;
            data.life.job.season.has_current = true;
            data.life.job.season.current.has_interview = true;
            var item = new QuizItemSaveData { question_id = "q1", answer_index = 2 };
            data.life.job.season.current.interview.items.Add(item);
            SaveData loaded = RoundTrip(data);
            Assert.That(loaded.life.in_progress, Is.True);
            Assert.That(loaded.life.job.season.has_current, Is.True);
            Assert.That(loaded.life.job.season.current.interview.items, Has.Count.EqualTo(1));
            Assert.That(loaded.life.job.season.current.interview.items[0].answer_index, Is.EqualTo(2));
        }

        private static SchoolLifeSession FinishedSchool()
        {
            var effects = new GaugeValues { stamina = 5, mental = 5, health = 5 };
            var school = new SchoolLifeSession(TestTables.Uniform(0, effects), TestData.Schools(), TestData.Rules(),
                new FakeRandom());
            school.Start(2, "male", TestData.GeneralHigh);
            while (!school.IsSchoolLifeComplete)
            {
                school.Choose(school.BeginSlot().Affordable[0]);
            }

            return school;
        }

        private static AdmissionSaveData ThroughJson(AdmissionSaveData admission)
        {
            var data = new SaveData();
            data.life.education.admission = admission;
            return RoundTrip(data).life.education.admission;
        }

        // 수능을 안 본 입시(has_exam == false)와 본 입시, 떨어진 지원이 JSON을 거쳐도 같아요 (S15).
        [Test]
        public void EducationThroughJson()
        {
            SchoolLifeSession school = FinishedSchool();
            var admission = new AdmissionSession(school, TestData.Schools(), TestData.Universities(),
                new FakeRandom(0.5, 0.5, 0.5, 0.5, 0.99));
            AdmissionSaveData before = ThroughJson(admission.ToSave());
            Assert.That(before.has_exam, Is.False);
            LifeSaveAssert.AreSame(admission.ToSave(), before);
            admission.ChooseTrack("humanities");
            admission.ContinueToPath();
            MajorOption first = admission.MajorOptions()[0];
            admission.Apply(first.Universities[0].id, first.Major.id);
            AdmissionSaveData saved = admission.ToSave();
            Assert.That(saved.has_exam && saved.rejected.Count == 1, Is.True);
            AdmissionSaveData loaded = ThroughJson(saved);
            LifeSaveAssert.AreSame(saved, loaded);
            AssertRevivesSame(school, admission, loaded);
        }

        private static void AssertRevivesSame(SchoolLifeSession school, AdmissionSession admission,
            AdmissionSaveData loaded)
        {
            var revived = new AdmissionSession(school, TestData.Schools(), TestData.Universities(), new FakeRandom());
            revived.Restore(loaded);
            Assert.That(revived.Phase, Is.EqualTo(AdmissionPhase.PickPath));
            Assert.That(revived.Exam.Score, Is.EqualTo(admission.Exam.Score));
            Assert.That(revived.Exam.Grade, Is.EqualTo(admission.Exam.Grade));
            string[] ids = admission.MajorOptions().SelectMany(o => o.Universities).Select(u => u.id).ToArray();
            Assert.That(revived.MajorOptions().SelectMany(o => o.Universities).Select(u => u.id), Is.EqualTo(ids));
        }

        [Test]
        public void UniversityLoanLookAndCoinsThroughJson()
        {
            var data = new SaveData();
            data.life.education.university.started = true;
            data.life.education.university.university_id = "univ_a";
            data.life.education.university.dating = true;
            data.life.education.university.breakups = 1;
            data.life.loans.borrowed = 2_000_000_000;
            data.life.look.hair = "bob";
            data.life.look.glasses = true;
            data.life.life_coins.paid_years = 3;
            LifeData loaded = RoundTrip(data).life;
            LifeSaveAssert.AreSame(data.life.education, loaded.education);
            Assert.That(loaded.loans.borrowed, Is.EqualTo(2_000_000_000));
            Assert.That(loaded.education.university.offer_slot, Is.EqualTo(-1));
            LifeSaveAssert.AreSame(data.life.look, loaded.look);
            Assert.That(loaded.life_coins.paid_years, Is.EqualTo(3));
        }

        // 취준 세션을 JSON을 거쳐 되살려요 (학교·입시·대학은 저장한 그대로 먼저, S14 차례).
        private static JobSearchSession ReviveJob(JobPlay play)
        {
            var effects = new GaugeValues { stamina = 5, mental = 5, health = 5 };
            var school = new SchoolLifeSession(TestTables.Uniform(0, effects), TestData.Schools(), TestData.Rules(),
                new FakeRandom());
            school.Restore(play.School.ToSave());
            var admission = new AdmissionSession(school, TestData.Schools(), TestData.Universities(), new FakeRandom());
            admission.Restore(play.Admission.ToSave());
            var univ = new UniversitySession(school, admission, TestData.Universities(), new FakeRandom());
            univ.Restore(play.Univ.ToSave());
            univ.Loan.Restore(play.Univ.Loan.ToSave());
            var data = new SaveData();
            data.life.job = play.Job.ToSave();
            var job = new JobSearchSession(school, admission, univ, TestData.Bank(), new FakeRandom());
            job.Restore(RoundTrip(data).life.job);
            return job;
        }

        // 코딩 점수가 없는(-1) 지원과 푼 문항이 든 시험이 JSON을 거쳐도 같아요 (S15·S16).
        [Test]
        public void JobThroughJson()
        {
            JobPlay play = JobPlay.Graduated("female");
            play.ReachSeason(Career.Developer);
            JobApplication app = play.Job.Apply("D");
            Assert.That(app.CodingScore, Is.Null);
            for (var i = 0; i < 3; i++)
            {
                app.CodingTest.Answer(0);
            }

            JobSaveData saved = play.Job.ToSave();
            Assert.That(saved.season.current.coding_score, Is.EqualTo(-1));
            var data = new SaveData();
            data.life.job = saved;
            LifeSaveAssert.AreSame(saved, RoundTrip(data).life.job);
            JobSearchSession revived = ReviveJob(play);
            Assert.That(revived.Current.CodingScore, Is.Null);
            Assert.That(revived.Current.CodingTest.Index, Is.EqualTo(3));
            Assert.That(revived.Current.Interview, Is.Null);
            Assert.That(revived.Current.CodingTest.Items[9].Options, Is.EqualTo(app.CodingTest.Items[9].Options));
        }

        // 공채 필기 도중 저장해도 지원한 곳이 정부청사로 되살아나요 (게시판 13).
        [Test]
        public void CivilExamThroughJson()
        {
            JobPlay play = JobPlay.Graduated("female");
            play.ReachSeason(Career.Civil);
            play.Job.Apply("C").CodingTest.Answer(0);

            JobSearchSession revived = ReviveJob(play);

            Assert.That(revived.Career, Is.EqualTo(Career.Civil));
            Assert.That(revived.Current.Company.Name, Is.EqualTo("정부청사"));
            Assert.That(revived.Current.CodingTest.Index, Is.EqualTo(1));
        }

        // 옛 버전이 시험 도중 저장한 판에는 도움·정답 공개·해설 칸이 없어요. 0번, 공개 안 함으로 이어져요 (게시판 9).
        [Test]
        public void QuizSavedByTheOldVersionStillLoads()
        {
            JobPlay play = JobPlay.Graduated("female");
            play.ReachSeason(Career.Developer);
            InterviewSession test = play.Job.Apply("C").CodingTest;
            test.Answer(0);
            var data = new SaveData();
            data.life.job = play.Job.ToSave();
            var serializer = new UnitySaveSerializer();
            string json = serializer.ToJson(data);
            const string added = ",\"(helps_left|revealed|picked|explanation|removed)\":"
                + "(\\[[^\\]]*\\]|\"[^\"]*\"|[^,}\\]]+)";
            string old = System.Text.RegularExpressions.Regex.Replace(json, added, string.Empty);
            Assert.That(json, Does.Contain("helps_left").And.Contain("\"removed\""));
            Assert.That(old, Does.Not.Contain("helps_left").And.Not.Contain("\"removed\"")
                .And.Not.Contain("\"picked\""));
            InterviewSession revived = InterviewSession.Restore(
                serializer.FromJson(old).life.job.season.current.coding_test);
            Assert.That((revived.Index, revived.HelpsLeft, revived.Revealed), Is.EqualTo((1, 0, false)));
            Assert.That(revived.Score, Is.EqualTo(test.Score));
            Assert.That(revived.Items.All(i => i.Removed.Count == 0 && i.Explanation.Length == 0), Is.True);
            Assert.That(revived.Current.Options, Is.EqualTo(test.Current.Options));
        }

        private static void AssertStepKept(JobPlay play, JobStep expected)
        {
            Assert.That(JobFlow.BeforeSlot(play.Job), Is.EqualTo(expected));
            JobSearchSession revived = ReviveJob(play);
            Assert.That(revived.Phase, Is.EqualTo(play.Job.Phase));
            Assert.That(JobFlow.BeforeSlot(revived), Is.EqualTo(expected), "단계 " + play.Job.Phase);
        }

        // 취준 단계마다 되살린 뒤 다음 화면이 같아요 (S5 ⑥: 칸 사이는 NextSlot이 단계 화면을 다시 정해요).
        [Test]
        public void JobStepSameAfterRestore()
        {
            JobPlay play = JobPlay.HighSchoolOnly("female");
            AssertStepKept(play, JobStep.PickCareer);
            play.Job.ChooseCareer(Career.Office);
            AssertStepKept(play, JobStep.None);
            for (var i = 0; i < GameCalendar.SlotsPerYear; i++)
            {
                play.Do(JobPrepRules.RestId);
                AssertStepKept(play, i < GameCalendar.SlotsPerYear - 1 ? JobStep.None : JobStep.OpenSeason);
            }

            play.Job.OpenSeason();
            AssertStepKept(play, JobStep.CompanyPick);
            Assert.That(play.ApplyAndDecide("E", true).Hired, Is.True);
            AssertStepKept(play, JobStep.Join);
            play.Job.ConfirmHire();
            AssertStepKept(play, JobStep.Join);
        }

        // 직장 판(사건 튜플 → 나란한 배열, 날짜 글자, 시험 문항 has_exam_run, 떠 있는 사건 3.5초)이 JSON을 거쳐도 같아요
        // (S15·S16, 구현계획_저장 Task 4a).
        [Test]
        public void WorkThroughJson()
        {
            var random = new FakeRandom(0.1, 0.2, 0.3, 0.4, 0.5, 0.6, 0.7, 0.8);
            WorkPlay play = WorkPlay.Begin(Career.Developer, random: random);
            Assert.That(play.Work.WorkWeekend(new DateTime(2026, 12, 12), false), Is.True);
            play.Work.ExamRun = InterviewSession.PromotionExam(
                TestData.Bank(), Career.Developer, "C", 2, new SystemRandom(3));
            play.Work.ExamRun.Answer(0);
            WorkEvents events = play.Work.Events;
            events.Schedule(WorkEventKind.StockRumor, 200);
            events.PassDay(100, true);
            events.Tick(4.5f);
            var data = new SaveData();
            play.Work.ToSave(data.life.career, data.life.work_life, data.life.dev);
            data.life.work_start = play.Work.StartToSave();
            data.life.pending_events = events.ToSave();
            LifeData loaded = RoundTrip(data).life;
            AssertSameWork(data.life, loaded);
            Assert.That(loaded.work_life.weekend_days, Is.EqualTo(new[] { "2026-12-12" }));
            Assert.That(loaded.career.has_exam_run, Is.True);
            Assert.That(loaded.pending_events.active_remaining, Is.EqualTo(3.5f));
            AssertWorkRevives(play, loaded);
        }

        // 결산을 지난 공무원 판이 JSON을 거쳐 같은 월급으로 이어져요 (게시판 13: 새 진로 번호가 든 저장).
        [Test]
        public void CivilWorkThroughJson()
        {
            WorkPlay play = WorkPlay.Begin(Career.Civil, basePay: 2348115);
            play.Year();
            play.Work.Settle();
            var data = new SaveData();
            play.Work.ToSave(data.life.career, data.life.work_life, data.life.dev);
            data.life.work_start = play.Work.StartToSave();
            LifeData loaded = RoundTrip(data).life;
            var school = new SchoolLifeSession(TestData.Choices(), TestData.Schools(), play.Rules, new FakeRandom());
            school.Restore(play.School.ToSave());
            var start = WorkStart.From(loaded.work_start);
            var work = new WorkSession(school, start, new LoanLedger(), new FakeRandom(0.9));

            work.Restore(loaded.career, loaded.work_life, loaded.dev);

            Assert.That((work.Career, work.TotalYears), Is.EqualTo((Career.Civil, 1)));
            Assert.That(work.MonthlyPay, Is.EqualTo(play.Work.MonthlyPay));
        }

        // 돈 세션(double[]·long[] 주식 칸, 소식 배열, 신문 글자)이 JSON을 거쳐도 같아요 (S15, 구현계획_저장 Task 4b).
        [Test]
        public void FinanceThroughJson()
        {
            WorkPlay play = WorkPlay.Begin();
            play.School.AddMoney(5_000_000 - play.School.Money);
            var values = Enumerable.Range(0, 40).Select(i => 0.05 + i * 0.0233).ToArray();
            var finance = new FinanceSession(play.School, new FakeRandom(values));
            finance.BuyStock(4, 100_000);
            finance.PutDeposit(1_000_000);
            finance.JoinSaving(100_000);
            finance.PassDay(0, 24, true);
            finance.PassDay(0, 30, false);
            var data = new SaveData();
            data.life.finance = finance.ToSave();
            data.life.finance.lottery_float = "+10,000원";
            FinanceSaveData loaded = RoundTrip(data).life.finance;
            LifeSaveAssert.AreSame(data.life.finance, loaded);
            Assert.That(loaded.stock.closed, Has.Length.EqualTo(130));
            Assert.That(loaded.stock.move[0], Is.Not.EqualTo(0.0));
            Assert.That(loaded.news, Is.EqualTo(new[] { (int)FinanceNews.Crash }), "첫 값이 폭락 해예요");
            AssertFinanceRevives(play, finance, loaded);
        }

        // 주거 장부(쪽지 List<int>)와 신용 칸이 JSON을 거쳐도 같고, 되살린 장부도 같아요 (구현계획_주거 Task 5).
        [Test]
        public void HousingThroughJson()
        {
            var ledger = new HousingLedger();
            ledger.MonthEnd();
            ledger.MonthEnd();
            ledger.MonthEnd();
            ledger.MoveTo(HomeStage.Officetel, 20_000_000);
            ledger.Subsidy(25);
            for (int i = 0; i < 15; i++)
            {
                ledger.Credit.PaidOnTime();
            }

            var data = new SaveData();
            data.life.housing = ledger.ToSave();
            data.life.credit_grade = ledger.Credit.ToSave();
            LifeData loaded = RoundTrip(data).life;
            LifeSaveAssert.AreSame(data.life.housing, loaded.housing);
            LifeSaveAssert.AreSame(data.life.credit_grade, loaded.credit_grade);
            Assert.That(loaded.housing.notes, Is.EqualTo(new[] { (int)HousingNote.Nag }));
            var revived = new HousingLedger();
            revived.Restore(loaded.housing, loaded.credit_grade);
            LifeSaveAssert.AreSame(ledger.ToSave(), revived.ToSave());
            LifeSaveAssert.AreSame(ledger.Credit.ToSave(), revived.Credit.ToSave());
        }

        // 가족 칸(구현계획_가족 Task 4)과 주거의 배우자 보증금이 JSON을 거쳐도 같아요.
        // 새 직업의 배우자 번호(게시판 13)도 그대로 되살아나요.
        [TestCase(Career.Developer)]
        [TestCase(Career.Researcher)]
        [TestCase(Career.Civil)]
        public void FamilyThroughJson(Career career)
        {
            var family = new FamilyLedger();
            family.RollSlot(new FakeRandom(0.0, 0.0)); // 만남, 사내
            family.Marry(career, new FakeRandom());
            var housing = new HousingLedger();
            housing.MoveTo(HomeStage.Officetel, 20_000_000);
            housing.HoneymoonMove();
            var data = new SaveData();
            data.life.family = family.ToSave();
            data.life.housing = housing.ToSave();
            LifeData loaded = RoundTrip(data).life;
            LifeSaveAssert.AreSame(data.life.family, loaded.family);
            Assert.That(loaded.family.has_family && loaded.family.relation == (int)Relation.Married, Is.True);
            Assert.That(loaded.housing.spouse_deposit, Is.GreaterThan(0L));
            Assert.That(loaded.family.spouse, Is.EqualTo((int)CareerTable.Of(career).Spouse));
            var revived = new FamilyLedger();
            revived.Restore(loaded.family);
            LifeSaveAssert.AreSame(family.ToSave(), revived.ToSave());
        }

        private static void AssertFinanceRevives(WorkPlay play, FinanceSession finance, FinanceSaveData loaded)
        {
            var spare = new FakeRandom(0.9);
            FinanceSession revived = FinanceSession.Resume(play.School, spare, loaded);
            Assert.That(spare.Remaining, Is.EqualTo(1), "되살리기는 무작위를 뽑지 않아요");
            Assert.That(revived.Market.Value, Is.EqualTo(finance.Market.Value));
            Assert.That(revived.Market.Price(4), Is.EqualTo(finance.Market.Price(4)));
            Assert.That(revived.Deposit.Balance, Is.EqualTo(finance.Deposit.Balance));
            LifeSaveAssert.AreSame(finance.ToSave(), revived.ToSave());
        }

        private static void AssertSameWork(LifeData expected, LifeData actual)
        {
            LifeSaveAssert.AreSame(expected.work_start, actual.work_start);
            LifeSaveAssert.AreSame(expected.career, actual.career);
            LifeSaveAssert.AreSame(expected.work_life, actual.work_life);
            LifeSaveAssert.AreSame(expected.dev, actual.dev);
            LifeSaveAssert.AreSame(expected.pending_events, actual.pending_events);
        }

        private static void AssertWorkRevives(WorkPlay play, LifeData loaded)
        {
            var school = new SchoolLifeSession(TestData.Choices(), TestData.Schools(), play.Rules, new FakeRandom());
            school.Restore(play.School.ToSave());
            var spare = new FakeRandom(0.9);
            var work = new WorkSession(school, WorkStart.From(loaded.work_start), new LoanLedger(), spare);
            work.Restore(loaded.career, loaded.work_life, loaded.dev);
            work.Events.Restore(loaded.pending_events);
            Assert.That(spare.Remaining, Is.EqualTo(1), "되살리기는 무작위를 뽑지 않아요");
            Assert.That(work.ExamRun.Index, Is.EqualTo(1));
            Assert.That(work.Events.Active.Remaining, Is.EqualTo(3.5f));
            Assert.That(work.LastWeekendWork, Is.EqualTo(new DateTime(2026, 12, 12)));
            LifeSaveAssert.AreSame(play.Work.Events.ToSave(), work.Events.ToSave());
        }
    }
}
