using System.Linq;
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
            WorkCardData card = FamilyPresenter.FamilyMenu(Ledger(true), 29, () => log += "U", () => log += "C");

            Assert.That(card.Title, Is.EqualTo("가족"));
            Assert.That(card.Message, Does.Contain("연애 중"));
            Assert.That(card.Message, Does.Contain("결혼하면 쉬기 회복 +20%"));
            Assert.That(card.Message, Does.Contain("비혼이면 쉬기 회복 +20%"));
            Assert.That(card.Buttons.Select(b => b.Label), Is.EqualTo(new[] { "비혼으로 살기", "닫기" }));
            card.Buttons.ForEach(b => b.Click());
            Assert.That(log, Is.EqualTo("UC"));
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
    }
}
