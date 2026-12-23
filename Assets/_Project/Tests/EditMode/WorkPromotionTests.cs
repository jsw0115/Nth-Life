using System;
using NUnit.Framework;
using NthLife.Core;
using NthLife.DataModels;
using NthLife.Life;

namespace NthLife.Tests
{
    /// <summary>
    /// 직장 승진 시험·특급승진·독기·트랙·이동 수단 (구현계획_승진시험 Task 3, P2·P4~P7·P9·P11, 결정 149·230·361).
    /// 세션 만들기와 칸 진행은 뼈대 WorkSessionTests의 도우미를 써요.
    /// </summary>
    public sealed class WorkPromotionTests
    {
        private const double NeverSpecial = WorkSessionTests.NeverSpecial;
        private PrototypeRulesData _rules;

        [SetUp]
        public void SetUp() => _rules = TestData.Rules();

        private (SchoolLifeSession school, WorkSession work) Begun(int ability, WorkStart start) =>
            WorkSessionTests.BeginWork(_rules, ability, start);

        private static WorkStart Start(
            Career career = Career.Office, int firstYears = 4, Education education = Education.University) =>
            WorkSessionTests.Start(career, firstYears, "C", education);

        private static void Year(SchoolLifeSession school) => WorkSessionTests.Year(school, Place.Home);

        // 한 해를 지나 결산해요. 시험 해면 score로 시험을 봐요 (특급 주사위는 늘 떨어져요).
        private static YearEndReport SettleYear(SchoolLifeSession school, WorkSession work, int score = 0)
        {
            Year(school);
            if (work.ExamDue)
            {
                work.RecordExam(score, new FakeRandom(NeverSpecial));
            }

            return work.Settle();
        }

        // 첫 승진 4년의 3년째(특급 심사 해) 결산 대기까지 와요.
        private (SchoolLifeSession school, WorkSession work) AtSpecialYear(WorkStart start, int ability = 40)
        {
            var (school, work) = Begun(ability, start);
            SettleYear(school, work);
            SettleYear(school, work);
            Year(school);
            Assert.That(work.ExamDue, Is.True, "3년째는 특급 심사 해예요");
            return (school, work);
        }

        // 특급 심사 해에 장애 대응 25번으로 평판 100·실적 100을 만들어요 (평판 +50, 실적 +75). 상사 호감은 50.
        private WorkSession SpecialBoard(Education education)
        {
            var (_, work) = AtSpecialYear(Start(Career.Developer, 4, education));
            for (var i = 0; i < 25; i++)
            {
                work.HandleOutage();
            }

            Assert.That(work.Reputation, Is.EqualTo(100));
            Assert.That(work.Performance, Is.EqualTo(100));
            Assert.That(work.BossFavor, Is.EqualTo(50));
            return work;
        }

        // 실적 84·첫 승진 1년으로 3단계(시니어·과장)까지 올라요 (1 + 4년).
        private (SchoolLifeSession school, WorkSession work) AtSenior(Career career)
        {
            var (school, work) = Begun(84, Start(career, 1));
            for (var year = 0; year < 10 && work.Level < 3; year++)
            {
                Year(school);
                WorkSessionTests.SettleWithExam(work);
            }

            Assert.That(work.Level, Is.EqualTo(3));
            return (school, work);
        }

        // 해마다 [회사]로 실적 100, 시험 100을 넣어 그 트랙의 가장 높은 직급까지 올라요.
        private (SchoolLifeSession school, WorkSession work) ClimbToTop(WorkTrack track)
        {
            var (school, work) = Begun(100, Start(Career.Developer, 1));
            for (var year = 0; year < 40 && work.Level < work.TopLevel; year++)
            {
                WorkSessionTests.Year(school, Place.Work);
                WorkSessionTests.PassWholeYear(work);
                Answer(work, track);
                Assert.That(work.Settle().Promotion, Is.Not.EqualTo(PromotionOutcome.Missed), $"{year + 1}년째");
            }

            return (school, work);
        }

        // 결산 앞에 고를 것을 골라요: 트랙, 서버 증설(안 함, 구현계획_개발자특화 Q2 A), 시험 100점.
        private static void Answer(WorkSession work, WorkTrack track)
        {
            WorkSessionTests.ChooseCards(work, track);
            if (work.ExamDue)
            {
                work.RecordExam(100, new FakeRandom(NeverSpecial));
            }
        }

