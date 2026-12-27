using System;
using System.Linq;
using NthLife.Characters;
using NUnit.Framework;

namespace NthLife.UI.Tests
{
    /// <summary>계정·계정 삭제·광고·앱 정보 카드예요 (결정 734~738). 문구는 제안이에요.</summary>
    public sealed class PresenterAccountTests
    {
        private static readonly Action s_none = () => { };

        [Test]
        public void GuestCardOffersBothAccounts()
        {
            string log = string.Empty;
            WorkCardData card = AccountPresenter.Account(SignInProvider.Guest, string.Empty, p => log += p + ";",
                () => log += "O", () => log += "X", () => log += "D");
            Assert.That(card.Title, Is.EqualTo("계정"));
            Assert.That(card.Message, Does.StartWith("지금은 게스트예요"));
            Assert.That(card.Buttons.Select(b => b.Label),
                Is.EqualTo(new[] { "Google로 이어 하기", "Apple로 이어 하기", "뒤로", "계정 삭제" }));
            Assert.That(card.Buttons.Last().Kind, Is.EqualTo(ButtonKind.Danger));
            card.Buttons.ForEach(button => button.Click());
            Assert.That(log, Is.EqualTo("Google;Apple;XD"));
        }

        [Test] // 로그인 창구가 없는 출시 빌드: 로그인만 "준비 중"이고 계정 삭제는 돼요
        public void WithoutSignInOnlyDeletingWorks()
        {
            WorkCardData card = AccountPresenter.Account(
                SignInProvider.Guest, string.Empty, null, s_none, s_none, s_none);
            Assert.That(card.Buttons.Select(b => (b.Label, b.Enabled)), Is.EqualTo(new[]
            {
                ("Google로 이어 하기 · 준비 중", false), ("Apple로 이어 하기 · 준비 중", false), ("뒤로", true),
                ("계정 삭제", true),
            }));
        }

        [Test]
        public void LinkedCardShowsTheProviderAndSignOut()
        {
            WorkCardData card = AccountPresenter.Account(SignInProvider.Apple, "알림", p => { }, s_none, s_none, s_none);
            Assert.That(card.Message, Does.StartWith("알림\nApple 계정에 이어져 있어요"));
            Assert.That(card.Buttons.Select(b => b.Label), Is.EqualTo(new[] { "로그아웃", "뒤로", "계정 삭제" }));
        }

        [Test] // 결정 222: 지워지는 것을 보여 주고 두 번 물어요
        public void DeletingAsksTwice()
        {
            string log = string.Empty;
            WorkCardData first = AccountPresenter.AskDelete(true, () => log += "1", () => log += "N");
            Assert.That(first.Message, Does.Contain("환생석").And.Contain("구매 내역").And.Contain("되돌릴 수 없어요"));
            Assert.That(first.Buttons.Select(b => b.Label), Is.EqualTo(new[] { "다음", "취소" }));
            WorkCardData second = AccountPresenter.ConfirmDelete(() => log += "2", () => log += "N");
            Assert.That(second.Buttons.Select(b => b.Label), Is.EqualTo(new[] { "모두 지우기", "취소" }));
            Assert.That(second.Buttons[0].Kind, Is.EqualTo(ButtonKind.Danger));
            first.Buttons[0].Click();
            second.Buttons[0].Click();
            Assert.That(log, Is.EqualTo("12"));
            CardButton blocked = AccountPresenter.AskDelete(false, s_none, s_none).Buttons[0];
            Assert.That((blocked.Label, blocked.Enabled), Is.EqualTo(("지금은 지울 수 없어요", false)));
        }

        [TestCase(true, false, true, 5, "광고 보기", true)]
        [TestCase(true, false, true, 0, "오늘은 다 받았어요", false)]
        [TestCase(false, false, true, 5, "광고 준비 중", false)]
        [TestCase(true, false, false, 5, "지금은 받을 수 없어요", false)]
        [TestCase(true, true, true, 5, "광고 없이 받기", true)]
        [TestCase(false, true, true, 5, "광고 없이 받기", true)]
        public void WatchButtonSaysWhyItIsOff(bool ads, bool removed, bool canSave, int left, string label, bool on)
        {
            Assert.That(AccountPresenter.WatchButton(ads, removed, canSave, left), Is.EqualTo((label, on)));
        }

        [Test]
        public void AdCardShowsWhatIsLeftToday()
        {
            WorkCardData card = AccountPresenter.Ads(3, 12, "받았어요", ("광고 보기", true), s_none, s_none, s_none);
            Assert.That(card.Title, Is.EqualTo("환생석 받기"));
            Assert.That(card.Message, Does.StartWith("받았어요\n").And.Contain("오늘 3번 남았어요").And.Contain("환생석 12개"));
            Assert.That(card.Buttons.Select(b => b.Label), Is.EqualTo(new[] { "광고 보기", "광고 제거", "뒤로" }));
        }

        // 값이 비면 "준비 중"이고 버튼도 꺼져 있어요. 채우면 그대로 보여요.
        [Test]
        public void AppInfoShowsProfileOrPreparing()
        {
            WorkCardData empty = AccountPresenter.AppInfo(new AppProfile("", "", ""), "1.2.3", s_none, s_none, s_none);
            Assert.That(empty.Message, Does.StartWith("N회차 인생 (Nth Life)\n버전 1.2.3\n개발자: 준비 중\n문의: 준비 중"));
            Assert.That(empty.Buttons.Select(b => (b.Label, b.Enabled)), Is.EqualTo(new[]
            {
                ("문의하기 · 준비 중", false), ("개인정보처리방침 · 준비 중", false), ("뒤로", true),
            }));
            var filled = new AppProfile("시험 개발자", "help@example.com", "https://example.com/privacy");
            WorkCardData full = AccountPresenter.AppInfo(filled, "1.2.3", s_none, s_none, s_none);
            Assert.That(full.Message, Does.Contain("개발자: 시험 개발자\n문의: help@example.com"));
            Assert.That(full.Buttons.Select(b => b.Label), Is.EqualTo(new[] { "문의하기", "개인정보처리방침", "뒤로" }));
            Assert.That(full.Buttons.All(b => b.Enabled), Is.True);
            Assert.That(filled.MailUrl, Does.StartWith("mailto:help@example.com?subject=").And.Not.Contain(" "));
        }
    }
}
