using System.Collections.Generic;
using System;
using NthLife.DataModels;
using NthLife.Life;
using UnityEngine;

namespace NthLife.UI
{
    /// <summary>
    /// [돈] 메뉴와 돈 소식을 직장 마을에 이어요 (구현계획_돈메뉴 Task 6, 결정 140·141·143·354·370). 직장을 시작하면 돈 세션이
    /// 생기고, HUD 돈 칩을 누르면 메뉴가 열려요. 소식 카드가 떠 있는 동안은 날짜가 흐르지 않고, 메뉴를 보는 동안은 흘러요 (E-10).
    /// 소식(폭락·적금 만기·복권 1·2등)은 카드로 한 장씩 차례로 떠요. 돈 메뉴 버튼은 모두 Guarded로 한 번만 처리해요.
    /// </summary>
    public sealed partial class PrototypeGameController
    {
        [SerializeField] private MoneyMenuView _moneyMenu; // [돈] 메뉴 (구현계획_돈메뉴 Task 5)

        private FinanceSession _finance;
        private MoneyPresenter _moneyPresenter;
        private MoneyTab _moneyTab = MoneyTab.Saving; // 마지막으로 연 탭이에요
        private long _lotteryPrize; // 가장 최근 1·2등 추첨의 상금 합계 (당첨 카드가 보여 줘요)
        private string _lotteryFloat; // 마을이 안 보여서 못 띄운 꽝·3·4등 돈 칩 글자 (다음 ShowDay에 띄워요)

        private void SubscribeMoney()
        {
            _grade.MoneyPressed += () => Guarded(() => OpenMoneyMenu(_moneyTab));
            _moneyMenu.TabPicked += tab => Guarded(() => OpenMoneyMenu(tab));
            _moneyMenu.Closed += () => Guarded(CloseMoneyMenu);
        }

        // [첫 출근하기]: 이 판의 돈 세션을 만들어요. 난수는 직장 사건과 따로 세션의 것을 써요 (M19).
        private void BeginFinance() => AttachFinance(new FinanceSession(_session, _random));

        // 돈 세션을 직장에 이어요: 결산 카드에 돈 줄을 더하고, 올해 소문을 잡고, 돈 칩을 눌리게 해요 (M10·M18, 결정 370).
        // 직장 사건 일정(PlanYear)을 먼저 뽑은 뒤에 불러요. 재입사 때도 불러요.
        private void AttachFinance(FinanceSession finance)
        {
            LinkFinance(finance);
            ScheduleRumor();
            RefreshMoneyChip();
        }

        // 돈 칩과 [돈] 메뉴가 열리는 때: 직장·장사·노후이거나, 취준 해인데 생활비 대출이나 가게 빚이 남았을 때예요
        // (결정 549·694, C5).
        // 취준 해 값은 Task 5의 JobSeekingYear를 그대로 써요.
        private bool MoneyOpen => _finance != null
            && (Employed != null || ShopRunning || Retired
                || (JobSeekingYear && (_finance.LivingLoan.IsOpen || ShopOwedNow > 0)));

        private void RefreshMoneyChip() => _grade.Hud.SetMoneyButton(MoneyOpen);

        private void LinkFinance(FinanceSession finance)
        {
            _finance = finance;
            _moneyPresenter = new MoneyPresenter(_session, finance, () => Owed);
            _presenter.SetFinance(finance);
            _workPresenter?.SetFinance(finance);
        }

        // 이어 하기: 되살린 돈 세션을 이어요 (구현계획_저장 S14). 소문은 사건 섹션이 이미 되살려서 다시 잡지 않아요(두 번 뜨지 않게).
        // 돈 칩은 저장하지 않고 MoneyOpen이면 켜요. 당첨 카드 상금과 못 띄운 복권 글자는 저장 칸에서 읽어요 (Task 4b).
        private void AttachSavedFinance(FinanceSession finance, FinanceSaveData data)
        {
            if (_work == null && (_shop == null || _shop.State == ShopState.NotOpened))
            {
                throw new InvalidOperationException("직장도 가게도 없는데 돈 세션이 저장되어 있어요.");
            }

            if (data.lottery_prize < 0)
            {
                throw new ArgumentException("복권 상금이 음수예요.", nameof(data));
            }

            LinkFinance(finance);
            _lotteryPrize = data.lottery_prize;
            _lotteryFloat = string.IsNullOrEmpty(data.lottery_float) ? null : data.lottery_float;
            RefreshMoneyChip();
        }

