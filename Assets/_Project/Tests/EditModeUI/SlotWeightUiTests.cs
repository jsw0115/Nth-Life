using System;
using System.Collections.Generic;
using NUnit.Framework;
using NthLife.DataModels;
using NthLife.Gauges;
using NthLife.Life;
using NthLife.Tests;

namespace NthLife.UI.Tests
{
    /// <summary>
    /// 화면에 보여 주는 칸 값도 칸 날수에 비례해요 (결정 390, 달력 개편 Task 2). 데이터 칸 수 검사도 여기 둬요.
    /// </summary>
    public sealed class SlotWeightUiTests
    {
        private const int Cost = 100000;

        private static SchoolLifeSession NewSession()
        {
            var effects = new GaugeValues { art = 10, stamina = -4 };
            var session = new SchoolLifeSession(TestTables.Uniform(Cost, effects), TestData.Schools(), TestData.Rules(),
                new FakeRandom());
            session.Start(2, "male", TestData.GeneralHigh);
            return session;
        }

        private static ChoiceCardData ArtsCard(PrototypePresenter presenter, SlotStart slot)
        {
            List<ChoiceCardData> cards = presenter.Choice(slot, pick => { }, () => { }).Cards;
            return cards.Find(card => card.CategoryKey == "arts");
        }

        [Test]
        public void ChoicePreview()
        {
            SchoolLifeSession session = NewSession();
            var presenter = new PrototypePresenter(session, TestData.Rules(), TestData.Schools());
            SlotStart first = session.BeginSlot();
            ChoiceCardData spring = ArtsCard(presenter, first);
            Assert.That(spring.Effect, Does.Contain("+10").And.Contain("−4"));
            Assert.That(spring.Cost, Is.EqualTo(UiText.Won(-session.SlotMoney(-Cost))));
            session.Choose(first.Affordable.Find(choice => choice.category == "arts"));

            ChoiceCardData summer = ArtsCard(presenter, session.BeginSlot());
            Assert.That(summer.Effect, Does.Contain("+5").And.Contain("−2"), "여름 칸(62일)은 반쯤이에요");
            Assert.That(summer.Cost, Is.EqualTo(UiText.Won(-session.SlotMoney(-Cost))));
        }

        // 카드의 비용은 그 칸에서 실제로 빠지는 돈과 같아요. 앞 칸에서 넘어온 몫까지 셈해요 (게시판 39).
        [TestCase(30000)]
        [TestCase(Cost)]
        public void ChoiceCardCostIsTheMoneyTaken(int cost)
        {
            var session = new SchoolLifeSession(TestTables.Uniform(cost, new GaugeValues()), TestData.Schools(),
                TestData.Rules(), new FakeRandom());
            session.Start(2, "male", TestData.GeneralHigh);
            var presenter = new PrototypePresenter(session, TestData.Rules(), TestData.Schools());
            for (int slot = 0; slot < GameCalendar.SlotsPerYear; slot++)
            {
                session.AddMoney(1000000);
                SlotStart start = session.BeginSlot();
                string shown = ArtsCard(presenter, start).Cost;
                long before = session.Money;
                session.Choose(start.Affordable.Find(choice => choice.category == "arts"));
                Assert.That(shown, Is.EqualTo(UiText.Won((int)(before - session.Money))), $"{slot}번 칸");
            }
        }

        // 버는 돈이 있는 보기는 카드에 적어요 (게시판 20).
        [Test]
        public void ChoiceCardShowsEarnedMoney()
        {
            ChoiceTable table = TestTables.Uniform(0, new GaugeValues { stamina = -5 });
            Array.ForEach(table.choices, choice => choice.earn_money = 1000000);
            var session = new SchoolLifeSession(table, TestData.Schools(), TestData.Rules(), new FakeRandom());
            session.Start(2, "male", TestData.GeneralHigh);
            var presenter = new PrototypePresenter(session, TestData.Rules(), TestData.Schools());
            // 버는 보기는 분류가 "일"이에요 (게시판 20). 카드는 분류가 아니라 자리로 골라요.
            string effect = presenter.Choice(session.BeginSlot(), pick => { }, () => { }).Cards[0].Effect;
            Assert.That(effect, Does.EndWith($" · 벌이 +{UiText.Number(session.SlotMoney(1000000))}원"));
        }

        // 0은 빼고, 용돈은 학기·방학 이름으로 적어요 (게시판 38). 선택 화면에는 이미 반영한 자연 감소를 적어요 (게시판 20).
        [Test]
        public void FootnoteNamesTheTermAndSkipsZero()
        {
            PrototypeRulesData rules = TestData.Rules();
            rules.decay_per_slot.stamina = 0;
            var session = new SchoolLifeSession(TestTables.Uniform(0, new GaugeValues()), TestData.Schools(), rules,
                new FakeRandom());
            session.Start(2, "male", TestData.GeneralHigh);
            var presenter = new PrototypePresenter(session, rules, TestData.Schools());
            string spring = PlayOne(session, presenter, out string note);
            Assert.That(note, Does.StartWith("자연 감소 멘탈 −").And.Not.Contain("체력"));
            Assert.That(spring, Does.StartWith("이번 학기 용돈 +").And.Not.Contain("체력"));
            Assert.That(PlayOne(session, presenter, out _), Does.StartWith("방학 용돈 +"));
        }

        private static string PlayOne(SchoolLifeSession session, PrototypePresenter presenter, out string choiceNote)
        {
            SlotStart slot = session.BeginSlot();
            choiceNote = presenter.Choice(slot, pick => { }, () => { }).Footnote;
            presenter.Snapshot();
            session.Choose(slot.Affordable[0]);
            return presenter.Result("a", "arts").Footnote;
        }

        // "+1"인데 손잡이가 왼쪽이라 헷갈려서 어느 쪽인지 말로 적어요 (게시판 20).
        [TestCase(1, "성향: 모범생 쪽 1")]
        [TestCase(-2, "성향: 자유로운 영혼 쪽 2")]
        [TestCase(0, "성향: 한가운데")]
        public void TendencyLabelSaysWhichSide(int score, string label)
        {
            SchoolLifeSession session = NewSession();
            session.Tendency.Restore(score, 0);
            var presenter = new PrototypePresenter(session, TestData.Rules(), TestData.Schools());
            Assert.That(presenter.Grade(false).TendencyLabel, Is.EqualTo(label));
        }

        [Test]
        public void DataCheckRefusesADifferentSlotCount()
        {
            PrototypeRulesData rules = TestData.Rules();
            Assert.That(PrototypeDataCheck.Validate(TestData.Choices(), TestData.Schools(), rules), Is.Null);
            rules.slots_per_year = GameCalendar.SlotsPerYear - 1;
            string error = PrototypeDataCheck.Validate(TestData.Choices(), TestData.Schools(), rules);
            Assert.That(error, Does.Contain("칸 수"));
        }
    }
}
