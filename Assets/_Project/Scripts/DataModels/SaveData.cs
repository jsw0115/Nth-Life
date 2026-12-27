using System;
using System.Collections.Generic;

namespace NthLife.DataModels
{
    /// <summary>
    /// 세이브 한 개예요. 로드맵 2단계에서 읽고 쓰는 필드만 있어요 (기술 설계 2단계 6장, 저장 설계 4장).
    /// 나머지 필드는 해당 단계에서 더해요. JSON 키와 이름이 같아야 해서 snake_case 필드를 써요 (결정 85, 137).
    /// 시간은 모두 서버 시간 UTC 밀리초 정수예요.
    /// </summary>
    [Serializable]
    public sealed class SaveData
    {
        /// <summary>머리 (저장 설계 4-1).</summary>
        public SaveHeader header = new SaveHeader();
        /// <summary>계정 (저장 설계 4-2).</summary>
        public AccountData account = new AccountData();
        /// <summary>현재 인생 (저장 설계 4-3).</summary>
        public LifeData life = new LifeData();
    }

    /// <summary>세이브 머리 (저장 설계 4-1).</summary>
    [Serializable]
    public sealed class SaveHeader
    {
        /// <summary>세이브 형식 번호 (1부터).</summary>
        public int save_version;
        /// <summary>저장한 앱 버전.</summary>
        public string app_version = "";
        /// <summary>마지막으로 받은 서버 시간.</summary>
        public long last_server_time;
        /// <summary>진행과 방치 수입을 이미 계산한 마지막 시각.</summary>
        public long settled_until;
        /// <summary>오프라인 보상을 보류 중인지.</summary>
        public bool offline_pending;
        /// <summary>저장할 때마다 1씩 늘어요.</summary>
        public long saved_count;
    }

    /// <summary>계정: 인생이 바뀌어도 남는 것.</summary>
    [Serializable]
    public sealed class AccountData
    {
        /// <summary>설정.</summary>
        public SettingsData settings = new SettingsData();
        /// <summary>옷장: 코인, 가진 옷, 입은 옷 (결정 299).</summary>
        public ClosetData closet = new ClosetData();
        /// <summary>말풍선으로 한 번 풀어 준 말의 비트 (게시판 18). 예전 세이브는 0이에요.</summary>
        public int seen_words;
        /// <summary>환생석: 출석·업적·광고로 받아요 (결정 6, 358, 735). 예전 세이브에 없으면 0이에요.</summary>
        public int rebirth_stones;
        /// <summary>출석 기록 (결정 6, 358). 예전 세이브에 없으면 처음이에요.</summary>
        public AttendanceData attendance = new AttendanceData();
        /// <summary>달성한 업적 이름. 예전 세이브에 없으면 빈 목록이에요.</summary>
        public List<string> achievements = new List<string>();
        /// <summary>얻은 칭호 이름. 예전 세이브에 없으면 빈 목록이에요.</summary>
        public List<string> titles = new List<string>();
        /// <summary>지금 단 칭호 (결정 381). 예전 세이브에 없으면 빈 글자(안 담)예요.</summary>
        public string equipped_title = "";
        /// <summary>받은 엔딩 뱃지 <c>EndingKind</c> 이름이에요 (번호는 안 써요). 예전 세이브에 없으면 빈 목록이에요.</summary>
        public List<string> badges = new List<string>();
        /// <summary>인생 앨범 (결정 24). 뒤에 붙여요. 예전 세이브에 없으면 빈 목록이에요.</summary>
        public List<AlbumEntry> life_album = new List<AlbumEntry>();
        /// <summary>다음 인생에 남긴 유산 (결정 239·442). 예전 세이브에 없으면 없는 상태예요.</summary>
        public LegacyData legacy = new LegacyData();
        /// <summary>산 결제 상품 내역 (게시판 29, 결정 649). 뒤에 붙여요. 예전 세이브에 없으면 빈 목록이에요.</summary>
        public List<PurchaseData> purchases = new List<PurchaseData>();
        /// <summary>오늘 받은 광고 보상 (명세서 8-1, 결정 735). 예전 세이브에 없으면 처음이에요.</summary>
        public AdsTodayData ads_today = new AdsTodayData();
        /// <summary>광고 제거를 샀는지 (명세서 8-2, 결정 735). 예전 세이브에 없으면 false예요.</summary>
        public bool ad_removed;
        /// <summary>첫 결제 전의 나이 안내를 봤는지 (결정 755). 나이는 적지 않아요. 예전 세이브에 없으면 false예요.</summary>
        public bool buyer_checked;
        /// <summary>오늘 한 일: 퀘스트·점심·퇴근길 (결정 226~228). 예전 세이브에 없으면 처음이에요.</summary>
        public DailyData daily = new DailyData();
    }

