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
    /// 취준 해(진학 안 함, 개발자 진로)나 대학 입학 직후의 판을 만들어 줘요. 인턴·장소 테스트가 함께 써요.
    /// 고르는 칸의 보기는 학교 난수로 정해요: 굴림 값이 크면(0.99) 놀기 계열의 맨 뒤 보기인 인턴이 뽑혀요.
    /// </summary>
    internal sealed class JobPrepFixture
    {
        private sealed class RollRandom : IRandom
        {
            public double Roll { get; set; } = 0.5;

            public double NextDouble() => Roll;

            public int Next(int maxExclusive) => 0;
        }

        private readonly RollRandom _random = new RollRandom();

        public PrototypeRulesData Rules { get; private set; }

        public SchoolLifeSession School { get; private set; }

        public JobSearchSession Job { get; private set; }

        /// <summary>다음 보기 뽑기의 굴림 값. 0.99면 인턴이 보기에 나와요.</summary>
        public double DrawRoll
        {
            get => _random.Roll;
            set => _random.Roll = value;
        }

        /// <summary>고교를 마치고 진학 안 함으로 취준 해를 시작한 판.</summary>
        public static JobPrepFixture Start()
        {
            JobPrepFixture fixture = HighSchool();
            AdmissionSession admission = fixture.Admit();
            admission.SkipCollege();
            UniversityTable table = TestData.Universities();
            var university = new UniversitySession(fixture.School, admission, table, new FakeRandom());
            fixture.Job = new JobSearchSession(
                fixture.School, admission, university, TestData.Bank(), new FakeRandom());
            fixture.Job.Begin();
            fixture.Job.ChooseCareer(Career.Developer);
            return fixture;
        }

        /// <summary>고교를 마치고 대학(또는 전문대)에 입학해 첫 학기를 앞둔 판 (UniversitySession.Begin까지).</summary>
        public static JobPrepFixture StartUniversity(bool junior)
        {
            JobPrepFixture fixture = HighSchool();
            AdmissionSession admission = fixture.Admit();
            if (junior)
            {
                Assert.That(admission.ApplyJuniorCollege().Admitted, Is.True);
            }
            else
            {
                MajorOption option = admission.MajorOptions()[0];
                Assert.That(admission.Apply(option.Universities[0].id, option.Major.id).Admitted, Is.True);
            }

            new UniversitySession(fixture.School, admission, TestData.Universities(), new FakeRandom()).Begin();
            return fixture;
        }

        private static JobPrepFixture HighSchool()
        {
            var fixture = new JobPrepFixture { Rules = TestData.Rules() };
            fixture.School = new SchoolLifeSession(Table(), TestData.Schools(), fixture.Rules, fixture._random);
            fixture.School.Start(4, "male", TestData.GeneralHigh);
            for (var i = 0; i < fixture.Rules.years * fixture.Rules.slots_per_year; i++)
            {
                fixture.School.Choose(fixture.School.BeginSlot().Affordable[0]);
            }

            return fixture;
        }

        private AdmissionSession Admit()
        {
            var admission = new AdmissionSession(School, TestData.Schools(), TestData.Universities(),
                new FakeRandom(0.0), new PlayRandom());
            admission.ChooseTrack("science");
            admission.ContinueToPath();
            return admission;
        }

        // 고교·대학 보기(모두 같은 효과)에 실제 취준 보기를 더한 표예요 (JobSearchSessionTests와 같은 방식).
        private static ChoiceTable Table()
        {
            ChoiceTable table = TestTables.Uniform(0, new GaugeValues { stamina = 5, mental = 5, health = 5 });
            var all = new List<ChoiceData>(table.choices);
            all.AddRange(Array.FindAll(TestData.Choices().choices, choice => choice.stage == "jobprep"));
            table.choices = all.ToArray();
            return table;
        }
    }

    /// <summary>
    /// 취준 마을 장소와 회사 근무 (취업 구현 계획 Task 7, R5): 학교 버튼이 일하는 곳이 되고, 인턴 칸은 날마다 지나요.
    /// </summary>
    public sealed class WorkPlaceTests
    {
        private JobPrepFixture _fixture;
        private TownLoop _loop;

        [SetUp]
        public void SetUp()
        {
            _fixture = JobPrepFixture.Start();
            _loop = new TownLoop(_fixture.School, _fixture.Rules, new FakeRandom());
        }

        // 고르는 칸에서 인턴을 골라 시작해요 (도착까지).
        private void StartInternChoice()
        {
            _fixture.DrawRoll = 0.99;
            Assert.That(_loop.Begin(), Is.EqualTo(SlotKind.Choice));
            ChoiceData intern = _loop.Slot.Affordable.Find(choice => choice.id == JobPrepRules.InternId);
            Assert.That(intern, Is.Not.Null, "인턴이 보기에 나와요");
            _loop.StartChosen(intern);
            _loop.Arrive();
        }

        // 고르는 칸을 아무 보기로 끝내요.
        private void FinishChoiceSlot()
        {
            _loop.Begin();
            _loop.StartChosen(_loop.Slot.Affordable[0]);
            _loop.Arrive();
            _loop.Speed = 4f;
            RunToEnd();
            _loop.Speed = 1f;
        }

        private void RunToEnd()
        {
            for (var i = 0; i < 100000; i++)
            {
                if (_loop.TickDay())
                {
                    return;
                }
            }

            Assert.Fail("칸이 끝나지 않았어요");
        }

        [Test]
        public void SchoolButtonIsWorkInJobPrep()
        {
            Assert.That(_fixture.School.Stage, Is.EqualTo("jobprep"));
            Assert.That(_loop.Tap(Place.School), Is.True);
            Assert.That(_loop.Place, Is.EqualTo(Place.Work));
        }

        [Test]
        public void SchoolButtonStaysSchoolOutsideJobPrep()
        {
            PrototypeRulesData rules = TestData.RulesWithoutStartMoney();
            var school = new SchoolLifeSession(TestData.Choices(), TestData.Schools(), rules, new FakeRandom());
            school.Start(2, "male", TestData.GeneralHigh);
            var loop = new TownLoop(school, rules);
            Assert.That(loop.Tap(Place.School), Is.True);
            Assert.That(loop.Place, Is.EqualTo(Place.School));
        }

        [Test]
        public void EmptyPlaceIsClosedInJobPrep()
        {
            Assert.That(_loop.IsClosed(Place.Playground), Is.True);
            Assert.That(_loop.ClosedForStage(Place.Playground), Is.True);
            Assert.That(_loop.CanDo(Place.Playground), Is.False);
            Assert.That(_loop.Tap(Place.Playground), Is.False);
            Assert.That(_loop.Place, Is.EqualTo(Place.Home));
            Assert.That(_loop.IsClosed(Place.Home), Is.False, "집은 늘 열려 있어요");
        }

        [Test]
        public void PlaygroundIsOpenOutsideJobPrep()
        {
            PrototypeRulesData rules = TestData.RulesWithoutStartMoney();
            var school = new SchoolLifeSession(TestData.Choices(), TestData.Schools(), rules, new FakeRandom());
            school.Start(2, "male", TestData.GeneralHigh);
            var loop = new TownLoop(school, rules);
            Assert.That(loop.IsClosed(Place.Playground), Is.False);
            Assert.That(loop.ClosedForStage(Place.Playground), Is.False);
            Assert.That(loop.CanDo(Place.Playground), Is.True);
        }

        [Test]
        public void InternNotClosedInSummer()
        {
            FinishChoiceSlot();
            Assert.That(_fixture.School.IsVacation(_fixture.School.SlotsDone), Is.True, "여름방학 칸이에요");
            Assert.That(_loop.IsClosed(Place.School), Is.False, "회사는 방학이 없어요");
            Assert.That(_loop.CanDo(Place.School), Is.True);
            Assert.That(_loop.Tap(Place.School), Is.True);
            _loop.Begin();
            _loop.Arrive();
            Assert.That(_loop.Place, Is.EqualTo(Place.Work), "방학에도 회사에 있어요");
            RunToEnd();
            Assert.That(_fixture.Job.InternDone, Is.True);
            Assert.That(_loop.CanDo(Place.School), Is.False, "인턴은 한 번만 해요");
        }

        [Test]
        public void WorkBubblesAppearInSummerToo()
        {
            FinishChoiceSlot();
            _loop.Tap(Place.School);
            _loop.Begin();
            _loop.Arrive();
            Assert.That(_fixture.School.IsVacation(_fixture.School.SlotsDone), Is.True);
            _loop.TickDay();
            Assert.That(_loop.Bubble, Is.Not.Null);
        }

        [Test]
        public void InternSlotPassesAllDays()
        {
            StartInternChoice();
            Assert.That(_loop.Place, Is.EqualTo(Place.Work));
            int days = _loop.DaysInSlot;
            var passed = new List<int>();
            _loop.DayPassed += passed.Add;
            for (var tick = 0; tick < days - 1; tick++)
            {
                Assert.That(_loop.TickDay(), Is.False);
                Assert.That(_fixture.Job.InternDone, Is.False, "칸이 끝나기 전에는 인턴을 한 것이 아니에요");
            }

            Assert.That(_loop.TickDay(), Is.True);
            Assert.That(passed.Count, Is.EqualTo(days));
            for (var day = 0; day < days; day++)
            {
                Assert.That(passed[day], Is.EqualTo(day), "하루도 건너뛰지 않아요");
            }

            Assert.That(_fixture.Job.InternDone, Is.True);
        }

        // 칸이 끝날 때까지 하루씩 흘리며 말풍선이 한 번이라도 떴는지 돌려줘요.
        private bool RunToEndSeeingBubble()
        {
            bool seen = false;
            for (var i = 0; i < 100000; i++)
            {
                bool done = _loop.TickDay();
                seen |= _loop.Bubble != null;
                if (done)
                {
                    return seen;
                }
            }

            Assert.Fail("칸이 끝나지 않았어요");
            return seen;
        }

        [Test]
        public void SlotAfterTheInternGoesHomeWithoutBubbles()
        {
            StartInternChoice();
            RunToEnd();
            Assert.That(_fixture.Job.InternDone, Is.True);
            Assert.That(_loop.Begin(), Is.EqualTo(SlotKind.Place));
            Assert.That(_loop.Place, Is.EqualTo(Place.Home), "할 일이 없는 회사에는 있지 않아요");
            _loop.Arrive();
            Assert.That(RunToEndSeeingBubble(), Is.False, "회사 밖에서는 말풍선이 없어요");
        }

        [Test]
        public void WorkIsNeverEnteredAgainAfterTheIntern()
        {
            StartInternChoice();
            RunToEnd();
            Assert.That(_loop.Tap(Place.School), Is.False);
            Assert.That(_loop.Queued, Is.Null);
            _loop.Begin();
            Assert.That(_loop.Place, Is.EqualTo(Place.Home));
            _loop.Arrive();
            Assert.That(_loop.Tap(Place.School), Is.False, "진행 중에도 예약할 수 없어요");
            Assert.That(_loop.Queued, Is.Null);
        }

        private static readonly string[] s_workIds =
        {
            "choice_work_rest_at_home", "choice_work_overtime", "choice_work_study_coding",
            "choice_work_study_language", "choice_work_side_job",
            "choice_work_hobby_exercise", "choice_work_hobby_instrument", "choice_work_hobby_reading",
            "choice_work_study_technical",
            "choice_work_study_refactor", "choice_work_side_job_blog", "choice_work_side_job_app",
            "choice_work_study_math", "choice_work_study_art",
        };

        private static readonly string[] s_hobbyIds =
        {
            "choice_work_hobby_exercise", "choice_work_hobby_instrument", "choice_work_hobby_reading",
        };

        private static ChoiceData[] WorkChoices() =>
            Array.FindAll(TestData.Choices().choices, choice => choice.stage == "work");

        private static ChoiceData WorkChoice(string id) => Array.Find(WorkChoices(), choice => choice.id == id);

        [Test]
        public void WorkChoicesLoad()
        {
            ChoiceData[] work = WorkChoices();
            Assert.That(work.Length, Is.EqualTo(14), "뼈대 5개 + 취미 3개 + 기술 공부 1 + 개발자 3 + 연구원·공방 공부 2 (게시판 13)");
            var ids = new List<string>();
            foreach (ChoiceData choice in work)
            {
                ids.Add(choice.id);
            }

            Assert.That(ids, Is.EquivalentTo(s_workIds));
        }

        [Test]
        public void TechnicalStudyLoads()
        {
            Assert.That(WorkChoices().Length, Is.EqualTo(14), "앞의 12개 + 연구원·공방 공부 (게시판 13)");
            ChoiceData study = WorkChoice("choice_work_study_technical");
            Assert.That(study, Is.Not.Null);
            Assert.That(study.effects.technical, Is.EqualTo(2));
            Assert.That(study.cost.money, Is.EqualTo(0));
            Assert.That(Places.Of(study), Is.EqualTo(Place.HomeStudy));
        }

        [Test]
        public void HobbyChoicesLoad()
        {
            Assert.That(WorkChoices().Length, Is.EqualTo(14), "앞의 12개 + 연구원·공방 공부 (게시판 13)");
            foreach (string id in s_hobbyIds)
            {
                Assert.That(WorkChoice(id), Is.Not.Null, id);
            }
        }

        [Test]
        public void HobbyChoiceValues()
        {
            foreach (string id in s_hobbyIds)
            {
                ChoiceData hobby = WorkChoice(id);
                Assert.That(hobby.effects.mental, Is.EqualTo(8), id);
                Assert.That(hobby.cost.money, Is.EqualTo(0), id);
            }

            Assert.That(WorkChoice("choice_work_hobby_exercise").effects.health, Is.EqualTo(1));
            Assert.That(WorkChoice("choice_work_hobby_instrument").effects.art, Is.EqualTo(1));
            Assert.That(WorkChoice("choice_work_hobby_reading").effects.language, Is.EqualTo(1));
        }

        [Test]
        public void HobbyChoicePlace()
        {
            foreach (string id in s_hobbyIds)
            {
                Assert.That(Places.Of(WorkChoice(id)), Is.EqualTo(Place.Playground), id);
            }
        }

        [Test]
        public void WorkChoiceValues()
        {
            ChoiceData rest = WorkChoice("choice_work_rest_at_home");
            Assert.That(rest.effects.stamina, Is.EqualTo(15));
            Assert.That(rest.effects.health, Is.EqualTo(3));
            ChoiceData overtime = WorkChoice("choice_work_overtime");
            Assert.That(overtime.effects.mental, Is.EqualTo(-5));
            Assert.That(overtime.cost.money, Is.EqualTo(0));
            Assert.That(WorkChoice("choice_work_study_coding").effects.coding, Is.EqualTo(2));
            Assert.That(WorkChoice("choice_work_study_language").effects.language, Is.EqualTo(2));
            ChoiceData side = WorkChoice("choice_work_side_job");
            Assert.That(side.effects.coding, Is.EqualTo(1));
            Assert.That(side.effects.stamina, Is.EqualTo(-5));
            Assert.That(side.earn_money, Is.EqualTo(500_000));
            foreach (ChoiceData choice in WorkChoices())
            {
                Assert.That(choice.conditions.min_age, Is.EqualTo(19), choice.id);
                Assert.That(choice.conditions.max_age, Is.EqualTo(60), choice.id);
            }
        }

        [Test]
        public void WorkChoicePlaces()
        {
            Assert.That(Places.Of(WorkChoice("choice_work_rest_at_home")), Is.EqualTo(Place.Home));
            Assert.That(Places.Of(WorkChoice("choice_work_overtime")), Is.EqualTo(Place.Work));
            Assert.That(Places.Of(WorkChoice("choice_work_study_coding")), Is.EqualTo(Place.HomeStudy));
            Assert.That(Places.Of(WorkChoice("choice_work_study_language")), Is.EqualTo(Place.HomeStudy));
            Assert.That(Places.Of(WorkChoice("choice_work_side_job")), Is.EqualTo(Place.Academy));
        }

        [Test]
        public void DevChoiceValues()
        {
            ChoiceData refactor = WorkChoice("choice_work_study_refactor");
            ChoiceData blog = WorkChoice("choice_work_side_job_blog");
            ChoiceData app = WorkChoice("choice_work_side_job_app");
            Assert.That(blog.earn_money, Is.EqualTo(100_000));
            foreach (ChoiceData choice in new[] { refactor, blog, app })
            {
                Assert.That(choice.cost.money, Is.EqualTo(0), choice.id);
            }

            foreach (ChoiceData choice in new[] { refactor, app })
            {
                GaugeValues e = choice.effects;
                int sum = e.language + e.math_science + e.coding + e.art + e.technical + e.sports
                    + e.stamina + e.mental + e.health + e.highest_ability;
                Assert.That(sum, Is.EqualTo(0), choice.id);
            }
        }

        [Test]
        public void DevChoicePlaces()
        {
            Assert.That(Places.Of(WorkChoice("choice_work_study_refactor")), Is.EqualTo(Place.HomeStudy));
            Assert.That(Places.Of(WorkChoice("choice_work_side_job_blog")), Is.EqualTo(Place.Academy));
            Assert.That(Places.Of(WorkChoice("choice_work_side_job_app")), Is.EqualTo(Place.Academy));
        }

        [Test]
        public void WorkStageSchoolButtonIsWork()
        {
            Assert.That(Places.InStage(Place.School, "work"), Is.EqualTo(Place.Work));
            Assert.That(Places.InStage(Place.Home, "work"), Is.EqualTo(Place.Home));
        }

        [Test]
        public void WorkOutings()
        {
            List<ChoiceData> drafts = Outings.Drafts("work");
            Assert.That(drafts.Count, Is.EqualTo(4));
            Assert.That(drafts.ConvertAll(d => d.id.StartsWith("choice_work_outing_")), Is.All.True);
            Assert.That(drafts.ConvertAll(d => d.effects.mental), Is.All.EqualTo(15));
            Assert.That(drafts.ConvertAll(d => d.cost.money), Is.EqualTo(new List<int> { 50000, 20000, 15000, 10000 }));
            Assert.That(drafts.ConvertAll(d => Places.Of(d)), Is.All.EqualTo(Place.Outing));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void UniversityKeepsSchoolAndPlaygroundOpen(bool junior)
        {
            JobPrepFixture fixture = JobPrepFixture.StartUniversity(junior);
            Assert.That(fixture.School.Stage, Is.EqualTo("university"));
            Assert.That(fixture.School.IsVacation(fixture.School.SlotsDone), Is.False);
            var loop = new TownLoop(fixture.School, fixture.Rules, new FakeRandom());
            Assert.That(loop.IsClosed(Place.School), Is.False);
            Assert.That(loop.IsClosed(Place.Playground), Is.False);
            Assert.That(loop.Tap(Place.School), Is.True);
            Assert.That(loop.Place, Is.EqualTo(Place.School), "대학에서는 학교 버튼이 학교예요");
        }

        [Test]
        public void ABigFrameAtFourTimesSpeedStillPassesEveryInternDay()
        {
            StartInternChoice();
            _loop.Speed = 4f;
            int days = _loop.DaysInSlot;
            int count = 0;
            _loop.DayPassed += _ => count++;
            RunToEnd();
            Assert.That(count, Is.EqualTo(days));
        }
    }
}
