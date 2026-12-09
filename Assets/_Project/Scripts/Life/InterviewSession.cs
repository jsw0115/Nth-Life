using System;
using System.Collections.Generic;
using System.Linq;
using NthLife.Core;
using NthLife.DataModels;

namespace NthLife.Life
{
    /// <summary>화면에 보여 줄 문항 한 개예요. 성향 문항은 AnswerIndex가 -1이고 Styles[i]가 보기 i의 성향이에요.</summary>
    public sealed class QuizItem
    {
        public string QuestionId { get; }
        public string Text { get; }
        public IReadOnlyList<string> Options { get; }
        public int AnswerIndex { get; }
        public IReadOnlyList<string> Styles { get; }
        public bool IsStyle => AnswerIndex < 0;

        public QuizItem(
            string id, string text, IReadOnlyList<string> options, int answerIndex, IReadOnlyList<string> styles)
        {
            QuestionId = id;
            Text = text;
            Options = options;
            AnswerIndex = answerIndex;
            Styles = styles;
        }
    }

    /// <summary>
    /// 코딩 테스트(10문항)나 회사 면접의 문항을 만들고 한 문항씩 답을 받아요 (면접 설계 2장, 구현 계획 R11).
    /// 같은 세션 안에서는 같은 문항을 두 번 내지 않고, 보기는 정답 1 + 오답 (n−1)을 무작위로 뽑아 섞어요.
    /// </summary>
    public sealed class InterviewSession
    {
        private readonly List<QuizItem> _items;
        private readonly string _companyStyle;
        private readonly AnswerTally _tally = new AnswerTally();

        private InterviewSession(List<QuizItem> items, string companyStyle)
        {
            _items = items;
            _companyStyle = companyStyle;
        }

        public IReadOnlyList<QuizItem> Items => _items;
        public int Index { get; private set; }
        public bool Done => Index >= _items.Count;
        public int CorrectCount { get; private set; }

        /// <summary>맞은 수 × 10 (결정 263).</summary>
        public int Score => CorrectCount * HiringRules.CodingPointsEach;

        public AnswerTally Tally => _tally;

        /// <summary>지금 풀 문항. 끝났으면 예외예요.</summary>
        public QuizItem Current
        {
            get
            {
                if (Done)
                {
                    throw new InvalidOperationException("이미 모든 문항에 답했어요.");
                }

                return _items[Index];
            }
        }

        /// <summary>회사 등급에 맞는 코딩 테스트 10문항을 만들어요 (난이도 R11, 보기 수 결정 263).</summary>
        public static InterviewSession CodingTest(QuizBank bank, string companyGrade, IRandom random)
        {
            List<QuizQuestionData> pool = bank.Coding(HiringRules.CodingDifficulty(companyGrade));
            int options = HiringRules.OptionCount(companyGrade);
            var items = new List<QuizItem>();
            for (int i = 0; i < HiringRules.CodingQuestions; i++)
            {
                items.Add(BuildKnowledge(Draw(pool, random), options, random));
            }

            return new InterviewSession(items, null);
        }

        /// <summary>
        /// 승진 시험 10문항을 만들어요. 난이도는 오를 단계가 정하고 (WorkRules.ExamDifficulty), 보기 수는
        /// 회사 등급이 정해요 (결정 263). 코딩 테스트와 같은 뽑기·섞기를 써요.
        /// </summary>
        public static InterviewSession PromotionExam(
            QuizBank bank, Career career, string companyGrade, int targetLevel, IRandom random)
        {
            List<QuizQuestionData> pool = bank.Exam(career, WorkRules.ExamDifficulty(targetLevel));
            int options = HiringRules.OptionCount(companyGrade);
            var items = new List<QuizItem>();
            for (int i = 0; i < HiringRules.CodingQuestions; i++)
            {
                items.Add(BuildKnowledge(Draw(pool, random), options, random));
            }

            return new InterviewSession(items, null);
        }

