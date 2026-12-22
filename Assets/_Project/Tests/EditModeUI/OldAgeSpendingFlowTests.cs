using System.Collections.Generic;
using System.Linq;
using NthLife.DataModels;
using NthLife.Gauges;
using NthLife.Life;
using NUnit.Framework;
using static NthLife.UI.Tests.EndingFlowTests;

namespace NthLife.UI.Tests
{
    /// <summary>노후 카드의 생활비 고르기, 자녀 도움, 빚이 남은 마무리를 게임 흐름으로 봐요 (게시판 77).</summary>
    public sealed class OldAgeSpendingFlowTests
    {
        private const string HelpTitle = "자녀가 도와줘요";
        private const string LoanTitle = EndingPresenter.LoanTitle;

        // 생활비 버튼 → 단계마다 떨어지는 나이 → 고르면 노후 카드의 생활비가 바뀌고, 껐다 켜도 남아요.
        [Test]
        public void PickingSpendingChangesCardAndIsSaved()
        {
            using (TownRig rig = Retired(out JobPlay jobs, out _))
            {
                jobs.School.AddMoney(200_000_000 - jobs.School.Money);
                rig.Call("NextSlot");
                RetirementSession session = Session(rig);
                long full = session.Living;
                RetireActivity[] picks = { RetireActivity.HealthCare, RetireActivity.Hobby, RetireActivity.HomeRest };
                string age = $"{session.RunOutAge(picks)}세에 돈이 떨어져요";
                Assert.That(SpendingButton(rig), Is.EqualTo("생활비 100% · " + age));
                Click(rig, SpendingButton(rig));
                Assert.That(Title(rig), Is.EqualTo("생활비 고르기"));
                Assert.That(Message(rig), Does.Contain($"{UiText.Number(full)}원").And.Contain("해마다 멘탈 −2"));
                Assert.That(Buttons(rig)[0], Is.EqualTo("지금처럼 100% · " + age));
                Click(rig, Buttons(rig)[2]);
                Assert.That(Message(rig), Does.Contain($"생활비 월 {UiText.Number(full * 60 / 100)}원"));
                Assert.That(SpendingButton(rig), Does.StartWith("생활비 60% · "));
                AssertSameAfterReload(rig, $"생활비 월 {UiText.Number(full * 60 / 100)}원");
            }
        }

        private static void AssertSameAfterReload(TownRig rig, string living)
        {
            using (TownRig again = TownRig.Resumed(rig.Files))
            {
                Assert.That(Message(again), Does.Contain(living));
                Assert.That(SpendingButton(again), Is.EqualTo(SpendingButton(rig)));
            }
        }

        [Test]
        public void BackKeepsSpending()
        {
            using (TownRig rig = Retired(out _, out _))
            {
                Click(rig, SpendingButton(rig));
                Click(rig, "돌아가기");
                Assert.That(Title(rig), Is.EqualTo("노후"));
                Assert.That(Finance(rig).SpendingLevel, Is.Zero);
            }
        }

        // 돈이 모자라면 대출 카드보다 자녀 도움이 먼저예요. 받은 돈으로 이어 가고, 그다음부터는 대출 카드예요.
        [Test]
        public void ChildHelpsOnceBeforeTheLoan()
        {
            using (TownRig rig = PoorWithChild(out JobPlay jobs))
            {
                Click(rig, "5년 보내기");
                Assert.That(Title(rig), Is.EqualTo(HelpTitle));
                Assert.That(Message(rig), Does.Contain("하늘이").And.Contain("30,000,000원"));
                Assert.That(jobs.School.Money, Is.Zero, "누르기 전에는 안 받아요");
                Click(rig, "고마워");
                Assert.That(Finance(rig).ChildHelped, Is.True);
                Assert.That(Title(rig), Is.Not.EqualTo(HelpTitle));
                CloseUntilShort(rig, jobs);
                Assert.That(Title(rig), Is.EqualTo(LoanTitle), "두 번째부터는 대출이에요");
            }
        }

        // 노후 카드와 결과 카드를 넘기며 돈이 모자랄 때까지 보내요. 도움 뒤에 바로 모자라면 이미 대출 카드예요.
        private static void CloseUntilShort(TownRig rig, JobPlay jobs)
        {
            for (var i = 0; i < 12 && Title(rig) != LoanTitle && Title(rig) != HelpTitle; i++)
            {
                if (Title(rig) == "노후")
                {
                    jobs.School.AddMoney(-jobs.School.Money);
                }

                Click(rig, Title(rig) == "노후" ? Buttons(rig).Single(b => b.EndsWith("년 보내기")) : Buttons(rig)[0]);
            }
        }

