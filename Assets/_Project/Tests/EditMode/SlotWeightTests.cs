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
            int money = session.Money;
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
            int money = session.Money;
            session.BeginSlot();
            int allowance = TestData.Rules().allowance_per_slot[2];
            Assert.That(session.Money - money, Is.EqualTo(session.SlotAllowance));
            Assert.That(session.SlotAllowance, Is.EqualTo(SlotWeight.Preview(allowance, 1)).Within(1));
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
        public void WeighedCostDecidesWhatIsAffordable()
        {
            var system = new ChoiceSystem(TestTables.Uniform(100000, new GaugeValues()), TestData.Rules(),
                new FakeRandom());
            int money = SlotWeight.Preview(100000, 1);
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
            int money = session.Money;
            for (int slot = 0; slot < GameCalendar.SlotsPerYear; slot++)
            {
                PlayArts(session);
            }

            int allowance = TestData.Rules().allowance_per_slot[2];
            Assert.That(session.Money - money, Is.EqualTo(SlotWeight.BaseSlots * (allowance - 100000)));
        }
    }
}
