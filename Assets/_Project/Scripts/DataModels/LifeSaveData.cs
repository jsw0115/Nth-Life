using System;
using System.Collections.Generic;

namespace NthLife.DataModels
{
    /// <summary>
    /// 판 세이브 칸의 고정 길이예요 (구현계획_저장 S11·S15). 코드의 길이와 같아야 해서
    /// <c>LifeSectionsTests.SizesMatchCode</c>가 맞는지 봐요. 새 게임 수치가 아니라 코드의 길이를 옮긴 거예요.
    /// </summary>
    public static class LifeSaveSizes
    {
        /// <summary>게이지 9개 (GaugeType 차례).</summary>
        public const int Gauges = 9;

        /// <summary>칸 이월: 게이지 9 + 돈 (EffectPlan.CarrySize).</summary>
        public const int Carry = 10;

        /// <summary>가상 기업 수 (FinanceRules.StockCount).</summary>
        public const int Stocks = 10;

        /// <summary>달말 가격 칸: 기업 10 × (12달 + 처음) (결정 423).</summary>
        public const int StockClosed = 130;

        /// <summary>스택 종류 수 (StackKind: 언어·프레임워크·클라우드).</summary>
        public const int Stacks = 3;
    }

    /// <summary>
    /// 소꿉친구 라이벌이에요 (<c>life.rival</c>, 결정 514~517). 이름이 비면 라이벌이 없는 판이에요(예전 세이브 포함).
    /// </summary>
    [Serializable]
    public sealed class RivalSaveData
    {
        /// <summary>이름.</summary>
        public string name = "";
        /// <summary>성별 ("male"/"female").</summary>
        public string gender = "";
        /// <summary>판마다 한 번 뽑은 수능 점수.</summary>
        public int score;
        /// <summary>본 장면 수: 0(없음)·1(입학)·2(모의고사까지).</summary>
        public int seen;
    }

