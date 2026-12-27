using System.Collections.Generic;
using System.Linq;
using NthLife.Life;
using NthLife.Tests;
using NUnit.Framework;

namespace NthLife.UI.Tests
{
    /// <summary>
    /// [돈] 메뉴에 보여 줄 값이에요: 머리 3줄, [집]·적금·주식·복권 탭 (구현계획_돈메뉴 Task 5, M2·M3·M12·M13·M15,
    /// 결정 140·141·143·370). 글자는 모두 초안이에요.
    /// </summary>
    public sealed class PresenterMoneyTests
    {
        private const string NoAdvice = "게임 속 투자는 실제 투자 조언이 아니에요";
        private const string LottoNotice = "게임 속 복권은 실제 복권과 관계없어요. 1등 당첨 확률은 100만 분의 1이에요.";

        private SchoolLifeSession _school;
        private FinanceSession _finance;
        private long _loan;
        private MoneyPresenter _presenter;

        // 나이는 17 + leaveYears예요 (휴학 해를 더해서 맞춰요). 해 시작 뽑기는 모두 0.5라 모든 기업이 +5%, 신문 힌트는 식품 밝음.
        private void Begin(int leaveYears, long money)
        {
            _school = new SchoolLifeSession(TestData.Choices(), TestData.Schools(), TestData.Rules(), new FakeRandom());
            _school.Start(4, "female", TestData.GeneralHigh);
            for (int i = 0; i < leaveYears; i++)
            {
                _school.AddLeaveYear();
            }

            _school.AddMoney(money - _school.Money);
            _finance = new FinanceSession(_school, new FakeRandom(Enumerable.Repeat(0.5, 21).ToArray()));
            _loan = 0;
            _presenter = new MoneyPresenter(_school, _finance, () => _loan);
        }

        private MoneyMenuData Menu(MoneyTab tab, MoneyActions actions = null)
        {
            return _presenter.Menu(tab, actions ?? new MoneyActions());
        }

        private void MonthEnds(int count)
        {
            int done = 0;
            for (int slot = 0; slot < 4 && done < count; slot++)
            {
                for (int day = 0; day < GameCalendar.DaysIn(slot) && done < count; day++)
                {
                    if (GameCalendar.IsMonthEnd(slot, day))
                    {
                        _finance.PassDay(slot, day, false);
                        done++;
                    }
                }
            }
        }

        [Test]
        public void MenuHeader()
        {
            Begin(8, 141_000_000);
            Assert.IsTrue(_finance.PutDeposit(58_600_000));

            MoneyMenuData data = Menu(MoneyTab.Stock);

            Assert.That(data.Cash, Is.EqualTo("가진 돈 82,400,000원"));
            Assert.That(data.NetWorth, Is.EqualTo("순자산 141,000,000원 · 신용 3등급"));
            Assert.That(data.FireText, Is.EqualTo("파이어족까지 1.4억 / 5억 · 45세까지"));
            Assert.That(data.FireFill, Is.EqualTo(0.282f).Within(0.001f));
            Assert.That(data.Tab, Is.EqualTo(MoneyTab.Stock));
        }

        [Test]
        public void NetWorthSubtractsLoan()
        {
            Begin(8, 20_000_000);
            _loan = 4_000_000;

            MoneyMenuData data = Menu(MoneyTab.Saving);

            Assert.That(data.NetWorth, Is.EqualTo("순자산 16,000,000원 · 신용 3등급"));
            Assert.That(data.FireText, Is.EqualTo("파이어족까지 0.1억 / 5억 · 45세까지"));
        }

        // 파이어족은 45세까지라(결정 121) 46세부터는 막대 글자가 없어요 (게시판 78).
        [TestCase(45, true)]
        [TestCase(46, false)]
        public void FireLineEndsAfterFortyFive(int age, bool shown)
        {
            Begin(age - SchoolLifeSession.FirstAge, 20_000_000);
            Assert.That(Menu(MoneyTab.Saving).FireText.Length > 0, Is.EqualTo(shown));
        }

        // 머리 둘째 줄에 신용 등급이 붙어요 (H9, 결정 434).
        [Test]
        public void HeaderShowsCredit()
        {
            Begin(8, 141_000_000);
            Assert.IsTrue(_finance.PutDeposit(58_600_000));

            MoneyMenuData data = Menu(MoneyTab.House);

            Assert.That(data.Cash, Is.EqualTo("가진 돈 82,400,000원"));
            Assert.That(data.NetWorth, Is.EqualTo("순자산 141,000,000원 · 신용 3등급"));
        }

