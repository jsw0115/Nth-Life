using System;
using NthLife.DataModels;
using NthLife.Life;
using NthLife.Save;
using UnityEngine;

namespace NthLife.UI
{
    /// <summary>
    /// 판 저장과 이어 하기예요 (구현계획_저장 Task 5a, S4·S5·S9·S12·S14·S18, 결정 382·428). 판 상태는 섹션이 되살리는 차례(S14)로
    /// 담고 되살리고, 켤 때 보여 줄 곳은 <see cref="ResumeRules"/>가 정해요. 언제 저장할지(날마다·결정 뒤·백그라운드)는 Task 5b예요.
    /// </summary>
    public sealed partial class PrototypeGameController
    {
        private ChoiceTable _choices; // 이어 하기가 막 만든 학교 세션에 되살려요 (Restore는 새 세션에만 돼요)

        // 판이 진행 중인지예요 (S1). 새 판(BeginLife)과 이어 하기 성공 때 켜고, 마무리 화면(ShowFinal)과 판 버리기(DropLife) 때
        // 꺼요. 끝난 판의 세션은 [처음으로] 뒤에도 학교 id를 들고 있어서 세션 값으로는 알 수 없어요 (Task 5a 리뷰 1).
        private bool _lifeActive;

        // 판을 저장해도 되는지 (S4): 마감 탭 연타 중이거나 안내 팝업의 이어 갈 동작이 남았으면 아니에요. _locked는 보지 않아요:
        // Guarded는 한 번에 끝나 백그라운드 저장이 반쯤 돈 동작을 볼 수 없고, 결정 뒤 저장(5b)은 Guarded 안에서 불러요 (S4와 다름).
        private bool CanSaveLife => LifeStarted && !_tapRush.gameObject.activeSelf && _afterPopup == null;

        // 판이 진행 중인지: 학교를 고른 뒤부터 마무리 화면 전까지예요 (S1). 구경은 마무리 뒤라 늘 아니에요.
        private bool LifeStarted => _lifeActive && !_touring;

        // 취업을 시작했는지 (입시 화면을 다시 띄울지 정할 때 써요, S5 ⑤).
        private bool JobStarted => _job.Phase != JobPhase.NotStarted;

        // 이 판의 섹션을 되살리는 차례(S14)로 만들어요. 저장(CaptureAll)도 같은 차례예요. 학자금 장부는 직장이 있으면 직장의 것,
        // 없으면 대학의 것이고, 되살린 직장은 그 장부를 그대로 받아요 (대학을 시작했으면 같은 객체, Task 4a).
        private LifeSections LifeSectionsFor()
        {
            LoanLedger loan = _work != null ? _work.Loan : _university.Loan;
            var sections = new LifeSections();
            sections.Add(new SchoolSection(_session));
            sections.Add(new AdmissionSection(_admissionSession));
            sections.Add(new UniversitySection(_university));
            sections.Add(new LoanSection(loan));
            sections.Add(new JobSection(_job));
            sections.Add(new WorkSection(() => _work, start => NewWork(start, loan)));
            sections.Add(new EventsSection(() => _work));
            sections.Add(new FinanceSection(_session, _random, () => _finance, AttachSavedFinance));
            AddSlotAndFlowSections(sections);
            return sections;
        }

        // 칸 중간·마을·기간은 대학·취준·직장이 보기와 거르기를 다시 붙인 뒤예요. 흐름은 직장이 붙은 뒤의 발표자 값을 덮어써서 맨 끝이에요.
        private void AddSlotAndFlowSections(LifeSections sections)
        {
            sections.Add(new SlotSection(_session));
            sections.Add(new TownSection(_loop));
            sections.Add(new SpanSection(() => _span, ResumeSpan));
            sections.Add(new LookSection(() => _look, look => _look = look));
            sections.Add(new CoinsSection(() => _coins, coins => _coins = coins));
            sections.Add(new FlowSection(CaptureFlow, RestoreFlow));
        }

        // 판을 담아 계정과 함께 한 번에 써요 (S10). 칸과 마을은 한 번에 담아야 맞아요 (Task 2b). DayPassed 안에서 부르지 않아요.
        private void SaveLife()
        {
            LifeData life = _saves.Data.life;
            LifeSectionsFor().CaptureAll(life);
            CaptureExtras(life);
            DateTime now = DateTime.SpecifyKind(_clock.UtcNow, DateTimeKind.Utc);
            _saves.Data.header.settled_until = new DateTimeOffset(now).ToUnixTimeMilliseconds();
            SaveAccount();
        }

        // 섹션 밖의 판 값: 지난 플레이 초(S18), 컨트롤러가 들고 있는 당첨 카드 상금·못 띄운 복권 글자 (Task 4b).
        private void CaptureExtras(LifeData life)
        {
            life.play_seconds = (long)Math.Max(0f, Time.realtimeSinceStartup - _startedAt);
            if (life.finance.has_finance)
            {
                life.finance.lottery_prize = _lotteryPrize;
                life.finance.lottery_float = _lotteryFloat ?? string.Empty;
            }
        }

        // 저장한 판이 있으면 다시 만들어 켤 때 화면을 띄우고 true예요 (S5). 실패하면 판만 버리고 계정은 그대로 둔 채 시작
        // 화면이에요 (S9).
        private bool TryResumeLife()
        {
            LifeData life = _saves?.Data?.life;
            if (life == null || !life.in_progress)
            {
                return false;
            }

            if (ResumeSafely(life))
            {
                return true;
            }

            DropLife(life);
            return false;
        }

