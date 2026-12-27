using System;
using NthLife.Characters;
using NthLife.Core;
using NthLife.Life;

namespace NthLife.UI
{
    // 가게 업무함 사건 셋이에요 (결정 699·700, Ruling R6). 말풍선은 직장 사건과 같은 길(PrototypeGameController.WorkEvents.cs)이고,
    // 카드와 업무함은 가게 세션을 써요.
    public sealed partial class PrototypeGameController
    {
        private IRandom _shopEventRandom; // 가게 사건 날짜만 뽑아요 (장사 굴림을 안 바꿔요). 테스트가 먼저 넣으면 그것이에요

        // 지금 하는 일의 사건 줄이에요: 장사 중인 가게, 아니면 직장(사직하면 비어 있어요)이에요. 없으면 null이에요.
        private WorkEvents OwnerEvents => ShopRunning ? _shop.Events : _work?.Events;

        // 놓친 일은 벌점 없이 그 일의 업무함에 쌓여요.
        private bool MissOwnerEvent(WorkEvent missed) => ShopRunning ? _shop.Miss(missed) : _work.Miss(missed);

        // late는 업무함에서 연 일이에요. 말풍선에서 바로 열었으면 null이에요.
        private void ShowShopEvent(WorkEventKind kind, InboxItem late) =>
            ShowCard(ShopPresenter.Event(kind, _shop, () => Guarded(() => OnShopEventTaken(kind, late)),
                () => Guarded(() => OnShopEventPassed(late)),
                late == null ? (Action)null : () => Guarded(ShowShopInbox)));

        private void OnShopEventTaken(WorkEventKind kind, InboxItem late)
        {
            if (_shop.Handle(kind, late))
            {
                SoundPlayer.Play(SfxId.WorkDone);
            }

            FinishShopEvent(late);
        }

        // [넘기기]: 벌점 없이 버려요.
        private void OnShopEventPassed(InboxItem late)
        {
            if (late != null)
            {
                _shop.Inbox.Remove(late);
            }

            FinishShopEvent(late);
        }

        // 카드를 닫아요. 업무함에서 연 일이면 남은 일을 다시 보여 주고, 해가 끝났고 남은 일이 없으면 결산으로 가요.
        private void FinishShopEvent(InboxItem late)
        {
            MarkDailyWork();
            CloseWorkCard();
            if (late == null)
            {
                return;
            }

            if (_shop.YearEndPending)
            {
                ResumeAfterWorkStep();
            }
            else if (_shop.Inbox.Count > 0)
            {
                ShowShopInbox();
            }
        }

        // 시간 칩을 눌렀어요 (직장 회사 카드의 [업무함] 몫). 결산 대기·접음·복무 중이거나 팝업이 떠 있으면 열지 않아요.
        private void OpenShopInbox()
        {
            if (_shop.State == ShopState.Open && !_shop.YearEndPending && _span == null && !_touring && !PopupOpen())
            {
                ShowShopInbox();
            }
        }

        // 업무함 카드예요. 해 중간에 연 것은 직접 연 카드라 앱을 내리면 접어요 (93차 결정 681). 해가 끝난 정리는 접지 않아요.
        private void ShowShopInbox()
        {
            bool yearEnd = _shop.YearEndPending;
            WorkCardData card = ShopPresenter.Inbox(_shop.Inbox, yearEnd,
                item => Guarded(() => ShowShopEvent(item.Kind, item)),
                () => Guarded(OnShopInboxCleared), () => Guarded(CloseWorkCard));
            if (yearEnd)
            {
                ShowCard(card);
            }
            else
            {
                ShowOpened(card);
            }
        }

        // [모두 정리]: 벌점 없이 비우고 결산이에요.
        private void OnShopInboxCleared()
        {
            _shop.Inbox.Clear();
            CloseWorkCard();
            ResumeAfterWorkStep();
        }
    }
}
