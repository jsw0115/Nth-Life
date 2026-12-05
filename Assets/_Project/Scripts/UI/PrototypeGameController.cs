using System;
using System.Collections;
using NthLife.Characters;
using NthLife.Core;
using NthLife.DataModels;
using NthLife.Life;
using UnityEngine;

namespace NthLife.UI
{
    /// <summary>
    /// 데이터를 읽어 세션을 만들고, 화면을 바꿔요 (기술 설계 4-1, 게임 흐름 4-1). Main 씬에 하나 둬요.
    /// </summary>
    public sealed class PrototypeGameController : MonoBehaviour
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
        private TownLoop _loop;
        private bool _touring;
        private float _delay;
        private int _shownSeconds;
        private Place _destination;
        private Place _tourPlace;
        private bool _locked;
        private Action _afterPopup; // 안내 팝업의 [확인] 뒤에 이어 갈 동작 (휴학 결과 등)
        private bool _bedtime;
        private bool _bedtimeNext;
        private float _sleepElapsed;
        private float _startedAt;
        private int _pendingTier;
        private string _pendingGender;
        private const float RestSeconds = 3f; // 칸이 끝난 뒤 결과를 읽는 시간 (결정 313, 초안)
        private const float SleepSeconds = 4f; // 저녁부터 아침까지(19:00~07:00)가 흐르는 실제 시간 (초안)
        // shortcut: 옷장은 앱을 끄면 사라져요. 세이브(SaveData.account.closet)를 화면에 연결할 때 그 값을 넘겨요.
        private readonly Closet _closet = new Closet(new ClosetData());
        private LifeCoins _coins = new LifeCoins();
        private Appearance _look = new Appearance();
        private int _yearCoins;

        /// <summary>
        /// 화면 8개의 계층을 만들어요. 에디터 메뉴가 부르고, 이미 만들었으면 버튼 연결만 해요.
        /// </summary>
        public void BuildViews()
        {
            var ui = new UiFactory(_assets);
            foreach (ScreenView view in Views())
            {
                view.EnsureBuilt(ui);
            }
        }

        /// <summary>
        /// 시작 화면만 보이게 해요.
        /// </summary>
        public void ShowOnlyStart()
        {
            ShowOnly(_start);
        }

        private void Start()
        {
            if (!LoadData())
            {
                return;
            }

            BuildViews();
            Subscribe();
            _grade.Map.Tapped += OnPlaceTapped;
            _grade.Map.Arrived += OnArrived;
            ShowOnlyStart();
        }

        private ScreenView[] Views()
        {
            return new ScreenView[]
            {
                _start, _grade, _choice, _result, _hospital, _earlyEnd, _admission, _trackPick, _examResult, _pathPick,
                _enrollResult, _leavePick, _termBill, _familyEvent, _graduation, _final, _closetView,
            };
        }

        private bool LoadData()
        {
            var choices = JsonUtility.FromJson<ChoiceTable>(_choicesJson.text);
            var schools = JsonUtility.FromJson<SchoolTable>(_schoolsJson.text);
            _rules = JsonUtility.FromJson<PrototypeRulesData>(_rulesJson.text);
            _universities = JsonUtility.FromJson<UniversityTable>(_universitiesJson.text);
            string error = PrototypeDataCheck.Validate(choices, schools, _rules)
                ?? PrototypeDataCheck.ValidateUniversities(_universities);
            if (error != null)
            {
                Debug.LogError("[Prototype] 데이터 오류: " + error);
                return false;
            }

            _random = new SystemRandom(Environment.TickCount);
            _schools = schools;
            _session = new SchoolLifeSession(choices, schools, _rules, _random);
            _presenter = new PrototypePresenter(_session, _rules, schools);
            return true;
        }

        private void Subscribe()
        {
            _start.GenderChosen += gender => Guarded(() => StartLife(gender));
            _grade.ActionPressed += () => Guarded(ShowOnlyStart);
            _result.Confirmed += () => Guarded(OnResultConfirmed);
            _hospital.Confirmed += () => Guarded(OnHospitalConfirmed);
            _earlyEnd.Confirmed += () => Guarded(ShowFinal);
            _familyEvent.Confirmed += () => Guarded(OnPopupConfirmed);
            SubscribeAdmission();
            _final.RestartPressed += () => Guarded(ShowOnlyStart);
            _final.TourPressed += () => Guarded(StartTour);
            _grade.ClosetPressed += () => Guarded(OpenCloset);
            _grade.SkipPressed += () => Guarded(SkipSleep);
            _closetView.Closed += () => Guarded(_closetView.Hide);
            _closetView.Changed += OnOutfitChanged;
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
            _pendingTier = _random.Next(_rules.allowance_per_slot.Length);
            _pendingGender = gender;
            _admission.Bind(_presenter.SchoolPick(_pendingTier, OnSchoolPicked));
            ShowOnly(_admission);
        }

