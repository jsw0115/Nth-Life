using System.Collections.Generic;
using System.Linq;
using NthLife.DataModels;

namespace NthLife.Life
{
    /// <summary>
    /// 문제 은행 6묶음을 모아 두고 조건에 맞는 문항을 골라 줘요 (면접 설계 7장, 결정 259~264).
    /// 시험·면접 문항을 만드는 일은 <see cref="InterviewSession"/>이 해요.
    /// </summary>
    public sealed class QuizBank
    {
        /// <summary>문항마다 저장된 보기 수 (결정 262).</summary>
        public const int OptionsPerQuestion = 5;

        private static readonly string[] s_companyStyles = { "challenge", "cooperation", "stability" };
        private static readonly string[] s_grades = { "S", "A", "B", "C", "D", "E" };
        private static readonly string[] s_difficulties = { "easy", "normal", "hard" };

        private readonly QuizBankData _exam;
        private readonly QuizBankData _jobDeveloper;
        private readonly QuizBankData _jobOffice;
        private readonly QuizBankData _company;
        private readonly QuizBankData _style;
        private readonly QuizBankData _examOffice;

        /// <summary>코딩 테스트, 직무 면접 둘, 회사 특화 면접, 성향 면접, 회사원 승진 시험 묶음을 받아요.</summary>
        public QuizBank(
            QuizBankData exam, QuizBankData jobDeveloper, QuizBankData jobOffice,
            QuizBankData company, QuizBankData style, QuizBankData examOffice)
        {
            _exam = exam;
            _jobDeveloper = jobDeveloper;
            _jobOffice = jobOffice;
            _company = company;
            _style = style;
            _examOffice = examOffice;
        }

        /// <summary>코딩 테스트 문항 중 그 난이도의 것.</summary>
        public List<QuizQuestionData> Coding(string difficulty)
        {
            return _exam.questions.Where(q => q.difficulty == difficulty).ToList();
        }

        /// <summary>그 진로의 승진 시험 문항 중 그 난이도의 것. 개발자는 코딩 테스트 문항과 같아요 (결정 259).</summary>
        public List<QuizQuestionData> Exam(Career career, string difficulty)
        {
            if (career == Career.Developer)
            {
                return Coding(difficulty);
            }

            return _examOffice.questions.Where(q => q.difficulty == difficulty).ToList();
        }

        /// <summary>그 진로의 직무 면접 문항 중 그 난이도의 것.</summary>
        public List<QuizQuestionData> Knowledge(Career career, string difficulty)
        {
            return Job(career).questions.Where(q => q.difficulty == difficulty).ToList();
        }

        /// <summary>그 회사 등급의 회사 특화 문항.</summary>
        public List<QuizQuestionData> CompanySpecific(string grade)
        {
            return _company.questions.Where(q => q.company == grade).ToList();
        }

        /// <summary>성향 문항 중 그 진로의 것과 모든 진로(any)의 것.</summary>
        public List<QuizQuestionData> Style(Career career)
        {
            string name = CareerName(career);
            return _style.questions.Where(q => q.career == name || q.career == "any").ToList();
        }

        /// <summary>
        /// 문항이 모자라거나 보기가 5개가 아니거나 정답·성향이 맞지 않으면 오류 문구를, 정상이면 null을 돌려줘요.
        /// </summary>
        public string Validate()
        {
            return First(
                CheckAnswerable(_exam), CheckAnswerable(_jobDeveloper), CheckAnswerable(_jobOffice),
                CheckAnswerable(_company), CheckAnswerable(_examOffice), CheckStyle(), CheckCounts());
        }

        private QuizBankData Job(Career career) => career == Career.Developer ? _jobDeveloper : _jobOffice;

        private static string CareerName(Career career) => career == Career.Developer ? "developer" : "office";

        private static string First(params string[] errors) => errors.FirstOrDefault(e => e != null);

        private static string CheckAnswerable(QuizBankData data)
        {
            foreach (QuizQuestionData q in data.questions)
            {
                if (q.options.Length != OptionsPerQuestion)
                {
                    return q.id + ": 보기가 " + OptionsPerQuestion + "개가 아니에요.";
                }

                if (q.answer_index < 0 || q.answer_index >= q.options.Length)
                {
                    return q.id + ": 정답 번호가 보기 밖이에요.";
                }

                if (q.options.Distinct().Count() != q.options.Length)
                {
                    return q.id + ": 같은 보기가 있어요.";
                }
            }

            return null;
        }

        private string CheckStyle()
        {
            foreach (QuizQuestionData q in _style.questions)
            {
                bool shape = q.answers.Length == OptionsPerQuestion
                    && s_companyStyles.All(s => q.answers.Count(a => a.style == s) == 1);
                if (!shape)
                {
                    return q.id + ": 보기가 5개가 아니거나 회사 성향 보기가 하나씩 없어요.";
                }
            }

            return null;
        }

        private string CheckCounts()
        {
            foreach (string difficulty in s_difficulties)
            {
                if (Coding(difficulty).Count < HiringRules.CodingQuestions)
                {
                    return "코딩 테스트 " + difficulty + " 문항이 모자라요.";
                }

                if (!EnoughPromotionExam(difficulty))
                {
                    return "승진 시험 " + difficulty + " 문항이 모자라요.";
                }

                if (!EnoughJobQuestions(difficulty))
                {
                    return "직무 면접 " + difficulty + " 문항이 모자라요.";
                }
            }

            bool company = s_grades.All(g => CompanySpecific(g).Count > 0);
            bool style = Style(Career.Developer).Count > 0 && Style(Career.Office).Count > 0;
            return company && style ? null : "회사 특화 또는 성향 문항이 모자라요.";
        }

        private bool EnoughPromotionExam(string difficulty)
        {
            return Exam(Career.Developer, difficulty).Count >= HiringRules.CodingQuestions
                && Exam(Career.Office, difficulty).Count >= HiringRules.CodingQuestions;
        }

        private bool EnoughJobQuestions(string difficulty)
        {
            int need = JobNeeded(difficulty);
            return Knowledge(Career.Developer, difficulty).Count >= need
                && Knowledge(Career.Office, difficulty).Count >= need;
        }

        // 한 면접에 직무 문항이 그 난이도로 가장 많이 필요한 수 (회사 특화 1문항은 뺀 값).
        private static int JobNeeded(string difficulty)
        {
            return s_grades.Max(g => HiringRules.KnowledgeDifficulties(g).Count(d => d == difficulty)
                - (HiringRules.CompanyDifficulty(g) == difficulty ? 1 : 0));
        }
    }
}
