using System;
using System.Collections.Generic;
using System.Linq;
using NthLife.Life;

namespace NthLife.UI
{
    /// <summary>
    /// 팀 카드에 보여 줄 값을 만들어요 (구현계획_팀부서장비 Task 5, 결정 561~568, 화면 명세 11-11). 회사 카드의 [팀]을 누르면
    /// 같은 카드 자리에 떠요. 버튼은 [고용], 팀원마다 하나(최대 3), 장비 3, [닫기]라서 딱 8개(MaxButtons)예요.
    /// 값은 읽기만 하고, 문구는 모두 초안이에요. 묶음 B가 팀원 줄에 피로를 더할 수 있게 팀원 글자는 MemberLabel 하나에 모았어요.
    /// </summary>
    public static class TeamPresenter
    {
        private const string Dot = " · ";

        /// <summary>
        /// 팀 카드예요. 안내 줄은 팀원 수·해 시작 실적 보너스, 장비(산 것은 ✓)예요. 고용이 막히면 까닭을 [고용 불가 · …] 버튼 글자에 적어요.
        /// 팀원 버튼은 누르면 부서가 없음 → 기획 → 개발 → 영업 → 없음으로 돌아요 (부서는 과장·시니어부터).
        /// </summary>
        public static WorkCardData Card(
            WorkSession work, Action hire, Action<int> cycle, Action<Equipment> buy, Action close)
        {
            var buttons = new List<CardButton>
            {
                WorkEventPresenter.Button(HireLabel(work), hire, work.CanHire),
            };
            for (var i = 0; i < work.Team.Members.Count; i++)
            {
                int index = i;
                buttons.Add(WorkEventPresenter.Button(
                    MemberLabel(work.Team.Members[i]) + " ›", () => cycle(index), work.CanAssign(index)));
            }

            foreach (Equipment equipment in Enum.GetValues(typeof(Equipment)))
            {
                buttons.Add(EquipmentButton(work, equipment, buy));
            }

            buttons.Add(WorkEventPresenter.Button("닫기", close));
            return new WorkCardData { Title = "우리 팀", Message = Message(work), Buttons = buttons };
        }

        /// <summary>팀원 버튼을 눌렀을 때 다음 부서예요: 없음 → 기획 → 개발 → 영업 → 없음.</summary>
        public static Dept NextDept(Dept dept)
        {
            int count = Enum.GetValues(typeof(Dept)).Length;
            return (Dept)(((int)dept + 1) % count);
        }

        private static string MemberLabel(TeamMember member) => member.Name + Dot + UiText.DeptName(member.Dept);

        private static CardButton EquipmentButton(WorkSession work, Equipment equipment, Action<Equipment> buy)
        {
            string name = UiText.EquipmentName(equipment);
            string tail = work.Team.Has(equipment) ? "산 것" : UiText.Money(work.EquipmentCost(equipment));
            return WorkEventPresenter.Button($"{name}{Dot}{tail}", () => buy(equipment), work.CanBuy(equipment));
        }

        // 막혔으면 까닭을 버튼 글자에 바로 적어요 (직급 → 가득 → 돈 차례). 안내 줄을 늘리지 않아 여덟 버튼이 찬 카드도 한 화면에 들어가요.
        private static string HireLabel(WorkSession work)
        {
            return work.CanHire ? $"고용{Dot}{UiText.Money(work.HireCost)}" : $"고용 불가{Dot}{HireReason(work)}";
        }

        private static string HireReason(WorkSession work)
        {
            if (work.Level < TeamRules.HireLevel)
            {
                return "직급 부족";
            }

            return work.Team.Members.Count >= TeamRules.MaxMembers ? "팀원 가득" : "돈 부족";
        }

        // 안내 줄: 팀원 수와 해 시작 실적 보너스, 장비(산 것은 ✓). 이름과 부서는 팀원 버튼에 있어요. 자세한 까닭은 그 아래 줄이에요.
        private static string Message(WorkSession work)
        {
            WorkTeam team = work.Team;
            string members = team.Members.Count == 0 ? "팀원 없음" : $"팀원 {team.Members.Count}/{TeamRules.MaxMembers}명";
            var lines = new List<string>
            {
                $"{members}{Dot}해 시작 실적 {UiText.Signed(team.PerformanceBonus)}", EquipmentLine(team),
            };
            AddDetails(work, lines);
            return string.Join("\n", lines);
        }

        private static string EquipmentLine(WorkTeam team)
        {
            string[] names = { "듀얼 모니터", "의자", "커피머신" };
            return string.Join(Dot, names.Select((n, i) => team.Has((Equipment)i) ? n + " ✓" : n));
        }

        private static void AddDetails(WorkSession work, List<string> lines)
        {
            if (work.Level < TeamRules.HireLevel)
            {
                lines.Add($"고용은 {Rank(work, TeamRules.HireLevel)}부터 할 수 있어요");
            }
            else if (!work.CanHire && work.Team.Members.Count < TeamRules.MaxMembers)
            {
                lines.Add($"고용 비용 {UiText.Money(work.HireCost)}");
            }

            if (work.Team.Members.Count > 0 && !work.CanAssign(0))
            {
                lines.Add($"부서는 {Rank(work, TeamRules.DeptLevel)}부터 정해요");
            }
        }

        private static string Rank(WorkSession work, int level) => WorkRules.RankName(work.Career, level);
    }
}
