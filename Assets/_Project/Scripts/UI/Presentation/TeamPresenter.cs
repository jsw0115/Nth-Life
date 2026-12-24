using System;
using System.Collections.Generic;
using System.Linq;
using NthLife.Life;
using UnityEngine;

namespace NthLife.UI
{
    /// <summary>
    /// 팀 카드에 보여 줄 값을 만들어요 (구현계획_팀부서장비 Task 5, 결정 561~568, 화면 명세 11-11). 회사 카드의 [팀]을 누르면
    /// 같은 카드 자리에 떠요. 버튼은 [고용], 팀원마다 하나(최대 3), 장비 3, [닫기]라서 딱 8개(MaxButtons)예요.
    /// 값은 읽기만 하고, 문구는 모두 초안이에요. 팀원 글자(이름·부서·피로)는 MemberLabel 하나에 모았어요.
    /// </summary>
    public static class TeamPresenter
    {
        private const string Dot = " · ";

        // 팀원 이름 목록(TeamRules.s_names) 차례의 그림 성별이에요.
        private static readonly string[] s_faces =
        {
            "female_worker", "male_worker", "female_worker", "male_worker", "male_worker", "female_worker",
        };

        /// <summary>가장 높은 직급은 대표실, 그 밖은 사무실이에요 (게시판 3-2-1).</summary>
        public static string OfficeScene(int level, int top, Career career = Career.Office) =>
            level >= top ? "company_ceo" : CareerTable.Of(career).Scene;

        /// <summary>직급에 따른 내 자리.</summary>
        public static Vector2 OfficeSeat(int level, int top) =>
            level >= top ? PixelScenes.CeoSeat : PixelScenes.RankSeat(level);

        /// <summary>그 자리의 이름이에요. OfficeSeat와 같은 기준이라 글과 장면이 어긋나지 않아요 (게시판 75).</summary>
        public static string SeatName(int level, int top, string topRoom = "대표실") => level >= top ? topRoom
            : level >= PixelScenes.LeadLevel ? "팀장석" : level >= PixelScenes.WindowLevel ? "창가 자리" : "신입석";

        private static PixelScenes.Person Boss(PixelLook look) => new PixelScenes.Person
        {
            who = "female_worker", name = "상사", look = look, spot = PixelScenes.BossSeat, action = "type",
        };

        /// <summary>
        /// 사무실 사람: 상사(대표실에는 없음)와 팀원(최대 셋). 상사는 사건 카드의 그 모습(bossLook)이고, 팀원 얼굴은 이름으로
        /// 정해서 저장하지 않아요.
        /// </summary>
        public static PixelScenes.Person[] Office(
            int level, int top, IReadOnlyList<TeamMember> team, PixelLook bossLook = null)
        {
            bool boss = level < top;
            Vector2[] spots = boss ? PixelScenes.JuniorSeats(level) : PixelScenes.CeoSpots;
            var people = new List<PixelScenes.Person>();
            if (boss)
            {
                people.Add(Boss(bossLook));
            }

            for (int i = 0; i < team.Count && i < spots.Length; i++)
            {
                people.Add(new PixelScenes.Person
                {
                    who = s_faces[team[i].NameIndex % s_faces.Length], name = team[i].Name, spot = spots[i],
                    action = boss ? "type" : "idle",
                });
            }

            return people.ToArray();
        }

        /// <summary>
        /// 팀 카드예요. 안내 줄은 팀원 수·해 시작 실적 보너스, 장비(산 것은 ✓)예요. 고용이 막히면 까닭을 [고용 불가 · …] 버튼 글자에 적어요.
        /// 팀원 버튼은 누르면 부서를 고르는 카드예요 (부서는 과장·시니어부터).
        /// </summary>
        public static WorkCardData Card(
            WorkSession work, Action hire, Action<int> dept, Action<Equipment> buy, Action close)
        {
            var buttons = new List<CardButton>
            {
                WorkEventPresenter.Button(HireLabel(work), hire, work.CanHire),
            };
            for (var i = 0; i < work.Team.Members.Count; i++)
            {
                int index = i;
                buttons.Add(WorkEventPresenter.Button(
                    MemberLabel(work, index), () => dept(index), work.CanAssign(index)));
            }

            foreach (Equipment equipment in Enum.GetValues(typeof(Equipment)))
            {
                buttons.Add(EquipmentButton(work, equipment, buy));
            }

            buttons.Add(WorkEventPresenter.Button("닫기", close));
            return new WorkCardData { Title = "우리 팀", Message = Message(work), Buttons = buttons };
        }

