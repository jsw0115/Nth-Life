using System;
using System.Collections.Generic;
using NUnit.Framework;
using NthLife.Core;
using NthLife.DataModels;
using NthLife.Life;

namespace NthLife.Tests
{
    /// <summary>소꿉친구 라이벌 값이에요 (WU-21, 결정 514~517).</summary>
    public sealed class RivalTests
    {
        [Test]
        public void ScoreStaysInRange()
        {
            var random = new SystemRandom(1);
            var scores = new List<int>();
            var genders = new HashSet<string>();
            for (int i = 0; i < 1000; i++)
            {
                Rival rival = Rival.Roll(random, ChildNames.All, "");
                scores.Add(rival.Score);
                genders.Add(rival.Gender);
            }

            scores.Sort();
            Assert.That(scores[0], Is.EqualTo(20));
            Assert.That(scores[scores.Count - 1], Is.EqualTo(50));
            Assert.That(genders, Is.EquivalentTo(new[] { "male", "female" }));
        }

        [Test]
        public void MockIsSeventyPercent()
        {
            Rival rival = Rival.From(new RivalSaveData { name = "바다", score = 45 });
            Assert.That(rival.MockScore, Is.EqualTo(SuneungSystem.Estimate(32)), "실력 45의 70%로 본 모의고사 (게시판 14)");
        }

        [Test]
        public void NameIsNotMine()
        {
            // FakeRandom.Next는 늘 0이라, 안 거르면 첫 이름 "하늘"이 뽑혀요.
            Assert.That(Rival.Roll(new FakeRandom(), ChildNames.All, "하늘").Name, Is.EqualTo("바다"));
            var random = new SystemRandom(2);
            for (int i = 0; i < 100; i++)
            {
                Rival rival = Rival.Roll(random, ChildNames.All, "하늘");
                Assert.That(rival.Known, Is.True);
                Assert.That(rival.Name, Is.Not.EqualTo("하늘"));
            }
        }

        [Test]
        public void EmptyPoolMeansNoRival()
        {
            Assert.That(Rival.Roll(new FakeRandom(), Array.Empty<string>(), "").Known, Is.False);
            Assert.That(Rival.Roll(new FakeRandom(), new[] { "하늘" }, "하늘").Known, Is.False);
        }

        [Test]
        public void SaveValuesComeBack()
        {
            var data = new RivalSaveData { name = "바다", gender = "female", score = 41, seen = 1 };
            LifeSaveAssert.AreSame(data, Rival.From(data).ToSave());
        }

        [Test]
        public void OldSaveHasNoRival()
        {
            SaveData old = new TestSaveSerializer().FromJson("{\"life\":{\"in_progress\":true}}");
            Assert.That(old.life.rival.name, Is.EqualTo(""));
            Assert.That(Rival.From(old.life.rival).Known, Is.False);
        }
    }
}