        // 25세 본가, 돈 0: 지금 줄, 이사 줄(원룸만 켜짐), 청년월세, 신용, 인테리어 (H10).
        [Test]
        public void HouseTabRows()
        {
            Begin(8, 0);

            MoneyMenuData data = Menu(MoneyTab.House);

            Assert.That(data.Rows.Count, Is.LessThanOrEqualTo(MoneyPresenter.MaxRows));
            Assert.That(data.Rows[0].Text, Is.EqualTo("지금 본가 · 매달 0원 · 체력 −1/달"));
            MoneyRow move = data.Rows.Single(r => r.Text.StartsWith("이사"));
            Assert.That(move.Buttons.Select(b => b.Label),
                Is.EqualTo(new[] { "원룸 월세", "오피스텔 · 보증금 10,000,000원", "전세 · 보증금 200,000,000원" }));
            Assert.That(move.Buttons.Select(b => b.Enabled), Is.EqualTo(new[] { true, false, false }));
            Assert.That(data.Rows.Select(r => r.Text), Does.Contain("청년월세 지원 남은 24달 (2026년 기준)"));
            Assert.That(data.Rows.Select(r => r.Text), Does.Contain("신용 3등급 · 제때 갚은 달 0/12"));
            MoneyRow interior = data.Rows.Single(r => r.Text.StartsWith("인테리어"));
            Assert.That(interior.Text, Is.EqualTo("인테리어 · 하나마다 쉬기 회복 +5%"));
            Assert.That(interior.Buttons.Select(b => b.Label),
                Is.EqualTo(new[] { "침대 1,000,000원", "소파 500,000원", "조명 200,000원" }));
            Assert.That(interior.Buttons.Any(b => b.Enabled), Is.False, "돈이 없어요");
            Assert.That(data.Notice, Does.Contain("생활비(월급의 70%) 안"));
        }

        // 산 가구는 "있음"으로 꺼지고, 살 수 있는 것은 그 가구를 넘겨요 (결정 231).
        [Test]
        public void FurnitureButtonsBuyOnce()
        {
            Begin(8, 1_100_000);
            Assert.That(_finance.BuyFurniture(Furniture.Sofa), Is.True);
            var picked = new List<Furniture>();

            MoneyMenuData data = _presenter.Menu(MoneyTab.House, new MoneyActions { BuyFurniture = picked.Add });
            MoneyRow row = data.Rows.Single(r => r.Text.StartsWith("인테리어"));

            Assert.That(row.Buttons.Select(b => b.Label),
                Is.EqualTo(new[] { "침대 1,000,000원", "소파 있음", "조명 200,000원" }));
            Assert.That(row.Buttons.Select(b => b.Enabled), Is.EqualTo(new[] { false, false, true }));
            row.Buttons[2].Click();
            Assert.That(picked, Is.EqualTo(new[] { Furniture.Lamp }));
        }

        // 제도가 나오는 [집]·[예금·적금] 탭에만 제도 안내가 있어요 (기획서 14장, 결정 733).
        [Test]
        public void PolicyNoticeIsOnHouseAndSavingTabs()
        {
            Begin(8, 0);

            Assert.That(Menu(MoneyTab.House).Notice, Does.EndWith(UiText.PolicyNotice));
            Assert.That(Menu(MoneyTab.Saving).Notice, Does.EndWith(UiText.PolicyNotice));
            Assert.That(Menu(MoneyTab.Stock).Notice, Does.Not.Contain(UiText.PolicyNotice));
            Assert.That(Menu(MoneyTab.Lottery).Notice, Does.Not.Contain(UiText.PolicyNotice));
        }

        [Test]
        public void HouseTabHidesSubsidyAfter34()
        {
            Begin(19, 0);

            MoneyMenuData data = Menu(MoneyTab.House);

            Assert.That(data.Rows.Select(r => r.Text).Any(t => t.StartsWith("청년월세")), Is.False);
        }

        // 보증금이 모자라면 꺼지고, 이사 버튼을 누르면 그 단계를 알려요.
        [Test]
        public void HouseTabMoveButtonsCallBack()
        {
            Begin(8, 10_000_000);
            HomeStage picked = HomeStage.Owned;

            MoneyMenuData data = Menu(MoneyTab.House, new MoneyActions { Move = stage => picked = stage });

            MoneyRow move = data.Rows.Single(r => r.Text.StartsWith("이사"));
            Assert.That(move.Buttons.Select(b => b.Enabled), Is.EqualTo(new[] { true, true, false }));
            move.Buttons[1].Click();
            Assert.That(picked, Is.EqualTo(HomeStage.Officetel));
        }

