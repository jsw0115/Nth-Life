using System;
using System.Collections.Generic;

namespace NthLife.DataModels
{
    /// <summary>
    /// 입사 때 정해진 값이에요 (<c>life.work_start</c>, <c>WorkStart</c>, Task 4a). 이직 뒤에는 취업 준비 쪽
    /// 입사 기록이 아니라 직장이 지금 들고 있는 값을 담아요 (표).
    /// </summary>
    [Serializable]
    public sealed class WorkStartSaveData
    {
        /// <summary>입사 값이 있는지 (첫 출근 전에는 없어요).</summary>
        public bool has_start;
        /// <summary>회사 등급.</summary>
        public string company_grade = "";
        /// <summary>회사 이름.</summary>
        public string company_name = "";
        /// <summary>진로 (<c>Career</c>).</summary>
        public int career;
        /// <summary>학력 (<c>Education</c>).</summary>
        public int education;
        /// <summary>기본 월급.</summary>
        public int base_pay;
        /// <summary>첫 승진까지 해 수.</summary>
        public int first_promotion_years;
    }

    /// <summary>
    /// 워라밸·주말 출근 상태예요 (<c>life.work_life</c>, <c>WorkSession.Balance</c>·<c>.Weekend</c>, Task 4a).
    /// </summary>
    [Serializable]
    public sealed class WorkLifeSaveData
    {
        /// <summary>삶의 점수.</summary>
        public int life_points;
        /// <summary>번 삶의 점수 합계.</summary>
        public int life_points_earned;
        /// <summary>야근 횟수.</summary>
        public int overtime_count;
        /// <summary>강제 야근을 받아들인 횟수.</summary>
        public int forced_accepted;
        /// <summary>서버 장애를 처리한 횟수.</summary>
        public int outages_handled;
        /// <summary>칼퇴가 열렸는지.</summary>
        public bool kaltoe_unlocked;
        /// <summary>칼퇴 소식이 대기 중인지.</summary>
        public bool kaltoe_news_pending;
        /// <summary>가진 취미 id (<c>_hobbies</c>).</summary>
        public List<string> hobbies = new List<string>();
        /// <summary>주말 출근한 날짜 ("yyyy-MM-dd", <c>HashSet&lt;DateTime&gt;</c> → 글자 목록, S15).</summary>
        public List<string> weekend_days = new List<string>();
        /// <summary>주말 수당(토큰) 수.</summary>
        public int weekend_token_count;
        /// <summary>주말 출근 합계.</summary>
        public int weekend_work_total;
        /// <summary>마지막 주말 출근 날짜 ("yyyy-MM-dd", <c>DateTime?</c>이라 없으면 빈 글자).</summary>
        public string last_weekend_work = "";
        /// <summary>주말 출근을 이은 주 수.</summary>
        public int weekend_week_streak;
        /// <summary>취미를 열 때 깎아 주는 점수 (0 또는 1, 비혼이면 1, 인생 초안 4-4).</summary>
        public int hobby_cost_cut;
        /// <summary>사내 이별의 여파가 다음 한 칸에 남아 있는지 (결정 471).</summary>
        public bool office_breakup;
        /// <summary>남은 육아 칸 수 (결정 472, 예전 세이브는 0).</summary>
        public int parental_slots_left;
        /// <summary>휴직한 달 수 (휴직 급여 상한을 정해요, 휴직이 아니면 0).</summary>
        public int parental_month;
        /// <summary>올해(결산 사이) 지난 육아 칸 수 (결정 481).</summary>
        public int year_parenting;
        /// <summary>
        /// 올해 실적 시작값 (육아 칸이 있던 해의 심사가 늘릴 몫을 셀 때 써요, 결정 481). 예전 세이브는 -1이고 불러온 때 실적으로
        /// 봐요.
        /// </summary>
        public int year_start_performance = -1;
        /// <summary>
        /// 일터 팀 (<c>WorkSession.Team</c>, 구현계획_팀부서장비 Task 4). 예전 세이브에는 칸이 없어서 처음 값(팀 없음)으로 열려요.
        /// </summary>
        public TeamSaveData team = new TeamSaveData();
        /// <summary>
        /// 업무함에 쌓인 일의 종류 (<c>WorkEventKind</c>, <c>WorkSession.Inbox</c>, 결정 580). 아래 두 칸과 나란해요. 예전 세이브에는
        /// 칸이 없어서 빈 업무함이에요.
        /// </summary>
        public List<int> inbox_kinds = new List<int>();
        /// <summary>업무함 일의 원래 날 (0~364, 모르면 -1).</summary>
        public List<int> inbox_days = new List<int>();
        /// <summary>업무함 일을 맡은 팀원의 이름 번호 (없으면 -1).</summary>
        public List<int> inbox_assignees = new List<int>();
        /// <summary>사건 종류마다 끝낸 수예요 (야근·마감·장애, 상황 글 차례, 게시판 47). 예전 세이브는 비어 있어요.</summary>
        public int[] situation_turns = new int[0];
        /// <summary>다음 승진 시험에 더할 학원 점수예요 (0이나 5, 결정 229). 예전 세이브는 0이에요.</summary>
        public int exam_boost;
        /// <summary>이번 해에 연차를 쓴 횟수예요 (0~5, 한 번에 3일, 결정 750). 예전 세이브는 0이에요.</summary>
        public int days_off_used;
    }