    /// <summary>
    /// 학교 세션의 칸 사이 상태예요 (<c>life.school</c>, 구현계획_저장 Task 2a). 게이지·성향·성장 이월도 여기 있어요.
    /// 중첩 칸은 null이 될 수 없고 enum은 정수로 저장해요 (S15).
    /// </summary>
    [Serializable]
    public sealed class SchoolSaveData
    {
        /// <summary>성별 ("M"/"F" 같은 코드. 없으면 빈 글자).</summary>
        public string gender = "";
        /// <summary>형편 등급.</summary>
        public int wealth_tier;
        /// <summary>들어간 학교 id (없으면 빈 글자).</summary>
        public string school_id = "";
        /// <summary>끝낸 칸 수 (S7: 날짜와 칸 번호는 이 값으로 다시 만들어요).</summary>
        public int slots_done;
        /// <summary>가진 돈 (원, long).</summary>
        public long money;
        /// <summary>조기 종료됐는지.</summary>
        public bool early_ended;
        /// <summary>지난 칸 기록 (SlotRecord의 공개 값).</summary>
        public List<SlotRecordSaveData> history = new List<SlotRecordSaveData>();
        /// <summary>칸 값 이월 (게이지 9 + 돈, S11).</summary>
        public int[] carry = new int[LifeSaveSizes.Carry];
        /// <summary>칸 감쇠 이월 (게이지 9, S11).</summary>
        public int[] slot_decay = new int[LifeSaveSizes.Gauges];
        /// <summary>재능 카드로 올려 시작한 능력치 (<c>GaugeType</c>, 게시판 14). 옛 세이브는 비어 있어요.</summary>
        public List<int> talents = new List<int>();
        /// <summary>재수 해 수.</summary>
        public int retake_years;
        /// <summary>대학 해 수.</summary>
        public int university_years;
        /// <summary>휴학 해 수.</summary>
        public int leave_years;
        /// <summary>취업 준비 해 수.</summary>
        public int job_prep_years;
        /// <summary>일하는 단계인지.</summary>
        public bool working;
        /// <summary>일을 시작한 칸 번호 (없으면 -1).</summary>
        public int work_start_slot = -1;
        /// <summary>일한 칸 수 (결정 416).</summary>
        public int work_slots;
        /// <summary>마지막 사직 때까지의 취준 해 (게시판 83-5). 없으면 0.</summary>
        public int prep_years_at_resign;
        /// <summary>졸업 때의 기술 능력치 (없으면 -1).</summary>
        public int technical_at_graduation = -1;
        /// <summary>입원이 예약됐는지.</summary>
        public bool hospital_pending;
        /// <summary>다음 칸이 육아 칸으로 예약됐는지 (결정 472, 예전 세이브는 거짓).</summary>
        public bool parenting_pending;
        /// <summary>기간(휴학·병역)이 흐르는 중인지.</summary>
        public bool spanning;
        /// <summary>이번 칸 용돈.</summary>
        public int slot_allowance;
        /// <summary>게이지 값 9개 (GaugeType 차례).</summary>
        public int[] gauges = new int[LifeSaveSizes.Gauges];
        /// <summary>바뀐 게이지 최대치 9개 (0이면 기본 최대치).</summary>
        public int[] caps = new int[LifeSaveSizes.Gauges];
        /// <summary>게이지가 0이 된 횟수. 안 남기면 켤 때마다 목숨이 늘어요 (GaugeSystem.ZeroCount).</summary>
        public int zero_count;
        /// <summary>성향 점수 (Tendency.Score).</summary>
        public int tendency_score;
        /// <summary>재능 수 (Tendency.TalentCount).</summary>
        public int talent_count;
        /// <summary>학교 성장의 게이지별 소수 이월 (Dictionary를 GaugeType 차례 배열로, S15).</summary>
        public double[] growth_carry = new double[LifeSaveSizes.Gauges];
        /// <summary>카드 보기를 마지막으로 뽑은 해 + 1 (91차 665). 옛 세이브는 0이에요.</summary>
        public int card_year;
        /// <summary>지난 카드 칸에 나온 보기 id (게시판 6). 다음 카드 칸에서 빼요.</summary>
        public List<string> last_cards = new List<string>();
        /// <summary>자퇴를 예약했는지 (결정 711). 옛 세이브는 거짓이에요.</summary>
        public bool dropout_reserved;
        /// <summary>자퇴한 때의 끝낸 칸 수. 0이면 자퇴하지 않았어요.</summary>
        public int dropout_slot;
        /// <summary>검정고시에 합격했는지 (결정 713).</summary>
        public bool ged_passed;
        /// <summary>검정고시를 마지막으로 본 때의 끝낸 칸 수.</summary>
        public int ged_slot;
    }

    /// <summary>지난 칸 기록 한 줄이에요 (<c>SlotRecord</c>).</summary>
    [Serializable]
    public sealed class SlotRecordSaveData
    {
        /// <summary>0부터 센 칸 번호.</summary>
        public int slot_index;
        /// <summary>고른 보기 이름, "강제 휴식", "입원".</summary>
        public string label = "";
    }

