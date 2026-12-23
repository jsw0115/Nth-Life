using System;
using System.Linq;
using NthLife.DataModels;
using NthLife.Gauges;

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

        /// <summary>한 해가 끝나 결산 앞에 업무함을 정리할 차례인지예요. 비었거나 동료의 부탁만 있으면 false예요.</summary>
        public bool InboxReviewDue =>
            YearEndPending && Inbox.Items.Any(item => item.Kind != WorkEventKind.ColleagueFavor);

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

            Inbox.ClearKeepingFavor();
        }

        /// <summary>맡기거나 부탁할 수 있는 일이에요. 사직서와 동료의 부탁은 내가 해요 (게시판 74).</summary>
        public static bool CanHandOver(WorkEventKind kind) => kind == WorkEventKind.ForcedOvertime
            || kind == WorkEventKind.DeadlineOvertime || kind == WorkEventKind.ServerOutage;

        /// <summary>
        /// 업무함의 일을 후배(이름 번호)에게 맡겨요. 비용 대신 그 후배 피로가 +1이고 보상은 절반, 부서가 맞으면 4분의 3이에요
        /// (설계 3-2-3, 결정 662). 떠났거나 피로가 가득 찬 후배면 false예요. 내가 한 일이 아니라 야근·장애 횟수는 안 세요.
        /// 이 일로 피로가 가득 차면 사직서가 바로 업무함에 와요.
        /// </summary>
        public bool Delegate(InboxItem late, int nameIndex)
        {
            int index = Team.IndexOf(nameIndex);
            if (!IsEmployed || index < 0 || Team.Members[index].Fatigue >= TeamRules.FatigueMax
                || late == null || !CanHandOver(late.Kind) || !Inbox.Remove(late))
            {
                return false;
            }

            int percent = TeamRules.DelegatePercent(Team.Members[index].Dept, late.Kind);
            TireByDelegating(index);
            PayHandedOver(late.Kind, percent);
            Turn(late.Kind);
            return true;
        }

        // 해 시작의 사직서 예약(ScheduleTeamResignations)을 기다리면 올해 남은 동안 답할 길이 없어요. 업무함은 결산 때 비어서
        // 그 예약과 겹치지 않아요. 지금 온 것이라 앞 일의 날짜를 쓰지 않아요.
        private void TireByDelegating(int index)
        {
            Team.Delegate(index);
            if (Team.Members[index].Fatigue >= TeamRules.FatigueMax)
            {
                Inbox.Add(new InboxItem(WorkEventKind.TeamResignation, WorkEvents.UnknownDay));
            }
        }

        /// <summary>그 일을 동료에게 부탁할 수 있는지예요. 갚을 부탁이 있으면 안 돼요 (E-04).</summary>
        public bool CanAskColleague(InboxItem late) =>
            IsEmployed && late != null && CanHandOver(late.Kind) && !Inbox.OwesFavor;

        /// <summary>동료에게 부탁해요. 절반을 받고 "동료의 부탁" 한 건이 업무함에 들어와요. 막히면 false예요.</summary>
        public bool AskColleague(InboxItem late)
        {
            if (!CanAskColleague(late) || !Inbox.Remove(late))
            {
                return false;
            }

            PayHandedOver(late.Kind, 50); // 동료에게 부탁하면 절반이에요 (E-04)
            Turn(late.Kind);
            Inbox.Add(new InboxItem(WorkEventKind.ColleagueFavor, WorkEvents.UnknownDay)); // 앞 일의 날짜가 아니에요
            return true;
        }

        /// <summary>동료의 부탁을 갚아요. 보상 없이 멘탈만 들어요 (E-04). 업무함에 없으면 false예요.</summary>
        public bool RepayFavor(InboxItem late)
        {
            if (late?.Kind != WorkEventKind.ColleagueFavor || !Inbox.Remove(late))
            {
                return false;
            }

            WorkRules.AddSurvival(_school, GaugeType.Mental, WorkRules.FavorMental);
            return true;
        }

        // 남이 대신 한 일의 이로운 값이에요. 야식·멘탈 같은 비용은 없어요.
        private void PayHandedOver(WorkEventKind kind, int percent)
        {
            if (kind == WorkEventKind.ForcedOvertime)
            {
                OvertimeGains(percent);
            }
            else if (kind == WorkEventKind.DeadlineOvertime)
            {
                PassDeadline(percent);
                _school.AddMoney(WorkRules.Share(WorkRules.TaxiFare, percent));
            }
            else
            {
                OutageGains(percent);
            }
        }

        // 사건 종류(야근·마감·장애, 앞의 셋)마다 끝낸 수예요. 카드의 상황 글이 이 차례로 넘어가요 (게시판 47).
        private readonly int[] _turns = new int[3];

        /// <summary>그 일을 끝낸 수예요. 야근·마감·장애만 세요.</summary>
        public int TurnsOf(WorkEventKind kind) => _turns[(int)kind];

        /// <summary>세 가지 일을 끝낸 수의 합이에요 (상사의 한마디 차례).</summary>
        public int TurnsTotal => _turns.Sum();

        /// <summary>그 일을 한 번 끝냈어요(넘긴 것 포함): 다음에는 다른 상황 글이에요.</summary>
        public void Turn(WorkEventKind kind) => _turns[(int)kind]++;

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
            life.situation_turns = _turns.ToArray();
        }

        // 나란한 세 칸의 길이가 같고, 값이 범위 안이에요. 예전 세이브는 칸이 없어서 빈 업무함이에요.
        private static void CheckInboxSave(WorkLifeSaveData life)
        {
            bool valid = life.inbox_kinds != null && life.inbox_days != null && life.inbox_assignees != null
                && life.inbox_kinds.Count == life.inbox_days.Count
                && life.inbox_kinds.Count == life.inbox_assignees.Count
                && life.inbox_kinds.TrueForAll(kind => Enum.IsDefined(typeof(WorkEventKind), kind))
                && life.inbox_days.TrueForAll(WorkEvents.IsDayOrUnknown)
                && life.inbox_assignees.TrueForAll(index => index >= InboxItem.Nobody)
                && (life.situation_turns == null || Array.TrueForAll(life.situation_turns, turn => turn >= 0));
            if (!valid)
            {
                throw new ArgumentException("직장 세이브의 업무함 값이 맞지 않아요.", nameof(life));
            }
        }

        private void RestoreInbox(WorkLifeSaveData life)
        {
            for (var i = 0; i < Math.Min(_turns.Length, life.situation_turns?.Length ?? 0); i++)
            {
                _turns[i] = life.situation_turns[i];
            }

            for (var i = 0; i < life.inbox_kinds.Count; i++)
            {
                Inbox.Add(new InboxItem(
                    (WorkEventKind)life.inbox_kinds[i], life.inbox_days[i], life.inbox_assignees[i]));
            }
        }
    }
}