        // 새 판·새 직장에서 돈 세션을 비우고 돈 칩을 눌리지 않게 해요 (직장 단계에서만 눌려요, 결정 370).
        private void ClearFinance()
        {
            _finance = null;
            _moneyPresenter = null;
            _presenter.SetFinance(null);
            _moneyTab = MoneyTab.Saving;
            _lotteryPrize = 0;
            _lotteryFloat = null;
            RefreshMoneyChip(); // _finance가 없어서 꺼져요
        }

        // 재입사하면 돈 칩을 다시 켜고 새 해 소문을 잡아요.
        private void ResumeFinance()
        {
            if (_finance == null)
            {
                return;
            }

            _work.Events.Cancel(WorkEventKind.StockRumor);
            ScheduleRumor();
            RefreshMoneyChip();
        }

        // 올해 시장 계획의 소문 날에 소문 사건을 잡아요. 폭락 해는 날이 -1이라 잡히지 않아요 (M10, 결정 143).
        // WorkEvents.PlanYear가 앞 해 사건을 비우므로, 해마다 PlanYear 뒤에 불러요.
        private void ScheduleRumor() => Employed?.Events.Schedule(WorkEventKind.StockRumor, _finance.Market.RumorDay);

        // 연말 결산 확인 앞: 이번 해 실적·회사를 읽어 둬요 (Settle이 실적을 새 해로 바꿔요). 못 뜬 소문은 해가 끝날 때 버려졌어요.
        private (string company, int performance) BeforeWorkSettle() => (_work.CompanyName, _work.Performance);

        // 연말 결산 확인 뒤: 올해 투자·예금을 확정하고 다음 해 소문을 잡아요.
        // 사직이면 생활비 대출이 없을 때 돈 칩을 꺼요 (결정 549).
        private void AfterWorkSettle(string company, int performance, YearEndReport report)
        {
            if (_finance == null)
            {
                return;
            }

            _finance.StudentLoanSettled(report); // 학자금을 덜 갚으면 신용이 내려가요 (결정 458)
            _finance.Settle(company, performance);
            _finance.YearEndHobby(); // 비혼이면 해마다 취미 덤 (결정 474)
            if (report.Resigned)
            {
                RefreshMoneyChip();
                return;
            }

            ScheduleRumor();
        }

        // 돈 칩이나 소문 카드, 노후 카드가 [돈] 메뉴를 열어요. MoneyOpen이 아니거나(이미 열려 있으면 빼고)
        // 마을이 안 보이거나 다른 팝업이 떠 있으면 열지 않아요.
        // 이미 열려 있으면 탭만 바꿔요.
        private void OpenMoneyMenu(MoneyTab tab)
        {
            bool open = _moneyMenu.gameObject.activeSelf;
            if (_finance == null || (!MoneyOpen && !open) || _touring || !_grade.gameObject.activeSelf
                || (PopupOpen() && !open))
            {
                return;
            }

            _moneyTab = tab;
            RefreshMoneyMenu();
            _moneyMenu.Show();
        }

        // 메뉴를 닫아요. 메뉴에서 옮긴 돈(예금·적금·주식·복권·신문)을 바로 저장해요 (S3 ③).
        private void CloseMoneyMenu()
        {
            _moneyMenu.Hide();
            RefreshMoneyChip(); // 취준 해에 대출을 다 갚았으면 메뉴를 닫을 때 칩이 꺼져요 (C5)
            _dayPassed = true; // 닫으면 마을 게이지·돈을 다시 보여 줘요
            SaveLifeIfAllowed();
        }

