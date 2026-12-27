using System;
using NthLife.Core;
using NthLife.DataModels;
using NthLife.Life;
using UnityEngine;

namespace NthLife.UI
{
    /// <summary>
    /// 하루 흐름을 마을 화면에 이어요 (하루 흐름 구현 계획 Task 5). 칸 안과 한 해짜리 기간에서 날짜가 하루씩 지나고,
    /// 건너뛰기 없이 배속(1x·2x·4x)만 있어요. 수업 중 말풍선을 누르면 능력치가 1 올라요.
    /// </summary>
    public sealed partial class PrototypeGameController
    {
        private SpanLoop _span;
        private LeaveKind _spanKind;
        private SpanEnd _spanEnd; // 기간이 끝나면 할 일 (함수 대신 열거라 저장돼요, 구현계획_저장 S6)
        private int _speed = 1;
        private bool _dayPassed;
        private const int OfficeCloseMinutes = 18 * 60; // 퇴근 시각 (E-01)
        private bool _atOffice; // 지금 회사 장면을 보여 주는지
        private bool _daySaveDue; // 이번 프레임에 날이 지나서 판을 저장할 차례예요 (S3 ①, Tick이 끝난 뒤 저장)
        private string _runningTitle; // 선택·입원 칸의 이름 (장소 칸은 null)
        private string _resultCategory; // 선택·입원 칸이 끝나면 띄울 결과 화면의 계열 (장소 칸은 null)
        private OfflineStop? _lastOfflineStop; // 마지막 꺼 둔 진행이 멈춘 까닭 (멈춤 로그용, 결정 528)
        private string _stallNote; // 마지막으로 남긴 멈춤 로그 (같은 상태를 다시 남기지 않게)

        // 마을이 보이고 팝업이 없을 때만 시간이 흘러요 (마을 방치 화면 설계 4장). 팝업 중에는 말풍선을 감춰요.
        private void Update()
        {
            ReturnToOldAge();
            UpdatePhone();
            if (!TimeRuns())
            {
                HideBubbleUnderPopup();
                HidePlanBar();
                return;
            }

            if (ShowMoveCardIfDue() || ShowFamilyCardIfDue())
            {
                return; // 입원 안내 등에 밀린 이사·가족 카드는 마을이 다시 흐르기 전에 띄워요 (구현계획_주거 H7)
            }

            Advance(Time.unscaledDeltaTime);
            ShowDay();
            ShowHint();
        }

        // 날짜가 흐르는지: 마을이 보이고 카드가 없을 때만이에요. [돈] 메뉴(E-10)와 핸드폰(결정 586)은 보는 동안 흐르고
        // 고르는 순간만 멈춰요. 노후에는 흐르지 않아요 (결정 488).
        private bool TimeRuns() =>
            _loop != null && !_touring && !Retired && _grade.gameObject.activeSelf && !CardOpen() && !PhoneChoosing;

        private void HideBubbleUnderPopup()
        {
            if (_loop != null && !_touring && PopupOpen())
            {
                _grade.Map.SetTapBubble(null);
            }
        }

        private void Advance(float seconds)
        {
            TickTown(seconds);
            TickCelebration(seconds);
            HideStalePlanBar();

            // 직장 사건 말풍선은 배속과 관계없이 실제 시간으로 줄어요 (구현계획_직장말풍선 E5). 멈칫하거나 앱으로 돌아온
            // 프레임에 말풍선이 한꺼번에 사라지지 않게 한 번에 MaxStep까지만 흘려요.
            TickWorkEvents(Mathf.Min(seconds, TownLoop.MaxStep));
            SaveIfDayPassed();
        }

        private void TickTown(float seconds)
        {
            if (_span != null)
            {
                TickSpan(seconds);
            }
            else if (_delay > 0f)
            {
                WaitForNextSlot(seconds);
            }
            else if (_loop.Slot == null)
            {
                OnNoSlot();
            }
            else
            {
                TickSlot(seconds);
            }
        }

