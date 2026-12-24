using System;
using System.Collections.Generic;
using System.Linq;
using NthLife.Characters;
using NthLife.Core;
using NthLife.Gauges;
using NthLife.Life;
using NthLife.Tests;
using NUnit.Framework;
using TMPro;
using static NthLife.UI.Tests.EndingFlowTests;

namespace NthLife.UI.Tests
{
    // 병역 전에 연 가게와 병역 해예요 (결정 697·698, Ruling R5).
    public sealed partial class ShopFlowTests
    {
        private const long TenMinutes = 10 * 60 * 1000; // 꺼 둔 채로 병역 한 해가 다 지나는 시간이에요

        // 가게를 열고 첫 결산 카드까지 간 판이에요. age를 주면 결산 카드의 나이가 그 나이예요.
        private static TownRig AtYearEnd(out JobPlay jobs, bool graduated = false, int age = 0, double roll = Usual,
            string gender = "male", IRandom random = null)
        {
            TownRig rig = AtPick(roll, out jobs, graduated, gender);
            if (random != null)
            {
                rig.Set("_shopRandom", random);
            }

            PickShop(rig, "카페");
            while (rig.Session.Age < age - 1)
            {
                rig.Session.AddLeaveYear();
            }

            PlayUntil(rig, YearTitle);
            return rig;
        }

        // [입대하기]를 누르고 입대 카드를 닫아요.
        private static void Enlist(TownRig rig)
        {
            Click(rig, "입대하기");
            rig.Call("OnPopupConfirmed");
        }

        // 기간의 날을 그만큼 지나요 (배속을 잠깐 올려 한 프레임에). 끝까지 가면 끝 동작까지 불려요.
        private static void ServeDays(TownRig rig, int days)
        {
            var span = rig.Get<SpanLoop>("_span");
            int target = Math.Min(span.DayIndex + days, SpanLoop.DaysInSpan);
            float remaining = target * GameCalendar.DaySeconds - span.Elapsed;
            float speed = span.Speed;
            span.Speed = Math.Max(remaining, 1e-3f) / TownLoop.MaxStep * 1.0001f;
            rig.Frame(TownLoop.MaxStep);
            span.Speed = speed;
        }

        private static void GoAway(TownRig rig)
        {
            var clock = rig.Get<FakeClock>("_clock");
            rig.Call("OnApplicationPause", true);
            clock.UtcNow = clock.UtcNow.AddMilliseconds(TenMinutes);
            rig.Call("OnApplicationPause", false);
        }

        private static (long, long, int, long, int) Ledger(TownRig rig)
        {
            ShopSession shop = Shop(rig);
            return (rig.Session.Money, shop.Debt, shop.Startup.MonthsLeft, shop.Startup.Balance, shop.Books.Regulars);
        }

        private static void SetDebt(TownRig rig, long debt) =>
            typeof(ShopSession).GetProperty(nameof(ShopSession.Debt)).SetValue(Shop(rig), debt);

        // TownRig.Resumed와 같은데 가게 무작위를 먼저 넣어요.
        private static TownRig ResumedWithRoll(MemorySaveStore files, double roll)
        {
            TownRig rig = TownRig.Build();
            rig.Set("_shopRandom", new ConstantRandom(roll));
            rig.Set("_saves", TownRig.NewSaves(files, true));
            rig.Set("_attendanceNews", string.Empty);
            Assert.That((bool)rig.Call("TryResumeLife"), Is.True);
            return rig;
        }

        // 가게의 보기 거르기가 붙어 있으면 야근 보기가 없어요.
        private static void AssertShopChoices(TownRig rig)
        {
            string[] ids = ((Place[])Enum.GetValues(typeof(Place)))
                .SelectMany(place => rig.Session.OptionsAt(place, rig.Session.SlotsDone))
                .Select(choice => choice.id).ToArray();
            Assert.That(ids, Is.Not.Empty.And.None.EqualTo(WorkSession.OvertimeId));
        }