        // 배우자가 보증금을 보탰으면 이사 버튼은 내가 낼 몫만 보여요 (결정 470).
        [Test]
        public void HouseTabMoveLabelShowsMyShareAfterSpouseDeposit()
        {
            Begin(8, 10_000_000);
            _finance.Family.TakeOver(true, 0);
            _finance.Family.Marry(Career.Developer, new FakeRandom(0.0));
            Assert.That(_finance.HoneymoonMove(), Is.True);
            Assert.That(_finance.HoneymoonMove(), Is.True);
            Assert.That(_finance.Housing.SpouseDeposit, Is.EqualTo(10_000_000L));

            MoneyRow move = Menu(MoneyTab.House).Rows.Single(r => r.Text.StartsWith("이사"));

            Assert.That(move.Buttons.Select(b => b.Label),
                Is.EqualTo(new[] { "본가", "원룸 월세", "전세 · 보증금 190,000,000원" }));
        }

        // 오피스텔에 살면 그 버튼은 없고 [본가]가 있어요. 쉬기 회복은 단계의 퍼센트 그대로예요 (결정 456).
        [Test]
        public void HouseTabCurrentStage()
        {
            Begin(8, 10_000_000);
            Assert.That(_finance.MoveHome(HomeStage.Officetel), Is.True);

            MoneyMenuData data = Menu(MoneyTab.House);

            Assert.That(data.Rows[0].Text, Is.EqualTo("지금 오피스텔 · 매달 800,000원(생활비 안) · 쉬기 회복 +5%"));
            MoneyRow move = data.Rows.Single(r => r.Text.StartsWith("이사"));
            Assert.That(move.Buttons.Select(b => b.Label),
                Is.EqualTo(new[] { "본가", "원룸 월세", "전세 · 보증금 200,000,000원" }));
            Assert.That(move.Buttons.Select(b => b.Enabled), Is.EqualTo(new[] { true, true, false }));
        }

        // 집이 없을 때: 집값·계약금 줄에 [사기]가 있고, 계약금이 모자라면 꺼져요. 누르면 사기를 알려요 (H15).
        [Test]
        public void HouseTabBuyRow()
        {
            Begin(8, 200_000_000);
            int bought = 0;

            MoneyMenuData data = Menu(MoneyTab.House, new MoneyActions { BuyHouse = () => bought++ });

            Assert.That(data.Rows.Count, Is.LessThanOrEqualTo(MoneyPresenter.MaxRows));
            MoneyRow row = data.Rows.Single(r => r.Buttons.Any(b => b.Label == "사기"));
            Assert.That(row.Text, Is.EqualTo("집값 500,000,000원 · 계약금 150,000,000원"));
            Assert.That(row.Buttons.Single().Enabled, Is.True);
            row.Buttons.Single().Click();
            Assert.That(bought, Is.EqualTo(1));
            Begin(8, 149_999_999);
            Assert.That(Menu(MoneyTab.House).Rows.Single(r => r.Buttons.Any(b => b.Label == "사기"))
                .Buttons.Single().Enabled, Is.False, "계약금이 모자라요");
        }

        // 내 집이면 이사 버튼 넷 대신 "팔아야 이사" 한 줄이에요 (H8 예외). 대출·월 상환액 줄과 [팔기]가 있어요.
        [Test]
        public void HouseTabWithHome()
        {
            Begin(8, 200_000_000);
            Assert.That(_finance.BuyHouse(), Is.True);
            int sold = 0;

            MoneyMenuData data = Menu(MoneyTab.House, new MoneyActions { SellHouse = () => sold++ });

            string[] texts = data.Rows.Select(r => r.Text).ToArray();
            Assert.That(data.Rows.Count, Is.LessThanOrEqualTo(MoneyPresenter.MaxRows));
            Assert.That(texts[0], Does.StartWith("지금 내 집 · 관리비 200,000원(생활비 안)"));
            Assert.That(texts, Does.Contain("집값 500,000,000원 · 산 값 500,000,000원"));
            Assert.That(texts, Does.Contain("대출 남은 350,000,000원 · 월 1,878,876원"));
            Assert.That(texts, Does.Contain("팔아야 이사할 수 있어요"));
            MoneyRow sell = data.Rows.Single(r => r.Buttons.Count > 0);
            Assert.That(sell.Buttons.Select(b => b.Label), Is.EqualTo(new[] { "팔기" }));
            Assert.That(sell.Buttons[0].Enabled, Is.True);
            sell.Buttons[0].Click();
            Assert.That(sold, Is.EqualTo(1));
        }

        // 대출이 다 끝나면 대출 줄은 "대출 없어요"예요.
        [Test]
        public void HouseTabWithoutLoan()
        {
            Begin(8, 200_000_000);
            Assert.That(_finance.BuyHouse(), Is.True);
            while (_finance.Housing.Loan != null)
            {
                _finance.Housing.RepayMonth(long.MaxValue / 2);
            }

            Assert.That(Menu(MoneyTab.House).Rows.Select(r => r.Text), Does.Contain("대출 없어요"));
        }

