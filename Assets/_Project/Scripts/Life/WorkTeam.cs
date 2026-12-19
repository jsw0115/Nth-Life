using System;
using System.Collections.Generic;
using NthLife.DataModels;

namespace NthLife.Life
{
    /// <summary>팀원의 부서예요. 순서는 저장에 정수로 쓰이니 바꾸지 않아요.</summary>
    public enum Dept
    {
        None,
        Planning,
        Dev,
        Sales,
    }

    /// <summary>팀 장비예요. 순서는 저장에 쓰일 수 있으니 바꾸지 않아요.</summary>
    public enum Equipment
    {
        Monitor,
        Chair,
        Coffee,
    }

    /// <summary>팀원 한 명이에요 (이름과 부서).</summary>
    public sealed class TeamMember
    {
        public TeamMember(string name, Dept dept = Dept.None)
        {
            Name = name;
            Dept = dept;
        }

        public string Name { get; }

        public Dept Dept { get; internal set; }
    }

    /// <summary>일터 팀의 값 모델이에요: 팀원, 부서, 장비. WorkSession을 몰라요 (결정 561~564).</summary>
    public sealed class WorkTeam
    {
        private readonly List<TeamMember> _members = new List<TeamMember>();
        private int _equipmentMask;

        /// <summary>다음에 쓸 이름 번호예요. 이름은 쓰고 나면 다시 쓰지 않아요.</summary>
        public int NameCursor { get; private set; }

        public IReadOnlyList<TeamMember> Members => _members;

        public bool Has(Equipment equipment) => (_equipmentMask & (1 << (int)equipment)) != 0;

        /// <summary>이름 목록 순서대로 팀원을 한 명 더해요. 이미 3명이면 InvalidOperationException이에요.</summary>
        public TeamMember Hire()
        {
            if (_members.Count >= TeamRules.MaxMembers)
            {
                throw new InvalidOperationException("팀원은 최대 " + TeamRules.MaxMembers + "명이에요.");
            }

            var member = new TeamMember(TeamRules.s_names[NameCursor]);
            NameCursor = (NameCursor + 1) % TeamRules.s_names.Length;
            _members.Add(member);
            return member;
        }

        /// <summary>index번 팀원의 부서를 정해요. 번호나 부서가 틀리면 ArgumentOutOfRangeException이에요.</summary>
        public void Assign(int index, Dept dept)
        {
            if (index < 0 || index >= _members.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }

            if (!Enum.IsDefined(typeof(Dept), dept))
            {
                throw new ArgumentOutOfRangeException(nameof(dept));
            }

            _members[index].Dept = dept;
        }

        /// <summary>장비를 갖춰요. 이미 있으면 그대로예요.</summary>
        public void Buy(Equipment equipment)
        {
            if (!Enum.IsDefined(typeof(Equipment), equipment))
            {
                throw new ArgumentOutOfRangeException(nameof(equipment));
            }

            _equipmentMask |= 1 << (int)equipment;
        }

        /// <summary>팀원과 장비를 모두 비우고 이름 번호도 처음으로 돌려요 (새 일터).</summary>
        public void Clear()
        {
            _members.Clear();
            _equipmentMask = 0;
            NameCursor = 0;
        }

        /// <summary>저장 칸에 담아요. 이름은 담지 않고 순서로 다시 만들어요.</summary>
        public TeamSaveData ToSave()
        {
            var save = new TeamSaveData { equipment_mask = _equipmentMask, name_cursor = NameCursor };
            save.members_dept = new int[_members.Count];
            for (var i = 0; i < _members.Count; i++)
            {
                save.members_dept[i] = (int)_members[i].Dept;
            }

            return save;
        }

        /// <summary>
        /// 저장 값이 맞는지 봐요: 팀원 수 0~최대, 부서와 장비 비트가 정해진 값, 이름 번호가 이름 목록 안. null은 팀 없음이에요.
        /// </summary>
        public static bool IsValid(TeamSaveData save)
        {
            if (save == null)
            {
                return true;
            }

            bool shaped = save.members_dept != null && save.members_dept.Length <= TeamRules.MaxMembers
                && save.equipment_mask >= 0 && save.equipment_mask < 1 << Enum.GetValues(typeof(Equipment)).Length
                && save.name_cursor >= 0 && save.name_cursor < TeamRules.s_names.Length;
            return shaped && Array.TrueForAll(save.members_dept, dept => Enum.IsDefined(typeof(Dept), dept));
        }

        /// <summary>
        /// 저장 값으로 되살려요. 값이 틀리면 ArgumentException이고 아무것도 안 바꿔요. null이면 팀 없음이에요.
        /// 팀원 k번의 이름은 이름 번호에서 팀원 수만큼 거슬러 올라간 곳부터 차례로 이어요 (Hire와 같은 차례).
        /// </summary>
        public void Restore(TeamSaveData save)
        {
            if (!IsValid(save))
            {
                throw new ArgumentException("팀 세이브 값이 맞지 않아요.", nameof(save));
            }

            Clear();
            if (save == null)
            {
                return;
            }

            int first = save.name_cursor - save.members_dept.Length;
            for (var k = 0; k < save.members_dept.Length; k++)
            {
                _members.Add(new TeamMember(NameAt(first + k), (Dept)save.members_dept[k]));
            }

            _equipmentMask = save.equipment_mask;
            NameCursor = save.name_cursor;
        }

        /// <summary>연초 성과에 더할 값이에요: 팀원마다 (개발 3, 그 밖 2) + 모니터.</summary>
        public int PerformanceBonus
        {
            get
            {
                int sum = Has(Equipment.Monitor) ? TeamRules.MonitorPerformance : 0;
                foreach (TeamMember m in _members)
                {
                    sum += m.Dept == Dept.Dev ? TeamRules.DevPerformance : TeamRules.MemberPerformance;
                }

                return sum;
            }
        }

        public int PlanningCount => CountOf(Dept.Planning);

        public int SalesCount => CountOf(Dept.Sales);

        /// <summary>휴식 회복에 더할 퍼센트예요 (의자가 있을 때만).</summary>
        public int ChairRestPercent => Has(Equipment.Chair) ? TeamRules.ChairRestPercent : 0;

        // 이름 번호가 음수여도 목록 안으로 돌려요.
        private static string NameAt(int index) =>
            TeamRules.s_names[(index % TeamRules.s_names.Length + TeamRules.s_names.Length) % TeamRules.s_names.Length];

        private int CountOf(Dept dept)
        {
            int n = 0;
            foreach (TeamMember m in _members)
            {
                if (m.Dept == dept)
                {
                    n++;
                }
            }

            return n;
        }
    }
}
