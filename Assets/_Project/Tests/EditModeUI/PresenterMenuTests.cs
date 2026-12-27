using System.Linq;
using NthLife.Characters;
using NthLife.DataModels;
using NthLife.Tests;
using NUnit.Framework;

namespace NthLife.UI.Tests
{
    /// <summary>
    /// 어른 마을 메뉴·상점·설정 카드예요 (구현계획_어른메뉴 Task 3, 결정 299·352·377·378).
    /// 문구 가운데 오너가 정하지 않은 것은 제안 문구예요.
    /// </summary>
    public sealed class PresenterMenuTests
    {
        private static readonly System.Action s_none = () => { };

        [Test]
        public void MenuCardListsClosetShopSettingsClose()
        {
            WorkCardData card = MenuPresenter.Menu(30, s_none, s_none, null, s_none, s_none);
            Assert.That(card.Title, Is.EqualTo("메뉴"));
            Assert.That(card.Message, Does.Contain("30코인"));
            Assert.That(card.Buttons.Select(b => b.Label), Is.EqualTo(new[] { "옷장", "상점", "설정", "닫기" }));
            Assert.That(card.Buttons.All(b => b.Enabled), Is.True);
        }

        [Test]
        public void MenuCardAddsAchievementsWhenGiven()
        {
            WorkCardData card = MenuPresenter.Menu(0, s_none, s_none, s_none, s_none, s_none);
            Assert.That(card.Buttons.Select(b => b.Label), Is.EqualTo(new[] { "옷장", "상점", "업적", "설정", "닫기" }));
            Assert.That(card.Buttons.Count, Is.LessThanOrEqualTo(WorkCardData.MaxButtons));
            Assert.That(card.Message, Does.Contain("0코인"));
        }

        [Test]
        public void MenuButtonsCallTheirActions()
        {
            string log = string.Empty;
            WorkCardData card = MenuPresenter.Menu(
                1, () => log += "C", () => log += "S", () => log += "A", () => log += "T", () => log += "X");
            foreach (CardButton button in card.Buttons)
            {
                button.Click();
            }

            Assert.That(log, Is.EqualTo("CSATX"));
        }

        // 판이 진행 중이면 [닫기] 앞에 [이 판 포기하기]가 붙어요. 버튼은 여섯이 넘지 않아요 (결정 433).
        [Test]
        public void MenuCardPutsAbandonLastInDangerColor()
        {
            string log = string.Empty;
            WorkCardData card = MenuPresenter.Menu(
                0, s_none, s_none, s_none, s_none, () => log += "X", () => log += "G");
            Assert.That(card.Buttons.Select(b => b.Label),
                Is.EqualTo(new[] { "옷장", "상점", "업적", "설정", "닫기", "이 판 포기하기" }));
            Assert.That(card.Buttons.Select(b => b.Kind), Is.EqualTo(new[]
            {
                ButtonKind.Secondary, ButtonKind.Secondary, ButtonKind.Secondary, ButtonKind.Secondary,
                ButtonKind.Primary, ButtonKind.Danger,
            }), "게시판 35");
            Assert.That(card.Buttons.Count, Is.LessThanOrEqualTo(WorkCardData.MaxButtons));
            card.Buttons[5].Click();
            card.Buttons[4].Click();
            Assert.That(log, Is.EqualTo("GX"), "G는 포기, X는 닫기");
        }

        // [가족]은 [상점] 바로 뒤에 붙고, family가 null이면 없어요. 모두 붙은 메뉴는 일곱 칸이에요 (구현계획_가족 Task 3).
        [Test]
        public void MenuHasFamilyOnlyAtWork()
        {
            string log = string.Empty;
            WorkCardData with = MenuPresenter.Menu(
                0, s_none, s_none, s_none, s_none, s_none, s_none, () => log += "F");
            Assert.That(with.Buttons.Select(b => b.Label),
                Is.EqualTo(new[] { "옷장", "상점", "가족", "업적", "설정", "닫기", "이 판 포기하기" }));
            Assert.That(with.Buttons.Count, Is.LessThanOrEqualTo(WorkCardData.MaxButtons));
            with.Buttons[2].Click();
            Assert.That(log, Is.EqualTo("F"));

            WorkCardData without = MenuPresenter.Menu(0, s_none, s_none, s_none, s_none, s_none, s_none);
            Assert.That(without.Buttons.Any(b => b.Label == "가족"), Is.False);
        }

