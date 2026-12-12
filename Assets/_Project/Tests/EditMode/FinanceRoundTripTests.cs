using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using NthLife.DataModels;
using NthLife.Life;
using NthLife.Save;

namespace NthLife.Tests
{
    /// <summary>
    /// 돈 세션(예금·적금·복권·주식·신문·소식)의 저장·되살리기 왕복이에요 (구현계획_저장 Task 4b, S8·S9·S15, 결정 357·370).
    /// 값을 바꾼 세션을 저장해 새 세션에 되살리면 끊지 않은 세션과 같아야 하고, 되살리기는 무작위를 뽑지 않아요.
    /// 해 시작 뽑기는 21번이에요: 폭락 1, 뉴스 5, 기업 10, 소문 3, 힌트 2 (StockMarketTests와 같아요).
    /// </summary>
    public sealed class FinanceRoundTripTests
    {
        private const int Slot = 0;
        private const int Payday = 24;

        private PrototypeRulesData _rules;

        [SetUp]
        public void SetUp() => _rules = TestData.Rules();

        // 해 시작 뽑기 21개(소문 기업 3, 오름, 힌트 업종 1)와 그 뒤에 쓸 값이에요.
        private static double[] YearDraws(double crash, params double[] after)
        {
            var values = new List<double> { crash };
            values.AddRange(Enumerable.Repeat(0.5, 5));
            values.AddRange(Enumerable.Range(0, 10).Select(i => 0.05 + i * 0.09));
            values.AddRange(new[] { 0.3, 0.9, 0.5, 0.2, 0.0 });
            return values.Concat(after).ToArray();
        }

        // 달마다 기업 10곳이 한 번씩 쓰는 흔들림 뽑기예요 (값이 달라서 가격이 기업마다 달라요).
        private static double[] Wobbles(int months) =>
            Enumerable.Range(0, months * FinanceRules.StockCount).Select(i => (i * 37 % 100) / 100.0).ToArray();

        private FinanceSession Begin(double[] draws, long money, out SchoolLifeSession school)
        {
            school = WorkSessionTests.BeginWork(_rules, 50).school;
            school.AddMoney(money - school.Money);
            return new FinanceSession(school, new FakeRandom(draws));
        }

        // 한 해 안 월말(칸, 날) 목록이에요. n번째를 부르면 그 달말을 지나요.
        private static void MonthEnd(FinanceSession finance, int n)
        {
            var ends = new List<(int slot, int day)>();
            for (int slot = 0; slot < GameCalendar.SlotsPerYear; slot++)
            {
                for (int day = 0; day < GameCalendar.DaysIn(slot); day++)
                {
                    if (GameCalendar.IsMonthEnd(slot, day))
                    {
                        ends.Add((slot, day));
                    }
                }
            }

            finance.PassDay(ends[n].slot, ends[n].day, false);
        }

        private static FinanceSession Revive(SchoolLifeSession school, FinanceSession source, double[] draws = null)
        {
            FinanceSaveData saved = source.ToSave();
            FinanceSession revived = FinanceSession.Resume(school, new FakeRandom(draws ?? new double[0]), saved);
            LifeSaveAssert.AreSame(saved, revived.ToSave());
            return revived;
        }

        // 폭락 해에 예금·적금(2번 납입)·신문·복권을 쓰고, 첫 달말에 소식 둘(폭락, 복권 1등)이 쌓인 판이에요.
        private FinanceSession CrashYearPlayed(out SchoolLifeSession school)
        {
            double[] draws = YearDraws(0.0, Wobbles(1).Concat(new[] { 0.0 }).ToArray());
            FinanceSession finance = Begin(draws, 5_000_000, out school);
            Assert.That(finance.PutDeposit(1_000_000) && finance.JoinSaving(100_000), Is.True);
            finance.SetNewspaper(true);
            finance.PassDay(Slot, Payday, true);
            finance.PassDay(Slot, Payday, true);
            Assert.That(finance.BuyTicket(), Is.True);
            MonthEnd(finance, 0);
            Assert.That(finance.BuyTicket(), Is.True);
            return finance;
        }

        [Test]
        public void FinanceRoundTrip()
        {
            FinanceSession finance = CrashYearPlayed(out SchoolLifeSession school);
            FinanceSession revived = Revive(school, finance);
            Assert.That(revived.Deposit.Balance, Is.EqualTo(1_000_000));
            Assert.That(revived.Deposit.Accrued, Is.EqualTo(finance.Deposit.Accrued).And.GreaterThan(0));
            Assert.That(revived.Saving.MonthsPaid, Is.EqualTo(2));
            Assert.That(revived.Lottery.BoughtThisMonth, Is.EqualTo(1));
            Assert.That(revived.Lottery.TotalWon, Is.EqualTo(finance.Lottery.TotalWon).And.GreaterThan(0));
            Assert.That(revived.Newspaper && revived.NewspaperPaid, Is.True);
            Assert.That(revived.TakeNews(), Is.EqualTo(finance.TakeNews()).And.EqualTo(FinanceNews.Crash));
            Assert.That(revived.TakeNews(), Is.EqualTo(finance.TakeNews()).And.EqualTo(FinanceNews.LotteryFirst));
            Assert.That(revived.TakeNews(), Is.EqualTo(FinanceNews.None));
        }

