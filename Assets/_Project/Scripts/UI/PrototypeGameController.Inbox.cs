using System;
using NthLife.Life;

namespace NthLife.UI
{
    /// <summary>
    /// 업무함을 화면에 이어요 (구현설계_고객게시판 3-2-2·48·72, 결정 580). 놓친 일은 회사 카드 [업무함]과, 해가 끝나면 시험·결산
    /// 앞에서 열려요. 일은 카드를 끝낼 때만 업무함에서 빠져서, 카드를 보다가 꺼도 잃지 않고 두 번 받지도 않아요.
    /// </summary>
    public sealed partial class PrototypeGameController
    {
        // 다음에 보여 줄 상사의 한마디예요. 카드를 끝내면 비워요.
        private string _remark;

        // 업무함 카드예요. 해 중간에는 [닫기]로 회사 카드에, 해가 끝났으면 [모두 정리]로 다음 화면(시험·결산)에 가요.
        private void ShowInbox()
        {
            WorkCardData card = _workPresenter.InboxCard(item => Guarded(() => OpenInboxItem(item)),
                () => Guarded(OnInboxCleared), () => Guarded(ShowCompanyCard));
            if (_remark != null)
            {
                // 버튼이 꽉 찬 카드라 줄을 늘리지 않고 첫 안내 줄을 한마디로 바꿔요.
                int end = card.Message.IndexOf('\n');
                card.Message = _remark + (end < 0 ? string.Empty : card.Message.Substring(end));
                _remark = null;
            }

            ShowCard(card);
        }

        private void OpenInboxItem(InboxItem item)
        {
            _workCard.Hide();
            OpenWorkEvent(new WorkEvent(item.Kind, item.Day), item);
            if (!_workCard.gameObject.activeSelf)
            {
                _work.Inbox.Remove(item); // 떠날 팀원이 이미 없는 사직서예요
                FinishEventCard(item);
            }
        }

        // 업무함에서 연 카드에만 있는 [나중에]: 일을 남겨 두고 업무함으로 돌아가요.
        private Action LaterButton(InboxItem late) => late == null ? (Action)null : () => Guarded(ShowInbox);

        // 사건 카드에 시킨 사람을 붙여요. 업무함에서 연 카드에는 맡기기·부탁 버튼이 더 있어요 (게시판 47·74).
        private void ShowEventCard(WorkCardData data, WorkEventKind kind, InboxItem late)
        {
            BossPresenter.Dress(data, _work, kind);
            if (late != null)
            {
                TeamPresenter.AddHelpers(data, _work, late,
                    () => Guarded(() => ShowJuniorPick(late)), () => Guarded(() => OnAskColleague(late)));
            }

            ShowCard(data);
        }

        private void ShowJuniorPick(InboxItem late)
        {
            ShowCard(TeamPresenter.PickJunior(_work, late, nameIndex => Guarded(() => OnDelegate(late, nameIndex)),
                () => Guarded(() => OpenWorkEvent(new WorkEvent(late.Kind, late.Day), late))));
        }

        private void OnDelegate(InboxItem late, int nameIndex)
        {
            if (_work.Delegate(late, nameIndex))
            {
                Praise();
            }

            FinishEventCard(late);
        }

        private void OnAskColleague(InboxItem late)
        {
            if (_work.AskColleague(late))
            {
                Praise();
            }

            FinishEventCard(late);
        }

        private void OnFavorHelped(InboxItem late)
        {
            _work.RepayFavor(late);
            SoundPlayer.Play(SfxId.WorkDone);
            FinishEventCard(late);
        }

        // [넘기기]: 업무함의 마감이면 버리고 정리한 것으로 쳐요 (벌점은 없어요).
        private void OnDeadlineSkipped(InboxItem late)
        {
            _work.Inbox.Remove(late);
            _work.Turn(WorkEventKind.DeadlineOvertime);
            FinishEventCard(late);
        }

        private void OnInboxCleared()
        {
            _work.ClearInbox();
            CloseWorkCard();
            ResumeAfterWorkStep();
        }

        // 사건 카드를 끝내요. 업무함에서 연 일이면 남은 일을 다시 보여 주고, 해가 끝났고 남은 일이 없으면 시험·결산으로 가요.
        private void FinishEventCard(InboxItem late)
        {
            CloseWorkCard();
            if (_remark != null)
            {
                _grade.Map.Float(_remark);
            }

            if (late != null)
            {
                ReturnFromInboxItem();
            }

            _remark = null;
        }

        private void ReturnFromInboxItem()
        {
            if (_work.YearEndPending)
            {
                ResumeAfterWorkStep();
            }
            else if (_work.Inbox.Count > 0)
            {
                ShowInbox();
            }
        }

        // 일을 끝냈어요: 소리가 나고 상사가 한마디 해요. 마을에 뜨고, 업무함으로 돌아가면 그 위에도 적어요 (설계 3-2-4).
        private void Praise()
        {
            SoundPlayer.Play(SfxId.WorkDone);
            _remark = BossPresenter.Remark(_work);
        }
    }
}