        /// <summary>
        /// 회사 면접을 만들어요. 지식 문항 가운데 1문항은 회사 특화, 나머지는 직무이고 성향 문항 1개가 마지막에 와요.
        /// </summary>
        public static InterviewSession Interview(QuizBank bank, Career career, Company company, IRandom random)
        {
            string grade = company.Grade;
            IReadOnlyList<string> difficulties = HiringRules.KnowledgeDifficulties(grade);
            int slot = difficulties.ToList().IndexOf(HiringRules.CompanyDifficulty(grade));
            List<QuizQuestionData> companyPool = bank.CompanySpecific(grade);
            var jobPools = new Dictionary<string, List<QuizQuestionData>>();
            int options = HiringRules.OptionCount(grade);
            var items = new List<QuizItem>();
            for (int i = 0; i < difficulties.Count; i++)
            {
                List<QuizQuestionData> pool =
                    i == slot ? companyPool : JobPool(jobPools, bank, career, difficulties[i]);
                items.Add(BuildKnowledge(Draw(pool, random), options, random));
            }

            items.Add(BuildStyle(Draw(bank.Style(career), random), company.Style, options, random));
            return new InterviewSession(items, company.Style);
        }

        /// <summary>
        /// 보기 번호로 답해요. 지식 문항은 정답이면, 성향 문항은 회사 성향이면 true예요.
        /// 끝난 뒤에는 예외, 보기 번호가 밖이면 ArgumentOutOfRangeException이에요.
        /// </summary>
        public bool Answer(int option)
        {
            QuizItem item = Current;
            if (option < 0 || option >= item.Options.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(option), "보기 번호가 범위 밖이에요: " + option);
            }

            bool good = item.IsStyle ? item.Styles[option] == _companyStyle : option == item.AnswerIndex;
            Record(item.IsStyle, good);
            Index++;
            return good;
        }

        private void Record(bool isStyle, bool good)
        {
            CorrectCount += good ? 1 : 0;
            if (isStyle)
            {
                _tally.StyleMatch += good ? 1 : 0;
                _tally.StyleMiss += good ? 0 : 1;
                return;
            }

            _tally.KnownRight += good ? 1 : 0;
            _tally.KnownWrong += good ? 0 : 1;
        }

        private static List<QuizQuestionData> JobPool(
            Dictionary<string, List<QuizQuestionData>> pools, QuizBank bank, Career career, string difficulty)
        {
            if (!pools.TryGetValue(difficulty, out List<QuizQuestionData> pool))
            {
                pool = bank.Knowledge(career, difficulty);
                pools[difficulty] = pool;
            }

            return pool;
        }

        private static QuizItem BuildKnowledge(QuizQuestionData q, int optionCount, IRandom random)
        {
            string answer = q.options[q.answer_index];
            var wrong = q.options.Where((_, i) => i != q.answer_index).ToList();
            var options = new List<string> { answer };
            for (int i = 1; i < optionCount; i++)
            {
                options.Add(Draw(wrong, random));
            }

            Shuffle(options, random);
            return new QuizItem(q.id, q.text, options, options.IndexOf(answer), null);
        }

        private static QuizItem BuildStyle(QuizQuestionData q, string companyStyle, int optionCount, IRandom random)
        {
            List<StyleAnswerData> others = q.answers.ToList();
            StyleAnswerData match = others.FirstOrDefault(a => a.style == companyStyle);
            if (match == null)
            {
                throw new InvalidOperationException(q.id + ": 회사 성향 보기가 없어요: " + companyStyle);
            }

            others.Remove(match);
            var picked = new List<StyleAnswerData> { match };
            for (int i = 1; i < optionCount; i++)
            {
                picked.Add(Draw(others, random));
            }

            Shuffle(picked, random);
            var texts = picked.Select(a => a.text).ToList();
            return new QuizItem(q.id, q.text, texts, -1, picked.Select(a => a.style).ToList());
        }

        // 후보에서 하나를 무작위로 빼내요. 뽑은 것은 목록에서 사라져서 같은 세션에서 다시 나오지 않아요.
        private static T Draw<T>(List<T> pool, IRandom random)
        {
            if (pool.Count == 0)
            {
                throw new InvalidOperationException("뽑을 문항이나 보기가 모자라요.");
            }

            int index = random.Next(pool.Count);
            T value = pool[index];
            pool.RemoveAt(index);
            return value;
        }

        // Fisher–Yates.
        private static void Shuffle<T>(List<T> list, IRandom random)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                T swap = list[i];
                list[i] = list[j];
                list[j] = swap;
            }
        }
    }
}
