using System;
using System.Collections;
using System.Linq;
using NthLife.Characters;
using NthLife.Core;
using NthLife.DataModels;
using NthLife.Gauges;
using NthLife.Life;
using UnityEngine;

namespace NthLife.UI
{
    /// <summary>
    /// 데이터를 읽어 세션을 만들고, 화면을 바꿔요 (기술 설계 4-1, 게임 흐름 4-1). Main 씬에 하나 둬요.
    /// </summary>
    public sealed partial class PrototypeGameController : MonoBehaviour
    {
        [SerializeField] private TextAsset _choicesJson;
        [SerializeField] private TextAsset _schoolsJson;
        [SerializeField] private TextAsset _rulesJson;
        [SerializeField] private TextAsset _universitiesJson;
        [SerializeField] private UiAssets _assets;
        [SerializeField] private StartView _start;
        [SerializeField] private GradeView _grade;
        [SerializeField] private ChoiceView _choice;
        [SerializeField] private ResultView _result;
        [SerializeField] private HospitalPopup _hospital;
        [SerializeField] private EarlyEndPopup _earlyEnd;
        [SerializeField] private AdmissionView _admission;
        [SerializeField] private TrackPickView _trackPick;
        [SerializeField] private ExamResultView _examResult;
        [SerializeField] private PathPickView _pathPick;
        [SerializeField] private EnrollResultView _enrollResult;
        [SerializeField] private LeavePickView _leavePick;
        [SerializeField] private TermBillView _termBill;
        [SerializeField] private FamilyEventPopup _familyEvent;
        [SerializeField] private GraduationView _graduation;
        [SerializeField] private FinalView _final;
        [SerializeField] private ClosetView _closetView;
        [SerializeField] private AchievementView _achievements;

        private SchoolLifeSession _session;
        private PrototypePresenter _presenter;
        private SchoolTable _schools;
        private UniversityTable _universities;
        private AdmissionSession _admissionSession;
        private AdmissionPresenter _admissionPresenter;
        private UniversitySession _university;
        private UniversityPresenter _universityPresenter;
        private PrototypeRulesData _rules;
        private IRandom _random;
        private IRandom _delegateRandom; // 수능 [맡기기] 점수. 기존 무작위 순서가 바뀌지 않게 따로 써요 (91차 670)
        private TownLoop _loop;
        private bool _touring;
        private float _delay;
        private Place _tourPlace;
        private bool _locked;
        private Action _afterPopup; // 안내 팝업의 [확인] 뒤에 이어 갈 동작 (휴학 결과 등)
        private float _startedAt;
        private int _pendingTier;
        private string _pendingGender;
        private const float RestSeconds = 3f; // 칸이 끝난 뒤 결과를 읽는 시간 (결정 313, 초안)
        // 옷장은 세이브(SaveData.account.closet)를 감싸요. Start의 OpenSaves가 불러온 값으로 바꿔요 (결정 299).
        private Closet _closet = new Closet(new ClosetData());
        // 기기 날짜예요. 주말 출근과 출석이 읽어요 (결정 358). 테스트는 가짜 시계로 바꿔요.
        private IClock _clock = new SystemClock();
        private LifeCoins _coins = new LifeCoins();
        private Appearance _look = new Appearance();
        private int _yearCoins;
        private EndingLedger _endings = new EndingLedger(); // 이번 인생에서 채운 엔딩이에요 (결정 145)

        /// <summary>
        /// 화면 8개의 계층을 만들어요. 에디터 메뉴가 부르고, 이미 만들었으면 버튼 연결만 해요.
        /// </summary>
        public void BuildViews()
        {
            _ui ??= new UiFactory(_assets);
            foreach (ScreenView view in Views())
            {
                view.EnsureBuilt(_ui);
            }
        }

        // 마을 위 큰 버튼이에요. 고교 생활 구경에서는 마무리 화면으로 돌아가요.
        private void OnGradeAction()
        {
            if (!_touring)
            {
                ShowOnlyStart();
                return;
            }

            _touring = false;
            _grade.Map.SetPerson(_look, _closet);
            ShowOnly(_final);
        }

        /// <summary>
        /// 시작 화면만 보이게 해요. 정산하고 다음 인생이 아직이면 시작 화면 대신 [다음 인생] 카드예요.
        /// </summary>
        public void ShowOnlyStart()
        {
            if (_saves?.Data?.account.legacy.pending == true)
            {
                OpenNextLife();
                return;
            }

            ShowOnly(_start);
        }

        private void Start()
        {
            if (!LoadData())
            {
                return;
            }

            BuildViews();
            OpenSaves();
            OpenSound();
            ApplyWornTitle();
            Subscribe();
            _grade.Map.Tapped += OnPlaceTapped;
            _grade.Map.Arrived += OnArrived;
            _grade.Map.BubbleTapped += OnBubbleTapped;
            bool resumed = TryResumeLife(); // 저장한 판이 있으면 그 판의 화면으로 켜요 (구현계획_저장 S5·S9)
            StampAttendance(); // 앱을 켠 날의 출석 도장 (결정 6, 358). 이어 한 판은 되살릴 때 이미 찍었어요
            if (!resumed)
            {
                ShowOnlyStart();
            }
        }