        // [확인]이 함께 있으면 [입대하기]는 흰 버튼이고, 입대만 남으면 그대로예요 (결정 707).
        [TestCase("male", 27, "확인,입대하기", "Primary,Secondary")]
        [TestCase("male", 28, "입대하기", "Primary")]
        [TestCase("female", 28, "확인", "Primary")]
        public void YearEndOffersEnlistmentAndForcesItAt28(string gender, int age, string buttons, string styles)
        {
            using (TownRig rig = AtYearEnd(out _, age: age, gender: gender))
            {
                Assert.That((rig.Session.Age, string.Join(",", Buttons(rig))), Is.EqualTo((age, buttons)));
                Assert.That(Styles(rig), Is.EqualTo(styles));
                AssertCardComesBack(rig, YearTitle);
            }
        }

        private static string Styles(TownRig rig) => string.Join(",", rig.Get<WorkCardPopup>("_workCard")
            .GetComponentsInChildren<ClayButton>().Select(button => Private<ButtonKind>(button, "_kind")));

        // 100세 결산은 가게를 넘기고 끝이라, 병역 전이어도 [입대하기] 없이 [확인]으로 마쳐요.
        [Test]
        public void HundredYearOldOwnerConfirmsInsteadOfEnlisting()
        {
            using (TownRig rig = AtYearEnd(out _, age: 100))
            {
                Assert.That((rig.Session.Age, string.Join(",", Buttons(rig))), Is.EqualTo((100, "확인")));

                Click(rig, "확인");

                Assert.That((Shop(rig).State, rig.Get<SpanLoop>("_span")),
                    Is.EqualTo((ShopState.Retired, (SpanLoop)null)));
            }
        }

        // 접은 해의 결산에는 [입대하기]가 없어요. 진로 고르기에서 가요.
        [Test]
        public void ClosedShopYearEndHasNoEnlistment([Values] bool graduated)
        {
            using (TownRig rig = AtPick(Usual, out JobPlay jobs, graduated, "male"))
            {
                PickShop(rig, "카페");
                Shop(rig).Close();
                PlayUntil(rig, YearTitle);

                Assert.That(Buttons(rig), Does.Contain("확인").And.Not.Contain("입대하기"));
                Click(rig, "확인");
                Assert.That(jobs.Job.CanServeMilitaryNow, Is.True, "진로 고르기에서 갈 수 있어요");
            }
        }

        [Test]
        public void EnlistingStartsTheMilitaryYear()
        {
            using (TownRig rig = AtYearEnd(out _))
            {
                Click(rig, "입대하기");
                rig.Frame(0f);

                Assert.That((rig.Get<SpanLoop>("_span").Owner, rig.Get<SpanEnd>("_spanEnd")),
                    Is.EqualTo((SpanOwner.JobMilitary, SpanEnd.Shop)));
                Assert.That(rig.Map.CurrentScene,
                    Is.EqualTo(UniversityPresenter.SpanScene(LeaveKind.Military, false)));
            }
        }

        [Test]
        public void ServiceYearPaysShareAndLoanThenReturnsToTheShop()
        {
            using (TownRig rig = AtYearEnd(out JobPlay jobs))
            {
                Enlist(rig);
                string books = BooksOf(rig);
                long money = rig.Session.Money + UniversityRules.MilitaryPay + 12 * ServiceMonthNet(rig);
                int age = rig.Session.Age;

                ServeDays(rig, SpanLoop.DaysInSpan);

                Assert.That((rig.Get<SpanLoop>("_span"), rig.Session.Money), Is.EqualTo(((SpanLoop)null, money)));
                Assert.That(BooksOf(rig), Is.EqualTo(books), "장부는 그대로예요");
                Assert.That((Shop(rig).State, Shop(rig).Startup.MonthsLeft, rig.Session.Age),
                    Is.EqualTo((ShopState.Open, 36, age + 1)));
                Assert.That((jobs.Job.Phase, jobs.Job.MilitaryServed), Is.EqualTo((JobPhase.Shop, true)));
                AssertBackToShop(rig);
            }
        }