        private void RefreshMoneyMenu()
        {
            _moneyPresenter.Restricted = JobSeekingYear; // 취준 해 메뉴는 빼기·팔기·갚기만 켜요 (결정 550)
            _moneyPresenter.ShopOwed = ShopOwedNow;
            _moneyMenu.Bind(_moneyPresenter.Menu(_moneyTab, NewMoneyActions()));
        }

        // 메뉴 버튼이 부르는 일들이에요. 모두 Guarded라 빨리 두 번 눌러도 한 번만 처리해요.
        private MoneyActions NewMoneyActions()
        {
            return new MoneyActions
            {
                Put = amount => Guarded(() => OnMoneyPut(amount)),
                Take = amount => Guarded(() => OnMoneyTake(amount)),
                Join = monthly => Guarded(() => OnMoneyJoin(monthly)),
                Cancel = () => Guarded(OnMoneyCancel),
                Select = stock => Guarded(() => OnMoneySelect(stock)),
                Buy = budget => Guarded(() => ConfirmBuy(budget)),
                SellHalfOrAll = all => Guarded(() => ConfirmSell(all)),
                Newspaper = on => Guarded(() => OnMoneyNewspaper(on)),
                Ticket = () => Guarded(OnMoneyTicket),
                Move = stage => Guarded(() => OnHouseMove(stage)),
                BuyHouse = () => Guarded(OnHouseBuy),
                SellHouse = () => Guarded(OnHouseSell),
                BuyFurniture = item => Guarded(() => OnFurnitureBuy(item)),
                PayLiving = amount => Guarded(() => OnMoneyPayLiving(amount)),
                PayShop = amount => Guarded(() => OnMoneyPayShop(amount)),
            };
        }

        // 기업 버튼: 고른 기업을 바꾸고 메뉴를 새로 그려요. Guarded 안이라 안 처리된 누름은 고른 기업도 안 바꿔요.
        private void OnMoneySelect(int stock)
        {
            _moneyPresenter.SelectedStock = stock;
            RefreshMoneyMenu();
        }

        private void OnMoneyPut(long amount) => AfterMoneyAction(_finance.PutDeposit(amount));

        private void OnMoneyTake(long amount) => AfterCashIn(_finance.TakeDeposit(amount));

        // 적금은 달마다 나가는 돈이라 한 번 더 물어요 (게시판 57).
        private void OnMoneyJoin(int monthly) => ShowConfirm("적금", $"다달이 {UiText.Number(monthly)}원씩 넣을까요?",
            "가입하기", () => AfterMoneyAction(_finance.JoinSaving(monthly)));

        // 주식 사고팔기도 한 번 더 물어요. 메뉴를 보는 동안 흐르던 시간이 이 카드에서는 멈춰요 (결정 586, E-10).
        private void ConfirmBuy(long budget) => ShowConfirm("주식",
            $"{SelectedStockName} 주식을 {UiText.Won(budget)}어치 살까요?", "사기", () => OnMoneyBuy(budget));

        private void ConfirmSell(bool all) => ShowConfirm("주식",
            $"{SelectedStockName} 주식을 {(all ? "모두" : "절반")} 팔까요?", "팔기", () => OnMoneySell(all));

        private string SelectedStockName => _finance.Market.Stocks[_moneyPresenter.SelectedStock].Name;

        private bool _confirming; // 지금 카드가 확인 카드예요. 접어도 잃는 것이 없어요

        private void ShowConfirm(string title, string message, string label, Action confirm, Action back = null)
        {
            ShowCard(new WorkCardData
            {
                Title = title, Message = message,
                Buttons = new List<CardButton>
                {
                    WorkEventPresenter.Button(label, () => Guarded(() => CloseConfirm(confirm))),
                },
                Footer = "돌아가기", FooterTap = () => Guarded(() => CloseConfirm(back)),
            });
            _confirming = true;
        }

