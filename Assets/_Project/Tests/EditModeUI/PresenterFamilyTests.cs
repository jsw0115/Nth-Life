using System.Collections.Generic;
using System.Linq;
using NthLife.DataModels;
using NthLife.Life;
using NthLife.Tests;
using NUnit.Framework;

namespace NthLife.UI.Tests
{
    /// <summary>
    /// 직장 시기 청혼·결혼·연애 카드와 [가족] 메뉴 글자예요 (구현계획_가족 Task 3, 결정 436·469~471).
    /// 문구는 모두 초안이에요.
    /// </summary>
    public sealed class PresenterFamilyTests
    {
        private static readonly System.Action s_none = () => { };

        private static FamilyLedger Ledger(bool dating)
        {
            var family = new FamilyLedger();
            family.TakeOver(dating, 0);
            return family;
        }

        [Test]
        public void ProposalCardShowsBoth()
        {
            string log = string.Empty;
            WorkCardData card = FamilyPresenter.ProposalCard(
                false, () => log += "M", () => log += "L", () => log += "U");

            Assert.That(card.Title, Is.EqualTo("프러포즈"));
            Assert.That(card.Message, Does.Contain("결혼하면 쉬기 회복 +20% · 신혼집 · 배우자 보너스"));
            Assert.That(card.Message, Does.Contain("비혼이면 쉬기 회복 +20% · 취미 해금 −1 · 해마다 취미 덤"));
            Assert.That(card.Buttons.Select(b => b.Label), Is.EqualTo(new[] { "결혼하기", "아직은", "비혼으로 살기" }));
            card.Buttons.ForEach(b => b.Click());
            Assert.That(log, Is.EqualTo("MLU"));
        }

        [Test]
        public void ProposalCardNamesOfficeRomance()
        {
            Assert.That(FamilyPresenter.ProposalCard(true, s_none, s_none, s_none).Message, Does.Contain("사내 연애"));
            Assert.That(FamilyPresenter.ProposalCard(false, s_none, s_none, s_none).Message, Does.Not.Contain("사내"));
        }

        [Test]
        public void WeddingCardOffersHoneymoonMove()
        {
            string log = string.Empty;
            WorkCardData card = FamilyPresenter.WeddingCard(
                SpouseJob.Office, true, () => log += "M", () => log += "S");

            Assert.That(card.Title, Is.EqualTo("결혼했어요!"));
            Assert.That(card.Message, Does.Contain("배우자 · 회사원 · 언어 +5"));
            Assert.That(card.Buttons.Select(b => b.Label), Is.EqualTo(new[] { "신혼집으로 옮기기", "지금 집에 살기" }));
            card.Buttons.ForEach(b => b.Click());
            Assert.That(log, Is.EqualTo("MS"));
        }

        [Test]
        public void WeddingCardWithoutMoveHasOnlyOk()
        {
            WorkCardData card = FamilyPresenter.WeddingCard(SpouseJob.Developer, false, s_none, s_none);

            Assert.That(card.Message, Does.Contain("배우자 · 개발자 · 코딩 +5"));
            Assert.That(card.Message, Does.Not.Contain("신혼집"));
            Assert.That(card.Buttons.Select(b => b.Label), Is.EqualTo(new[] { "확인" }));
        }

        [Test]
        public void LoveCardTexts()
        {
            Assert.That(FamilyPresenter.LoveCard(FamilyNote.Met).Message, Is.EqualTo("연애를 시작했어요 · 멘탈 +10"));
            Assert.That(FamilyPresenter.LoveCard(FamilyNote.MetOffice).Message,
                Is.EqualTo("사내 연애를 시작했어요 · 멘탈 +10"));
            Assert.That(FamilyPresenter.LoveCard(FamilyNote.BrokeUp).Message, Is.EqualTo("헤어졌어요 · 멘탈 −15"));
            WorkCardData card = FamilyPresenter.LoveCard(FamilyNote.BrokeUpOffice);
            Assert.That(card.Message, Is.EqualTo("헤어졌어요 · 멘탈 −15 · 다음 석 달 실적 −10%"));
            Assert.That(card.Buttons.Select(b => b.Label), Is.EqualTo(new[] { "확인" }));
        }

