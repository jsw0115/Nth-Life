using System;
using System.Collections.Generic;
using NUnit.Framework;
using NthLife.DataModels;
using NthLife.Gauges;
using NthLife.Life;
using NthLife.Save;

namespace NthLife.Tests
{
    /// <summary>
    /// 판 세이브 칸과 섹션 목록 테스트 (구현계획_저장 Task 1, S9·S10·S14, 결정 357·382).
    /// </summary>
    public sealed class LifeSectionsTests
    {
        private sealed class FakeSection : ILifeSection
        {
            private readonly List<string> _log;
            private readonly Exception _failure;

            public FakeSection(string name, List<string> log, Exception failure = null)
            {
                Name = name;
                _log = log;
                _failure = failure;
            }

            public string Name { get; }

            public void Capture(LifeData life) => _log.Add("담기 " + Name);

            public void Restore(LifeData life)
            {
                _log.Add("되살리기 " + Name);
                if (_failure != null)
                {
                    throw _failure;
                }
            }
        }

        private static LifeSections Three(List<string> log, Exception secondFailure = null)
        {
            var sections = new LifeSections();
            sections.Add(new FakeSection("첫째", log));
            sections.Add(new FakeSection("둘째", log, secondFailure));
            sections.Add(new FakeSection("셋째", log));
            return sections;
        }

        [Test]
        public void CaptureAllInOrder()
        {
            var log = new List<string>();
            var life = new LifeData();
            Three(log).CaptureAll(life);
            Assert.That(log, Is.EqualTo(new[] { "담기 첫째", "담기 둘째", "담기 셋째" }));
            Assert.That(life.in_progress, Is.True);
        }

        [Test]
        public void RestoreAllReturnsNullOnSuccess()
        {
            var log = new List<string>();
            Assert.That(Three(log).RestoreAll(new LifeData()), Is.Null);
            Assert.That(log, Is.EqualTo(new[] { "되살리기 첫째", "되살리기 둘째", "되살리기 셋째" }));
        }

        [TestCase(typeof(ArgumentException))]
        [TestCase(typeof(InvalidOperationException))]
        [TestCase(typeof(KeyNotFoundException))]
        [TestCase(typeof(IndexOutOfRangeException))]
        public void RestoreFailureNamesSection(Type failure)
        {
            var log = new List<string>();
            var error = (Exception)Activator.CreateInstance(failure);
            string failed = Three(log, error).RestoreAll(new LifeData());
            Assert.That(failed, Is.EqualTo("둘째"));
            Assert.That(log, Is.EqualTo(new[] { "되살리기 첫째", "되살리기 둘째" }));
        }

        [Test]
        public void UnexpectedExceptionPropagates()
        {
            LifeSections sections = Three(new List<string>(), new NullReferenceException());
            Assert.Throws<NullReferenceException>(() => sections.RestoreAll(new LifeData()));
        }

        [Test]
        public void OldSaveHasNoLife()
        {
            var data = new SaveData();
            Assert.That(data.life.in_progress, Is.False);
            LifeSaveAssert.IsFresh(data.life);
            Assert.That(data.life.town.queued, Is.EqualTo(-1));
            Assert.That(data.life.school_slot.accrued_day, Is.EqualTo(-1));
            Assert.That(data.life.job.season.current.coding_score, Is.EqualTo(-1));
            Assert.That(data.life.pending_events.claimed_kind, Is.EqualTo(-1));
            Assert.That(data.life.work_life.last_weekend_work, Is.EqualTo(""));
        }

        private static void Fill(LifeData life)
        {
            life.in_progress = true;
            life.name = "하늘";
            life.rival.name = "바다";
            life.rival.seen = 1;
            life.school_events.Add(1);
            life.retirement.filled.Add("Ceo");
            life.play_seconds = 99;
            life.age = 5;
            life.wallet.money_earned = 7;
            life.career.performance = 3;
            life.career.attached = true;
            life.school.slots_done = 12;
            life.school.history.Add(new SlotRecordSaveData());
            life.school_slot.has_slot = true;
            life.school_slot.option_ids.Add("study");
            life.town.queued = 2;
            life.job.season.has_current = true;
            life.finance.has_finance = true;
            life.finance.stock.closed[5] = 1;
            life.housing.has_housing = true;
            life.housing.stage = 2;
            life.housing.notes.Add(1);
            life.credit_grade.grade = 1;
            life.credit_grade.streak = 7;
            life.housing.spouse_deposit = 5;
            life.family.has_family = true;
            life.family.relation = 2;
            life.family.spouse = 1;
            life.work_life.hobby_cost_cut = 1;
            life.work_life.office_breakup = true;
        }

        [Test]
        public void ClearResets()
        {
            var life = new LifeData();
            Fill(life);
            LifeSections.Clear(life);
            Assert.That(life.in_progress, Is.False);
            Assert.That(life.name, Is.EqualTo(""));
            Assert.That(life.rival.name, Is.EqualTo(""));
            Assert.That(life.rival.seen, Is.EqualTo(0));
            Assert.That(life.school.slots_done, Is.EqualTo(0));
            Assert.That(life.school_slot.has_slot, Is.False);
            Assert.That(life.town.queued, Is.EqualTo(-1));
            Assert.That(life.finance.stock.closed[5], Is.EqualTo(0));
            Assert.That(life.housing.stage, Is.EqualTo(0));
            Assert.That(life.housing.subsidy_left, Is.EqualTo(HousingRules.SubsidyMonths));
            Assert.That(life.credit_grade.grade, Is.EqualTo(HousingRules.StartGrade));
            Assert.That(life.credit_grade.streak, Is.EqualTo(0));
            Assert.That(life.housing.spouse_deposit, Is.EqualTo(0L));
            Assert.That(life.family.relation, Is.EqualTo(0));
            Assert.That(life.work_life.hobby_cost_cut, Is.EqualTo(0));
            LifeSaveAssert.IsFresh(life);
        }

        [Test]
        public void ClearAlsoResetsOldFields()
        {
            var life = new LifeData();
            Fill(life);
            LifeSections.Clear(life);
            Assert.That(life.age, Is.EqualTo(0));
            Assert.That(life.wallet.money_earned, Is.EqualTo(0L));
            Assert.That(life.career.performance, Is.EqualTo(0L));
            Assert.That(life.play_seconds, Is.EqualTo(0L));
        }

        [Test]
        public void SizesMatchCode()
        {
            Assert.That(LifeSaveSizes.Gauges, Is.EqualTo(Enum.GetValues(typeof(GaugeType)).Length));
            Assert.That(LifeSaveSizes.Carry, Is.EqualTo(EffectPlan.CarrySize));
            Assert.That(LifeSaveSizes.Stocks, Is.EqualTo(FinanceRules.StockCount));
            Assert.That(LifeSaveSizes.StockClosed, Is.EqualTo(FinanceRules.StockCount * 13));
            Assert.That(LifeSaveSizes.Stacks, Is.EqualTo(Enum.GetValues(typeof(StackKind)).Length));
        }
    }
}