    /// <summary>하루에 한 번 하는 일의 기록이에요. 날짜가 바뀌면 새로 시작해요.</summary>
    [Serializable]
    public sealed class DailyData
    {
        /// <summary>이 기록의 날 (yyyy-MM-dd). 처음이면 빈 글자예요.</summary>
        public string date = "";
        /// <summary>보기를 골랐는지.</summary>
        public bool choice;
        /// <summary>업무를 처리했는지.</summary>
        public bool work;
        /// <summary>퀘스트 환생석을 받았는지.</summary>
        public bool paid;
        /// <summary>점심 룰렛을 돌렸는지.</summary>
        public bool lunch;
        /// <summary>퇴근길에 들렀는지.</summary>
        public bool commute;
    }

    /// <summary>하루 광고 횟수예요.</summary>
    [Serializable]
    public sealed class AdsTodayData
    {
        /// <summary>마지막으로 광고 보상을 받은 날 (yyyy-MM-dd). 받은 적이 없으면 빈 글자예요.</summary>
        public string date = "";
        /// <summary>그날 받은 횟수.</summary>
        public int count;
    }

    /// <summary>구매 내역 한 줄이에요. 같은 거래 번호는 한 번만 적어요.</summary>
    [Serializable]
    public sealed class PurchaseData
    {
        /// <summary>스토어의 거래 번호.</summary>
        public string transaction_id = "";
        /// <summary>상품 이름 (outfits.json의 product, 또는 광고 제거).</summary>
        public string product_id = "";
        /// <summary>받은 때 (UTC 밀리초).</summary>
        public long bought_at;
    }

    /// <summary>인생 앨범 한 줄이에요.</summary>
    [Serializable]
    public sealed class AlbumEntry
    {
        /// <summary>남은 엔딩 <c>EndingKind</c> 이름. 채운 것이 없으면 빈 글자예요.</summary>
        public string ending = "";
        /// <summary>이름.</summary>
        public string name = "";
        /// <summary>마친 나이.</summary>
        public int age;
        /// <summary>직급.</summary>
        public string rank = "";
        /// <summary>순자산 (원).</summary>
        public long net_worth;
        /// <summary>가족.</summary>
        public string family = "";
        /// <summary>플레이 시간 (초).</summary>
        public long play_seconds;
    }

    /// <summary>유산이에요. 정산 때 쓰고 다음 인생이 태어나면 비워요.</summary>
    [Serializable]
    public sealed class LegacyData
    {
        /// <summary>정산했고 다음 인생이 아직 안 태어났는지.</summary>
        public bool pending;
        /// <summary>남긴 자산으로 정한 형편 번호 (0~4).</summary>
        public int tier;
        /// <summary>이어받을 수 있는 자녀.</summary>
        public List<HeirData> children = new List<HeirData>();
    }

    /// <summary>이어받을 수 있는 자녀 한 명이에요.</summary>
    [Serializable]
    public sealed class HeirData
    {
        /// <summary>이름.</summary>
        public string name = "";
        /// <summary>성별. 새 판을 시작할 때 쓰는 글자(<c>"female"</c>·<c>"male"</c>)예요.</summary>
        public string sex = "";
    }

    /// <summary>출석 기록 (결정 6, 358). 예전 세이브에 없으면 처음이에요 (형식 번호는 그대로).</summary>
    [Serializable]
    public sealed class AttendanceData
    {
        /// <summary>마지막으로 도장을 찍은 기기 날짜 ("yyyy-MM-dd"). 처음은 빈 글자예요.</summary>
        public string last_date = "";
        /// <summary>이어서 출석한 날 수.</summary>
        public int streak;
    }

