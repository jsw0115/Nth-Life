using System;
using System.Linq;
using NthLife.DataModels;

namespace NthLife.Life
{
    /// <summary>
    /// 직장 단계의 업무함 쪽이에요 (구현설계_고객게시판 3-2-2·48·72, 결정 580): 놓친 일은 벌점 없이 업무함에 쌓이고, 나중에 하면
    /// 이로운 값이 절반이에요 (E-02). 해가 끝나면 못 뜬 일도 모두 들어와서 다음 해로 넘어가지 않아요.
    /// </summary>
    public sealed partial class WorkSession
    {
        /// <summary>놓친 일이 쌓인 업무함이에요.</summary>
        public WorkInbox Inbox { get; } = new WorkInbox();

        /// <summary>한 해가 끝나 결산 앞에 업무함을 정리할 차례인지예요. 비어 있으면 false예요.</summary>
        public bool InboxReviewDue => YearEndPending && Inbox.Count > 0;

        /// <summary>
        /// 놓친 일을 벌점 없이 업무함에 넣고 true예요. 화면(8초)과 꺼 둔 진행, 해가 끝날 때가 모두 이 메서드를 써요. 소문은 그해
        /// 주식 시장의 소식이라 넣지 않고, 사직서를 낸 팀원이 이미 없으면(이직 등) 그 사직서도 넣지 않아요.
        /// </summary>
        public bool Miss(WorkEvent missed)
        {
            if (missed.Kind == WorkEventKind.StockRumor
                || (missed.Kind == WorkEventKind.TeamResignation && ResigningIndex < 0))
            {
                return false;
            }

            Inbox.Add(new InboxItem(missed.Kind, missed.Day));
            return true;
        }

        /// <summary>
        /// [모두 정리]: 벌점 없이 비워요. 야근마다 워라밸 +1이고 호감은 그대로예요 (E-05). 사직서는 답이 없었으니 그 팀원이 조용히
        /// 떠나요 (D-05).
        /// </summary>
        public void ClearInbox()
        {
            foreach (InboxItem item in Inbox.Items)
            {
                if (item.Kind == WorkEventKind.ForcedOvertime)
                {
                    EarnLifePoints(WorkRules.ClearedOvertimePoints);
                }
                else if (item.Kind == WorkEventKind.TeamResignation)
                {
                    MissResignation();
                }
            }

            Inbox.Clear();
        }

        /// <summary>
        /// 해의 마지막 칸이 끝났으면 떠 있거나 줄 서거나 날이 안 된 일을 원래 날짜로 업무함에 옮겨요 (게시판 72). 예전 세이브는
        /// 연말 화면에서 일이 남은 채라, 판을 되살린 뒤(사건까지)에도 불러요.
        /// </summary>
        public void SweepEventsAtYearEnd()
        {
            if (YearEndPending)
            {
                Events.TakeAll().ForEach(left => Miss(left));
            }
        }

        // 사건 하나를 마칠 차례인지예요. 말풍선에서 바로 하는 일(null)은 늘 되고, 업무함의 일은 꺼내야 해서 한 번만 돼요.
        private bool Take(InboxItem late) => late == null || Inbox.Remove(late);

        // ---- 저장·불러오기 (life.work_life.inbox_*) ----

        private void InboxToSave(WorkLifeSaveData life)
        {
            life.inbox_kinds = Inbox.Items.Select(item => (int)item.Kind).ToList();
            life.inbox_days = Inbox.Items.Select(item => item.Day).ToList();
            life.inbox_assignees = Inbox.Items.Select(item => item.Assignee).ToList();
        }

        // 나란한 세 칸의 길이가 같고, 값이 범위 안이에요. 예전 세이브는 칸이 없어서 빈 업무함이에요.
        private static void CheckInboxSave(WorkLifeSaveData life)
        {
            bool valid = life.inbox_kinds != null && life.inbox_days != null && life.inbox_assignees != null
                && life.inbox_kinds.Count == life.inbox_days.Count
                && life.inbox_kinds.Count == life.inbox_assignees.Count
                && life.inbox_kinds.TrueForAll(kind => Enum.IsDefined(typeof(WorkEventKind), kind))
                && life.inbox_days.TrueForAll(WorkEvents.IsDayOrUnknown)
                && life.inbox_assignees.TrueForAll(index => index >= InboxItem.Nobody);
            if (!valid)
            {
                throw new ArgumentException("직장 세이브의 업무함 값이 맞지 않아요.", nameof(life));
            }
        }

        private void RestoreInbox(WorkLifeSaveData life)
        {
            for (var i = 0; i < life.inbox_kinds.Count; i++)
            {
                Inbox.Add(new InboxItem(
                    (WorkEventKind)life.inbox_kinds[i], life.inbox_days[i], life.inbox_assignees[i]));
            }
        }
    }
}
