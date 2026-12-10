using NUnit.Framework;
using NthLife.DataModels;
using NthLife.Tests;

namespace NthLife.UI.Tests
{
    /// <summary>
    /// 판 세이브 칸이 JsonUtility를 거쳐도 그대로 돌아오는지 확인해요 (구현계획_저장 S15).
    /// 중첩 칸은 null이 될 수 없고, 있고 없음은 has_* 표시로, 긴 정수·배열은 길이를 지켜야 해요.
    /// </summary>
    public sealed class LifeSaveJsonTests
    {
        private static SaveData RoundTrip(SaveData data)
        {
            var serializer = new UnitySaveSerializer();
            return serializer.FromJson(serializer.ToJson(data));
        }

        [Test]
        public void NestedSlotsThroughJson()
        {
            SaveData loaded = RoundTrip(new SaveData());
            Assert.That(loaded.life.job.season.has_current, Is.False);
            Assert.That(loaded.life.town.queued, Is.EqualTo(-1));
            Assert.That(loaded.life.work_life.last_weekend_work, Is.EqualTo(""));
            Assert.That(loaded.life.job.season.current, Is.Not.Null);
            LifeSaveAssert.IsFresh(loaded.life);
        }

        [Test]
        public void MissingLifeFieldsDefault()
        {
            var serializer = new UnitySaveSerializer();
            SaveData old = serializer.FromJson("{\"life\":{\"age\":17,\"career\":{\"performance\":5}}}");
            Assert.That(old.life.age, Is.EqualTo(17));
            Assert.That(old.life.career.performance, Is.EqualTo(5L));
            Assert.That(old.life.in_progress, Is.False);
            Assert.That(old.life.town.queued, Is.EqualTo(-1));
            LifeSaveAssert.IsFresh(old.life.school_slot);
            LifeSaveAssert.IsFresh(old.life.finance);
        }

        [Test]
        public void LongsAndArraysThroughJson()
        {
            var data = new SaveData();
            data.life.school.money = 3_000_000_000L;
            data.life.school.growth_carry[8] = 0.25;
            data.life.finance.stock.closed[129] = 4_000_000_000L;
            data.life.work_life.weekend_days.AddRange(new[] { "2026-12-05", "2026-12-06" });
            SaveData loaded = RoundTrip(data);
            Assert.That(loaded.life.school.money, Is.EqualTo(3_000_000_000L));
            Assert.That(loaded.life.school.growth_carry, Has.Length.EqualTo(9));
            Assert.That(loaded.life.school.growth_carry[8], Is.EqualTo(0.25));
            Assert.That(loaded.life.finance.stock.closed, Has.Length.EqualTo(130));
            Assert.That(loaded.life.finance.stock.closed[129], Is.EqualTo(4_000_000_000L));
            Assert.That(loaded.life.work_life.weekend_days, Is.EqualTo(new[] { "2026-12-05", "2026-12-06" }));
        }

        [Test]
        public void FlagsAndListsThroughJson()
        {
            var data = new SaveData();
            data.life.in_progress = true;
            data.life.job.season.has_current = true;
            data.life.job.season.current.has_interview = true;
            var item = new QuizItemSaveData { question_id = "q1", answer_index = 2 };
            data.life.job.season.current.interview.items.Add(item);
            SaveData loaded = RoundTrip(data);
            Assert.That(loaded.life.in_progress, Is.True);
            Assert.That(loaded.life.job.season.has_current, Is.True);
            Assert.That(loaded.life.job.season.current.interview.items, Has.Count.EqualTo(1));
            Assert.That(loaded.life.job.season.current.interview.items[0].answer_index, Is.EqualTo(2));
        }
    }
}
