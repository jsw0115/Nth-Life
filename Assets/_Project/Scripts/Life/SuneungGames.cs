using System;
using System.Collections.Generic;
using System.Linq;
using NthLife.Core;
using NthLife.DataModels;

namespace NthLife.Life
{
    /// <summary>수능 미니게임의 값이에요 (결정 241, 게시판 14). 모두 초안이고, 사람이 해 본 점수로 다시 맞춰야 해요.</summary>
    public static class SuneungPlayRules
    {
        /// <summary>국어 영역 번호.</summary>
        public const int Korean = 0;
        /// <summary>수학 영역 번호.</summary>
        public const int Math = 1;
        /// <summary>영어 영역 번호.</summary>
        public const int English = 2;
        /// <summary>탐구 영역 번호.</summary>
        public const int Inquiry = 3;
        /// <summary>영역 하나의 시간(초).</summary>
        public const float Seconds = 30f;
        /// <summary>영역마다 100점이 되는 (맞힘 − 틀림) 수예요: 국어, 수학, 영어, 탐구.</summary>
        public static readonly int[] Goals = { 8, 8, 20, 36 };
        /// <summary>국어 낱말이 땅에 닿기까지의 시간(초).</summary>
        public const float FallSeconds = 6f;
        /// <summary>시간 제한 없이 풀 때의 문항 수.</summary>
        public const int FreeQuestions = 10;
        /// <summary>
        /// 시간 제한 없이 풀 때의 최고 점수예요. 천천히 풀면 거의 다 맞아서, 시간 안에 푸는 학생의 평균(40~90의 가운데 65)과
        /// 같게 둬요 (91차 669). 그래야 세 가지 방식의 기대 등급이 비슷해요 (SuneungDistributionReport).
        /// </summary>
        public const int FreeMaxScore = 65;
        /// <summary>영어 한 판의 짝 수.</summary>
        public const int Pairs = 4;
        /// <summary>탐구 한 판의 칸 수.</summary>
        public const int Cells = 12;
        /// <summary>탐구 한 판에서 찾을 그림 수.</summary>
        public const int Targets = 4;
    }

    /// <summary>
    /// 수능 미니게임 하나의 공통 규칙이에요: 시간, 맞힘, 틀림, 점수 (게시판 14). 계산만 하고, 시간은 화면이
    /// <see cref="Tick"/>으로 흘려 줘요. 끝난 뒤의 누르기와 이미 지나간 판의 누르기는 세지 않아요.
    /// </summary>
    public abstract class SuneungGame
    {
        private readonly int _goal;

        /// <summary>goal은 100점이 되는 (맞힘 − 틀림) 수예요.</summary>
        protected SuneungGame(int goal)
        {
            _goal = goal;
        }

        /// <summary>남은 시간(초).</summary>
        public float Left { get; private set; } = SuneungPlayRules.Seconds;

        /// <summary>맞힌 수.</summary>
        public int Right { get; private set; }

        /// <summary>틀리거나 놓친 수.</summary>
        public int Wrong { get; private set; }

        /// <summary>지금 판(문항) 번호예요. 화면은 누를 때 이 번호를 함께 넘겨서, 바뀐 판에 옛 누르기가 들어가지 않아요.</summary>
        public int Board { get; private set; }

        /// <summary>끝났는지.</summary>
        public virtual bool Done => Left <= 0f;

        /// <summary>놀이 점수 0~100이에요: (맞힘 − 틀림) ÷ 목표. 마구 누르면 0점에 가까워요.</summary>
        public virtual int Score => (int)Math.Round(
            Math.Min(1.0, Math.Max(0, Right - Wrong) / (double)_goal) * SuneungRules.MaxScore,
            MidpointRounding.AwayFromZero);

        /// <summary>시간을 흘려요. 끝난 뒤에는 아무 일도 없어요.</summary>
        public void Tick(float seconds)
        {
            if (Done)
            {
                return;
            }

            float step = Math.Min(seconds, Left);
            Left -= step;
            OnTick(step);
        }

        /// <summary>시간이 흐를 때 더 할 일이에요.</summary>
        protected virtual void OnTick(float seconds)
        {
        }

        /// <summary>지금 판에 넣어도 되는 누르기인지예요.</summary>
        protected bool Takes(int board) => !Done && board == Board;

        /// <summary>맞힘이나 틀림을 하나 세요.</summary>
        protected void Count(bool right)
        {
            Right += right ? 1 : 0;
            Wrong += right ? 0 : 1;
        }

        /// <summary>다음 판으로 넘어가요.</summary>
        protected void NextBoard() => Board++;
    }

    /// <summary>
    /// 보기 넷 가운데 고르는 놀이예요: 수학 빠른 계산, 국어 떨어지는 낱말(falls), 모든 영역의 시간 제한 없는 방식(free).
    /// 시간 제한이 없으면 10문항을 다 풀 때 끝나고, 틀려도 깎지 않는 대신 최고 65점이에요.
    /// </summary>
    public sealed class SuneungQuizGame : SuneungGame
    {
        private readonly IReadOnlyList<SuneungItem> _items;
                private float _fallen;

        /// <summary>섞은 문항과 방식을 받아 시작해요.</summary>
        public SuneungQuizGame(IReadOnlyList<SuneungItem> items, int goal, bool falls, bool free) : base(goal)
        {
            _items = items;
            Falls = falls;
            Free = free;
        }

        /// <summary>시간 제한이 없는지.</summary>
        public bool Free { get; }

        /// <summary>보기가 위에서 떨어지는지 (국어).</summary>
        public bool Falls { get; }

