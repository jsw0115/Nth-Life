using System;
using System.Collections.Generic;
using System.Linq;
using NthLife.DataModels;

namespace NthLife.Characters
{
    /// <summary>스토어가 돌려주는 거래 하나예요.</summary>
    public readonly struct StoreTransaction
    {
        /// <summary>거래 번호와 상품 이름을 받아요.</summary>
        public StoreTransaction(string id, string product)
        {
            Id = id;
            Product = product;
        }

        /// <summary>거래 번호.</summary>
        public string Id { get; }

        /// <summary>상품 이름 (outfits.json의 product).</summary>
        public string Product { get; }
    }

    /// <summary>
    /// 스토어 창구예요. 지금은 에디터·시험의 가짜 결제(<c>FakeStore</c>)뿐이고 출시 빌드에는 없어요 (결정 649).
    /// </summary>
    public interface IStore
    {
        /// <summary>가격 칸에 보일 글자 (스토어가 준 값).</summary>
        string Price(string product);

        /// <summary>
        /// 사요. 산 거래를 done에 주고, 취소·실패면 null이에요. done은 메인 스레드에서 불러요. 바로 올 수도, 늦게 올 수도,
        /// 같은 거래가 두 번 올 수도, 영영 안 올 수도 있어요.
        /// </summary>
        void Buy(string product, Action<StoreTransaction?> done);

        /// <summary>이 계정이 예전에 산 거래를 done에 줘요 (구매 복원). 실패면 빈 목록이에요. done은 Buy처럼 불러요.</summary>
        void Past(Action<IReadOnlyList<StoreTransaction>> done);
    }

    /// <summary>지급 결과예요.</summary>
    public enum GrantResult
    {
        /// <summary>지급했어요.</summary>
        Granted,
        /// <summary>이미 지급한 거래 번호예요.</summary>
        AlreadyGranted,
        /// <summary>거래 번호가 비었거나 모르는 상품이라 적지 않았어요.</summary>
        Rejected,
    }

    /// <summary>
    /// 결제 상품 지급 규칙이에요: 같은 거래 번호는 한 번만 지급해요 (명세서 8-3, 결정 649). 옷은 옷장에
    /// 넣고 광고 제거는 계정에 표시해요 (결정 735). 묶음은 환생석이나 코인을 더해요 (결정 739). 게임 돈은 건드리지 않아요.
    /// </summary>
    public static class Purchases
    {
        /// <summary>광고 제거 상품 이름이에요. 스토어에 등록할 이름과 같아야 해요 (제안).</summary>
        public const string RemoveAds = "remove_ads";

        /// <summary>거래 하나를 지급해요. 지급하면 계정의 구매 내역에 적어요 (저장은 부르는 쪽이 해요).</summary>
        public static GrantResult Grant(
            AccountData account, Wardrobe wardrobe, StoreTransaction transaction, long atUtcMs)
        {
            OutfitData outfit = wardrobe.FindProduct(transaction.Product);
            CurrencyPack pack = CurrencyPacks.Find(transaction.Product);
            bool removeAds = transaction.Product == RemoveAds;
            if (string.IsNullOrEmpty(transaction.Id) || (outfit == null && pack == null && !removeAds))
            {
                return GrantResult.Rejected;
            }

            if (account.purchases.Exists(done => done.transaction_id == transaction.Id))
            {
                return GrantResult.AlreadyGranted;
            }

            account.purchases.Add(new PurchaseData
                { transaction_id = transaction.Id, product_id = transaction.Product, bought_at = atUtcMs });
            account.ad_removed |= removeAds;
            new Closet(account.closet).Give(outfit?.id);
            GivePack(account, pack);
            return GrantResult.Granted;
        }

        private static void GivePack(AccountData account, CurrencyPack pack)
        {
            if (pack != null)
            {
                account.rebirth_stones += pack.Stones;
                new Closet(account.closet).Earn(pack.Coins);
            }
        }

        /// <summary>
        /// 구매 복원: 스토어의 지난 거래를 지급하고, 내역에 있는데 없는 옷과 광고 제거를 다시 줘요. 새로 되살린 수를 돌려줘요.
        /// 묶음은 쓰면 없어지는 상품이라 복원하지 않아요 (결정 739).
        /// </summary>
        public static int Restore(
            AccountData account, Wardrobe wardrobe, IEnumerable<StoreTransaction> past, long atUtcMs)
        {
            int before = Owned(account);
            foreach (StoreTransaction transaction in past.Where(done => CurrencyPacks.Find(done.Product) == null))
            {
                Grant(account, wardrobe, transaction, atUtcMs);
            }

            var closet = new Closet(account.closet);
            foreach (PurchaseData done in account.purchases)
            {
                closet.Give(wardrobe.FindProduct(done.product_id)?.id); // 데이터에서 사라진 상품은 건너뛰어요
                account.ad_removed |= done.product_id == RemoveAds;
            }

            return Owned(account) - before;
        }

        private static int Owned(AccountData account) => account.closet.owned.Count + (account.ad_removed ? 1 : 0);
    }
}
