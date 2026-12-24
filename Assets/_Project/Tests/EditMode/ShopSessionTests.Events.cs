using System;
using System.Linq;
using NthLife.Core;
using NthLife.DataModels;
using NthLife.Gauges;
using NthLife.Life;
using NthLife.Save;
using NUnit.Framework;

namespace NthLife.Tests
{
    // 가게 업무함 사건 셋이에요 (결정 699·700, Ruling R6).
    public sealed partial class ShopSessionTests
    {
        private static double At(int day) => (day + 0.5) / WorkEvents.DaysPerYear;

        // 사건 날짜를 뽑는 무작위까지 준 가게예요. 게이지는 효과를 잴 수 있게 반이에요.
        private ShopSession WithEvents(out SchoolLifeSession school, IRandom events = null,
            ShopSpot spot = ShopSpot.Commercial)
        {
            school = WorkSessionTests.FinishedJobPrep(_rules);
            school.AddMoney(10_000_000 - school.Money);
            var shop = new ShopSession(school, new LoanLedger(), new ConstantRandom(0.5), () => _finance,
                events ?? new ConstantRandom(0.5));
            shop.Open(ShopKind.Cafe, spot);
            school.Gauges.Set(GaugeType.Stamina, 50);
            school.Gauges.Set(GaugeType.Mental, 50);
            return shop;
        }

        private static InboxItem Waiting(ShopSession shop, WorkEventKind kind)
        {
            var item = new InboxItem(kind, 3);
            shop.Inbox.Add(item);
            return item;
        }

        [Test]
        public void OpeningDrawsTwoDatesForEachOfTheThreeEvents()
        {
            var random = new FakeRandom(At(3), At(90), At(150), At(300), At(20), At(250));

            ShopSession shop = WithEvents(out _, random);

            WorkEventsSaveData saved = shop.Events.ToSave();
            Assert.That(saved.pending_days, Is.EqualTo(new[] { 3, 90, 150, 300, 20, 250 }));
            Assert.That(saved.pending_kinds, Is.EqualTo(new[] { 6, 6, 7, 7, 8, 8 }));
            Assert.That(random.Remaining, Is.EqualTo(0));
        }

        // 카페 작은 가게(상가)의 기본 월 매출은 1,500만 원이에요. 늦게 하면 이로운 값만 절반이에요 (E-02).
        [TestCase(WorkEventKind.GroupGuests, false, 1_200_000, -8, 0)]
        [TestCase(WorkEventKind.GroupGuests, true, 600_000, -8, 0)]
        [TestCase(WorkEventKind.SupplyPrice, false, 600_000, 0, -4)]
        [TestCase(WorkEventKind.SupplyPrice, true, 300_000, 0, -4)]
        [TestCase(WorkEventKind.PartTimer, false, -500_000, 8, 0)]
        [TestCase(WorkEventKind.PartTimer, true, -500_000, 4, 0)]
        public void EventPaysAndCosts(WorkEventKind kind, bool late, int money, int stamina, int mental)
        {
            ShopSession shop = WithEvents(out SchoolLifeSession school);
            long before = school.Money;
            InboxItem item = late ? Waiting(shop, kind) : null;

            Assert.That(shop.Handle(kind, item), Is.True);

            Assert.That((school.Money - before, school.Gauges.Get(GaugeType.Stamina) - 50,
                school.Gauges.Get(GaugeType.Mental) - 50), Is.EqualTo(((long)money, stamina, mental)));
            Assert.That((shop.Inbox.Count, shop.Books.YearProfit), Is.EqualTo((0, (long)money)),
                "올해 순이익에도 넣어요 (결정 706)");
            Assert.That(late && shop.Handle(kind, item), Is.False, "같은 일은 두 번 못 해요");
        }

        // 사건 돈이 올해 순이익에 들어서 결산에 보이고 넓히는 판정도 넘겨요 (결정 706).
        [Test]
        public void EventMoneyCountsForTheYearReportAndExpansion()
        {
            ShopSession shop = WithEvents(out SchoolLifeSession school);
            Year(school);
            school.AddMoney(30_000_000);
            shop.Books.Stage = 1;
            shop.Books.Regulars = 84;
            shop.Books.YearProfit = 43_200_000 - shop.Offer(WorkEventKind.GroupGuests, true).money;
            InboxItem item = shop.Inbox.Items.First(i => i.Kind == WorkEventKind.GroupGuests);

            Assert.That(shop.Handle(item.Kind, item), Is.True);
            ShopYearReport report = shop.Settle();

            Assert.That((report.Profit, shop.Books.Stage), Is.EqualTo((43_200_000L, 2)));
        }

        // 알바를 뽑아 올해 순이익이 음수여도 저장한 판을 그대로 되살려요.
        [Test]
        public void NegativeYearProfitFromHiringSurvivesReload()
        {
            ShopSession shop = WithEvents(out SchoolLifeSession school);
            shop.Handle(WorkEventKind.PartTimer, null);

            ShopSession restored = Reloaded(shop, school, data => { });

            Assert.That(restored.Books.YearProfit, Is.EqualTo(-500_000L));
        }

