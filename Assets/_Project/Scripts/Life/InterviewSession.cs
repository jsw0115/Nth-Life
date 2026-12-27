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

        /// <summary>한 줄 해설. 없으면 빈 글자예요 (게시판 9).</summary>
        public string Explanation { get; }

        /// <summary>지운 보기 번호들. 보기 번호가 밀리지 않게 Options에서는 빼지 않아요 (게시판 9).</summary>
        public IReadOnlyList<int> Removed => RemovedOptions;

        internal List<int> RemovedOptions { get; } = new List<int>();

        public QuizItem(
            string id, string text, IReadOnlyList<string> options, int answerIndex, IReadOnlyList<string> styles,
            string explanation = "")
        {
            Explanation = explanation ?? string.Empty; // 옛 세이브에는 해설이 없어요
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
        /// <summary>보기를 지워도 남기는 가장 적은 보기 수 (게시판 9).</summary>
        public const int MinOptions = 2;

        private const int NotPicked = -1;

        private readonly List<QuizItem> _items;
        private readonly string _companyStyle;
        private readonly AnswerTally _tally = new AnswerTally();

        private InterviewSession(List<QuizItem> items, string companyStyle, int helps)
        {
            _items = items;
            _companyStyle = companyStyle;
            HelpsLeft = helps;
        }

        public IReadOnlyList<QuizItem> Items => _items;
        public int Index { get; private set; }
        public bool Done => Index >= _items.Count;
        public int CorrectCount { get; private set; }

        /// <summary>맞은 수 × 10 (결정 263).</summary>
        public int Score => CorrectCount * HiringRules.CodingPointsEach;

        public AnswerTally Tally => _tally;

        /// <summary>남은 보기 지우기 수. 만들 때 진로 능력치로 정하고 다시 차지 않아요 (게시판 9).</summary>
        public int HelpsLeft { get; private set; }

        /// <summary>정답을 보여 주는 문항에서 고른 보기 번호. 보여 주는 중이 아니면 -1이에요.</summary>
        public int Picked { get; private set; } = NotPicked;

        /// <summary>바로 앞 문항의 정답을 보여 주는 중인지. 채점은 끝났고 Index도 이미 다음 문항이에요 (게시판 9).</summary>
        public bool Revealed => Picked != NotPicked;

        /// <summary>화면에 보일 문항이 남았는지. 마지막 문항은 정답을 보고 [다음]을 눌러야 끝나요 (게시판 9).</summary>
        public bool Showing => Revealed || !Done;

        /// <summary>화면에 보일 문항의 번호 (0부터). 정답을 보여 주는 중이면 방금 답한 문항이에요.</summary>
        public int ShownIndex => Revealed ? Index - 1 : Index;

        /// <summary>
        /// 지금 문항의 보기를 지울 수 있는지. 성향 문항은 회사 성향이 드러나서(결정 134) 안 되고, 보기 2개는 늘 남겨요.
        /// </summary>
        public bool CanRemove => HelpsLeft > 0 && !Revealed && !Done && !Current.IsStyle
            && Current.Options.Count - Current.Removed.Count > MinOptions;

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

        /// <summary>
        /// 회사 등급에 맞는 코딩 테스트 10문항을 만들어요 (난이도 R11, 보기 수 결정 263). ability는 보기 지우기 수를
        /// 정하는 진로 능력치예요 (게시판 9, 승진 시험·면접도 같아요). recent는 빼고 낼 최근 문항 id들(오래된 것부터)이에요.
        /// </summary>
        public static InterviewSession CodingTest(
            QuizBank bank, string companyGrade, IRandom random, int ability = 0, IReadOnlyList<string> recent = null,
            Career career = Career.Developer)
        {
            // 필기는 그 직업의 시험 묶음에서 뽑아요. 개발자의 묶음은 코딩 테스트 문항이에요 (게시판 13).
            List<QuizQuestionData> pool = bank.Exam(career, HiringRules.CodingDifficulty(companyGrade));
            return Exam(pool, companyGrade, random, ability, recent);
        }

        /// <summary>
        /// 승진 시험 10문항을 만들어요. 난이도는 오를 단계가 정하고 (WorkRules.ExamDifficulty), 보기 수는
        /// 회사 등급이 정해요 (결정 263). 코딩 테스트와 같은 뽑기·섞기를 써요.
        /// </summary>
        public static InterviewSession PromotionExam(
            QuizBank bank, Career career, string companyGrade, int targetLevel, IRandom random, int ability = 0,
            IReadOnlyList<string> recent = null)
        {
            List<QuizQuestionData> pool = bank.Exam(career, WorkRules.ExamDifficulty(targetLevel));
            return Exam(pool, companyGrade, random, ability, recent);
        }

        private static InterviewSession Exam(
            List<QuizQuestionData> pool, string companyGrade, IRandom random, int ability, IReadOnlyList<string> recent)
        {
            int options = HiringRules.OptionCount(companyGrade);
            List<string> old = recent?.ToList() ?? new List<string>();
            var templates = new HashSet<string>();
            var items = new List<QuizItem>();
            for (int i = 0; i < HiringRules.CodingQuestions; i++)
            {
                QuizQuestionData question = DrawFresh(pool, templates, old, random);
                items.Add(BuildKnowledge(question, options, random));
            }

            return new InterviewSession(items, null, HiringRules.HelpCount(ability));
        }

        // 이 시험에 아직 안 나온 틀에서, 최근 문항을 빼고 뽑아요 (게시판 51). 최근 문항만 남았으면 가장 오래된 것, 틀이 모자라면
        // 나온 틀도 써요. 틀이 비어 있으면 문항마다 다른 틀이에요.
        private static QuizQuestionData DrawFresh(
            List<QuizQuestionData> pool, HashSet<string> templates, List<string> old, IRandom random)
        {
            List<QuizQuestionData> fresh = pool.Where(q => !templates.Contains(q.template)).ToList();
            fresh = fresh.Count > 0 ? fresh : pool;
            List<QuizQuestionData> unseen = fresh.Where(q => !old.Contains(q.id)).ToList();
            QuizQuestionData picked = unseen.Count > 0 || fresh.Count == 0
                ? Draw(unseen, random)
                : fresh.OrderBy(q => old.IndexOf(q.id)).First();
            pool.Remove(picked);
            if (!string.IsNullOrEmpty(picked.template))
            {
                templates.Add(picked.template);
            }

            return picked;
        }

        // 회사 특화 문항이 들어갈 자리예요. 공채처럼 회사가 아닌 곳은 없어서 모두 직무 문항이에요 (게시판 13).
        private static int CompanySlot(Career career, string grade, IReadOnlyList<string> difficulties) =>
            CareerTable.Of(career).Employer != null ? -1
                : difficulties.ToList().IndexOf(HiringRules.CompanyDifficulty(grade));

        /// <summary>
        /// 회사 면접을 만들어요. 지식 문항 가운데 1문항은 회사 특화, 나머지는 직무예요. 성향 문항은 늘 1개예요: first(내 기록에서
        /// 뽑은 질문, 게시판 10)가 있으면 맨 앞에서 그 자리를 맡고, 없으면 은행의 성향 문항이 마지막에 와요 (결정 652).
        /// </summary>
        public static InterviewSession Interview(
            QuizBank bank, Career career, Company company, IRandom random, int ability = 0,
            QuizItem first = null)
        {
            string grade = company.Grade;
            IReadOnlyList<string> difficulties = HiringRules.KnowledgeDifficulties(grade);
            int slot = CompanySlot(career, grade, difficulties);
            List<QuizQuestionData> companyPool = bank.CompanySpecific(grade);
            var jobPools = new Dictionary<string, List<QuizQuestionData>>();
            int options = HiringRules.OptionCount(grade);
            List<QuizItem> items = first == null ? new List<QuizItem>() : new List<QuizItem> { first };
            for (int i = 0; i < difficulties.Count; i++)
            {
                List<QuizQuestionData> pool =
                    i == slot ? companyPool : JobPool(jobPools, bank, career, difficulties[i]);
                items.Add(BuildKnowledge(Draw(pool, random), options, random));
            }

            if (first == null)
            {
                items.Add(BuildStyle(Draw(bank.Style(career), random), company.Style, options, random));
            }

            return new InterviewSession(items, company.Style, HiringRules.HelpCount(ability));
        }

        /// <summary>
        /// 대학 학과 면접을 만들어요 (SCR-31, 결정 730). 전공 문제만 나오고 성향 문항과 보기 지우기는 없어요. grade는 지원한 대학의
        /// 등급이고, majorId가 null이면 전문대라 모든 전공의 문제를 섞어요.
        /// </summary>
        public static InterviewSession MajorInterview(QuizBank bank, string majorId, string grade, IRandom random)
        {
            int options = HiringRules.OptionCount(grade);
            var pools = new Dictionary<string, List<QuizQuestionData>>();
            var templates = new HashSet<string>();
            var items = new List<QuizItem>();
            foreach (string difficulty in HiringRules.MajorDifficulties(grade))
            {
                if (!pools.ContainsKey(difficulty))
                {
                    pools[difficulty] = bank.Major(majorId, difficulty);
                }

                QuizQuestionData question = DrawFresh(pools[difficulty], templates, new List<string>(), random);
                items.Add(BuildKnowledge(question, options, random));
            }

            return new InterviewSession(items, null, 0);
        }

        /// <summary>
        /// 보기 번호로 답하고 바로 채점해요. 지식 문항은 정답이면, 성향 문항은 회사 성향이면 true예요. 지식 문항은 정답을 보여 주는
        /// 상태가 되고 (<see cref="Next"/>로 닫아요), 성향 문항은 회사 성향이 드러나서 보여 주지 않아요 (결정 134).
        /// 끝난 뒤에는 예외, 고를 수 없는 보기면 ArgumentOutOfRangeException이에요.
        /// </summary>
        public bool Answer(int option)
        {
            QuizItem item = Current;
            if (option < 0 || option >= item.Options.Count || item.Removed.Contains(option))
            {
                throw new ArgumentOutOfRangeException(nameof(option), "고를 수 없는 보기예요: " + option);
            }

            bool good = item.IsStyle ? item.Styles[option] == _companyStyle : option == item.AnswerIndex;
            Record(item.IsStyle, good);
            Index++;
            Picked = item.IsStyle ? NotPicked : option;
            return good;
        }

        /// <summary>
        /// 화면에서 누른 보기로 답해요. 정답을 보여 주는 중이거나 끝났거나 지운 보기면 아무것도 바꾸지 않고 false예요.
        /// 두 번 눌러도 한 번만 채점하고, 정답을 본 뒤에는 답을 바꿀 수 없어요 (게시판 9).
        /// </summary>
        public bool TryAnswer(int option)
        {
            if (Revealed || Done || Current.Removed.Contains(option))
            {
                return false;
            }

            Answer(option);
            return true;
        }

        /// <summary>[다음]: 정답을 닫아요. 보여 주는 중이 아니면 아무 일도 없고 false예요.</summary>
        public bool Next()
        {
            bool revealed = Revealed;
            Picked = NotPicked;
            return revealed;
        }

        /// <summary>
        /// 지금 문항의 오답 보기 하나를 지우고 남은 수를 하나 줄여요 (게시판 9). 지울 수 없으면 false예요. 차례대로 지우면 지운
        /// 자리로 정답을 알 수 있어서 무작위로 골라요. 문항을 뽑는 무작위와 다른 것을 넣어야 뒤의 결과가 안 바뀌어요.
        /// </summary>
        public bool RemoveWrong(IRandom random)
        {
            if (!CanRemove)
            {
                return false;
            }

            QuizItem item = Current;
            List<int> wrong = Enumerable.Range(0, item.Options.Count)
                .Where(i => i != item.AnswerIndex && !item.Removed.Contains(i)).ToList();
            item.RemovedOptions.Add(Draw(wrong, random));
            HelpsLeft--;
            return true;
        }

        /// <summary>
        /// 문항을 문항 그대로 저장 칸에 담아요 (구현계획_저장 S16, 결정 386). 오답 보기를 무작위로 섞어 뽑아서 id만으로는 같은
        /// 문항을 다시 만들 수 없어서, 글·보기 차례·정답 번호·성향까지 담고, 푼 자리(<c>Index</c>)와 집계도 같이 담아요.
        /// </summary>
        public QuizSaveData ToSave()
        {
            var data = new QuizSaveData
            {
                company_style = _companyStyle ?? string.Empty,
                index = Index,
                correct_count = CorrectCount,
                known_right = _tally.KnownRight,
                known_wrong = _tally.KnownWrong,
                style_match = _tally.StyleMatch,
                style_miss = _tally.StyleMiss,
                helps_left = HelpsLeft,
                revealed = Revealed,
                picked = Revealed ? Picked : 0,
            };
            data.items.AddRange(_items.Select(ItemToSave));
            return data;
        }

        private static QuizItemSaveData ItemToSave(QuizItem item)
        {
            return new QuizItemSaveData
            {
                question_id = item.QuestionId,
                text = item.Text,
                options = new List<string>(item.Options),
                answer_index = item.AnswerIndex,
                styles = item.Styles == null ? new List<string>() : new List<string>(item.Styles),
                explanation = item.Explanation,
                removed = new List<int>(item.Removed),
            };
        }

        /// <summary>
        /// 저장한 문항으로 세션을 되살려요. <c>QuizBank</c>를 쓰지 않고 무작위도 뽑지 않아서 남은 문항의 글·보기 차례·정답이
        /// 저장 때와 같아요 (S16). 값이 맞지 않으면 ArgumentException이에요 (S9).
        /// </summary>
        public static InterviewSession Restore(QuizSaveData data)
        {
            CheckSave(data);
            var session = new InterviewSession(
                data.items.Select(ItemFromSave).ToList(),
                data.company_style.Length == 0 ? null : data.company_style, data.helps_left)
            {
                Index = data.index,
                CorrectCount = data.correct_count,
                Picked = data.revealed ? data.picked : NotPicked,
            };
            session._tally.KnownRight = data.known_right;
            session._tally.KnownWrong = data.known_wrong;
            session._tally.StyleMatch = data.style_match;
            session._tally.StyleMiss = data.style_miss;
            return session;
        }

        private static QuizItem ItemFromSave(QuizItemSaveData data)
        {
            var item = new QuizItem(
                data.question_id, data.text, new List<string>(data.options), data.answer_index,
                data.answer_index < 0 ? new List<string>(data.styles) : null, data.explanation);
            item.RemovedOptions.AddRange(data.removed ?? new List<int>());
            return item;
        }

        private static void CheckSave(QuizSaveData data)
        {
            if (data == null)
            {
                throw new ArgumentNullException(nameof(data));
            }

            bool shaped = data.items != null && data.items.Count > 0 && data.company_style != null
                && data.index >= 0 && data.index <= data.items.Count && data.items.All(IsValidItem);
            bool styled = shaped && (data.company_style.Length > 0 || data.items.All(item => item.answer_index >= 0));
            if (!styled || !IsValidTally(data) || !IsValidHelp(data))
            {
                throw new ArgumentException("시험 세이브의 문항이나 푼 기록이 맞지 않아요.", nameof(data));
            }
        }

        // 보기가 하나 이상이고, 지식 문항은 정답 번호가 보기 안에, 성향 문항(-1)은 보기마다 성향이 있어요.
        private static bool IsValidItem(QuizItemSaveData item)
        {
            if (item == null || item.question_id == null || item.text == null || item.options == null
                || item.options.Count == 0 || item.options.Any(option => option == null) || item.styles == null
                || !IsValidRemoved(item))
            {
                return false;
            }

            bool style = item.answer_index == -1;
            return style
                ? item.styles.Count == item.options.Count && item.styles.All(value => value != null)
                : item.answer_index >= 0 && item.answer_index < item.options.Count && item.styles.Count == 0;
        }

        // 지운 보기는 지식 문항의 서로 다른 오답이고 보기 2개는 남아요. 목록이 없으면(null) 지운 적이 없는 것이에요.
        private static bool IsValidRemoved(QuizItemSaveData item)
        {
            List<int> removed = item.removed;
            return removed == null || removed.Count == 0
                || (item.answer_index >= 0 && item.options.Count - removed.Count >= MinOptions
                    && removed.Distinct().Count() == removed.Count
                    && removed.All(i => i >= 0 && i < item.options.Count && i != item.answer_index));
        }

        // 정답을 보여 주는 중이면 바로 앞 문항이 지식 문항이고, 고른 보기는 지우지 않은 보기예요.
        private static bool IsValidHelp(QuizSaveData data)
        {
            if (data.helps_left < 0 || data.helps_left > HiringRules.MaxHelps || (data.revealed && data.index == 0))
            {
                return false;
            }

            QuizItemSaveData shown = data.revealed ? data.items[data.index - 1] : null;
            return shown == null || (shown.answer_index >= 0 && data.picked >= 0 && data.picked < shown.options.Count
                && (shown.removed == null || !shown.removed.Contains(data.picked)));
        }

        // 푼 문항 수만큼만 집계가 있고, 맞은 수는 지식 맞음 + 성향 맞음이에요 (Answer가 Record로 늘리는 값들).
        private static bool IsValidTally(QuizSaveData data)
        {
            int styleDone = data.items.Take(data.index).Count(item => item.answer_index == -1);
            int knownDone = data.index - styleDone;
            return data.known_right >= 0 && data.known_wrong >= 0 && data.style_match >= 0 && data.style_miss >= 0
                && data.known_right + data.known_wrong == knownDone
                && data.style_match + data.style_miss == styleDone
                && data.correct_count == data.known_right + data.style_match;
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
            return new QuizItem(q.id, q.text, options, options.IndexOf(answer), null, q.explanation);
        }

        internal static QuizItem BuildStyle(
            QuizQuestionData q, string companyStyle, int optionCount, IRandom random)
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
            return new QuizItem(q.id, q.text, texts, -1, picked.Select(a => a.style).ToList(), q.explanation);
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
