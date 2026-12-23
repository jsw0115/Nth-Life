using System;
using System.Collections.Generic;

namespace NthLife.Life
{
    /// <summary>업무함에 쌓인 일 하나예요 (구현설계_고객게시판 3-2-2).</summary>
    public sealed class InboxItem
    {
        /// <summary>맡은 사람이 없다는 표시예요.</summary>
        public const int Nobody = -1;

        /// <summary>종류, 원래 날짜, 맡은 사람을 받아 만들어요.</summary>
        public InboxItem(WorkEventKind kind, int day, int assignee = Nobody)
        {
            Kind = kind;
            Day = day;
            Assignee = assignee;
        }

        /// <summary>일의 종류.</summary>
        public WorkEventKind Kind { get; }

        /// <summary>원래 온 날 (한 해 안 0~364). 날짜를 모르는 예전 세이브의 일은 <see cref="WorkEvents.UnknownDay"/>예요.</summary>
        public int Day { get; }

        /// <summary>맡은 팀원의 이름 번호(<c>TeamMember.NameIndex</c>)예요. 없으면 <see cref="Nobody"/>예요 (맡기기는 Task 3).</summary>
        public int Assignee { get; }
    }

    /// <summary>
    /// 놓친 회사 일을 벌점 없이 쌓아 두는 업무함이에요 (게시판 48·72, 결정 580). 날짜 순서로 들고 있고, 규칙(무엇을 넣고, 늦게 하면
    /// 얼마를 받는지)은 WorkSession.Inbox.cs에 있어요.
    /// </summary>
    public sealed class WorkInbox
    {
        private readonly List<InboxItem> _items = new List<InboxItem>();

        /// <summary>쌓인 일 (날짜 순서).</summary>
        public IReadOnlyList<InboxItem> Items => _items;

        /// <summary>쌓인 일의 수.</summary>
        public int Count => _items.Count;

        /// <summary>일을 날짜 차례에 맞춰 넣어요. 같은 날이면 먼저 온 것 뒤예요.</summary>
        public void Add(InboxItem item)
        {
            if (item == null)
            {
                throw new ArgumentNullException(nameof(item));
            }

            int later = _items.FindIndex(other => other.Day > item.Day);
            _items.Insert(later < 0 ? _items.Count : later, item);
        }

        /// <summary>그 일을 꺼내고 true예요. 이미 꺼냈으면 false라 같은 일을 두 번 처리하지 못해요.</summary>
        public bool Remove(InboxItem item) => _items.Remove(item);

        /// <summary>동료에게 갚을 부탁이 있는지예요. 갚기 전에는 다시 부탁하지 못해요 (E-04).</summary>
        public bool OwesFavor => _items.Exists(item => item.Kind == WorkEventKind.ColleagueFavor);

        /// <summary>연말 정리·결산에서는 동료의 부탁만 남기고 비워요 (E-04).</summary>
        public void ClearKeepingFavor() => _items.RemoveAll(item => item.Kind != WorkEventKind.ColleagueFavor);

        /// <summary>모두 비워요 (이직·사직·정년).</summary>
        public void Clear() => _items.Clear();
    }
}
