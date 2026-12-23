using System.Collections.Generic;
using System.Linq;
using NthLife.DataModels;
using NthLife.Life;
using NUnit.Framework;

namespace NthLife.Tests
{
    // 면접관이 묻는 살아온 기록이에요 (게시판 10).
    public sealed partial class StageRoundTripTests
    {
        [Test]
        public void RecordReadsTheLife()
        {
            Stage stage = OneTimePrep();
            LifeRecord record = stage.Job.Record();
            Assert.That(record.Major, Is.EqualTo(stage.University.Major.name));
            Assert.That(record.InternDone, Is.True);
            Assert.That(record.Leave, Is.Null);
            IGrouping<string, SlotRecord> most = stage.School.History
                .Where(slot => slot.SlotIndex < stage.School.UniversityEndSlot)
                .GroupBy(slot => slot.Label).OrderByDescending(group => group.Count()).First();
            Assert.That((record.Activity, record.ActivityCount), Is.EqualTo((most.Key, most.Count())));
            Assert.That(JobStage().Job.Record().Major, Is.Null, "고졸은 전공이 없어요");
        }

        // 쉬기·강제 휴식·입원은 활동이 아니고, 취준 칸과 한 번뿐인 활동은 세지 않아요.
        [Test]
        public void RestIsNotAnActivity()
        {
            Stage cut = JobStage();
            SchoolSaveData school = cut.School.ToSave();
            string rest = System.Array.Find(TestData.Choices().choices, c => c.id == JobPrepRules.RestId).title;
            string[] labels = { rest, rest, rest, "강제 휴식", "강제 휴식", "입원", "입원", "독서", "대회 출전" };
            school.history = labels.Select((l, i) => new SlotRecordSaveData { slot_index = i, label = l }).ToList();
            Assert.That(ActivityAfter(cut, school), Is.Null, "두 번 이상 고른 활동이 없어요");
            school.history[8].label = "독서";
            school.history.Add(new SlotRecordSaveData { slot_index = cut.School.UniversityEndSlot, label = "자격증 공부" });
            school.history.Add(new SlotRecordSaveData { slot_index = 20, label = "자격증 공부" });
            school.history.Add(new SlotRecordSaveData { slot_index = 21, label = "자격증 공부" });
            Assert.That(ActivityAfter(cut, school), Is.EqualTo("독서"));
        }

        private static string ActivityAfter(Stage cut, SchoolSaveData school)
        {
            Stage revived = Blank(cut.Table);
            revived.School.Restore(school);
            return revived.Job.Record().Activity;
        }

        [TestCase(LeaveKind.WorkingHoliday, "워킹홀리데이")]
        [TestCase(LeaveKind.PartTimeYear, "알바 1년")]
        public void LeaveKindIsRememberedForTheInterview(LeaveKind kind, string name)
        {
            Stage cut = Enrolled(table: JobTable());
            cut.University.TakeLeave(kind);
            Assert.That(cut.Job.Record().Leave, Is.EqualTo(name));
            Stage revived = Revive(cut);
            Assert.That(revived.Job.Record().Leave, Is.EqualTo(name));
            AssertSameStage(cut, revived);
        }

        [Test]
        public void MilitaryLeaveIsNotAsked()
        {
            Stage stage = Enrolled(gender: "male", table: JobTable());
            stage.University.TakeLeave(LeaveKind.Military);
            Assert.That(stage.Job.Record().Leave, Is.Null);
        }

        // 옛 세이브에는 휴학 종류가 없어서 그냥 "휴학"이라고 물어요. 이상한 값이 있어도 판을 버리지 않아요 (S9).
        [Test]
        public void OldSaveWithoutLeaveKindsAsksAboutTheLeave()
        {
            Stage cut = Enrolled(table: JobTable());
            cut.University.TakeLeave(LeaveKind.WorkingHoliday);
            foreach (List<int> kinds in new[] { null, new List<int>(), new List<int> { 99 } })
            {
                UniversitySaveData data = cut.University.ToSave();
                data.leave_kinds = kinds;
                Assert.That(LeaveAfter(cut, data), Is.EqualTo("휴학"));
            }
        }

        // 종류가 없는 옛 세이브라도 병역은 휴학으로 묻지 않아요. 하나가 더 있으면 그 휴학을 물어요 (게시판 10).
        [TestCase(1, null)]
        [TestCase(2, "휴학")]
        public void OldSaveDoesNotAskAboutTheMilitaryLeave(int leaveCount, string asked)
        {
            Stage cut = Enrolled(gender: "male", table: JobTable());
            cut.University.TakeLeave(LeaveKind.Military);
            UniversitySaveData data = cut.University.ToSave();
            data.leave_kinds = null;
            data.leave_count = leaveCount;
            Assert.That(LeaveAfter(cut, data), Is.EqualTo(asked));
        }

        private static string LeaveAfter(Stage cut, UniversitySaveData data)
        {
            Stage revived = Blank(cut.Table);
            revived.School.Restore(cut.School.ToSave());
            revived.Admission.Restore(cut.Admission.ToSave());
            revived.University.Restore(data);
            return revived.Job.Record().Leave;
        }

        [TestCase(Career.Office)]
        [TestCase(Career.Developer)]
        public void InterviewStartsWithMyRecord(Career career)
        {
            Stage stage = JobStage(graduate: true);
            ReachSeason(stage, career);
            JobApplication app = stage.Job.Apply("C");
            if (career == Career.Developer)
            {
                AnswerQuiz(app.CodingTest, null, -1, false);
                stage.Job.FinishCodingTest();
                stage.Job.StartInterview();
            }

            Assert.That(app.Interview.Items[0].QuestionId, Does.StartWith("record_"));
            Assert.That(app.Interview.Items.Count, Is.EqualTo(HiringRules.InterviewQuestions("C") + 1));
            Assert.That(app.Interview.Items.Count(i => i.IsStyle), Is.EqualTo(2), "은행의 성향 문항도 그대로 있어요");
            AnswerQuiz(app.Interview, app.Company.Style, 2, true);
            Stage revived = Revive(stage);
            Assert.That(revived.Job.Current.Interview.Tally.StyleMatch, Is.EqualTo(1));
            AssertSameStage(stage, revived);
        }
    }
}
