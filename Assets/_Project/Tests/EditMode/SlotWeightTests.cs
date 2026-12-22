using System;
using System.Collections.Generic;
using NUnit.Framework;
using NthLife.DataModels;
using NthLife.Gauges;
using NthLife.Life;

namespace NthLife.Tests
{
    /// <summary>
    /// 칸 값은 칸 날수에 비례해 나눠요: 값 × 날수 × 3 / 365, 나머지는 다음 칸으로 (결정 390, 달력 개편 Task 2).
    /// </summary>
    public sealed class SlotWeightTests
    {
        private static int[] Shares(int value, int years)
        {
            var shares = new int[years * GameCalendar.SlotsPerYear];
            int carry = 0;
            for (int i = 0; i < shares.Length; i++)
            {
                shares[i] = SlotWeight.Apply(value, i % GameCalendar.SlotsPerYear, ref carry);
            }

            return shares;
        }

        // 칸마다 굴리는 확률(옛 3칸 기준 값 p)은 한 해 4칸이 되어도 한 해 확률이 같게 1 − (1 − p)^(3/4)로 바꿔요 (결정 406).
        [Test]
        public void PerSlotChanceKeepsTheYearlyRate()
        {
            double q = SlotWeight.PerSlotChance(0.10);
            Assert.That(q, Is.EqualTo(1 - Math.Pow(0.9, 0.75)).Within(1e-12));
            Assert.That(q, Is.EqualTo(0.076).Within(0.001), "10% → 약 7.6%");
            double yearNow = 1 - Math.Pow(1 - q, GameCalendar.SlotsPerYear);
            double yearBefore = 1 - Math.Pow(0.9, SlotWeight.BaseSlots);
            Assert.That(yearNow, Is.EqualTo(yearBefore).Within(1e-12), "한 해 확률은 3칸 달력과 같아요");
            Assert.That(SlotWeight.PerSlotChance(0.0), Is.EqualTo(0.0));
            Assert.That(SlotWeight.PerSlotChance(1.0), Is.EqualTo(1.0));
        }

        [Test]
        public void SlotShares()
        {
            Assert.That(Shares(10, 1), Is.EqualTo(new[] { 10, 5, 10, 5 }));
            Assert.That(Shares(1, 1), Is.EqualTo(new[] { 1, 0, 1, 1 }));
            Assert.That(SlotWeight.Numerator(1), Is.EqualTo(GameCalendar.DaysIn(1) * SlotWeight.BaseSlots));
        }

        [Test]
        public void YearSumKeepsThreeSlots()
        {
            for (int value = -10; value <= 10; value++)
            {
                int sum = 0;
                foreach (int share in Shares(value, 1))
                {
                    sum += share;
                }

                Assert.That(sum, Is.EqualTo(SlotWeight.BaseSlots * value), $"값 {value}");
            }
        }

        [TestCase(7)]
        [TestCase(-3)]
        [TestCase(150000)]
        public void CarryAcrossYears(int value)
        {
            int sum = 0;
            foreach (int share in Shares(value, 2))
            {
                sum += share;
            }

            Assert.That(sum, Is.EqualTo(2 * SlotWeight.BaseSlots * value));
        }

        [Test]
        public void CarryLeftOverGoesToTheNextSlot()
        {
            int carry = 0;
            Assert.That(SlotWeight.Apply(1, 1, ref carry), Is.EqualTo(0));
            Assert.That(carry, Is.EqualTo(SlotWeight.Numerator(1)));
            Assert.That(SlotWeight.Apply(-1, 1, ref carry), Is.EqualTo(0));
            Assert.That(carry, Is.EqualTo(0));
        }

        [Test]
        public void PreviewRoundsTheShare()
        {
            Assert.That(SlotWeight.Preview(10, 1), Is.EqualTo(5));
            Assert.That(SlotWeight.Preview(-10, 3), Is.EqualTo(-5));
            Assert.That(SlotWeight.Preview(1750000, 3), Is.EqualTo(848630));
            Assert.That(SlotWeight.Preview(0, 0), Is.EqualTo(0));
        }