        // 도움 카드가 뜬 채 껐다 켜면 아직 안 받은 노후 카드이고, 이어 보내면 다시 물어요.
        [Test]
        public void HelpCardOpenReloadAsksAgain()
        {
            using (TownRig rig = PoorWithChild(out JobPlay jobs))
            {
                Click(rig, "5년 보내기");
                Assert.That(Title(rig), Is.EqualTo(HelpTitle));
                using (TownRig again = TownRig.Resumed(rig.Files))
                {
                    Assert.That((Title(again), again.Session.Money), Is.EqualTo(("노후", 0L)));
                    Click(again, "5년 보내기");
                    Assert.That(Title(again), Is.EqualTo(HelpTitle));
                }
            }
        }

        // 100세에 생활비 대출이 남았으면 행복한 노후가 아니에요. 다 갚았으면 받아요.
        [TestCase(false)]
        [TestCase(true)]
        public void DebtLeftAtHundredIsNotHappyOld(bool payOff)
        {
            using (TownRig rig = Retired(out JobPlay jobs, out _))
            {
                MakeHealthy99(jobs.School);
                Finance(rig).BorrowLiving(10_000_000L);
                Finance(rig).PayOffLivingLoan(payOff ? long.MaxValue : 0);
                rig.Call("NextSlot");
                Click(rig, "1년 보내기");
                CloseResult(rig);
                Assert.That(jobs.School.Age, Is.EqualTo(100));
                Assert.That(Ledger(rig).Filled.Contains(EndingKind.HappyOld), Is.EqualTo(payOff));
                Assert.That(FinalTexts(rig), payOff ? Does.Contain("행복한 노후") : Does.Not.Contain("행복한 노후"));
            }
        }

        // 학자금이 남아도 행복한 노후가 아니에요. 마무리 화면과 정산이 같아요 (게시판 77).
        [TestCase(0)]
        [TestCase(10_000_000)]
        public void StudentLoanLeftAtHundredIsNotHappyOld(int loan)
        {
            using (TownRig rig = Retired(out JobPlay jobs, out WorkSession work))
            {
                MakeHealthy99(jobs.School);
                if (loan > 0)
                {
                    work.Loan.Borrow(loan);
                }

                rig.Call("NextSlot");
                Click(rig, SpendingButton(rig));
                Assert.That(Message(rig).Contains("학자금"), Is.EqualTo(loan > 0));
                Click(rig, "돌아가기");
                Click(rig, "1년 보내기");
                CloseResult(rig);
                Assert.That(Ledger(rig).Filled.Contains(EndingKind.HappyOld), Is.EqualTo(loan == 0));
                Assert.That(FinalTexts(rig), loan == 0 ? Does.Contain("행복한 노후") : Does.Not.Contain("행복한 노후"));
                List<string> badges = TownRig.NewSaves(rig.Files, true).Data.account.badges;
                Assert.That(badges.Contains(nameof(EndingKind.HappyOld)), Is.EqualTo(loan == 0));
            }
        }

        private static void MakeHealthy99(SchoolLifeSession school)
        {
            while (school.Age < 99)
            {
                school.AddLeaveYear();
            }

            school.AddMoney(1_000_000_000L);
            foreach (GaugeType type in GaugeTypes.Survival)
            {
                school.Gauges.Set(type, 100);
            }
        }

        private static RetirementSession Session(TownRig rig) => (RetirementSession)rig.Call("NewRetirement");

        private static FinanceSession Finance(TownRig rig) => rig.Get<FinanceSession>("_finance");

        // 첫 칸에 태어나 이미 결혼한 자녀 "하늘" 하나를 가진 가족을 되살려요.
        internal static void RestoreMarriedChild(TownRig rig)
        {
            var data = new FamilySaveData
            {
                has_family = true, relation = (int)Relation.Married, spouse = (int)SpouseJob.Office,
            };
            data.children.Add(new ChildSaveData { name = "하늘", born_slot = 0, married = true, marry_rolled = true });
            Finance(rig).RestoreFamily(data);
        }

        // 돈이 없고 어른 자녀(첫 칸에 태어난)가 있는 노후 판이에요.
        private static TownRig PoorWithChild(out JobPlay jobs)
        {
            TownRig rig = Retired(out jobs, out _);
            while (jobs.School.SlotsDone < RetirementRules.HelperAge * GameCalendar.SlotsPerYear)
            {
                jobs.School.PassRetiredSlot();
            }

            RestoreMarriedChild(rig);
            jobs.School.AddMoney(-jobs.School.Money);
            rig.Call("NextSlot");
            return rig;
        }
    }
}
