using NthLife.Life;

namespace NthLife.UI
{
    /// <summary>가게 주인의 칸 앞에 뜰 화면이에요 (게시판 13).</summary>
    public enum ShopStep
    {
        None,
        YearEnd,
        Ending,
        OldAge,
        AgeCard,
        LossCard,
    }

    /// <summary>가게 주인의 칸 앞 화면 차례예요. 직장의 <see cref="WorkFlow"/>와 같은 몫이에요.</summary>
    public static class ShopFlow
    {
        /// <summary>지금 가게가 그 사람의 일인지예요 (장사 중, 접은 해, 가게를 넘긴 노후).</summary>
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
                return ShopStep.YearEnd;
            }

            if (endingDue)
            {
                return ShopStep.Ending;
            }

            if (shop.State == ShopState.Retired)
            {
                return ShopStep.OldAge;
            }

            return shop.AgeCard ? ShopStep.AgeCard : shop.LossCard ? ShopStep.LossCard : ShopStep.None;
        }
    }
}
