using System;
using System.Linq;
using NthLife.DataModels;
using NthLife.Gauges;

namespace NthLife.Life
{
    /// <summary>
    /// 직장 단계의 팀 쪽이에요 (구현계획_팀부서장비 Task 2, 결정 561~568). 팀원·부서·장비는 WorkTeam이 들고, 여기서는
    /// 직급·돈·재직 검사와 효과(올해 실적·해 시작 값·평판·성과급)를 이어요. 막히면 false를 돌려주고 아무것도 바꾸지 않아요.
    /// 팀은 이직·사직하면 비워요 (T9). 육아휴직·휴직·병원에서는 그대로예요.
    /// </summary>
    public sealed partial class WorkSession
    {
        /// <summary>일터 팀이에요 (팀원·부서·장비).</summary>
        public WorkTeam Team { get; } = new WorkTeam();

        /// <summary>의자가 휴식 회복에 더하는 퍼센트예요. 장비가 없으면 0이에요. 컨트롤러가 읽어요 (결정 564).</summary>
        public int TeamChairPercent => Team.ChairRestPercent;

        /// <summary>지금 월급으로 셈한 팀원 고용 비용이에요.</summary>
        public long HireCost => TeamRules.HireCost(MonthlyPay);

        /// <summary>지금 월급으로 셈한 장비 값이에요.</summary>
        public long EquipmentCost(Equipment equipment) => TeamRules.EquipmentCost(equipment, MonthlyPay);

        // 일하는 중인지예요 (사직한 뒤·정년 뒤·입사 전이면 아니에요).
        private bool IsEmployed => _attached && !IsRetired && !Resigned;

        /// <summary>팀원을 고용할 수 있는지: 일하는 중, 직급, 자리, 돈 순서로 봐요 (결정 561·562).</summary>
        public bool CanHire => IsEmployed && Level >= TeamRules.HireLevel
            && Team.Members.Count < TeamRules.MaxMembers && _school.Money >= HireCost;

        /// <summary>팀원을 고용해요. 돈을 내고 올해 실적에도 바로 더해요 (T6). 막히면 false예요.</summary>
        public bool Hire()
        {
            if (!CanHire)
            {
                return false;
            }

            _school.AddMoney(-HireCost);
            Team.Hire();
            AddPerformance(TeamRules.MemberPerformance);
            return true;
        }

        /// <summary>그 번호 팀원에게 부서를 정해 줄 수 있는지: 일하는 중, 직급, 번호 순서로 봐요 (결정 561).</summary>
        public bool CanAssign(int index) => IsEmployed && Level >= TeamRules.DeptLevel
            && index >= 0 && index < Team.Members.Count;

        /// <summary>
        /// 부서를 정해요. 돈은 안 들고, 바꾸기는 후배마다 한 해에 한 번이에요 (결정 664). 막히거나 부서가 틀리면 false예요.
        /// </summary>
        public bool Assign(int index, Dept dept)
        {
            if (!CanAssign(index) || !System.Enum.IsDefined(typeof(Dept), dept)
                || (Team.Members[index].Moved && Team.Members[index].Dept != dept))
            {
                return false;
            }

            Team.Assign(index, dept);
            return true;
        }

        /// <summary>장비를 살 수 있는지: 일하는 중, 아직 없음, 돈 순서로 봐요. 직급은 안 봐요 (T5, 결정 564).</summary>
        public bool CanBuy(Equipment equipment) => IsEmployed && !Team.Has(equipment)
            && _school.Money >= EquipmentCost(equipment);

        /// <summary>장비를 사요. 돈을 내고, 모니터면 올해 실적에도 바로 더해요 (T6). 막히면 false예요.</summary>
        public bool Buy(Equipment equipment)
        {
            if (!CanBuy(equipment))
            {
                return false;
            }

            _school.AddMoney(-EquipmentCost(equipment));
            Team.Buy(equipment);
            if (equipment == Equipment.Monitor)
            {
                AddPerformance(TeamRules.MonitorPerformance);
            }

            return true;
        }

        /// <summary>사직서를 낸(피로가 가득 찬) 첫 팀원의 번호예요. 없으면 -1이에요.</summary>
        public int ResigningIndex => Team.ResigningIndex();