    /// <summary>옷장 (결정 299). 예전 세이브에 없으면 빈 옷장이에요 (형식 번호는 그대로).</summary>
    [Serializable]
    public sealed class ClosetData
    {
        /// <summary>코인 (게임 안에서만 벌어요, 결정 300).</summary>
        public int coins;
        /// <summary>가진 옷 이름. 기본 착장은 넣지 않아요.</summary>
        public List<string> owned = new List<string>();
        /// <summary>입은 옷 이름. 비면 기본 착장이에요.</summary>
        public string equipped = "";
    }

    /// <summary>설정 (저장 설계 4-2).</summary>
    [Serializable]
    public sealed class SettingsData
    {
        /// <summary>소리를 켰는지.</summary>
        public bool sound_on = true;
        /// <summary>진동을 켰는지.</summary>
        public bool vibration_on = true;
        /// <summary>알림을 켰는지.</summary>
        public bool notification_on = true;
        /// <summary>
        /// 놓친 야근을 받아들이던 설정이에요 (결정 352). 놓친 일이 업무함에 쌓이면서 설정은 없앴고(결정 580, D-06), 예전 세이브의
        /// 칸만 남겨 뒀어요. 아무도 읽지 않아요.
        /// </summary>
        public bool missed_overtime_accept;
        /// <summary>글자를 크게 보는지 (게시판 37). 예전 세이브에 없으면 보통이에요.</summary>
        public bool large_text;
    }

    /// <summary>
    /// 현재 인생이에요. 위쪽 4칸(age~career)은 로드맵 2단계 자리 칸이고, 아래는 판 저장(구현계획_저장)의 칸이에요.
    /// 새 칸은 예전 세이브에 없으면 기본값이라 형식 번호는 그대로예요 (S10). <c>in_progress == false</c>면 판이 없는 거예요.
    /// </summary>
    [Serializable]
    public sealed class LifeData
    {
        /// <summary>나이 (예전 칸, S17: 판 저장에는 쓰지 않아요).</summary>
        public int age;
        /// <summary>1년 진행 게이지가 찬 시간(밀리초). AgeClock.Progress와 같은 값이에요 (예전 칸, S17).</summary>
        public long year_progress_ms;
        /// <summary>생존 게이지 (예전 칸, S17).</summary>
        public SurvivalData survival = new SurvivalData();
        /// <summary>돈 (예전 칸, S17).</summary>
        public WalletData wallet = new WalletData();
        /// <summary>진로: 실적(예전 칸)에 직장 칸을 더해 써요 (S17).</summary>
        public CareerData career = new CareerData();

