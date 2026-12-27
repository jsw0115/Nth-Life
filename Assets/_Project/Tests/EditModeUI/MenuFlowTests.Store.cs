using System;
using System.Collections.Generic;
using System.Linq;
using NthLife.Characters;
using NthLife.DataModels;
using NUnit.Framework;
using TMPro;
using UnityEngine.UI;

namespace NthLife.UI.Tests
{
    // 상점의 결제 상품: 상품·받는 것·환불 안내·구매 내역·복원 흐름이에요 (게시판 29, 결정 649). 시험 결제만 써요.
    public sealed partial class MenuFlowTests
    {
        private const string SuitName = "화이트 정장";
        private const string SuitId = "premium_white_suit";

        // 출시 빌드(스토어 없음)는 구매·복원이 "결제 준비 중"이고 가격 칸이 비어 있어요.
        [Test]
        public void ShopWithoutAStoreOnlySaysPreparing()
        {
            using (TownRig rig = TownRig.AtAcademy())
            {
                rig.Call("OpenShop");
                Assert.That(CardButtonOf(rig, "구매 복원 · 결제 준비 중").interactable, Is.False);
                Click(rig, SuitName);
                Assert.That(CardButtonOf(rig, "결제 준비 중").interactable, Is.False);
                Assert.That(Message(rig), Does.Contain("받는 것").And.Contain("7일 안에 환불"));
                Assert.That(Message(rig), Does.Contain("가격: \n"), "가격 칸은 비워 둬요");
            }
        }

        [Test]
        public void TestPurchaseIsSavedAndShowsInHistory()
        {
            using (TownRig rig = TownRig.AtAcademy())
            {
                BuySuit(rig);
                Assert.That(Message(rig), Does.Contain(StorePresenter.Thanks));
                Assert.That(CardButtonOf(rig, "이미 가졌어요").interactable, Is.False);
                Assert.That(rig.Reload().Data.account.closet.owned, Does.Contain(SuitId), "바로 저장해요");
                Click(rig, "뒤로");
                Click(rig, "구매 내역");
                Assert.That(Message(rig), Does.Match(@"\d{4}\.\d{2}\.\d{2} · " + SuitName));
            }
        }

        [Test]
        public void BoughtOutfitCanBeRestoredAndSurvivesAbandoningTheLife()
        {
            using (TownRig rig = TownRig.AtAcademy())
            {
                BuySuit(rig);
                Click(rig, "뒤로");
                Click(rig, "구매 복원");
                Assert.That(Message(rig), Does.Contain("되살릴 구매가 없어요"));
                Click(rig, "뒤로");
                rig.Saves.Data.account.closet.owned.Remove(SuitId);
                Click(rig, "구매 복원");
                Assert.That(Message(rig), Does.Contain("구매한 것 1개"));
                rig.Call("AbandonLife");
                AccountData account = rig.Reload().Data.account;
                Assert.That(account.purchases.Count, Is.EqualTo(1), "판을 버려도 남아요");
                Assert.That(account.closet.owned, Does.Contain(SuitId));
            }
        }

        // 미성년자는 보호자 동의를 한 번 더 묻고, 한 번 답하면 다시 묻지 않아요 (결정 755). 묶음은 살 때마다 줘요.
        [Test]
        public void MinorIsAskedOnceAndPacksCanBeBoughtAgain()
        {
            using (TownRig rig = TownRig.AtAcademy())
            {
                rig.Set("_store", new FakeStore());
                int before = rig.Saves.Data.account.rebirth_stones;
                rig.Call("OpenShop");
                Click(rig, "환생석·코인 받기");
                Click(rig, "묶음 사기");
                Click(rig, "환생석 30개");
                Click(rig, "사기");
                Click(rig, "만 19세 미만이에요");
                Click(rig, "취소");
                Assert.That(rig.Saves.Data.account.purchases, Is.Empty, "동의하지 않으면 사지 않아요");
                Click(rig, "사기");
                Click(rig, "만 19세 미만이에요");
                Click(rig, "동의를 받았어요");
                Click(rig, "사기");
                AccountData saved = rig.Reload().Data.account;
                Assert.That((saved.rebirth_stones, saved.purchases.Count), Is.EqualTo((before + 60, 2)));
            }
        }

        [Test] // 취소와 실패는 둘 다 null이에요. 아무것도 주지 않고 같은 카드에서 다시 살 수 있어요.
        public void CancelledPurchaseGivesNothing()
        {
            using (TownRig rig = TownRig.AtAcademy())
            {
                LateStore store = AskForSuit(rig);
                store.Buys[0](null);
                Assert.That(CardButtonOf(rig, "사기").interactable, Is.True);
                Assert.That(rig.Saves.Data.account.purchases, Is.Empty);
                Assert.That(rig.Saves.Data.account.closet.owned, Is.Empty);
                Click(rig, "사기");
                Assert.That(store.Buys.Count, Is.EqualTo(2));
            }
        }

