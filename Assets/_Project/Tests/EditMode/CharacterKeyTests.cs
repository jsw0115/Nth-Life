using NUnit.Framework;
using NthLife.Characters;
using NthLife.Life;

namespace NthLife.Tests
{
    /// <summary>
    /// 성별 저장과 캐릭터 그림 이름 규칙이에요 (아트 가이드 4장).
    /// </summary>
    public sealed class CharacterKeyTests
    {
        private static SchoolLifeSession NewSession()
        {
            return new SchoolLifeSession(TestData.Choices(), TestData.Schools(), TestData.Rules(), new FakeRandom());
        }

        [TestCase("male", "elementary", "male_elementary")]
        [TestCase("female", "middle", "female_middle")]
        public void KeyJoinsGenderAndStage(string gender, string stage, string expected)
        {
            Assert.That(CharacterKeys.For(gender, stage), Is.EqualTo(expected));
        }

        [TestCase(null, "middle")]
        [TestCase("", "middle")]
        [TestCase("other", "middle")]
        [TestCase("male", null)]
        [TestCase("male", "")]
        public void KeyIsNullWhenUnknown(string gender, string stage)
        {
            Assert.That(CharacterKeys.For(gender, stage), Is.Null);
        }

        [Test]
        public void SessionKeepsGenderUntilNextStart()
        {
            SchoolLifeSession session = NewSession();
            session.Start(2, "female", TestData.GeneralHigh);
            Assert.That(session.Gender, Is.EqualTo("female"));
            session.Start(2, "male", TestData.GeneralHigh);
            Assert.That(session.Gender, Is.EqualTo("male"));
        }

        [Test]
        public void SessionGenderIsEmptyWhenNotGiven()
        {
            SchoolLifeSession session = NewSession();
            session.Start(2, "female", TestData.GeneralHigh);
            session.Start(2, null, TestData.GeneralHigh);
            Assert.That(session.Gender, Is.Null);
        }
    }
}
