using System.Collections.Generic;
using System.Linq;
using NthLife.Core;
using NthLife.DataModels;
using NthLife.Life;
using NUnit.Framework;

namespace NthLife.Tests
{
    /// <summary>수능 미니게임 네 가지의 규칙이에요 (게시판 14): 시간, 셈, 한 번만 세기, 시간 제한 없는 방식.</summary>
    public sealed class SuneungGameTests
    {
        private static SuneungBankData[] Data() =>
            new[] { "korean", "math", "english", "inquiry" }.Select(TestData.Suneung).ToArray();

        private static SuneungBank Bank() => new SuneungBank(Data());

        private static SuneungGame Game(int area, bool free = false) => Bank().NewGame(area, free, new SystemRandom(7));

        [Test]
        public void BankIsValidAndBrokenOnesAreReported()
        {
            Assert.That(Bank().Validate(), Is.Null);
            SuneungBankData[] few = Data();
            few[3].questions = few[3].questions.Take(9).ToArray();
            Assert.That(new SuneungBank(few).Validate(), Does.Contain("탐구"));
            SuneungBankData[] broken = Data();
            broken[0].questions[2].options = new[] { "가", "가", "나", "다" };
            Assert.That(new SuneungBank(broken).Validate(), Does.Contain(broken[0].questions[2].id));
            Assert.That(new SuneungBank(Data().Take(3).ToArray()).Validate(), Is.Not.Null);
        }

        [Test]
        public void OptionsAreShuffledAndAnswerFollows()
        {
            SuneungBankData[] data = Data();
            List<SuneungItem> items = Bank().Items(SuneungPlayRules.Math, new SystemRandom(3));
            Assert.That(items.Select(i => i.Prompt), Is.EquivalentTo(data[1].questions.Select(q => q.text)));
            foreach (SuneungItem item in items)
            {
                SuneungQuestionData q = data[1].questions.Single(x => x.text == item.Prompt);
                Assert.That(item.Options[item.Answer], Is.EqualTo(q.options[q.answer_index]));
                Assert.That(item.Options, Is.EquivalentTo(q.options));
            }

            Assert.That(items.Select(i => i.Answer).Distinct().Count(), Is.EqualTo(4), "정답 자리가 고루 섞여요");
        }

        [Test]
        public void EveryThreeQuestionsMixDifficulties()
        {
            List<SuneungQuestionData> deck = Bank().Shuffled(SuneungPlayRules.Korean, new SystemRandom(3));
            string[] mixed = { "easy", "normal", "hard" };
            for (int i = 0; i < 9; i += 3)
            {
                Assert.That(deck.Skip(i).Take(3).Select(q => q.difficulty), Is.EqualTo(mixed));
            }
        }

        [Test]
        public void MathCountsRightMinusWrong()
        {
            var game = (SuneungQuizGame)Game(SuneungPlayRules.Math);
            for (int i = 0; i < 5; i++)
            {
                game.Answer(game.Board, game.Current.Answer);
            }

            game.Answer(game.Board, (game.Current.Answer + 1) % 4);
            Assert.That(new[] { game.Right, game.Wrong }, Is.EqualTo(new[] { 5, 1 }));
            Assert.That(game.Score, Is.EqualTo(50), "(5 − 1) ÷ 8");
        }

        [Test]
        public void TapsOnAnOldQuestionOrAfterTheEndDoNotCount()
        {
            var game = (SuneungQuizGame)Game(SuneungPlayRules.Math);
            int board = game.Board;
            int answer = game.Current.Answer;
            game.Answer(board, answer);
            game.Answer(board, answer);
            Assert.That(game.Right + game.Wrong, Is.EqualTo(1), "한 문항은 한 번이에요");
            game.Tick(SuneungPlayRules.Seconds);
            Assert.That(game.Done, Is.True);
            game.Answer(game.Board, game.Current.Answer);
            Assert.That(game.Right + game.Wrong, Is.EqualTo(1), "끝난 뒤에는 세지 않아요");
        }

