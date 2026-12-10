using NthLife.Characters;
using NUnit.Framework;

namespace NthLife.Tests
{
    /// <summary>어른 시절 코인이 해마다 10이고 같은 해를 두 번 주지 않는지 고정해요 (결정 359, 300).</summary>
    public sealed class LifeCoinsTests
    {
        [Test]
        public void AdultYearsPayTen()
        {
            var coins = new LifeCoins();

            Assert.AreEqual(30, coins.ForYears(3));
            Assert.AreEqual(420, coins.ForYears(45), "3년을 이미 받았으니 42년치예요");
            Assert.AreEqual(0, coins.ForYears(45), "같은 해는 두 번 주지 않아요");
            Assert.AreEqual(50, coins.ForEnding());
            Assert.AreEqual(0, coins.ForEnding(), "엔딩은 한 번만이에요");
        }
    }
}