        // 대출이 집값보다 커서 못 팔면 [팔기]가 꺼지고 까닭 줄이 있어요 (CanSell).
        [Test]
        public void HouseTabCannotSell()
        {
            Begin(8, 0);
            _finance.Housing.BuyHome(500_000_000, 600_000_000);

            MoneyMenuData data = Menu(MoneyTab.House);

            Assert.That(data.Rows.Single(r => r.Buttons.Count > 0).Buttons.Single().Enabled, Is.False);
            Assert.That(data.Rows.Select(r => r.Text), Does.Contain("받는 돈이 모자라서 못 팔아요"));
            Assert.That(data.Rows.Select(r => r.Text), Does.Not.Contain("팔아야 이사할 수 있어요"));
        }

        // 생활비 대출 줄 (결정 553): 대출 줄 뒤에 남은 빚·월 납입액과 [100만] [1,000만] [전부]가 붙어요.
        private MoneyRow LivingRow(MoneyActions actions = null)
        {
            return Menu(MoneyTab.House, actions).Rows.Single(r => r.Text.StartsWith("생활비 대출"));
        }

        [Test]
        public void LivingLoanRowShowsWhenOpen()
        {
            Begin(8, 20_000_000);
            _finance.BorrowLiving(5_000_000);

            MoneyRow row = LivingRow();

            Assert.That(row.Text, Is.EqualTo($"생활비 대출 남은 5,000,000원 · 월 {UiText.Number(_finance.LivingLoan.Due)}원"));
            Assert.That(row.Buttons.Select(b => b.Label), Is.EqualTo(new[] { "100만", "1,000만", "전부" }));
            Assert.That(row.Buttons.All(b => b.Enabled), Is.True);
        }

        [Test]
        public void LivingLoanRowFollowsHomeLoanRow()
        {
            Begin(8, 200_000_000);
            Assert.That(_finance.BuyHouse(), Is.True);
            _finance.BorrowLiving(5_000_000);

            string[] texts = Menu(MoneyTab.House).Rows.Select(r => r.Text).ToArray();

            int loan = System.Array.FindIndex(texts, t => t.StartsWith("대출 남은"));
            Assert.That(texts[loan + 1], Does.StartWith("생활비 대출 남은"));
        }

        [Test]
        public void NoRowWithoutLoan()
        {
            Begin(8, 20_000_000);
            Assert.That(Menu(MoneyTab.House).Rows.Select(r => r.Text), Has.None.StartWith("생활비 대출"));
            _finance.BorrowLiving(5_000_000);
            _finance.PayOffLivingLoan(5_000_000);
            Assert.That(Menu(MoneyTab.House).Rows.Select(r => r.Text), Has.None.StartWith("생활비 대출"));
        }

        // C6: 켜지는 조건은 가진 돈 >= min(버튼 금액, 남은 빚)이에요. 빚이 작으면 [100만]도 그 빚만큼만 갚아요.
        [Test]
        public void PayButtonsDisabledWhenShort()
        {
            Begin(8, 0);
            _finance.BorrowLiving(30_000_000); // 가진 돈 3,000만
            _school.AddMoney(-29_500_000);       // 가진 돈 50만, 빚 3,000만
            Assert.That(LivingRow().Buttons.Select(b => b.Enabled), Is.EqualTo(new[] { false, false, false }));

            _school.AddMoney(500_000);           // 100만 = 100만 버튼 금액
            Assert.That(LivingRow().Buttons.Select(b => b.Enabled), Is.EqualTo(new[] { true, false, false }));
        }

        [Test]
        public void SmallBalanceNeedsOnlyTheBalance()
        {
            Begin(8, 0);
            _finance.BorrowLiving(300_000); // 가진 돈 30만 = 남은 빚
            long paid = -1;

            MoneyRow row = LivingRow(new MoneyActions { PayLiving = amount => paid = amount });

            Assert.That(row.Buttons.Select(b => b.Enabled), Is.EqualTo(new[] { true, true, true }));
            row.Buttons[0].Click();
            Assert.That(paid, Is.EqualTo(300_000), "100만보다 빚이 적으면 빚만큼만 갚아요");
        }

        [Test]
        public void PayAllClosesLoan()
        {
            Begin(8, 20_000_000);
            _finance.BorrowLiving(5_000_000);
            long before = _school.Money;
            MoneyRow row = LivingRow(new MoneyActions { PayLiving = a => _finance.PayOffLivingLoan(a) });

            row.Buttons[2].Click();

            Assert.That(_finance.LivingLoan.IsOpen, Is.False);
            Assert.That(_school.Money, Is.EqualTo(before - 5_000_000));
        }