        [Test]
        public void ExamDueYears()
        {
            var (school, work) = Begun(40, Start());
            for (var year = 1; year <= 2; year++)
            {
                Assert.That(work.ExamDue, Is.False, $"{year}년째 결산 전");
                Year(school);
                Assert.That(work.ExamDue, Is.False, $"{year}년째");
                Assert.That(work.Preview().Score, Is.EqualTo(0.0), "심사가 없는 해는 점수 0");
                work.Settle();
            }

            Year(school);
            Assert.That(work.ExamDue, Is.True, "3년째(특급 해)");
            work.RecordExam(0, new FakeRandom(NeverSpecial));
            Assert.That(work.ExamTaken, Is.True);
            Assert.That(work.ExamDue, Is.False, "본 뒤에는 다시 볼 수 없어요");
            work.Settle();
            Assert.That(work.ExamTaken, Is.False, "결산하면 비워요");
            Assert.That(work.ExamScore, Is.EqualTo(0));
            Year(school);
            Assert.That(work.ExamDue, Is.True, "4년째(정규 해)");
        }

        [Test]
        public void RecordExamRules()
        {
            var (school, work) = Begun(40, Start());
            var random = new FakeRandom(NeverSpecial);
            Assert.Throws<InvalidOperationException>(() => work.RecordExam(50, random), "결산 전");
            Year(school);
            Assert.Throws<InvalidOperationException>(() => work.RecordExam(50, random), "1년째는 시험 해가 아니에요");

            var (_, due) = AtSpecialYear(Start());
            Assert.Throws<ArgumentOutOfRangeException>(() => due.RecordExam(-1, random));
            Assert.Throws<ArgumentOutOfRangeException>(() => due.RecordExam(101, random));
            Assert.Throws<ArgumentNullException>(() => due.RecordExam(50, null));
            Assert.That(due.ExamTaken, Is.False);
            due.RecordExam(50, random);
            Assert.That(due.ExamScore, Is.EqualTo(50));
            Assert.Throws<InvalidOperationException>(() => due.RecordExam(60, random), "한 해에 한 번만");
            Assert.That(due.ExamScore, Is.EqualTo(50));
        }

        [Test]
        public void SettleNeedsExam()
        {
            var (_, work) = AtSpecialYear(Start());
            Assert.Throws<InvalidOperationException>(() => work.Settle());
            Assert.That(work.YearEndPending, Is.True, "예외는 아무것도 바꾸지 않아요");
            Assert.That(work.TotalYears, Is.EqualTo(2));
            work.RecordExam(0, new FakeRandom(NeverSpecial));
            Assert.That(work.Settle().Promotion, Is.EqualTo(PromotionOutcome.NotYet));
        }

        // 4년째: 실적 80·평판 50·호감 50 → (320 + 100 + 100 + 시험×2) ÷ 10 (P4).
        [TestCase(50, PromotionOutcome.Missed, 62.0)]
        [TestCase(100, PromotionOutcome.Promoted, 72.0)]
        public void ExamScoreUsed(int exam, PromotionOutcome outcome, double score)
        {
            var (school, work) = AtSpecialYear(Start(), 74);
            work.RecordExam(0, new FakeRandom(NeverSpecial));
            work.Settle();
            Year(school);
            Assert.That(work.Performance, Is.EqualTo(80));
            work.RecordExam(exam, new FakeRandom(NeverSpecial));
            YearEndReport report = work.Preview();
            Assert.That(report.Promotion, Is.EqualTo(outcome));
            Assert.That(report.Score, Is.EqualTo(score));
            Assert.That(report.Special, Is.False);
        }

        [Test]
        public void SpecialPromotion()
        {
            WorkSession work = SpecialBoard(Education.University);
            work.RecordExam(100, new FakeRandom(0.29));
            YearEndReport preview = work.Preview();
            Assert.That(preview.Score, Is.EqualTo(90.0));
            Assert.That(preview.Promotion, Is.EqualTo(PromotionOutcome.Promoted));
            Assert.That(preview.Special, Is.True);
            Assert.That(preview.NewRank, Is.EqualTo("주니어"));
            YearEndReport report = work.Settle();
            Assert.That(report.Promotion, Is.EqualTo(PromotionOutcome.Promoted));
            Assert.That(report.Special, Is.True);
            Assert.That(work.Level, Is.EqualTo(2));
            Assert.That(work.YearsInRank, Is.EqualTo(0));

            WorkSession other = SpecialBoard(Education.University);
            other.RecordExam(100, new FakeRandom(0.30));
            Assert.That(other.Preview().Promotion, Is.EqualTo(PromotionOutcome.NotYet));
            Assert.That(other.Preview().Special, Is.False);
        }