        private ScreenView[] Views()
        {
            var school = new ScreenView[]
            {
                _start, _grade, _choice, _result, _hospital, _earlyEnd, _admission, _trackPick, _suneungPlay,
                _examResult, _pathPick, _enrollResult, _leavePick, _termBill, _familyEvent, _graduation, _final,
                _closetView, _achievements,
            };
            return school.Concat(JobViews()).Concat(WorkViews()).ToArray();
        }

        private bool LoadData()
        {
            var choices = JsonUtility.FromJson<ChoiceTable>(_choicesJson.text);
            var schools = JsonUtility.FromJson<SchoolTable>(_schoolsJson.text);
            _rules = JsonUtility.FromJson<PrototypeRulesData>(_rulesJson.text);
            _universities = JsonUtility.FromJson<UniversityTable>(_universitiesJson.text);
            string error = PrototypeDataCheck.Validate(choices, schools, _rules)
                ?? PrototypeDataCheck.ValidateUniversities(_universities) ?? PrototypeDataCheck.ValidateWork(choices)
                ?? LoadQuizBank() ?? LoadSuneungBank();
            if (error != null)
            {
                Debug.LogError("[Prototype] 데이터 오류: " + error);
                return false;
            }

            _random = new SystemRandom(Environment.TickCount);
            _familyRandom = _familyRandom ?? _random; // 가족 굴림도 같은 무작위예요 (F14). 테스트가 먼저 넣었으면 그것이에요
            _rivalRandom = _rivalRandom ?? new SystemRandom(Environment.TickCount + 1);
            _delegateRandom = _delegateRandom ?? new SystemRandom(Environment.TickCount + 3);
            _schools = schools;
            _choices = choices;
            NewSchoolSession();
            return true;
        }

        private void Subscribe()
        {
            _start.GenderChosen += gender => Guarded(() => OnGenderChosen(gender));
            _grade.ActionPressed += () => Guarded(OnGradeAction);
            _result.Confirmed += () => Guarded(OnResultConfirmed);
            _hospital.Confirmed += () => Guarded(OnHospitalConfirmed);
            _earlyEnd.Confirmed += () => Guarded(ShowFinal);
            _familyEvent.Confirmed += () => Guarded(OnPopupConfirmed);
            SubscribeAdmission();
            _final.RestartPressed += () => Guarded(ShowOnlyStart);
            _final.AlbumPressed += () => Guarded(() => ShowAlbum(0));
            _final.TourPressed += () => Guarded(StartTour);
            _grade.MenuPressed += () => Guarded(OnMenuPressed);
            _grade.SpeedPressed += () => Guarded(OnSpeedPressed);
            _closetView.Closed += () => Guarded(() => CloseToMenu(_closetView));
            _achievements.Closed += () => Guarded(() => CloseToMenu(_achievements));
            _closetView.Changed += OnOutfitChanged;
            SubscribeWork();
        }

        private void SubscribeAdmission()
        {
            _examResult.NextPressed += () => Guarded(ShowPathPick);
            _pathPick.SkipPressed += () => Guarded(OnSkipCollege);
            _pathPick.RetakePressed += () => Guarded(OnRetake);
            _enrollResult.NextPressed += () => Guarded(OnEnrollNext);
        }

        private void OpenCloset()
        {
            TownMap map = _grade.Map;
            _closetView.Open(_closet, _look, map.Gender, map.Stage, map.Track);
            _closetView.Show();
        }

        private void OnOutfitChanged()
        {
            _grade.Map.Dress();
            _grade.SetCoins(_closet.Coins);
            SaveAccount(); // 사기·입기 직후에 저장해요 (저장 설계 2장)
        }

        // 생김새는 인생마다 새로 정해요 (결정 297). 옷장과 코인은 계정에 남아요 (결정 299).
        private void NewLook(string gender)
        {
            OutfitTable table = _assets.Parts != null ? _assets.Parts.Wardrobe?.Table : null;
            _look = table != null ? Appearance.Roll(table, gender, _random) : new Appearance();
            _coins = new LifeCoins();
            _grade.Map.SetPerson(_look, _closet);
            _grade.SetCoins(_closet.Coins);
        }

        // 성별을 고르면 집안 형편을 굴리고, 학교를 고르는 화면으로 가요 (결정 314). 인생은 학교를 고른 뒤 시작해요.
        private void StartLife(string gender)
        {
            _next = null;
            ShowSchoolPick(RolledTier(), gender, () => Guarded(() => BackToName(gender)));
        }

        private void ShowSchoolPick(int tier, string gender, Action back = null)
        {
            _pendingTier = tier;
            _pendingGender = gender;
            AdmissionScreenData data = _presenter.SchoolPick(tier, OnSchoolPicked);
            data.Back = back;
            foreach (SchoolCardData school in data.Schools)
            {
                Action pick = school.Pick;
                school.Pick = () => Guarded(() => ConfirmSchool(school, pick));
            }

            _admission.Bind(data);
            ShowOnly(_admission);
        }

        private void OnSchoolPicked(string schoolId)
        {
            Guarded(() => BeginLife(_pendingTier, _pendingGender, schoolId));
        }

