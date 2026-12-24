using System;
using NthLife.DataModels;
using NthLife.Life;
using NthLife.Save;
using UnityEngine;

namespace NthLife.UI
{
    /// <summary>
    /// 판 저장과 이어 하기예요 (구현계획_저장 Task 5a·5b, S3·S4·S5·S9·S12·S13·S14·S18, 결정 382·383·428·429). 판 상태는 섹션이
    /// 되살리는 차례(S14)로 담고 되살리고, 켤 때 보여 줄 곳은 <see cref="ResumeRules"/>가 정해요. 저장은 날마다(S3 ①), 칸을
    /// 시작한 뒤(②), 결정·굴림 바로 뒤(③), 백그라운드로 갈 때(④) <see cref="SaveLifeIfAllowed"/>로 해요.
    /// </summary>
    public sealed partial class PrototypeGameController
    {
        private ChoiceTable _choices; // 이어 하기가 막 만든 학교 세션에 되살려요 (Restore는 새 세션에만 돼요)

        // 판이 진행 중인지예요 (S1). 새 판(BeginLife)과 이어 하기 성공 때 켜고, 마무리 화면(ShowFinal)과 판 버리기(DropLife) 때
        // 꺼요. 끝난 판의 세션은 [처음으로] 뒤에도 학교 id를 들고 있어서 세션 값으로는 알 수 없어요 (Task 5a 리뷰 1).
        private bool _lifeActive;

        private Rival _rival = new Rival(); // 이 판의 소꿉친구 라이벌이에요. 없으면 Known이 false예요

        // 판을 저장해도 되는지 (S4): 마감 탭 연타 중이거나 안내 팝업의 이어 갈 동작이 남았으면 아니에요. _locked는 보지 않아요:
        // Guarded는 한 번에 끝나 백그라운드 저장이 반쯤 돈 동작을 볼 수 없고, 결정 뒤 저장(5b)은 Guarded 안에서 불러요 (S4와 다름).
        // 월급날 대출 카드를 기다리는 동안(Held)도 아니에요: 월급만 들어온 날을 저장하지 않아 다시 켜면 같은 월급날에 멈춰요 (결정 536).
        private bool CanSaveLife =>
            LifeStarted && !_tapRush.gameObject.activeSelf && _afterPopup == null && _loop?.Held != true;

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
            sections.Add(new ShopSection(() => _shop, NewShop));
            sections.Add(new EventsSection(() => _work, () => _shop));
            sections.Add(new FinanceSection(_session, _random, () => _finance, AttachSavedFinance));
            sections.Add(new HousingSection(_session, () => _finance));
            sections.Add(new FamilySection(() => _finance, _university));
            sections.Add(new RetirementSection(() => _endings, endings => _endings = endings));
            sections.Add(new SchoolEventsSection(_schoolEvents));
            sections.Add(new PhoneSection(_phone));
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

        // 판을 저장해도 되는 때(S4)만 판과 계정을 함께 저장해요 (S3). 결정·굴림 바로 뒤와 날마다 불러요.
        private void SaveLifeIfAllowed()
        {
            if (CanSaveLife)
            {
                SaveLife();
            }
        }

        // 판을 저장할 수 있으면 판과 계정을, 아니면 계정만 저장해요 (백그라운드·해 코인, S3 ④·S4). 계정만 쓰면 판은 앞 저장
        // 그대로예요.
        private void SaveLifeOrAccount()
        {
            if (CanSaveLife)
            {
                SaveLife();
                return;
            }

            SaveAccount();
        }

        // 판을 담아 계정과 함께 한 번에 써요 (S10). 칸과 마을은 한 번에 담아야 맞아요 (Task 2b). DayPassed 안에서 부르지 않아요.
        // 새 칸에 다 담은 뒤에만 세이브의 판을 바꿔요: 담다가 오류가 나면 앞 저장을 그대로 두고 계정만 써요(게임은 멈추지 않음).
        // 담기 오류는 버그라 오류 로그로 남겨요(테스트에서는 실패로 보여요).
        private void SaveLife()
        {
            try
            {
                RecordPhotos();
                var life = new LifeData();
                LifeSectionsFor().CaptureAll(life);
                CaptureExtras(life);
                _saves.Data.life = life;
                _saves.Data.header.settled_until = UnixNow();
            }
            catch (Exception e)
            {
                Debug.LogError($"[Prototype] 판을 담지 못해 앞 저장을 그대로 둬요: {e}");
            }

            SaveAccount();
        }

        // 섹션 밖의 판 값: 이름, 라이벌(WU-21), 지난 플레이 초(S18), 꺼낸 사건 카드(S13), 컨트롤러가 들고 있는 당첨 카드 상금·못 띄운 복권 글자
        // (Task 4b).
        private void CaptureExtras(LifeData life)
        {
            life.name = _name;
            life.rival = _rival.ToSave();
            _partner.Save(life.family);
            life.play_seconds = (long)Math.Max(0f, Time.realtimeSinceStartup - _startedAt);
            life.pending_events.claimed_kind = _claimedEvent;
            if (life.finance.has_finance)
            {
                life.finance.lottery_prize = _lotteryPrize;
                life.finance.lottery_float = _lotteryFloat ?? string.Empty;
            }
        }