        [Test]
        public void SavingTabAt18HasNoJoin()
        {
            Begin(1, 5_000_000);

            MoneyMenuData data = Menu(MoneyTab.Saving);

            MoneyRow join = data.Rows.Single(r => r.Buttons.Count == 5);
            Assert.That(join.Buttons.All(b => !b.Enabled), Is.True);
            Assert.That(join.Text, Does.Contain("19세").And.EndWith("(2026년 기준)"));
        }

        // 청년미래적금의 나이·기간은 실제 제도 수치라 기준일을 붙여요. 기여금 비율은 게임이 고른 값이에요 (AC-11).
        [TestCase(1)]
        [TestCase(8)]
        [TestCase(20)]
        public void SavingJoinRowShowsBaseYear(int leaveYears)
        {
            Begin(leaveYears, 5_000_000);

            MoneyRow join = Menu(MoneyTab.Saving).Rows.Single(r => r.Buttons.Count == 5);

            // 19~34세면 기간 뒤에, 그 밖의 나이면 나이 뒤에 붙어요.
            Assert.That(join.Text, Does.Contain("(2026년 기준)").And.Not.Contain("% (2026년 기준)"));
        }

        [Test]
        public void SavingTabAt25CanJoin()
        {
            Begin(8, 5_000_000);
            var joined = new List<int>();

            MoneyMenuData data = Menu(MoneyTab.Saving, new MoneyActions { Join = joined.Add });

            MoneyRow join = data.Rows.Single(r => r.Buttons.Count == 5);
            Assert.That(join.Buttons.All(b => b.Enabled), Is.True);
            Assert.That(join.Buttons.Select(b => b.Label), Is.EqualTo(
                new[] { "월 10만", "월 20만", "월 30만", "월 40만", "월 50만" }));
            join.Buttons[2].Click();
            Assert.That(joined, Is.EqualTo(new[] { 300_000 }));
        }

        [Test]
        public void SavingTabWhileJoined()
        {
            Begin(8, 5_000_000);
            Assert.IsTrue(_finance.JoinSaving(300_000));
            for (int i = 0; i < 3; i++)
            {
                _finance.PassDay(0, 24, true);
            }

            int cancelled = 0;
            MoneyMenuData data = Menu(MoneyTab.Saving, new MoneyActions { Cancel = () => cancelled++ });

            MoneyRow row = data.Rows.Single(r => r.Text == "적금 3/36달 · 넣은 돈 900,000원");
            Assert.That(row.Buttons.Select(b => b.Label), Is.EqualTo(new[] { "해지" }));
            row.Buttons[0].Click();
            Assert.That(cancelled, Is.EqualTo(1));
            Assert.That(data.Rows.Any(r => r.Text.Contains("648,000")), Is.True, "만기 기여금");
        }

        [Test]
        public void SavingTabUsedCannotJoinAgain()
        {
            Begin(8, 5_000_000);
            Assert.IsTrue(_finance.JoinSaving(100_000));
            _finance.CancelSaving();

            MoneyRow join = Menu(MoneyTab.Saving).Rows.Single(r => r.Buttons.Count == 5);

            Assert.That(join.Buttons.All(b => !b.Enabled), Is.True);
        }

        [Test]
        public void SavingTabDepositRowShowsRate()
        {
            Begin(8, 5_000_000);
            Assert.IsTrue(_finance.PutDeposit(2_000_000));
            var put = new List<long>();
            var take = new List<long>();

            MoneyMenuData data = Menu(MoneyTab.Saving, new MoneyActions { Put = put.Add, Take = take.Add });

            Assert.That(data.Rows[0].Text, Is.EqualTo("예금 2,000,000원 · 연 3.0%"));
            data.Rows[0].Buttons[1].Click();
            data.Rows[1].Buttons[2].Click();
            Assert.That(put, Is.EqualTo(new[] { 1_000_000L }));
            Assert.That(take, Is.EqualTo(new[] { 2_000_000L }), "모두 빼기는 잔액 전부예요");
        }

        [Test]
        public void SavingTabDisablesWhatMoneyCannotCover()
        {
            Begin(8, 500_000);

            MoneyMenuData data = Menu(MoneyTab.Saving);

            Assert.That(data.Rows[0].Buttons.Select(b => b.Enabled), Is.EqualTo(new[] { true, false, false }));
            Assert.That(data.Rows[1].Buttons.All(b => !b.Enabled), Is.True, "예금이 없어요");
        }