        // 새 판: 판의 세션을 새로 만든 뒤 학교 세션을 시작하고 첫 칸으로 가요 (구현계획_저장 Task 5a).
        private void BeginLife(int tier, string gender, string schoolId)
        {
            BuildSessions();
            _session.Start(tier, gender, schoolId, _next?.Talents);
            TakeNextLife();
            TakePickedName();
            _rival = Rival.Roll(_rivalRandom, _rivalNames, _name); // 이름이 정해진 뒤. 늘 덮어써 앞 인생 것이 안 남아요
            _lifeActive = true;
            _startedAt = Time.realtimeSinceStartup;
            Debug.Log($"[Prototype] 새 인생 시작: 성별 {gender}, 집안 형편 {tier + 1}단계, 학교 {schoolId}");
            NewLook(gender);
            ApplyWornTitle();
            RefreshTown();
            _grade.Map.Teleport(Place.Home);
            ShowOnly(_grade);
            NextSlot();
            _heardMoney = HeardMoneyNow; // 시작 돈과 첫 용돈은 학교 카드에서 번 돈이 아니라서 조용해요 (게시판 7)
            ShowSaveNoticeOnce(); // 앱을 켜고 첫 인생에서만 (결정 426)
        }

        // 학교 세션 위에 이 판의 세션(입시·대학·취준·마을)과 발표자를 새로 만들고 직장·돈·기간·밤을 비워요. 학교 세션을
        // 시작하거나(Start) 칸을 시작하지(NextSlot) 않아요: 새 판(BeginLife)과 이어 하기(TryResumeLife)가 같이 써요.
        private void BuildSessions()
        {
            _admissionSession = new AdmissionSession(_session, _schools, _universities, _random, _delegateRandom);
            _admissionPresenter = new AdmissionPresenter(_session, _admissionSession, _rules, _schools, _universities);
            _university = new UniversitySession(_session, _admissionSession, _universities, _random);
            _university.TermGraded += letter => _grade.Map.Float($"이번 학기 학점 {letter}");
            _universityPresenter = new UniversityPresenter(_session, _university, _rules);
            _presenter.SetUniversity(_university);
            NewJob(); // 직장·돈을 비우고 발표자의 직장도 비워요
            NewSchoolEvents();
            _grade.Hud.DropFloat();
            _loop = NewLoop();
            ClearSpan();
            ClearNight();
            ClearEnding();
            _touring = false;
            _name = string.Empty; // 앞 인생의 이름은 따라오지 않아요
            _delay = 0f;
            _afterPopup = null; // 앞 판(깨진 이어 하기 포함)의 팝업·이직 시즌 동작을 남기지 않아요 (최종 리뷰)
            _afterTransfer = null;
            ClearFamily();
        }

        // 아래 버튼 위 안내: 다음에 할 일을 고르라고 하고, 예약한 뒤에는 무엇이 예약됐는지 알려 줘요 (결정 310).
        private void ShowHint()
        {
            if (_span != null)
            {
                _grade.Map.SetHint($"{UiText.SpanName(_spanKind)}이에요 · 한 해가 지나면 돌아와요", false);
            }
            else if (_loop.Paused)
            {
                _grade.Map.SetHint(UiText.PausedHint, false, true);
            }
            else if (NightInSlot)
            {
                _grade.Map.SetHint(UiText.SleepHint, false);
            }
            else if (_loop.Queued is Place queued) // 버튼과 같은 이름으로 불러요 (게시판 62)
            {
                _grade.Map.SetHint($"다음은 {UiText.TownName(queued, _session.TownStage)} · 다시 누르면 취소", false);
            }
            else
            {
                _grade.Map.SetHint(ChooseHint(), true);
            }
        }

        private const int LowGaugeMargin = 10; // 멈춤 기준보다 이만큼 위부터 미리 알려요 (초안, 게시판 54)

        private (int low, GaugeType type, int stop, string next) _hintFor; // _chooseHint를 만든 값
        private string _chooseHint;

        // 매 프레임 불려요. 글자에 드는 값(가장 낮은 게이지, 멈춤 기준, 고르는 칸)이 바뀔 때만 글자를 새로 만들어요.
        private string ChooseHint()
        {
            GaugeType type = GaugeTypes.Survival[0];
            foreach (GaugeType other in GaugeTypes.Survival)
            {
                type = _session.Gauges.Get(other) < _session.Gauges.Get(type) ? other : type;
            }

            string next = _loop.SlotLocked ? TargetTerm() : string.Empty;
            var now = (_session.Gauges.Get(type), type, _rules.warning_threshold, next);
            if (_chooseHint == null || _hintFor != now)
            {
                _hintFor = now;
                _chooseHint = HintFor(now);
            }

            return _chooseHint;
        }

        // 게이지가 멈춤 기준에 가까우면 그 말을, 진행 중인 칸이면 어느 칸을 고르는지를 적어요 (게시판 19·54).
        private static string HintFor((int low, GaugeType type, int stop, string next) now)
        {
            (int low, GaugeType type, int stop, string next) = now;
            if (low < stop && next.Length > 0)
            {
                return UiText.RestNextHint(next);
            }

            if (low < stop + LowGaugeMargin)
            {
                return UiText.LowGaugeHint(type, stop, next);
            }

            return next.Length > 0 ? UiText.NextSlotHint(next) : "다음에 할 일을 아래에서 골라 주세요";
        }

