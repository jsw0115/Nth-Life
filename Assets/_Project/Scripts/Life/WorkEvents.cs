using System;
using System.Collections.Generic;
using System.Linq;
using NthLife.Core;
using NthLife.DataModels;

namespace NthLife.Life
{
    /// <summary>직장에서 말풍선으로 뜨는 사건의 종류예요. 줄 서는 순서도 이 차례예요.</summary>
    public enum WorkEventKind
    {
        /// <summary>강제 야근 (인생 초안 3-4).</summary>
        ForcedOvertime,

        /// <summary>마감 야근 (인생 초안 3-4).</summary>
        DeadlineOvertime,

        /// <summary>서버 장애 (인생 초안 3-7, 개발자만).</summary>
        ServerOutage,

        /// <summary>주식 급등 소문 (구현계획_돈메뉴 M10). 맨 뒤라 같은 날이면 다른 사건 뒤에 떠요.</summary>
        StockRumor,

        /// <summary>팀원 사직서 (구현계획_팀부서장비 Task 7, 결정 565).</summary>
        TeamResignation,
        /// <summary>동료의 부탁이에요. 업무함에만 있고 갚을 때까지 남아요 (게시판 74, E-04).</summary>
        ColleagueFavor,

        /// <summary>가게의 단체 손님 (결정 699·700).</summary>
        GroupGuests,

        /// <summary>가게의 재료값 오름 (결정 699·700).</summary>
        SupplyPrice,

        /// <summary>가게의 아르바이트생 (결정 699·700).</summary>
        PartTimer,
    }

    /// <summary>지금 말풍선으로 떠 있는 사건 하나예요.</summary>
    public sealed class WorkEvent
    {
        /// <summary>만들어요. 남은 시간은 <see cref="WorkEvents.LifeSeconds"/>로 시작해요.</summary>
        public WorkEvent(WorkEventKind kind, int day = WorkEvents.UnknownDay)
        {
            Kind = kind;
            Day = day;
            Remaining = WorkEvents.LifeSeconds;
        }

        /// <summary>사건의 종류.</summary>
        public WorkEventKind Kind { get; }

        /// <summary>원래 잡힌 날 (한 해 안 0~364). 모르면 <see cref="WorkEvents.UnknownDay"/>예요.</summary>
        public int Day { get; }

        /// <summary>말풍선이 사라질 때까지 남은 시간(초, 실제 시간).</summary>
        public float Remaining { get; internal set; }
    }

    /// <summary>
    /// 한 해 동안 뜰 직장 사건의 날짜를 정하고, 한 번에 하나씩 말풍선으로 띄우는 대기열이에요
    /// (구현계획_직장말풍선 E5·E6·E13, 결정 349·350).
    /// 사건은 날짜가 되면 줄을 서고, 뜰 수 있는 칸이면 앞에서부터 하나씩 떠요. 못 뜬 사건은 다음에 뜰 수 있을 때 떠요.
    /// </summary>
    public sealed class WorkEvents
    {
        /// <summary>말풍선이 떠 있는 시간(초, 실제 시간)이에요. 제안값 (구현계획_직장말풍선 E5).</summary>
        public const float LifeSeconds = 8f;

        /// <summary>한 해의 날수예요.</summary>
        public const int DaysPerYear = GameCalendar.DaysInYear;

        /// <summary>날짜를 모르는 사건의 날이에요 (줄 선 사건의 날을 저장하지 않던 예전 세이브).</summary>
        public const int UnknownDay = -1;

        // 아직 날짜가 안 된 사건 (날, 종류).
        private readonly List<(int day, WorkEventKind kind)> _pending = new List<(int day, WorkEventKind kind)>();

        // 날짜는 됐지만 앞 사건이 떠 있거나 뜰 수 없는 칸이라 줄 선 사건 (원래 날, 종류).
        private readonly Queue<(int day, WorkEventKind kind)> _queue = new Queue<(int day, WorkEventKind kind)>();

        /// <summary>지금 떠 있는 사건이에요. 없으면 null.</summary>
        public WorkEvent Active { get; private set; }