        private void TickSlot(float seconds)
        {
            if (_loop.ReleaseIfRecovered() && _loop.Arrived)
            {
                ShowActivity(); // 지친 자세와 "너무 힘들어..."를 지워요 (게시판 54)
            }

            _loop.BubbleCovered = ShownWorkEvent() != null;
            if (_loop.Tick(seconds))
            {
                OnSlotDone();
            }
            else
            {
                ShowStatus();
            }
        }

        // 쉬는 시간이 끝났는데 칸이 없어요. 마을이 보이고 팝업·카드가 없으면 다음 칸이 시작되지 않은 멈춤이에요 (결정 528):
        // 상태를 남기고 NextSlot으로 이어요(승진 시험처럼 기다리는 카드가 있으면 NextSlot이 그 카드를 띄워요). 안내 팝업의 이어 갈
        // 동작이 남았거나 월급날 대출 카드를 기다리면(Held) 건너뛰지 않게 남기기만 해요. 칸 사이에는 자고 있어서(Asleep) 잠은 보지 않아요.
        // rig.Frame처럼 Update를 거치지 않고 불려도 팝업 아래에서는 아무것도 하지 않아요. 노후·마무리 화면은 TimeRuns가 막아요.
        private void OnNoSlot()
        {
            if (!TimeRuns())
            {
                return;
            }

            NoteStall();
            if (_loop.Held || _afterPopup != null)
            {
                return;
            }

            NextSlot();
            if (_loop.Slot != null || !TimeRuns())
            {
                _stallNote = null; // 풀렸으면 다음 멈춤은 같은 상태여도 다시 남겨요
            }
        }

        // 멈춘 상태를 경고로 남겨요. 같은 상태는 프레임마다 다시 남기지 않아요 (다음 칸으로 넘어가면 다시 남겨요).
        private void NoteStall()
        {
            string note = "[Prototype] 칸이 시작되지 않은 마을 (결정 528): "
                + $"afterPopup={_afterPopup != null}, claimedEvent={_claimedEvent}, locked={_locked}, "
                + $"held={_loop.Held}, "
                + $"offlineStop={(_lastOfflineStop.HasValue ? _lastOfflineStop.Value.ToString() : "없음")}, "
                + $"examDue={_work?.ExamDue == true}, parentingPending={_session.ParentingPending}";
            if (note == _stallNote)
            {
                return;
            }

            _stallNote = note;
            Debug.LogWarning(note);
        }

        // 날이 지났으면 판을 저장해요 (S3 ①, 결정 383). Tick이 다 끝난 뒤라 칸·마을 상태가 맞아요 (DayPassed 안에서는 안 함).
        // 한 프레임에 여러 날이 지나도 한 번이에요. 저장할 수 없는 때(S4)에 지난 날은 다음 날 저장에 담겨요.
        private void SaveIfDayPassed()
        {
            if (!_daySaveDue)
            {
                return;
            }

            _daySaveDue = false;
            SaveLifeIfAllowed();
        }

        // 말풍선을 굴릴 난수는 세션 것과 따로 써요(세션의 난수 순서가 바뀌지 않게). 시드 규칙은 세션과 같아요.
        private TownLoop NewLoop()
        {
            var loop = new TownLoop(_session, _rules, new SystemRandom(Environment.TickCount)) { Speed = _speed };
            loop.DayPassed += _ => _dayPassed = _daySaveDue = true;
            loop.DayPassed += OnWorkDay; // 직장이면 25일마다 월급 (직장 뼈대 설계 3-3)
            loop.DayPassed += OnSchoolDay;
            loop.DayPassed += OnPhoneDay;
            loop.SleepChanged += OnSleepChanged; // 밤에는 집에 가서 자요 (결정 388)
            _grade.SetSpeed(_speed);
            return loop;
        }

        // 하루가 지났으면 게이지·돈을 새로 보여 주고 true예요.
        private bool ShowNewDay()
        {
            if (!_dayPassed)
            {
                return false;
            }

            _dayPassed = false;
            _grade.Bind(_presenter.Grade(false));
            _grade.Map.SetAffordable(_loop, Employed);
            return true;
        }

        // 날짜 줄·시간대 빛깔·말풍선을 매 프레임, 게이지·돈은 하루가 지났을 때만 새로 보여 줘요.
        private bool OnBreak => _session != null && _session.IsVacation(_session.SlotsDone);