        // 자퇴한 고교 구간은 학기 대신 직장 칸 이름이에요 (결정 719).
        private string TargetTerm() => _session.IsWorkPhase || _session.TownStage == "dropout"
            ? UiText.WorkTerm(_loop.TargetSlotInYear) : UiText.TermName(_loop.TargetSlotInYear);

        // 칸 사이 쉬는 시간(결과를 읽는 시간)이 지나면 다음 칸을 시작해요. 날짜는 건너뛰지 않아요.
        private void WaitForNextSlot(float seconds)
        {
            _delay -= Mathf.Min(seconds, TownLoop.MaxStep);
            if (_delay <= 0f)
            {
                _delay = 0f; // 음수로 남으면 그 칸의 저장이 이어 하기에서 거부돼요 (FlowSection delay >= 0)
                _stallNote = null; // 다음 멈춤은 같은 상태여도 다시 남겨요 (결정 528)
                NextSlot();
            }
        }

        private bool PopupOpen() => CardOpen() || _moneyMenu.gameObject.activeSelf;

        // [돈] 메뉴를 뺀 창이에요. 메뉴를 보는 동안에는 시간이 흘러서 (E-10), 날이 가는지는 이것으로 봐요.
        private bool CardOpen() =>
            _hospital.gameObject.activeSelf || _earlyEnd.gameObject.activeSelf || _closetView.gameObject.activeSelf
            || _familyEvent.gameObject.activeSelf || _workCard.gameObject.activeSelf || _tapRush.gameObject.activeSelf
            || _achievements.gameObject.activeSelf; // 업적·출석 화면도 옷장처럼 시간이 멈춰요

        private void NextSlot()
        {
            if (_session.IsEarlyEnded)
            {
                ShowEarlyEnd();
                return;
            }

            if (ShowUnseenCrisis() || ShowStageStep())
            {
                return;
            }

            if (_session.IsSchoolLifeComplete)
            {
                ShowSchoolLifeEnd();
                return;
            }

            StartSlot(BeginSlotAtDawn()); // 칸 사이에는 집에서 자다가 새 칸 아침에 깨요
        }

        // 빚으로 끝난 판은 조기 종료 팝업 없이 마무리 화면에 이유를 적어요. 팝업 글자는 씬에 있어 바꿀 수 없어요 (결정 533).
        private void ShowEarlyEnd()
        {
            if (_session.EndedByDebt)
            {
                ShowFinal();
            }
            else
            {
                _earlyEnd.Show();
            }
        }

        // 취업을 시작한 판은 취준 해가 끝나도 학교를 끝낸 화면으로 가지 않아요 (취업 구현 계획 Task 9).
        // 직장이 시작되면 취업 분기를 타지 않아요 (입사 뒤 JobPhase.Joined가 계속 Join이라서, 직장 Task 6).
        // 사직해 취준 해를 지나는 동안은 다시 취업 분기예요 (구현계획_이직휴직 Task 6).
        // 엔딩 카드와 노후는 그보다 먼저예요 (구현계획_엔딩대물림 G3·G5).
        private bool ShowStageStep() =>
            ShowLifeStep() || ShowDropoutStep() || ShowRivalStep()
            || (Employed != null ? ShowWorkStep() : ShowJobStep() || ShowCampusStep());

        // 대학 한 해·학기가 시작될 때 처리할 일(휴학 제안, 등록금)이 있으면 그 화면을 띄우고 true예요.
        private bool ShowCampusStep()
        {
            CampusStep step = _university.NextStep();
            if (step == CampusStep.LeaveOffer)
            {
                ShowLeaveOffer();
            }
            else if (step == CampusStep.TermBill)
            {
                ShowTermBill();
            }

            return step != CampusStep.None;
        }

        // 고교(재수 포함)가 끝나면 진로 성향 고르기로, 대학이 끝나면 졸업 화면으로 가요. 검정고시에 붙지 않은 자퇴생은 수능 전에
        // [한 해 더]·[취업 준비]를 골라요 (구현계획_고교자퇴 R5).
        private void ShowSchoolLifeEnd()
        {
            if (_university.Started)
            {
                ShowGraduation();
                return;
            }

            if (GedFailed)
            {
                ShowFailedAtGraduation();
                return;
            }

            ShowTrackPick();
        }

        // 휴학 제안이나 등록금을 처리한 뒤 마을로 돌아와 이어서 칸을 시작해요. 처리한 결정은 바로 저장해요 (S3 ③).
        private void ResumeCampus()
        {
            SaveLifeIfAllowed();
            RefreshTown();
            ShowOnly(_grade);
            NextSlot();
        }

        private void ShowLeaveOffer()
        {
            _leavePick.Bind(_universityPresenter.LeaveOffer(
                kind => Guarded(() => OnLeaveTaken(kind)), () => Guarded(OnLeaveDeclined)));
            ShowOnly(_leavePick);
        }

        // 휴학은 마을에서 3월 1일부터 2월 28일까지 하루씩 지나가요 (하루 흐름 R3). 다 지나면 무엇이 바뀌었는지
        // 안내하고 [확인]을 누르면 이어서 다녀요 (설계 4-3).
        private void OnLeaveTaken(LeaveKind kind)
        {
            StartSpan(_university.StartLeave(kind), kind, SpanEnd.LeavePopup);
        }