        [Test] // 결과가 늦게 와도 그때 지급하고 저장해요. 기다리는 동안에는 나이 확인이 아니라 상품 카드예요.
        public void LatePurchaseIsGrantedWhenItArrives()
        {
            using (TownRig rig = TownRig.AtAcademy())
            {
                LateStore store = AskForSuit(rig);
                Assert.That(CardTitle(rig), Is.EqualTo(SuitName));
                Assert.That(rig.Saves.Data.account.purchases, Is.Empty);
                store.Buys[0](SuitTransaction);
                Assert.That(Message(rig), Does.Contain(StorePresenter.Thanks));
                Assert.That(CardButtonOf(rig, "이미 가졌어요").interactable, Is.False);
                Assert.That(rig.Reload().Data.account.closet.owned, Does.Contain(SuitId));
            }
        }

        // 기다리는 동안 같은 카드에서 또 눌러도 스토어는 한 번만 불러요. 답이 영영 없어도 나갔다 오면 다시 살 수 있어요.
        [Test]
        public void PressingAgainWhileWaitingAsksTheStoreOnce()
        {
            using (TownRig rig = TownRig.AtAcademy())
            {
                LateStore store = AskForSuit(rig);
                Click(rig, "사기");
                Click(rig, "사기");
                Assert.That(store.Buys.Count, Is.EqualTo(1));
                Click(rig, "뒤로");
                Click(rig, SuitName);
                Click(rig, "사기");
                Assert.That(store.Buys.Count, Is.EqualTo(2));
            }
        }

        [Test] // 묶음은 옷과 달리 두 번 주면 티가 나요. 같은 거래는 한 번만 줘요.
        public void SameTransactionTwiceGrantsOnePack()
        {
            using (TownRig rig = TownRig.AtAcademy())
            {
                var store = new LateStore();
                rig.Set("_store", store);
                int before = rig.Saves.Data.account.rebirth_stones;
                rig.Call("OpenShop");
                Click(rig, "환생석·코인 받기");
                Click(rig, "묶음 사기");
                Click(rig, "환생석 30개");
                Click(rig, "사기");
                Click(rig, "만 19세 이상이에요");
                var bought = new StoreTransaction("t1", "stones_30");
                store.Buys[0](bought);
                store.Buys[0](bought);
                AccountData saved = rig.Reload().Data.account;
                Assert.That((saved.rebirth_stones, saved.purchases.Count), Is.EqualTo((before + 30, 1)));
            }
        }

        [TestCase(true)]
        [TestCase(false)] // 늦은 답은 그새 연 다른 카드를 덮지 않아요. 산 것이면 지급하고 저장해요.
        public void LateAnswerDoesNotCoverAnotherCard(bool paid)
        {
            using (TownRig rig = TownRig.AtAcademy())
            {
                LateStore store = AskForSuit(rig);
                Click(rig, "뒤로");
                Click(rig, "닫기");
                string before = Message(rig);
                store.Buys[0](paid ? SuitTransaction : (StoreTransaction?)null);
                Assert.That(Message(rig), Is.EqualTo(before));
                Assert.That(rig.Reload().Data.account.purchases.Count, Is.EqualTo(paid ? 1 : 0));
            }
        }

        [Test] // 연말 결산 화면에서 온 답도 지급하고 저장하고, 결산을 덮지 않아요.
        public void LatePurchaseAtYearEndKeepsTheYearEndScreen()
        {
            WorkPlay play = WorkPlay.Begin();
            play.Year();
            using (TownRig rig = TownRig.AtYearEnd(play, null))
            {
                LateStore store = AskForSuit(rig);
                rig.Call("ShowYearEnd");
                string before = Message(rig);
                store.Buys[0](SuitTransaction);
                Assert.That(Message(rig), Is.EqualTo(before));
                Assert.That(CardTitle(rig), Is.Null);
                Assert.That(rig.Reload().Data.account.closet.owned, Does.Contain(SuitId));
            }
        }

        [Test] // 답이 오기 전에 상품 카드를 다시 열었으면 그 카드를 새로 그려요. 산 옷에 [사기]가 남지 않아요.
        public void LatePurchaseRefreshesTheReopenedProductCard()
        {
            using (TownRig rig = TownRig.AtAcademy())
            {
                LateStore store = AskForSuit(rig);
                Click(rig, "뒤로");
                Click(rig, SuitName);
                store.Buys[0](SuitTransaction);
                Assert.That(Message(rig), Does.Contain(StorePresenter.Thanks));
                Assert.That(CardButtonOf(rig, "이미 가졌어요").interactable, Is.False);
            }
        }

        [Test]
        public void LatePurchaseAfterAbandoningTheLifeIsStillGranted()
        {
            using (TownRig rig = TownRig.AtAcademy())
            {
                LateStore store = AskForSuit(rig);
                rig.Call("AbandonLife");
                store.Buys[0](SuitTransaction);
                AssertGrantedOnTheStartScreen(rig);
            }
        }

        [Test] // 지운 계정 뒤에 온 결제도 돈을 낸 것이라 새 계정에 줘요.
        public void LatePurchaseAfterDeletingTheAccountIsStillGranted()
        {
            using (TownRig rig = TownRig.AtAcademy())
            {
                LateStore store = AskForSuit(rig);
                rig.Call("OpenSettings");
                Click(rig, "계정");
                Click(rig, "계정 삭제");
                Click(rig, "다음");
                Click(rig, "모두 지우기");
                store.Buys[0](SuitTransaction);
                AssertGrantedOnTheStartScreen(rig);
            }
        }