    /// <summary>
    /// 학교 세션의 칸 중간 상태예요 (<c>life.school_slot</c>, S2·S3 ②). 보기는 id만 저장하고 되살릴 때 찾아요 (S14).
    /// </summary>
    [Serializable]
    public sealed class SchoolSlotSaveData
    {
        /// <summary>지금 칸(<c>_current</c>)이 있는지. 없으면 아래 값은 기본값이에요 (S15).</summary>
        public bool has_slot;
        /// <summary>입원 칸인지.</summary>
        public bool is_hospital;
        /// <summary>육아 칸인지 (결정 472).</summary>
        public bool is_parenting;
        /// <summary>강제 휴식을 고를 수 있는지.</summary>
        public bool forced_rest_available;
        /// <summary>그 칸의 보기 id들 (같은 보기를 다시 뽑지 않아요, S3).</summary>
        public List<string> option_ids = new List<string>();
        /// <summary>그 가운데 살 수 있는 보기 id들.</summary>
        public List<string> affordable_ids = new List<string>();
        /// <summary>쌓는 효과(<c>_plan</c>)가 있는지.</summary>
        public bool has_plan;
        /// <summary>쌓는 효과의 게이지 9개.</summary>
        public int[] plan_gauges = new int[LifeSaveSizes.Gauges];
        /// <summary>쌓는 효과의 돈.</summary>
        public int plan_money;
        /// <summary>고른 보기 id (없으면 빈 글자).</summary>
        public string plan_choice_id = "";
        /// <summary>쌓는 효과 이름 (<c>_planLabel</c>).</summary>
        public string plan_label = "";
        /// <summary>이미 쌓은 날 (없으면 -1).</summary>
        public int accrued_day = -1;
        /// <summary>쌓을 날 수.</summary>
        public int accrual_days;
    }

    /// <summary>
    /// 마을 루프 상태예요 (<c>life.town</c>, Task 2b). 걷는 그림과 <c>Asleep</c>은 저장하지 않아요 (S11).
    /// </summary>
    [Serializable]
    public sealed class TownSaveData
    {
        /// <summary>있는 장소 (<c>Place</c>).</summary>
        public int place;
        /// <summary>예약한 장소 (<c>Place?</c>, 없으면 -1, S15).</summary>
        public int queued = -1;
        /// <summary>칸이 있는지. 칸은 세션의 <c>_current</c>와 같은 객체라 따로 담지 않아요.</summary>
        public bool has_slot;
        /// <summary>칸 종류 (<c>SlotKind</c>).</summary>
        public int kind;
        /// <summary>도착했는지.</summary>
        public bool arrived;
        /// <summary>멈췄는지.</summary>
        public bool paused;
        /// <summary>고른 보기 id (외출 보기 포함, 없으면 빈 글자).</summary>
        public string pick_id = "";
        /// <summary>칸 안 지난 시간 (초, 결정 385의 하루 길이 기준, S7).</summary>
        public float elapsed;
        /// <summary>칸 안 날 번호.</summary>
        public int day_index;
        /// <summary>효과를 쌓는 중인지.</summary>
        public bool accruing;
        /// <summary>선택을 마친 해 (없으면 -1).</summary>
        public int choice_year = -1;
        /// <summary>칸 사이에 장소를 눌러 바로 고른 칸 번호 (없으면 -1, 결정 405).</summary>
        public int picked_for_slot = -1;
        /// <summary>장소에서 고른 "다음에 할 일" 보기 id (없으면 빈 글자, 게시판 1).</summary>
        public string reserved_id = "";
        /// <summary>말풍선 감독.</summary>
        public BubbleSaveData bubble = new BubbleSaveData();
    }

    /// <summary>말풍선 감독 상태예요 (<c>BubbleDirector</c>).</summary>
    [Serializable]
    public sealed class BubbleSaveData
    {
        /// <summary>떠 있는 말풍선이 있는지.</summary>
        public bool has_bubble;
        /// <summary>말풍선의 게이지 (<c>GaugeType</c>).</summary>
        public int gauge;
        /// <summary>말풍선이 사라질 때까지 남은 시간 (초).</summary>
        public float remaining;
        /// <summary>다음 말풍선까지 남은 시간 (초).</summary>
        public float cooldown_left;
    }

