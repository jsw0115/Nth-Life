using System;
using NUnit.Framework;
using NthLife.Life;

namespace NthLife.Tests
{
    /// <summary>
    /// 주거 장부예요: 사는 곳 단계, 맡긴 보증금, 청년월세, 본가 월말 효과, 쪽지 대기열이에요
    /// (결정 127·435·455~464, 구현계획_주거 Task 2, 인생 초안 4-3). 값은 모두 초안이에요.
    /// </summary>
    public sealed class HousingLedgerTests
    {
        [Test]
        public void StartsAtParents()
        {
            var ledger = new HousingLedger();

            Assert.AreEqual(HomeStage.Parents, ledger.Stage);
            Assert.AreEqual(0L, ledger.Deposit);
            Assert.AreEqual(24, ledger.SubsidyLeft);
            Assert.AreEqual(0, ledger.ParentMonths);
            Assert.IsFalse(ledger.MoveAsked);
            Assert.AreEqual(3, ledger.Credit.Grade);
            Assert.AreEqual(HousingNote.None, ledger.TakeNote());
        }

        [Test]
        public void OneRoomNeedsNoDeposit()
        {
            var ledger = new HousingLedger();

            Assert.IsTrue(ledger.CanMoveTo(HomeStage.OneRoom, 0));
            Assert.AreEqual(0L, ledger.MoveTo(HomeStage.OneRoom, 0));
            Assert.AreEqual(HomeStage.OneRoom, ledger.Stage);
        }

        [Test]
        public void OfficetelNeedsDeposit()
        {
            var ledger = new HousingLedger();

            Assert.IsFalse(ledger.CanMoveTo(HomeStage.Officetel, 9_999_999L));
            Assert.IsTrue(ledger.CanMoveTo(HomeStage.Officetel, 10_000_000L));
            Assert.AreEqual(-10_000_000L, ledger.MoveTo(HomeStage.Officetel, 10_000_000L));
            Assert.AreEqual(10_000_000L, ledger.Deposit);
            Assert.AreEqual(HomeStage.Officetel, ledger.Stage);
        }

        [Test]
        public void MoveBackReturnsDeposit()
        {
            var ledger = new HousingLedger();
            ledger.MoveTo(HomeStage.Officetel, 10_000_000L);

            Assert.AreEqual(10_000_000L, ledger.MoveTo(HomeStage.OneRoom, 0));
            Assert.AreEqual(0L, ledger.Deposit);
            Assert.AreEqual(HomeStage.OneRoom, ledger.Stage);
        }

        [Test]
        public void JeonseCountsOldDeposit()
        {
            var ledger = new HousingLedger();
            ledger.MoveTo(HomeStage.Officetel, 10_000_000L);

            Assert.IsTrue(ledger.CanMoveTo(HomeStage.Jeonse, 190_000_000L));
            // 전세는 모자란 만큼 보증금의 70%(1.4억)까지 빌려요 (결정 462): 돈 + 옛 보증금 + 1.4억 >= 2억이면 돼요.
            Assert.IsTrue(ledger.CanMoveTo(HomeStage.Jeonse, 50_000_000L));
            Assert.IsFalse(ledger.CanMoveTo(HomeStage.Jeonse, 49_999_999L));
            Assert.AreEqual(-190_000_000L, ledger.MoveTo(HomeStage.Jeonse, 190_000_000L));
            Assert.AreEqual(200_000_000L, ledger.Deposit);
            Assert.AreEqual(HomeStage.Jeonse, ledger.Stage);
        }

        [Test]
        public void OwnedOnlyByPurchase()
        {
            var ledger = new HousingLedger();

            Assert.IsFalse(ledger.CanMoveTo(HomeStage.Owned, long.MaxValue / 2));
            Assert.IsFalse(ledger.CanMoveTo(HomeStage.Parents, long.MaxValue / 2));
            Assert.Throws<InvalidOperationException>(() => ledger.MoveTo(HomeStage.Owned, long.MaxValue / 2));
            Assert.AreEqual(HomeStage.Parents, ledger.Stage);
        }

        [Test]
        public void FailedMoveKeepsState()
        {
            var ledger = new HousingLedger();
            ledger.MoveTo(HomeStage.Officetel, 10_000_000L);

            Assert.Throws<InvalidOperationException>(() => ledger.MoveTo(HomeStage.Jeonse, 1L));
            Assert.Throws<InvalidOperationException>(() => ledger.MoveTo(HomeStage.Officetel, 0));

            Assert.AreEqual(HomeStage.Officetel, ledger.Stage);
            Assert.AreEqual(10_000_000L, ledger.Deposit);
        }