        [Test]
        public void MaturedSavingKeepsPayoutAndUsed()
        {
            FinanceSession finance = Begin(YearDraws(0.5), 9_000_000, out SchoolLifeSession school);
            Assert.That(finance.JoinSaving(100_000), Is.True);
            for (int i = 0; i < FinanceRules.SavingMonths; i++)
            {
                finance.PassDay(Slot, Payday, true);
            }

            Assert.That(finance.LastPayout, Is.GreaterThan(0));
            FinanceSession revived = Revive(school, finance);
            Assert.That(revived.LastPayout, Is.EqualTo(finance.LastPayout));
            Assert.That(revived.Saving.Used && !revived.Saving.Joined, Is.True);
            Assert.That(revived.JoinSaving(100_000), Is.False, "평생 한 번이에요");
            Assert.That(revived.TakeNews(), Is.EqualTo(FinanceNews.SavingMatured));
        }

        // 주식을 사고 석 달이 지난 판이에요 (주식 일부는 판 뒤).
        private FinanceSession ThreeMonthsHeld(double crash, double[] future, out SchoolLifeSession school)
        {
            FinanceSession finance = Begin(YearDraws(crash, Wobbles(3).Concat(future).ToArray()), 5_000_000,
                out school);
            Assert.That(finance.BuyStock(0, 100_000) + finance.BuyStock(5, 50_000), Is.GreaterThan(0));
            for (int month = 0; month < 3; month++)
            {
                MonthEnd(finance, month);
            }

            finance.SellStock(0, 3);
            return finance;
        }

        // 주식을 사고 석 달이 지난 판을 되살리면 다음 달말 가격과 평가액이 끊지 않은 것과 같아요 (S8: 주가 계획은 저장).
        [TestCase(0.5, TestName = "StockRoundTrip_Normal")]
        [TestCase(0.0, TestName = "StockRoundTrip_CrashYear")]
        public void StockRoundTrip(double crash)
        {
            double[] future = Wobbles(4);
            FinanceSession finance = ThreeMonthsHeld(crash, future, out SchoolLifeSession school);
            Assert.That(finance.Market.CrashYear, Is.EqualTo(crash == 0.0));
            FinanceSession revived = Revive(school, finance, future);
            AssertSameMarket(finance.Market, revived.Market);
            for (int month = 3; month < 7; month++)
            {
                MonthEnd(finance, month);
                MonthEnd(revived, month);
                AssertSameMarket(finance.Market, revived.Market);
            }

            Assert.That(revived.Market.Value, Is.EqualTo(finance.Market.Value));
            Assert.That(revived.Market.RealizedGain, Is.EqualTo(finance.Market.RealizedGain));
        }

        private static void AssertSameMarket(StockMarket expected, StockMarket actual)
        {
            LifeSaveAssert.AreSame(expected.ToSave(), actual.ToSave());
            Assert.That(actual.Month, Is.EqualTo(expected.Month));
            for (int i = 0; i < FinanceRules.StockCount; i++)
            {
                Assert.That(actual.Price(i), Is.EqualTo(expected.Price(i)), "기업 " + i);
                Assert.That(actual.Shares(i), Is.EqualTo(expected.Shares(i)), "기업 " + i);
            }

            Assert.That(actual.UnrealizedGain, Is.EqualTo(expected.UnrealizedGain));
        }

        // 반년 지난 판을 되살려 연말 결산을 하면 같은 결산 카드와 같은 다음 해 계획이 나와요.
        [Test]
        public void StockPlanSurvivesYearEnd()
        {
            double[] next = YearDraws(0.5);
            FinanceSession finance = Begin(YearDraws(0.5, Wobbles(12).Concat(next).Append(0.5).ToArray()), 5_000_000,
                out SchoolLifeSession school);
            finance.BuyStock(3, 200_000);
            for (int month = 0; month < 6; month++)
            {
                MonthEnd(finance, month);
            }

            FinanceSession revived = Revive(school, finance, Wobbles(12).Skip(60).Concat(next).Append(0.5).ToArray());
            Assert.That(revived.Market.RumorStock, Is.EqualTo(3));
            for (int month = 6; month < 12; month++)
            {
                MonthEnd(finance, month);
                MonthEnd(revived, month);
            }

            AssertSameYearEnd(finance.Settle("없는회사", 50), revived.Settle("없는회사", 50));
            AssertSameMarket(finance.Market, revived.Market);
        }

        private static void AssertSameYearEnd(FinanceYearEnd expected, FinanceYearEnd actual)
        {
            foreach (System.Reflection.PropertyInfo property in typeof(FinanceYearEnd).GetProperties())
            {
                Assert.That(property.GetValue(actual), Is.EqualTo(property.GetValue(expected)), property.Name);
            }
        }

        [Test]
        public void ResumeDrawsNothing()
        {
            FinanceSession finance = Begin(YearDraws(0.5), 1_000_000, out SchoolLifeSession school);
            var spare = new FakeRandom(0.1, 0.2, 0.3);
            FinanceSession revived = FinanceSession.Resume(school, spare, finance.ToSave());
            Assert.That(spare.Remaining, Is.EqualTo(3), "되살리기는 무작위를 뽑지 않아요");
            Assert.That(revived.Market.Target(0), Is.EqualTo(finance.Market.Target(0)));
        }

