using System;
using System.Linq;
using NthLife.Characters;
using NthLife.DataModels;
using NUnit.Framework;

namespace NthLife.Tests
{
    /// <summary>업적 18개 표와 한 번만 주는 장부 (결정 6, 32, 콘텐츠 목록 4장).</summary>
    public sealed class AchievementBookTests
    {
        [Test]
        public void TableMatchesContentList()
        {
            Assert.AreEqual(18, AchievementTable.All.Count);
            for (int i = 0; i < 18; i++)
            {
                Assert.AreEqual("ACH-" + (i + 1).ToString("00"), AchievementTable.All[i].Id);
            }

            Assert.AreEqual(52, AchievementTable.All.Sum(row => row.Stones));
            string[] titled = AchievementTable.All.Where(row => row.Title != null).Select(row => row.Id).ToArray();
            CollectionAssert.AreEqual(new[] { "ACH-01", "ACH-02", "ACH-03", "ACH-04", "ACH-14", "ACH-17" }, titled);
            Assert.AreEqual("회사의 등불", AchievementTable.Find("ACH-01").Name);
            Assert.AreEqual(AchievementTable.Find("ACH-14").Name, AchievementTable.Find("ACH-14").Title);
            Assert.IsNull(AchievementTable.Find("ACH-99"));
        }

        [Test]
        public void GrantOnce()
        {
            var account = new AccountData();
            var book = new AchievementBook(account);

            AchievementRow row = book.Grant(AchievementTable.CompanyLamp);

            Assert.AreEqual("ACH-01", row.Id);
            Assert.AreEqual(5, account.rebirth_stones);
            CollectionAssert.AreEqual(new[] { "회사의 등불" }, book.Titles);
            Assert.IsTrue(book.Has("ACH-01"));
            Assert.AreEqual(1, book.Count);

            Assert.IsNull(book.Grant("ACH-01"));
            Assert.AreEqual(5, account.rebirth_stones);
            Assert.AreEqual(1, book.Titles.Count);
            Assert.AreEqual(1, book.Count);
        }

        [Test]
        public void GrantNoTitle()
        {
            var account = new AccountData();
            var book = new AchievementBook(account);

            book.Grant(AchievementTable.FirstPay);

            Assert.AreEqual(1, account.rebirth_stones);
            Assert.AreEqual(0, book.Titles.Count);
            Assert.IsTrue(book.Has("ACH-05"));
            Assert.IsFalse(book.Has("ACH-01"));
        }

        // 받은 칭호만 달 수 있어요. 업적 이름이어도 칭호가 아니면(첫 월급) 안 돼요 (결정 381).
        [Test]
        public void WearOwnedOnly()
        {
            var account = new AccountData();
            var book = new AchievementBook(account);
            Assert.IsFalse(book.Wear("회사의 등불"));
            Assert.AreEqual("", book.WornTitle);

            book.Grant(AchievementTable.CompanyLamp);
            Assert.IsTrue(book.Wear("회사의 등불"));
            Assert.AreEqual("회사의 등불", book.WornTitle);
            Assert.AreEqual("회사의 등불", account.equipped_title);

            book.Grant(AchievementTable.FirstPay);
            Assert.IsFalse(book.Wear("첫 월급"));
            Assert.AreEqual("회사의 등불", book.WornTitle, "못 단 칭호는 단 칭호를 바꾸지 않아요");
            book.TakeOff();
            Assert.AreEqual("", book.WornTitle);
        }

        [Test]
        public void UnknownIdThrows()
        {
            var book = new AchievementBook(new AccountData());
            Assert.Throws<ArgumentException>(() => book.Grant("ACH-99"));
        }

        [Test]
        public void LockedRowsNameWu()
        {
            AchievementRow[] locked = AchievementTable.All.Where(row => row.TurnedOnBy != null).ToArray();

            CollectionAssert.AreEqual(
                new[] { "ACH-04", "ACH-07", "ACH-09", "ACH-14", "ACH-17", "ACH-18" },
                locked.Select(row => row.Id).ToArray());
            CollectionAssert.AreEqual(
                new[] { "확인 필요", "WU-08", "WU-07", "WU-15", "WU-14·15", "WU-13" },
                locked.Select(row => row.TurnedOnBy).ToArray());
        }
    }
}