        /// <summary>판이 진행 중인지 (S10). 예전 세이브 기본값 false = 판 없음.</summary>
        public bool in_progress;
        /// <summary>이 판 캐릭터의 이름이에요. 없으면 빈 글자예요.</summary>
        public string name = "";
        /// <summary>이 판에서 지난 플레이 시간 (초, S18). 엔딩 화면에 보여요.</summary>
        public long play_seconds;
        /// <summary>학교 세션 칸 사이 상태 (Task 2a).</summary>
        public SchoolSaveData school = new SchoolSaveData();
        /// <summary>학교 세션 칸 중간 상태 (Task 2a).</summary>
        public SchoolSlotSaveData school_slot = new SchoolSlotSaveData();
        /// <summary>마을 루프 (Task 2b).</summary>
        public TownSaveData town = new TownSaveData();
        /// <summary>휴학·병역 기간 루프 (Task 2b).</summary>
        public SpanSaveData span = new SpanSaveData();
        /// <summary>입시·대학 (Task 3a).</summary>
        public EducationSaveData education = new EducationSaveData();
        /// <summary>대출 장부 (Task 3a).</summary>
        public LoanSaveData loans = new LoanSaveData();
        /// <summary>겉모습 (Task 3a).</summary>
        public LookSaveData look = new LookSaveData();
        /// <summary>판 코인 지급 기록 (Task 3a).</summary>
        public LifeCoinsSaveData life_coins = new LifeCoinsSaveData();
        /// <summary>취업 준비 (Task 3b).</summary>
        public JobSaveData job = new JobSaveData();
        /// <summary>입사 때 정해진 값 (Task 4a).</summary>
        public WorkStartSaveData work_start = new WorkStartSaveData();
        /// <summary>워라밸·주말 출근 (Task 4a).</summary>
        public WorkLifeSaveData work_life = new WorkLifeSaveData();
        /// <summary>개발자 특화 (Task 4a).</summary>
        public DevSaveData dev = new DevSaveData();
        /// <summary>직장 사건 (Task 4a·5b).</summary>
        public WorkEventsSaveData pending_events = new WorkEventsSaveData();
        /// <summary>돈 세션 (Task 4b).</summary>
        public FinanceSaveData finance = new FinanceSaveData();
        /// <summary>주거 장부 (구현계획_주거 Task 5, 예전 세이브엔 없어요).</summary>
        public HousingSaveData housing = new HousingSaveData();
        /// <summary>신용 등급 (구현계획_주거 Task 5).</summary>
        public CreditSaveData credit_grade = new CreditSaveData();
        /// <summary>가족 장부 (구현계획_가족 Task 4, 예전 세이브엔 없어요).</summary>
        public FamilySaveData family = new FamilySaveData();
        /// <summary>컨트롤러 하루 흐름 (Task 5a·5b).</summary>
        public DayFlowSaveData day_flow = new DayFlowSaveData();
        /// <summary>은퇴·엔딩 (구현계획_엔딩대물림 Task 4, 예전 세이브엔 없어요).</summary>
        public RetirementSaveData retirement = new RetirementSaveData();
        /// <summary>소꿉친구 라이벌 (WU-21, 예전 세이브엔 없어요).</summary>
        public RivalSaveData rival = new RivalSaveData();
        /// <summary>학교 사건 (게시판 2). 사건 하나가 종류·날·과목·놓침 네 숫자예요. 예전 세이브엔 없어요.</summary>
        public List<int> school_events = new List<int>();
        /// <summary>고른 학교 사건 수 (게시판 34). 예전 세이브는 0이에요.</summary>
        public int school_events_done;
        /// <summary>핸드폰 (게시판 3-5): 지난 날, 글(번호·날·읽음·답·재촉), 용돈 12줄, 사진(종류·나이), 10초 누르기 최고,
        /// 모의 투자 씨앗·지난 달·쓴 돈·주 수. 예전 세이브는 모두 0이나 빈 목록이에요.</summary>
        public int phone_days;
        public List<int> phone_messages = new List<int>();
        public List<int> phone_allowance = new List<int>();
        public List<int> phone_photos = new List<int>();
        public int phone_tap_best;
        public int phone_seed;
        public int phone_months;
        public long phone_spent;
        public List<int> phone_shares = new List<int>();
        /// <summary>모의 투자 성적표 카드를 아직 확인하지 않았는지. 예전 세이브는 false라 뒤늦게 뜨지 않아요.</summary>
        public bool phone_report_due;

        /// <summary>
        /// 자영업 가게 (게시판 13): 상태(0은 가게 없음), 종류, 자리(0은 상가, 결정 701), 자리 운(10억분의 1), 단계, 단골, 올해 순이익, 불경기, 이어진 적자,
        /// 카드, 해마다 순이익, 창업 대출, 가게 빚, 문 연 칸, 지난 달 수, 60세에 계속하기, 넘기기 예약. 예전 세이브는 모두 0이나 빈 목록이에요.
        /// </summary>
        public int shop_state;
        public int shop_kind;
        public int shop_spot;
        public int shop_place_ppb;
        public int shop_stage;
        public int shop_regulars;
        public long shop_year_profit;
        public bool shop_slump;
        public int shop_loss_streak;
        public bool shop_loss_card;
        public List<long> shop_years = new List<long>();
        public long shop_loan_balance;
        public int shop_loan_months;
        public long shop_debt;
        public int shop_start_slot;
        public int shop_months;
        public int shop_repay;
        /// <summary>가게 업무함에 쌓인 일의 종류(<c>WorkEventKind</c>)와 원래 날이에요 (결정 699). 예전 세이브는 비어 있어요.</summary>
        public List<int> shop_inbox_kinds = new List<int>();
        public List<int> shop_inbox_days = new List<int>();