        private void ShowDay()
        {
            ShowOffice(ShowNewDay());
            ShowPapers();

            int clock = ClockNow;
            _grade.Map.SetDim(_span == null && _loop.Paused);
            _grade.Map.SetClock(clock);
            _grade.Map.SetSeason(SeasonNow, OnBreak);
            _grade.Map.SetDate(DateLine(TimeOfDay.PhaseOf(clock)));
            ShowBubble();
            ShowHeadMark();
            ShowHolidayVisit();
            ShowKaltoeIfPending(); // 다른 화면에 가려 못 띄운 칼퇴 안내를 마을이 보일 때 다시 띄워요
            ShowLotteryFloat(); // 칸의 마지막 날이라 기다린 복권 글자·돈 소식도 마을이 보일 때 띄워요
            ShowHousingNotes(); // 신용·청년월세·잔소리 쪽지도 돈 칩 글자로 (복권 글자가 끝난 뒤)
            ShowFamilyFloats(); // 자녀 나이·손주·첫만남이용권 글자도 (구현계획_가족 Task 8)
            ShowPaydayLoanCard(); // 멈춘 월급날의 대출 카드가 돈 소식보다 먼저예요 (결정 536)
            ShowFinanceNews();
            ShowAchievementNews(); // 출석 도장·새 업적 글자도 마을이 보일 때 한 번 띄워요
            ExplainNewWord();
        }

        // 직장 사건 말풍선이 먼저예요 (구현계획_직장말풍선 E7). 학교 사건은 안 누르면 계속 남아서, 4초면 사라지는 능력치
        // 말풍선을 그 앞에 보여 줘요 (결정 580).
        private void ShowBubble()
        {
            CloseFestivalIfDone();
            if (ShowWorkEventBubble() || ShowCryBubble())
            {
                return;
            }

            Bubble bubble = _span == null ? _loop.Bubble : null;
            if (bubble != null)
            {
                _grade.Map.SetTapBubble(UiText.BubbleLabel(bubble.Gauge), bubble.Remaining);
            }
            else if (!ShowSchoolEventBubble())
            {
                _grade.Map.SetTapBubble(null);
            }
        }

        // 지금 시계(분, 결정 389). 한 해 기간에는 기간의 시계예요 (그동안 칸 시계는 멈춰 있어요).
        private int ClockNow => _span != null ? _span.ClockMinutes : _loop.ClockMinutes;

        // 마을이 보여 주는 날이에요. 칸 사이에는 앞 칸의 마지막 날이에요 (게시판 64).
        private (int slot, int day) ShownDay
        {
            get
            {
                bool last = _loop.SleptOver;
                int slot = (_session.SlotsDone - (last ? 1 : 0)) % _rules.slots_per_year;
                return (slot, last ? GameCalendar.DaysIn(slot) - 1 : _loop.DayIndex);
            }
        }

        // 날짜 줄과 같은 날의 계절 (게시판 31).
        private Season SeasonNow
        {
            get
            {
                (int slot, int day) = ShownDay;
                int month = _span != null
                    ? GameCalendar.DateOfYear(Mathf.Clamp(_span.DayIndex, 0, SpanLoop.DaysInSpan - 1)).month
                    : GameCalendar.Date(slot, Mathf.Clamp(day, 0, GameCalendar.DaysIn(slot) - 1)).month;
                return GameCalendar.SeasonOf(month);
            }
        }

        // "3월 12일 · 1학기 · 저녁" (결정 396).
        private string DateLine(SkyPhase phase)
        {
            if (_span != null)
            {
                return UiText.SpanDate(_span.DayIndex, _spanKind, phase);
            }

            (int slotInYear, int day) = ShownDay;
            return _session.IsWorkPhase || _session.TownStage == "dropout" // 자퇴 구간은 직장 칸 이름이에요 (결정 719)
                ? UiText.WorkDate(slotInYear, day, phase)
                : UiText.SlotDate(slotInYear, day, phase);
        }