        private void CloseConfirm(Action then)
        {
            _confirming = false;
            _workCard.Hide();
            then?.Invoke();
        }

        // 고르는 중이라 시간이 멈춘 것(핸드폰, 확인 카드)을 접어요.
        private void DropChoices()
        {
            ClosePhone();
            if (_confirming)
            {
                CloseConfirm(null);
            }
        }

        private void OnMoneyCancel() => AfterCashIn(_finance.CancelSaving() > 0);

        private void OnMoneyBuy(long budget) =>
            AfterMoneyAction(_finance.BuyStock(_moneyPresenter.SelectedStock, budget) > 0);

        // 절반 팔기는 가진 수의 절반을 올려서 팔고, 모두 팔기는 전부 팔아요.
        private void OnMoneySell(bool all)
        {
            int stock = _moneyPresenter.SelectedStock;
            int shares = _finance.Market.Shares(stock);
            int count = all ? shares : MoneyPresenter.HalfShares(shares);
            AfterCashIn(shares > 0 && _finance.SellStock(stock, count) > 0);
        }

        private void OnMoneyNewspaper(bool on)
        {
            _finance.SetNewspaper(on);
            AfterMoneyAction(true);
        }

        // [집] 탭의 생활비 대출 먼저 갚기 (결정 553): 월 납입액은 그대로고 대출이 일찍 끝나요.
        private void OnMoneyPayLiving(long amount) => AfterMoneyAction(_finance.PayOffLivingLoan(amount) > 0);

        private void OnMoneyTicket() => AfterMoneyAction(_finance.BuyTicket());

        // 예금·적금·주식·보증금을 돈으로 바꾼 뒤예요.
        private void AfterCashIn(bool changed) => AfterMoneyAction(changed);

        // 돈이 움직였으면 HUD 돈 칩과 메뉴를 새로 그려요. 안 됐으면 메뉴만 그대로 둬요 (버튼이 꺼져 있어야 해서 누를 일이 없어요).
        private void AfterMoneyAction(bool changed)
        {
            if (changed)
            {
                RefreshHud();
                CheckMoneyAchievements(); // 첫 주식 매수
            }

            RefreshMoneyMenu();
        }

        // 마을 게이지·돈 칩만 새로 그려요 (하루가 지났을 때의 ShowDay와 같아요. 해 끝 코인은 건드리지 않아요).
        private void RefreshHud()
        {
            _dayPassed = false;
            _grade.Bind(_presenter.Grade(false));
            _grade.Map.SetAffordable(_loop, Employed);
        }

        // 월말 추첨 결과. 꽝·3·4등은 돈 칩에 글자만 띄우고, 1·2등은 소식 줄의 당첨 카드가 떠요 (M16). 안 샀으면 null이에요.
        // 칸의 마지막 날 월말이면 곧 결산·결과 화면이 돈 칩 글자를 지우니, 마을이 보일 때까지 기다렸다가 ShowDay가 띄워요.
        private void ShowLotteryResult(LotteryResult result)
        {
            if (result == null)
            {
                return;
            }

            if (result.BestRank == 1 || result.BestRank == 2)
            {
                _lotteryPrize = result.Prize;
                return;
            }

            string text = UiText.LotteryFloat(result);
            if (text.Length > 0)
            {
                _lotteryFloat = text;
                ShowLotteryFloat();
            }
        }

        // 기다리던 추첨 글자를 마을이 보일 때 띄워요 (없으면 아무것도 안 해요).
        private void ShowLotteryFloat()
        {
            if (_lotteryFloat != null && TownOpen() && !_grade.Hud.MoneyFloatBusy)
            {
                _grade.Hud.FloatMoney(_lotteryFloat);
                _lotteryFloat = null;
            }
        }