        private void OnSchoolPicked(string schoolId)
        {
            Guarded(() => BeginLife(_pendingTier, _pendingGender, schoolId));
        }

        private void BeginLife(int tier, string gender, string schoolId)
        {
            _session.Start(tier, gender, schoolId);
            _admissionSession = new AdmissionSession(_session, _schools, _universities, _random);
            _admissionPresenter = new AdmissionPresenter(_session, _admissionSession, _rules, _schools, _universities);
            _university = new UniversitySession(_session, _admissionSession, _universities, _random);
            _universityPresenter = new UniversityPresenter(_session, _university, _rules);
            _loop = new TownLoop(_session, _rules);
            _touring = false;
            _bedtime = false;
            _bedtimeNext = false;
            _grade.SetSkip(false);
            _sleepElapsed = 0f;
            _delay = 0f;
            _startedAt = Time.realtimeSinceStartup;
            Debug.Log($"[Prototype] 새 인생 시작: 성별 {gender}, 집안 형편 {tier + 1}단계, 학교 {schoolId}");
            NewLook(gender);
            RefreshTown();
            _grade.Map.Teleport(Place.Home);
            ShowOnly(_grade);
            NextSlot();
        }

        // 마을이 보이고 팝업이 없을 때만 시간이 흘러요 (마을 방치 화면 설계 4장).
        private void Update()
        {
            if (_loop == null || _touring || !_grade.gameObject.activeSelf || PopupOpen())
            {
                return;
            }

            if (_bedtime)
            {
                Sleep();
            }
            else if (_delay > 0f)
            {
                WaitForNextSlot();
            }
            else if (_loop.Tick(Time.unscaledDeltaTime))
            {
                FinishPlaceSlot();
            }
            else
            {
                ShowStatus();
            }

            ShowClock();
            ShowHint();
        }

        // 아래 버튼 위 안내: 다음에 할 일을 고르라고 하고, 예약한 뒤에는 무엇이 예약됐는지 알려 줘요 (결정 310).
        private void ShowHint()
        {
            if (_bedtime || _bedtimeNext)
            {
                _grade.Map.SetHint("잘 시간이에요 · 푹 자고 일어나서 골라요", false);
            }
            else if (_loop.Queued.HasValue)
            {
                string next = UiText.PlaceName(_loop.Queued.Value);
                _grade.Map.SetHint($"다음은 {next} · 다시 누르면 취소", false);
            }
            else
            {
                _grade.Map.SetHint("다음에 할 일을 아래에서 골라 주세요", true);
            }
        }

        // 취침 시간(결정 308): 집에 가서 잠을 자요. 저녁 7시부터 아침 7시까지가 SleepSeconds 동안 흘러요.
        private void Sleep()
        {
            _grade.Map.SetClock(GameClock.DayEndMinutes);
            if (_grade.Map.Walking)
            {
                _grade.SetStatus("잘 시간 · 집으로 가는 중");
                return;
            }

            if (_sleepElapsed == 0f)
            {
                _grade.Map.SetAction("rest");
                _grade.Map.Bubble("쿨쿨…");
            }

            _sleepElapsed += Mathf.Min(Time.unscaledDeltaTime, TownLoop.MaxStep);
            _grade.Map.SetClock(GameClock.Asleep(_sleepElapsed / SleepSeconds));
            _grade.SetStatus($"저녁·취침 · {GameClock.Text(GameClock.Asleep(_sleepElapsed / SleepSeconds))}");
            if (_sleepElapsed >= SleepSeconds)
            {
                WakeUp();
            }
        }

        // 잠을 건너뛰어요 (결정 309). 자는 동안은 효과가 없어서 바로 아침이 돼요.
        private void SkipSleep()
        {
            if (!_bedtime)
            {
                return;
            }

            if (_grade.Map.Walking || _grade.Map.CurrentScene != "home")
            {
                _grade.Map.Teleport(Place.Home);
                _loop.Arrive();
            }

            WakeUp();
        }

