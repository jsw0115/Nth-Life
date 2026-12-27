using System;
using NthLife.Characters;
using NthLife.Life;

namespace NthLife.UI
{
    /// <summary>
    /// 직장 사건 말풍선과 워라밸을 마을에 이어요 (구현계획_직장말풍선 Task 5, 결정 340~343·349~353).
    /// 말풍선(강제 야근·마감 야근·서버 장애)을 누르면 시간이 멈추는 카드가 뜨고, [취미] 버튼은 워라밸 카드를 열어요.
    /// 사건은 여행·입원 칸에서는 뜨지도 줄지도 않고 기다려요 (E1). 위험해 멈춘 동안에도 줄지 않고 기다려요 (결정 453).
    /// </summary>
    public sealed partial class PrototypeGameController
    {
        // 말풍선에서 꺼내 카드로 띄운 사건 종류(WorkEventKind)예요. 없으면 -1. 카드를 끝내면(CloseWorkCard) 비워요. 판 세이브의
        // pending_events.claimed_kind에 담아 켤 때 같은 카드를 다시 띄워요 (구현계획_저장 S13, 결정 429).
        private int _claimedEvent = -1;

        // 탭 연타가 끝나면 마칠 업무함의 일이에요. 말풍선에서 바로 한 마감이면 null이에요.
        private InboxItem _rushItem;

        private void SubscribeWork()
        {
            _tapRush.Finished += OnRushFinished; // 버튼이 아니라 한 번만 오는 알림이라 Guarded로 막지 않아요
            SubscribeCareer();
            SubscribeMoney();
        }

        // 지금 말풍선으로 보여 줄 사건이에요. 직장도 가게도 아니거나(사직 뒤 취준 해 포함) 여행·입원 칸이면 null이에요 (E1). 자는 동안(밤·칸 사이)도
        // null이라 남은 시간이 멈췄다가 아침에 이어져요 (결정 388, 결정 349와 같은 멈춤). 위험해 시간이 멈춘 마을(_loop.Paused)도
        // null이라 말풍선이 감춰지고 남은 시간이 멈췄다가, 장소를 눌러 풀면 이어져요 (결정 453).
        private WorkEvent ShownWorkEvent()
        {
            if ((Employed == null && !ShopRunning) || _span != null || _loop.Asleep || _loop.Paused
                || !WorkFlow.EventsOpen(_loop.Kind, _loop.Place))
            {
                return null;
            }

            return OwnerEvents.Active;
        }

        // 뜬 사건의 남은 시간을 줄여요(실제 시간, E5). 마을이 가려졌거나 팝업이 떠 있으면 멈춰요 (E6).
        private void TickWorkEvents(float seconds)
        {
            // 핸드폰·[돈] 메뉴에 가려진 동안에도 말풍선 시간은 멈춰요. 날짜는 흘러요 (93차 결정 680).
            if (ShownWorkEvent() == null || !_grade.gameObject.activeSelf || PopupOpen() || PhoneOpen)
            {
                return;
            }

            WorkEvent missed = OwnerEvents.Tick(seconds);
            if (missed != null)
            {
                OnWorkEventMissed(missed);
            }
        }

        // 놓친 사건은 벌점 없이 업무함에 쌓여요 (결정 580). 소문은 흘려듣고, 떠날 팀원이 없는 사직서는 글자도 없어요.
        private void OnWorkEventMissed(WorkEvent missed)
        {
            if (MissOwnerEvent(missed) || missed.Kind == WorkEventKind.StockRumor)
            {
                _grade.Map.Float(UiText.WorkEventMissed(missed.Kind));
            }
        }

        // 사건 말풍선이 떠 있으면 그것을 보여 주고 true예요. 그동안 능력치 말풍선은 보이지 않아요 (E7).
        private bool ShowWorkEventBubble()
        {
            WorkEvent shown = ShownWorkEvent();
            if (shown == null)
            {
                return false;
            }

            _grade.Map.SetTapBubble(
                UiText.WorkEventLabel(shown.Kind), shown.Remaining, PixelIcons.WorkBubble(shown.Kind));
            return true;
        }