        // 돈 소식·글자를 띄워도 되는지: 마을이 보이고 팝업이 없고 칸이 진행 중이에요. 칸의 마지막 날이거나 칸이 끝난 사이면(곧 결산
        // 화면이 마을을 덮어요) 아니에요. jobSeeking이면 직장이 없는 취준 해도 돼요 (빚으로 끝난 마무리 화면용, 결정 548).
        private bool TownOpen(bool jobSeeking = false)
        {
            return (Employed != null || ShopRunning || jobSeeking) && _finance != null && _loop != null
                && _grade.gameObject.activeSelf
                && !PopupOpen() // [돈] 메뉴를 보는 동안 시간은 흘러도 소식은 기다려요
                && _loop.Slot != null && _loop.DayIndex < _loop.DaysInSlot;
        }

        // 쌓인 돈 소식을 하나 꺼내 카드로 띄워요. 카드를 닫으면 다음 소식이 이어서 떠요. 다른 팝업이 떠 있거나 마을이 안 보이거나
        // 칸의 마지막 날이거나 칸이 끝난 사이면(곧 결산 화면이 마을을 덮어요) 꺼내지 않고 기다렸다가 ShowDay가 다시 불러요.
        private void ShowFinanceNews()
        {
            if (!TownOpen())
            {
                return;
            }

            WorkCardData card = NewsCard(_finance.TakeNews());
            if (card == null)
            {
                ShowFamilyFloats(); // 주식 없는 폭락 한 줄
                return;
            }

            RefreshHud(); // 당첨금·만기금이 이미 들어와 있으니 돈 칩을 먼저 맞춰요
            ShowCard(card);
        }

        private WorkCardData NewsCard(FinanceNews news)
        {
            if (news == FinanceNews.Crash && !_finance.HasStocks())
            {
                // 고를 것이 없어 카드 대신 글자예요 (게시판 80). 머리 위 글자는 업적 소식에 덮여서 돈 칩 대기 줄에 넣어요.
                _familyFloats.Enqueue("폭락장이에요 · 가진 주식은 없어요");
                return NewsCard(_finance.TakeNews());
            }

            Action close = () => Guarded(CloseNewsCard);
            return news switch
            {
                FinanceNews.Crash => WorkEventPresenter.Crash(close, () => Guarded(OnCrashSold)),
                FinanceNews.SavingMatured => WorkEventPresenter.SavingMatured(_finance.LastPayout, close),
                FinanceNews.LotteryFirst => WorkEventPresenter.LotteryWin(1, _lotteryPrize, close),
                FinanceNews.LotterySecond => WorkEventPresenter.LotteryWin(2, _lotteryPrize, close),
                _ => null,
            };
        }

        // 소식 카드를 닫고 다음 소식을 이어서 띄워요. 칸 사이에 띄운 소식(엔딩 카드 앞)이면 NextSlot이 이어 가요.
        private void CloseNewsCard()
        {
            CloseWorkCard();
            if (_loop.Slot == null)
            {
                NextSlot();
                return;
            }

            ShowFinanceNews();
        }

        // 폭락장 [팔기]: 가진 주식을 모두 팔아요 (M9).
        private void OnCrashSold()
        {
            _finance.SellAllStocks();
            CloseNewsCard();
        }

        // 급등 소문 카드 (M10): 소문이 도는 기업 이름을 알려 줘요. 폭락 해에는 소문이 없어서 아무것도 안 띄워요.
        private void ShowRumorCard()
        {
            int stock = _finance?.Market.RumorStock ?? -1;
            if (stock < 0)
            {
                return;
            }

            string name = _finance.Market.Stocks[stock].Name;
            ShowCard(WorkEventPresenter.Rumor(
                name, () => Guarded(() => OnRumorGo(stock)), () => Guarded(CloseWorkCard)));
        }

        // [사러 가기]: 카드를 닫고 [돈] 메뉴의 주식 탭을 그 기업으로 열어요.
        private void OnRumorGo(int stock)
        {
            _moneyPresenter.SelectedStock = stock;
            CloseWorkCard();
            OpenMoneyMenu(MoneyTab.Stock);
        }
    }
}
