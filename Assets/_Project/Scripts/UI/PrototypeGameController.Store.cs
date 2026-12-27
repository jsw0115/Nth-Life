using System;
using System.Collections.Generic;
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

        // 결제·복원의 답을 기다리는 카드예요. 그 카드에서 또 누르는 것만 막아요. 카드를 다시 열면 번호가 바뀌어서
        // 답이 영영 없어도 갇히지 않아요. 두 번 주지 않는 것은 저장한 거래 번호가 맡아요 (<see cref="Purchases.Grant"/>).
        private int _waitingCard;
        private (int card, string product) _productCard; // 마지막으로 연 결제 상품 카드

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
            ShowProduct(outfit.product, StorePresenter.Product(outfit, Store?.Price(outfit.product), buy, note,
                () => Guarded(() => OnBuy(outfit.product, StorePresenter.Thanks, line => OpenProduct(outfit, line))),
                () => Guarded(OpenShop), figure => figure.Dress(_look, outfit, map.Gender, map.Stage)));
        }

        private void ShowProduct(string product, WorkCardData data)
        {
            ShowOpened(data);
            _productCard = (_cardSerial, product);
        }

        private bool StillShown(int card) => card == _cardSerial && _workCard.gameObject.activeSelf;

        private void OpenRemoveAds() => ShowRemoveAds(string.Empty);

        private void ShowRemoveAds(string note) => ShowProduct(Purchases.RemoveAds, StorePresenter.RemoveAds(
            Store?.Price(Purchases.RemoveAds),
            StorePresenter.PlainButton(_saves.Data.account.ad_removed, Store != null, _saves.CanWrite), note,
            () => Guarded(() => OnBuy(Purchases.RemoveAds, StorePresenter.AdsRemoved, ShowRemoveAds)),
            () => Guarded(OpenAds)));

        private void OpenPacks() => ShowOpened(StorePresenter.Packs(
            pack => Guarded(() => ShowPack(pack, string.Empty)), () => Guarded(OpenAds)));

        private void ShowPack(CurrencyPack pack, string note) => ShowProduct(pack.Product, StorePresenter.Pack(
            pack, Store?.Price(pack.Product), StorePresenter.PlainButton(false, Store != null, _saves.CanWrite), note,
            () => Guarded(() => OnBuy(pack.Product, StorePresenter.PackThanks(pack), line => ShowPack(pack, line))),
            () => Guarded(OpenPacks)));

        // 첫 결제 전에 나이를 한 번 묻고, 상품을 산 뒤 결과 줄과 함께 상품 카드를 다시 열어요 (reopen).
        private void OnBuy(string product, string thanks, Action<string> reopen)
        {
            if (_saves.Data.account.buyer_checked)
            {
                Pay(product, thanks, reopen);
                return;
            }

            Action cancel = () => Guarded(() => reopen(string.Empty));
            Action agreed = () => Guarded(() =>
            {
                _saves.Data.account.buyer_checked = true; // 결제를 취소해도 다시 묻지 않게 바로 저장해요
                SaveAccount();
                reopen(string.Empty); // 답이 늦으면 나이 확인 카드가 아니라 상품 카드에서 기다려요
                Pay(product, thanks, reopen);
            });
            ShowOpened(StorePresenter.AskAge(agreed,
                () => Guarded(() => ShowOpened(StorePresenter.AskGuardian(agreed, cancel))), cancel));
        }

        private void Pay(string product, string thanks, Action<string> reopen)
        {
            if (_waitingCard == _cardSerial)
            {
                return; // 답을 기다리는 카드에서 또 눌렀어요
            }

            _waitingCard = _cardSerial;
            bool answered = false; // 같은 답이 또 와도 화면은 한 번만 바꿔요
            Store.Buy(product, bought =>
            {
                string line = Deliver(bought, thanks);
                if (!answered && StillShown(_productCard.card) && _productCard.product == product)
                {
                    reopen(line);
                }

                answered = true;
            });
        }

        // 화면이 어디에 있든 지급하고 저장한 뒤, 상품 카드에 보일 줄을 돌려줘요. 취소·실패면 빈 줄이에요.
        private string Deliver(StoreTransaction? bought, string thanks)
        {
            if (bought == null)
            {
                return string.Empty;
            }

            GrantResult result = Purchases.Grant(_saves.Data.account, Clothes, bought.Value, UnixNow());
            // shortcut: 진짜 스토어를 붙일 때는 저장이 된 것을 확인한 뒤에 거래를 마쳐야 해요
            SaveAccount();
            _grade.SetCoins(_closet.Coins); // 코인 묶음이면 위쪽 코인도 바로 바뀌어요
            return result == GrantResult.Rejected ? StorePresenter.NotGranted : thanks;
        }

        private void OnRestore()
        {
            int card = _cardSerial;
            if (_waitingCard == card)
            {
                return;
            }

            _waitingCard = card;
            Store.Past(past => OnRestored(past, card));
        }

        private void OnRestored(IReadOnlyList<StoreTransaction> past, int card)
        {
            int count = Purchases.Restore(_saves.Data.account, Clothes, past, UnixNow());
            SaveAccount();
            if (StillShown(card))
            {
                ShowOpened(StorePresenter.Restored(count, () => Guarded(OpenShop)));
            }
        }

        private void OpenHistory() => ShowOpened(
            StorePresenter.History(_saves.Data.account.purchases, Clothes, () => Guarded(OpenShop)));
    }
}