        // 해를 계획하기 전의 시장(소문 -1, 힌트 기본값)과 저장에 힌트가 없다고 적힌 시장이 그대로 되살아나요.
        [Test]
        public void NoHintNoRumor()
        {
            var fresh = new StockMarket();
            var revived = new StockMarket();
            StockSaveData saved = fresh.ToSave();
            Assert.That(saved.rumor_stock == -1 && saved.rumor_day == -1, Is.True);
            saved.has_hint = false;
            revived.Restore(saved);
            Assert.That(revived.RumorStock, Is.EqualTo(-1));
            Assert.That(revived.RumorDay, Is.EqualTo(-1));
            Assert.That(revived.Hint.Sector, Is.EqualTo(fresh.Hint.Sector));
            Assert.That(revived.Hint.Up, Is.EqualTo(fresh.Hint.Up));
            LifeSaveAssert.AreSame(fresh.ToSave(), revived.ToSave());
        }

        private TestDelegate Spoiled(Action<FinanceSaveData> spoil)
        {
            FinanceSession finance = Begin(YearDraws(0.5, Wobbles(2)), 5_000_000, out SchoolLifeSession school);
            finance.PutDeposit(100_000);
            finance.JoinSaving(100_000);
            finance.PassDay(Slot, Payday, true);
            finance.BuyStock(1, 100_000);
            MonthEnd(finance, 0);
            FinanceSaveData data = finance.ToSave();
            spoil(data);
            return () => FinanceSession.Resume(school, new FakeRandom(), data);
        }

        [Test]
        public void BadFinanceDataIsReportedAsArgumentExceptions()
        {
            Assert.DoesNotThrow(Spoiled(d => { }));
            Assert.Throws<ArgumentException>(Spoiled(d => d.has_finance = false));
            Assert.Throws<ArgumentException>(Spoiled(d => d.last_payout = -1));
            Assert.Throws<ArgumentException>(Spoiled(d => d.news.Add(0)));
            Assert.Throws<ArgumentException>(Spoiled(d => d.news.Add(99)));
            Assert.Throws<ArgumentException>(Spoiled(d => d.news = null));
            Assert.Throws<ArgumentException>(Spoiled(d => d.deposit.balance = -1));
            Assert.Catch<ArgumentException>(Spoiled(d => d.deposit = null));
            Assert.Throws<ArgumentException>(Spoiled(d => d.lottery.bought_this_month = 6));
            Assert.Throws<ArgumentException>(Spoiled(d => d.lottery.bought_total = -1));
        }

        [Test]
        public void BadSavingAndStockDataIsReported()
        {
            Assert.Throws<ArgumentException>(Spoiled(d => d.saving.monthly = 150_000));
            Assert.Throws<ArgumentException>(Spoiled(d => d.saving.months_paid = FinanceRules.SavingMonths));
            Assert.Throws<ArgumentException>(Spoiled(d => d.saving.paid += 1));
            Assert.Throws<ArgumentException>(Spoiled(d => d.saving.used = false));
            Assert.Throws<ArgumentException>(Spoiled(d => d.stock.shares[0] = -1));
            Assert.Throws<ArgumentException>(Spoiled(d => d.stock.closed = new long[5]));
            Assert.Throws<ArgumentException>(Spoiled(d => d.stock.move[2] = double.NaN));
            Assert.Throws<ArgumentException>(Spoiled(d => d.stock.start[0] = 0));
            Assert.Throws<ArgumentException>(Spoiled(d => d.stock.month = 13));
            Assert.Throws<ArgumentException>(Spoiled(d => d.stock.rumor_stock = 10));
            Assert.Throws<ArgumentException>(Spoiled(d => d.stock.rumor_day = -1));
            Assert.Throws<ArgumentException>(Spoiled(d => d.stock.hint_sector = 9));
            Assert.Throws<ArgumentException>(Spoiled(d => d.stock.closed[1] = 5));
        }

        [Test]
        public void FailedRestoreChangesNothing()
        {
            var market = new StockMarket();
            market.Buy(0, 50_000);
            StockSaveData before = market.ToSave();
            StockSaveData bad = new StockMarket().ToSave();
            bad.month = 99;
            bad.shares[0] = 7;
            Assert.Throws<ArgumentException>(() => market.Restore(bad));
            LifeSaveAssert.AreSame(before, market.ToSave());
        }

        private SchoolLifeSession NewSchool() =>
            new SchoolLifeSession(TestData.Choices(), TestData.Schools(), _rules, new FakeRandom());

        private sealed class Spy
        {
            public FinanceSession Finance;
            public FinanceSaveData Data;
        }

        private static LifeSections SectionsFor(SchoolLifeSession school, Spy spy)
        {
            var sections = new LifeSections();
            sections.Add(new SchoolSection(school));
            sections.Add(new FinanceSection(school, new FakeRandom(), () => spy.Finance, (f, d) =>
            {
                spy.Finance = f;
                spy.Data = d;
            }));
            return sections;
        }