        /// <summary>
        /// 업무함에서 연 사건 카드에 [후배에게 맡기기](후배가 있을 때)·[동료에게 부탁하기]를 [나중에] 위에 넣어요 (게시판 74).
        /// </summary>
        public static void AddHelpers(
            WorkCardData card, WorkSession work, InboxItem item, Action delegateWork, Action ask)
        {
            if (!WorkSession.CanHandOver(item.Kind))
            {
                return;
            }

            var helpers = new List<CardButton>();
            if (work.Team.Members.Count > 0)
            {
                bool free = work.Team.Members.Any(m => m.Fatigue < TeamRules.MaxDelegatedFatigue);
                helpers.Add(WorkEventPresenter.Button(
                    free ? "후배에게 맡기기" : "후배에게 맡기기 · 모두 지쳤어요", delegateWork, free));
            }

            bool can = work.CanAskColleague(item);
            helpers.Add(WorkEventPresenter.Button(can ? "동료에게 부탁하기" : "동료에게 부탁하기 · 갚기 전", ask, can));
            card.Buttons.InsertRange(card.Buttons.Count - 1, helpers);
        }

        /// <summary>누구에게 맡길지 고르는 카드예요. 고른 팀원의 이름 번호를 넘겨요.</summary>
        public static WorkCardData PickJunior(WorkSession work, InboxItem item, Action<int> pick, Action back)
        {
            List<CardButton> buttons = work.Team.Members.Select(member => WorkEventPresenter.Button(
                JuniorLabel(member, item.Kind), () => pick(member.NameIndex),
                member.Fatigue < TeamRules.MaxDelegatedFatigue)).ToList();
            buttons.Add(WorkEventPresenter.Button("뒤로", back));
            return new WorkCardData
            {
                Title = "누구에게 맡길까요?",
                Message = "맡기면 그 후배 피로가 +1이에요\n맞는 부서면 보상의 4분의 3을 받아요\n"
                    + $"피로 {TeamRules.MaxDelegatedFatigue}이면 더 못 맡겨요",
                Buttons = buttons,
            };
        }

        /// <summary>고용 확인 카드예요 (게시판 74): 돈이 얼마 드는지 먼저 보여 줘요.</summary>
        public static WorkCardData HireConfirm(WorkSession work, Action hire, Action cancel) => new WorkCardData
        {
            Title = "팀원을 뽑을까요?",
            Message = $"월급 {TeamRules.HireMonths}달치 {UiText.Won(work.HireCost)}이 들어요",
            Buttons = new List<CardButton>
            {
                WorkEventPresenter.Button("뽑기", hire), WorkEventPresenter.Button("그만두기", cancel),
            },
        };

        private static string JuniorLabel(TeamMember member, WorkEventKind kind)
        {
            string dept = member.Dept == Dept.None ? "부서 없음" : UiText.DeptName(member.Dept);
            string share = member.Fatigue >= TeamRules.MaxDelegatedFatigue ? "지쳤어요"
                : TeamRules.Matches(member.Dept, kind) ? "4분의 3" : "절반";
            return $"{member.Name}{Dot}{dept}{Dot}피로 {member.Fatigue}{Dot}{share}";
        }

