using System;
using NthLife.Characters;
using NthLife.Core;
using NthLife.DataModels;
using NthLife.Life;

namespace NthLife.UI
{
    // 자영업 (게시판 13, 결정 655). 월급·승진·퇴직금이 없어서 직장 세션을 쓰지 않고 가게 세션으로 흘러요. 돈 세션은 직장과
    // 같은 것을 쓰고, 가게를 접고 취업해도 이어 써요.
    public sealed partial class PrototypeGameController
    {
        private ShopSession _shop;
        private IRandom _shopRandom; // 가게 전용 무작위예요 (다른 흐름의 굴림을 바꾸지 않아요). 테스트가 먼저 넣으면 그것이에요
        private long _offlineShop; // 꺼 둔 진행에서 가게로 늘거나 준 돈 (끝에 요약 줄 하나로 보여요)
        private long _shopChange; // 마지막 가게 월급날에 늘거나 준 돈 (떠오르는 글자)
        private long _shopDebtBefore; // 그 월급날 전의 가게 빚
        private long _offlineDebt; // 꺼 둔 진행을 시작할 때의 가게 빚
        private long _offlineReserve; // 꺼 둔 진행에서 가게 때문에 깬 예금·주식 합계
        private ShopMonth? _heldShop; // 아직 글자를 못 띄운 가게 월급날이에요. 저장하지 않아요

        private bool ShopOwner => ShopFlow.Owns(_shop);

        private bool ShopRunning => _shop != null && _shop.IsRunning;

        private bool ShopRetired => _shop != null && _shop.State == ShopState.Retired;

        // 장사 중이 아닐 때 갚아야 하는 창업 대출과 가게 빚이에요 (결정 694, R3). 장사 중에는 월급날에 저절로 갚아요.
        private long ShopOwedNow => _shop != null && _shop.State != ShopState.Open ? _shop.Liabilities : 0;

        // 학자금에 가게가 남긴 빚(창업 대출과 가게 빚)을 더한 빚이에요. 순자산에서 빼요.
        private long Owed => StudentLoan + (_shop?.Liabilities ?? 0);

        // 가게 세션을 만들어요. 학자금은 직장 장부를, 직장에 다닌 적 없으면 대학 장부를 이어 써요 (저장도 같은 장부예요).
        // 다시 열면 앞 가게를 갈아 끼워서 처음부터예요 (결정 695).
        private ShopSession NewShop()
        {
            _shopRandom = _shopRandom ?? new SystemRandom(System.Environment.TickCount + 7);
            _shopEventRandom = _shopEventRandom ?? new SystemRandom(System.Environment.TickCount + 11);
            _shop = new ShopSession(
                _session, _work?.Loan ?? _university.Loan, _shopRandom, () => _finance, _shopEventRandom);
            _shop.ReserveUsed += NoteReserveUsed;
            _presenter.SetShop(_shop);
            return _shop;
        }

        // 새 판마다 가게를 비워요.
        private void ClearShop()
        {
            _shop?.Detach();
            _shop = null;
            _heldShop = null;
            _presenter.SetShop(null);
        }

        // 자영업 취준 해가 끝났어요: 지원 시즌 대신 가게를 골라요.
        private void ShowShopPick() => ShowShopCard(ShopPresenter.Pick(
            _session.Money, kind => Guarded(() => ShowShopSpot(kind)), () => Guarded(OnShopPassed)));

        // 종류를 고르면 자리를 물어요 (결정 701, R7). 아직 아무것도 안 바꿔서, 끄고 켜면 종류부터 다시 골라요.
        private void ShowShopSpot(ShopKind kind) => ShowShopCard(ShopPresenter.Spot(
            spot => Guarded(() => OnShopPicked(kind, spot)), () => Guarded(ShowShopPick)));

        private void ShowShopCard(WorkCardData card)
        {
            ShowOnly(_grade);
            RefreshHud();
            ShowCard(card);
        }

        // 가게를 열면 첫 일이라 돈 세션을 시작하고 대학 연애를 이어받아요. 첫 입사처럼 "독립할까요?" 카드도 떠요. 첫 취업
        // 코인은 없어요 (93차 결정 689).
        private void OnShopPicked(ShopKind kind, ShopSpot spot)
        {
            _job.OpenShop();
            NewShop().Open(kind, spot);
            if (_finance == null)
            {
                BeginFinance();
                TakeOverUniversityLove();
            }

            CloseShopCard();
            ShowMoveCardIfDue();
        }

        private void OnShopPassed()
        {
            _job.PassShop();
            if (_work != null && _work.RetireIfDue()) // 가게를 안 열면 취준 해를 보낸 사직자예요 (결정 491, R4)
            {
                SettleCrisisNow();
            }

            CloseShopCard();
        }

        // 카드를 닫고(저장해요) 다음 화면이나 다음 칸으로 가요.
        private void CloseShopCard()
        {
            CloseWorkCard();
            RefreshMoneyChip();
            RefreshTown();
            NextSlot();
        }