        [Test]
        public void FinanceSectionRoundTrip()
        {
            FinanceSession finance = Begin(YearDraws(0.5), 3_000_000, out SchoolLifeSession school);
            finance.BuyStock(2, 100_000);
            var source = new Spy { Finance = finance };
            var life = new LifeData();
            SectionsFor(school, source).CaptureAll(life);
            Assert.That(life.finance.has_finance, Is.True);
            var target = new Spy();
            Assert.That(SectionsFor(NewSchool(), target).RestoreAll(life), Is.Null);
            LifeSaveAssert.AreSame(finance.ToSave(), target.Finance.ToSave());
            Assert.That(target.Data, Is.SameAs(life.finance));
        }

        [Test]
        public void NoFinanceSectionKeepsEmpty()
        {
            SchoolLifeSession school = WorkSessionTests.BeginWork(_rules, 50).school;
            var life = new LifeData();
            var none = new Spy();
            SectionsFor(school, none).CaptureAll(life);
            Assert.That(life.finance.has_finance, Is.False);
            Assert.That(SectionsFor(NewSchool(), none).RestoreAll(life), Is.Null);
            Assert.That(none.Finance, Is.Null);
        }

        private static LifeSections HousingSectionsFor(SchoolLifeSession school, Spy spy)
        {
            LifeSections sections = SectionsFor(school, spy);
            sections.Add(new HousingSection(school, () => spy.Finance));
            return sections;
        }

        // 본가에서 잔소리 하나를 쌓고 오피스텔로 옮겨 청년월세 20달, 2등급 연속 5가 된 돈 세션이에요 (쪽지: 잔소리, 신용 올림).
        private FinanceSession LivedFinance(out SchoolLifeSession school)
        {
            FinanceSession finance = Begin(YearDraws(0.5), 20_000_000, out school);
            for (int i = 0; i < HousingRules.NagEveryMonths; i++)
            {
                finance.Housing.MonthEnd();
            }

            Assert.That(finance.MoveHome(HomeStage.Officetel), Is.True);
            for (int i = 0; i < 4; i++)
            {
                finance.Housing.Subsidy(25);
            }

            for (int i = 0; i < HousingRules.OnTimeMonths + 5; i++)
            {
                finance.Housing.Credit.PaidOnTime();
            }

            finance.Housing.Note(HousingNote.CreditUp);
            return finance;
        }

        [Test]
        public void HousingRoundTrip()
        {
            FinanceSession finance = LivedFinance(out SchoolLifeSession school);
            var life = new LifeData();
            HousingSectionsFor(school, new Spy { Finance = finance }).CaptureAll(life);
            Assert.That(life.housing.has_housing, Is.True);
            Assert.That(life.housing.deposit, Is.EqualTo(10_000_000L));
            Assert.That(life.housing.subsidy_left, Is.EqualTo(20));
            Assert.That(life.credit_grade.grade, Is.EqualTo(2));
            Assert.That(life.credit_grade.streak, Is.EqualTo(5));
            SchoolLifeSession fresh = NewSchool();
            var target = new Spy();
            Assert.That(HousingSectionsFor(fresh, target).RestoreAll(life), Is.Null);
            LifeSaveAssert.AreSame(finance.Housing.ToSave(), target.Finance.Housing.ToSave());
            LifeSaveAssert.AreSame(finance.Housing.Credit.ToSave(), target.Finance.Housing.Credit.ToSave());
            Assert.That(target.Finance.TakeHousingNote(), Is.EqualTo(HousingNote.Nag));
            Assert.That(target.Finance.TakeHousingNote(), Is.EqualTo(HousingNote.CreditUp));
            Assert.That(fresh.RecoveryBonusId, Is.EqualTo(WorkSession.RestId));
            Assert.That(fresh.RecoveryBonusPercent, Is.EqualTo(5));
        }

        [Test]
        public void OldSaveWithoutHousing()
        {
            FinanceSession finance = Begin(YearDraws(0.5), 3_000_000, out SchoolLifeSession school);
            var life = new LifeData();
            SectionsFor(school, new Spy { Finance = finance }).CaptureAll(life);
            Assert.That(life.housing.has_housing, Is.False, "예전 세이브는 주거 칸이 없어요");
            var target = new Spy();
            Assert.That(HousingSectionsFor(NewSchool(), target).RestoreAll(life), Is.Null);
            HousingLedger housing = target.Finance.Housing;
            Assert.That(housing.Stage, Is.EqualTo(HomeStage.Parents));
            Assert.That(housing.Credit.Grade, Is.EqualTo(HousingRules.StartGrade));
            Assert.That(housing.MoveAsked, Is.True);
        }

        // 학교 칸 없이 돈·주거 섹션만 둬요 (학교 칸 값이 기본이라 되살리기가 걸리지 않게).
        private static LifeSections FinanceAndHousing(SchoolLifeSession school, Spy spy)
        {
            var sections = new LifeSections();
            sections.Add(new FinanceSection(school, new FakeRandom(), () => spy.Finance, (f, d) => spy.Finance = f));
            sections.Add(new HousingSection(school, () => spy.Finance));
            return sections;
        }