    /// <summary>
    /// 휴학·병역 기간 루프 상태예요 (<c>life.span</c>, Task 2b, S6). 끝난 뒤 동작은 주인(<c>SpanOwner</c>)으로 다시 만들어요.
    /// </summary>
    [Serializable]
    public sealed class SpanSaveData
    {
        /// <summary>기간이 흐르는 중인지.</summary>
        public bool has_span;
        /// <summary>지난 시간 (초).</summary>
        public float elapsed;
        /// <summary>기간 안 날 번호.</summary>
        public int day_index;
        /// <summary>끝났는지.</summary>
        public bool done;
        /// <summary>주인 (<c>SpanOwner</c>: 0 없음, 1 대학 휴학, 2 대학 병역, 3 취업 병역).</summary>
        public int owner;
        /// <summary>기간 종류 (<c>LeaveKind</c>).</summary>
        public int leave_kind;
    }

    /// <summary>입시와 대학 상태예요 (<c>life.education</c>, Task 3a).</summary>
    [Serializable]
    public sealed class EducationSaveData
    {
        /// <summary>입시 세션.</summary>
        public AdmissionSaveData admission = new AdmissionSaveData();
        /// <summary>대학 세션.</summary>
        public UniversitySaveData university = new UniversitySaveData();
    }

    /// <summary>입시 세션 상태예요 (<c>AdmissionSession</c>). 지원 보기는 시험에서 다시 계산해요.</summary>
    [Serializable]
    public sealed class AdmissionSaveData
    {
        /// <summary>단계 (<c>AdmissionPhase</c>, S5 ⑤).</summary>
        public int phase;
        /// <summary>고른 계열 (없으면 빈 글자).</summary>
        public string track = "";
        /// <summary>수능 결과가 있는지.</summary>
        public bool has_exam;
        /// <summary>수능 결과.</summary>
        public SuneungSaveData exam = new SuneungSaveData();
        /// <summary>재수 횟수.</summary>
        public int retake_count;
        /// <summary>등록한 대학 id (없으면 빈 글자).</summary>
        public string enrolled_university_id = "";
        /// <summary>등록한 학과 id (없으면 빈 글자).</summary>
        public string enrolled_major_id = "";
        /// <summary>대학을 건너뛰었는지.</summary>
        public bool skipped_college;
        /// <summary>떨어진 지원 키 (<c>_rejected</c>, HashSet → 글자 목록, S15).</summary>
        public List<string> rejected = new List<string>();
        /// <summary>수능을 보는 중에 끝낸 영역의 점수 (국어부터 차례로, 게시판 14). 시험 중이 아니면 비어 있어요.</summary>
        public List<int> exam_scores = new List<int>();
        /// <summary>지금 영역의 놀이를 시작한 횟수 (게시판 14). 옛 세이브는 0이에요.</summary>
        public int area_starts;
        /// <summary>이 시험의 [맡기기] 놀이 점수 (91차 670). 아직 안 뽑았거나 옛 세이브는 0이에요.</summary>
        public int delegate_play;
        /// <summary>보는 중인 수능이 새 컷이면 3, 아니면 0이에요 (91차 665). 칸이 없고 끝낸 영역이 있으면 옛 컷이에요.</summary>
        public int exam_cuts;
        /// <summary>학과 면접을 보는 대학 id (결정 730). 면접 중이 아니거나 옛 세이브는 빈 글자예요.</summary>
        public string applied_university_id = "";
        /// <summary>학과 면접을 보는 전공 id. 면접 중이 아니거나 전문대면 빈 글자예요.</summary>
        public string applied_major_id = "";
        /// <summary>풀던 학과 면접. 면접 중이 아니면 문항이 없어요.</summary>
        public QuizSaveData interview = new QuizSaveData();
    }

    /// <summary>수능 결과예요 (<c>SuneungResult</c>).</summary>
    [Serializable]
    public sealed class SuneungSaveData
    {
        /// <summary>계열.</summary>
        public string track = "";
        /// <summary>국어.</summary>
        public int korean;
        /// <summary>수학.</summary>
        public int math;
        /// <summary>영어.</summary>
        public int english;
        /// <summary>탐구.</summary>
        public int inquiry;
        /// <summary>점수.</summary>
        public double score;
        /// <summary>등급.</summary>
        public string grade = "";
        /// <summary>놀이를 넣고 다시 정한 등급 컷으로 본 수능인지 (게시판 14). 옛 세이브는 false예요.</summary>
        public bool new_cuts;
        /// <summary>컷을 올린 뒤의 시험이면 3, 아니면 0(new_cuts로 읽어요, 91차 665).</summary>
        public int cut_version;
    }