        private void WakeUp()
        {
            _grade.SetSkip(false);
            _bedtime = false;
            _sleepElapsed = 0f;
            _grade.Map.Bubble(string.Empty);
            _grade.Map.SetAction("idle");
            _grade.SetStatus(string.Empty);
            NextSlot();
        }

        private void ShowClock()
        {
            if (!_bedtime)
            {
                _grade.Map.SetClock(_loop.ClockMinutes);
            }
        }

        private void WaitForNextSlot()
        {
            _delay -= Mathf.Min(Time.unscaledDeltaTime, TownLoop.MaxStep);
            if (_delay <= 0f && _bedtimeNext)
            {
                GoToBed();
            }
            else if (_delay <= 0f)
            {
                NextSlot();
            }
        }

        private void GoToBed()
        {
            _bedtimeNext = false;
            _bedtime = true;
            _grade.SetSkip(true);
            _sleepElapsed = 0f;
            _loop.GoToBed();
            _grade.Map.SetAction("idle");
            _grade.Map.WalkTo(Place.Home);
        }

        private bool PopupOpen() =>
            _hospital.gameObject.activeSelf || _earlyEnd.gameObject.activeSelf || _closetView.gameObject.activeSelf
            || _familyEvent.gameObject.activeSelf;

        private void NextSlot()
        {
            if (_session.IsEarlyEnded)
            {
                _earlyEnd.Show();
                return;
            }

            if (_session.IsSchoolLifeComplete)
            {
                ShowSchoolLifeEnd();
                return;
            }

            if (!ShowCampusStep())
            {
                StartSlot(_loop.Begin());
            }
        }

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

        // 고교(재수 포함)가 끝나면 진로 성향 고르기로, 대학이 끝나면 졸업 화면으로 가요.
        private void ShowSchoolLifeEnd()
        {
            if (_university.Started)
            {
                ShowGraduation();
                return;
            }

            ShowTrackPick();
        }