        [Test]
        public void StockTabHasEightRows()
        {
            Begin(8, 50_000_000);
            Assert.AreEqual(30_000, _finance.BuyStock(0, 30_000));
            for (int i = 0; i < 12; i++)
            {
                _finance.Market.CloseMonth(new FakeRandom());
            }

            MoneyMenuData data = Menu(MoneyTab.Stock);

            Assert.That(data.Rows.Count, Is.EqualTo(8));
            Assert.That(data.Rows.Take(5).All(r => r.Buttons.Count == 2), Is.True);
            Assert.That(data.Rows.Take(5).Select(r => r.Text), Is.EqualTo(new[] { "IT", "반도체", "식품", "금융", "건설" }));
            Assert.That(data.Rows[0].Buttons[0].Label, Is.EqualTo("반짝랩스 10,500원 ▲5% · 3주"));
            Assert.That(data.Rows[0].Buttons[1].Label, Does.StartWith("구름다리소프트 10,500원 ▲5%"));
            Assert.That(data.Rows[0].Buttons[1].Label, Does.Not.Contain("주"), "안 가진 기업은 주 수가 없어요");
            Assert.That(data.Notice, Does.Contain(NoAdvice));
        }

        [Test]
        public void StockTabGraphHasOneBarPerMonthPlusStart()
        {
            Begin(8, 50_000_000);
            _finance.Market.CloseMonth(new FakeRandom());
            _finance.Market.CloseMonth(new FakeRandom());

            MoneyMenuData data = Menu(MoneyTab.Stock);

            long[] bars = data.Rows[5].Bars;
            Assert.That(bars.Length, Is.EqualTo(_finance.Market.Month + 1));
            Assert.That(bars[0], Is.EqualTo(10_000));
            Assert.That(bars[2], Is.EqualTo(_finance.Market.Price(0)));
            Assert.That(data.Rows.Where(r => r.Bars != null).Count(), Is.EqualTo(1));
            Assert.That(data.Rows[5].Text, Does.StartWith("반짝랩스 "));
        }

        [Test]
        public void SelectedStockMovesTheGraphRow()
        {
            Begin(8, 50_000_000);
            var picked = new List<int>();
            MoneyMenuData first = Menu(MoneyTab.Stock, new MoneyActions { Select = picked.Add });
            Assert.That(first.Rows[0].Buttons[0].Selected, Is.True, "처음엔 첫 기업이 골라져 있어요");

            first.Rows[3].Buttons[1].Click(); // 느티나무금융 (7번)

            Assert.That(picked, Is.EqualTo(new[] { 7 }));
            Assert.That(_presenter.SelectedStock, Is.EqualTo(0), "고르는 일은 컨트롤러가 Guarded 안에서 해요");
            _presenter.SelectedStock = 7;
            MoneyMenuData second = Menu(MoneyTab.Stock);
            Assert.That(second.Rows[5].Text, Does.StartWith("느티나무금융 "));
            Assert.That(second.Rows[3].Buttons[1].Selected, Is.True);
            Assert.That(second.Rows[0].Buttons[0].Selected, Is.False);
        }

        [Test]
        public void StockTradeRowEnablesWhatCanBeDone()
        {
            Begin(8, 500_000);
            var bought = new List<long>();
            var sold = new List<bool>();
            var actions = new MoneyActions { Buy = bought.Add, SellHalfOrAll = sold.Add };

            MoneyRow none = Menu(MoneyTab.Stock, actions).Rows[6];

            Assert.That(none.Buttons.Select(b => b.Label), Is.EqualTo(
                new[] { "10만 사기", "100만 사기", "1,000만 사기", "절반 팔기", "모두 팔기" }));
            Assert.That(none.Buttons.Select(b => b.Enabled), Is.EqualTo(new[] { true, true, true, false, false }),
                "가진 돈 50만이면 돈이 모자란 큰 금액도 살 수 있는 만큼은 사요");

            _finance.BuyStock(0, 100_000);
            MoneyRow held = Menu(MoneyTab.Stock, actions).Rows[6];
            Assert.That(held.Buttons.Select(b => b.Enabled), Is.EqualTo(new[] { true, true, true, true, true }));
            held.Buttons[1].Click();
            held.Buttons[3].Click();
            held.Buttons[4].Click();
            Assert.That(bought, Is.EqualTo(new[] { 1_000_000L }));
            Assert.That(sold, Is.EqualTo(new[] { false, true }));
        }

        [Test]
        public void StockBuyIsOffWhenNoShareIsAffordable()
        {
            Begin(8, 9_999);

            MoneyRow trade = Menu(MoneyTab.Stock).Rows[6];

            Assert.That(trade.Buttons.Take(3).All(b => !b.Enabled), Is.True);
        }

        [Test]
        public void HalfRoundsUp()
        {
            Assert.That(MoneyPresenter.HalfShares(1), Is.EqualTo(1));
            Assert.That(MoneyPresenter.HalfShares(3), Is.EqualTo(2));
            Assert.That(MoneyPresenter.HalfShares(10), Is.EqualTo(5));
        }

