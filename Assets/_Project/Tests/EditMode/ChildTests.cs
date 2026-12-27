using System;
using System.Collections.Generic;
using NUnit.Framework;
using NthLife.Life;

namespace NthLife.Tests
{
    /// <summary>자녀·육아휴직 급여·아이 이름 규칙이에요 (구현계획_가족 Task 6, 결정 437·447·472·473·480). 값은 모두 초안이에요.</summary>
    public sealed class ChildTests
    {
        // 생일은 태어난 칸(BornSlot) 안의 하루예요. 낮인 날이고, 같은 BornSlot이면 늘 같은 날이에요 (작업 F, 초안).
        [Test]
        public void BirthdayIsAnAwakeDayOfTheBornSlot()
        {
            for (var born = 0; born < 200; born++)
            {
                var child = new Child("하늘", Sex.Girl, born);
                int slot = born % GameCalendar.SlotsPerYear;
                (int month, int day) = GameCalendar.Date(slot, child.BirthdayInSlot);

                Assert.That(month, Is.EqualTo(new[] { 3, 7, 9, 1 }[slot]), "칸 " + born);
                Assert.That(day, Is.InRange(2, 21), "칸 " + born);
                Assert.That(new Child("바다", Sex.Boy, born).BirthdayInSlot, Is.EqualTo(child.BirthdayInSlot));
            }
        }

        // 친구는 2~19살 생일에만 놀러 와요. 아기와 어른 자녀에게는 안 와요 (작업 F, 초안).
        [TestCase(-1, false)]
        [TestCase(0, false)]
        [TestCase(1, false)]
        [TestCase(2, true)]
        [TestCase(19, true)]
        [TestCase(20, false)]
        public void FriendComesFromTwoToNineteen(int age, bool comes)
        {
            var child = new Child("하늘", Sex.Girl, 10);
            int slotsDone = 10 + age * GameCalendar.SlotsPerYear;

            Assert.That(child.HasFriendOver(slotsDone, child.BirthdayInSlot), Is.EqualTo(comes));
            Assert.That(child.HasFriendOver(slotsDone, child.BirthdayInSlot + 1), Is.False, "다음 날");
            Assert.That(child.HasFriendOver(slotsDone + 1, child.BirthdayInSlot), Is.False, "다른 칸");
        }

        // 칸 10에 태어난 아이: 달력 4칸이 1년이에요 (결정 480).
        [Test]
        public void ParentBenefitSteps()
        {
            var child = new Child("하늘", Sex.Girl, 10);

            Assert.AreEqual(0, child.AgeAt(13));
            Assert.AreEqual(1, child.AgeAt(14));
            for (int slot = 10; slot <= 13; slot++)
            {
                Assert.AreEqual(1_000_000, child.Benefit(slot), "칸 " + slot);
            }

            for (int slot = 14; slot <= 17; slot++)
            {
                Assert.AreEqual(500_000, child.Benefit(slot), "칸 " + slot);
            }

            Assert.AreEqual(0, child.Benefit(18));
            Assert.AreEqual(0, child.Benefit(200));
        }

        [Test]
        public void ChildAgeNotes()
        {
            var child = new Child("하늘", Sex.Girl, 10);
            var noted = new List<int>();
            for (int slot = 10; slot < 10 + 120; slot++)
            {
                if (child.PassSlot(slot, new FakeRandom()) == FamilyNote.ChildAge)
                {
                    noted.Add(slot);
                }
            }

            CollectionAssert.AreEqual(new[] { 42, 78, 90 }, noted);
            Assert.IsFalse(child.MarryRolled);
        }

        [Test]
        public void ThirtyRollsMarriageOnce()
        {
            var married = new Child("하늘", Sex.Girl, 10);
            Assert.AreEqual(FamilyNote.Grandchild, married.PassSlot(130, new FakeRandom(0.4)));
            Assert.IsTrue(married.Married);
            Assert.IsTrue(married.MarryRolled);
            var again = new FakeRandom(0.4);
            Assert.AreEqual(FamilyNote.None, married.PassSlot(131, again));
            Assert.AreEqual(1, again.Remaining);

            var single = new Child("바다", Sex.Boy, 10);
            Assert.AreEqual(FamilyNote.None, single.PassSlot(130, new FakeRandom(0.6)));
            Assert.IsFalse(single.Married);
            Assert.IsTrue(single.MarryRolled);
            Assert.AreEqual(FamilyNote.None, single.PassSlot(134, new FakeRandom(0.0)));
            Assert.IsFalse(single.Married);
        }

        [Test]
        public void LeavePayCaps()
        {
            Assert.AreEqual(2_500_000, ParentalLeave.MonthlyPay(3_000_000, 1));
            Assert.AreEqual(2_500_000, ParentalLeave.MonthlyPay(3_000_000, 3));
            Assert.AreEqual(2_000_000, ParentalLeave.MonthlyPay(3_000_000, 4));
            Assert.AreEqual(2_000_000, ParentalLeave.MonthlyPay(3_000_000, 5));
            Assert.AreEqual(1_600_000, ParentalLeave.MonthlyPay(3_000_000, 7));
            Assert.AreEqual(1_600_000, ParentalLeave.MonthlyPay(3_000_000, 12));
            Assert.AreEqual(2_000_000, ParentalLeave.MonthlyPay(2_000_000, 1));
            Assert.AreEqual(1_600_000, ParentalLeave.MonthlyPay(1_600_000, 9));
            Assert.AreEqual(1_000_000, ParentalLeave.MonthlyPay(1_000_000, 9));
            Assert.Throws<ArgumentOutOfRangeException>(() => ParentalLeave.MonthlyPay(3_000_000, 0));
        }

        [Test]
        public void LeaveSlotsByOption()
        {
            Assert.AreEqual(0, ParentalLeave.Slots(0));
            Assert.AreEqual(1, ParentalLeave.Slots(1));
            Assert.AreEqual(2, ParentalLeave.Slots(2));
            Assert.AreEqual(4, ParentalLeave.Slots(3));
            Assert.Throws<ArgumentOutOfRangeException>(() => ParentalLeave.Slots(4));
        }

        [Test]
        public void ChildNamesAreValidAndUnique()
        {
            Assert.AreEqual(30, ChildNames.All.Count);
            CollectionAssert.AllItemsAreUnique(ChildNames.All);
            foreach (string name in ChildNames.All)
            {
                Assert.DoesNotThrow(() => ChildNames.Check(name), name);
            }
        }

        [Test]
        public void PickIsUnique()
        {
            var picked = ChildNames.Pick(new FakeRandom(), 3);
            Assert.AreEqual(3, picked.Count);
            CollectionAssert.AllItemsAreUnique(picked);
            Assert.AreEqual(30, ChildNames.Pick(new FakeRandom(), 30).Count);
            Assert.Throws<ArgumentOutOfRangeException>(() => ChildNames.Pick(new FakeRandom(), 31));
        }

        // 형제의 이름은 다시 나오지 않아요 (묶음 B 최종 검토).
        [Test]
        public void PickSkipsTakenNames()
        {
            var picked = ChildNames.Pick(new FakeRandom(), 3, new[] { "하늘", "나무" });
            CollectionAssert.AreEqual(new[] { "바다", "보람", "다온" }, picked);
            Assert.AreEqual(28, ChildNames.Pick(new FakeRandom(), 28, new[] { "하늘", "나무" }).Count);
        }
    }
}
