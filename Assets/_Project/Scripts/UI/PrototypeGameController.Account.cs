using System;
using NthLife.Characters;
using NthLife.DataModels;
using UnityEngine;

namespace NthLife.UI
{
    /// <summary>
    /// 설정의 계정·앱 정보와 상점의 광고 보상을 이어요 (결정 734~738). 광고·로그인 패키지는 아직 없어요. 진짜 창구를
    /// 붙이면 <c>_ads</c>와 <c>_signIn</c>에 넣어요.
    /// </summary>
    public sealed partial class PrototypeGameController
    {
        // 출시 빌드에는 넣는 곳이 없어서 늘 null이고 버튼은 "준비 중"이에요 (결제의 _store와 같은 방식).
        private IRewardAds _ads;
        private ISignIn _signIn;

        // 에디터 실행의 시험 창구예요. 편집 모드 시험은 직접 넣어요.
        private void UseFakesInEditor()
        {
#if UNITY_EDITOR
            if (Application.isPlaying)
            {
                _ads ??= new FakeRewardAds();
                _signIn ??= new FakeSignIn();
            }
#endif
        }

        private void OpenAppInfo() => ShowOpened(AccountPresenter.AppInfo(AppProfile.Current, Application.version,
            () => Guarded(() => Application.OpenURL(AppProfile.Current.MailUrl)),
            () => Guarded(() => Application.OpenURL(AppProfile.Current.PrivacyUrl)), () => Guarded(OpenSettings)));

        private void OpenAccount() => ShowAccount(string.Empty);

        private void ShowAccount(string note)
        {
            UseFakesInEditor();
            Action<SignInProvider> link = null;
            if (_signIn != null)
            {
                link = provider => Guarded(() => _signIn.Link(provider, AfterSignIn));
            }

            ShowOpened(AccountPresenter.Account(_signIn?.Current ?? SignInProvider.Guest, note, link,
                () => Guarded(() => _signIn.SignOut(AfterSignIn)), () => Guarded(OpenSettings),
                () => Guarded(AskDelete)));
        }

        private void AfterSignIn(bool ok) => ShowAccount(ok ? string.Empty : AccountPresenter.SignInFailed);

        // 지워지는 것을 보여 주고 두 번 물은 뒤 바로 지워요 (결정 222·738).
        private void AskDelete() => ShowOpened(AccountPresenter.AskDelete(_saves.CanWrite,
            () => Guarded(ConfirmDelete), () => Guarded(OpenAccount)));

        private void ConfirmDelete() => ShowOpened(AccountPresenter.ConfirmDelete(
            () => Guarded(DeleteAccount), () => Guarded(OpenAccount)));

        private void DeleteAccount()
        {
            if (_signIn == null)
            {
                EraseSave(true);
                return;
            }

            _signIn.Delete(EraseSave);
        }

        // 계정을 지운 뒤 기기의 세이브를 지우고, 새 세이브로 옷장·업적·글자 크기를 다시 이어 시작 화면으로 가요.
        private void EraseSave(bool accountDeleted)
        {
            if (!accountDeleted || !_saves.Erase())
            {
                ShowAccount(AccountPresenter.DeleteFailed);
                return;
            }

            _attendanceNews = string.Empty; // 지운 계정의 출석 소식이 다음 인생에 뜨지 않아요
            BindAccount();
            ApplyWornTitle();
            DropLife();
        }

        private void OpenAds() => ShowAds(string.Empty);

        private void ShowAds(string note)
        {
            UseFakesInEditor();
            AccountData account = _saves.Data.account;
            int left = new AdRewards(account).Left(_clock.Today);
            ShowOpened(AccountPresenter.Ads(
                AccountPresenter.AdsMessage(left, account.rebirth_stones, _closet.Coins, note),
                AccountPresenter.WhyNoAd(_ads != null, account.ad_removed, _saves.CanWrite, left), account.ad_removed,
                prize => Guarded(() => OnWatchAd(prize)), () => Guarded(OpenPacks), () => Guarded(OpenRemoveAds),
                () => Guarded(OpenShop)));
        }

        private void OnWatchAd(AdPrize prize)
        {
            if (_saves.Data.account.ad_removed)
            {
                AfterAd(true, prize);
                return;
            }

            _ads.Show(finished => AfterAd(finished, prize));
        }

        private void AfterAd(bool finished, AdPrize prize)
        {
            bool rewarded = finished && new AdRewards(_saves.Data.account).Claim(_clock.Today, prize);
            if (rewarded)
            {
                SaveAccount();
                _grade.SetCoins(_closet.Coins);
            }

            ShowAds(rewarded ? AccountPresenter.AdRewarded(prize) : AccountPresenter.AdNotFinished);
        }
    }
}