        /// <summary>
        /// 모든 칸을 새 기본값으로 되돌려요 (S10: 새 판·엔딩·조기 종료). 예전 칸도 같이 되돌려요.
        /// 칸을 더하면 여기도 더해요 (<c>LifeSectionsTests.ClearResets</c>가 확인해요).
        /// </summary>
        public void Reset()
        {
            var fresh = new LifeData();
            age = fresh.age;
            year_progress_ms = fresh.year_progress_ms;
            survival = fresh.survival;
            wallet = fresh.wallet;
            career = fresh.career;
            retirement = fresh.retirement;
            name = fresh.name;
            rival = fresh.rival;
            school_events = fresh.school_events;
            school_events_done = fresh.school_events_done;
            ResetPhone(fresh);
            ResetShop(fresh);
            ResetSlots(fresh);
        }

        private void ResetPhone(LifeData fresh)
        {
            phone_days = fresh.phone_days;
            phone_messages = fresh.phone_messages;
            phone_allowance = fresh.phone_allowance;
            phone_photos = fresh.phone_photos;
            phone_tap_best = fresh.phone_tap_best;
            phone_seed = fresh.phone_seed;
            phone_months = fresh.phone_months;
            phone_spent = fresh.phone_spent;
            phone_shares = fresh.phone_shares;
            phone_report_due = fresh.phone_report_due;
        }

        private void ResetShop(LifeData fresh)
        {
            shop_state = fresh.shop_state;
            shop_kind = fresh.shop_kind;
            shop_spot = fresh.shop_spot;
            shop_place_ppb = fresh.shop_place_ppb;
            shop_stage = fresh.shop_stage;
            shop_regulars = fresh.shop_regulars;
            shop_year_profit = fresh.shop_year_profit;
            shop_slump = fresh.shop_slump;
            shop_loss_streak = fresh.shop_loss_streak;
            shop_loss_card = fresh.shop_loss_card;
            shop_years = fresh.shop_years;
            shop_loan_balance = fresh.shop_loan_balance;
            shop_loan_months = fresh.shop_loan_months;
            shop_debt = fresh.shop_debt;
            shop_start_slot = fresh.shop_start_slot;
            shop_months = fresh.shop_months;
            shop_repay = fresh.shop_repay;
            shop_inbox_kinds = fresh.shop_inbox_kinds;
            shop_inbox_days = fresh.shop_inbox_days;
        }

        private void ResetSlots(LifeData fresh)
        {
            in_progress = fresh.in_progress;
            play_seconds = fresh.play_seconds;
            school = fresh.school;
            school_slot = fresh.school_slot;
            town = fresh.town;
            span = fresh.span;
            education = fresh.education;
            loans = fresh.loans;
            look = fresh.look;
            life_coins = fresh.life_coins;
            job = fresh.job;
            work_start = fresh.work_start;
            work_life = fresh.work_life;
            dev = fresh.dev;
            pending_events = fresh.pending_events;
            finance = fresh.finance;
            housing = fresh.housing;
            credit_grade = fresh.credit_grade;
            family = fresh.family;
            day_flow = fresh.day_flow;
        }
    }

    /// <summary>
    /// 은퇴·엔딩 칸이에요 (<c>life.retirement</c>, 결정 144·145). 은퇴 여부·은퇴 직전 월급은 직장 칸
    /// (<see cref="CareerData"/>)에 있어서 여기 다시 담지 않아요.
    /// </summary>
    [Serializable]
    public sealed class RetirementSaveData
    {
        /// <summary>채운 엔딩 <c>EndingKind</c>의 이름이에요 (번호는 안 써요).</summary>
        public List<string> filled = new List<string>();
    }

    /// <summary>생존 게이지 (체력·건강·멘탈).</summary>
    [Serializable]
    public sealed class SurvivalData
    {
        /// <summary>체력.</summary>
        public int stamina;
        /// <summary>건강.</summary>
        public int health;
        /// <summary>멘탈.</summary>
        public int mental;
    }

    /// <summary>돈. 번 돈과 유료로 산 돈을 나눠요 (명세서 8-4).</summary>
    [Serializable]
    public sealed class WalletData
    {
        /// <summary>게임 속 소득으로 번 원.</summary>
        public long money_earned;
        /// <summary>유료로 산 원.</summary>
        public long money_purchased;
    }