        // 사건 말풍선을 눌렀으면 꺼내서 카드를 열고 true예요. 꺼낸 바로 뒤 저장해요: 꺼지면 켤 때 같은 카드예요 (S3 ③·S13).
        private bool ClaimWorkEvent()
        {
            if (ShownWorkEvent() == null || _touring || PopupOpen())
            {
                return false;
            }

            WorkEvent claimed = OwnerEvents.Claim();
            _grade.Map.SetTapBubble(null);
            OpenWorkEvent(claimed, null);
            _claimedEvent = _workCard.gameObject.activeSelf ? (int)claimed.Kind : -1; // 폭락 해 소문은 카드가 없어요
            SaveLifeIfAllowed();
            return true;
        }

        // late는 업무함에서 연 일이에요. 말풍선에서 바로 열었으면 null이에요.
        private void OpenWorkEvent(WorkEvent e, InboxItem late)
        {
            Action<InboxItem> show = e.Kind switch
            {
                WorkEventKind.ForcedOvertime => ShowOvertimeCard,
                WorkEventKind.DeadlineOvertime => ShowDeadlineCard,
                WorkEventKind.StockRumor => _ => ShowRumorCard(),
                WorkEventKind.TeamResignation => ShowResignationCard,
                WorkEventKind.ColleagueFavor => ShowFavorCard,
                _ when ShopRules.IsShopEvent(e.Kind) => item => ShowShopEvent(e.Kind, item),
                _ => ShowOutageCard,
            };
            show(late);
        }

        private void ShowFavorCard(InboxItem late)
        {
            ShowCard(WorkEventPresenter.Favor(() => Guarded(() => OnFavorHelped(late)), LaterButton(late)));
        }

        private void ShowDeadlineCard(InboxItem late)
        {
            ShowEventCard(WorkEventPresenter.Deadline(() => Guarded(() => OnDeadlineStart(late)),
                () => Guarded(() => OnDeadlineSkipped(late)), LaterButton(late)), WorkEventKind.DeadlineOvertime, late);
        }

        // 줄일 기술 부채가 없으면 [원인까지 찾기]는 멘탈만 쓰니 내놓지 않아요 (게시판 47).
        private void ShowOutageCard(InboxItem late)
        {
            Action dig = _work.TechDebt > 0 ? () => Guarded(() => OnOutageHandled(late, true)) : null;
            ShowEventCard(WorkEventPresenter.Outage(() => Guarded(() => OnOutageHandled(late, false)),
                LaterButton(late), dig), WorkEventKind.ServerOutage, late);
        }

        private void ShowCard(WorkCardData data)
        {
            _openedCard = false;
            _familyCardOpen = false;
            _confirming = false; // 다른 카드가 덮으면 접을 것이 아니에요
            _cardSerial++;
            _workCard.Bind(data);
            _workCard.Show();
        }

        private bool _openedCard; // [메뉴]·[가족]·상점·회사처럼 직접 연 카드예요

        private int _cardSerial; // 카드를 띄울 때마다 늘어요. 늦게 온 결제 답이 아직 그 카드인지 볼 때 써요

        // 직접 연 카드는 띄운 채 앱을 내리면 접고 꺼 둔 시간을 흘려요 (93차 결정 681).
        private void ShowOpened(WorkCardData data)
        {
            ShowCard(data);
            _openedCard = true;
        }

        // 카드를 닫아요. 꺼낸 사건 카드였으면 끝난 것이라 비우고, 카드에서 정한 것(사건 처리·주말 출근·사직서 등)과 함께
        // 저장해요 (S3 ③·S13). 업무 끝 소리는 일을 한 곳에서 내요: 거절·넘기기·닫기는 조용해요 (게시판 7).
        private void CloseWorkCard()
        {
            _workCard.Hide();
            _claimedEvent = -1;
            _dayPassed = true; // 게이지·돈을 바로 새로 보여 줘요
            CheckWorkAchievements(); // 사건을 마치면 야근·장애·워라밸 업적을 살펴요
            SaveLifeIfAllowed();
        }

        private void ShowOvertimeCard(InboxItem late)
        {
            ShowEventCard(WorkEventPresenter.Overtime(
                () => Guarded(() => ShowSnacks("야근해요", snack => OnOvertimeSnack(snack, late))),
                () => Guarded(() => OnOvertimeDeclined(late)), LaterButton(late),
                CareerTable.Of(_work.Career).OvertimeMental), WorkEventKind.ForcedOvertime, late);
        }

