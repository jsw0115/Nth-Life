using System.IO;
using System.Linq;
using NUnit.Framework;
using NthLife.DataModels;
using NthLife.Life;

namespace NthLife.Tests
{
    /// <summary>
    /// 문제 은행 로더 (구현 계획 Task 4, R13). 문제 은행 JSON 5개를 읽고 검사해요.
    /// </summary>
    public sealed class QuizBankTests
    {
        private static readonly string[] s_files =
        {
            "exam_developer", "exam_office", "job_developer", "job_office", "company_interview", "style_interview",
            "suneung_korean", "suneung_math", "suneung_english", "suneung_inquiry",
            "exam_researcher", "job_researcher", "exam_civil", "job_civil",
            "major_engineering", "major_science", "major_humanities", "major_arts",
        };

        [Test]
        public void LoadsFiveBanks()
        {
            QuizBank bank = TestData.Bank();
            Assert.That(bank.Validate(), Is.Null);
            Assert.That(bank.Coding("hard").Count, Is.EqualTo(60));
            Assert.That(bank.Knowledge(Career.Developer, "easy").Count, Is.EqualTo(10));
            Assert.That(bank.CompanySpecific("S").Count, Is.EqualTo(3));
            Assert.That(bank.Style(Career.Office).Any(q => q.career == "any"), Is.True);
        }

        // 학과 면접 묶음은 전공마다 따로예요. 전문대는 전공이 없어서 모든 분야를 섞어요 (결정 731).
        [Test]
        public void MajorBanks()
        {
            QuizBank bank = TestData.Bank();
            foreach (string difficulty in new[] { "easy", "normal", "hard" })
            {
                Assert.That(bank.Major("major_engineering", difficulty).Count, Is.EqualTo(10));
                Assert.That(bank.Major(null, difficulty).Count, Is.EqualTo(40));
            }

            Assert.That(bank.Major("major_natural_science", "easy").All(q => q.id.StartsWith("IU-SCI-E")), Is.True);
            Assert.That(bank.Major("major_humanities", "hard").All(q => q.id.StartsWith("IU-HUM-H")), Is.True);
        }

        [Test]
        public void ValidateChecksMajorBanks()
        {
            QuizBank bank = TestData.Bank();
            QuizBankData few = TestData.QuizBank("major_arts");
            few.questions = few.questions.Where(q => q.difficulty != "hard").ToArray();
            bank.AddMajor("major_arts", few);
            Assert.That(bank.Validate(), Does.Contain("학과 면접 hard"));
            QuizBankData broken = TestData.QuizBank("major_arts");
            broken.questions[0].options = new[] { "가", "나" };
            bank.AddMajor("major_arts", broken);
            Assert.That(bank.Validate(), Does.Contain(broken.questions[0].id));
        }

        [Test]
        public void StyleListsOwnCareerAndAnyOnly()
        {
            QuizBank bank = TestData.Bank();
            Assert.That(bank.Style(Career.Developer).All(q => q.career == "developer" || q.career == "any"));
            Assert.That(bank.Style(Career.Developer).Count, Is.EqualTo(21));
            Assert.That(bank.Style(Career.Office).Count, Is.EqualTo(20));
        }

        [Test]
        public void KnowledgeUsesCareerBank()
        {
            QuizBank bank = TestData.Bank();
            Assert.That(bank.Knowledge(Career.Office, "hard").All(q => q.id.StartsWith("JI-OFF-H")));
            Assert.That(bank.Knowledge(Career.Developer, "hard").All(q => q.id.StartsWith("JI-DEV-H")));
        }

        [Test]
        public void ValidateReportsWrongOptionCount()
        {
            QuizBankData broken = TestData.QuizBank("job_developer");
            broken.questions[0].options = new[] { "가", "나" };
            QuizBank bank = new QuizBank(
                TestData.QuizBank("exam_developer"), broken, TestData.QuizBank("job_office"),
                TestData.QuizBank("company_interview"), TestData.QuizBank("style_interview"),
                TestData.QuizBank("exam_office"));
            Assert.That(bank.Validate(), Does.Contain(broken.questions[0].id));
        }

        [Test]
        public void ValidateReportsTooFewQuestions()
        {
            QuizBankData small = TestData.QuizBank("exam_developer");
            small.questions = small.questions.Take(5).ToArray();
            QuizBank bank = new QuizBank(
                small, TestData.QuizBank("job_developer"), TestData.QuizBank("job_office"),
                TestData.QuizBank("company_interview"), TestData.QuizBank("style_interview"),
                TestData.QuizBank("exam_office"));
            Assert.That(bank.Validate(), Is.Not.Null);
        }

        [Test]
        public void ValidateReportsStyleWithoutCompanyStyle()
        {
            QuizBankData style = TestData.QuizBank("style_interview");
            style.questions[0].answers[0].style = "none";
            style.questions[0].answers[1].style = "none";
            style.questions[0].answers[2].style = "none";
            QuizBank bank = new QuizBank(
                TestData.QuizBank("exam_developer"), TestData.QuizBank("job_developer"),
                TestData.QuizBank("job_office"), TestData.QuizBank("company_interview"), style,
                TestData.QuizBank("exam_office"));
            Assert.That(bank.Validate(), Does.Contain(style.questions[0].id));
        }

        [Test]
        public void OfficeExamCounts()
        {
            QuizBank bank = TestData.Bank();
            Assert.That(bank.Validate(), Is.Null);
            foreach (string difficulty in new[] { "easy", "normal", "hard" })
            {
                var list = bank.Exam(Career.Office, difficulty);
                Assert.That(list.Count, Is.EqualTo(60), difficulty);
                Assert.That(list.All(q => q.id.StartsWith("eq_o_")), Is.True, difficulty);
            }

            Assert.That(bank.Exam(Career.Developer, "hard").Count, Is.EqualTo(bank.Coding("hard").Count));
        }

        [Test]
        public void MissingOfficeExam()
        {
            QuizBankData office = TestData.QuizBank("exam_office");
            int easy = 0;
            office.questions = office.questions.Where(q => q.difficulty != "easy" || ++easy <= 9).ToArray();
            QuizBank bank = new QuizBank(
                TestData.QuizBank("exam_developer"), TestData.QuizBank("job_developer"),
                TestData.QuizBank("job_office"), TestData.QuizBank("company_interview"),
                TestData.QuizBank("style_interview"), office);
            Assert.That(bank.Validate(), Does.Contain("승진 시험 easy"));
        }

        [Test]
        public void AssetsMatchSource()
        {
            string root = TestData.RepositoryRoot();
            string source = root == null ? null : Path.Combine(root, "data", "quiz_bank", "v2");
            if (source == null || !Directory.Exists(source))
            {
                Assert.Ignore("저장소의 data/quiz_bank/v2 폴더가 없어요.");
            }

            foreach (string name in s_files)
            {
                byte[] copy = File.ReadAllBytes(AssetPath(root, name));
                // 수능 놀이 문제는 v2에 없어서 v1이 원본이에요 (게시판 14).
                string file = Path.Combine(source, name + ".json");
                if (!File.Exists(file))
                {
                    file = Path.Combine(root, "data", "quiz_bank", "v1", name + ".json");
                }

                Assert.That(copy, Is.EqualTo(File.ReadAllBytes(file)), name);
            }
        }

        private static string AssetPath(string root, string name)
        {
            return Path.Combine(root, "Assets", "_Project", "Data", "QuizBank", "v1", name + ".json");
        }
    }
}