        // 저장한 판이 있으면 다시 만들어 켤 때 화면을 띄우고 true예요 (S5). 실패하면 판만 버리고 계정은 그대로 둔 채 시작
        // 화면이에요 (S9). 되살린 뒤 저장한 때부터 지난 시간만큼 진행해요 (구현계획_오프라인 Task 4). 저장한 때는 첫 화면이
        // 저장하기 전에 읽어 둬요. 진행의 오류는 판을 버리지 않아요 (RunOfflineOrReload).
        private bool TryResumeLife()
        {
            LifeData life = _saves?.Data?.life;
            if (life == null || !life.in_progress)
            {
                return false;
            }

            long settled = _saves.Data.header.settled_until;
            if (!ResumeSafely(life))
            {
                DropLife();
                return false;
            }

            RunOfflineOrReload(settled);
            ShowSaveNoticeOnResume();
            return true;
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

                SkipPastPhotos(); // 첫 화면이 저장하기 전이에요
                StampAttendance(); // 직장·노후를 되살린 뒤, 첫 화면(노후 카드)이 뜨기 전에 찍어요 (게시판 83-7)
                _lifeActive = true; // 첫 화면이 곧바로 마무리(정년)로 가면 ShowFinal이 다시 꺼요
                ShowResumed(life);
                return true;
            }
            catch (Exception e)
            {
                _lifeActive = false;
                Debug.LogWarning($"[Prototype] 저장한 판을 이어 하다 오류가 나서 판을 버려요 (S9): {e}");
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
                _name = life.name ?? string.Empty;
                _rival = Rival.From(life.rival);
                _partner = Partner.From(life.family, _session.SlotsDone);
                RestorePlaySeconds(life.play_seconds);
                RestoreClaimed(life.pending_events.claimed_kind);
                SyncTeamRest(); // 의자 쉬기 덤은 저장하지 않아서 팀에서 다시 넣어요 (주거가 없어도 해요)
                _work?.SweepEventsAtYearEnd(); // 예전 세이브의 연말에 남은 일은 업무함에 (게시판 72)
            }

            return failed;
        }

        // 꺼낸 사건 카드를 되살려요 (S13, 결정 429). 없으면 -1이고, 있으면 사건 종류여야 하고 가게 사건은 장사 중인 가게가,
        // 직장 사건은 직장이 있어야 해요.
        private void RestoreClaimed(int kind)
        {
            bool fits = kind == -1 || (Enum.IsDefined(typeof(WorkEventKind), kind)
                && (ShopRules.IsShopEvent((WorkEventKind)kind) ? ShopRunning : _work != null));
            if (!fits)
            {
                throw new ArgumentException("꺼낸 사건 카드가 맞지 않아요.", nameof(kind));
            }

            _claimedEvent = kind;
        }

        // 끝난 판(엔딩·조기 종료)을 세이브에서 비워요. 계정과 함께 쓰는 것은 부르는 쪽이에요 (S10).
        private void ClearSavedLife()
        {
            if (_saves?.Data?.life != null)
            {
                LifeSections.Clear(_saves.Data.life);
            }
        }

        // 버리는 판(포기·깨진 이어 하기)을 비워 계정과 함께 쓰고, 다음 새 판을 위해 세션을 새로 만든 뒤 시작 화면을 보여요
        // (S9·S10). 앨범이 있으면 [다음 인생] 카드로 돌아가요. 쓴 환생석은 돌려주지 않아요 (결정 510). 첫 화면이
        // 저장한 뒤(SaveLife가 판 객체를 바꿈) 오류가 났을 수 있어 받은 판이 아니라 지금 세이브의 판을 비워요.
        private void DropLife()
        {
            _lifeActive = false;
            _rival = new Rival();
            ClearOldAgeNews(); // 노후에서 포기하면 카드에 보인 소식이 남아 있어요
            _achievementNews.Clear(); // 못 띄운 코인 소식이 다음 인생에 뜨지 않아요 (게시판 30)
            ClearSavedLife();
            AccountData account = _saves?.Data?.account;
            if (account != null)
            {
                account.legacy.pending |= account.life_album.Count > 0;
            }

            SaveAccount();
            NewSchoolSession();
            BuildSessions();
            ShowOnlyStart();
        }

        private void NewSchoolSession()
        {
            _session = new SchoolLifeSession(_choices, _schools, _rules, _random);
            _presenter = new PrototypePresenter(_session, _rules, _schools);
            _session.SlotCompleted += _ => _phone?.AddAllowance(_session.SlotAllowance);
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
                ShowResumePoint(ResumeRules.PointOf(ResumeStateOf(life.pending_events.claimed_kind >= 0)));
            }

