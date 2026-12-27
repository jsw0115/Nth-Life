using System;
using NthLife.Characters;
using NthLife.DataModels;
using UnityEngine;

namespace NthLife.UI
{
    /// <summary>
    /// 상점의 결제 상품을 이어요 (게시판 29, 결정 649). 결제 패키지와 서버는 아직 없어요. 지급은
    /// <see cref="Purchases"/>가 정하고, 산 기록은 계정(<see cref="SaveData.account"/>)에 남아요.
    /// </summary>
    public sealed partial class PrototypeGameController
    {
        // 결제 창구예요. 출시 빌드에는 넣는 곳이 없어서 늘 null이고 버튼은 "결제 준비 중"이에요.
        private IStore _store;

        private IStore Store
        {
            get
            {
#if UNITY_EDITOR
                if (_store == null && Application.isPlaying)
                {
                    _store = new FakeStore(); // 에디터 실행의 시험 결제예요. 편집 모드 시험은 _store를 직접 넣어요
                }
#endif
                return _store;
            }
        }

        private Wardrobe Clothes => _assets.Parts != null ? _assets.Parts.Wardrobe : null;

        private void OpenShop()
        {
            Action restore = Store == null ? (Action)null : () => Guarded(OnRestore);
            ShowOpened(StorePresenter.Shop(Clothes?.Products ?? Array.Empty<OutfitData>(),
                outfit => Guarded(() => OpenProduct(outfit)), () => Guarded(OpenAds),
                () => Guarded(OpenHistory), restore, () => Guarded(OpenClosetFromCard), () => Guarded(OpenMenu),
                _saves.CanWrite));
        }

        private void OpenProduct(OutfitData outfit, string note = "")
        {
            TownMap map = _grade.Map;
            (string, bool) buy = StorePresenter.BuyButton(
                outfit, _closet, map.Gender, map.Stage, Store != null, _saves.CanWrite);
            ShowOpened(StorePresenter.Product(outfit, Store?.Price(outfit.product), buy, note,
                () => Guarded(() => OnBuy(outfit.product, StorePresenter.Thanks, line => OpenProduct(outfit, line))),
                () => Guarded(OpenShop), figure => figure.Dress(_look, outfit, map.Gender, map.Stage)));
        }

        private void OpenRemoveAds() => ShowRemoveAds(string.Empty);

        private void ShowRemoveAds(string note) => ShowOpened(StorePresenter.RemoveAds(
            Store?.Price(Purchases.RemoveAds),
            StorePresenter.RemoveAdsButton(_saves.Data.account.ad_removed, Store != null, _saves.CanWrite), note,
            () => Guarded(() => OnBuy(Purchases.RemoveAds, StorePresenter.AdsRemoved, ShowRemoveAds)),
            () => Guarded(OpenAds)));

        // 상품을 사고 결과 줄과 함께 상품 카드를 다시 열어요 (reopen).
        private void OnBuy(string product, string thanks, Action<string> reopen)
        {
            StoreTransaction? bought = Store.Buy(product);
            if (bought == null)
            {
                reopen(string.Empty); // 취소했거나 결제가 안 됐어요
                return;
            }

            GrantResult result = Purchases.Grant(_saves.Data.account, Clothes, bought.Value, UnixNow());
            // shortcut: 진짜 스토어를 붙일 때는 저장이 된 것을 확인한 뒤에 거래를 마쳐야 해요
            SaveAccount();
            reopen(result == GrantResult.Rejected ? StorePresenter.NotGranted : thanks);
        }

        private void OnRestore()
        {
            int count = Purchases.Restore(_saves.Data.account, Clothes, Store.Past(), UnixNow());
            SaveAccount();
            ShowOpened(StorePresenter.Restored(count, () => Guarded(OpenShop)));
        }

        private void OpenHistory() => ShowOpened(
            StorePresenter.History(_saves.Data.account.purchases, Clothes, () => Guarded(OpenShop)));
    }
}