        // 되살리기와 첫 화면을 모두 감싸요: 섹션이 알려 준 실패뿐 아니라 어떤 예외든 판을 버려요 (Task 1·2a 판정).
        private bool ResumeSafely(LifeData life)
        {
            try
            {
                string failed = RestoreLife(life);
                if (failed != null)
                {
                    Debug.LogWarning($"[Prototype] 저장한 판의 '{failed}'을 되살리지 못해 판을 버려요 (S9)");
                    return false;
                }

                _lifeActive = true; // 첫 화면이 곧바로 마무리(정년)로 가면 ShowFinal이 다시 꺼요
                ShowResumed(life);
                return true;
            }
            catch (Exception e)
            {
                _lifeActive = false;
                Debug.LogWarning("[Prototype] 저장한 판을 이어 하다 오류가 나서 판을 버려요 (S9): " + e.Message);
                return false;
            }
        }

        // 막 만든 학교 세션 위에 판을 다시 만들고 섹션 차례로 되살려요. 무작위를 뽑거나 칸을 시작하지 않아요.
        private string RestoreLife(LifeData life)
        {
            NewSchoolSession();
            BuildSessions();
            string failed = LifeSectionsFor().RestoreAll(life);
            if (failed == null)
            {
                RestorePlaySeconds(life.play_seconds);
            }

            return failed;
        }

        // 깨진 판을 비워 계정과 함께 쓰고, 다음 새 판을 위해 세션을 새로 만든 뒤 시작 화면을 보여요 (S9·S10).
        private void DropLife(LifeData life)
        {
            _lifeActive = false;
            LifeSections.Clear(life);
            SaveAccount();
            NewSchoolSession();
            BuildSessions();
            ShowOnlyStart();
        }

        private void NewSchoolSession()
        {
            _session = new SchoolLifeSession(_choices, _schools, _rules, _random);
            _presenter = new PrototypePresenter(_session, _rules, _schools);
        }

        private void RestorePlaySeconds(long seconds)
        {
            if (seconds < 0)
            {
                throw new ArgumentException("지난 플레이 시간이 음수예요.", nameof(seconds));
            }

            _startedAt = Time.realtimeSinceStartup - seconds;
        }

        // 되살린 판을 화면에 이어요. 이직 시즌은 판정 전에 닫고(S12), 이직 합격 뒤면 옮김 카드, 아니면 S5대로 정해요.
        private void ShowResumed(LifeData life)
        {
            ApplySpeed();
            _grade.Map.SetPerson(_look, _closet);
            CloseTransferSeason();
            if (!ResumeTransferHire())
            {
                ShowResumePoint(ResumeRules.PointOf(ResumeStateOf(life)));
            }

            Debug.Log($"[Prototype] 이어 하기: {_session.EnrolledSchoolId}, {_session.SlotsDone}칸");
        }

        private ResumeState ResumeStateOf(LifeData life)
        {
            bool inSlot = _loop.Slot != null;
            bool running = inSlot && (_loop.Kind == SlotKind.Place || _session.IsAccruing);
            return new ResumeState(QuizPending, life.pending_events.claimed_kind >= 0, running, _span != null,
                _delay > 0f, inSlot && !running, _admissionSession.Phase, _university.Started, JobStarted);
        }

        // 마을을 먼저 그린 뒤 그 위에 보여 줄 곳을 띄워요. 결과 화면·안내 팝업은 다시 띄우지 않아요 (이미 세션에 있음, S5).
        private void ShowResumePoint(ResumePoint point)
        {
            ShowResumedTown();
            switch (point)
            {
                case ResumePoint.Quiz:
                    ResumeQuiz();
                    break;
                case ResumePoint.Choice:
                    ShowWaitingSlot();
                    break;
                case ResumePoint.Admission:
                    ShowAdmissionScreen();
                    break;
                case ResumePoint.StageStep:
                    NextSlot();
                    break;
                default:
                    break; // 마을 (꺼낸 사건 카드는 Task 5b)
            }
        }

        private DayFlowSaveData CaptureFlow()
        {
            var data = new DayFlowSaveData
            {
                speed = _speed, span_kind = (int)_spanKind, delay = _delay,
                running_title = _runningTitle ?? string.Empty, result_category = _resultCategory ?? string.Empty,
            };
            _presenter.CaptureSlotStart(data);
            return data;
        }

        // 흐름 값을 되살려요. 배속은 버튼의 값이어야 하고, 기간이 있으면 기간 종류가 그 기간과 같아야 해요.
        private void RestoreFlow(DayFlowSaveData data)
        {
            if (!GameSpeed.IsSpeed(data.speed) || (_span != null && data.span_kind != (int)_span.LeaveKind))
            {
                throw new ArgumentException("하루 흐름의 배속이나 기간 종류가 맞지 않아요.", nameof(data));
            }

            _presenter.RestoreSlotStart(data);
            _speed = data.speed;
            _spanKind = (LeaveKind)data.span_kind;
            _delay = data.delay;
            _runningTitle = data.running_title.Length > 0 ? data.running_title : null;
            _resultCategory = data.result_category.Length > 0 ? data.result_category : null;
        }
    }
}