        [Test]
        public void HousingWithoutFinanceFails()
        {
            var life = new LifeData();
            life.housing.has_housing = true;
            var none = new Spy();
            Assert.That(FinanceAndHousing(NewSchool(), none).RestoreAll(life), Is.EqualTo("주거"));
            life.housing.has_housing = false;
            Assert.That(FinanceAndHousing(NewSchool(), none).RestoreAll(life), Is.Null, "돈 세션이 없으면 건너뛰어요");
            Assert.That(none.Finance, Is.Null);
        }

        [Test]
        public void NoFinanceCapturesDefaultHousing()
        {
            SchoolLifeSession school = NewSchool();
            var life = new LifeData();
            life.housing.has_housing = true;
            new HousingSection(school, () => null).Capture(life);
            LifeSaveAssert.IsFresh(life.housing);
            Assert.That(life.credit_grade.grade, Is.EqualTo(HousingRules.StartGrade));
        }

        private static TestDelegate SpoiledHousing(Action<HousingSaveData, CreditSaveData> spoil)
        {
            var ledger = new HousingLedger();
            ledger.MoveTo(HomeStage.Officetel, 20_000_000);
            HousingSaveData housing = ledger.ToSave();
            CreditSaveData credit = ledger.Credit.ToSave();
            spoil(housing, credit);
            return () => new HousingLedger().Restore(housing, credit);
        }

        [Test]
        public void BadHousingDataIsReported()
        {
            Assert.DoesNotThrow(SpoiledHousing((h, c) => { }));
            Assert.Throws<ArgumentException>(SpoiledHousing((h, c) => h.has_housing = false));
            Assert.Throws<ArgumentException>(SpoiledHousing((h, c) => h.stage = 9));
            Assert.Throws<ArgumentException>(SpoiledHousing((h, c) => h.stage = -1));
            Assert.Throws<ArgumentException>(SpoiledHousing((h, c) => c.grade = 0));
            Assert.Throws<ArgumentException>(SpoiledHousing((h, c) => c.grade = 6));
            Assert.Throws<ArgumentException>(SpoiledHousing((h, c) => c.streak = HousingRules.OnTimeMonths));
            Assert.Throws<ArgumentException>(SpoiledHousing((h, c) => c.streak = -1));
            Assert.Throws<ArgumentException>(SpoiledHousing((h, c) => h.deposit = -1));
            Assert.Throws<ArgumentException>(SpoiledHousing((h, c) => h.subsidy_left = 25));
            Assert.Throws<ArgumentException>(SpoiledHousing((h, c) => h.subsidy_left = -1));
            Assert.Throws<ArgumentException>(SpoiledHousing((h, c) => h.parent_months = -1));
            Assert.Throws<ArgumentException>(SpoiledHousing((h, c) => h.notes.Add((int)HousingNote.None)));
            Assert.Throws<ArgumentException>(SpoiledHousing((h, c) => h.notes.Add(99)));
            Assert.Throws<ArgumentException>(SpoiledHousing((h, c) => h.notes = null));
        }

        // 보증금은 낸 만큼이 진실이에요: 초안 값(HousingRules.Deposit)을 고쳐도 저장한 판이 버려지지 않고, 이사하면 낸 만큼 돌려받아요
        // (최종 리뷰 M-1, 계획 Task 5의 "보증금 == 단계 값" 검사에서 일부러 벗어나요).
        [Test]
        public void HousingKeepsSavedDepositWhenTheDraftChanges()
        {
            var ledger = new HousingLedger();
            HousingSaveData housing = SavedHousing(ledger, out CreditSaveData credit);
            housing.deposit = 5_000_000; // 저장할 때 오피스텔 보증금이 지금 초안(1,000만)과 달랐어요
            var restored = new HousingLedger();
            Assert.DoesNotThrow(() => restored.Restore(housing, credit));
            Assert.That(restored.Stage, Is.EqualTo(HomeStage.Officetel));
            Assert.That(restored.Deposit, Is.EqualTo(5_000_000L));
            Assert.That(restored.MoveTo(HomeStage.Parents, 0), Is.EqualTo(5_000_000L), "낸 만큼 돌려받아요");
        }

        private static HousingSaveData SavedHousing(HousingLedger ledger, out CreditSaveData credit)
        {
            ledger.MoveTo(HomeStage.Officetel, 20_000_000);
            credit = ledger.Credit.ToSave();
            return ledger.ToSave();
        }

        [Test]
        public void HousingRestoreNeedsFreshLedgerAndChangesNothingOnFailure()
        {
            var source = new HousingLedger();
            source.MoveTo(HomeStage.Officetel, 20_000_000);
            var used = new HousingLedger();
            used.AskMove();
            Assert.Throws<InvalidOperationException>(() => used.Restore(source.ToSave(), source.Credit.ToSave()));
            var target = new HousingLedger();
            CreditSaveData bad = source.Credit.ToSave();
            bad.grade = 9;
            Assert.Throws<ArgumentException>(() => target.Restore(source.ToSave(), bad));
            LifeSaveAssert.AreSame(new HousingLedger().ToSave(), target.ToSave());
            Assert.That(target.Credit.Grade, Is.EqualTo(HousingRules.StartGrade));
        }

