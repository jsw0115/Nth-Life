using NthLife.DataModels;
using NthLife.Life;
using NthLife.Save;
using NthLife.Tests;
using NUnit.Framework;
using static NthLife.UI.Tests.EndingFlowTests;

namespace NthLife.UI.Tests
{
    /// <summary>
    /// 노후의 생활비 대출이 껐다 켜도 이어지는지 게임 흐름으로 봐요 (구현계획_노후생활비 Task 7, 결정 534, L11).
    /// 직장 월급날 쪽은 <see cref="JobFlowTests"/>(JobFlowTests.LivingLoan.cs)에 있어요.
    /// </summary>
    public sealed class LivingLoanFlowTests
    {
        // 돈이 없는 노후 판이에요. 장부는 판 저장 칸에 직접 써서 켜요: 마감 1달 전, 빚 3,000만 원이에요.
        private static TownRig RetiredWithLastMonthLoan(out MemorySaveStore files)
        {
            TownRig first = Retired(out JobPlay jobs, out _);
            jobs.School.AddMoney(-jobs.School.Money);
            first.Call("SaveLife");
            first.Saves.Data.life.finance.living_loan = new LivingLoanSaveData
            {
                balance = 30_000_000, rate = 0.05, due_months = 1, monthly = 600_000, defaulted = false,
            };
            Assert.That(first.Saves.Commit(), Is.True);
            files = first.Files;
            using (first)
            {
                return TownRig.Resumed(files);
            }
        }

        private static LifeData Saved(MemorySaveStore files) => TownRig.NewSaves(files, true).Data.life;

        // 마감 달 장부로 [5년 보내기] → [대출 받기]: 그 월급날에 다 못 갚아 빚으로 끝난 결과 카드가 떠요 (결정 534). 이때
        // 저장한 판(조기 종료 early_ended)을 다시 켜면 카드 없이 곧바로 마무리 화면이고 이유가 적혀요.
        [Test]
        public void EndedByDebtSurvivesReload()
        {
            using (TownRig rig = RetiredWithLastMonthLoan(out MemorySaveStore files))
            {
                Click(rig, "5년 보내기");
                Click(rig, "대출 받기");
                Assert.That(Message(rig), Does.Contain("생활비 대출을 다 못 갚아 인생이 끝나요"));
                Assert.That(Saved(files).school.early_ended, Is.True, "결과 카드를 띄울 때 저장해요");
                using (TownRig again = TownRig.Resumed(files))
                {
                    Assert.That(again.Session.EndedByDebt, Is.True);
                    Assert.That(Title(again), Is.Null, "노후 카드·대출 카드가 아니에요");
                    Assert.That(FinalTexts(again), Does.Contain("생활비를 못 내서 인생이 끝나요").And.Contain("조기 종료"));
                    Assert.That(Saved(files).in_progress, Is.False, "마무리 화면에서 정산해요");
                }
            }
        }

        // 노후에서 대출을 받고 저장해 다시 켜면 장부(빚·남은 달·월 납입·금리)와 돈이 그대로예요 (결정 534).
        [Test]
        public void LoanTakenInOldAgeSurvivesReload()
        {
            using (TownRig rig = Retired(out JobPlay jobs, out _))
            {
                jobs.School.AddMoney(-jobs.School.Money);
                Click(rig, "5년 보내기");
                Click(rig, "대출 받기");
                LivingLoan loan = rig.Get<FinanceSession>("_finance").LivingLoan;
                Assert.That(loan.Balance, Is.GreaterThan(0));
                rig.Call("SaveLife");
                using (TownRig again = TownRig.Resumed(rig.Files))
                {
                    LivingLoan revived = again.Get<FinanceSession>("_finance").LivingLoan;
                    Assert.That((revived.Balance, revived.DueMonths, revived.Monthly, revived.Rate, revived.Defaulted),
                        Is.EqualTo((loan.Balance, loan.DueMonths, loan.Monthly, loan.Rate, loan.Defaulted)));
                    Assert.That(again.Session.Money, Is.EqualTo(jobs.School.Money));
                }
            }
        }

        // 대출 카드가 뜬 채 껐다 켜면 아직 아무것도 빌리지 않은 노후 카드로 돌아가고, 다시 [5년 보내기]면 같은 카드가 떠요 (L11).
        [Test]
        public void CardOpenReloadReturnsToOldAge()
        {
            using (TownRig rig = Retired(out JobPlay jobs, out _))
            {
                jobs.School.AddMoney(-jobs.School.Money);
                Click(rig, "5년 보내기");
                string offer = Message(rig);
                Assert.That(Title(rig), Is.EqualTo("생활비가 모자라요"));
                rig.Call("SaveLife");
                using (TownRig again = TownRig.Resumed(rig.Files))
                {
                    Assert.That(Title(again), Is.EqualTo("노후"));
                    Assert.That(again.Get<FinanceSession>("_finance").LivingLoan.IsOpen, Is.False, "아직 안 빌렸어요");
                    Click(again, "5년 보내기");
                    Assert.That((Title(again), Message(again)), Is.EqualTo(("생활비가 모자라요", offer)));
                }
            }
        }
    }
}
