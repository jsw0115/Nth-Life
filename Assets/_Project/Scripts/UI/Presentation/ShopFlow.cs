using NthLife.Life;

namespace NthLife.UI
{
    /// <summary>가게 주인의 칸 앞에 뜰 화면이에요 (게시판 13).</summary>
    public enum ShopStep
    {
        None,
        Inbox,
        YearEnd,
        Ending,
        OldAge,
        LossCard,
    }

    /// <summary>가게 주인의 칸 앞 화면 차례예요. 직장의 <see cref="WorkFlow"/>와 같은 몫이에요.</summary>
    public static class ShopFlow
    {
        /// <summary>지금 가게가 그 사람의 일인지예요 (장사 중, 접은 해, 가게 일이 끝난 노후).</summary>
        public static bool Owns(ShopSession shop) =>
            shop != null && (shop.IsRunning || shop.State == ShopState.Retired);

        /// <summary>결산이 먼저고, 엔딩 카드는 결산 바로 뒤예요 (결정 506). 가게 주인이 아니면 None이에요.</summary>
        public static ShopStep BeforeSlot(ShopSession shop, bool endingDue)
        {
            if (!Owns(shop))
            {
                return ShopStep.None;
            }

            if (shop.YearEndPending)
            {
                return shop.InboxReviewDue ? ShopStep.Inbox : ShopStep.YearEnd; // 업무함을 먼저 정리해요 (직장과 같아요)
            }

            if (endingDue)
            {
                return ShopStep.Ending;
            }

            if (shop.State == ShopState.Retired)
            {
                return ShopStep.OldAge;
            }

            return shop.LossCard ? ShopStep.LossCard : ShopStep.None;
        }
    }
}
