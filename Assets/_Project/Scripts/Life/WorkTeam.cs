using System;
using System.Collections.Generic;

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