        // 집을 사고 한 번 갚고 집값이 오른 판이에요 (대출 중, 쪽지: 없음).
        private FinanceSession HouseOwned(out SchoolLifeSession school)
        {
            FinanceSession finance = Begin(YearDraws(0.5), 160_000_000, out school);
            Assert.That(finance.BuyHouse(), Is.True);
            school.AddMoney(3_000_000 - school.Money);
            finance.PassDay(Slot, Payday, true);
            finance.Housing.House.Roll(new FakeRandom(8.0 / 13));
            return finance;
        }

        [Test]
        public void HouseRoundTrip()
        {
            FinanceSession finance = HouseOwned(out SchoolLifeSession school);
            var life = new LifeData();
            HousingSectionsFor(school, new Spy { Finance = finance }).CaptureAll(life);
            Assert.That(life.housing.has_loan, Is.True);
            Assert.That(life.housing.house_price, Is.EqualTo(515_000_000L));
            SchoolLifeSession fresh = NewSchool();
            var target = new Spy();
            Assert.That(HousingSectionsFor(fresh, target).RestoreAll(life), Is.Null);
            LifeSaveAssert.AreSame(finance.Housing.ToSave(), target.Finance.Housing.ToSave());
            HomeLoan expected = finance.Housing.Loan;
            HomeLoan actual = target.Finance.Housing.Loan;
            Assert.That(actual.Balance, Is.EqualTo(expected.Balance));
            Assert.That(actual.MonthsLeft, Is.EqualTo(expected.MonthsLeft).And.EqualTo(359));
            Assert.That(actual.Rate, Is.EqualTo(expected.Rate));
            Assert.That(actual.Monthly, Is.EqualTo(expected.Monthly));
            Assert.That(actual.InterestOnly, Is.False);
            Assert.That(target.Finance.Housing.House.Price, Is.EqualTo(515_000_000L));
            Assert.That(target.Finance.Housing.BoughtPrice, Is.EqualTo(500_000_000L));
            Assert.That(fresh.RecoveryBonusPercent, Is.EqualTo(15));
        }

        [Test]
        public void JeonseLoanRoundTrip()
        {
            FinanceSession finance = Begin(YearDraws(0.5), 60_000_000, out SchoolLifeSession school);
            Assert.That(finance.MoveHome(HomeStage.Jeonse), Is.True);
            var life = new LifeData();
            HousingSectionsFor(school, new Spy { Finance = finance }).CaptureAll(life);
            var target = new Spy();
            Assert.That(HousingSectionsFor(NewSchool(), target).RestoreAll(life), Is.Null);
            HomeLoan loan = target.Finance.Housing.Loan;
            Assert.That(loan.InterestOnly, Is.True);
            Assert.That(loan.Balance, Is.EqualTo(140_000_000L));
            Assert.That(loan.Due, Is.EqualTo(583_333L));
        }

        [Test]
        public void OldHousingSaveHasNoLoanAndTheStartPrice()
        {
            FinanceSession finance = Begin(YearDraws(0.5), 3_000_000, out SchoolLifeSession school);
            var life = new LifeData();
            SectionsFor(school, new Spy { Finance = finance }).CaptureAll(life);
            life.housing = new HousingSaveData { has_housing = true }; // 대출·집값 칸이 없던 때의 주거 칸
            var target = new Spy();
            Assert.That(HousingSectionsFor(NewSchool(), target).RestoreAll(life), Is.Null);
            Assert.That(target.Finance.Housing.Loan, Is.Null);
            Assert.That(target.Finance.Housing.House.Price, Is.EqualTo(HousingRules.HouseStartPrice));
            Assert.That(target.Finance.Housing.BoughtPrice, Is.EqualTo(0L));
        }

        // 대출이 있다고 적고 값 하나를 망가뜨려요.
        private static void Loan(HousingSaveData housing, Action<HousingSaveData> spoil)
        {
            housing.has_loan = true;
            spoil(housing);
        }

        [Test]
        public void BadLoanDataIsReported()
        {
            Assert.DoesNotThrow(SpoiledHousing((h, c) => { }));
            Assert.Throws<ArgumentException>(SpoiledHousing((h, c) => Loan(h, l => l.loan_balance = -1)));
            Assert.Throws<ArgumentException>(SpoiledHousing((h, c) => Loan(h, l => l.loan_months_left = 361)));
            Assert.Throws<ArgumentException>(SpoiledHousing((h, c) => Loan(h, l => l.loan_months_left = -1)));
            Assert.Throws<ArgumentException>(SpoiledHousing((h, c) => Loan(h, l => l.loan_monthly = -1)));
            Assert.Throws<ArgumentException>(SpoiledHousing((h, c) => Loan(h, l => l.loan_rate = -0.01)));
            Assert.Throws<ArgumentException>(SpoiledHousing((h, c) => Loan(h, l => l.loan_rate = 1.5)));
            Assert.Throws<ArgumentException>(SpoiledHousing((h, c) => h.house_price = 0));
            Assert.Throws<ArgumentException>(SpoiledHousing((h, c) => h.bought_price = -1));
            Assert.Throws<ArgumentException>(SpoiledHousing((h, c) => h.note_grades.Add(6)));
            Assert.Throws<ArgumentException>(SpoiledHousing((h, c) => h.note_grades = null));
        }