        /// <summary>지금 문항. 문항을 다 쓰면 처음부터 다시 나와요.</summary>
        public SuneungItem Current => _items[Board % _items.Count];

        /// <summary>낱말이 떨어진 정도 (0 위, 1 땅).</summary>
        public float Fallen => _fallen / SuneungPlayRules.FallSeconds;

        /// <inheritdoc />
        public override bool Done => Free ? Board >= SuneungPlayRules.FreeQuestions : base.Done;

        /// <inheritdoc />
        public override int Score => Free
            ? Right * SuneungPlayRules.FreeMaxScore / SuneungPlayRules.FreeQuestions
            : base.Score;

        /// <summary>그 문항(board)의 보기를 골라요. 맞아도 틀려도 다음 문항으로 가요.</summary>
        public void Answer(int board, int option)
        {
            if (Takes(board))
            {
                Next(option == Current.Answer);
            }
        }

        /// <inheritdoc />
        protected override void OnTick(float seconds)
        {
            if (!Falls)
            {
                return;
            }

            _fallen += seconds;
            if (_fallen >= SuneungPlayRules.FallSeconds)
            {
                Next(false); // 놓쳤어요
            }
        }

        private void Next(bool right)
        {
            Count(right);
            _fallen = 0f;
            NextBoard();
        }
    }

    /// <summary>영어 그림-낱말 짝 맞추기예요: 그림 하나와 낱말 하나를 차례 없이 눌러요. 넷을 다 맞추면 새 판이에요.</summary>
    public sealed class SuneungPairGame : SuneungGame
    {
        private readonly IReadOnlyList<string> _deck;
        private readonly IRandom _random;
        private readonly HashSet<string> _matched = new HashSet<string>();

        /// <summary>섞은 낱말과 무작위를 받아 시작해요.</summary>
        public SuneungPairGame(IReadOnlyList<string> deck, int goal, IRandom random) : base(goal)
        {
            _deck = deck;
            _random = random;
            Deal();
        }

        /// <summary>이 판의 그림 이름.</summary>
        public IReadOnlyList<string> Pictures { get; private set; }

        /// <summary>이 판의 낱말 (그림과 다른 차례).</summary>
        public IReadOnlyList<string> Words { get; private set; }

        /// <summary>눌러 둔 그림 (없으면 null).</summary>
        public string Picture { get; private set; }

        /// <summary>눌러 둔 낱말 (없으면 null).</summary>
        public string Word { get; private set; }

        /// <summary>이미 맞춘 짝인지.</summary>
        public bool Matched(string word) => _matched.Contains(word);

        /// <summary>그림을 눌러요. 다시 누르면 다른 그림으로 바꿔요.</summary>
        public void PickPicture(int board, string picture)
        {
            if (Takes(board) && !Matched(picture))
            {
                Picture = picture;
                Judge();
            }
        }

        /// <summary>낱말을 눌러요.</summary>
        public void PickWord(int board, string word)
        {
            if (Takes(board) && !Matched(word))
            {
                Word = word;
                Judge();
            }
        }

        private void Judge()
        {
            if (Picture == null || Word == null)
            {
                return;
            }

            bool right = Picture == Word;
            Count(right);
            if (right)
            {
                _matched.Add(Word);
            }

            Picture = Word = null;
            if (_matched.Count == SuneungPlayRules.Pairs)
            {
                NextBoard();
                Deal();
            }
        }

        private void Deal()
        {
            _matched.Clear();
            Pictures = Enumerable.Range(Board * SuneungPlayRules.Pairs, SuneungPlayRules.Pairs)
                .Select(i => _deck[i % _deck.Count]).ToList();
            Words = SuneungBank.Shuffle(Pictures, _random);
        }
    }

    /// <summary>탐구 그림 골라 잡기예요: 열두 칸에서 찾을 그림 네 개를 모두 누르면 새 판이에요.</summary>
    public sealed class SuneungHuntGame : SuneungGame
    {
        private readonly IReadOnlyList<SuneungQuestionData> _deck;
        private readonly IRandom _random;
        private readonly HashSet<int> _taken = new HashSet<int>();

        /// <summary>섞은 문항과 무작위를 받아 시작해요.</summary>
        public SuneungHuntGame(IReadOnlyList<SuneungQuestionData> deck, int goal, IRandom random) : base(goal)
        {
            _deck = deck;
            _random = random;
            Deal();
        }

        /// <summary>찾을 그림.</summary>
        public string Target => _deck[Board % _deck.Count].target;

        /// <summary>이 판의 열두 칸 그림 이름.</summary>
        public IReadOnlyList<string> Cells { get; private set; }

        /// <summary>이미 누른 칸인지.</summary>
        public bool Taken(int cell) => _taken.Contains(cell);

        /// <summary>칸을 눌러요. 이미 누른 칸은 세지 않아요.</summary>
        public void Tap(int board, int cell)
        {
            if (!Takes(board) || !_taken.Add(cell))
            {
                return;
            }

            Count(Cells[cell] == Target);
            if (_taken.Count(c => Cells[c] == Target) == SuneungPlayRules.Targets)
            {
                NextBoard();
                Deal();
            }
        }

        private void Deal()
        {
            _taken.Clear();
            string[] others = _deck[Board % _deck.Count].others;
            IEnumerable<string> cells = Enumerable.Range(0, SuneungPlayRules.Cells)
                .Select(i => i < SuneungPlayRules.Targets ? Target : others[i % others.Length]);
            Cells = SuneungBank.Shuffle(cells, _random);
        }
    }
}