        private void OnBubbleTapped()
        {
            SoundPlayer.Play(SfxId.Tap);
            if (ClaimWorkEvent() || ClaimCry() || (_loop?.Bubble == null && OpenSchoolCard()))
            {
                return;
            }

            Bubble bubble = _loop?.Bubble;
            if (bubble == null || _touring || PopupOpen() || !_loop.ClaimBubble())
            {
                return;
            }

            _grade.Map.SetTapBubble(null);
            _grade.Map.Float(UiText.BubbleClaim(bubble.Gauge));
            _dayPassed = true; // 게이지를 바로 새로 보여 줘요
        }

        // 배속은 칸과 기간을 넘나들어도, 새 인생에서도 그대로예요.
        private void OnSpeedPressed()
        {
            _speed = GameSpeed.Next(_speed);
            ApplySpeed();
        }

        // 배속을 마을·기간·버튼에 알려요. 이어 하기는 흐름 섹션이 배속을 되살린 뒤 불러요 (S18).
        private void ApplySpeed()
        {
            if (_loop != null)
            {
                _loop.Speed = _speed;
            }

            if (_span != null)
            {
                _span.Speed = _speed;
            }

            _grade.SetSpeed(_speed);
        }

        // 한 해짜리 기간(휴학·병역·어학연수·워킹홀리데이·유학)을 마을에서 하루씩 흘려요. 끝나면 after가 정한 동작을 해요.
        // 기간을 시작한 바로 뒤 저장해요 (S3 ③: 휴학을 고름).
        private void StartSpan(SpanLoop span, LeaveKind kind, SpanEnd after)
        {
            HookSpan(span, kind, after);
            WakeIfStillAsleep(); // 기간은 3월 1일 아침에 시작해요
            RefreshTown();
            ShowOnly(_grade);
            _grade.Map.SetNext(null);
            _grade.Map.Bubble(string.Empty);
            _grade.Map.SetTapBubble(null);
            _grade.Map.JumpHome();
            ShowSpanScene();
            SettleCrisisNow();
            SaveLifeIfAllowed();
            ShowSpanCard(kind == LeaveKind.Military ? UniversityPresenter.Enlisted() : null);
        }

        // 휴학·병역 한 해에는 그 기간의 장소를 보여 주고 병역은 군복을 입어요 (게시판 4·71). 알바 1년은 집 그대로예요.
        private void ShowSpanScene()
        {
            string uniform = _spanKind == LeaveKind.Military ? "military_uniform" : null;
            _grade.Map.SetAway(UniversityPresenter.SpanScene(_spanKind, _span.Asleep), uniform);
            _grade.Map.SetAction(UniversityPresenter.SpanAction(_spanKind));
        }

        // 기간 중 카드(입대·첫 휴가·엽서)는 시간을 멈추고 [확인]으로 닫아요. null이면 아무것도 안 해요.
        private void ShowSpanCard(FamilyPopupData card)
        {
            if (card == null)
            {
                return;
            }

            _afterPopup = null;
            _familyEvent.Bind(card);
            _familyEvent.Show();
        }

        private void HookSpan(SpanLoop span, LeaveKind kind, SpanEnd after)
        {
            _span = span;
            _spanKind = kind;
            _spanEnd = after;
            span.Speed = _speed;
            span.DayPassed += _ => _dayPassed = _daySaveDue = true;
            span.DayPassed += PassShopServiceDay; // 병역 중인 가게의 월급날 (결정 698)
            span.SleepChanged += OnSleepChanged;
        }

        // 이어 하기: 저장한 기간을 주인(S6)으로 다시 만들어 이어요. 취준 병역은 취준이, 휴학·대학 병역은 대학이 세션 쪽 끝
        // 동작을 다시 만들어요. 컨트롤러 쪽 끝 동작(SpanEnd)은 뒤의 흐름 섹션이 되살려요 (S14).
        private void ResumeSpan(SpanSaveData data)
        {
            SpanLoop span = data.owner == (int)SpanOwner.JobMilitary
                ? _job.ResumeMilitary(data)
                : _university.ResumeSpan((SpanOwner)data.owner, (LeaveKind)data.leave_kind, data);
            HookSpan(span, span.LeaveKind, SpanEnd.None);
        }