        [Test]
        public void SpammingScoresZeroAndScoreStaysWithinHundred()
        {
            var spam = (SuneungQuizGame)Game(SuneungPlayRules.Math);
            for (int i = 0; i < 100; i++)
            {
                spam.Answer(spam.Board, 0);
            }

            Assert.That(spam.Score, Is.LessThanOrEqualTo(10));
            var perfect = (SuneungQuizGame)Game(SuneungPlayRules.Math);
            for (int i = 0; i < 50; i++)
            {
                perfect.Answer(perfect.Board, perfect.Current.Answer);
            }

            Assert.That(perfect.Score, Is.EqualTo(100), "문항을 다 써도 이어지고 100점이 끝이에요");
        }

        [Test]
        public void FallingWordMissesAtTheGround()
        {
            var game = (SuneungQuizGame)Game(SuneungPlayRules.Korean);
            Assert.That(game.Falls, Is.True);
            game.Tick(SuneungPlayRules.FallSeconds / 2);
            Assert.That(game.Fallen, Is.EqualTo(0.5f).Within(0.001f));
            game.Tick(SuneungPlayRules.FallSeconds / 2);
            Assert.That(new[] { game.Board, game.Wrong }, Is.EqualTo(new[] { 1, 1 }));
            Assert.That(game.Fallen, Is.EqualTo(0f));
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void FreeModeHasTenQuestionsAndNoClock(int area)
        {
            var game = (SuneungQuizGame)Game(area, true);
            game.Tick(1000f);
            Assert.That(game.Done, Is.False, "시간이 흘러도 끝나지 않아요");
            for (int i = 0; i < SuneungPlayRules.FreeQuestions; i++)
            {
                Assert.That(game.Current.Options.Distinct().Count(), Is.EqualTo(SuneungBank.Options));
                game.Answer(game.Board, game.Current.Answer);
            }

            Assert.That(game.Done, Is.True);
            Assert.That(game.Score, Is.EqualTo(SuneungPlayRules.FreeMaxScore));
        }

        [Test]
        public void PairsMatchAndDealAgain()
        {
            var game = (SuneungPairGame)Game(SuneungPlayRules.English);
            string first = game.Pictures[0];
            game.PickPicture(0, first);
            game.PickWord(0, game.Pictures[1]);
            Assert.That(new[] { game.Right, game.Wrong }, Is.EqualTo(new[] { 0, 1 }));
            Assert.That(game.Picture ?? game.Word, Is.Null, "틀리면 다시 골라요");
            game.PickWord(0, first);
            game.PickPicture(0, first);
            Assert.That(game.Matched(first), Is.True, "낱말부터 눌러도 돼요");
            game.PickPicture(0, first);
            Assert.That(game.Picture, Is.Null, "맞춘 짝은 다시 못 눌러요");
            foreach (string word in game.Pictures.Skip(1).ToList())
            {
                game.PickPicture(0, word);
                game.PickWord(0, word);
            }

            Assert.That(new[] { game.Board, game.Right }, Is.EqualTo(new[] { 1, 4 }));
            Assert.That(game.Pictures, Has.No.Member(first));
            Assert.That(game.Words, Is.EquivalentTo(game.Pictures));
        }

        [Test]
        public void HuntCountsEachCellOnce()
        {
            var game = (SuneungHuntGame)Game(SuneungPlayRules.Inquiry);
            List<int> targets = Enumerable.Range(0, game.Cells.Count).Where(i => game.Cells[i] == game.Target).ToList();
            Assert.That(game.Cells.Count, Is.EqualTo(12));
            Assert.That(targets.Count, Is.EqualTo(4));
            game.Tap(0, targets[0]);
            game.Tap(0, targets[0]);
            game.Tap(0, Enumerable.Range(0, 12).First(i => !targets.Contains(i)));
            Assert.That(new[] { game.Right, game.Wrong }, Is.EqualTo(new[] { 1, 1 }));
            targets.Skip(1).ToList().ForEach(cell => game.Tap(0, cell));
            Assert.That(new[] { game.Board, game.Right }, Is.EqualTo(new[] { 1, 4 }));
            game.Tap(0, 0);
            Assert.That(game.Right + game.Wrong, Is.EqualTo(5), "지난 판의 누르기는 세지 않아요");
        }
    }
}
