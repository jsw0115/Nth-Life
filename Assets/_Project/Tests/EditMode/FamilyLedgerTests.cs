using System;
using NUnit.Framework;
using NthLife.Life;

namespace NthLife.Tests
{
    /// <summary>
    /// 직장 시기 연애·청혼·결혼·비혼 장부예요 (결정 436·446·469·471, 구현계획_가족 Task 1). 값은 모두 초안이에요.
    /// </summary>
    public sealed class FamilyLedgerTests
    {
        private static FamilyLedger Dating(bool office)
        {
            var ledger = new FamilyLedger();
            ledger.RollSlot(new FakeRandom(0.0, office ? 0.0 : 0.9));
            return ledger;
        }

        [Test]
        public void StartsSingle()
        {
            var ledger = new FamilyLedger();

            Assert.AreEqual(Relation.Single, ledger.Relation);
            Assert.AreEqual(0, ledger.Breakups);
            Assert.AreEqual(SpouseJob.None, ledger.Spouse);
        }

        [Test]
        public void TakeOverDating()
        {
            var ledger = new FamilyLedger();

            ledger.TakeOver(true, 2);

            Assert.AreEqual(Relation.Dating, ledger.Relation);
            Assert.AreEqual(2, ledger.Breakups);
            Assert.IsFalse(ledger.Office);
        }

        [Test]
        public void MeetSplitsOffice()
        {
            var office = new FamilyLedger();
            Assert.AreEqual(FamilyNote.MetOffice, office.RollSlot(new FakeRandom(0.0, 0.4)));
            Assert.IsTrue(office.Office);

            var outside = new FamilyLedger();
            Assert.AreEqual(FamilyNote.Met, outside.RollSlot(new FakeRandom(0.0, 0.6)));
            Assert.IsFalse(outside.Office);

            var none = new FamilyLedger();
            var random = new FakeRandom(0.99, 0.0);
            Assert.AreEqual(FamilyNote.None, none.RollSlot(random));
            Assert.AreEqual(1, random.Remaining);
            Assert.AreEqual(Relation.Single, none.Relation);
        }

        // 취준 해(직장이 없음)에는 사내 연애가 없어요: 만나면 늘 사외이고 사내 굴림을 하지 않아요 (결정 475).
        [Test]
        public void JobSearchMeetIsNeverOffice()
        {
            var ledger = new FamilyLedger();
            var random = new FakeRandom(0.0, 0.4);

            Assert.AreEqual(FamilyNote.Met, ledger.RollSlot(random, false));
            Assert.IsFalse(ledger.Office);
            Assert.AreEqual(1, random.Remaining, "만남 굴림 하나만 써요");
        }

        // 취준 해에 사내 연애가 끝나면 그냥 이별이에요: 깎을 실적이 없어요 (결정 475).
        [Test]
        public void JobSearchOfficeBreakupIsOrdinary()
        {
            var ledger = Dating(true);

            Assert.AreEqual(FamilyNote.BrokeUp, ledger.RollSlot(new FakeRandom(0.0), false));
            Assert.IsFalse(ledger.Office);
            Assert.AreEqual(1, ledger.Breakups);
        }

        // 신혼집 카드 표시는 결혼했을 때만 켤 수 있고, 끄면 꺼져요 (결정 476).
        [Test]
        public void HoneymoonDueOnlyWhenMarried()
        {
            var ledger = Dating(false);
            Assert.Throws<InvalidOperationException>(() => ledger.SetHoneymoonDue(true));
            ledger.Marry(Career.Office, new FakeRandom(0.9));

            ledger.SetHoneymoonDue(true);
            Assert.IsTrue(ledger.HoneymoonDue);
            ledger.SetHoneymoonDue(false);
            Assert.IsFalse(ledger.HoneymoonDue);
        }

        [Test]
        public void BreakupCounts()
        {
            var outside = Dating(false);
            Assert.AreEqual(FamilyNote.BrokeUp, outside.RollSlot(new FakeRandom(0.0)));
            Assert.AreEqual(Relation.Single, outside.Relation);
            Assert.AreEqual(1, outside.Breakups);

            var office = Dating(true);
            Assert.AreEqual(FamilyNote.BrokeUpOffice, office.RollSlot(new FakeRandom(0.0)));
            Assert.IsFalse(office.Office);
            Assert.AreEqual(1, office.Breakups);

            var stay = Dating(false);
            Assert.AreEqual(FamilyNote.None, stay.RollSlot(new FakeRandom(0.99)));
            Assert.AreEqual(Relation.Dating, stay.Relation);
        }