        // 칸을 시작하기 전에 가게 쪽 화면이 있으면 띄우고 true예요 (직장의 ShowLifeStep·ShowWorkStep 몫).
        private bool ShowShopStep()
        {
            Action show = ShopFlow.BeforeSlot(_shop, EndingDue) switch
            {
                ShopStep.Inbox => ShowShopInbox,
                ShopStep.YearEnd => ShowShopYearEnd,
                ShopStep.Ending => ShowEnding,
                ShopStep.OldAge => ShowOldAge,
                ShopStep.LossCard => ShowShopLossCard,
                _ => null,
            };
            show?.Invoke();
            return show != null;
        }

        // 병역 전 주인의 결산에는 [입대하기]가 있고, 다음 해 나이가 28세 이상이면 [확인]이 없어요 (결정 697). 100세 결산은
        // 가게를 넘기고 끝이라 [입대하기]가 없어요.
        private void ShowShopYearEnd()
        {
            bool serve = _shop.State == ShopState.Open && _job.NeedsMilitary && _session.Age < RetirementRules.EndAge;
            bool must = serve && _session.Age >= ShopRules.EnlistAge; // 해가 끝난 뒤라 지금 나이가 다음 해 나이예요
            ShowShopCard(ShopPresenter.YearEnd(_shop, percent => Guarded(() => OnShopRepayPicked(percent)),
                must ? null : (Action)(() => Guarded(OnShopYearConfirmed)),
                serve ? () => Guarded(OnShopEnlisted) : (Action)null));
        }

        private void OnShopRepayPicked(int percent)
        {
            _shop.SetRepayPercent(percent);
            SaveLifeIfAllowed();
            ShowShopYearEnd();
        }

        private void ShowShopLossCard() =>
            ShowShopCard(ShopPresenter.Loss(_shop, () => Guarded(OnShopPushedOn), () => Guarded(OnShopClosed)));

        private void OnShopYearConfirmed()
        {
            SettleShopYear();
            CloseShopCard();
        }

        // [입대하기]: 결산을 마치고 병역 한 해를 보내요. 끝나면 가게로 돌아와요 (결정 697·698).
        private void OnShopEnlisted()
        {
            SettleShopYear();
            CloseWorkCard();
            RefreshMoneyChip();
            StartSpan(_job.StartMilitary(), LeaveKind.Military, SpanEnd.Shop);
        }

        // 가게의 결산이에요: 학자금·돈 세션을 직장 결산처럼 넘겨요. 접은 해였으면 진로를 다시 골라요.
        private void SettleShopYear()
        {
            int stage = _shop.Books.Stage;
            ShopYearReport report = _shop.Settle();
            _finance.StudentLoanSettled(report.Student);
            _finance.Settle(string.Empty, 0);
            _finance.YearEndHobby();
            if (_shop.Books.Stage > stage) // 단골집은 값이 없어서 단계로 봐요 (결정 704)
            {
                _familyFloats.Enqueue(ShopPresenter.ExpandLine(_shop.Books, report.StageCost)); // 돈 칩 소식 줄이에요
            }

            FollowShopExit();
        }

        // 병역 중에 빚으로 닫힌 가게는 전역하는 날 떠나요 (결정 698). 전역 카드 뒤로 미루면 꺼 둔 진행이 닫힌 가게를 저장해요.
        private void LeaveShopClosedInService()
        {
            if (_shop != null && _shop.State == ShopState.Closed)
            {
                _shop.LeaveAtYearEnd();
                FollowShopExit();
            }
        }

        // 가게가 끝났으면 진로를 다시 고르거나 노후예요.
        private void FollowShopExit()
        {
            if (_shop.State == ShopState.Left)
            {
                _job.LeaveShop();
            }
            else if (_shop.State == ShopState.Retired)
            {
                SettleCrisisNow();
            }

            CheckWorkAchievements();
        }

        private void OnShopPushedOn()
        {
            _shop.KeepOpen();
            CloseShopCard();
        }

        private void OnShopClosed()
        {
            _shop.Close();
            if (_session.IsYearComplete && !_shop.YearEndPending)
            {
                _shop.LeaveAtYearEnd(); // 결산 바로 뒤라 접은 해의 남은 달이 없어요
                FollowShopExit();
            }

            CloseShopCard();
        }

        // [가게 빚 갚기] (결정 672, 93차 676). 은퇴한 뒤에는 저절로 갚지 않아요.
        private void OnMoneyPayShop(long amount) => AfterMoneyAction(_shop.PayDebts(amount) > 0);

        // 재직 중이 아닌 날이에요: 장사 중이면 가게 월급날, 아니면 취준 해예요 (가게를 접은 뒤에는 남은 창업 대출도 갚아요).
        private void PassFreeDay(int dayInSlot)
        {
            int slotInYear = _session.SlotsDone % _rules.slots_per_year;
            ShopMonth? month = PassShopMonth(slotInYear, dayInSlot);
            if (ShopRunning)
            {
                PassShopOwnerDay(slotInYear, dayInSlot, month);
                PassEventDay(slotInYear, dayInSlot); // 월급날(폐업 판정) 뒤예요. 접은 가게에는 사건이 없어요
                return;
            }

            PassJobSeekingDay(dayInSlot);
            SettleShopDebt(month);
        }