    /// <summary>
    /// 일터 팀이에요 (<c>life.work_life.team</c>, <c>WorkTeam</c>). 팀원 이름은 글자 대신 이름 번호(<c>members_name_index</c>)로
    /// 저장해요. 그 칸이 없는 예전 세이브는 이름 번호에서 순서로 다시 만들어요. 처음 값은 팀 없음이에요.
    /// </summary>
    [Serializable]
    public sealed class TeamSaveData
    {
        /// <summary>팀원마다 부서 (<c>Dept</c>), 고용한 차례대로예요. 팀원이 없으면 빈 배열이에요.</summary>
        public int[] members_dept = new int[0];
        /// <summary>갖춘 장비 비트 (<c>1 &lt;&lt; (int)Equipment</c>를 합친 값).</summary>
        public int equipment_mask;
        /// <summary>다음에 쓸 이름 번호 (<c>WorkTeam.NameCursor</c>).</summary>
        public int name_cursor;
        /// <summary>팀원마다 피로 (<c>TeamMember.Fatigue</c>). 칸이 없거나 비면 모두 0이에요 (예전 세이브).</summary>
        public int[] members_fatigue = new int[0];
        /// <summary>팀원마다 이름 번호 (<c>TeamMember.NameIndex</c>). 칸이 없거나 비면 이름 번호에서 순서로 다시 만들어요.</summary>
        public int[] members_name_index = new int[0];
        /// <summary>팀원에게 맡긴 일의 수예요 (게시판 74). 예전 세이브에는 없어서 0이에요.</summary>
        public int[] members_delegated = new int[0];
        /// <summary>팀원마다 올해 부서를 바꿨는지(1/0)예요 (결정 664). 예전 세이브에는 없어서 안 바꾼 거예요.</summary>
        public int[] members_moved = new int[0];
        /// <summary>커피머신 해 카운트 (<c>WorkTeam.CoffeeTick</c>).</summary>
        public int coffee_tick;
    }

    /// <summary>개발자 특화 상태예요 (<c>life.dev</c>, <c>WorkSession.Developer</c>, Task 4a).</summary>
    [Serializable]
    public sealed class DevSaveData
    {
        /// <summary>스택 카드 수 (<c>StackKind</c> 차례).</summary>
        public int[] stacks = new int[LifeSaveSizes.Stacks];
        /// <summary>스택 이월 (<c>_stackCarry</c>, S11).</summary>
        public int stack_carry;
        /// <summary>앱 이월 (<c>_appCarry</c>, S11).</summary>
        public int app_carry;
        /// <summary>서버 증설을 거절한 상태 (<c>_serversChosen</c>).</summary>
        public bool servers_chosen;
        /// <summary>알림 (<c>WorkNews</c>).</summary>
        public int news;
        /// <summary>기술 부채.</summary>
        public int tech_debt;
        /// <summary>리팩토링 보너스.</summary>
        public int refactor_bonus;
        /// <summary>마지막으로 줄인 부채.</summary>
        public int last_debt_cut;
        /// <summary>올해 리팩토링했는지.</summary>
        public bool refactored_this_year;
        /// <summary>마지막으로 받은 스택 종류 (<c>StackKind</c>).</summary>
        public int last_stack;
        /// <summary>앱 진행도.</summary>
        public int app_progress;
        /// <summary>앱 상태 (<c>AppState</c>).</summary>
        public int app;
        /// <summary>서버를 증설했는지.</summary>
        public bool servers_expanded;
    }

    /// <summary>
    /// 직장 사건 상태예요 (<c>life.pending_events</c>, <c>WorkEvents</c>, Task 4a·5b). 튜플 대신 나란한 배열을 써요 (S15).
    /// </summary>
    [Serializable]
    public sealed class WorkEventsSaveData
    {
        /// <summary>날이 안 된 사건의 날 (<c>_pending</c>, 한 해 안 0~364). <c>pending_kinds</c>와 나란해요.</summary>
        public List<int> pending_days = new List<int>();
        /// <summary>날이 안 된 사건의 종류 (<c>WorkEventKind</c>).</summary>
        public List<int> pending_kinds = new List<int>();
        /// <summary>줄 선 사건 종류 (<c>_queue</c>, 앞에서부터).</summary>
        public List<int> queue = new List<int>();
        /// <summary>줄 선 사건의 원래 날 (<c>queue</c>와 나란함, 모르면 -1). 예전 세이브에는 없어서 비어 있어요.</summary>
        public List<int> queue_days = new List<int>();
        /// <summary>떠 있는 사건이 있는지 (<c>Active</c>).</summary>
        public bool has_active;
        /// <summary>떠 있는 사건의 종류 (<c>WorkEventKind</c>).</summary>
        public int active_kind;
        /// <summary>떠 있는 사건의 원래 날 (예전 세이브는 모름, -1).</summary>
        public int active_day = -1;
        /// <summary>떠 있는 사건의 남은 시간 (초).</summary>
        public float active_remaining;
        /// <summary>꺼낸 사건 종류 (<c>Claim()</c>으로 꺼낸 카드, 없으면 -1, S13·결정 429).</summary>
        public int claimed_kind = -1;
    }
}
