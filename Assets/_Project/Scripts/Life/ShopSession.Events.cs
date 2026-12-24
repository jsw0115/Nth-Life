using System.Linq;
using NthLife.DataModels;
using NthLife.Gauges;

namespace NthLife.Life
{
    /// <summary>
    /// 가게의 업무함 사건 셋이에요 (결정 699·700, Ruling R6). 직장처럼 말풍선 줄(Events)과 업무함(Inbox)을 써요. 놓쳐도 벌점이
    /// 없고, 늦게 하면 이로운 값만 절반이에요. 해가 끝나면 남은 일이 업무함에 모여 결산 앞에 정리해요. 말풍선 줄의 저장은
    /// EventsSection이 해요.
    /// </summary>
    public sealed partial class ShopSession
    {
        /// <summary>말풍선으로 뜨는 가게 사건 줄이에요.</summary>
        public WorkEvents Events { get; } = new WorkEvents();

        /// <summary>놓친 일이 쌓인 업무함이에요.</summary>
        public WorkInbox Inbox { get; } = new WorkInbox();

        /// <summary>한 해가 끝나 결산 앞에 업무함을 정리할 차례인지예요.</summary>
        public bool InboxReviewDue => YearEndPending && Inbox.Count > 0;

        /// <summary>놓친 일을 벌점 없이 업무함에 넣고 true예요 (직장의 <see cref="WorkSession.Miss"/>와 같은 몫).</summary>
        public bool Miss(WorkEvent missed)
        {
            Inbox.Add(new InboxItem(missed.Kind, missed.Day));
            return true;
        }

        /// <summary>그 사건을 지금 하면 바뀌는 돈과 게이지예요 (지금 단계·자리의 기본 월 매출로 셈해요).</summary>
        public (int money, GaugeType gauge, int change) Offer(WorkEventKind kind, bool late) =>
            ShopRules.EventEffect(kind, ShopRules.BaseSales(Books.Kind, Books.Stage, Books.Spot), late);

        /// <summary>장사 중이고, 돈이 드는 일이면 돈이 있는지예요.</summary>
        public bool CanHandle(WorkEventKind kind)
        {
            if (State != ShopState.Open)
            {
                return false;
            }

            int money = Offer(kind, false).money;
            return money >= 0 || _school.Money + money >= 0;
        }

        /// <summary>
        /// 사건을 해요. late는 업무함에서 연 일이에요 (말풍선이면 null). 못 하거나 이미 한 일이면 false예요. 돈은 가진 돈과
        /// 올해 순이익에 같이 넣어요 (결정 706).
        /// </summary>
        public bool Handle(WorkEventKind kind, InboxItem late)
        {
            if (!CanHandle(kind) || (late != null && !Inbox.Remove(late)))
            {
                return false;
            }

            (int money, GaugeType gauge, int change) = Offer(kind, late != null);
            _school.AddMoney(money);
            Books.YearProfit += money;
            WorkRules.AddSurvival(_school, gauge, change);
            return true;
        }

        // 장사 중이면 올해 날짜를 새로 뽑고, 아니면 남은 사건을 비워요.
        private void PlanEvents()
        {
            if (_eventRandom != null && State == ShopState.Open)
            {
                Events.PlanShopYear(ShopRules.EventsPerKind, _eventRandom);
            }
            else
            {
                Events.Clear();
            }
        }

        // 해의 마지막 칸이 끝났으면 안 뜬 일도 원래 날짜로 업무함에 모아요 (직장과 같아요, 게시판 72).
        private void OnSlotCompleted(ChoiceData choice)
        {
            if (YearEndPending)
            {
                Events.TakeAll().ForEach(left => Miss(left));
            }
        }

        private void InboxToSave(LifeData life)
        {
            life.shop_inbox_kinds = Inbox.Items.Select(item => (int)item.Kind).ToList();
            life.shop_inbox_days = Inbox.Items.Select(item => item.Day).ToList();
        }

        private static bool IsInboxValid(LifeData life) =>
            life.shop_inbox_kinds != null && life.shop_inbox_days != null
            && life.shop_inbox_kinds.Count == life.shop_inbox_days.Count
            && life.shop_inbox_kinds.TrueForAll(kind => ShopRules.IsShopEvent((WorkEventKind)kind))
            && life.shop_inbox_days.TrueForAll(WorkEvents.IsDayOrUnknown);

        private void RestoreInbox(LifeData life)
        {
            for (var i = 0; i < life.shop_inbox_kinds.Count; i++)
            {
                Inbox.Add(new InboxItem((WorkEventKind)life.shop_inbox_kinds[i], life.shop_inbox_days[i]));
            }
        }
    }
}
