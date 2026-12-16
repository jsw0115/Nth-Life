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

        // 마감 달 장부로 돈이 없이 [5년 보내기]: 카드 없이 그 자리에서 빚으로 끝난 결과 카드가 떠요 (결정 534·543). 이때
        // 저장한 판(조기 종료 early_ended)을 다시 켜면 카드 없이 곧바로 마무리 화면이고 이유가 적혀요.
        [Test]
        public void EndedByDebtSurvivesReload()
        {
            using (TownRig rig = RetiredWithLastMonthLoan(out MemorySaveStore files))
            {
                int age = rig.Session.Age;
                Click(rig, "5년 보내기");
                Assert.That(Title(rig), Is.EqualTo($"{age}세"), "마감 달엔 대출 카드 없이 결과 카드예요");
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

        // 마감 끝 결과 카드의 [확인]은 조기 종료 팝업 없이 마무리 화면이에요: 이유 줄이 있어요 (결정 533·534).
        [Test]
        public void DeadlineEndResultThenFinalWithReason()
        {
            using (TownRig rig = RetiredWithLastMonthLoan(out _))
            {
                int age = rig.Session.Age;
                Click(rig, "5년 보내기");
                Assert.That(Title(rig), Is.EqualTo($"{age}세"), "한 칸도 못 지나서 나이가 같아요");
                Assert.That(Buttons(rig), Is.EqualTo(new[] { "확인" }));
                Click(rig, "확인");
                Assert.That(Title(rig), Is.Null, "다른 카드가 끼지 않아요");
                Assert.That(rig.Get<EarlyEndPopup>("_earlyEnd").gameObject.activeSelf, Is.False, "조기 종료 팝업 없이");
                Assert.That(FinalTexts(rig), Does.Contain("생활비를 못 내서 인생이 끝나요").And.Contain("조기 종료"));
            }
        }

        // 한 칸을 다 보낸 뒤 모자라서 멈추면 그 칸까지의 결과 카드가 먼저고, [확인]을 눌러야 대출 카드가 떠요 (결정 535).
        [Test]
        public void StopAfterWholeSlotShowsResultThenLoanCard()
        {
            using (TownRig rig = Retired(out JobPlay jobs, out _))
            {
                long living = ((RetirementSession)rig.Call("NewRetirement")).Living;
                jobs.School.AddMoney(4 * living - jobs.School.Money); // 첫 칸 월급날 넷은 내고 둘째 칸에서 모자라요
                int age = jobs.School.Age;
                int slots = jobs.School.SlotsDone;
                Click(rig, "5년 보내기");
                Assert.That(jobs.School.SlotsDone - slots, Is.EqualTo(1));
                Assert.That(Title(rig), Is.EqualTo($"{age}세"), "같은 해 안이라 나이를 하나만 적어요");
                Assert.That(Message(rig), Does.Contain("현금 −").And.Contain("생활비 −"));
                Assert.That(Buttons(rig), Is.EqualTo(new[] { "확인" }));
                Click(rig, "확인");
                Assert.That(Title(rig), Is.EqualTo("생활비가 모자라요"));
                Assert.That(Buttons(rig), Is.EqualTo(new[] { "대출 받기", "여기서 끝내기" }));
            }
        }

        // 입원 회복이 있었던 묶음은 한 칸도 못 지나고 멈춰도 결과 카드를 보여 줘요: 회복 줄이 사라지지 않아요.
        [Test]
        public void HospitalStopStillShowsResultCard()
        {
            using (TownRig rig = Retired(out JobPlay jobs, out _))
            {
                jobs.School.ScheduleLeave();
                jobs.School.AddMoney(-jobs.School.Money);
                Click(rig, "5년 보내기");
                Assert.That(Message(rig), Does.Contain("입원해서 회복했어요"));
                Click(rig, "확인");
                Assert.That(Title(rig), Is.EqualTo("생활비가 모자라요"));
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