        /// <summary>기다리는 사건의 수예요. 줄 선 것과 아직 날짜가 안 된 것을 더해요.</summary>
        public int Waiting => _queue.Count + _pending.Count;

        /// <summary>
        /// 사건이 뜰 수 있는 칸인지예요. 여행(놀러가기)·입원 칸에서는 뜨지 않고 줄에서 기다려요 (구현계획_직장말풍선 E1,
        /// 결정 350). 육아 칸도 뜨지 않아요(사직서 말고 그 칸의 사건은 <see cref="PassDay"/>가 버려요, 결정 472).
        /// 화면(WorkFlow)과 꺼 둔 진행(OfflineRun)이 같이 써요.
        /// </summary>
        public static bool OpenIn(SlotKind kind, Place place) =>
            kind != SlotKind.Hospital && kind != SlotKind.Parenting && place != Place.Outing;

        /// <summary>
        /// 새 해의 사건 날짜를 정해요. 앞 해의 사건은 남기지 않아요: 해가 끝날 때 <see cref="TakeAll"/>로 업무함에 옮겨 둬요
        /// (게시판 72, 결정 580).
        /// 날은 <see cref="IRandom.NextDouble"/>로 뽑아요: 날 = (int)(r × 365), 이미 잡힌 날이면 다음 빈 날 (E13).
        /// 뽑는 차례는 강제 야근, 마감 야근, 서버 장애예요.
        /// </summary>
        public void PlanYear(int forced, int deadline, int outage, IRandom random)
        {
            if (forced < 0 || deadline < 0 || outage < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(forced), "사건 횟수는 0 이상이어야 해요");
            }

            Clear();
            var taken = new HashSet<int>();
            Plan(WorkEventKind.ForcedOvertime, forced, random, taken);
            Plan(WorkEventKind.DeadlineOvertime, deadline, random, taken);
            Plan(WorkEventKind.ServerOutage, outage, random, taken);
        }

        /// <summary>가게의 새 해 사건 날짜를 정해요 (결정 699). 단체 손님, 재료값, 알바 차례로 perKind번씩 뽑아요.</summary>
        public void PlanShopYear(int perKind, IRandom random)
        {
            Clear();
            var taken = new HashSet<int>();
            Plan(WorkEventKind.GroupGuests, perKind, random, taken);
            Plan(WorkEventKind.SupplyPrice, perKind, random, taken);
            Plan(WorkEventKind.PartTimer, perKind, random, taken);
        }

        /// <summary>
        /// 그 종류의 사건 하나를 그 날(한 해 안 0~364)에 더해요. PlanYear 뽑기와 따로예요(주식 소문, 구현계획_돈메뉴 M10).
        /// 날이 0보다 작으면 아무것도 하지 않아요 (폭락 해는 소문이 없어요). 365 이상이면 마지막 날이에요.
        /// </summary>
        public void Schedule(WorkEventKind kind, int dayOfYear)
        {
            if (dayOfYear < 0)
            {
                return;
            }

            _pending.Add((Math.Min(DaysPerYear - 1, dayOfYear), kind));
        }

        /// <summary>
        /// 하루가 지났어요. 뜰 수 있는 칸이면 날짜가 된 사건을 줄에 세우고, 아무것도 안 떠 있으면 맨 앞 사건을 띄워요.
        /// 뜰 수 없는 칸(여행·입원)이면 아무것도 바꾸지 않아요. 육아 칸(parenting)이면 그날의 사건을 버려요: 휴직이
        /// 끝난 뒤 한꺼번에 뜨지 않아요. 휴직 전 날짜의 사건은 입원 칸처럼 기다렸다가 휴직 뒤에 떠요 (결정 472). 사직서는 해
        /// 시작에만 와서 버리지 않아요: 버리면 그해 답할 길이 없어요.
        /// </summary>
        public void PassDay(int dayOfYear, bool eligible, bool parenting = false)
        {
            if (parenting)
            {
                _pending.RemoveAll(e => e.day == dayOfYear && e.kind != WorkEventKind.TeamResignation);
            }

            if (!eligible)
            {
                return;
            }

            var due = _pending.FindAll(e => e.day <= dayOfYear);
            _pending.RemoveAll(e => e.day <= dayOfYear);
            due.Sort((a, b) => a.kind != b.kind ? a.kind.CompareTo(b.kind) : a.day.CompareTo(b.day));
            foreach (var entry in due)
            {
                _queue.Enqueue(entry);
            }

            ActivateNext();
        }