        [Test]
        public void LoanLimitsAreRangesNotDraftConstants()
        {
            var ledger = new HousingLedger();
            HousingSaveData saved = ledger.ToSave();
            saved.has_loan = true;
            saved.loan_balance = 7_000_000_000L; // 초안 집값보다 큰 빚도, 월 상환액이 달라도 받아요
            saved.loan_rate = 0.123;
            saved.loan_months_left = HousingRules.LoanMonths;
            saved.loan_monthly = 123;
            Assert.DoesNotThrow(() => new HousingLedger().Restore(saved, ledger.Credit.ToSave()));
        }

        [Test]
        public void BadLoanRestoreChangesNothing()
        {
            var target = new HousingLedger();
            HousingSaveData bad = target.ToSave();
            bad.deposit = 5;
            bad.has_loan = true;
            bad.loan_months_left = 361;
            Assert.Throws<ArgumentException>(() => target.Restore(bad, new CreditSaveData()));
            LifeSaveAssert.AreSame(new HousingLedger().ToSave(), target.ToSave());
            Assert.That(target.Loan, Is.Null);
        }

        [Test]
        public void NoteGradesSurviveTheRoundTrip()
        {
            var ledger = new HousingLedger();
            ledger.NoteCredit(ledger.Credit.Missed());
            ledger.NoteCredit(ledger.Credit.Missed());
            HousingSaveData saved = ledger.ToSave();
            Assert.That(saved.note_grades, Is.EqualTo(new[] { 4, 5 }));
            var revived = new HousingLedger();
            revived.Restore(saved, ledger.Credit.ToSave());
            Assert.That(revived.PeekGrade(), Is.EqualTo(4));
            revived.TakeNote();
            Assert.That(revived.PeekGrade(), Is.EqualTo(5));
        }

        // ---- 자녀·육아휴직 저장 (구현계획_가족 Task 7, 결정 480·481) ----

        // 학교·직장·돈·가족을 함께 저장하고 되살리는 판이에요.
        private sealed class Board
        {
            public SchoolLifeSession School;
            public LoanLedger Loan = new LoanLedger();
            public WorkSession Work;
            public FinanceSession Finance;
        }

        private static LifeSections BoardSections(Board board)
        {
            var sections = new LifeSections();
            sections.Add(new SchoolSection(board.School));
            sections.Add(new LoanSection(board.Loan));
            sections.Add(new WorkSection(() => board.Work, start =>
                board.Work = new WorkSession(board.School, start, board.Loan, new FakeRandom())));
            sections.Add(new EventsSection(() => board.Work));
            sections.Add(new FinanceSection(board.School, new FakeRandom(), () => board.Finance,
                (f, d) => board.Finance = f));
            sections.Add(new HousingSection(board.School, () => board.Finance));
            sections.Add(new FamilySection(() => board.Finance, FamilyRoundTripTests.NoCampus(board.School)));
            sections.Add(new SlotSection(board.School));
            return sections;
        }

        private static LifeData CaptureBoard(Board board)
        {
            var life = new LifeData();
            BoardSections(board).CaptureAll(life);
            return life;
        }

        private Board ReviveBoard(LifeData life)
        {
            var board = new Board
            {
                School = new SchoolLifeSession(TestData.Choices(), TestData.Schools(), _rules, new FakeRandom()),
            };
            Assert.That(BoardSections(board).RestoreAll(life), Is.Null);
            return board;
        }

        // 아이 둘(딸, 두 칸 뒤 아들), 출산 카드와 육아휴직 카드가 떠 있고 휴직이 한 칸 남은 판이에요.
        private Board FamilyBoard()
        {
            var board = new Board();
            (board.School, board.Work) = WorkSessionTests.BeginWork(_rules, 50, null, board.Loan);
            board.Finance = new FinanceSession(board.School, new FakeRandom());
            FamilyLedger family = board.Finance.Family;
            family.TakeOver(true, 0);
            family.Marry(Career.Office, new FakeRandom(0.9));
            Assert.That(family.RollBirth(30, new FakeRandom(0.0, 0.4)), Is.True);
            board.Finance.AcceptBirth("하늘");
            WorkSessionTests.Slot(board.School, Place.Home);
            WorkSessionTests.Slot(board.School, Place.Home);
            Assert.That(family.RollBirth(30, new FakeRandom(0.0, 0.6)), Is.True);
            board.Finance.AcceptBirth("바다");
            Assert.That(family.RollBirth(30, new FakeRandom(0.0, 0.4)), Is.True);
            family.SetLeaveDue(true);
            board.Work.StartParentalLeave(2);
            board.School.BeginSlot();
            WorkSessionTests.PassSlot(board.Work, board.School.SlotInYear);
            board.School.ConfirmParenting();
            return board;
        }

        private static void AssertSameBoard(Board expected, Board actual)
        {
            LifeData left = CaptureBoard(expected);
            LifeData right = CaptureBoard(actual);
            LifeSaveAssert.AreSame(left.family, right.family);
            LifeSaveAssert.AreSame(left.career, right.career);
            LifeSaveAssert.AreSame(left.work_life, right.work_life);
            LifeSaveAssert.AreSame(left.school, right.school);
            LifeSaveAssert.AreSame(left.school_slot, right.school_slot);
        }