        // 기간이 끝난 뒤 할 동작이에요 (S6). 휴학 안내는 끝난 기간의 종류를 지금 읽어 둬요(기간을 비운 뒤 불러요).
        private Action AfterSpanOf(SpanEnd end)
        {
            Action next = EndOf(end);
            if (_spanKind != LeaveKind.Military || end == SpanEnd.LeavePopup || next == null)
            {
                return next; // 휴학 병역은 휴학 안내가 곧 전역 카드예요
            }

            return () =>
            {
                bool closed = end == SpanEnd.Shop && _shop.State != ShopState.Open; // 병역 해에는 결산 카드가 없어요
                ShowSpanCard(_universityPresenter.Discharged(closed));
                _afterPopup = next;
            };
        }

        private Action EndOf(SpanEnd end)
        {
            LeaveKind kind = _spanKind;
            switch (end)
            {
                case SpanEnd.LeavePopup:
                    return () => ShowLeavePopup(kind);
                case SpanEnd.Graduation:
                    return ShowGraduation;
                case SpanEnd.CareerPick:
                    return ShowCareerPick;
                case SpanEnd.Join:
                    return ShowJoin;
                case SpanEnd.Shop:
                    return CloseShopCard;
                default:
                    return null;
            }
        }

        // 이어 하기: 되살린 마을을 그려요. 기간이면 집에 있고, 칸이면 그 장소에서 하던 일을 보여요(걷던 중이면 다시 걸어가요:
        // 도착해야 날이 흘러요). 밤이면 자러 가요 (S11).
        private void ShowResumedTown()
        {
            RefreshTown();
            _grade.SetStatus(string.Empty);
            ShowOnly(_grade);
            _grade.Map.Bubble(string.Empty);
            _grade.Map.SetTapBubble(null);
            if (_span != null)
            {
                _grade.Map.Teleport(Place.Home);
                _grade.Map.SetNext(null);
                ShowSpanScene();
            }
            else
            {
                ShowSlotTown();
            }

            GoToBedIfNight();
            _grade.Map.SetClock(ClockNow); // 카드가 덮으면 ShowDay가 안 돌아서 여기서 채워요
            _grade.Map.SetSeason(SeasonNow, OnBreak);
            _grade.Map.SetDate(DateLine(TimeOfDay.PhaseOf(ClockNow)));
        }

        private void ShowSlotTown()
        {
            bool here = _loop.Slot != null && _loop.Arrived;
            _grade.Map.Teleport(here ? _loop.Place : Place.Home);
            _grade.Map.SetNext(_loop.Queued);
            if (_loop.Slot == null || _loop.Asleep)
            {
                return;
            }

            if (here)
            {
                ShowActivity();
                return;
            }

            _grade.Map.WalkTo(_loop.Place);
        }

        private void TickSpan(float seconds)
        {
            int from = _span.DayIndex;
            if (_span.Tick(seconds))
            {
                FinishSpan();
                return;
            }

            int left = SpanLoop.DaysInSpan - _span.DayIndex;
            _grade.SetStatus(UiText.NoBreak($"{UiText.SpanName(_spanKind)} · {left}일 남음"));
            ShowSpanCard(UniversityPresenter.SpanCard(_spanKind, from, _span.DayIndex));
        }

        private void FinishSpan() => EndSpan()?.Invoke();

        // 끝난 기간을 비우고 그 뒤에 할 동작을 돌려줘요. 꺼 둔 진행은 요약 팝업을 닫은 뒤에 불러요 (구현계획_오프라인 Task 4).
        private Action EndSpan()
        {
            Action next = AfterSpanOf(_spanEnd);
            ClearSpan();
            LeaveShopClosedInService();
            _grade.SetStatus(string.Empty);
            return next;
        }

        private void ClearSpan()
        {
            _span = null;
            _spanEnd = SpanEnd.None;
            LeaveOffice(); // 기간 장면·회사 장면을 거둬요
        }

