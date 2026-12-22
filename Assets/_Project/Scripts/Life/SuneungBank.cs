using System;
using System.Collections.Generic;
using System.Linq;
using NthLife.Core;
using NthLife.DataModels;

namespace NthLife.Life
{
    /// <summary>보기 넷 가운데 하나를 고르는 문항이에요. 그림이면 글자 대신 그림 이름이 들어 있어요.</summary>
    public sealed class SuneungItem
    {
        /// <summary>문제 글자.</summary>
        public string Prompt { get; set; } = string.Empty;
        /// <summary>문제 그림 이름 (없으면 빈 글자).</summary>
        public string Picture { get; set; } = string.Empty;
        /// <summary>섞은 보기.</summary>
        public IReadOnlyList<string> Options { get; set; } = Array.Empty<string>();
        /// <summary>정답 보기 번호.</summary>
        public int Answer { get; set; }
        /// <summary>보기가 그림 이름인지.</summary>
        public bool OptionsArePictures { get; set; }
    }

    /// <summary>수능 미니게임 자료 네 묶음을 모아 두고 섞어서 꺼내요 (결정 241, 게시판 14).</summary>
    public sealed class SuneungBank
    {
        /// <summary>문항마다 보기 수.</summary>
        public const int Options = 4;

        private static readonly string[] s_difficulties = { "easy", "normal", "hard" };

        private readonly SuneungBankData[] _areas;

        /// <summary>국어, 수학, 영어, 탐구 차례로 받아요.</summary>
        public SuneungBank(params SuneungBankData[] areas)
        {
            _areas = areas;
        }

        /// <summary>자료가 모자라거나 모양이 맞지 않으면 오류 문구를, 정상이면 null을 돌려줘요.</summary>
        public string Validate()
        {
            if (_areas.Length != SuneungRules.Areas || _areas.Any(a => a?.questions == null))
            {
                return "수능 자료가 네 묶음이 아니에요.";
            }

            for (int area = 0; area < _areas.Length; area++)
            {
                SuneungQuestionData[] questions = _areas[area].questions;
                if (questions.Length < SuneungPlayRules.FreeQuestions)
                {
                    return SuneungRules.AreaNames[area] + " 문항이 모자라요.";
                }

                SuneungQuestionData broken = questions.FirstOrDefault(q => !Fits(area, q));
                if (broken != null)
                {
                    return broken.id + ": 수능 문항의 모양이 맞지 않아요.";
                }
            }

            return null;
        }

        private static bool Fits(int area, SuneungQuestionData q)
        {
            switch (area)
            {
                case SuneungPlayRules.English: return q.word.Length > 0;
                case SuneungPlayRules.Inquiry: return q.target.Length > 0 && Distinct(q.others.Append(q.target));
                default: return Distinct(q.options) && q.answer_index >= 0 && q.answer_index < Options;
            }
        }

        private static bool Distinct(IEnumerable<string> options) =>
            options.Count() == Options && options.Distinct().Count() == Options;

        /// <summary>그 영역의 문항을 섞어서 모두 꺼내요. 쉬움·보통·어려움이 번갈아 나와서 어느 판이든 난이도가 비슷해요.</summary>
        public List<SuneungQuestionData> Shuffled(int area, IRandom random)
        {
            List<SuneungQuestionData> pool = Shuffle(_areas[area].questions, random);
            return pool.Select((q, i) => (Question: q, Order: i))
                .OrderBy(x => pool.Take(x.Order).Count(other => other.difficulty == x.Question.difficulty))
                .ThenBy(x => Array.IndexOf(s_difficulties, x.Question.difficulty))
                .Select(x => x.Question).ToList();
        }

        /// <summary>그 영역을 보기 고르기 문항으로 만들어요. 영어는 그림에 맞는 낱말, 탐구는 이름에 맞는 그림을 골라요.</summary>
        public List<SuneungItem> Items(int area, IRandom random)
        {
            List<SuneungQuestionData> questions = Shuffled(area, random);
            return questions.Select(q => Item(area, q, questions, random)).ToList();
        }

        private static SuneungItem Item(
            int area, SuneungQuestionData q, List<SuneungQuestionData> all, IRandom random)
        {
            switch (area)
            {
                case SuneungPlayRules.English:
                    IEnumerable<string> words = Shuffle(all.Where(o => o != q).Select(o => o.word), random);
                    return Mixed("그림에 맞는 낱말을 골라요", q.word, words.Take(Options - 1), random, q.word);
                case SuneungPlayRules.Inquiry:
                    SuneungItem hunt = Mixed("찾을 것: " + q.target, q.target, q.others, random);
                    hunt.OptionsArePictures = true;
                    return hunt;
                default:
                    string answer = q.options[q.answer_index];
                    return Mixed(q.text, answer, q.options.Where(o => o != answer), random);
            }
        }

        private static SuneungItem Mixed(
            string prompt, string answer, IEnumerable<string> others, IRandom random, string picture = "")
        {
            List<string> options = Shuffle(others.Append(answer), random);
            return new SuneungItem
            {
                Prompt = prompt, Picture = picture, Options = options, Answer = options.IndexOf(answer),
            };
        }

        /// <summary>그 영역의 놀이를 새로 만들어요. free는 시간 제한 없는 고르기 방식이에요.</summary>
        public SuneungGame NewGame(int area, bool free, IRandom random)
        {
            int goal = SuneungPlayRules.Goals[area];
            if (!free && area == SuneungPlayRules.English)
            {
                return new SuneungPairGame(Shuffled(area, random).Select(q => q.word).ToList(), goal, random);
            }

            if (!free && area == SuneungPlayRules.Inquiry)
            {
                return new SuneungHuntGame(Shuffled(area, random), goal, random);
            }

            bool falls = !free && area == SuneungPlayRules.Korean;
            return new SuneungQuizGame(Items(area, random), goal, falls, free);
        }

        /// <summary>섞은 새 목록을 돌려줘요.</summary>
        public static List<T> Shuffle<T>(IEnumerable<T> source, IRandom random)
        {
            List<T> list = source.ToList();
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }

            return list;
        }
    }
}