        [Test]
        public void ProposalAgeBounds()
        {
            var ledger = Dating(false);
            var random = new FakeRandom(0.0, 0.0, 0.0);

            Assert.IsFalse(ledger.RollProposal(25, random));
            Assert.AreEqual(3, random.Remaining);
            Assert.IsTrue(ledger.RollProposal(26, random));
            ledger.Postpone();
            Assert.IsTrue(ledger.RollProposal(34, random));
            ledger.Postpone();
            Assert.IsFalse(ledger.RollProposal(35, random));
            Assert.AreEqual(1, random.Remaining);
        }

        [Test]
        public void ProposalChanceOffice()
        {
            Assert.IsFalse(Dating(false).RollProposal(30, new FakeRandom(0.5)));
            Assert.IsTrue(Dating(true).RollProposal(30, new FakeRandom(0.5)));
        }

        [Test]
        public void ProposalNeedsDatingAndNoCard()
        {
            var single = new FamilyLedger();
            var random = new FakeRandom(0.0);
            Assert.IsFalse(single.RollProposal(30, random));
            Assert.AreEqual(1, random.Remaining);

            var ledger = Dating(false);
            Assert.IsTrue(ledger.RollProposal(30, new FakeRandom(0.0)));
            Assert.IsTrue(ledger.ProposalDue);
            Assert.IsFalse(ledger.RollProposal(30, random));
            Assert.AreEqual(1, random.Remaining);
        }

        [Test]
        public void MarryAndPostpone()
        {
            var ledger = Dating(true);
            ledger.RollProposal(30, new FakeRandom(0.0));
            ledger.Marry(Career.Developer, new FakeRandom());

            Assert.AreEqual(SpouseJob.Developer, ledger.Spouse);
            Assert.AreEqual(Relation.Married, ledger.Relation);
            Assert.IsFalse(ledger.ProposalDue);
            Assert.IsFalse(ledger.Office);

            var other = Dating(true);
            other.Marry(Career.Office, new FakeRandom());
            Assert.AreEqual(SpouseJob.Office, other.Spouse);

            var later = Dating(false);
            Assert.IsTrue(later.RollProposal(30, new FakeRandom(0.0)));
            later.Postpone();
            Assert.IsFalse(later.ProposalDue);
            Assert.AreEqual(Relation.Dating, later.Relation);
            Assert.IsTrue(later.RollProposal(31, new FakeRandom(0.0)));
        }

        [Test]
        public void MarryOutsideRollsSpouseJob()
        {
            var developer = Dating(false);
            developer.Marry(Career.Office, new FakeRandom(0.4));
            Assert.AreEqual(SpouseJob.Developer, developer.Spouse);

            var office = Dating(false);
            office.Marry(Career.Developer, new FakeRandom(0.6));
            Assert.AreEqual(SpouseJob.Office, office.Spouse);
        }

        [Test]
        public void MarryNeedsDating()
        {
            var ledger = new FamilyLedger();

            Assert.Throws<InvalidOperationException>(() => ledger.Marry(Career.Developer, new FakeRandom()));
        }

        [Test]
        public void OfficeBreakupClearsProposal()
        {
            var ledger = Dating(true);
            Assert.IsTrue(ledger.RollProposal(30, new FakeRandom(0.0)));

            Assert.AreEqual(FamilyNote.BrokeUpOffice, ledger.RollSlot(new FakeRandom(0.0)));

            Assert.IsFalse(ledger.ProposalDue);
        }

        [Test]
        public void StayUnmarriedWhileSingle()
        {
            var ledger = new FamilyLedger();

            ledger.StayUnmarried();

            Assert.AreEqual(Relation.Unmarried, ledger.Relation);
        }

        [Test]
        public void MarryFromMarriedOrUnmarriedThrows()
        {
            var married = Dating(false);
            married.Marry(Career.Developer, new FakeRandom(0.0));
            var unmarried = new FamilyLedger();
            unmarried.StayUnmarried();

            Assert.Throws<InvalidOperationException>(() => married.Marry(Career.Office, new FakeRandom()));
            Assert.Throws<InvalidOperationException>(() => unmarried.Marry(Career.Office, new FakeRandom()));
        }

        [Test]
        public void UnmarriedStopsRolls()
        {
            var ledger = Dating(false);
            ledger.StayUnmarried();
            var random = new FakeRandom(0.0, 0.0);

            Assert.AreEqual(Relation.Unmarried, ledger.Relation);
            Assert.AreEqual(FamilyNote.None, ledger.RollSlot(random));
            Assert.IsFalse(ledger.RollProposal(30, random));
            Assert.AreEqual(2, random.Remaining);

            var married = Dating(false);
            married.Marry(Career.Developer, new FakeRandom(0.0));
            Assert.Throws<InvalidOperationException>(() => married.StayUnmarried());
        }
    }
}