        // 판 포기 확인 카드: 계정은 남는다고 알리고 [포기하기][취소]를 줘요 (결정 433).
        [Test]
        public void AbandonCardAsksAndSaysTheAccountStays()
        {
            string log = string.Empty;
            WorkCardData card = MenuPresenter.AbandonLife(() => log += "Y", () => log += "N");
            Assert.That(card.Title, Is.EqualTo("이 판 포기하기"));
            Assert.That(card.Message, Is.EqualTo("이 판을 포기할까요?\n코인과 업적은 남아요\n이 판에 쓴 환생석은 돌아오지 않아요"));
            Assert.That(card.Buttons.Select(b => b.Label), Is.EqualTo(new[] { "포기하기", "취소" }));
            card.Buttons[0].Click();
            card.Buttons[1].Click();
            Assert.That(log, Is.EqualTo("YN"));
        }

        [Test]
        public void ShopCardListsProductsHistoryRestoreAndCloset()
        {
            string log = string.Empty;
            OutfitData[] products = new Wardrobe(TestData.Outfits()).Products.ToArray();
            WorkCardData card = StorePresenter.Shop(products, p => log += p.id + ";", () => log += "A",
                () => log += "H", () => log += "R", () => log += "C", () => log += "X");
            Assert.That(card.Title, Is.EqualTo("상점"));
            Assert.That(card.Message, Does.Contain("옷장"));
            Assert.That(card.Buttons.Select(b => b.Label),
                Is.EqualTo(new[] { "화이트 정장", "캠퍼스 룩", "환생석·코인 받기", "구매 내역", "구매 복원", "옷장 열기", "닫기" }));
            Assert.That(card.Buttons.Count, Is.LessThanOrEqualTo(WorkCardData.MaxButtons), "카드 버튼 칸 수");
            card.Buttons.ForEach(button => button.Click());
            Assert.That(log, Is.EqualTo("premium_white_suit;premium_campus;AHRCX"));
        }

        // 스토어가 없으면(출시 빌드) 복원도 "결제 준비 중"이에요 (결정 649).
        [Test]
        public void ShopWithoutAStoreCannotRestore()
        {
            WorkCardData card = StorePresenter.Shop(new OutfitData[0], p => { }, s_none, s_none, null, s_none, s_none);
            CardButton restore = card.Buttons.Single(b => b.Label == "구매 복원 · 결제 준비 중");
            Assert.That(restore.Enabled, Is.False);
            Assert.That(card.Message, Does.Contain("준비 중"));
        }

        // 구매 버튼은 못 사는 까닭을 말해요: 이미 가짐, 결제 없음, 지금 못 입음(결정 606), 저장 못 함.
        [Test]
        public void BuyButtonSaysWhyItCannotSell()
        {
            var data = new ClosetData();
            var closet = new Closet(data);
            OutfitData suit = new Wardrobe(TestData.Outfits()).FindProduct("outfit_premium_white_suit");
            Assert.That(Buy(suit, closet, "high", true, true), Is.EqualTo(("사기", true)));
            Assert.That(Buy(suit, closet, "high", false, true), Is.EqualTo(("결제 준비 중", false)));
            Assert.That(Buy(suit, closet, "elementary", false, true), Is.EqualTo(("결제 준비 중", false)));
            Assert.That(Buy(suit, closet, "elementary", true, true), Is.EqualTo(("고등학교부터 입어요", false)));
            Assert.That(Buy(suit, closet, "high", true, false), Is.EqualTo(("지금은 살 수 없어요", false)));
            data.owned.Add(suit.id);
            Assert.That(Buy(suit, closet, "high", false, true), Is.EqualTo(("이미 가졌어요", false)));
        }