        private void ShowLeavePopup(LeaveKind kind)
        {
            RefreshTown();
            _afterPopup = ResumeCampus;
            _familyEvent.Bind(_universityPresenter.LeavePopup(kind));
            _familyEvent.Show();
        }

        private void OnPopupConfirmed()
        {
            _familyEvent.Hide();
            Action next = _afterPopup;
            _afterPopup = null;
            next?.Invoke();
        }

        private void OnLeaveDeclined()
        {
            _university.DeclineLeave();
            ResumeCampus();
        }

        private void ShowTermBill()
        {
            _termBill.Bind(_universityPresenter.TermBill(
                (tuition, living) => Guarded(() => OnTermSettled(tuition, living)),
                living => Guarded(() => OnTermMixed(living))));
            ShowOnly(_termBill);
        }

        private void OnTermMixed(bool borrowLiving)
        {
            _university.SettleTermMixed(borrowLiving);
            ResumeCampus();
        }

        private void OnTermSettled(bool borrowTuition, bool borrowLiving)
        {
            _university.SettleTerm(borrowTuition, borrowLiving);
            ResumeCampus();
        }

        private void ShowGraduation()
        {
            GraduationScreenData graduation = _universityPresenter.Graduation(
                () => Guarded(OnServeMilitary), () => Guarded(StartJobSearch));
            graduation.Dress = _grade.Map.DressLikeMe;
            _graduation.Bind(graduation);
            ShowOnly(_graduation);
            PayMoment(CoinMoment.Graduation, "졸업");
        }

        private void OnServeMilitary()
        {
            StartSpan(_university.StartMilitaryService(), LeaveKind.Military, SpanEnd.Graduation);
        }

        // 칸을 시작해 보기를 뽑은 바로 뒤 저장해요: 꺼도 선택 칸의 보기를 다시 뽑지 못해요 (S3 ②).
        private void StartSlot(SlotKind kind)
        {
            _runningTitle = null;
            _resultCategory = null;
            _presenter.Snapshot();
            RefreshTown();
            _grade.Map.SetNext(_loop.Queued);
            SaveLifeIfAllowed();
            if (kind == SlotKind.Place || kind == SlotKind.Parenting) // 육아 칸은 고를 것 없이 집에서 흘러요 (결정 472)
            {
                BeginPlaceSlot();
                return;
            }

            ShowWaitingSlot();
        }

        // 고르기를 기다리는 칸: 입원 칸은 입원 안내를, 선택 칸은 뽑은 보기의 선택 화면을 띄워요. 이어 하기도 불러요 (S5 ④).
        private void ShowWaitingSlot()
        {
            if (_loop.Kind == SlotKind.Hospital)
            {
                BindHospital();
                _hospital.Show();
                return;
            }

            ChoiceScreenData data = _presenter.Choice(_loop.Slot, OnChoicePicked, OnForcedRestPicked);
            _grade.Map.SetClock(ClockNow); // 마을 시계는 마을이 보일 때만 가서 앞 칸의 마지막 밤이에요 (게시판 42)
            _grade.Map.SetSeason(SeasonNow, OnBreak);
            data.Scene = _grade.Map.PlacePicture;
            _choice.Bind(data);
            ShowOnly(_choice);
        }

        // 직장의 입원 칸은 휴직 안내(쓰러짐·번아웃), 그 밖에는 학창 시절 입원 안내예요 (결정 238·346). 사직 해 마지막
        // 칸에 쓰러져 잡힌 취준 첫 칸, 재입사 때 잡혀 있던 입원 칸도 휴직 안내예요 (휴직 까닭이 남아 있어요).
        private void BindHospital()
        {
            if (!ShopOwner && _work != null && _work.PendingLeave != LeaveCause.None) // 사직 전 휴직 까닭은 빼요
            {
                _hospital.Bind(_workPresenter.Leave(_work.PendingLeave, _presenter.HospitalRecovery()));
                return;
            }

            _hospital.Bind(_presenter.HospitalRecovery());
        }

        private void BeginPlaceSlot()
        {
            if (_session.GetsAllowance) // 직장과 사직 뒤 취준 해에는 용돈이 없어요 (직장 뼈대 설계 3-2, 결정 416)
            {
                SoundPlayer.Play(SfxId.MoneyIn);
                _grade.Map.Float($"용돈 +{UiText.Number(_session.SlotAllowance)}원"); // 칸 날수 비례 (결정 390)
            }

            if (!_loop.Arrived)
            {
                if (!_grade.Map.Walking)
                {
                    _grade.Map.WalkTo(_loop.Place);
                }

                return;
            }

            ShowActivity();
        }

        // 칸 끝 글자는 윗줄 효과, 아랫줄 개발자 결과 알림(리팩토링·스택 카드·블로그·앱, 결정 410)이에요.
        // 월급 "+₩" 글자는 돈 칩에서만 떠요 (OnWorkDay, 효과 글자에서는 빼요, 결정 411).
        private void FinishPlaceSlot(WorkNews news)
        {
            _grade.Map.Float(UiText.SlotFloat(_presenter.FloatText(), UiText.WorkNewsText(news, _work)));
            _grade.Map.SetAction("idle");
            RefreshTown();
            bool yearOver = _session.IsYearComplete && !_session.IsEarlyEnded;
            string coins = _yearCoins > 0 ? $" · 코인 +{_yearCoins}" : string.Empty;
            _grade.SetStatus(yearOver ? "한 해가 지났어요" + coins : string.Empty);
            _grade.Map.SetNext(null);
            _delay = RestSeconds;
            RollFamilyAtSlotEnd(); // 칸마다 한 번 (결과 화면을 거치는 칸은 OnResultConfirmed에서)
            ShowFamilyCards();
        }