        private void OnChoicePicked(ChoiceData choice)
        {
            Guarded(() =>
            {
                MarkDailyChoice();
                RunChosen(choice.title, UiText.CategoryOf(choice), () => _loop.StartChosen(choice));
            });
        }

        private void OnForcedRestPicked()
        {
            Guarded(() => RunChosen("강제 휴식", "rest", _loop.StartForcedRest));
        }

        // 번아웃이면 병원이 아니라 휴직이에요. 쓰러졌거나 예전 세이브의 "hospital"은 그대로 입원이에요. 화면, 선택 기록,
        // 꺼 둔 진행의 요약이 같이 봐요 (게시판 83-1).
        private bool BurnoutLeave => !ShopOwner && _work != null && _work.PendingLeave == LeaveCause.Burnout;

        private void OnHospitalConfirmed()
        {
            _hospital.Hide();
            bool burnout = BurnoutLeave;
            RunChosen(burnout ? SchoolLifeSession.LeaveLabel : "입원", burnout ? UiText.LeaveKey : "hospital",
                () => _loop.StartHospital(burnout));
        }

        // 고른 칸도 곧바로 끝내지 않고 그 장소로 걸어가 날짜를 흘려요 (하루 흐름 R2). 결과는 칸이 끝난 뒤 보여요.
        private void RunChosen(string title, string categoryKey, Action start)
        {
            start();
            _runningTitle = title;
            _resultCategory = categoryKey;
            ShowOnly(_grade);
            _grade.SetStatus(string.Empty);
            _grade.Map.SetNext(_loop.Queued);
            SaveLifeIfAllowed(); // 고른 보기·입원을 세션에 적용한 바로 뒤예요 (S3 ③)
            if (_loop.Arrived)
            {
                ShowActivity();
                return;
            }

            _grade.Map.SetAction("idle");
            _grade.Map.WalkTo(_loop.Place);
        }

        // 칸의 마지막 날이 지났어요. 선택·입원 칸은 결과 화면을, 장소 칸은 떠오르는 글자를 보여 줘요.
        // 개발자 결과 알림은 칸마다 여기서 한 번 꺼내요 (결과 화면 칸이면 버려서 다음 칸에 남지 않아요, D10).
        private void OnSlotDone()
        {
            WorkNews news = _work?.TakeNews() ?? WorkNews.None;
            string title = _runningTitle;
            string category = _resultCategory;
            _runningTitle = null;
            _resultCategory = null;
            _grade.Map.SetTapBubble(null);
            if (category == null)
            {
                FinishPlaceSlot(news);
                return;
            }

            _grade.Map.SetAction("idle");
            ShowResult(title, category);
        }

        private void ShowActivity()
        {
            if (_loop.Slot == null)
            {
                return;
            }

            if (_loop.Place == Place.Outing && _loop.Pick != null)
            {
                _grade.Map.SetVenue(Places.VenueOf(_loop.Pick));
            }

            string work = !_atOffice ? Places.ActionFor(_loop.Place, _loop.Pick) : AtShop ? "idle" : "type";
            string action = _loop.Paused ? "tired" : work;
            _grade.Map.SetAction(action);
            _grade.Map.Bubble(_loop.Paused ? "너무 힘들어..." : string.Empty);
            ShowStatus();
        }

        // 근무일 낮(18시 전)에는 고른 장소와 상관없이 회사 장면이에요 (E-01). 게임 달력에는 요일이 없어 깨어 있는 낮은 모두
        // 근무일이에요. 보이는 것만 바뀌고 장소·도착·수치는 그대로예요. 육아·입원·강제 휴식 칸은 집에 있어요.
        private bool AtOffice =>
            _loop != null && _span == null && !_touring && !Retired
            && (AtShop || (Employed != null && !_work.OnParentalLeave))
            && !_loop.Asleep && _loop.ClockMinutes < OfficeCloseMinutes && !AtHomeForRest;

        // 장사 중인 가게 주인의 낮은 내 가게 장면이에요 (설계 18장).
        private bool AtShop => _shop != null && _shop.State == ShopState.Open;

        private bool AtHomeForRest =>
            _loop.Slot != null && (_loop.Kind == SlotKind.Hospital || _loop.Kind == SlotKind.Parenting
                || (_loop.Place == Place.Home && _loop.Slot.ForcedRestAvailable));