        [Test]
        public void FamilyMenuSingle()
        {
            string log = string.Empty;
            WorkCardData card = FamilyPresenter.FamilyMenu(Ledger(false), 29, () => log += "U", () => log += "C");

            Assert.That(card.Title, Is.EqualTo("가족"));
            Assert.That(card.Message, Does.Contain("혼자예요"));
            Assert.That(card.Message, Does.Contain("결혼하면 쉬기 회복 +20%"));
            Assert.That(card.Message, Does.Contain("비혼이면 쉬기 회복 +20%"));
            Assert.That(card.Buttons.Select(b => b.Label), Is.EqualTo(new[] { "비혼으로 살기", "닫기" }));
            card.Buttons.ForEach(b => b.Click());
            Assert.That(log, Is.EqualTo("UC"));

            // 연애 중에는 [비혼으로 살기]를 숨기고 상대 이름을 보여 줘요 (게시판 5).
            WorkCardData dating = FamilyPresenter.FamilyMenu(Ledger(true), 29, s_none, s_none, partner: "지우");
            Assert.That(dating.Message, Does.Contain("연애 중").And.Contain("지우"));
            Assert.That(dating.Buttons.Select(b => b.Label), Is.EqualTo(new[] { "닫기" }));
        }

        [Test]
        public void FamilyMenuMarriedHidesRewardsAndUnmarriedButton()
        {
            var family = Ledger(true);
            family.Marry(Career.Developer, new FakeRandom(0.0));

            WorkCardData card = FamilyPresenter.FamilyMenu(family, 31, s_none, s_none);

            Assert.That(card.Message, Does.Contain("결혼 · 배우자 개발자"));
            Assert.That(card.Message, Does.Not.Contain("쉬기 회복"));
            Assert.That(card.Buttons.Select(b => b.Label), Is.EqualTo(new[] { "닫기" }));
        }

        [Test]
        public void FamilyMenuUnmarriedAndSingleTexts()
        {
            var unmarried = Ledger(false);
            unmarried.StayUnmarried();
            WorkCardData card = FamilyPresenter.FamilyMenu(unmarried, 40, s_none, s_none);
            Assert.That(card.Message, Does.Contain("비혼"));
            Assert.That(card.Buttons.Select(b => b.Label), Is.EqualTo(new[] { "닫기" }));

            Assert.That(FamilyPresenter.FamilyMenu(Ledger(false), 27, s_none, s_none).Message, Does.Contain("혼자예요"));
            var office = Ledger(false);
            office.RollSlot(new FakeRandom(0.0, 0.0));
            Assert.That(FamilyPresenter.FamilyMenu(office, 27, s_none, s_none).Message, Does.Contain("연애 중 · 사내 연애"));
        }

        // 묶음 B (구현계획_가족 Task 8): 아기 소식·이름·육아휴직 카드와 [가족] 메뉴의 자녀 줄이에요 (결정 437·472·473).
        [Test]
        public void BirthCardButtons()
        {
            string log = string.Empty;
            WorkCardData card = FamilyPresenter.BirthCard(() => log += "A", () => log += "D");

            Assert.That(card.Title, Is.EqualTo("아기 소식"));
            Assert.That(card.Message, Does.EndWith(UiText.PolicyNotice), "제도 안내 (결정 733)");
            Assert.That(card.Buttons.Select(b => b.Label), Is.EqualTo(new[] { "아이를 맞이하기", "지금은 아니에요" }));
            card.Buttons.ForEach(b => b.Click());
            Assert.That(log, Is.EqualTo("AD"));
        }

        [Test]
        public void NameCardThree()
        {
            string log = string.Empty;
            WorkCardData card = FamilyPresenter.NameCard(
                new[] { "하늘", "바다", "나무" }, Sex.Girl, name => log += name, () => log += "R");

            Assert.That(card.Message, Does.Contain("딸이에요"));
            Assert.That(card.Buttons.Select(b => b.Label), Is.EqualTo(new[] { "하늘", "바다", "나무", "다시 뽑기" }));
            card.Buttons.ForEach(b => b.Click());
            Assert.That(log, Is.EqualTo("하늘바다나무R"));
            Assert.That(FamilyPresenter.NameCard(new[] { "이든" }, Sex.Boy, n => { }, s_none).Message,
                Does.Contain("아들이에요"));
        }