        // 8-4 WU-02 첫 줄(구현계획_저장 Task 4a): 시험을 본 뒤 사건이 와서 점수가 90 아래로 내려가면 주사위를 이겼어도
        // 특급이 되지 않아요. 판정이 지금 점수로 SpecialPasses를 다시 봐서, 미리 보기·결산이 주사위 때의 점수와 어긋나지 않아요.
        [Test]
        public void NoEventsAfterExam()
        {
            WorkSession work = SpecialBoard(Education.University);
            work.RecordExam(100, new FakeRandom(0.29));
            Assert.That(work.Preview().Special, Is.True);
            work.FinishDeadline(false, LateSnack.None);
            YearEndReport preview = work.Preview();
            Assert.That(preview.Score, Is.LessThan(WorkRules.SpecialScore));
            Assert.That(preview.Promotion, Is.EqualTo(PromotionOutcome.NotYet));
            Assert.That(preview.Special, Is.False);
            YearEndReport report = work.Settle();
            Assert.That(report.Special, Is.False);
            Assert.That(work.Level, Is.EqualTo(1));
        }

        // 확률 대졸 30%·전문대 20%·고졸 15% (결정 149). 난수가 확률보다 작으면 붙어요.
        [TestCase(Education.HighSchool, 0.149, true)]
        [TestCase(Education.HighSchool, 0.15, false)]
        [TestCase(Education.JuniorCollege, 0.199, true)]
        [TestCase(Education.JuniorCollege, 0.20, false)]
        public void SpecialChanceByEducation(Education education, double roll, bool promoted)
        {
            WorkSession work = SpecialBoard(education);
            work.RecordExam(100, new FakeRandom(roll));
            YearEndReport report = work.Preview();
            Assert.That(report.Promotion, Is.EqualTo(promoted ? PromotionOutcome.Promoted : PromotionOutcome.NotYet));
            Assert.That(report.Special, Is.EqualTo(promoted));
        }

        [Test]
        public void NoRollBelowNinety()
        {
            WorkSession work = SpecialBoard(Education.University);
            var random = new FakeRandom(0.0);
            work.RecordExam(90, random);
            Assert.That(random.Remaining, Is.EqualTo(1), "90점이 안 되면 굴리지 않아요");
            YearEndReport report = work.Preview();
            Assert.That(report.Score, Is.EqualTo(88.0));
            Assert.That(report.Promotion, Is.EqualTo(PromotionOutcome.NotYet));
            Assert.That(report.Special, Is.False);
        }

        [Test]
        public void SpecialRollOnce()
        {
            WorkSession work = SpecialBoard(Education.University);
            var random = new FakeRandom(0.29, 0.29);
            work.RecordExam(100, random);
            YearEndReport first = work.Preview();
            YearEndReport second = work.Preview();
            YearEndReport settled = work.Settle();
            Assert.That(first.Promotion, Is.EqualTo(PromotionOutcome.Promoted));
            foreach (YearEndReport report in new[] { second, settled })
            {
                Assert.That(report.Promotion, Is.EqualTo(first.Promotion));
                Assert.That(report.Special, Is.EqualTo(first.Special));
                Assert.That(report.Score, Is.EqualTo(first.Score));
            }

            Assert.That(random.Remaining, Is.EqualTo(1), "주사위는 RecordExam에서 한 번만");
        }

        [Test]
        public void SpecialMissIsNotMiss()
        {
            WorkSession work = SpecialBoard(Education.University);
            work.RecordExam(100, new FakeRandom(0.30));
            Assert.That(work.YearsInRank, Is.EqualTo(2));
            Assert.That(work.Settle().Promotion, Is.EqualTo(PromotionOutcome.NotYet));
            Assert.That(work.Grit, Is.False, "특급 해 NotYet에는 독기가 없어요");
            Assert.That(work.MissStreak, Is.EqualTo(0));
            Assert.That(work.Level, Is.EqualTo(1));
            Assert.That(work.YearsInRank, Is.EqualTo(3));
        }