        private static string BooksOf(TownRig rig)
        {
            ShopBooks books = Shop(rig).Books;
            return $"{books.Regulars},{books.Stage},{books.YearProfit},{books.Years.Count},{books.LossStreak}";
        }

        // 흑자 달 몫 30%에서 창업 대출 납입액을 뺀 돈이에요.
        private static long ServiceMonthNet(TownRig rig)
        {
            ShopBooks books = Shop(rig).Books;
            long profit = ShopRules.Profit(ShopKind.Cafe, books.Stage, books.PlaceLuck,
                rig.Session.Gauges.Get(GaugeType.Language), false, Usual);
            return (long)Math.Round(profit * 0.3) - Shop(rig).Startup.Due;
        }

        // 전역 카드를 닫으면 다시 장사해요.
        private static void AssertBackToShop(TownRig rig)
        {
            Assert.That(PopupText(rig), Does.Contain("전역했어요").And.Not.Contain("문을 닫았어요"));
            rig.Call("OnPopupConfirmed");
            Assert.That(rig.Loop.Slot, Is.Not.Null, "다시 장사해요");
            AssertShopChoices(rig);
        }

        private static string PopupText(TownRig rig) => string.Join("\n",
            rig.Get<FamilyEventPopup>("_familyEvent").GetComponentsInChildren<TMP_Text>().Select(text => text.text));

        [Test]
        public void MidServiceResumesTheSameShop([Values] bool graduated)
        {
            using (TownRig rig = AtYearEnd(out _, graduated))
            {
                Enlist(rig);
                ServeDays(rig, 100);
                rig.Call("SaveLife");
                using (TownRig again = ResumedWithRoll(rig.Files, Usual))
                {
                    SpanOwner owner = graduated ? SpanOwner.UniversityMilitary : SpanOwner.JobMilitary;
                    Assert.That((again.Get<SpanLoop>("_span").Owner, again.Get<SpanEnd>("_spanEnd"),
                        Shop(again).State), Is.EqualTo((owner, SpanEnd.Shop, ShopState.Open)));

                    ServeDays(rig, SpanLoop.DaysInSpan);
                    ServeDays(again, SpanLoop.DaysInSpan);

                    Assert.That(Ledger(again), Is.EqualTo(Ledger(rig)));
                    Assert.That(Shop(again).Startup.MonthsLeft, Is.EqualTo(36));
                    AssertBackToShop(again);
                }
            }
        }

        // 병역 중에는 업무함이 안 열려서 시간 칩도 안 눌려요. 이어 해도 같고, 전역하면 다시 눌려요.
        [Test]
        public void TimeChipIsOffInServiceAndOnAfterDischarge()
        {
            using (TownRig rig = AtYearEnd(out _))
            {
                Enlist(rig);
                Assert.That(TimeTappable(rig), Is.False, "입대한 날");
                ServeDays(rig, 100);
                Assert.That(TimeTappable(rig), Is.False, "복무 중");
                rig.Call("SaveLife");
                using (TownRig again = ResumedWithRoll(rig.Files, Usual))
                {
                    Assert.That(TimeTappable(again), Is.False, "이어 한 뒤");
                }

                ServeDays(rig, SpanLoop.DaysInSpan);
                rig.Call("OnPopupConfirmed");

                Assert.That(TimeTappable(rig), Is.True, "전역 뒤");
            }
        }

        private static bool TimeTappable(TownRig rig) => Private<bool>(Hud(rig), "_timeTappable");

        [Test]
        public void OfflineServiceMatchesLive()
        {
            using (TownRig live = AtYearEnd(out _, random: new SystemRandom(11)))
            using (TownRig away = AtYearEnd(out _, random: new SystemRandom(11)))
            {
                Enlist(live);
                Enlist(away);
                Assert.That(Ledger(away), Is.EqualTo(Ledger(live)), "같은 판에서 시작해요");

                ServeDays(live, SpanLoop.DaysInSpan);
                GoAway(away);

                Assert.That(away.Get<SpanLoop>("_span"), Is.Null, "기간이 끝났어요");
                Assert.That(Ledger(away), Is.EqualTo(Ledger(live)));
                Assert.That(Shop(away).Startup.MonthsLeft, Is.EqualTo(36));
            }
        }

