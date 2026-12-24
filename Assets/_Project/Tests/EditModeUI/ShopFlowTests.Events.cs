using System.Linq;
using NthLife.Core;
using NthLife.Gauges;
using NthLife.Life;
using NthLife.Tests;
using NUnit.Framework;
using TMPro;
using static NthLife.UI.Tests.EndingFlowTests;

namespace NthLife.UI.Tests
{
    // 가게 업무함 사건 셋의 화면 흐름이에요 (결정 699·700, Ruling R6).
    public sealed partial class ShopFlowTests
    {
        private const string InboxTitle = "업무함";
        private const string YearInboxTitle = "올해 남은 일";

        // 카페를 연 첫날이에요. 사건 날짜는 AtPick의 무작위(0.5면 9월 무렵)로 정해져요.
        private static TownRig Cafe(IRandom events = null)
        {
            TownRig rig = AtPick(Usual, out _);
            if (events != null)
            {
                rig.Set("_shopEventRandom", events);
            }

            PickShop(rig, "카페");
            Click(rig, "본가에 남기");
            return rig;
        }

        // 날짜를 기다리지 않고 그 사건 말풍선을 띄워요.
        private static void ShowEvent(TownRig rig, WorkEventKind kind)
        {
            Shop(rig).Events.Clear();
            Shop(rig).Events.Schedule(kind, 0);
            Shop(rig).Events.PassDay(0, true);
            rig.Session.Gauges.Set(GaugeType.Stamina, 50);
            rig.Session.Gauges.Set(GaugeType.Mental, 50);
        }

        private static (WorkEventKind, int)[] InboxOf(TownRig rig) =>
            Shop(rig).Inbox.Items.Select(i => (i.Kind, i.Day)).ToArray();

        [Test]
        public void ShopBubbleOpensTheCardAndTakingPays()
        {
            using (TownRig rig = Cafe())
            {
                ShowEvent(rig, WorkEventKind.GroupGuests);
                long money = rig.Session.Money;

                rig.Call("OnBubbleTapped");

                Assert.That(Title(rig), Is.EqualTo("단체 손님!"));
                Assert.That(Buttons(rig), Is.EqualTo(new[] { "받기", "넘기기" }));
                Click(rig, "받기");
                Assert.That((rig.Session.Money - money, rig.Session.Gauges.Get(GaugeType.Stamina)),
                    Is.EqualTo((1_200_000L, 42)));
                Assert.That((Title(rig), Shop(rig).Inbox.Count), Is.EqualTo(((string)null, 0)));
            }
        }

        // 놓치면 업무함에 쌓이고, 시간 칩으로 열어 늦게 하면 절반이에요.
        [Test]
        public void MissedShopEventWaitsInTheInboxForHalf()
        {
            using (TownRig rig = Cafe())
            {
                ShowEvent(rig, WorkEventKind.SupplyPrice);
                rig.Call("TickWorkEvents", 9f);
                Assert.That(InboxOf(rig), Is.EqualTo(new[] { (WorkEventKind.SupplyPrice, 0) }));
                Assert.That(rig.Call("WorkTodo"), Is.EqualTo(new[] { "재료값 오름!" }), "폰 할 일에도 떠요");
                long money = rig.Session.Money;
                rig.Call("RefreshHud");
                Assert.That(Private<bool>(rig.Grade.Hud, "_timeTappable"), Is.True);
                rig.Call("OpenCompanyCard");

                Assert.That(Title(rig), Is.EqualTo(InboxTitle));
                Assert.That(Buttons(rig), Is.EqualTo(new[] { "3월 1일 · 재료값 오름", "닫기" }));
                Click(rig, Buttons(rig)[0]);
                Assert.That(Buttons(rig), Is.EqualTo(new[] { "새 거래처 찾기", "넘기기", "나중에" }));
                Click(rig, "새 거래처 찾기");
                Assert.That((rig.Session.Money - money, rig.Session.Gauges.Get(GaugeType.Mental)),
                    Is.EqualTo((300_000L, 46)));
                Assert.That(Shop(rig).Inbox.Count, Is.EqualTo(0));
            }
        }

        [Test]
        public void PassingLaterItemsRemovesThemWithoutEffect()
        {
            using (TownRig rig = Cafe())
            {
                ShowEvent(rig, WorkEventKind.GroupGuests);
                rig.Call("TickWorkEvents", 9f);
                long money = rig.Session.Money;
                rig.Call("OpenCompanyCard");
                Click(rig, Buttons(rig)[0]);
                Click(rig, "나중에");
                Assert.That((Title(rig), Shop(rig).Inbox.Count), Is.EqualTo((InboxTitle, 1)));

                Click(rig, Buttons(rig)[0]);
                Click(rig, "넘기기");

                Assert.That((rig.Session.Money, rig.Session.Gauges.Get(GaugeType.Stamina), Shop(rig).Inbox.Count),
                    Is.EqualTo((money, 50, 0)));
            }
        }

