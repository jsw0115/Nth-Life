using System;
using NthLife.Life;

namespace NthLife.UI
{
    /// <summary>
    /// 주거(집)를 컨트롤러에 이어요 (구현계획_주거 Task 6, 결정 434·435·455~464, H7·H12). 첫 입사에 "독립할까요?" 이사 카드가
    /// 마을 위에 떠서 날짜가 멈추고, [돈] 메뉴 [집] 탭에서는 언제든 옮겨요. 신용·청년월세·잔소리 쪽지는 멈춤 없이 돈 칩 글자로
    /// 떠요 (꺼 둔 동안이면 요약 줄). 쪽지는 주거 장부 대기열에 쌓여 저장에 함께 담겨요. 묶음 B(Task 9): [집] 탭의 [사기]·[팔기]는
    /// 메뉴를 가리고 카드를 띄워요 (카드가 떠 있는 동안 날이 안 흘러요). 닫으면 [집] 탭으로 돌아와요.
    /// </summary>
    public sealed partial class PrototypeGameController
    {
        private const string NoteJoin = " · ";

        // 이사를 아직 안 물었어요 (첫 입사 카드가 남았어요, 예전 세이브는 물은 것으로 되살려요).
        private bool MoveCardDue => _finance != null && !_finance.Housing.MoveAsked;

        // 첫 입사 이사 카드를 마을 위에 띄우고 true예요. 카드가 떠 있는 동안은 PopupOpen이라 날이 흐르지 않아요. 직장이 아니거나
        // 마을이 안 보이거나 다른 팝업(입원 안내 등)이 떠 있으면 띄우지 않고 false예요: 첫 입사·이어 하기·매 프레임(Update)·
        // 돌아올 때(RunOfflineSince)가 다시 불러서 팝업이 닫히면 곧바로 떠요.
        private bool ShowMoveCardIfDue()
        {
            if (!MoveCardDue || (Employed == null && !AtShop) || !_grade.gameObject.activeSelf || CardOpen())
            {
                return false;
            }

            ShowCard(WorkEventPresenter.MoveCard(
                _finance.Housing, _session.Money, stage => Guarded(() => OnMovePicked(stage))));
            return true;
        }

        // 카드 버튼: 그 단계로 옮기고(지금 사는 곳이면 그대로) 물은 것으로 적고 카드를 닫아요(저장). 못 옮기면(보증금이 모자람,
        // 버튼이 꺼져 있어서 누를 수 없어요) 카드를 그대로 둬요.
        private void OnMovePicked(HomeStage stage)
        {
            if (stage != _finance.Housing.Stage && !_finance.MoveHome(stage))
            {
                return;
            }

            _finance.Housing.AskMove();
            CloseWorkCard();
        }

        // [집] 탭의 이사 버튼: 옮겼으면 돈 칩과 메뉴를 새로 그려요 (메뉴를 닫을 때 저장해요).
        private void OnHouseMove(HomeStage stage) => AfterCashIn(_finance.MoveHome(stage));

        // [집] 탭의 가구 버튼이에요 (결정 231). 메뉴를 닫을 때 저장해요.
        private void OnFurnitureBuy(Furniture item) => AfterMoneyAction(_finance.BuyFurniture(item));

        // [집] 탭의 [사기]: 메뉴를 가리고 사기 카드를 띄워요 (카드가 떠 있는 동안 날이 안 흘러요). 살 수 없으면 아무 일도 안 해요
        // (버튼이 꺼져 있어서 누를 일은 없어요).
        private void OnHouseBuy()
        {
            HousePurchase purchase = _finance.PreviewPurchase();
            if (purchase.CanBuy)
            {
                ShowHouseCard(WorkEventPresenter.BuyCard(purchase, _finance.Housing.Credit.Grade, _session.Age,
                    () => Guarded(OnHouseBought), () => Guarded(CloseHouseCard)));
            }
        }

        // [집] 탭의 [팔기]: 팔기 카드를 띄워요. 집이 없거나 못 팔면 아무 일도 안 해요.
        private void OnHouseSell()
        {
            HouseSale sale = _finance.PreviewSale();
            if (sale != null && sale.CanSell)
            {
                ShowHouseCard(WorkEventPresenter.SellCard(sale,
                    () => Guarded(OnHouseSold), () => Guarded(CloseHouseCard)));
            }
        }

        private void ShowHouseCard(WorkCardData card)
        {
            _moneyMenu.Hide();
            ShowCard(card);
        }

        private void OnHouseBought()
        {
            _finance.BuyHouse();
            CloseHouseCard();
        }

        private void OnHouseSold()
        {
            _finance.SellHouse();
            CloseHouseCard();
        }

        // 카드를 닫고(저장) 돈 칩을 맞춘 뒤 [돈] 메뉴 [집] 탭으로 돌아와요.
        private void CloseHouseCard()
        {
            CloseWorkCard();
            RefreshHud();
            OpenMoneyMenu(MoneyTab.House);
        }

        // 쌓인 주거 쪽지를 모두 꺼내 돈 칩 글자로 띄워요. 마을이 안 보이거나 다른 돈 칩 글자(월급·복권)가 떠 있으면 꺼내지 않고
        // 기다렸다가 ShowDay가 다시 불러요 (쪽지는 장부에 남아 있어요).
        private void ShowHousingNotes()
        {
            if (_finance == null || !_finance.Housing.HasNotes || !TownOpen() || _grade.Hud.MoneyFloatBusy)
            {
                return;
            }

            string text = DrainHousingNotes(UiText.NoteFloatChars);
            if (text.Length > 0)
            {
                _grade.Hud.FloatMoney(text);
            }
        }

        // 쪽지를 먼저 쌓은 차례로 꺼내 한 줄로 이어요 (없으면 빈 글자). 글자 수가 maxChars를 넘기게 되는 쪽지부터는 대기열에 남겨요:
        // 돈 칩 글자가 한 줄이라 길면 화면 밖으로 나가요. 남은 쪽지는 이 글자가 지나간 뒤 ShowDay가 다시 꺼내요. 첫 쪽지는 늘 꺼내요.
        private string DrainHousingNotes(int maxChars)
        {
            string text = string.Empty;
            for (HousingNote note = _finance.Housing.PeekNote(); note != HousingNote.None;
                note = _finance.Housing.PeekNote())
            {
                // 등급은 쪽지를 쌓을 때 값이에요: 그새 더 바뀌었어도 그때 일을 알려요 (최종 리뷰 M-4).
                string line = UiText.HousingNoteText(note, _finance.Housing.PeekGrade());
                string joined = text.Length == 0 ? line : text + NoteJoin + line;
                if (text.Length > 0 && joined.Length > maxChars)
                {
                    break;
                }

                _finance.TakeHousingNote();
                text = joined;
            }

            return text;
        }
    }
}