        // 칸이 끝난 직후에는 끝난 해를, 진행 중에는 지금 해를 보여 줘요.
        private void RefreshTown()
        {
            // 이 화면이 지금 값을 다 보여 주므로, 같은 프레임의 하루 새로고침(ShowDay)이 끝난 해 화면을 덮지 않게 해요.
            _dayPassed = false;
            bool yearDone = _loop.Slot == null && _session.IsYearComplete;
            _yearCoins = yearDone ? _coins.ForYears(_session.SlotsDone / _rules.slots_per_year) : 0;
            _closet.Earn(_yearCoins);
            _grade.SetCoins(_closet.Coins);
            if (_yearCoins > 0)
            {
                SaveLifeOrAccount(); // 코인을 준 해(판)와 함께 써요: 따로 쓰면 켤 때 같은 해 코인을 또 받아요 (Task 5b)
            }

            GradeScreenData town = _presenter.Grade(yearDone);
            // 칩만 다음 칸(새 해)이에요: 해 끝에 뜨는 카드·팝업과 같은 때를 가리켜요 (결정 527·575)
            town.Hud = _presenter.Grade(false).Hud;
            _grade.Bind(town);
            _grade.Map.SetAffordable(_loop, Employed); // 직장의 [취미]는 닫혀 보이지 않아요 (구현계획_직장말풍선 E4)
            ShowFamilyAtHome();
            ShowHeadMark();
            ShowOffice(true);
        }

        // 직장의 [취미] 버튼은 워라밸 카드를 열어요 (구현계획_직장말풍선 E4). 그 밖에는 그 장소로 가요.
        private void OnPlaceTapped(Place place)
        {
            if (!_touring && (Retired || PhoneOpen))
            {
                return; // 노후나 핸드폰 뒤의 장소 단추는 안 눌려요 (게시판 3-5)
            }

            SoundPlayer.Play(SfxId.Tap);
            if (Employed != null && place == Place.Playground && _span == null && !_touring)
            {
                OpenLifePoints();
                return;
            }

            TapPlace(place);
        }

        private void TapPlace(Place place)
        {
            bool queue = !_touring && _loop.SlotLocked;
            if (RefuseTap(place))
            {
                return;
            }

            _grade.Map.Bubble(string.Empty);
            ShowPlanBar(place);
            if (queue)
            {
                _grade.Map.SetNext(_loop.Queued);
                ShowStatus();
            }
            else if (_touring || !_loop.Arrived)
            {
                WalkToTapped(place);
            }
            else
            {
                ShowActivity();
            }
        }

        // 한 해짜리 기간 중이거나 장소가 받아 주지 않으면 이유를 말풍선으로 보여 주고 true예요. 받아 주면 그 장소를 골라요.
        private bool RefuseTap(Place place)
        {
            if (_span != null)
            {
                _grade.Map.Bubble($"{UiText.SpanName(_spanKind)}이에요");
                return true;
            }

            if (_touring || _loop.Tap(place))
            {
                return false;
            }

            _grade.Map.Bubble(RefusedText(place));
            return true;
        }

        private void WalkToTapped(Place place)
        {
            if (KeepSleepingOnTap())
            {
                return;
            }

            _tourPlace = place;
            if (_touring)
            {
                LookForTour();
            }

            _grade.Map.SetAction("idle");
            _grade.Map.WalkTo(place);
        }

        // 누를 수 없는 버튼의 말풍선: 돈 부족, 방학·쉬는 곳, 직장의 닫힌 [부업]·[취미]는 그 이유예요 (직장 설계 3-2).
        private string RefusedText(Place place)
        {
            bool next = _loop.SlotLocked; // 진행 중이면 다음 칸 얘기라고 밝혀요 (게시판 19)
            if (!_loop.IsClosed(place))
            {
                return next ? UiText.NoMoneyNext(TargetTerm()) : "돈이 모자라요";
            }

            bool vacation = !_loop.ClosedForStage(place);
            string later = next && vacation ? UiText.ClosedNext(TargetTerm()) : UiText.ClosedTap(vacation);
            return WorkClosedReason(place) ?? later;
        }

        // 고교 생활 보기는 입학한 학교의 모습으로 보여 줘요.
        private void LookForTour()
        {
            GradeScreenData tour = _presenter.Tour();
            _grade.Map.SetLook(tour.Gender, tour.Stage, tour.Track);
        }

        private void OnArrived()
        {
            if (_touring)
            {
                _grade.Map.SetAction(Places.ActionFor(_tourPlace, null));
                _grade.SetStatus("장소를 눌러 고교 생활을 구경해요");
                return;
            }

            if (OnNightArrived())
            {
                return;
            }

            _loop.Arrive();
            ShowActivity();
        }

