using NUnit.Framework;
using NthLife.DataModels;

namespace NthLife.UI.Tests
{
    /// <summary>
    /// UnitySaveSerializer 테스트: 값이 JSON을 거쳐 그대로 돌아오고, 없는 필드는 기본값이에요
    /// (저장 설계 7장 "JsonUtility가 없는 필드를 어떻게 다루는지 확인 필요", 결정 85, 299).
    /// </summary>
    public sealed class UnitySaveSerializerTests
    {
        private static SaveData Sample()
        {
            var data = new SaveData();
            data.account.closet.coins = 30;
            data.account.closet.owned.Add("x");
            data.account.closet.equipped = "x";
            data.account.settings.sound_on = false;
            data.account.settings.missed_overtime_accept = true;
            return data;
        }

        [Test]
        public void RoundTrip()
        {
            var serializer = new UnitySaveSerializer();
            SaveData loaded = serializer.FromJson(serializer.ToJson(Sample()));
            Assert.That(loaded.account.closet.coins, Is.EqualTo(30));
            Assert.That(loaded.account.closet.owned, Is.EqualTo(new[] { "x" }));
            Assert.That(loaded.account.closet.equipped, Is.EqualTo("x"));
            Assert.That(loaded.account.settings.sound_on, Is.False);
            Assert.That(loaded.account.settings.missed_overtime_accept, Is.True);
        }

        [Test]
        public void MissingFieldsDefault()
        {
            var serializer = new UnitySaveSerializer();
            SaveData noFlag = serializer.FromJson("{\"account\":{\"settings\":{\"sound_on\":false}}}");
            Assert.That(noFlag.account.settings.missed_overtime_accept, Is.False);
            Assert.That(noFlag.account.settings.sound_on, Is.False);

            SaveData noCloset = serializer.FromJson("{\"account\":{\"settings\":{\"sound_on\":true}}}");
            Assert.That(noCloset.account.closet.coins, Is.EqualTo(0));
            Assert.That(noCloset.account.closet.owned, Is.Empty);
            Assert.That(noCloset.account.closet.equipped, Is.EqualTo(""));
            Assert.That(noCloset.account.rebirth_stones, Is.EqualTo(0));
            Assert.That(noCloset.account.attendance.last_date, Is.EqualTo(""));
            Assert.That(noCloset.account.attendance.streak, Is.EqualTo(0));
            Assert.That(noCloset.account.achievements, Is.Empty);
            Assert.That(noCloset.account.titles, Is.Empty);
            Assert.That(noCloset.account.equipped_title, Is.EqualTo(""));
        }

        [Test]
        public void BrokenJsonReturnsNull()
        {
            Assert.That(new UnitySaveSerializer().FromJson("{not json"), Is.Null);
        }
    }
}