        [Test]
        public void WeighedPlanSplitsEveryGaugeAndMoney()
        {
            EffectPlan plan = EffectPlan.Of(GaugeType.Language, 10, -100000);
            var carry = new int[EffectPlan.CarrySize];
            int language = 0;
            int money = 0;
            for (int slot = 0; slot < GameCalendar.SlotsPerYear; slot++)
            {
                EffectPlan weighed = plan.Weighed(slot, carry);
                language += weighed.Gauge(GaugeType.Language);
                money += weighed.Money;
            }

            Assert.That(language, Is.EqualTo(30));
            Assert.That(money, Is.EqualTo(-300000));
            Assert.Throws<ArgumentException>(() => plan.Weighed(0, new int[1]));
        }

        private static SchoolLifeSession NewSession(GaugeValues effects)
        {
            var session = new SchoolLifeSession(TestTables.Uniform(0, effects), TestData.Schools(), TestData.Rules(),
                new FakeRandom());
            session.Start(2, "male", TestData.GeneralHigh);
            return session;
        }

        // 예체능 보기는 성향을 움직이지 않아서 배율 없이 효과 그대로예요.
        private static void PlayArts(SchoolLifeSession session)
        {
            SlotStart slot = session.BeginSlot();
            session.Choose(slot.Affordable.Find(choice => choice.category == "arts"));
        }

        [Test]
        public void SessionYearAllowance()
        {
            SchoolLifeSession session = NewSession(new GaugeValues());
            long money = session.Money;
            for (int slot = 0; slot < GameCalendar.SlotsPerYear; slot++)
            {
                PlayArts(session);
            }

            int allowance = TestData.Rules().allowance_per_slot[2];
            Assert.That(session.Money - money, Is.EqualTo(SlotWeight.BaseSlots * allowance));
        }

        [Test]
        public void SessionYearDecay()
        {
            SchoolLifeSession session = NewSession(new GaugeValues());
            for (int slot = 0; slot < GameCalendar.SlotsPerYear; slot++)
            {
                PlayArts(session);
            }

            Assert.That(session.Gauges.Get(GaugeType.Stamina), Is.EqualTo(80 - 9));
            Assert.That(session.Gauges.Get(GaugeType.Mental), Is.EqualTo(80 - 6));
            Assert.That(session.Gauges.Get(GaugeType.Health), Is.EqualTo(80 - 3));
        }

        [Test]
        public void SessionSlotAllowanceAndDecayFollowTheSlotDays()
        {
            SchoolLifeSession session = NewSession(new GaugeValues());
            PlayArts(session);
            long money = session.Money;
            session.BeginSlot();
            int allowance = TestData.Rules().allowance_per_slot[2];
            Assert.That(session.Money - money, Is.EqualTo(session.SlotAllowance));
            Assert.That(session.SlotAllowance, Is.EqualTo(SlotWeight.PreviewMoney(allowance, 1)).Within(100));
            Assert.That(session.SlotDecay(GaugeType.Stamina), Is.EqualTo(1), "3 × 62 × 3 / 365 ≈ 1.5, 앞 칸 나머지 더해 1");
        }

        [Test]
        public void SessionYearEffectsKeepThreeSlotTotals()
        {
            SchoolLifeSession session = NewSession(new GaugeValues { art = 4, stamina = 2 });
            for (int slot = 0; slot < GameCalendar.SlotsPerYear; slot++)
            {
                PlayArts(session);
            }

            Assert.That(session.Gauges.Get(GaugeType.Art), Is.EqualTo(10 + 3 * 4));
            Assert.That(session.Gauges.Get(GaugeType.Stamina), Is.EqualTo(80 - 9 + 3 * 2));
        }