        private void StartTour()
        {
            _touring = true;
            _grade.Hud.DropFloat();
            ClearNight();
            LeaveOffice();
            _grade.Map.SetPerson(_look, null); // 구경하는 동안은 옷장 옷이 아니라 고교 교복이에요 (게시판 83-4)
            _grade.Map.SetFamily(null);
            _grade.Map.SetSweetheart(null);
            _grade.Map.SetMark(StatusMark.None, string.Empty);
            _grade.Bind(_presenter.Tour());
            _grade.SetStatus("장소를 눌러 고교 생활을 구경해요");
            _grade.Map.SetDate(null);
            _grade.Map.SetClock(TimeOfDay.NoonMinutes); // 구경은 늘 낮이에요
            _grade.Map.SetTapBubble(null);
            _grade.Map.SetNext(null);
            _grade.Map.Teleport(Place.Home);
            ShowOnly(_grade);
        }

        private void ShowResult(string title, string categoryKey)
        {
            _result.Bind(_presenter.Result(title, categoryKey));
            ShowOnly(_result);
        }

        // 선택·입원 칸은 날짜가 모두 지난 뒤 결과 화면을 보여 줘요. [확인]하면 마을에서 잠깐 쉬고 다음 칸이에요.
        private void OnResultConfirmed()
        {
            RollFamilyAtSlotEnd();
            RefreshTown();
            _grade.SetStatus(string.Empty);
            ShowOnly(_grade);
            _grade.Map.SetAction(_atOffice ? "type" : "idle");
            _delay = RestSeconds;
            SaveLifeIfAllowed(); // 칸 쉬는 시간 시작 (S3 ③)
            ShowFamilyCards();
        }

        // 고교 3년(또는 재수 한 해)이 끝나면 진로 성향 고르기부터 이어가요 (수능·대학 입학 설계 4-1).
        private void ShowTrackPick()
        {
            if (_admissionSession.Phase == AdmissionPhase.Retake)
            {
                _admissionSession.FinishRetake();
            }

            _trackPick.Bind(_admissionPresenter.TrackPick(key => Guarded(() => OnTrackPicked(key))));
            ShowOnly(_trackPick);
        }

        // 수능을 시작해요. 고른 성향을 바로 저장해요 (S3 ③).
        private void OnTrackPicked(string track)
        {
            if (track == AdmissionPresenter.WorkKey)
            {
                _admissionSession.GoStraightToWork();
                SaveLifeIfAllowed();
                ShowEnrollResult();
                return;
            }

            _admissionSession.StartExam(track);
            SaveLifeIfAllowed();
            ShowExamArea();
        }

        private void ShowExamResult()
        {
            ExamResultScreenData data = _admissionPresenter.ExamResult();
            data.RivalText = RivalPresenter.ExamLine(_rival, _admissionSession.Exam, _admissionSession.RetakeCount);
            _examResult.Bind(data);
            ShowOnly(_examResult);
        }

        // 이어 하기: 입시 화면 단계면 그 화면을 다시 띄워요 (S5 ⑤). 결과는 이미 세션에 있어서 다시 굴리지 않아요.
        private void ShowAdmissionScreen()
        {
            switch (ResumeRules.AdmissionScreenOf(_admissionSession.Phase, _university.Started, JobStarted))
            {
                case AdmissionScreen.ExamArea:
                    ShowExamArea();
                    break;
                case AdmissionScreen.ExamResult:
                    ShowExamResult();
                    break;
                case AdmissionScreen.PathPick:
                    ShowPathPick();
                    break;
                case AdmissionScreen.MajorInterview:
                    ResumeMajorInterview();
                    break;
                case AdmissionScreen.EnrollResult:
                    ShowEnrollResult();
                    break;
            }
        }

        private void ShowPathPick()
        {
            if (_admissionSession.Phase == AdmissionPhase.ExamResult)
            {
                _admissionSession.ContinueToPath();
            }

            _pathPick.Bind(_admissionPresenter.PathPick(OnApply, OnJunior));
            ShowOnly(_pathPick);
        }

        // 학과 면접을 봐요 (결정 730). 그 전공의 문제가 없으면(씬에 묶음이 안 이어짐) 예전처럼 바로 판정해요.
        private void OnApply(string universityId, string majorId)
        {
            Guarded(() =>
            {
                if (_quizBank.HasMajor(majorId))
                {
                    StartMajorInterview(() =>
                        _admissionSession.BeginInterview(universityId, majorId, _quizBank, _random));
                    return;
                }

                OnApplied(_admissionSession.Apply(universityId, majorId));
            });
        }

        private void OnJunior()
        {
            Guarded(() =>
            {
                if (_quizBank.HasMajor(null))
                {
                    StartMajorInterview(() => _admissionSession.BeginJuniorInterview(_quizBank, _random));
                    return;
                }

                OnApplied(_admissionSession.ApplyJuniorCollege());
            });
        }

        // 면접 없이 판정한 뒤예요. 합격하면 입학 결과로, 불합격이면 안내를 띄우고 다시 고르게 해요. 굴린 판정이라 바로
        // 저장해요 (S3 ③).
        private void OnApplied(ApplyResult result)
        {
            SaveLifeIfAllowed();
            HearSuccess(result.Admitted);
            if (result.Admitted)
            {
                ShowEnrollResult();
                return;
            }

            _pathPick.Bind(_admissionPresenter.PathPick(OnApply, OnJunior));
            _pathPick.ShowNotice(_admissionPresenter.RejectedNotice(result));
        }