        [Test]
        public void ChildRoundTrip()
        {
            Board source = FamilyBoard();
            Board target = ReviveBoard(CaptureBoard(source));
            AssertSameBoard(source, target);
            FamilyLedger family = target.Finance.Family;
            Assert.That(family.Children.Count, Is.EqualTo(2));
            Assert.That(family.Children[1].Name == "바다" && family.Children[1].Sex == Sex.Boy, Is.True);
            Assert.That(family.Children[1].BornSlot, Is.EqualTo(family.Children[0].BornSlot + 2));
            Assert.That(family.BirthDue && family.PendingSex == Sex.Girl && family.LeaveDue, Is.True);
            Assert.That(target.Work.ParentalSlotsLeft, Is.EqualTo(1));
            Assert.That(target.School.ParentingPending, Is.True);
            WorkSessionTests.ParentingSlot(target.School);
            Assert.That(target.Work.OnParentalLeave, Is.False);
        }

        // 육아 칸 한가운데서 저장해도 그 칸이 육아 칸으로 되살아나요.
        [Test]
        public void ParentingSlotRoundTrip()
        {
            Board source = FamilyBoard();
            Assert.That(source.School.BeginSlot().IsParenting, Is.True);
            Board target = ReviveBoard(CaptureBoard(source));
            AssertSameBoard(source, target);
            Assert.That(target.School.ToSlotSave().is_parenting, Is.True);
            target.School.ConfirmParenting();
            Assert.That(target.Work.ParentalSlotsLeft, Is.EqualTo(0));
        }

        private static TestDelegate SpoiledChildren(Action<FamilySaveData> spoil)
        {
            var family = new FamilyLedger();
            family.TakeOver(true, 0);
            family.Marry(Career.Office, new FakeRandom(0.9));
            FamilySaveData data = family.ToSave();
            data.children.Add(new ChildSaveData { name = "하늘", born_slot = 3 });
            data.children.Add(new ChildSaveData { name = "바다", sex = (int)Sex.Boy, born_slot = 5 });
            spoil(data);
            return () => new FamilyLedger().Restore(data, 10);
        }

        [Test]
        public void BadChildDataIsReported()
        {
            Assert.DoesNotThrow(SpoiledChildren(f => { }));
            Assert.DoesNotThrow(SpoiledChildren(f => f.leave_due = true));
            Assert.DoesNotThrow(SpoiledChildren(f => f.children[1].born_slot = 10), "지금 칸에 태어남");
            Assert.Throws<ArgumentException>(SpoiledChildren(f =>
            {
                f.children.Add(new ChildSaveData { name = "나무", born_slot = 6 });
                f.children.Add(new ChildSaveData { name = "구름", born_slot = 7 });
            }), "자녀 4명");
            Assert.Throws<ArgumentException>(SpoiledChildren(f => f.children[0].born_slot = -1));
            Assert.Throws<ArgumentException>(SpoiledChildren(f => f.children[1].born_slot = 11), "미래");
            Assert.Throws<ArgumentException>(SpoiledChildren(f => f.children[0].name = "아홉글자이름이에요"));
            Assert.Throws<ArgumentException>(SpoiledChildren(f => f.children[0].sex = 2));
            Assert.Throws<ArgumentException>(SpoiledChildren(f => f.children[0].married = true), "굴리지 않고 결혼");
            Assert.Throws<ArgumentException>(SpoiledChildren(f => f.children = null));
            Assert.Throws<ArgumentException>(SpoiledChildren(f => f.birth_sex = (int)Sex.Boy), "출산 카드 없이 성별");
        }

        // 학교의 육아 칸 예약·지금 칸과 직장의 남은 육아 칸이 어긋난 세이브는 직장 섹션에서 막아요 (직장을 만들기 전).
        [Test]
        public void ParentingMismatchIsReported()
        {
            LifeData life = CaptureBoard(FamilyBoard());
            life.school.parenting_pending = false;
            AssertWorkRejected(life);

            life = CaptureBoard(FamilyBoard());
            life.work_life.parental_slots_left = 0;
            life.work_life.parental_month = 0;
            AssertWorkRejected(life);

            Board midSlot = FamilyBoard();
            midSlot.School.BeginSlot();
            midSlot.School.BeginParentingAccrual();
            life = CaptureBoard(midSlot);
            Assert.That(life.school.parenting_pending, Is.False, "칸 가운데에는 예약이 쓰였어요");
            Assert.That(ReviveBoard(life).Work.ParentalSlotsLeft, Is.EqualTo(1));
            life.school_slot.is_parenting = false;
            AssertWorkRejected(life);
        }

        private void AssertWorkRejected(LifeData life)
        {
            var board = new Board
            {
                School = new SchoolLifeSession(TestData.Choices(), TestData.Schools(), _rules, new FakeRandom()),
            };
            Assert.That(BoardSections(board).RestoreAll(life), Is.EqualTo("직장"));
            Assert.That(board.Work, Is.Null, "직장을 만들기 전에 막아요");
        }
    }
}
