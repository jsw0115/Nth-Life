using NthLife.Life;
using NUnit.Framework;

namespace NthLife.UI.Tests
{
    /// <summary>
    /// 해 끝에 카드가 뜬 동안 상단 시간 칩이 카드와 같은 때(새 해 첫 칸)를 가리켜요 (결정 527·575). 모의고사 카드는
    /// <see cref="RivalFlowTests"/>에 있어요.
    /// </summary>
    public sealed partial class JobFlowTests
    {
        [Test]
        public void ExamCardChipIsNewYear()
        {
            JobPlay jobs = JobPlay.HighSchoolOnly("female");
            using (TownRig rig = TownRig.WithPlay(jobs, ExamYearWork(jobs)))
            {
                RaiseAtYearEnd(rig);
                Assert.That(CardTitle(rig), Is.Not.Null, "승진 시험 안내 카드");
                rig.AssertTimeChipIsNextSlot("승진 시험 안내 카드");
            }
        }

        [Test]
        public void TransferOfferChipIsNewYear()
        {
            JobPlay jobs = JobPlay.HighSchoolOnly("female");
            using (TownRig rig = TownRig.WithPlay(jobs, OfferPendingWork(jobs)))
            {
                RaiseAtYearEnd(rig);
                Assert.That(CardTitle(rig), Is.Not.Null, "이직 제안 카드");
                rig.AssertTimeChipIsNextSlot("이직 제안 카드");
            }
        }

        [Test]
        public void ProposalCardChipIsNewYear()
        {
            using (TownRig rig = DatingRig(27))
            {
                ProposeAtYearEnd(rig);
                rig.AssertTimeChipIsNextSlot("청혼 카드");
            }
        }

        [Test]
        public void OfflineSummaryChipIsNewYear()
        {
            using (TownRig rig = WorkingRig())
            {
                BackgroundFor(rig, 10 * Minute);
                Assert.That(FamilyTitle(rig), Is.EqualTo(OfflinePresenter.Title), "요약 팝업");
                Assert.That(rig.Loop.Slot, Is.Null, "결산 대기에서 멈췄어요");
                rig.AssertTimeChipIsNextSlot("꺼 둔 동안 요약");
            }
        }

        // 정년 엔딩 카드는 은퇴한 뒤라 칩이 칸과 상관없는 "N세 · 은퇴"예요 (결정 522). 그래도 카드와 같은 때예요.
        [Test]
        public void RetirementEndingChipIsNow()
        {
            JobPlay jobs = EndingFlowTests.Hired(out WorkSession work, 50);
            for (var year = 0; year < 9; year++)
            {
                PrepSlots(jobs);
                work.Settle();
            }

            using (TownRig rig = EndingFlowTests.Rig(jobs, work))
            {
                EndingFlowTests.SettleYear(rig, jobs);
                Assert.That(EndingFlowTests.Message(rig), Does.Contain("정년퇴직"));
                string now = rig.Get<PrototypePresenter>("_presenter").Grade(false).Hud.Time;
                Assert.That(rig.Grade.Hud.TimeText, Is.EqualTo(now).And.EqualTo($"{rig.Session.Age}세 · 은퇴"));
            }
        }

        // "한 해가 지났어요" 순간에도 칩은 새 해 첫 칸이고, 직장 이름은 학기("1학기")가 아니라 "상반기"예요.
        [Test]
        public void YearPassedChipShowsFirstHalf()
        {
            using (TownRig rig = AgedRig(27))
            {
                ReachLastSlot(rig);
                rig.PassDaysUntil(() => rig.Loop.Slot == null);
                Assert.That(rig.Grade.StatusText, Does.StartWith("한 해가 지났어요"));
                rig.AssertTimeChipIsNextSlot("한 해가 지났어요");
                Assert.That(rig.Grade.Hud.TimeText, Does.EndWith(" · 상반기"));
            }
        }

        // 칸 끝(FinishPlaceSlot)·결산 확인처럼 해 끝 마을을 그린 뒤 칸 사이 단계 카드를 띄워요.
        private static void RaiseAtYearEnd(TownRig rig)
        {
            rig.Call("RefreshTown");
            rig.Call("NextSlot");
        }
    }
}
