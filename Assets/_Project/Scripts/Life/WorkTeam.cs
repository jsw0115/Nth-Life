using System;
using System.Collections.Generic;
using System.Linq;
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

    /// <summary>팀원 한 명이에요 (이름·부서·피로). 이름은 이름 목록(<c>TeamRules.s_names</c>)의 번호로 정해요.</summary>
    public sealed class TeamMember
    {
        public TeamMember(int nameIndex, Dept dept = Dept.None, int fatigue = 0)
        {
            NameIndex = nameIndex;
            Dept = dept;
            Fatigue = fatigue;
        }

        /// <summary>이름 목록에서의 번호예요. 팀원이 떠나도 다른 팀원의 이름이 안 바뀌게 저장해요.</summary>
        public int NameIndex { get; }

        public string Name => TeamRules.s_names[NameIndex];

        public Dept Dept { get; internal set; }

        /// <summary>피로예요 (0~<c>TeamRules.FatigueMax</c>). 가득 차면 사직서를 내요.</summary>
        public int Fatigue { get; internal set; }

        /// <summary>지금까지 맡긴 일의 수예요. 사직서 글이 달라져요 (게시판 74).</summary>
        public int Delegated { get; internal set; }

        /// <summary>올해 부서를 바꿨는지예요. 해가 바뀌면 다시 바꿀 수 있어요 (결정 664).</summary>
        public bool Moved { get; internal set; }
    }

    /// <summary>일터 팀의 값 모델이에요: 팀원, 부서, 장비. WorkSession을 몰라요 (결정 561~564).</summary>
    public sealed class WorkTeam
    {
        private static readonly int s_equipmentLimit = 1 << Enum.GetValues(typeof(Equipment)).Length;
        private readonly List<TeamMember> _members = new List<TeamMember>();
        private int _equipmentMask;

        /// <summary>커피머신이 있을 때 피로를 안 올리고 지나간 해 수예요 (0~<c>TeamRules.CoffeeYears</c>-1).</summary>
        public int CoffeeTick { get; private set; }

        /// <summary>다음에 쓸 이름 번호예요. 이름이 떨어지면 처음부터 다시 쓰고, 지금 있는 팀원의 이름은 건너뛰어요.</summary>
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

            // 맡길 때 이름 번호로 사람을 찾아서 같은 이름이 둘이면 안 돼요 (이름이 최대 인원보다 많아 늘 멈춰요).
            while (IndexOf(NameCursor) >= 0)
            {
                NameCursor = (NameCursor + 1) % TeamRules.s_names.Length;
            }

            var member = new TeamMember(NameCursor);
            NameCursor = (NameCursor + 1) % TeamRules.s_names.Length;
            _members.Add(member);
            return member;
        }

        /// <summary>index번 팀원의 부서를 정해요. 번호나 부서가 틀리면 ArgumentOutOfRangeException이에요.</summary>
        public void Assign(int index, Dept dept)
        {
            CheckIndex(index);
            if (!Enum.IsDefined(typeof(Dept), dept))
            {
                throw new ArgumentOutOfRangeException(nameof(dept));
            }

            TeamMember member = _members[index];
            member.Moved |= member.Dept != Dept.None && member.Dept != dept;
            member.Dept = dept;
        }

        /// <summary>index번 팀원에게 일을 맡겨요: 피로 +1(가득 차면 그대로)이고 맡긴 수를 세요. 번호가 틀리면 예외예요.</summary>
        public void Delegate(int index)
        {
            CheckIndex(index);
            TeamMember member = _members[index];
            member.Fatigue = Math.Min(TeamRules.FatigueMax, member.Fatigue + 1);
            member.Delegated++;
        }

        /// <summary>그 이름 번호 팀원의 번호예요. 떠났으면 -1이에요.</summary>
        public int IndexOf(int nameIndex) => _members.FindIndex(m => m.NameIndex == nameIndex);

        /// <summary>장비를 갖춰요. 이미 있으면 그대로예요.</summary>
        public void Buy(Equipment equipment)
        {
            if (!Enum.IsDefined(typeof(Equipment), equipment))
            {
                throw new ArgumentOutOfRangeException(nameof(equipment));
            }

            _equipmentMask |= 1 << (int)equipment;
        }

        /// <summary>피로가 가득 찬(사직서를 낼) 팀원이에요. 고용한 차례대로예요.</summary>
        public IReadOnlyList<TeamMember> ResigningMembers() =>
            _members.FindAll(m => m.Fatigue >= TeamRules.FatigueMax);

        /// <summary>사직서를 낼 첫 팀원의 번호예요. 없으면 -1이에요.</summary>
        public int ResigningIndex() => _members.FindIndex(m => m.Fatigue >= TeamRules.FatigueMax);

        /// <summary>
        /// 한 해가 끝났어요: 팀원 피로가 모두 +1(가득 차면 그대로)이에요. 커피머신이 있으면 두 해에 한 번만 올려요.
        /// 팀원이 없으면 커피머신도 해를 세지 않아요 (쉴 사람이 없는 기계는 나이를 안 먹어요, R7).
        /// </summary>
        public void EndYear()
        {
            if (_members.Count == 0)
            {
                return;
            }

            _members.ForEach(m => m.Moved = false);
            if (Has(Equipment.Coffee) && ++CoffeeTick < TeamRules.CoffeeYears)
            {
                return;
            }

            CoffeeTick = 0;
            foreach (TeamMember m in _members)
            {
                m.Fatigue = Math.Min(TeamRules.FatigueMax, m.Fatigue + TeamRules.FatiguePerYear);
            }
        }

        /// <summary>[면담]: index번 팀원의 피로를 줄여요 (0 아래로는 안 내려가요). 번호가 틀리면 ArgumentOutOfRangeException이에요.</summary>
        public void Interview(int index)
        {
            CheckIndex(index);
            TeamMember member = _members[index];
            member.Fatigue = Math.Max(0, member.Fatigue + TeamRules.InterviewFatigue);
        }

        /// <summary>index번 팀원이 떠나요. 다른 팀원 이름과 NameCursor는 그대로예요. 번호가 틀리면 ArgumentOutOfRangeException이에요.</summary>
        public void Remove(int index)
        {
            CheckIndex(index);
            _members.RemoveAt(index);
        }

        /// <summary>팀원과 장비를 모두 비우고 이름 번호와 커피 카운트도 처음으로 돌려요 (새 일터).</summary>
        public void Clear()
        {
            _members.Clear();
            _equipmentMask = 0;
            NameCursor = 0;
            CoffeeTick = 0;
        }

        /// <summary>저장 칸에 담아요. 이름은 글자 대신 이름 번호로 담아요.</summary>
        public TeamSaveData ToSave() => new TeamSaveData
        {
            equipment_mask = _equipmentMask,
            name_cursor = NameCursor,
            coffee_tick = CoffeeTick,
            members_dept = _members.ConvertAll(m => (int)m.Dept).ToArray(),
            members_fatigue = _members.ConvertAll(m => m.Fatigue).ToArray(),
            members_name_index = _members.ConvertAll(m => m.NameIndex).ToArray(),
            members_delegated = _members.ConvertAll(m => m.Delegated).ToArray(),
            members_moved = _members.ConvertAll(m => m.Moved ? 1 : 0).ToArray(),
        };

        /// <summary>
        /// 저장 값이 맞는지 봐요: 팀원 수 0~최대, 부서와 장비 비트가 정해진 값, 이름 번호가 이름 목록 안, 커피 카운트 범위.
        /// 피로·이름 번호·부서 바꿈 배열은 null이나 빈 배열이면 예전 세이브라 괜찮고, 있으면 팀원 수와 같고 범위 안이어야 해요.
        /// 맡긴 수는 글에만 쓰여서 보지 않아요. null은 팀 없음이에요.
        /// </summary>
        public static bool IsValid(TeamSaveData save)
        {
            if (save == null)
            {
                return true;
            }

            bool shaped = save.members_dept != null && save.members_dept.Length <= TeamRules.MaxMembers
                && save.equipment_mask >= 0 && save.equipment_mask < s_equipmentLimit
                && save.name_cursor >= 0 && save.name_cursor < TeamRules.s_names.Length
                && save.coffee_tick >= 0 && save.coffee_tick < TeamRules.CoffeeYears;
            return shaped && Array.TrueForAll(save.members_dept, dept => Enum.IsDefined(typeof(Dept), dept))
                && Fits(save.members_fatigue, save.members_dept.Length, TeamRules.FatigueMax)
                && Fits(save.members_name_index, save.members_dept.Length, TeamRules.s_names.Length - 1)
                && Fits(save.members_moved, save.members_dept.Length, 1);
        }

        // 빈 배열(예전 세이브)이거나, 팀원 수와 같은 길이에 값이 0~max예요.
        private static bool Fits(int[] values, int count, int max) => values == null || values.Length == 0
            || (values.Length == count && Array.TrueForAll(values, v => v >= 0 && v <= max));

        // 칸이 비었으면(예전 세이브) 없을 때 값을 써요.
        private static int At(int[] values, int k, int fallback) =>
            values != null && values.Length > 0 ? values[k] : fallback;

        /// <summary>
        /// 저장 값으로 되살려요. 값이 틀리면 ArgumentException이고 아무것도 안 바꿔요. null이면 팀 없음이에요.
        /// 이름 번호 칸이 없는 예전 세이브는 팀원 k번의 이름을 이름 번호에서 팀원 수만큼 거슬러 올라간 곳부터 차례로
        /// 이어요 (Hire와 같은 차례). 피로 칸이 없으면 모두 0이에요.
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

            for (var k = 0; k < save.members_dept.Length; k++)
            {
                _members.Add(RestoreMember(save, k));
            }

            CoffeeTick = save.coffee_tick;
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

        // 저장 칸에서 k번 팀원을 만들어요. 이름 번호 칸이 비었으면 Hire와 같은 차례로 거슬러 올라가 이어요.
        private static TeamMember RestoreMember(TeamSaveData save, int k)
        {
            int first = save.name_cursor - save.members_dept.Length;
            int name = At(save.members_name_index, k, WrapName(first + k));
            var member = new TeamMember(name, (Dept)save.members_dept[k], At(save.members_fatigue, k, 0));
            int[] delegated = save.members_delegated;
            member.Delegated = delegated != null && k < delegated.Length ? Math.Max(0, delegated[k]) : 0;
            member.Moved = At(save.members_moved, k, 0) > 0;
            return member;
        }

        // 이름 번호가 음수여도 목록 안으로 돌려요.
        private static int WrapName(int index) =>
            (index % TeamRules.s_names.Length + TeamRules.s_names.Length) % TeamRules.s_names.Length;

        private void CheckIndex(int index)
        {
            if (index < 0 || index >= _members.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }
        }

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
