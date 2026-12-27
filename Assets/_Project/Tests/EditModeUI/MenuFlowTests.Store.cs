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

        [Test]
        public void CancelledPurchaseGivesNothing()
        {
            using (TownRig rig = TownRig.AtAcademy())
            {
                rig.Set("_store", new CancellingStore());
                rig.Call("OpenShop");
                Click(rig, SuitName);
                Click(rig, "사기");
                Click(rig, "만 19세 이상이에요");
                Assert.That(CardButtonOf(rig, "사기").interactable, Is.True);
                Assert.That(rig.Saves.Data.account.purchases, Is.Empty);
                Assert.That(rig.Saves.Data.account.closet.owned, Is.Empty);
            }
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

        private sealed class CancellingStore : IStore
        {
            public string Price(string product) => "시험 가격";

            public StoreTransaction? Buy(string product) => null;

            public IReadOnlyList<StoreTransaction> Past() => new StoreTransaction[0];
        }
    }
}
