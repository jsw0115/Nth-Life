using System;
using NthLife.Characters;
using NthLife.DataModels;
using NthLife.Save;
using NUnit.Framework;

namespace NthLife.UI.Tests
{
    // 설정의 계정·앱 정보와 상점의 광고 흐름이에요 (결정 734~738). 가짜 광고와 가짜 로그인만 써요.
    public sealed partial class MenuFlowTests
    {
        [Test]
        public void SettingsOpenAccountAndAppInfo()
        {
            using (TownRig rig = TownRig.AtAcademy())
            {
                rig.Call("OpenSettings");
                Click(rig, "앱 정보");
                Assert.That(Message(rig), Does.Contain("N회차 인생 (Nth Life)"));
                Click(rig, "뒤로");
                Click(rig, "계정");
                Assert.That(CardTitle(rig), Is.EqualTo("계정"));
                Click(rig, "뒤로");
                Assert.That(CardTitle(rig), Is.EqualTo("설정"));
            }
        }

        [Test]
        public void SignInAndOutUpdateTheCard()
        {
            using (TownRig rig = TownRig.AtAcademy())
            {
                rig.Set("_signIn", new FakeSignIn());
                rig.Call("OpenSettings");
                Click(rig, "계정");
                Click(rig, "Google로 이어 하기");
                Assert.That(Message(rig), Does.Contain("Google 계정에 이어져 있어요"));
                Click(rig, "로그아웃");
                Assert.That(Message(rig), Does.Contain("지금은 게스트예요"));
            }
        }

        [Test] // 광고 한 번에 환생석 1개, 다섯 번이면 버튼이 꺼지고 바로 저장해요
        public void FiveAdsADayAreSaved()
        {
            using (TownRig rig = TownRig.AtAcademy())
            {
                rig.Set("_ads", new FakeRewardAds());
                int before = rig.Saves.Data.account.rebirth_stones;
                rig.Call("OpenShop");
                Click(rig, "환생석·코인 받기");
                for (int i = 0; i < AdRewards.DailyCap; i++)
                {
                    Click(rig, "광고 보고 환생석 1개");
                }

                Assert.That(CardButtonOf(rig, "오늘은 다 받았어요").interactable, Is.False);
                AccountData saved = rig.Reload().Data.account;
                Assert.That((saved.rebirth_stones, saved.ads_today.count), Is.EqualTo((before + 5, 5)));
            }
        }

        [Test] // 코인을 고르면 코인 10개이고 환생석은 그대로예요 (결정 740)
        public void AdCanGiveCoins()
        {
            using (TownRig rig = TownRig.AtAcademy())
            {
                rig.Set("_ads", new FakeRewardAds());
                AccountData before = rig.Saves.Data.account;
                (int stones, int coins) = (before.rebirth_stones, before.closet.coins);
                rig.Call("OpenShop");
                Click(rig, "환생석·코인 받기");
                Click(rig, "광고 보고 코인 10개");
                Assert.That(Message(rig), Does.Contain("코인 10개를 받았어요"));
                AccountData saved = rig.Reload().Data.account;
                Assert.That((saved.rebirth_stones, saved.closet.coins), Is.EqualTo((stones, coins + 10)));
            }
        }

        [Test]
        public void UnfinishedAdGivesNothing()
        {
            using (TownRig rig = TownRig.AtAcademy())
            {
                rig.Set("_ads", new ClosedAds());
                int before = rig.Saves.Data.account.rebirth_stones;
                rig.Call("OpenShop");
                Click(rig, "환생석·코인 받기");
                Click(rig, "광고 보고 환생석 1개");
                Assert.That(Message(rig), Does.Contain(AccountPresenter.AdNotFinished));
                Assert.That(rig.Saves.Data.account.rebirth_stones, Is.EqualTo(before));
            }
        }

        [Test] // 광고 제거를 사면 광고 창구를 부르지 않고 받아요
        public void RemoveAdsSkipsTheAd()
        {
            using (TownRig rig = TownRig.AtAcademy())
            {
                rig.Set("_store", new FakeStore());
                rig.Set("_ads", new ClosedAds());
                int before = rig.Saves.Data.account.rebirth_stones;
                rig.Call("OpenShop");
                Click(rig, "환생석·코인 받기");
                Click(rig, "광고 제거");
                Click(rig, "사기");
                Click(rig, "만 19세 이상이에요");
                Assert.That(CardButtonOf(rig, "이미 가졌어요").interactable, Is.False);
                Click(rig, "뒤로");
                Click(rig, "환생석 1개 받기");
                AccountData saved = rig.Reload().Data.account;
                Assert.That((saved.ad_removed, saved.rebirth_stones), Is.EqualTo((true, before + 1)));
            }
        }

        [Test] // 계정 삭제: 두 번 물은 뒤 판과 계정이 모두 비고 시작 화면으로 가요 (결정 222)
        public void DeletingTheAccountEmptiesTheSave()
        {
            using (TownRig rig = TownRig.AtAcademy())
            {
                rig.Saves.Data.account.rebirth_stones = 9;
                rig.Get<Closet>("_closet").Earn(70);
                rig.Set("_attendanceNews", "출석 소식");
                rig.Call("OpenSettings");
                Click(rig, "계정");
                Click(rig, "계정 삭제");
                Click(rig, "다음");
                Assert.That(rig.Saves.Data.account.rebirth_stones, Is.EqualTo(9), "아직 지우지 않아요");
                Click(rig, "모두 지우기");
                Assert.That(CardTitle(rig), Is.Null);
                Assert.That(rig.Get<string>("_attendanceNews"), Is.Empty, "지운 계정의 소식은 버려요");
                Assert.That(rig.Get<StartView>("_start").gameObject.activeSelf, Is.True);
                Assert.That(rig.Get<Closet>("_closet").Coins, Is.Zero, "옷장도 새 세이브를 봐요");
                SaveData saved = rig.Reload().Data;
                Assert.That((saved.account.rebirth_stones, saved.account.closet.coins, saved.life.in_progress),
                    Is.EqualTo((0, 0, false)));
            }
        }

        // 중간에 닫은 광고예요.
        private sealed class ClosedAds : IRewardAds
        {
            public void Show(Action<bool> done) => done(false);
        }
    }
}
