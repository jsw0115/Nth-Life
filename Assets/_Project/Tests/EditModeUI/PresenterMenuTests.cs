using System.Linq;
using NthLife.Characters;
using NthLife.DataModels;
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
        public void ShopCardPointsToTheCloset()
        {
            string log = string.Empty;
            WorkCardData card = MenuPresenter.Shop(() => log += "C", () => log += "X");
            Assert.That(card.Title, Is.EqualTo("상점"));
            Assert.That(card.Message, Does.Contain("옷장"));
            Assert.That(card.Message, Does.Contain("준비 중"));
            Assert.That(card.Buttons.Select(b => b.Label), Is.EqualTo(new[] { "옷장 열기", "닫기" }));
            card.Buttons[0].Click();
            card.Buttons[1].Click();
            Assert.That(log, Is.EqualTo("CX"));
        }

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
        public void SettingsCardShowsFourSettingsAndClose()
        {
            var s = new SettingsData();
            WorkCardData card = MenuPresenter.Settings(s, key => { }, s_none, "1.2.3");
            Assert.That(card.Title, Is.EqualTo("설정"));
            string[] expected = new[] { SettingKey.Sound, SettingKey.Vibration, SettingKey.MissedOvertime,
                SettingKey.TextSize }.Select(k => UiText.SettingLabel(k, s)).Concat(new[] { "닫기" }).ToArray();
            Assert.That(card.Buttons.Select(b => b.Label), Is.EqualTo(expected), "알림은 아직 숨겨요");
            Assert.That(card.Buttons.All(b => b.Enabled), Is.True);
            Assert.That(card.Message, Does.Contain("버전 1.2.3").And.Contain("놓친 강제 야근:"));
        }

        // 켜진 것만 주요 색이고 꺼진 것은 보통 색이에요 (게시판 37).
        [Test]
        public void SettingsColorsFollowTheValues()
        {
            var s = new SettingsData { vibration_on = false, large_text = true };
            WorkCardData card = MenuPresenter.Settings(s, key => { }, s_none);
            Assert.That(card.Buttons.Select(b => b.Kind), Is.EqualTo(new[]
            {
                ButtonKind.Primary, ButtonKind.Secondary, ButtonKind.Secondary, ButtonKind.Primary,
                ButtonKind.Primary,
            }));
            Assert.That(card.Buttons[3].Label, Is.EqualTo("글자 크기: 크게"));
        }

        [Test]
        public void SettingsButtonsToggleTheirKeys()
        {
            var keys = new System.Collections.Generic.List<SettingKey>();
            int closed = 0;
            WorkCardData card = MenuPresenter.Settings(new SettingsData(), keys.Add, () => closed++);
            foreach (CardButton button in card.Buttons)
            {
                button.Click();
            }

            Assert.That(keys, Is.EqualTo(new[]
                { SettingKey.Sound, SettingKey.Vibration, SettingKey.MissedOvertime, SettingKey.TextSize }));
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
            Assert.That(UiText.SettingLabel(SettingKey.MissedOvertime, s), Is.EqualTo("놓친 강제 야근: 거절"));
            SettingsRules.Toggle(s, SettingKey.Sound);
            SettingsRules.Toggle(s, SettingKey.Vibration);
            SettingsRules.Toggle(s, SettingKey.Notification);
            SettingsRules.Toggle(s, SettingKey.MissedOvertime);
            Assert.That(UiText.SettingLabel(SettingKey.Sound, s), Is.EqualTo("소리: 꺼짐"));
            Assert.That(UiText.SettingLabel(SettingKey.Vibration, s), Is.EqualTo("진동: 꺼짐"));
            Assert.That(UiText.SettingLabel(SettingKey.Notification, s), Is.EqualTo("알림: 꺼짐"));
            Assert.That(UiText.SettingLabel(SettingKey.MissedOvertime, s), Is.EqualTo("놓친 강제 야근: 받기"));
        }
    }
}