        // Q1 A (결정 361): 누락 다음 결산 때 그해 실적 × 1.2(100에서 자름)를 승진 점수와 성과급에 써요.
        [Test]
        public void GritLastsOneReview()
        {
            var (school, work) = Begun(58, Start(firstYears: 1));
            Year(school);
            Assert.That(work.Preview().Grit, Is.False);
            work.RecordExam(0, new FakeRandom(NeverSpecial));
            Assert.That(work.Settle().Promotion, Is.EqualTo(PromotionOutcome.Missed));
            Assert.That(work.Grit, Is.True);
            Assert.That(work.MissStreak, Is.EqualTo(1));

            Year(school);
            Assert.That(work.Performance, Is.EqualTo(60));
            work.RecordExam(50, new FakeRandom(NeverSpecial));
            YearEndReport report = work.Preview();
            Assert.That(report.Grit, Is.True);
            Assert.That(report.Bonus, Is.EqualTo(WorkRules.Bonus(work.MonthlyPay, 72)));
            Assert.That(report.Bonus, Is.EqualTo(600000));
            Assert.That(report.Score, Is.EqualTo(58.8), "(72×4 + 100 + 100 + 100) ÷ 10");
            Assert.That(work.Settle().Promotion, Is.EqualTo(PromotionOutcome.Missed));
            Assert.That(work.Grit, Is.True, "또 누락하면 다시 켜져요");
            Assert.That(work.MissStreak, Is.EqualTo(2));

            var (school2, passing) = Begun(80, Start(firstYears: 1));
            SettleYear(school2, passing);
            Assert.That(passing.Grit, Is.True);
            Year(school2);
            passing.RecordExam(60, new FakeRandom(NeverSpecial));
            YearEndReport pass = passing.Preview();
            Assert.That(pass.Score, Is.EqualTo(71.2), "실적 82 → 98. 독기가 없으면 64.8로 누락이에요");
            Assert.That(passing.Settle().Promotion, Is.EqualTo(PromotionOutcome.Promoted));
            Assert.That(passing.Grit, Is.False, "합격하면 꺼져요");
            Assert.That(passing.MissStreak, Is.EqualTo(0));
        }

        [Test]
        public void TrackPendingAtSenior()
        {
            var (school, work) = AtSenior(Career.Developer);
            Assert.That(work.TrackPending, Is.True);
            Assert.That(work.Track, Is.EqualTo(WorkTrack.None));
            Year(school);
            Assert.Throws<InvalidOperationException>(() => work.Settle(), "트랙을 고르기 전에는 결산하지 않아요");
            work.ChooseTrack(WorkTrack.Tech);
            Assert.DoesNotThrow(() => work.Settle());

            var (_, office) = AtSenior(Career.Office);
            Assert.That(office.TrackPending, Is.False, "회사원은 트랙이 없어요");
            Assert.That(office.Track, Is.EqualTo(WorkTrack.None));
        }

        [Test]
        public void TrackFixedOnce()
        {
            var (_, junior) = Begun(40, Start(Career.Developer));
            Assert.Throws<InvalidOperationException>(() => junior.ChooseTrack(WorkTrack.Tech), "시니어 전");

            var (_, work) = AtSenior(Career.Developer);
            Assert.Throws<ArgumentException>(() => work.ChooseTrack(WorkTrack.None));
            Assert.That(work.TopLevel, Is.EqualTo(5));
            work.ChooseTrack(WorkTrack.Management);
            Assert.That(work.Track, Is.EqualTo(WorkTrack.Management));
            Assert.That(work.TrackPending, Is.False);
            Assert.That(work.TopLevel, Is.EqualTo(6));
            Assert.Throws<InvalidOperationException>(() => work.ChooseTrack(WorkTrack.Tech), "한 번 고르면 고정");
            Assert.That(work.Track, Is.EqualTo(WorkTrack.Management));
        }

        // 기본 월급 2,000,000원 × 3.0 = 6,000,000원 (P7: 대표·CTO 3.0).
        [TestCase(WorkTrack.Management, 6, "대표")]
        [TestCase(WorkTrack.Tech, 5, "CTO")]
        public void ManagementReachesCeo(WorkTrack track, int top, string rank)
        {
            var (school, work) = ClimbToTop(track);
            Assert.That(work.Level, Is.EqualTo(top));
            Assert.That(work.RankName, Is.EqualTo(rank));
            Assert.That(work.MonthlyPay, Is.EqualTo((int)Math.Round(WorkSessionTests.Basic * 3.0)));
            Year(school);
            Assert.That(work.ExamDue, Is.False, "가장 높은 직급은 시험이 없어요");
            YearEndReport report = work.Settle();
            Assert.That(report.Promotion, Is.EqualTo(PromotionOutcome.Top));
            Assert.That(report.Score, Is.EqualTo(0.0));
        }

        [Test]
        public void CommuteFollowsLevel()
        {
            var (school, work) = Begun(84, Start(firstYears: 1));
            Assert.That(work.Commute, Is.EqualTo(Commute.Walk));
            Assert.That(work.CompanyGrade, Is.EqualTo("C"));
            Year(school);
            Assert.That(WorkSessionTests.SettleWithExam(work).Promotion, Is.EqualTo(PromotionOutcome.Promoted));
            Assert.That(work.Commute, Is.EqualTo(Commute.Bus));
        }
    }
}