        [Test]
        public void DrainingEffectsAndDecayAddUpOverYears()
        {
            // 자연 감소와 보기 효과는 같은 나머지를 써요. 둘 다 게이지 변화(음수)로 넘겨야 서로 지우지 않아요.
            SchoolLifeSession session = NewSession(new GaugeValues { stamina = -2, mental = -1 });
            for (int year = 1; year <= 3; year++)
            {
                for (int slot = 0; slot < GameCalendar.SlotsPerYear; slot++)
                {
                    PlayArts(session);
                }

                Assert.That(session.Gauges.Get(GaugeType.Stamina), Is.EqualTo(80 - year * (9 + 3 * 2)), $"{year}년");
                Assert.That(session.Gauges.Get(GaugeType.Mental), Is.EqualTo(80 - year * (6 + 3 * 1)), $"{year}년");
                Assert.That(session.Gauges.Get(GaugeType.Health), Is.EqualTo(80 - year * 3), $"{year}년");
            }
        }

        // 날수로 나눈 돈은 100원 단위이고, 버린 몫을 다음 칸에 넘겨 한 해 합계는 그대로예요 (게시판 39, D-01).
        [TestCase(120000)]
        [TestCase(-150000)]
        public void MoneySharesAreHundredsAndKeepTheYearTotal(int value)
        {
            int carry = 0;
            int sum = 0;
            for (int slot = 0; slot < GameCalendar.SlotsPerYear; slot++)
            {
                int share = SlotWeight.ApplyMoney(value, slot, ref carry);
                Assert.That(share % 100, Is.EqualTo(0), $"{slot}번 칸 {share}");
                sum += share;
            }

            Assert.That(sum, Is.EqualTo(SlotWeight.BaseSlots * value));
        }

        [Test]
        public void MoneyPreviewAndCeilingAreHundreds()
        {
            Assert.That(SlotWeight.PreviewMoney(30000, 0), Is.EqualTo(30100));
            Assert.That(SlotWeight.PreviewMoney(10000, 0), Is.EqualTo(10000));
            Assert.That(SlotWeight.CeilingMoney(10000, 0), Is.EqualTo(10100));
            int carry = 1 - SlotWeight.Denominator * 100; // 앞 칸에서 넘어온 가장 큰 빚
            Assert.That(-SlotWeight.ApplyMoney(-10000, 0, ref carry), Is.EqualTo(10100));
        }

        [Test]
        public void MoneyEqualToPreviewIsNotEnoughWhenTheChargeCanBeOneMore()
        {
            var choice = new ChoiceData { cost = new CostData { money = 10000 } };
            int preview = SlotWeight.PreviewMoney(10000, 0);
            Assert.That(ChoiceSystem.CanPay(choice, preview, 0), Is.False, "나머지 때문에 100원을 더 낼 수 있어요");
            Assert.That(ChoiceSystem.CanPay(choice, preview + 100, 0), Is.True);
        }

        [Test]
        public void WeighedCostDecidesWhatIsAffordable()
        {
            var system = new ChoiceSystem(TestTables.Uniform(100000, new GaugeValues()), TestData.Rules(),
                new FakeRandom());
            int money = SlotWeight.CeilingMoney(100000, 1);
            List<ChoiceData> options = system.DrawOptions("high");
            Assert.That(system.Affordable(options, money, 1)[0].id, Is.Not.EqualTo(Places.FallbackId));
            Assert.That(system.Affordable(options, money, 0)[0].id, Is.EqualTo(Places.FallbackId));
            Assert.That(system.CanDoAt(Place.Academy, "high", money, 1), Is.True, "여름 칸 비용은 반쯤이에요");
            Assert.That(system.CanDoAt(Place.Academy, "high", money, 0), Is.False);
            Assert.That(system.PickForPlace(Place.Academy, "high", money, 0).id, Is.EqualTo(Places.FallbackId));
        }

        [Test]
        public void SessionPaysTheWeighedCost()
        {
            var session = new SchoolLifeSession(TestTables.Uniform(100000, new GaugeValues()), TestData.Schools(),
                TestData.Rules(), new FakeRandom());
            session.Start(2, "male", TestData.GeneralHigh);
            long money = session.Money;
            for (int slot = 0; slot < GameCalendar.SlotsPerYear; slot++)
            {
                PlayArts(session);
            }

            int allowance = TestData.Rules().allowance_per_slot[2];
            Assert.That(session.Money - money, Is.EqualTo(SlotWeight.BaseSlots * (allowance - 100000)));
        }
    }
}