        // refresh면 회사에 있는 동안 직급·팀을 다시 읽어요 (날이 바뀔 때).
        private void ShowOffice(bool refresh)
        {
            Career career = Employed?.Career ?? (AtShop ? Career.Shop : Career.Office);
            _grade.Map.WorkScene = CareerTable.Of(career).Scene; // 퇴근 뒤 야근 장면
            bool office = AtOffice;
            if (office == _atOffice && !(office && refresh))
            {
                return;
            }

            if (!office)
            {
                LeaveOffice();
                ShowPlaceAgain();
                return;
            }

            _atOffice = true;
            if (AtShop)
            {
                _grade.Map.SetAway(CareerTable.Of(Career.Shop).Scene);
                _grade.Map.SetAction(_loop.Paused ? "tired" : "idle");
                return;
            }

            (int level, int top) = (_work.Level, _work.TopLevel);
            var people = TeamPresenter.Office(level, top, _work.Team.Members, BossPresenter.Look(_work));
            _grade.Map.SetCompanions(people, TeamPresenter.OfficeSeat(level, top));
            _grade.Map.SetAway(TeamPresenter.OfficeScene(level, top, _work.Career));
            _grade.Map.SetAction(_loop.Paused ? "tired" : "type");
        }

        // 업무함에 쌓인 일만큼 사무실 내 책상에 서류를 쌓아요 (게시판 3-2-2).
        private void ShowPapers()
        {
            if (!_atOffice || Employed == null)
            {
                return;
            }

            (int level, int top, int count) = (_work.Level, _work.TopLevel, _work.Inbox.Count);
            _grade.Map.SetPapers(count > 0 ? PixelScenes.Papers(level, top, count) : null,
                TeamPresenter.OfficeSeat(level, top));
        }

        private void LeaveOffice()
        {
            _atOffice = false;
            _grade.Map.SetPapers(null, default);
            _grade.Map.SetCompanions(null);
            _grade.Map.SetAway(null);
        }

        // 퇴근하면 지금 장소에서 하던 일로 돌아가요. 걷는 중이면 도착할 때 정해요.
        private void ShowPlaceAgain()
        {
            if (_loop != null && _loop.Slot != null && _loop.Arrived && !_loop.Asleep)
            {
                ShowActivity();
                return;
            }

            _grade.Map.SetAction("idle");
        }

        private void ShowStatus()
        {
            if (_loop.Slot != null)
            {
                _grade.SetStatus(StatusText());
            }
        }

        private string StatusText()
        {
            if (_loop.Paused)
            {
                return "시간이 멈췄어요. 장소를 눌러 주세요";
            }

            if (NightInSlot)
            {
                return UiText.During(UiText.SleepingPhrase, _loop.DaysInSlot - _loop.DayIndex); // 결정 403
            }

            if (!_loop.Arrived)
            {
                return "걸어가는 중";
            }

            return UiText.During(DoingNow(), _loop.DaysInSlot - _loop.DayIndex);
        }

        // 지금 하는 일. 장소 칸이 방학이면 "방학 · 집에서 쉬는 중"처럼 방학임을 알려요 (결정 312). 육아 칸은 "육아 중"이에요.
        private string DoingNow()
        {
            string title = _runningTitle ?? _loop.Pick?.title;
            string category = _resultCategory
                ?? (_loop.Resting ? "rest" : _loop.Kind == SlotKind.Parenting ? UiText.ParentingKey : null);
            bool trip = _session.IsWorkPhase && Outings.IsVenueTitle(title);
            string doing = UiText.DoingPhrase(title, category ?? (trip ? UiText.TripKey : null));
            if (_session.StudyingAlone)
            {
                doing = UiText.SelfStudy + doing; // 재수 학원비가 모자라 혼자 공부해요 (결정 729)
            }

            bool vacation = category == null && _session.IsVacation(_session.SlotsDone);
            return UiText.SlotPhrase(doing, _loop.Place, vacation, _session.IsWorkPhase);
        }
    }
}