            ShowMoveCardIfDue(); // 이사 카드를 못 본 채 껐으면 다시 띄워요 (카드가 뜨면 꺼 둔 진행은 쉬어요)
            if (FamilyStopsDue || (FamilyCardsWaiting && NothingLeftToRun))
            {
                ShowFamilyCardIfDue(); // 청혼·결혼 카드도 같아요 (이사 카드가 떠 있으면 그 뒤 Update가 띄워요)
            } // 연애 카드는 꺼 둔 진행 뒤에 Update가 띄워요 (E-08). 진행할 시간이 없으면 지금 띄워요
            Debug.Log($"[Prototype] 이어 하기: {_session.EnrolledSchoolId}, {_session.SlotsDone}칸");
        }

        private ResumeState ResumeStateOf(bool eventClaimed)
        {
            bool inSlot = _loop.Slot != null;
            bool running = inSlot && (_loop.Kind == SlotKind.Place || _session.IsAccruing);
            return new ResumeState(QuizPending, eventClaimed, running, _span != null,
                _delay > 0f, inSlot && !running, _admissionSession.Phase, _university.Started, JobStarted);
        }

        // 마을을 먼저 그린 뒤 그 위에 보여 줄 곳을 띄워요(Town이면 마을 그대로). 결과 화면·안내 팝업은 다시 띄우지 않아요
        // (이미 세션에 있음, S5).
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
                case ResumePoint.EventCard:
                    ShowClaimedCard();
                    break;
            }
        }

        // 꺼낸 사건 카드를 마을 위에 다시 띄워요 (S5 ②, 결정 429). 사건은 이미 꺼내서 다시 말풍선으로 뜨지 않아요.
        private void ShowClaimedCard()
        {
            OpenWorkEvent(new WorkEvent((WorkEventKind)_claimedEvent), null);
            if (!_workCard.gameObject.activeSelf)
            {
                _claimedEvent = -1; // 띄울 카드가 없어요 (폭락 해의 소문처럼)
            }
        }

        // 이어 하기에서도 저장 안내(백업에서 불러옴 등)를 한 번 보여 줘요 (결정 426). 마을이 보이고 다른 카드가 없을 때만이고,
        // 아니면 다음 새 판에서 보여 줘요 (시험·입시 화면이나 사건 카드 위에 겹치지 않게). 제안.
        private void ShowSaveNoticeOnResume()
        {
            if (_grade.gameObject.activeSelf && !PopupOpen())
            {
                ShowSaveNoticeOnce();
            }
        }

        private DayFlowSaveData CaptureFlow()
        {
            var data = new DayFlowSaveData
            {
                speed = _speed, span_kind = (int)_spanKind, span_end = (int)_spanEnd, delay = _delay,
                running_title = _runningTitle ?? string.Empty, result_category = _resultCategory ?? string.Empty,
                bundle_end = _bundleEnd,
            };
            _presenter.CaptureSlotStart(data);
            return data;
        }

        // 흐름 값을 되살려요. 배속은 버튼의 값이어야 하고, 기간이 있으면 기간 종류가 그 기간과 같고 끝 동작이 있어야 해요
        // (기간이 없으면 끝 동작도 없음, S6). 노후 묶음 끝은 은퇴와 나이를 봐야 해서 직장·학교 칸 뒤인 여기서 봐요 (C9).
        private void RestoreFlow(DayFlowSaveData data)
        {
            if (!GameSpeed.IsSpeed(data.speed) || (_span != null && data.span_kind != (int)_span.LeaveKind)
                || !SpanEndFits(data.span_end) || !BundleEndFits(data.bundle_end))
            {
                throw new ArgumentException("하루 흐름의 배속이나 기간 종류·끝 동작·묶음 끝이 맞지 않아요.", nameof(data));
            }

            _presenter.RestoreSlotStart(data);
            _speed = data.speed;
            _spanKind = (LeaveKind)data.span_kind;
            _spanEnd = (SpanEnd)data.span_end;
            _delay = data.delay;
            _runningTitle = data.running_title.Length > 0 ? data.running_title : null;
            _resultCategory = data.result_category.Length > 0 ? data.result_category : null;
            _bundleEnd = data.bundle_end;
        }

        private bool SpanEndFits(int end) =>
            Enum.IsDefined(typeof(SpanEnd), end) && (_span == null) == (end == (int)SpanEnd.None);

        // 0(새 묶음)이거나, 은퇴 중이면서 나이 < 끝 <= min(나이 + 5, 100)이에요 (C9).
        private bool BundleEndFits(int end) => end == 0 || (Retired && _session.Age < end
            && end <= Math.Min(_session.Age + RetirementRules.BundleYears, RetirementRules.EndAge));
    }
}