        /// <summary>[송별회] 비용이에요: 지금 월급 0.5개월분이에요 (결정 565).</summary>
        public long FarewellCost => TeamRules.FarewellCost(MonthlyPay);

        /// <summary>[면담]을 할 수 있는지: 일하는 중이고 사직서를 낸 팀원이 있어야 해요.</summary>
        public bool CanInterview => IsEmployed && ResigningIndex >= 0;

        /// <summary>[면담]: 내 멘탈이 줄고 그 팀원의 피로가 줄어요. 팀원은 남아요. 막히면 false예요 (결정 565).</summary>
        public bool Interview(InboxItem late = null)
        {
            if (!CanInterview || !Take(late))
            {
                return false;
            }

            WorkRules.AddSurvival(_school, GaugeType.Mental, TeamRules.InterviewMental);
            Team.Interview(ResigningIndex);
            return true;
        }

        /// <summary>[송별회]를 할 수 있는지: 면담과 같고, 돈이 비용 이상이어야 해요.</summary>
        public bool CanFarewell => CanInterview && _school.Money >= FarewellCost;

        /// <summary>[송별회]: 돈을 내고 팀원이 떠나며 평판이 올라요(업무함에서 늦게 하면 절반). 막히면 false예요 (결정 565).</summary>
        public bool Farewell(InboxItem late = null)
        {
            if (!CanFarewell || !Take(late))
            {
                return false;
            }

            _school.AddMoney(-FarewellCost);
            Team.Remove(ResigningIndex);
            Reputation = Clamp100(Reputation + WorkRules.Gain(TeamRules.FarewellReputation, late != null));
            return true;
        }

        /// <summary>
        /// 연말까지 사직서에 답이 없었어요: 그 팀원이 조용히 떠나요. 돈·평판은 그대로예요 (D-05). 떠난 팀원의 이름을 돌려주고,
        /// 사직서를 낸 팀원이 이미 없으면(팀이 비었어요) 아무것도 안 하고 null이에요.
        /// </summary>
        public string MissResignation()
        {
            int index = ResigningIndex;
            if (index < 0)
            {
                return null;
            }

            string name = Team.Members[index].Name;
            Team.Remove(index);
            return name;
        }

        // 해 시작에 기획 팀원마다 평판을 올려요 (0~100에서 멈춰요).
        private void RaiseTeamReputation() =>
            Reputation = Clamp100(Reputation + Team.PlanningCount * TeamRules.PlanningReputation);

        // 연말에 팀원 피로를 올려요 (커피머신은 두 해에 한 번). 사직·정년 결산이면 이 뒤에 팀을 비워요 (결정 565).
        private void EndTeamYear() => Team.EndYear();

        private string[] JuniorNames() => Team.Members.Select(member => member.Name).ToArray();

        // 해 시작에 피로가 가득 찬 팀원마다 사직서를 하나씩 줄 세워요. 앞 해의 사직서는 업무함 정리로 이미 비었어요
        // (PlanYear도 비워요). 팀이 없으면 아무것도 안 세워요. 육아 칸으로 시작하는 해면 휴직 뒤에 떠요.
        private void ScheduleTeamResignations()
        {
            for (var i = 0; i < Team.ResigningMembers().Count; i++)
            {
                Events.Schedule(WorkEventKind.TeamResignation, 0);
            }
        }

        // ---- 저장·불러오기 (life.work_life.team) ----

        private void TeamToSave(WorkLifeSaveData life) => life.team = Team.ToSave();

        // 값이 맞고, 팀이나 장비는 일터에 붙어 있을 때만 있고, 0이 아닌 부서는 부서 직급 이상일 때만 있어요 (T9).
        private static void CheckTeamSave(CareerData career, WorkLifeSaveData life)
        {
            TeamSaveData team = life.team;
            bool valid = WorkTeam.IsValid(team);
            bool hasTeam = valid && team != null && (team.members_dept.Length > 0 || team.equipment_mask != 0);
            bool hasDept = hasTeam && Array.Exists(team.members_dept, dept => dept != (int)Dept.None);
            if (!valid || (hasTeam && !career.attached) || (hasDept && career.level < TeamRules.DeptLevel))
            {
                throw new ArgumentException("직장 세이브의 팀 값이 맞지 않아요.", nameof(life));
            }
        }

        private void RestoreTeam(WorkLifeSaveData life) => Team.Restore(life.team);
    }
}