        // 장사·생활비·창업 대출 뒤에 돈 세션이 지나고, 남은 돈으로 가게 빚을 갚아요. 대출 카드로 멈추면 카드 답 뒤에 갚아요.
        private void PassShopOwnerDay(int slotInYear, int dayInSlot, ShopMonth? month)
        {
            _heldPay = 0;
            _heldShop = month;
            if (HoldPayday(month.HasValue))
            {
                return;
            }

            PassFinanceDay(slotInYear, dayInSlot, 0, month.HasValue);
            SettleShopDebt(month);
            ShowShopPay();
        }

        // 가게 월급날 글자예요. 대출 카드로 멈췄으면 카드 답 뒤에 떠요.
        private void ShowShopPay()
        {
            if (_heldShop.HasValue)
            {
                string text = ShopPresenter.PayText(_shopChange, _shop.Debt - _shopDebtBefore, PayFloatText(0));
                if (text.Length > 0)
                {
                    _grade.Hud.FloatMoney(text);
                }

                _heldShop = null;
            }
        }

        // 병역 중인 가게의 하루예요: 월급날 셈(몫·창업 대출·가게 빚)만 해요 (Ruling R5). 화면과 꺼 둔 진행이 같은 기간을 흘려서
        // 길이 하나예요. 장사 중이 아닌 가게(접고 떠난 뒤)는 다른 기간처럼 쉬어요.
        private void PassShopServiceDay(int dayInSpan)
        {
            if (!ShopRunning)
            {
                return;
            }

            StartShopMonth(GameCalendar.DateOfYear(dayInSpan).day);
            long before = _session.Money;
            ShopMonth? month = _shop.PassServiceDay(dayInSpan);
            CountShopPay(before);
            SettleShopDebt(month);
            ShowServicePay(month);
        }

        // 병역 중 월급날 글자는 가게 돈만이에요 (돈 세션은 쉬어요). 꺼 둔 동안은 요약 줄 하나예요.
        private void ShowServicePay(ShopMonth? month)
        {
            if (!month.HasValue || _offlineRunning)
            {
                return;
            }

            string text = ShopPresenter.ChangeLine(_shopChange, _shop.Debt - _shopDebtBefore);
            if (text.Length > 0)
            {
                _grade.Hud.FloatMoney(text);
            }
        }

        // 새 월급날부터 늘거나 준 돈을 다시 세요.
        private void StartShopMonth(int day)
        {
            if (day == WorkRules.PayDay)
            {
                _shopChange = 0;
                _shopDebtBefore = _shop?.Debt ?? 0;
            }
        }

        private ShopMonth? PassShopMonth(int slotInYear, int dayInSlot)
        {
            StartShopMonth(GameCalendar.Date(slotInYear, dayInSlot).day);
            long before = _session.Money;
            ShopMonth? month = _shop?.PassDay(slotInYear, dayInSlot);
            CountShopPay(before);
            return month;
        }

        // 장사하며 가게 월급날에 움직인 돈은 직장 월급처럼 칸 끝 글자에서 빼요 (결정 411). 월급날 글자와 꺼 둔 요약도 이 돈이에요.
        private void CountShopPay(long before)
        {
            if (!ShopRunning)
            {
                return;
            }

            long change = _session.Money - before;
            _presenter.AddShopPay(change);
            _shopChange += change;
            if (_offlineRunning)
            {
                _offlineShop += change;
            }
        }

        private void SettleShopDebt(ShopMonth? month)
        {
            if (month.HasValue && !_loop.Held)
            {
                long before = _session.Money;
                _shop.SettleDebt();
                CountShopPay(before);
                RefreshMoneyChip(); // 빚을 다 갚으면 취준 해의 돈 칩이 꺼져요 (C5)
                RefreshOpenMoneyMenu(); // 예금·주식을 깼을 수 있어요
            }
        }

        // 가게 때문에 예금·주식을 깼으면 알려요. 꺼 둔 동안은 모아서 요약 줄 하나예요 (결정 702).
        private void NoteReserveUsed(long amount)
        {
            if (_offlineRunning)
            {
                _offlineReserve += amount;
            }
            else
            {
                _familyFloats.Enqueue(ShopPresenter.ReserveLine(amount));
            }
        }

        // 꺼 둔 동안의 가게 하루예요. 하루가 지난 뒤라 날 번호 - 1이에요. 기간 중에는 온라인처럼 흐르지 않아요.
        private ShopMonth? PassShopDayOffline()
        {
            if (_span != null || _shop == null)
            {
                return null;
            }

            return PassShopMonth(_session.SlotsDone % _rules.slots_per_year, _loop.DayIndex - 1);
        }
    }
}