        private void OnSkipCollege()
        {
            _admissionSession.SkipCollege();
            SaveLifeIfAllowed();
            ShowEnrollResult();
        }

        private void ShowEnrollResult()
        {
            EnrollResultScreenData enrolled = _admissionPresenter.EnrollResult();
            enrolled.Dress = _admissionSession.SkippedCollege ? null : (Action<CharacterRig>)_grade.Map.DressLikeMe;
            _enrollResult.Bind(enrolled);
            ShowOnly(_enrollResult);
        }

        // 입학했으면 대학 4년(전문대 2년)을 마을에서 이어가고, 진학하지 않았으면 취업(SCR-35)으로 가요.
        private void OnEnrollNext()
        {
            if (_admissionSession.SkippedCollege)
            {
                StartJobSearch();
                return;
            }

            _university.Begin();
            SaveLifeIfAllowed(); // 대학을 시작했어요 (S3 ③: 대학 고르기)
            _grade.SetStatus(string.Empty);
            ShowOnly(_grade);
            NextSlot();
        }

        // 재수: 한 해(칸 4개)를 마을에서 더 보내고 다시 진로 성향 고르기로 와요 (결정 126).
        private void OnRetake()
        {
            _admissionSession.StartRetake();
            _grade.SetStatus(string.Empty);
            ShowOnly(_grade);
            NextSlot();
        }

        // 엔딩·조기 종료 화면이에요. 화면을 보여 주기 전에 정산과 판 비우기를 함께 써서, 이 화면에서 꺼도 다시 켜면
        // [다음 인생] 카드예요 (구현계획_저장 S10, 구현계획_엔딩대물림 G14).
        private void ShowFinal()
        {
            _lifeActive = false; // 판이 끝났어요: [처음으로]·구경 뒤에도 판을 저장하지 않아요 (Task 5a 리뷰 1)
            float seconds = Time.realtimeSinceStartup - _startedAt;
            string result = _session.IsEarlyEnded ? "조기 종료" : _session.EnrolledSchoolId;
            Debug.Log($"[Prototype] 한 판 끝: {result}, {_session.SlotsDone}칸, 플레이 {seconds:F1}초 (결정 46, 102)");
            FinalScreenData summary = _presenter.Final(seconds);
            summary.Enrollment = EnrollmentLine();
            MarkHired(summary);
            MarkWork(summary);
            MarkEnding(summary);
            int bonus = SettleLife(summary, (long)Math.Max(0f, seconds));
            summary.Record = string.Join("\n",
                new[] { summary.Record, PhonePresenter.AlbumLine(_phone) }.Where(line => !string.IsNullOrEmpty(line)));
            _final.Bind(summary);
            _grade.SetCoins(_closet.Coins);
            _final.ShowCoins(bonus > 0 ? $"엔딩 코인 +{bonus} · 모은 코인 {_closet.Coins}" : string.Empty);
            ShowOnly(_final);
        }

        // 입학 줄 아래에 대학을 끝까지 다닌 판만 졸업 요약을 이어 붙이고, 끝에 지금 가족을 적어요 (게시판 68).
        // 조기 종료한 판에는 붙이지 않아요. 노후에 생활비 빚으로 끝난 판은 다 산 인생이라 붙여요 (시뮬레이터 확인).
        private string EnrollmentLine()
        {
            if (_session.IsEarlyEnded && !_session.EndedByDebt)
            {
                return string.Empty;
            }

            // 진학을 정하기 전의 판은 적을 것이 없어요.
            if (!_admissionSession.SkippedCollege && _admissionSession.EnrolledUniversityId == null)
            {
                return string.Empty;
            }

            string line = _admissionPresenter.EnrollSummary();
            // IsGraduated는 조기 종료를 빼서, 빚으로 끝난 판은 대학을 다 다녔는지를 직접 봐요.
            bool graduated = _university.Started && _session.UniversityComplete;
            string study = graduated ? "\n" + _universityPresenter.GraduationSummary() : string.Empty;
            return $"{line}{study}\n{FamilyText()}";
        }

        private void ShowOnly(ScreenView target)
        {
            if (target != _grade)
            {
                _grade.Hud.ClearFloat(); // 떠 있던 월급 글자는 돌아올 때 다시 안 떠요. 아직 안 뜬 아랫줄만 떠요
            }

            foreach (ScreenView view in Views())
            {
                if (view == target)
                {
                    view.Show();
                }
                else
                {
                    view.Hide();
                }
            }
        }

        // 버튼을 빨리 두 번 눌러도 한 번만 처리해요 (화면 명세 5장 수용 기준, UI/UX 설계 6장).
        private void Guarded(Action action)
        {
            if (_locked)
            {
                return;
            }

            SoundPlayer.Play(SfxId.Tap);
            _locked = true;
            try
            {
                action();
            }
            finally
            {
                StartCoroutine(UnlockNextFrame()); // 예외가 나도 버튼이 영영 잠기지 않아요 (결정 426)
            }
        }

        private IEnumerator UnlockNextFrame()
        {
            yield return null;
            _locked = false;
        }
    }
}