        /// <summary>
        /// 떠 있는 사건의 남은 시간만 줄여요. 시간이 다 돼 놓친 사건을 돌려주고(없으면 null), 줄 선 다음 사건을 바로 띄워요.
        /// </summary>
        public WorkEvent Tick(float seconds)
        {
            if (seconds < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(seconds), seconds, "흐른 시간은 0 이상이어야 해요");
            }

            if (Active == null)
            {
                return null;
            }

            Active.Remaining -= seconds;
            return Active.Remaining > 0f ? null : Claim();
        }

        /// <summary>떠 있던 사건을 꺼내 돌려주고(없으면 null), 줄 선 다음 사건을 바로 띄워요.</summary>
        public WorkEvent Claim()
        {
            WorkEvent claimed = Active;
            Active = null;
            ActivateNext();
            return claimed;
        }

        /// <summary>
        /// 아직 날이 안 된 그 종류의 사건 하나(가장 나중에 잡은 것)를 빼고 true를 돌려줘요. 없으면 false예요.
        /// 떠 있거나 줄 선 사건은 빼지 않아요 (서버 증설, 구현계획_개발자특화 D8).
        /// </summary>
        public bool Drop(WorkEventKind kind)
        {
            int index = _pending.FindLastIndex(e => e.kind == kind);
            if (index < 0)
            {
                return false;
            }

            _pending.RemoveAt(index);
            return true;
        }

        /// <summary>
        /// 그 종류의 사건을 모두 빼요: 날이 안 된 것, 줄 선 것, 떠 있는 것이에요. 다른 종류는 그대로고, 떠 있던 것이 빠지면
        /// 줄 선 다음 사건이 떠요. 재입사할 때 옛 주식 소문을 버려요 (구현계획_돈메뉴 Task 6).
        /// </summary>
        public void Cancel(WorkEventKind kind)
        {
            _pending.RemoveAll(e => e.kind == kind);
            var keep = _queue.Where(e => e.kind != kind).ToList();
            _queue.Clear();
            keep.ForEach(_queue.Enqueue);
            if (Active != null && Active.Kind == kind)
            {
                Active = null;
            }

            ActivateNext();
        }

        /// <summary>
        /// 떠 있는 사건, 줄, 날이 안 된 사건을 원래 날짜 그대로 모두 꺼내고 비워요. 해가 끝날 때 업무함으로 옮겨요 (게시판 72).
        /// </summary>
        public List<WorkEvent> TakeAll()
        {
            var left = _queue.Concat(_pending).Select(e => new WorkEvent(e.kind, e.day)).ToList();
            if (Active != null)
            {
                left.Insert(0, Active);
            }

            Clear();
            return left;
        }

        /// <summary>떠 있는 사건, 줄, 앞으로 올 사건을 모두 비워요 (새 해·새 판·사직).</summary>
        public void Clear()
        {
            Active = null;
            _queue.Clear();
            _pending.Clear();
        }

        /// <summary>
        /// 사건 일정·줄·떠 있는 사건을 저장 칸에 담아요 (구현계획_저장 Task 4a, S13·S15). 튜플은 나란한 배열로 바꿔요.
        /// 꺼낸 사건 칸(<c>claimed_kind</c>, 결정 429)은 컨트롤러 몫이라 여기서는 건드리지 않아요 (Task 5b).
        /// </summary>
        public WorkEventsSaveData ToSave()
        {
            var data = new WorkEventsSaveData();
            foreach ((int day, WorkEventKind kind) in _pending)
            {
                data.pending_days.Add(day);
                data.pending_kinds.Add((int)kind);
            }

            data.queue.AddRange(_queue.Select(e => (int)e.kind));
            data.queue_days.AddRange(_queue.Select(e => e.day));
            if (Active != null)
            {
                data.has_active = true;
                data.active_kind = (int)Active.Kind;
                data.active_day = Active.Day;
                data.active_remaining = Active.Remaining;
            }

            return data;
        }

        /// <summary>
        /// 저장한 사건 상태로 되살려요. 비어 있는 객체에만 돼요(아니면 InvalidOperationException). 값이 맞지 않으면
        /// ArgumentException이고 이때 객체는 바뀌지 않아요 (S9). <c>PlanYear</c>를 다시 부르지 않고 무작위도 뽑지 않아서
        /// 날이 안 된 사건의 날은 저장 때 그대로예요 (S8).
        /// </summary>
        public void Restore(WorkEventsSaveData data)
        {
            if (data == null)
            {
                throw new ArgumentNullException(nameof(data));
            }

            if (Active != null || Waiting > 0)
            {
                throw new InvalidOperationException("이미 사건이 있는 대기열에는 되살릴 수 없어요.");
            }

            CheckSave(data);
            RestoreWaiting(data);
            Active = data.has_active
                ? new WorkEvent((WorkEventKind)data.active_kind, data.active_day) { Remaining = data.active_remaining }
                : null;
        }

        private void RestoreWaiting(WorkEventsSaveData data)
        {
            for (int i = 0; i < data.pending_days.Count; i++)
            {
                _pending.Add((data.pending_days[i], (WorkEventKind)data.pending_kinds[i]));
            }

            bool dated = data.queue_days.Count > 0; // 예전 세이브는 줄 선 사건의 날이 없어요
            for (int i = 0; i < data.queue.Count; i++)
            {
                _queue.Enqueue((dated ? data.queue_days[i] : UnknownDay, (WorkEventKind)data.queue[i]));
            }
        }

        // 일정은 한 해 안의 날이고, 줄에 사건이 있으면 떠 있는 사건도 있어요 (줄은 늘 떠 있는 사건 뒤에 서요).
        private static void CheckSave(WorkEventsSaveData data)
        {
            bool shaped = data.pending_days != null && data.pending_kinds != null && data.queue != null
                && data.pending_days.Count == data.pending_kinds.Count
                && data.pending_days.TrueForAll(day => day >= 0 && day < DaysPerYear)
                && data.pending_kinds.TrueForAll(IsKind) && data.queue.TrueForAll(IsKind);
            if (!shaped || !IsActiveValid(data) || !AreQueueDaysValid(data))
            {
                throw new ArgumentException("직장 사건 세이브의 값이 맞지 않아요.", nameof(data));
            }
        }

        /// <summary>한 해 안의 날(0~364)이거나 <see cref="UnknownDay"/>인지예요.</summary>
        public static bool IsDayOrUnknown(int day) => day >= UnknownDay && day < DaysPerYear;

        // 줄 선 사건의 날은 예전 세이브에 없어서 비어 있어도 돼요.
        private static bool AreQueueDaysValid(WorkEventsSaveData data) =>
            data.queue_days != null && (data.queue_days.Count == 0 || data.queue_days.Count == data.queue.Count)
            && data.queue_days.TrueForAll(IsDayOrUnknown);

        private static bool IsActiveValid(WorkEventsSaveData data)
        {
            return !data.has_active
                ? data.queue.Count == 0
                : IsKind(data.active_kind) && IsDayOrUnknown(data.active_day)
                    && data.active_remaining > 0f && data.active_remaining <= LifeSeconds;
        }

        private static bool IsKind(int kind) => Enum.IsDefined(typeof(WorkEventKind), kind);

        private void ActivateNext()
        {
            if (Active == null && _queue.Count > 0)
            {
                (int day, WorkEventKind kind) = _queue.Dequeue();
                Active = new WorkEvent(kind, day);
            }
        }

        private void Plan(WorkEventKind kind, int count, IRandom random, HashSet<int> taken)
        {
            for (int i = 0; i < count; i++)
            {
                int day = Math.Min(DaysPerYear - 1, Math.Max(0, (int)(random.NextDouble() * DaysPerYear)));
                for (int tries = 0; taken.Contains(day) && tries < DaysPerYear; tries++)
                {
                    day = (day + 1) % DaysPerYear;
                }

                taken.Add(day);
                _pending.Add((day, kind));
            }
        }
    }
}