    /// <summary>
    /// 진로예요. <c>performance</c>는 로드맵 2단계 칸이고, 나머지는 직장 칸이에요 (S17, 구현계획_저장 Task 4a).
    /// <c>performance</c>는 <c>long</c> 그대로 <c>WorkSession.Performance</c>를 담아요.
    /// 직장이 안 붙었으면(<c>attached == false</c>) 나머지는 기본값이에요.
    /// </summary>
    [Serializable]
    public sealed class CareerData
    {
        /// <summary>실적 (예전 칸).</summary>
        public long performance;
        /// <summary>직장 세션이 붙었는지 (<c>_attached</c>).</summary>
        public bool attached;
        /// <summary>직장을 시작한 칸 번호 (<c>_startSlot</c>).</summary>
        public int start_slot;
        /// <summary>올해 월급 합계 (<c>_yearPay</c>).</summary>
        public int year_pay;
        /// <summary>올해 생활비 합계 (<c>_yearLiving</c>).</summary>
        public int year_living;
        /// <summary>실적 이월 (<c>_performanceCarry</c>, S11).</summary>
        public int performance_carry;
        /// <summary>올해 앱 수입 (<c>_yearApp</c>).</summary>
        public int year_app;
        /// <summary>직급 단계 (<c>Level</c>).</summary>
        public int level;
        /// <summary>받은 월급 합계 (<c>PaidTotal</c>).</summary>
        public long paid_total;
        /// <summary>월급 받은 횟수.</summary>
        public int pay_count;
        /// <summary>지금 직급에서 보낸 해 수.</summary>
        public int years_in_rank;
        /// <summary>일한 해 합계.</summary>
        public int total_years;
        /// <summary>대출 상환 비율 (%).</summary>
        public int repay_percent;
        /// <summary>평판.</summary>
        public int reputation;
        /// <summary>상사 호감.</summary>
        public int boss_favor;
        /// <summary>번아웃 연속 횟수.</summary>
        public int burnout_streak;
        /// <summary>대기 중인 휴직 원인 (<c>LeaveCause</c>).</summary>
        public int pending_leave;
        /// <summary>은퇴했는지 (<c>IsRetired</c>): 정년, 예약, 사직한 뒤 취준 해의 은퇴.</summary>
        public bool retired;
        /// <summary>승진 트랙 (<c>WorkTrack</c>).</summary>
        public int track;
        /// <summary>승진 탈락 연속 횟수.</summary>
        public int miss_streak;
        /// <summary>독기 (<c>Grit</c>).</summary>
        public bool grit;
        /// <summary>승진 시험을 봤는지.</summary>
        public bool exam_taken;
        /// <summary>승진 시험 점수.</summary>
        public int exam_score;
        /// <summary>옛 특급 주사위 결과예요. 이제 안 써요 (결정 661). 옛 저장 모양 때문에 칸은 남겨요.</summary>
        public bool special_won;
        /// <summary>올해 이직을 알아봤는지 (<c>_soughtThisYear</c>, S12).</summary>
        public bool sought_this_year;
        /// <summary>이직 시즌 중인지 (<c>_seeking</c>).</summary>
        public bool seeking;
        /// <summary>이직 제안이 있는지 (<c>_transferOffer</c>).</summary>
        public bool transfer_offer;
        /// <summary>지금 회사에서 보낸 해 수.</summary>
        public int company_years;
        /// <summary>사직이 대기 중인지.</summary>
        public bool resign_pending;
        /// <summary>은퇴를 예약했는지. 예전 세이브에 없으면 false예요 (결정 439).</summary>
        public bool retire_pending;
        /// <summary>은퇴·사직 결산 때 월급(원). 예전 세이브에 없으면 0이에요.</summary>
        public int last_pay;
        /// <summary>사직했는지.</summary>
        public bool resigned;
        /// <summary>이직 횟수.</summary>
        public int company_changes;
        /// <summary>승진 시험 문항이 있는지 (<c>_examRun</c>, S16).</summary>
        public bool has_exam_run;
        /// <summary>승진 시험 문항 (S16, 결정 386).</summary>
        public QuizSaveData exam_run = new QuizSaveData();
    }
}