        // 버튼은 시작 칸부터 1·2·4칸이 덮는 실제 달 수예요: 1학기 칸부터면 [4개월][6개월][1년] (결정 486).
        [Test]
        public void LeaveCardShowsPay()
        {
            var picked = new List<int>();
            WorkCardData card = FamilyPresenter.LeaveCard(3_000_000, 0, picked.Add);

            Assert.That(card.Message, Does.Contain("월 최대 2,500,000원 (2026년 기준)"));
            Assert.That(card.Message, Does.EndWith(UiText.PolicyNotice), "제도 안내 (결정 733)");
            Assert.That(card.Buttons.Select(b => b.Label), Is.EqualTo(new[] { "쓰지 않기", "4개월", "6개월", "1년" }));
            card.Buttons.ForEach(b => b.Click());
            Assert.That(picked, Is.EqualTo(new[] { 0, 1, 2, 3 }));
            Assert.That(FamilyPresenter.LeaveCard(2_000_000, 0, n => { }).Message,
                Does.Contain("월 최대 2,000,000원 (2026년 기준)"), "월급보다 많지 않아요");
        }

        // 여름방학 칸(입원으로 밀린 휴직)부터면 [2개월][6개월][1년]이에요 (결정 486).
        [Test]
        public void LeaveCardMonthsFromSummer()
        {
            Assert.That(FamilyPresenter.LeaveCard(3_000_000, 1, n => { }).Buttons.Select(b => b.Label),
                Is.EqualTo(new[] { "쓰지 않기", "2개월", "6개월", "1년" }));
        }

        // 첫째 3세(13칸 뒤)는 부모급여가 끝났고, 육아휴직 중이면 남은 칸을 보여 줘요. 줄은 8줄 이하예요.
        [Test]
        public void FamilyMenuChildren()
        {
            FamilyLedger family = Parents(0, 8, 12);

            string message = FamilyPresenter.FamilyMenu(family, 34, s_none, s_none, 13, 2).Message;

            Assert.That(message, Does.Contain("첫째 하늘(딸) 3세"));
            Assert.That(message, Does.Contain("둘째 바다(아들) 1세"));
            Assert.That(message, Does.Contain("셋째 나무(딸) 0세"));
            Assert.That(message, Does.Contain("부모급여 월 1,500,000원 (2026년 기준)"));
            Assert.That(message, Does.Contain("육아휴직 남은 2칸"));
            Assert.That(message.Split('\n').Length, Is.LessThanOrEqualTo(8));
            string ended = FamilyPresenter.FamilyMenu(Parents(0), 34, s_none, s_none, 13, 0).Message;
            Assert.That(ended, Does.Contain("부모급여 끝 (2026년 기준)"));
            Assert.That(ended, Does.Not.Contain("육아휴직"));
            Assert.That(FamilyPresenter.FamilyMenu(Ledger(false), 27, s_none, s_none).Message,
                Does.Not.Contain("부모급여"), "자녀가 없으면 지원금 줄이 없어요");
        }

        [TestCase(8, "하늘이 초등학교에 들어갔어요")]
        [TestCase(17, "하늘이 고등학생이 됐어요")]
        [TestCase(20, "하늘이 스무 살이 됐어요")]
        public void ChildAgeTexts(int age, string text)
        {
            Assert.That(UiText.ChildAgeText("하늘", age), Is.EqualTo(text));
        }

        [Test]
        public void ChildTextsUseParticle()
        {
            Assert.That(UiText.ChildAgeText("바다", 8), Is.EqualTo("바다가 초등학교에 들어갔어요"));
            Assert.That(UiText.GrandchildText("하늘"), Is.EqualTo("하늘이 결혼했어요 · 손주 이벤트가 열렸어요"));
        }

        // 결혼한 장부에 그 칸들에 태어난 자녀(하늘·바다·나무 차례, 딸·아들 번갈아)를 넣어요.
        internal static FamilyLedger Parents(params int[] bornSlots)
        {
            string[] names = { "하늘", "바다", "나무" };
            var data = new FamilySaveData
            {
                has_family = true, relation = (int)Relation.Married, spouse = (int)SpouseJob.Office,
            };
            for (int i = 0; i < bornSlots.Length; i++)
            {
                data.children.Add(new ChildSaveData { name = names[i], sex = i % 2, born_slot = bornSlots[i] });
            }

            var family = new FamilyLedger();
            family.Restore(data);
            return family;
        }
    }
}