        private void ShowSnacks(string title, Action<LateSnack> pick)
        {
            ShowCard(WorkEventPresenter.Snacks(title, snack => Guarded(() => pick(snack))));
        }

        private void OnOvertimeSnack(LateSnack snack, InboxItem late)
        {
            _work.AcceptOvertime(snack, late);
            Praise();
            FinishEventCard(late);
        }

        private void OnOvertimeDeclined(InboxItem late)
        {
            _work.DeclineOvertime(late);
            FinishEventCard(late);
            ShowKaltoeIfPending();
        }

        // [도전하기]: 카드를 닫고 탭 연타를 시작해요. 끝나면 OnRushFinished가 와요. 연타 중에는 저장하지 않고 꺼낸 사건도
        // 그대로라, 그 사이 꺼지면 켤 때 마감 카드부터 다시예요 (S4·S13).
        private void OnDeadlineStart(InboxItem late)
        {
            _rushItem = late;
            _workCard.Hide();
            _tapRush.Begin(BossPresenter.PaperLabel(_work));
        }

        // 마감 야근은 성공·실패 모두 야식을 고른 뒤 결과를 받아요 (E8).
        private void OnRushFinished(bool success)
        {
            _tapRush.Hide();
            if (_work == null)
            {
                return;
            }

            InboxItem late = _rushItem;
            ShowSnacks(success ? "마감 성공!" : "마감 실패…", snack => OnDeadlineSnack(success, snack, late));
        }

        private void OnDeadlineSnack(bool success, LateSnack snack, InboxItem late)
        {
            _work.FinishDeadline(success, snack, late);
            if (success)
            {
                GrantFirstDeploy();
                Praise();
            }
            else
            {
                SoundPlayer.Play(SfxId.WorkDone); // 실패해도 야근은 한 거예요
            }

            FinishEventCard(late);
        }

        // 첫 배포는 첫 마감 성공이에요 (게시판 55).
        private void GrantFirstDeploy()
        {
            if (_work.IsDeveloper)
            {
                GrantAll(new[] { AchievementTable.FirstDeploy });
            }
        }

        private void OnOutageHandled(InboxItem late, bool rootCause)
        {
            _work.HandleOutage(late, rootCause);
            Praise();
            FinishEventCard(late);
        }

        // [취미] 버튼: 워라밸 포인트로 멘탈을 올리거나 취미를 열어요 (E4).
        private void OpenLifePoints()
        {
            ShowCard(WorkEventPresenter.LifePoints(_work, () => Guarded(OnSpendPoint),
                id => Guarded(() => OnUnlockHobby(id)), () => Guarded(OnGoHobby), () => Guarded(CloseWorkCard)));
        }

        private void OnSpendPoint()
        {
            _work.SpendPoint();
            RefreshHud(); // 카드 뒤 마을의 점수와 게이지도 바로 맞춰요 (게시판 59)
            OpenLifePoints();
        }

        private void OnUnlockHobby(string hobbyId)
        {
            _work.UnlockHobby(hobbyId);
            RefreshHud();
            OpenLifePoints();
        }

        // [취미하러 가기]: 카드를 닫고 놀이터(취미)를 누른 것처럼 가요.
        private void OnGoHobby()
        {
            CloseWorkCard();
            TapPlace(Place.Playground);
        }

        // 칼퇴 문화가 막 열렸으면 안내 팝업을 띄워요. [확인]을 누르면 안내를 꺼요 (E9). 마을이 안 보이거나 다른 팝업이
        // 떠 있거나 정년퇴직했으면 띄우지 않고 기다려요. 마을이 다시 보이면 ShowDay가 또 불러요.
        private void ShowKaltoeIfPending()
        {
            if (Employed == null || !_work.KaltoeNewsPending || _work.IsRetired || !_grade.gameObject.activeSelf
                || PopupOpen())
            {
                return;
            }

            Action after = _afterPopup;
            _afterPopup = () =>
            {
                _work?.AckKaltoe();
                after?.Invoke();
            };
            _familyEvent.Bind(WorkEventPresenter.Kaltoe());
            _familyEvent.Show();
        }

        // 새 판·사직에서 열려 있던 사건 카드와 탭 연타를 닫아요.
        private void HideWorkPopups()
        {
            _workCard.Hide();
            _claimedEvent = -1;
            _tapRush.Hide();
            _moneyMenu.Hide();
        }
    }
}