        // 병역 중에 빚으로 닫히면 전역하는 날 가게를 떠나요.
        [Test]
        public void ShopClosedInServiceIsLeftAtDischarge()
        {
            using (TownRig rig = AtYearEnd(out JobPlay jobs, roll: Slump))
            {
                SetDebt(rig, 29_900_000);
                Enlist(rig);
                ServeDays(rig, 100);
                Assert.That((Shop(rig).State, jobs.Job.Phase), Is.EqualTo((ShopState.Closed, JobPhase.Shop)));
                rig.Call("SaveLife");
                using (TownRig again = ResumedWithRoll(rig.Files, Slump))
                {
                    AssertLeftAtDischarge(rig);
                    AssertLeftAtDischarge(again);
                    Assert.That(again.Session.Money, Is.EqualTo(rig.Session.Money), "이어 해도 같아요");
                }
            }
        }

        // 접으면 은퇴하는 나이에도 전역 카드가 폐업을 알려요.
        [Test]
        public void ShopClosedInServiceTellsARetiringOwnerToo()
        {
            using (TownRig rig = AtYearEnd(out _, age: 58, roll: Slump))
            {
                SetDebt(rig, 29_900_000);
                Enlist(rig);

                ServeDays(rig, SpanLoop.DaysInSpan);

                Assert.That(Shop(rig).State, Is.EqualTo(ShopState.Retired));
                Assert.That(PopupText(rig), Does.Contain("전역했어요").And.Contain("문을 닫았어요"));
            }
        }

        private static void AssertLeftAtDischarge(TownRig rig)
        {
            ServeDays(rig, SpanLoop.DaysInSpan);

            var job = rig.Get<JobSearchSession>("_job");
            Assert.That((Shop(rig).State, job.Phase), Is.EqualTo((ShopState.Left, JobPhase.PickCareer)));
            Assert.That(PopupText(rig), Does.Contain("문을 닫았어요"), "결산 카드가 없어서 전역 카드가 알려요");
            rig.Call("OnPopupConfirmed");
            Assert.That(rig.Get<CareerPickView>("_careerPick").gameObject.activeSelf, Is.True);
        }

        // 월급날 글자는 병역 중에도 가게에서 움직인 돈이에요.
        [Test]
        public void ServicePaydayFloatsTheShopMoney()
        {
            using (TownRig rig = AtYearEnd(out _))
            {
                Enlist(rig);
                Hud(rig).DropFloat();

                ServeDays(rig, 30);

                Assert.That(Hud(rig).MoneyFloatText, Does.StartWith("가게 +₩"));
            }
        }

        // 꺼 둔 동안 전역하면 팝업을 닫기 전에 저장돼요. 그 저장에도 가게를 떠난 뒤여야 해요.
        [Test]
        public void OfflineDischargeSavesTheLeftShop()
        {
            using (TownRig rig = AtYearEnd(out _, roll: Slump))
            {
                SetDebt(rig, 29_900_000);
                Enlist(rig);
                GoAway(rig);

                using (TownRig again = TownRig.Resumed(rig.Files))
                {
                    Assert.That((Shop(again).State, again.Get<JobSearchSession>("_job").Phase),
                        Is.EqualTo((ShopState.Left, JobPhase.PickCareer)));
                }
            }
        }

        [Test]
        public void LossCardWaitsUntilDischarge()
        {
            using (TownRig rig = AtYearEnd(out _))
            {
                ShopBooks books = Shop(rig).Books;
                books.Restore(false, 0, true, false, new List<long>(books.Years));
                Enlist(rig);
                ServeDays(rig, SpanLoop.DaysInSpan);

                rig.Call("OnPopupConfirmed");

                Assert.That(Title(rig), Is.EqualTo(LossTitle));
            }
        }
    }
}