        // 직장에 다닌 적 없는 가게 주인도 꺼낸 카드와 남은 사건이 저장돼요.
        [Test]
        public void ClaimedShopCardAndPendingEventsSurviveReload()
        {
            using (TownRig rig = Cafe())
            {
                Shop(rig).Events.Clear();
                Shop(rig).Events.Schedule(WorkEventKind.PartTimer, 0);
                Shop(rig).Events.Schedule(WorkEventKind.GroupGuests, 300);
                Shop(rig).Events.PassDay(0, true);
                rig.Call("OnBubbleTapped");
                Assert.That(Title(rig), Is.EqualTo("알바 지원!"));

                using (TownRig again = TownRig.Resumed(rig.Files))
                {
                    Assert.That((Title(again), Shop(again).Events.Waiting), Is.EqualTo(("알바 지원!", 1)));
                    long money = again.Session.Money;
                    Click(again, "뽑기");
                    Assert.That(again.Session.Money - money, Is.EqualTo(-500_000L));
                }
            }
        }

        [Test]
        public void HireButtonClosesWithoutTheMoney()
        {
            using (TownRig rig = Cafe())
            {
                ShowEvent(rig, WorkEventKind.PartTimer);
                rig.Session.AddMoney(-rig.Session.Money);

                rig.Call("OnBubbleTapped");

                Assert.That(Buttons(rig), Is.EqualTo(new[] { "뽑기 불가 · 돈 부족", "넘기기" }));
            }
        }

        [Test]
        public void YearEndShopInboxComesBeforeTheYearEndCard()
        {
            using (TownRig rig = Cafe())
            {
                PlayUntil(rig, YearInboxTitle);
                Assert.That(Buttons(rig).Length, Is.EqualTo(7)); // 여섯 건과 [모두 정리]
                long money = rig.Session.Money;
                AssertCardComesBack(rig, YearInboxTitle);

                Click(rig, "모두 정리");

                Assert.That((Title(rig), Shop(rig).Inbox.Count, rig.Session.Money),
                    Is.EqualTo((YearTitle, 0, money)));
                Click(rig, "확인");
                Assert.That(Shop(rig).Events.Waiting, Is.EqualTo(6), "새 해의 사건이에요");
            }
        }

        // 꺼 둔 진행도 화면처럼 줄 세우고 놓쳐서, 연말 업무함이 같아요.
        [Test]
        public void OfflineQueuesShopEventsLikeLivePlay()
        {
            (WorkEventKind, int)[] live;
            using (TownRig rig = Cafe(new ConstantRandom(0.0))) // 3월 1일부터 엿새
            {
                PlayUntil(rig, YearInboxTitle);
                live = InboxOf(rig);
            }

            using (TownRig rig = Cafe(new ConstantRandom(0.0)))
            {
                AwayForEightHours(rig);

                Assert.That(InboxOf(rig), Is.EqualTo(live));
                string summary = string.Join("\n", rig.Get<FamilyEventPopup>("_familyEvent")
                    .GetComponentsInChildren<TMP_Text>(true).Select(text => text.text));
                Assert.That(summary, Does.Contain("3월 1일 단체 손님 · 업무함에 넣었어요"));
                using (TownRig again = TownRig.Resumed(rig.Files))
                {
                    Assert.That(InboxOf(again), Is.EqualTo(live));
                }
            }
        }

        // 사직하고 연 가게에는 가게 사건만 와요 (직장 사건은 없어요).
        [Test]
        public void ResignedOwnerGetsOnlyShopEvents()
        {
            using (TownRig rig = ResignedAtPick(out JobPlay jobs, out WorkSession work))
            {
                OpenShop(rig, jobs, "카페");

                Assert.That((work.Events.Waiting, work.Events.Active, Shop(rig).Events.Waiting),
                    Is.EqualTo((0, (WorkEvent)null, 6)));
                using (TownRig again = TownRig.Resumed(rig.Files))
                {
                    WorkSession resumed = again.Get<WorkSession>("_work");
                    Assert.That((resumed.Events.Waiting, Shop(again).Events.Waiting), Is.EqualTo((0, 6)));
                }
            }
        }

        // 병역 해에는 사건이 없고, 전역한 해의 사건은 그대로예요 (Ruling R5).
        [Test]
        public void ServiceYearPaysNoShopEvents()
        {
            using (TownRig rig = AtYearEnd(out _))
            {
                Enlist(rig);
                var waiting = Shop(rig).Events.ToSave().pending_days;

                ServeDays(rig, SpanLoop.DaysInSpan - 1);

                rig.Call("OpenCompanyCard");
                Assert.That(Title(rig), Is.Null, "복무 중에는 업무함을 열지 않아요");
                Assert.That(Shop(rig).Events.ToSave().pending_days, Is.EqualTo(waiting));
                Assert.That((waiting.Count, Shop(rig).Events.Active, Shop(rig).Inbox.Count),
                    Is.EqualTo((6, (WorkEvent)null, 0)));
            }
        }
    }
}