        // 광고 제거 카드와 구매 버튼, 내역의 이름이에요 (결정 735).
        [Test]
        public void RemoveAdsCardAndHistory()
        {
            Assert.That(StorePresenter.PlainButton(false, true, true), Is.EqualTo(("사기", true)));
            Assert.That(StorePresenter.PlainButton(false, false, true), Is.EqualTo(("결제 준비 중", false)));
            Assert.That(StorePresenter.PlainButton(false, true, false), Is.EqualTo(("지금은 살 수 없어요", false)));
            Assert.That(StorePresenter.PlainButton(true, false, true), Is.EqualTo(("이미 가졌어요", false)));
            WorkCardData card = StorePresenter.RemoveAds(null, ("결제 준비 중", false), "", s_none, s_none);
            Assert.That(card.Message, Does.Contain("7일 안에 환불").And.Contain("하루 횟수는 그대로"));
            var bought = new[] { new PurchaseData { product_id = Purchases.RemoveAds, bought_at = 1L } };
            Assert.That(StorePresenter.History(bought, null, s_none).Message, Does.EndWith(" · 광고 제거"));
        }

        // 묶음 목록과 상품 카드예요 (결정 739).
        [Test]
        public void PackCardsListSixAndShowTheRefundNotice()
        {
            string log = string.Empty;
            WorkCardData list = StorePresenter.Packs(pack => log += pack.Product + ";", () => log += "B");
            Assert.That(list.Buttons.Count, Is.EqualTo(7).And.LessThanOrEqualTo(WorkCardData.MaxButtons));
            list.Buttons.ForEach(button => button.Click());
            Assert.That(log, Is.EqualTo("stones_30;stones_100;stones_300;coins_100;coins_330;coins_1000;B"));
            CurrencyPack coins = CurrencyPacks.Find("coins_1000");
            WorkCardData card = StorePresenter.Pack(
                coins, "가격표", ("사기", true), StorePresenter.PackThanks(coins), s_none, s_none);
            Assert.That(card.Message, Does.StartWith("받았어요! 코인 1,000개\n받는 것: 코인 1,000개")
                .And.Contain("가격: 가격표").And.Contain("7일 안에 환불").And.Contain("복원이 안 돼요"));
            var bought = new[] { new PurchaseData { product_id = "stones_30", bought_at = 1L } };
            Assert.That(StorePresenter.History(bought, null, s_none).Message, Does.EndWith(" · 환생석 30개"));
        }

        // 첫 결제 전에 나이를 묻고, 미성년자에게는 보호자 동의를 한 번 더 물어요 (기획서 13-6, 결정 755).
        [Test]
        public void AgeCardsAskTheGuardianOnlyForMinors()
        {
            string log = string.Empty;
            WorkCardData age = StorePresenter.AskAge(() => log += "A", () => log += "M", () => log += "X");
            Assert.That(age.Message, Does.Contain("만 19세").And.Contain("결제 비밀번호"));
            Assert.That(age.Buttons.Select(b => b.Label),
                Is.EqualTo(new[] { "만 19세 이상이에요", "만 19세 미만이에요", "취소" }));
            age.Buttons.ForEach(button => button.Click());
            WorkCardData guardian = StorePresenter.AskGuardian(() => log += "G", () => log += "X");
            Assert.That(guardian.Buttons.Select(b => b.Label), Is.EqualTo(new[] { "동의를 받았어요", "취소" }));
            guardian.Buttons.ForEach(button => button.Click());
            Assert.That(log, Is.EqualTo("AMXGX"));
        }

        private static (string, bool) Buy(OutfitData outfit, Closet closet, string stage, bool store, bool canWrite) =>
            StorePresenter.BuyButton(outfit, closet, "female", stage, store, canWrite);

        [Test]
        public void SaveNoticeCardShowsTheMessageWithOneOkButton()
        {
            string log = string.Empty;
            WorkCardData card = MenuPresenter.SaveNotice("저장되지 않아요 · 다시 켜 주세요", () => log += "O");
            Assert.That(card.Title, Is.EqualTo("저장 안내"));
            Assert.That(card.Message, Is.EqualTo("저장되지 않아요 · 다시 켜 주세요"));
            Assert.That(card.Buttons.Select(b => b.Label), Is.EqualTo(new[] { "확인" }));
            card.Buttons[0].Click();
            Assert.That(log, Is.EqualTo("O"));
        }

