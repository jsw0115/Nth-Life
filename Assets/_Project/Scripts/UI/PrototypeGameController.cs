using System;
using System.Collections;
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
        [SerializeField] private UiAssets _assets;
        [SerializeField] private StartView _start;
        [SerializeField] private GradeView _grade;
        [SerializeField] private ChoiceView _choice;
        [SerializeField] private ResultView _result;
        [SerializeField] private HospitalPopup _hospital;
        [SerializeField] private EarlyEndPopup _earlyEnd;
        [SerializeField] private AdmissionView _admission;
        [SerializeField] private FinalView _final;

        private SchoolLifeSession _session;
        private PrototypePresenter _presenter;
        private PrototypeRulesData _rules;
        private IRandom _random;
        private bool _yearDone;
        private bool _locked;
        private float _startedAt;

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
            InstallBackdrop();
            if (!LoadData())
            {
                return;
            }

            BuildViews();
            Subscribe();
            ShowOnlyStart();
        }

        // 캔버스의 Background 칸에 움직이는 배경을 붙여요. 데이터 오류가 나도 배경은 보이게 먼저 해요.
        private void InstallBackdrop()
        {
            Canvas canvas = _start.GetComponentInParent<Canvas>();
            Transform holder = canvas != null ? canvas.transform.Find("Background") : null;
            if (holder != null)
            {
                AnimatedBackdrop.Install(holder);
            }
        }

        private ScreenView[] Views()
        {
            return new ScreenView[] { _start, _grade, _choice, _result, _hospital, _earlyEnd, _admission, _final };
        }

        private bool LoadData()
        {
            var choices = JsonUtility.FromJson<ChoiceTable>(_choicesJson.text);
            var schools = JsonUtility.FromJson<SchoolTable>(_schoolsJson.text);
            _rules = JsonUtility.FromJson<PrototypeRulesData>(_rulesJson.text);
            string error = PrototypeDataCheck.Validate(choices, schools, _rules);
            if (error != null)
            {
                Debug.LogError("[Prototype] 데이터 오류: " + error);
                return false;
            }

            _random = new SystemRandom(Environment.TickCount);
            _session = new SchoolLifeSession(choices, schools, _rules, _random);
            _presenter = new PrototypePresenter(_session, _rules, schools);
            return true;
        }

        private void Subscribe()
        {
            _start.GenderChosen += gender => Guarded(() => StartLife(gender));
            _grade.ActionPressed += () => Guarded(OnGradeAction);
            _result.Confirmed += () => Guarded(OnResultConfirmed);
            _hospital.Confirmed += () => Guarded(OnHospitalConfirmed);
            _earlyEnd.Confirmed += () => Guarded(ShowFinal);
            _final.RestartPressed += () => Guarded(ShowOnlyStart);
        }

        private void StartLife(string gender)
        {
            int tier = _random.Next(_rules.allowance_per_slot.Length);
            _session.Start(tier);
            _yearDone = false;
            _startedAt = Time.realtimeSinceStartup;
            Debug.Log($"[Prototype] 새 인생 시작: 성별 {gender}, 집안 형편 {tier + 1}단계");
            ShowGrade();
        }

        private void ShowGrade()
        {
            _grade.Bind(_presenter.Grade(_yearDone));
            ShowOnly(_grade);
        }

        private void OnGradeAction()
        {
            if (!_yearDone)
            {
                BeginSlot();
                return;
            }

            _yearDone = false;
            if (_session.IsSchoolLifeComplete)
            {
                ShowAdmission();
                return;
            }

            ShowGrade();
        }

        private void BeginSlot()
        {
            SlotStart slot = _session.BeginSlot();
            _presenter.Snapshot();
            if (slot.IsHospital)
            {
                _hospital.Bind(_presenter.HospitalRecovery());
                _hospital.Show();
                return;
            }

            _choice.Bind(_presenter.Choice(slot, OnChoicePicked, OnForcedRestPicked));
            ShowOnly(_choice);
        }

        private void OnChoicePicked(ChoiceData choice)
        {
            Guarded(() =>
            {
                _session.Choose(choice);
                ShowResult(choice.title, choice.category);
            });
        }

        private void OnForcedRestPicked()
        {
            Guarded(() =>
            {
                _session.ChooseForcedRest();
                ShowResult("강제 휴식", "rest");
            });
        }

        private void OnHospitalConfirmed()
        {
            _session.ConfirmHospital();
            ShowResult("입원", "hospital");
        }

        private void ShowResult(string title, string categoryKey)
        {
            _result.Bind(_presenter.Result(title, categoryKey));
            ShowOnly(_result);
        }

        private void OnResultConfirmed()
        {
            if (_session.IsEarlyEnded)
            {
                _earlyEnd.Show();
                return;
            }

            _yearDone = _session.IsYearComplete;
            ShowGrade();
        }

        private void ShowAdmission()
        {
            _admission.Bind(_presenter.Admission(OnSchoolPicked));
            ShowOnly(_admission);
        }

        private void OnSchoolPicked(string schoolId)
        {
            Guarded(() =>
            {
                _session.Enroll(schoolId);
                ShowFinal();
            });
        }

        private void ShowFinal()
        {
            float seconds = Time.realtimeSinceStartup - _startedAt;
            string result = _session.IsEarlyEnded ? "조기 종료" : _session.EnrolledSchoolId;
            Debug.Log($"[Prototype] 한 판 끝: {result}, {_session.SlotsDone}칸, 플레이 {seconds:F1}초 (결정 46, 102)");
            _final.Bind(_presenter.Final(seconds));
            ShowOnly(_final);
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