        /// <summary>부서를 고르는 카드예요 (결정 664). 올해 이미 바꿨으면 다른 부서를 끄고 까닭을 적어요.</summary>
        public static WorkCardData PickDept(WorkSession work, int index, Action<Dept> pick, Action back)
        {
            TeamMember member = work.Team.Members[index];
            List<CardButton> buttons = new[] { Dept.Planning, Dept.Dev, Dept.Sales }.Select(dept =>
                WorkEventPresenter.Button(dept == member.Dept ? UiText.DeptName(dept) + Dot + "지금" : UiText.DeptName(dept),
                    () => pick(dept), dept != member.Dept && !member.Moved)).ToList();
            buttons.Add(WorkEventPresenter.Button("뒤로", back));
            return new WorkCardData
            {
                Title = $"{member.Name}의 부서",
                Message = member.Moved ? "올해는 이미 한 번 바꿨어요\n내년에 다시 바꿀 수 있어요"
                    : "부서는 한 해에 한 번 바꿀 수 있어요\n처음 정할 때는 세지 않아요",
                Buttons = buttons,
            };
        }

        // 팀원 버튼 글자: "민지 · 개발 › 피로 2". 부서 직급 전에는 언제 정하는지 적어요 (게시판 74). 피로가 가득 차면 사직서가 와요.
        private static string MemberLabel(WorkSession work, int index)
        {
            TeamMember member = work.Team.Members[index];
            string dept = member.Dept != Dept.None ? UiText.DeptName(member.Dept)
                : work.CanAssign(index) ? "부서 없음"
                : $"부서는 {Rank(work, TeamRules.DeptLevel)}부터";
            return $"{member.Name}{Dot}{dept} › 피로 {member.Fatigue}";
        }

        private static CardButton EquipmentButton(WorkSession work, Equipment equipment, Action<Equipment> buy)
        {
            string name = UiText.EquipmentName(equipment);
            string tail = work.Team.Has(equipment) ? "산 것" : UiText.Won(work.EquipmentCost(equipment));
            return WorkEventPresenter.Button($"{name}{Dot}{tail}", () => buy(equipment), work.CanBuy(equipment));
        }

        // 막혔으면 까닭을 버튼 글자에 바로 적어요 (직급 → 가득 → 돈 차례). 안내 줄을 늘리지 않아 여덟 버튼이 찬 카드도 한 화면에 들어가요.
        private static string HireLabel(WorkSession work)
        {
            return work.CanHire ? $"고용{Dot}{UiText.Won(work.HireCost)}" : $"고용 불가{Dot}{HireReason(work)}";
        }

        private static string HireReason(WorkSession work)
        {
            if (work.Resigned || work.IsRetired)
            {
                return "재직 아님";
            }

            if (work.Level < TeamRules.HireLevel)
            {
                return "직급 부족";
            }

            return work.Team.Members.Count >= TeamRules.MaxMembers ? "팀원 가득" : "돈 부족";
        }

        // 안내 줄: 팀원 수와 해 시작 실적 보너스, 장비(산 것은 ✓). 이름과 부서는 팀원 버튼에 있어요. 부서 직급 제한은 팀원 버튼이
        // 꺼진 것으로 알려요: 안내 줄을 더하면 여덟 버튼이 찬 카드가 360x640에서 넘쳐요.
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
            IEnumerable<string> names = Enum.GetValues(typeof(Equipment)).Cast<Equipment>()
                .Select(e => UiText.EquipmentName(e, true) + (team.Has(e) ? " ✓" : string.Empty));
            return string.Join(Dot, names);
        }

        private static void AddDetails(WorkSession work, List<string> lines)
        {
            if (work.Level < TeamRules.HireLevel)
            {
                lines.Add($"고용은 {Rank(work, TeamRules.HireLevel)}부터 할 수 있어요");
            }
            else if (!work.CanHire && work.Team.Members.Count < TeamRules.MaxMembers)
            {
                lines.Add($"고용 비용 {UiText.Won(work.HireCost)}");
            }
        }

        private static string Rank(WorkSession work, int level) => WorkRules.RankName(work.Career, level);
    }
}