        [Test]
        public void SettingsCardShowsSettingsAccountInfoAndClose()
        {
            var s = new SettingsData();
            WorkCardData card = MenuPresenter.Settings(s, key => { }, s_none, s_none, s_none, "1.2.3");
            Assert.That(card.Title, Is.EqualTo("설정"));
            string[] expected = new[] { SettingKey.Sound, SettingKey.Vibration,
                SettingKey.TextSize }.Select(k => UiText.SettingLabel(k, s))
                .Concat(new[] { "계정", "앱 정보", "닫기" }).ToArray();
            Assert.That(card.Buttons.Select(b => b.Label), Is.EqualTo(expected), "알림은 아직 숨겨요");
            Assert.That(card.Buttons.All(b => b.Enabled), Is.True);
            Assert.That(card.Message, Does.Contain("버전 1.2.3").And.Not.Contain("강제 야근"), "없어진 설정이에요");
        }

        [Test] // 언제든 다시 볼 수 있게 설정에도 제도 안내가 있어요 (기획서 14장, 결정 733)
        public void SettingsCardShowsThePolicyNotice()
        {
            WorkCardData card = MenuPresenter.Settings(new SettingsData(), key => { }, s_none, s_none, s_none, "1.2.3");
            Assert.That(card.Message, Does.EndWith(UiText.PolicyNotice));
            Assert.That(UiText.PolicyNotice,
                Is.EqualTo("게임 속 제도는 실제와 다를 수 있어요.\n실제 신청은 공식 기관에서 확인하세요."));
        }

        // 켜진 것만 주요 색이고 꺼진 것은 보통 색이에요 (게시판 37).
        [Test]
        public void SettingsColorsFollowTheValues()
        {
            var s = new SettingsData { vibration_on = false, large_text = true };
            WorkCardData card = MenuPresenter.Settings(s, key => { }, s_none, s_none, s_none);
            Assert.That(card.Buttons.Select(b => b.Kind), Is.EqualTo(new[]
            {
                ButtonKind.Primary, ButtonKind.Secondary, ButtonKind.Primary, ButtonKind.Secondary,
                ButtonKind.Secondary, ButtonKind.Primary,
            }));
            Assert.That(card.Buttons[2].Label, Is.EqualTo("글자 크기: 크게"));
        }

        [Test]
        public void SettingsButtonsToggleTheirKeys()
        {
            var keys = new System.Collections.Generic.List<SettingKey>();
            int closed = 0;
            WorkCardData card = MenuPresenter.Settings(new SettingsData(), keys.Add, s_none, s_none, () => closed++);
            foreach (CardButton button in card.Buttons)
            {
                button.Click();
            }

            Assert.That(keys, Is.EqualTo(new[]
                { SettingKey.Sound, SettingKey.Vibration, SettingKey.TextSize }));
            Assert.That(closed, Is.EqualTo(1));
        }

        // 글자 크기 칸이 없는 예전 세이브는 보통이에요.
        [Test]
        public void OldSettingsKeepNormalTextAndTheToggleFlipsIt()
        {
            SettingsData s = UnityEngine.JsonUtility.FromJson<SettingsData>("{\"sound_on\":false}");
            Assert.That(s.large_text, Is.False);
            Assert.That(UiText.SettingLabel(SettingKey.TextSize, s), Is.EqualTo("글자 크기: 보통"));
            SettingsRules.Toggle(s, SettingKey.TextSize);
            Assert.That(s.large_text, Is.True);
        }

        [Test]
        public void SettingLabelRejectsAnUnknownKey()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(
                () => UiText.SettingLabel((SettingKey)99, new SettingsData()));
        }

        [Test]
        public void SettingLabelFollowsTheValue()
        {
            var s = new SettingsData();
            Assert.That(UiText.SettingLabel(SettingKey.Sound, s), Is.EqualTo("소리: 켜짐"));
            Assert.That(UiText.SettingLabel(SettingKey.Vibration, s), Is.EqualTo("진동: 켜짐"));
            Assert.That(UiText.SettingLabel(SettingKey.Notification, s), Is.EqualTo("알림: 켜짐"));
            SettingsRules.Toggle(s, SettingKey.Sound);
            SettingsRules.Toggle(s, SettingKey.Vibration);
            SettingsRules.Toggle(s, SettingKey.Notification);
            Assert.That(UiText.SettingLabel(SettingKey.Sound, s), Is.EqualTo("소리: 꺼짐"));
            Assert.That(UiText.SettingLabel(SettingKey.Vibration, s), Is.EqualTo("진동: 꺼짐"));
            Assert.That(UiText.SettingLabel(SettingKey.Notification, s), Is.EqualTo("알림: 꺼짐"));
        }
    }
}