    /// <summary>
    /// 대학 세션 상태예요 (<c>UniversitySession</c>). 대학이 더한 보기·거르기는 되살릴 때 다시 붙여요 (S14).
    /// 연애·이별(<c>FamilyEventDirector</c>)도 여기 담아요.
    /// </summary>
    [Serializable]
    public sealed class UniversitySaveData
    {
        /// <summary>시작했는지 (<c>Started</c>).</summary>
        public bool started;
        /// <summary>다니는 대학 id (표에서 찾아요).</summary>
        public string university_id = "";
        /// <summary>다니는 학과 id (표에서 찾아요).</summary>
        public string major_id = "";
        /// <summary>휴학 횟수.</summary>
        public int leave_count;
        /// <summary>병역을 마쳤는지.</summary>
        public bool military_served;
        /// <summary>휴학 제안을 띄운 칸 (없으면 -1).</summary>
        public int offer_slot = -1;
        /// <summary>등록금을 낸 칸 (없으면 -1).</summary>
        public int bill_slot = -1;
        /// <summary>연애 중인지.</summary>
        public bool dating;
        /// <summary>이별 횟수.</summary>
        public int breakups;
        /// <summary>다녀온 휴학 종류들 (<c>LeaveKind</c>). 옛 세이브는 빈 목록이에요 (게시판 10).</summary>
        public List<int> leave_kinds = new List<int>();
        /// <summary>휴학을 거절한 칸 (없으면 -1, 게시판 6).</summary>
        public int refused_slot = -1;

        /// <summary>학기 학점 점수 합, 매긴 학기 수, 바로 앞 학기 점수 (게시판 22). 옛 세이브는 0이에요.</summary>
        public int grade_points;
        public int grade_terms;
        public int grade_last;
    }

    /// <summary>
    /// 대출 장부예요 (<c>life.loans</c>). 대학을 시작했으면 직장이 같은 객체를 받으니 한 번만 담아요 (표).
    /// </summary>
    [Serializable]
    public sealed class LoanSaveData
    {
        /// <summary>빌린 합계.</summary>
        public int borrowed;
        /// <summary>남은 빚.</summary>
        public int balance;
        /// <summary>갚은 합계.</summary>
        public int repaid;
    }

    /// <summary>겉모습이에요 (<c>life.look</c>, <c>Appearance</c>).</summary>
    [Serializable]
    public sealed class LookSaveData
    {
        /// <summary>피부.</summary>
        public int skin;
        /// <summary>머리 모양 이름 (없으면 빈 글자).</summary>
        public string hair = "";
        /// <summary>머리 색.</summary>
        public int hair_color;
        /// <summary>윗옷.</summary>
        public int top;
        /// <summary>안경을 썼는지.</summary>
        public bool glasses;
    }

    /// <summary>판 코인 지급 기록이에요 (<c>life.life_coins</c>, <c>LifeCoins</c>).</summary>
    [Serializable]
    public sealed class LifeCoinsSaveData
    {
        /// <summary>코인을 이미 준 해 수.</summary>
        public int paid_years;
        /// <summary>엔딩 코인을 이미 줬는지.</summary>
        public bool ending_paid;
        /// <summary>코인을 이미 준 때 (CoinMoment 비트, 게시판 30). 예전 세이브는 0이에요.</summary>
        public int moments;
        /// <summary>승진 코인을 준 가장 높은 단계 (게시판 30). 예전 세이브는 0이에요.</summary>
        public int paid_level;
    }
}