        [Test]
        public void SubsidyRules()
        {
            var ledger = new HousingLedger();
            Assert.AreEqual(0, ledger.Subsidy(25));
            Assert.AreEqual(24, ledger.SubsidyLeft);

            ledger.MoveTo(HomeStage.OneRoom, 0);
            Assert.AreEqual(0, ledger.Subsidy(18));
            Assert.AreEqual(200_000, ledger.Subsidy(19));
            Assert.AreEqual(200_000, ledger.Subsidy(34));
            Assert.AreEqual(0, ledger.Subsidy(35));
            Assert.AreEqual(22, ledger.SubsidyLeft);

            ledger.MoveTo(HomeStage.Jeonse, 200_000_000L);
            Assert.AreEqual(0, ledger.Subsidy(25));
            Assert.AreEqual(22, ledger.SubsidyLeft);
        }

        [Test]
        public void PeekNoteLeavesTheQueue()
        {
            var ledger = new HousingLedger();
            Assert.AreEqual(HousingNote.None, ledger.PeekNote());
            ledger.Note(HousingNote.Nag);
            ledger.Note(HousingNote.CreditUp);

            Assert.AreEqual(HousingNote.Nag, ledger.PeekNote());
            Assert.AreEqual(HousingNote.Nag, ledger.PeekNote(), "보기만 해서 그대로예요");
            Assert.AreEqual(HousingNote.Nag, ledger.TakeNote());
            Assert.AreEqual(HousingNote.CreditUp, ledger.PeekNote());
        }

        [Test]
        public void SubsidyEndsAfterTwentyFour()
        {
            var ledger = new HousingLedger();
            ledger.MoveTo(HomeStage.OneRoom, 0);

            for (int i = 0; i < 23; i++)
            {
                Assert.AreEqual(200_000, ledger.Subsidy(25));
            }

            Assert.AreEqual(HousingNote.None, ledger.TakeNote());
            Assert.AreEqual(200_000, ledger.Subsidy(25));
            Assert.AreEqual(0, ledger.SubsidyLeft);
            Assert.AreEqual(0, ledger.Subsidy(25));
            Assert.AreEqual(HousingNote.SubsidyEnded, ledger.TakeNote());
            Assert.AreEqual(HousingNote.None, ledger.TakeNote());
        }

        [Test]
        public void ParentsMonthEnd()
        {
            var ledger = new HousingLedger();

            var first = ledger.MonthEnd();
            var second = ledger.MonthEnd();
            Assert.AreEqual(-1, first.Stamina);
            Assert.AreEqual(0, first.Mental);
            Assert.AreEqual(-1, second.Stamina);
            Assert.AreEqual(0, second.Mental);
            Assert.AreEqual(HousingNote.None, ledger.TakeNote());

            var third = ledger.MonthEnd();
            Assert.AreEqual(-1, third.Stamina);
            Assert.AreEqual(-2, third.Mental);
            Assert.AreEqual(3, ledger.ParentMonths);
            Assert.AreEqual(HousingNote.Nag, ledger.TakeNote());
        }

        [Test]
        public void MonthEndAwayFromParentsIsZero()
        {
            var ledger = new HousingLedger();
            ledger.MonthEnd();
            ledger.MoveTo(HomeStage.OneRoom, 0);

            var month = ledger.MonthEnd();

            Assert.AreEqual(0, month.Stamina);
            Assert.AreEqual(0, month.Mental);
            Assert.AreEqual(1, ledger.ParentMonths);
        }

        [Test]
        public void NotesAreQueuedInOrder()
        {
            var ledger = new HousingLedger();
            ledger.Note(HousingNote.CreditDown);
            ledger.Note(HousingNote.None);
            ledger.Note(HousingNote.CreditUp);

            Assert.AreEqual(HousingNote.CreditDown, ledger.TakeNote());
            Assert.AreEqual(HousingNote.CreditUp, ledger.TakeNote());
            Assert.AreEqual(HousingNote.None, ledger.TakeNote());
        }

        [Test]
        public void AskMoveSetsFlag()
        {
            var ledger = new HousingLedger();

            ledger.AskMove();

            Assert.IsTrue(ledger.MoveAsked);
        }
    }
}