        // 휴학 제안이나 등록금을 처리한 뒤 마을로 돌아와 이어서 칸을 시작해요.
        private void ResumeCampus()
        {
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

        // 휴학은 한 해가 한꺼번에 지나가니, 무엇이 바뀌었는지 안내하고 [확인]을 누르면 이어서 다녀요 (설계 4-3).
        private void OnLeaveTaken(LeaveKind kind)
        {
            _university.TakeLeave(kind);
            RefreshTown();
            ShowOnly(_grade);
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
                (tuition, living) => Guarded(() => OnTermSettled(tuition, living))));
            ShowOnly(_termBill);
        }

        private void OnTermSettled(bool borrowTuition, bool borrowLiving)
        {
            _university.SettleTerm(borrowTuition, borrowLiving);
            ResumeCampus();
        }

        private void ShowGraduation()
        {
            _graduation.Bind(_universityPresenter.Graduation(() => Guarded(OnServeMilitary), () => Guarded(ShowFinal)));
            ShowOnly(_graduation);
        }

        private void OnServeMilitary()
        {
            _university.ServeMilitary();
            ShowGraduation();
        }

        private void StartSlot(SlotKind kind)
        {
            _presenter.Snapshot();
            RefreshTown();
            _grade.Map.SetNext(_loop.Queued);
            if (kind == SlotKind.Hospital)
            {
                _hospital.Bind(_presenter.HospitalRecovery());
                _hospital.Show();
            }
            else if (kind == SlotKind.Choice)
            {
                _choice.Bind(_presenter.Choice(_loop.Slot, OnChoicePicked, OnForcedRestPicked));
                ShowOnly(_choice);
            }
            else
            {
                BeginPlaceSlot();
            }
        }

        private void BeginPlaceSlot()
        {
            _shownSeconds = -1;
            int allowance = _rules.allowance_per_slot[_session.WealthTier];
            _grade.Map.Float($"용돈 +{UiText.Number(allowance)}원");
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

        private void FinishPlaceSlot()
        {
            _grade.Map.Float(_presenter.FloatText());
            _grade.Map.SetAction("idle");
            RefreshTown();
            bool yearOver = _session.IsYearComplete && !_session.IsEarlyEnded;
            string coins = _yearCoins > 0 ? $" · 코인 +{_yearCoins}" : string.Empty;
            _grade.SetStatus(yearOver ? "한 해가 지났어요" + coins : string.Empty);
            _grade.Map.SetNext(null);
            _delay = RestSeconds;
            _bedtimeNext = yearOver;
            ShowFamilyEvent(_university.RollFamily()); // 칸마다 한 번 (결과 화면을 거치는 칸은 OnResultConfirmed에서)
        }

        // 칸이 끝난 직후에는 끝난 해를, 진행 중에는 지금 해를 보여 줘요.
        private void RefreshTown()
        {
            bool yearDone = _loop.Slot == null && _session.IsYearComplete;
            _yearCoins = yearDone ? _coins.ForYears(_session.SlotsDone / _rules.slots_per_year) : 0;
            _closet.Earn(_yearCoins);
            _grade.SetCoins(_closet.Coins);
            _grade.Bind(_presenter.Grade(yearDone));
            _grade.Map.SetAffordable(_loop.CanDo, _loop.IsClosed);
        }

        private void OnPlaceTapped(Place place)
        {
            if (_bedtime || _bedtimeNext)
            {
                _grade.Map.Bubble("잘 시간이에요");
                return;
            }

            bool queue = !_touring && _loop.SlotLocked;
            if (!(_touring || _loop.Tap(place)))
            {
                _grade.Map.Bubble(_loop.IsClosed(place) ? "방학이라 학교는 쉬어요" : "돈이 모자라요");
                return;
            }

            _grade.Map.Bubble(string.Empty);
            if (queue)
            {
                _grade.Map.SetNext(_loop.Queued);
                _shownSeconds = -1;
                ShowStatus();
            }
            else if (_touring || !_loop.Arrived)
            {
                _tourPlace = place;
                if (_touring)
                {
                    LookForTour();
                }

                _grade.Map.SetAction("idle");
                _grade.Map.WalkTo(place);
            }
            else
            {
                ShowActivity();
            }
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

            _loop.Arrive();
            ShowActivity();
        }

        private void ShowActivity()
        {
            _shownSeconds = -1;
            if (_loop.Slot == null || _loop.Kind != SlotKind.Place)
            {
                return;
            }

            if (_loop.Place == Place.Outing)
            {
                _grade.Map.SetVenue(Places.VenueOf(_loop.Pick));
            }

            string action = _loop.Paused ? "tired" : Places.ActionFor(_loop.Place, _loop.Pick);
            _grade.Map.SetAction(action);
            _grade.Map.Bubble(_loop.Paused ? "너무 힘들어..." : string.Empty);
            ShowStatus();
        }

        private void ShowStatus()
        {
            if (_loop.Slot == null || _loop.Kind != SlotKind.Place)
            {
                return;
            }

            int left = Mathf.CeilToInt(TownLoop.SlotSeconds - _loop.Elapsed);
            if (left == _shownSeconds)
            {
                return;
            }

            _shownSeconds = left;
            _grade.SetStatus(StatusText(left));
        }

        private string StatusText(int secondsLeft)
        {
            if (_loop.Paused)
            {
                return "시간이 멈췄어요. 장소를 눌러 주세요";
            }

            if (!_loop.Arrived)
            {
                return "걸어가는 중";
            }

            string title = _loop.Resting ? "강제 휴식" : _loop.Pick?.title;
            string next = _loop.Queued.HasValue ? $" · 다음: {UiText.PlaceName(_loop.Queued.Value)}" : string.Empty;
            return $"{title} 하는 중 · {secondsLeft}초{next}";
        }

        private void StartTour()
        {
            _touring = true;
            _grade.Bind(_presenter.Tour());
            _grade.SetStatus("장소를 눌러 고교 생활을 구경해요");
            _grade.Map.SetClock(-1);
            _grade.SetSkip(false);
            _grade.Map.SetNext(null);
            _grade.Map.Teleport(Place.Home);
            ShowOnly(_grade);
        }

        private void OnChoicePicked(ChoiceData choice)
        {
            Guarded(() =>
            {
                _session.Choose(choice);
                _destination = Places.Of(choice);
                ShowResult(choice.title, choice.category);
            });
        }

        private void OnForcedRestPicked()
        {
            Guarded(() =>
            {
                _session.ChooseForcedRest();
                _destination = Place.Home;
                ShowResult("강제 휴식", "rest");
            });
        }

        private void OnHospitalConfirmed()
        {
            _session.ConfirmHospital();
            _destination = Place.Home;
            ShowResult("입원", "hospital");
        }

        private void ShowResult(string title, string categoryKey)
        {
            _result.Bind(_presenter.Result(title, categoryKey));
            ShowOnly(_result);
        }

        private void OnResultConfirmed()
        {
            _loop.Finish(_destination);
            FamilyEvent family = _university.RollFamily();
            RefreshTown();
            _grade.SetStatus(string.Empty);
            ShowOnly(_grade);
            _grade.Map.SetAction("idle");
            _grade.Map.WalkTo(_loop.Place);
            _delay = RestSeconds;
            ShowFamilyEvent(family);
        }

        // 연애를 시작하거나 헤어지면 팝업을 띄우고, 확인할 때까지 시간이 멈춰요 (대학 4년 설계 4-7).
        private void ShowFamilyEvent(FamilyEvent family)
        {
            if (family == FamilyEvent.None)
            {
                return;
            }

            _familyEvent.Bind(_universityPresenter.FamilyPopup(family));
            _familyEvent.Show();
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

        private void OnTrackPicked(string track)
        {
            _admissionSession.ChooseTrack(track);
            _examResult.Bind(_admissionPresenter.ExamResult());
            ShowOnly(_examResult);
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

        private void OnApply(string universityId, string majorId)
        {
            Guarded(() => OnApplied(_admissionSession.Apply(universityId, majorId)));
        }

        private void OnJunior()
        {
            Guarded(() => OnApplied(_admissionSession.ApplyJuniorCollege()));
        }

        // 합격하면 입학 결과로, 불합격이면 안내를 띄우고 다시 고르게 해요.
        private void OnApplied(ApplyResult result)
        {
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
            ShowEnrollResult();
        }

        private void ShowEnrollResult()
        {
            _enrollResult.Bind(_admissionPresenter.EnrollResult());
            ShowOnly(_enrollResult);
        }

        // 입학했으면 대학 4년(전문대 2년)을 마을에서 이어가고, 진학하지 않았으면 바로 결과로 가요.
        private void OnEnrollNext()
        {
            if (_admissionSession.SkippedCollege)
            {
                ShowFinal();
                return;
            }

            _university.Begin();
            _grade.SetStatus(string.Empty);
            _bedtimeNext = false;
            ShowOnly(_grade);
            NextSlot();
        }

        // 재수: 한 해(칸 3개)를 마을에서 더 보내고 다시 진로 성향 고르기로 와요 (결정 126).
        private void OnRetake()
        {
            _admissionSession.StartRetake();
            _grade.SetStatus(string.Empty);
            _bedtimeNext = false;
            ShowOnly(_grade);
            NextSlot();
        }

        private void ShowFinal()
        {
            float seconds = Time.realtimeSinceStartup - _startedAt;
            string result = _session.IsEarlyEnded ? "조기 종료" : _session.EnrolledSchoolId;
            Debug.Log($"[Prototype] 한 판 끝: {result}, {_session.SlotsDone}칸, 플레이 {seconds:F1}초 (결정 46, 102)");
            FinalScreenData summary = _presenter.Final(seconds);
            summary.Enrollment = EnrollmentLine();
            _final.Bind(summary);
            int bonus = _coins.ForEnding();
            _closet.Earn(bonus);
            _grade.SetCoins(_closet.Coins);
            _final.ShowCoins(bonus > 0 ? $"엔딩 코인 +{bonus} · 모은 코인 {_closet.Coins}" : string.Empty);
            ShowOnly(_final);
        }

        // 입학 줄 아래에 대학을 끝까지 다닌 판만 졸업 요약을 이어 붙여요. 조기 종료한 판에는 붙이지 않아요.
        private string EnrollmentLine()
        {
            if (_session.IsEarlyEnded)
            {
                return string.Empty;
            }

            string line = _admissionPresenter.EnrollSummary();
            return _university.IsGraduated ? line + "\n" + _universityPresenter.GraduationSummary() : line;
        }

        private void ShowOnly(ScreenView target)
        {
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

            _locked = true;
            action();
            StartCoroutine(UnlockNextFrame());
        }

        private IEnumerator UnlockNextFrame()
        {
            yield return null;
            _locked = false;
        }
    }
}