        [Test]
        public void NewspaperRowOffersAndShowsHint()
        {
            Begin(8, 5_000_000);
            var toggled = new List<bool>();
            var actions = new MoneyActions { Newspaper = toggled.Add };

            MoneyRow off = Menu(MoneyTab.Stock, actions).Rows[7];
            Assert.That(off.Text, Does.Contain("30,000원"));
            Assert.That(off.Text, Does.Not.Contain("항상 맞지는 않아요"));
            Assert.That(off.Buttons.Single().Label, Is.EqualTo("구독하기"));
            off.Buttons[0].Click();

            _finance.SetNewspaper(true);
            _finance.PassDay(0, 24, true); // 월급날에 신문값을 내요 (결정 424)
            MoneyRow on = Menu(MoneyTab.Stock, actions).Rows[7];
            Assert.That(on.Text, Is.EqualTo("전문가들은 내년 식품 업종을 밝게 보고 있어요. (항상 맞지는 않아요)"));
            Assert.That(on.Buttons.Single().Label, Is.EqualTo("구독 끊기"));
            on.Buttons[0].Click();
            Assert.That(toggled, Is.EqualTo(new[] { true, false }));
        }

        // 켜기만 해서는 힌트를 공짜로 볼 수 없어요. 월급날에 신문값을 낸 뒤부터 보여요 (결정 424).
        [Test]
        public void NewspaperHintWaitsForTheFirstPayday()
        {
            Begin(8, 5_000_000);
            _finance.SetNewspaper(true);

            MoneyRow waiting = Menu(MoneyTab.Stock).Rows[7];

            Assert.That(waiting.Text, Is.EqualTo("다음 월급날부터 신문이 와요"));
            Assert.That(waiting.Text, Does.Not.Contain("식품"));
            Assert.That(waiting.Buttons.Single().Label, Is.EqualTo("구독 끊기"));

            _finance.PassDay(0, 24, true);
            Assert.That(Menu(MoneyTab.Stock).Rows[7].Text, Does.Contain("식품 업종을 밝게"));
        }

        [Test]
        public void LotteryTabShowsLimitAndOdds()
        {
            Begin(3, 5_000_000);
            for (int i = 0; i < 3; i++)
            {
                Assert.IsTrue(_finance.BuyTicket());
            }

            int tickets = 0;
            MoneyMenuData data = Menu(MoneyTab.Lottery, new MoneyActions { Ticket = () => tickets++ });

            Assert.That(data.Rows[0].Text, Is.EqualTo("1장 10,000원 · 이번 달 3 / 5장"));
            Assert.That(data.Rows[0].Buttons.Select(b => b.Label), Is.EqualTo(new[] { "1장 사기" }));
            Assert.That(data.Rows[0].Buttons[0].Enabled, Is.True);
            data.Rows[0].Buttons[0].Click();
            Assert.That(tickets, Is.EqualTo(1));
            Assert.That(data.Rows.Count, Is.EqualTo(5));
            string[] odds = { "100만 분의 1", "5만 분의 1", "500분의 1", "10분의 1" };
            for (int i = 0; i < 4; i++)
            {
                Assert.That(data.Rows[i + 1].Text, Does.StartWith($"{i + 1}등 "));
                Assert.That(data.Rows[i + 1].Text, Does.Contain(odds[i]));
                Assert.That(data.Rows[i + 1].Buttons, Is.Empty);
            }

            Assert.That(data.Rows[1].Text, Does.Contain("1,000,000,000원"));
            Assert.That(data.Notice, Is.EqualTo(LottoNotice));
        }

        [Test]
        public void LotteryBuyIsOffAt19AndAtTheLimit()
        {
            Begin(2, 5_000_000); // 19세
            Assert.That(Menu(MoneyTab.Lottery).Rows[0].Buttons[0].Enabled, Is.False);
            Assert.That(Menu(MoneyTab.Lottery).Rows[0].Text, Does.Contain("20세부터"));

            Begin(3, 5_000_000); // 20세
            for (int i = 0; i < 5; i++)
            {
                Assert.IsTrue(_finance.BuyTicket());
            }

            MoneyRow limit = Menu(MoneyTab.Lottery).Rows[0];
            Assert.That(limit.Text, Does.Contain("5 / 5장"));
            Assert.That(limit.Buttons[0].Enabled, Is.False);
        }

        [Test]
        public void LotteryTabHasNoAutoBuy()
        {
            Begin(3, 5_000_000);

            MoneyMenuData data = Menu(MoneyTab.Lottery);

            Assert.That(data.Rows.SelectMany(r => r.Buttons).Count(), Is.EqualTo(1));
            Assert.That(data.Rows.Select(r => r.Text), Has.None.Contain("자동"));
        }