        [Test] // 복원도 늦게 와요. 두 번 눌러도 스토어는 한 번만 부르고, 결과는 같은 상점 카드에 보여요.
        public void LateRestoreShowsItsResultOnce()
        {
            using (TownRig rig = TownRig.AtAcademy())
            {
                var store = new LateStore();
                rig.Set("_store", store);
                rig.Call("OpenShop");
                Click(rig, "구매 복원");
                Click(rig, "구매 복원");
                Assert.That(store.Restores.Count, Is.EqualTo(1));
                store.Restores[0](new[] { SuitTransaction });
                Assert.That(Message(rig), Does.Contain("구매한 것 1개"));
                Assert.That(rig.Reload().Data.account.closet.owned, Does.Contain(SuitId));
            }
        }

        [Test]
        public void LateRestoreDoesNotCoverAnotherCard()
        {
            using (TownRig rig = TownRig.AtAcademy())
            {
                var store = new LateStore();
                rig.Set("_store", store);
                rig.Call("OpenShop");
                Click(rig, "구매 복원");
                Click(rig, "닫기");
                string before = Message(rig);
                store.Restores[0](new[] { SuitTransaction });
                Assert.That(Message(rig), Is.EqualTo(before));
                Assert.That(rig.Reload().Data.account.closet.owned, Does.Contain(SuitId));
            }
        }

        private static readonly StoreTransaction SuitTransaction =
            new StoreTransaction("t1", "outfit_premium_white_suit");

        // 답을 늦게 주는 스토어로 화이트 정장의 [사기]를 눌러요.
        private static LateStore AskForSuit(TownRig rig)
        {
            var store = new LateStore();
            rig.Set("_store", store);
            rig.Call("OpenShop");
            Click(rig, SuitName);
            Click(rig, "사기");
            Click(rig, "만 19세 이상이에요");
            return store;
        }

        private static void AssertGrantedOnTheStartScreen(TownRig rig)
        {
            Assert.That(CardTitle(rig), Is.Null, "시작 화면에 카드를 띄우지 않아요");
            Assert.That(rig.Get<StartView>("_start").gameObject.activeSelf, Is.True);
            Assert.That(rig.Reload().Data.account.closet.owned, Does.Contain(SuitId));
        }

        // 저장할 수 없으면 팔지 않아요: 산 것이 앱을 끄면 사라져요.
        [Test]
        public void NothingIsSoldWhenTheSaveCannotBeWritten()
        {
            using (TownRig rig = TownRig.AtAcademy(NewerThanApp()))
            {
                rig.Set("_store", new FakeStore());
                rig.Call("OpenShop");
                Click(rig, SuitName);
                Assert.That(CardButtonOf(rig, "지금은 살 수 없어요").interactable, Is.False);
            }
        }

        // 저장할 수 없으면 구매처럼 복원도 안 해요: "되살렸어요"라고 한 옷이 앱을 끄면 사라져요.
        [Test]
        public void NothingIsRestoredWhenTheSaveCannotBeWritten()
        {
            using (TownRig rig = TownRig.AtAcademy(NewerThanApp()))
            {
                rig.Set("_store", new FakeStore());
                rig.Call("OpenShop");
                ClayButton restore = rig.Get<WorkCardPopup>("_workCard").GetComponentsInChildren<ClayButton>()
                    .First(b => b.GetComponentInChildren<TMP_Text>().text.Contains("복원"));
                Assert.That(restore.GetComponentInChildren<Button>().interactable, Is.False);
            }
        }

        // 시험 결제를 넣고 상점에서 화이트 정장을 사요.
        private static void BuySuit(TownRig rig)
        {
            rig.Set("_store", new FakeStore());
            rig.Call("OpenShop");
            Click(rig, SuitName);
            Assert.That(Message(rig), Does.Contain("시험 결제"));
            Click(rig, "사기");
            Click(rig, "만 19세 이상이에요");
        }

        private static string Message(TownRig rig) => string.Join("\n", Texts(rig));

        private static Button CardButtonOf(TownRig rig, string label) =>
            rig.Get<WorkCardPopup>("_workCard").GetComponentsInChildren<ClayButton>()
                .First(b => b.GetComponentInChildren<TMP_Text>().text == label)
                .GetComponentInChildren<Button>();

        // 답을 바로 주지 않아요. 테스트가 원하는 때에 done을 불러요.
        private sealed class LateStore : IStore
        {
            public readonly List<Action<StoreTransaction?>> Buys = new List<Action<StoreTransaction?>>();

            public readonly List<Action<IReadOnlyList<StoreTransaction>>> Restores =
                new List<Action<IReadOnlyList<StoreTransaction>>>();

            public string Price(string product) => "시험 가격";

            public void Buy(string product, Action<StoreTransaction?> done) => Buys.Add(done);

            public void Past(Action<IReadOnlyList<StoreTransaction>> done) => Restores.Add(done);
        }
    }
}
