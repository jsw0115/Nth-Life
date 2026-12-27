using System;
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
        private readonly QuizBankData _company;
        private readonly QuizBankData _style;

        // 직업마다의 직무 면접과 승진 시험 묶음이에요. 묶음이 없는 직업을 물으면 예외라 조용히 다른 직업 문제가 나오지 않아요.
        private readonly Dictionary<Career, QuizBankData> _jobs = new Dictionary<Career, QuizBankData>();
        private readonly Dictionary<Career, QuizBankData> _exams = new Dictionary<Career, QuizBankData>();

        // 대학 학과 면접 묶음이에요. 열쇠는 전공 id예요 (결정 730).
        private readonly Dictionary<string, QuizBankData> _majors = new Dictionary<string, QuizBankData>();

        /// <summary>코딩 테스트, 직무 면접 둘, 회사 특화 면접, 성향 면접, 회사원 승진 시험 묶음을 받아요.</summary>
        public QuizBank(
            QuizBankData exam, QuizBankData jobDeveloper, QuizBankData jobOffice,
            QuizBankData company, QuizBankData style, QuizBankData examOffice)
        {
            _exam = exam;
            _company = company;
            _style = style;
            _jobs[Career.Developer] = jobDeveloper;
            _jobs[Career.Office] = jobOffice;
            _exams[Career.Developer] = exam;
            _exams[Career.Office] = examOffice;
        }

        /// <summary>새 직업의 승진 시험과 직무 면접 묶음을 더해요 (게시판 13). <see cref="Validate"/> 앞에 불러요.</summary>
        public void Add(Career career, QuizBankData exam, QuizBankData job)
        {
            _exams[career] = exam ?? throw new ArgumentNullException(nameof(exam));
            _jobs[career] = job ?? throw new ArgumentNullException(nameof(job));
        }

        /// <summary>전공의 학과 면접 묶음을 넣어요 (결정 730). <see cref="Validate"/> 앞에 불러요.</summary>
        public void AddMajor(string majorId, QuizBankData data)
        {
            _majors[majorId] = data ?? throw new ArgumentNullException(nameof(data));
        }

        /// <summary>그 전공의 학과 면접 묶음이 있는지예요. 전문대(null)는 묶음이 하나라도 있으면 돼요.</summary>
        public bool HasMajor(string majorId) => majorId == null ? _majors.Count > 0 : _majors.ContainsKey(majorId);

        /// <summary>그 전공의 학과 면접 문항 중 그 난이도의 것. 전공이 없는 전문대(null)는 모든 전공을 섞어요 (결정 731).</summary>
        public List<QuizQuestionData> Major(string majorId, string difficulty)
        {
            return _majors.Where(pair => majorId == null || pair.Key == majorId)
                .SelectMany(pair => pair.Value.questions).Where(q => q.difficulty == difficulty).ToList();
        }

        /// <summary>그 직업의 문제 묶음이 있는지예요. 없으면 그 직업은 고를 수 없어요.</summary>
        public bool Has(Career career) => _jobs.ContainsKey(career);

        /// <summary>코딩 테스트 문항 중 그 난이도의 것.</summary>
        public List<QuizQuestionData> Coding(string difficulty)
        {
            return _exam.questions.Where(q => q.difficulty == difficulty).ToList();
        }

        /// <summary>그 진로의 승진 시험 문항 중 그 난이도의 것. 개발자는 코딩 테스트 문항과 같아요 (결정 259).</summary>
        public List<QuizQuestionData> Exam(Career career, string difficulty)
        {
            return _exams[career].questions.Where(q => q.difficulty == difficulty).ToList();
        }

        /// <summary>그 진로의 직무 면접 문항 중 그 난이도의 것.</summary>
        public List<QuizQuestionData> Knowledge(Career career, string difficulty)
        {
            return _jobs[career].questions.Where(q => q.difficulty == difficulty).ToList();
        }

        /// <summary>그 회사 등급의 회사 특화 문항.</summary>
        public List<QuizQuestionData> CompanySpecific(string grade)
        {
            return _company.questions.Where(q => q.company == grade).ToList();
        }

        /// <summary>성향 문항 중 그 진로의 것과 모든 진로(any)의 것.</summary>
        public List<QuizQuestionData> Style(Career career)
        {
            string name = CareerTable.Of(career).Key;
            return _style.questions.Where(q => q.career == name || q.career == "any").ToList();
        }

        /// <summary>
        /// 문항이 모자라거나 보기가 5개가 아니거나 정답·성향이 맞지 않으면 오류 문구를, 정상이면 null을 돌려줘요.
        /// </summary>
        public string Validate()
        {
            IEnumerable<QuizBankData> banks = _jobs.Values.Concat(_exams.Values).Concat(_majors.Values)
                .Append(_company).Distinct();
            return First(banks.Select(CheckAnswerable).ToArray()) ?? First(CheckStyle(), CheckCounts());
        }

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
            string few = First(s_difficulties.Select(FewQuestions).ToArray());
            if (few != null)
            {
                return few;
            }

            bool company = s_grades.All(g => CompanySpecific(g).Count > 0);
            bool style = _jobs.Keys.All(career => Style(career).Count > 0);
            return company && style ? null : "회사 특화 또는 성향 문항이 모자라요.";
        }

        // 그 난이도의 문항이 모자란 묶음을 알려 줘요. 모두 넉넉하면 null이에요.
        private string FewQuestions(string difficulty)
        {
            string bank = Coding(difficulty).Count < HiringRules.CodingQuestions ? "코딩 테스트 "
                : !EnoughPromotionExam(difficulty) ? "승진 시험 "
                : !EnoughJobQuestions(difficulty) ? "직무 면접 "
                : !EnoughMajorQuestions(difficulty) ? "학과 면접 " : null;
            return bank == null ? null : bank + difficulty + " 문항이 모자라요.";
        }

        private bool EnoughPromotionExam(string difficulty)
        {
            return _exams.Keys.All(career => Exam(career, difficulty).Count >= HiringRules.CodingQuestions);
        }

        private bool EnoughJobQuestions(string difficulty)
        {
            int need = JobNeeded(difficulty);
            return _jobs.Keys.All(career => Knowledge(career, difficulty).Count >= need);
        }

        private bool EnoughMajorQuestions(string difficulty)
        {
            int need = s_grades.Max(g => HiringRules.MajorDifficulties(g).Count(d => d == difficulty));
            return _majors.Keys.All(major => Major(major, difficulty).Count >= need);
        }

        // 한 면접에 직무 문항이 그 난이도로 가장 많이 필요한 수 (회사 특화 1문항은 뺀 값).
        private static int JobNeeded(string difficulty)
        {
            return s_grades.Max(g => HiringRules.KnowledgeDifficulties(g).Count(d => d == difficulty)
                - (HiringRules.CompanyDifficulty(g) == difficulty ? 1 : 0));
        }
    }
}