        [Test]
        public void EokKeepsOneDecimal()
        {
            Assert.That(UiText.Eok(141_000_000), Is.EqualTo("1.4억"));
            Assert.That(UiText.Eok(500_000_000), Is.EqualTo("5억"));
            Assert.That(UiText.Eok(1_999_999_999), Is.EqualTo("19.9억"));
            Assert.That(UiText.Eok(9_000_000), Is.EqualTo("0억"));
            Assert.That(UiText.Eok(0), Is.EqualTo("0억"));
            Assert.That(UiText.Eok(100_000_000_000L), Is.EqualTo("1,000억"));
        }

        [Test]
        public void ChangeShowsArrowAndPercent()
        {
            Assert.That(UiText.Change(10_500, 10_000), Is.EqualTo("▲5%"));
            Assert.That(UiText.Change(6_500, 10_000), Is.EqualTo("▼35%"));
            Assert.That(UiText.Change(10_000, 10_000), Is.EqualTo("0%"));
        }

        [Test]
        public void OneInTurnsOddsIntoWords()
        {
            Assert.That(UiText.OneIn(1e-6), Is.EqualTo("100만 분의 1"));
            Assert.That(UiText.OneIn(1.0 / 50000), Is.EqualTo("5만 분의 1"));
            Assert.That(UiText.OneIn(1.0 / 500), Is.EqualTo("500분의 1"));
            Assert.That(UiText.OneIn(0.1), Is.EqualTo("10분의 1"));
        }

        // 복권 추첨 글자 (M16): 꽝·3·4등만 돈 칩에 떠요. 1·2등은 카드라 글자가 없어요. 산 장이 없으면(null) 아무것도 안 떠요.
        [Test]
        public void LotteryFloatForMissAndLowRanks()
        {
            Assert.That(UiText.LotteryFloat(null), Is.Empty);
            Assert.That(UiText.LotteryFloat(new LotteryResult(2, 0, 0, new[] { 2, 0, 0, 0, 0 })), Is.EqualTo("복권 꽝"));
            Assert.That(UiText.LotteryFloat(new LotteryResult(5, 4, 20_000, new[] { 3, 0, 0, 0, 2 })),
                Is.EqualTo("복권 4등 +₩20,000"));
            Assert.That(UiText.LotteryFloat(new LotteryResult(1, 3, 500_000, new[] { 0, 0, 0, 1, 0 })),
                Is.EqualTo("복권 3등 +₩500,000"));
            Assert.That(UiText.LotteryFloat(new LotteryResult(1, 2, 20_000_000, new[] { 0, 0, 1, 0, 0 })), Is.Empty);
            Assert.That(UiText.LotteryFloat(new LotteryResult(1, 1, 1_000_000_000, new[] { 0, 1, 0, 0, 0 })), Is.Empty);
        }

        // 취준 해 메뉴(Restricted)는 탭마다 빼기·팔기·갚기·기업 고르기만 켜고 나머지는 꺼요. 평소 메뉴는 그대로예요 (결정 550).
        [Test]
        public void RestrictedMenuEnablesOnlyTakeSellPay()
        {
            Begin(8, 300_000_000);
            _finance.BorrowLiving(6_000_000);
            _finance.PutDeposit(5_000_000);
            Assert.That(_finance.BuyStock(0, 10_000_000), Is.GreaterThan(0));
            string[] normal = AllEnabled();
            _presenter.Restricted = true;
            string[] enabled = AllEnabled();
            Assert.That(normal, Does.Contain("10만 넣기").And.Contain("1장 사기").And.Contain("구독하기").And.Contain("사기"));
            var allowed = new[] { "10만 빼기", "100만 빼기", "모두 빼기", "절반 팔기", "모두 팔기", "100만", "1,000만", "전부" };
            Assert.That(enabled, Is.EquivalentTo(allowed.Concat(enabled.Where(l => l.Contains("원 ")))), "기업 버튼은 켜요");
            Assert.That(enabled.Count(l => l.Contains("원 ")), Is.EqualTo(FinanceRules.StockCount));
            _presenter.Restricted = false;
            Assert.That(AllEnabled(), Is.EqualTo(normal));
        }

        private string[] AllEnabled()
        {
            var tabs = new[] { MoneyTab.House, MoneyTab.Saving, MoneyTab.Stock, MoneyTab.Lottery };
            return tabs.SelectMany(t => Menu(t).Rows).SelectMany(r => r.Buttons).Where(b => b.Enabled)
                .Select(b => b.Label).ToArray();
        }
    }
}