        [Test]
        public void EventSalesFollowStageAndSpot()
        {
            ShopSession shop = WithEvents(out _, spot: ShopSpot.Station);
            shop.Books.Stage = 1; // 단골집

            // 1,500만 × 1.35(단골집) × 1.35(역세권) = 27,337,500원의 8%
            Assert.That(shop.Offer(WorkEventKind.GroupGuests, false).money, Is.EqualTo(2_187_000));
        }

        [Test]
        public void HiringNeedsTheMoney()
        {
            ShopSession shop = WithEvents(out SchoolLifeSession school);
            school.AddMoney(499_999 - school.Money);
            InboxItem item = Waiting(shop, WorkEventKind.PartTimer);

            Assert.That((shop.CanHandle(WorkEventKind.PartTimer), shop.Handle(WorkEventKind.PartTimer, item)),
                Is.EqualTo((false, false)));
            Assert.That((school.Money, shop.Inbox.Count), Is.EqualTo((499_999L, 1)));
            school.AddMoney(-500_000); // 현금이 모자라 음수여도 돈을 버는 일은 해요
            Assert.That(shop.CanHandle(WorkEventKind.GroupGuests), Is.True);
        }

        [Test]
        public void YearEndSweepsIntoTheInboxAndSettlingPlansTheNextYear()
        {
            ShopSession shop = WithEvents(out SchoolLifeSession school);

            Year(school);

            Assert.That((shop.InboxReviewDue, shop.Events.Waiting, shop.Inbox.Count), Is.EqualTo((true, 0, 6)));
            shop.Settle();
            Assert.That((shop.InboxReviewDue, shop.Events.Waiting, shop.Inbox.Count), Is.EqualTo((false, 6, 0)));
        }

        [Test]
        public void ClosingDropsTheEvents()
        {
            ShopSession shop = WithEvents(out SchoolLifeSession school);
            shop.Events.PassDay(182, true);
            Waiting(shop, WorkEventKind.GroupGuests);

            shop.Close();

            Assert.That((shop.Events.Active, shop.Events.Waiting, shop.Inbox.Count),
                Is.EqualTo(((WorkEvent)null, 0, 0)));
            Assert.That(shop.Handle(WorkEventKind.GroupGuests, null), Is.False);
            Year(school);
            shop.Settle();
            Assert.That(shop.Events.Waiting, Is.EqualTo(0));
        }

        [Test]
        public void SellingAtAHundredPlansNothing()
        {
            ShopSession shop = WithEvents(out SchoolLifeSession school);
            Age(school, RetirementRules.EndAge);
            Year(school);

            shop.Settle();

            Assert.That((shop.State, shop.Events.Waiting, shop.Inbox.Count),
                Is.EqualTo((ShopState.Retired, 0, 0)));
        }

        [Test]
        public void SaveKeepsPendingEventsAndTheInbox()
        {
            ShopSession shop = WithEvents(out SchoolLifeSession school);
            shop.Events.PassDay(183, true); // 하나는 떠 있고 하나는 줄 서요
            Waiting(shop, WorkEventKind.SupplyPrice);
            var life = new LifeData();
            shop.ToSave(life);
            new EventsSection(() => null, () => shop).Capture(life);

            var restored = new ShopSession(school, shop.StudentLoan, new ConstantRandom(0.5), null,
                new ConstantRandom(0.0));
            restored.Restore(life);
            new EventsSection(() => null, () => restored).Restore(life);

            Assert.That((restored.Events.Active.Kind, restored.Events.Waiting),
                Is.EqualTo((WorkEventKind.GroupGuests, 5)));
            Assert.That(restored.Events.ToSave().pending_days, Is.EqualTo(shop.Events.ToSave().pending_days));
            Assert.That(restored.Inbox.Items.Select(i => (i.Kind, i.Day)),
                Is.EqualTo(new[] { (WorkEventKind.SupplyPrice, 3) }));
        }

        // 옛 저장에는 사건 칸이 없어요. 회사 일이나 짝이 안 맞는 업무함은 받지 않아요.
        [Test]
        public void OldShopSaveHasNoEventsAndBadInboxIsRefused()
        {
            ShopSession shop = WithEvents(out SchoolLifeSession school);

            ShopSession old = Reloaded(shop, school, data => { });

            Assert.That((old.Events.Waiting, old.Inbox.Count), Is.EqualTo((0, 0)));
            Assert.Throws<ArgumentException>(() => Reloaded(shop, school, data =>
            {
                data.shop_inbox_kinds.Add((int)WorkEventKind.ForcedOvertime);
                data.shop_inbox_days.Add(3);
            }));
            Assert.Throws<ArgumentException>(
                () => Reloaded(shop, school, data => data.shop_inbox_kinds.Add((int)WorkEventKind.PartTimer)));
        }

        // 가게 칸을 저장해 spoil로 바꾼 뒤 새 세션으로 되살려요.
        private ShopSession Reloaded(ShopSession shop, SchoolLifeSession school, Action<LifeData> spoil)
        {
            var copy = new LifeData();
            shop.ToSave(copy);
            spoil(copy);
            var next = new ShopSession(school, shop.StudentLoan, new ConstantRandom(0.5), null,
                new ConstantRandom(0.5));
            next.Restore(copy);
            return next;
        }
    }
}
