using System;
using NthLife.DataModels;
using NthLife.Life;
using UnityEngine;

namespace NthLife.UI
{
    /// <summary>
    /// 앱을 꺼 둔 동안 진행을 마을에 이어요 (구현계획_오프라인 Task 4, 결정 357·382·384). 켤 때는 이어 하기 뒤에, 백그라운드에서
    /// 돌아올 때는 메모리의 판에서 지난 시간만큼 <see cref="OfflineRun"/>을 돌려요 (O9). 마을이 보이고 팝업이 없을 때만이에요:
    /// 팝업·단계 화면이 떠 있던 채면 시간이 멈춘 화면이라 진행하지 않아요. 골라야 하는 곳에서 멈추면 저장한 뒤, 하루라도
    /// 지났으면 요약 팝업을 먼저 띄우고 닫으면 멈춘 곳의 화면을 띄워요 (가족 팝업과 같은 팝업이라 겹치지 않게).
    /// </summary>
    public sealed partial class PrototypeGameController
    {
        private long _pausedAtUtc; // 백그라운드로 간 때(유닉스 밀리초). 0이면 간 적이 없어요
        private bool _familyCardOpen; // 지금 카드는 앱을 내렸다 오면 접는 가족·연애 카드예요
        private bool _offlineRunning; // 꺼 둔 진행이 하루를 처리하는 동안 OnWorkDay가 쉬어요
        private long _offlineRepaid; // 꺼 둔 진행에서 낸 대출 상환액 합계 (끝에 요약 줄 하나로 보여요)
        private long _offlineLiving; // 꺼 둔 진행에서 낸 생활비 대출 납입액 합계 (결정 544)
        private long _offlineSubsidy; // 꺼 둔 진행에서 받은 청년월세 지원금 합계
        private long _offlineBenefit; // 꺼 둔 진행에서 받은 부모급여 합계 (결정 437)

        // 지금(_clock) 유닉스 밀리초예요. 저장의 settled_until과 같은 식이에요.
        private long UnixNow() =>
            new DateTimeOffset(DateTime.SpecifyKind(_clock.UtcNow, DateTimeKind.Utc)).ToUnixTimeMilliseconds();

        // 백그라운드에서 돌아왔어요. 간 때부터 지난 시간만큼 진행해요. 간 적 없이 온 알림(켤 때)은 건너뛰어요.
        private void RunOfflineAfterPause()
        {
            long since = _pausedAtUtc;
            _pausedAtUtc = 0;
            if (since > 0)
            {
                RunOfflineOrReload(since);
            }
        }

        // 꺼 둔 진행에서 오류가 나도 판을 버리지 않아요: 오류 로그를 남기고, 반쯤 바뀌었을 수 있는 판을 마지막 저장에서
        // 진행 없이 다시 되살려요 (저장은 진행이 끝난 뒤에만 해서 마지막 저장은 멀쩡해요). 되살리지 못하면 S9대로 버려요.
        // 켤 때와 백그라운드에서 돌아올 때가 같은 길이에요. 진행 표시·배속·구독은 RunOffline·OfflineRun의 finally가 되돌려요.
        private void RunOfflineOrReload(long settledUntil)
        {
            try
            {
                RunOfflineSince(settledUntil);
            }
            catch (Exception e)
            {
                Debug.LogError($"[Prototype] 꺼 둔 진행에서 오류가 나서 진행 없이 마지막 저장으로 이어 해요: {e}");
                ReloadLastSave();
            }
        }

        private void ReloadLastSave()
        {
            LifeData life = _saves.Data.life;
            if (life == null || !life.in_progress || !ResumeSafely(life))
            {
                DropLife();
            }
        }

        // 그때부터 지난 시간만큼 진행하고 저장한 뒤 요약을 보여요. 지난 시간이 없고 시계도 그대로면 아무것도 하지 않아요.
        private void RunOfflineSince(long settledUntil)
        {
            long millis = OfflineRules.Elapsed(settledUntil, _clock.UtcNow, out bool clockBack);
            if (!LifeStarted || (millis <= 0 && !clockBack))
            {
                return;
            }

            DropChoices(); // 고르는 중에 내렸어도 꺼 둔 시간은 사라지지 않게 접고 진행해요
            FoldFamilyCard();
            FoldOpenedScreens();
            if (!TimeRuns() || ShowMoveCardIfDue() || (FamilyStopsDue && ShowFamilyCardIfDue()))
            {
                return; // 이사·가족 카드를 못 본 채면 진행하지 않고 카드부터 띄워요 (이어 하기와 같아요, H7)
            }

            (OfflineReport report, Action showStop) = RunOffline(millis);
            report.ClockBack = clockBack;
            FinishOffline(report, showStop);
        }

        // 칸 사이에 단계 화면(결산·휴학·졸업)만 남았으면 진행할 시간이 없어요. 이때 카드를 접거나 넘기면 답하기 전에 화면이
        // 넘어가서, 은퇴·휴학에서 답 없는 이별이 돼요 (게시판 3-3-2).
        private bool NothingLeftToRun => _span == null && _loop != null && _loop.Slot == null
            && (StageStepDue() || _session.IsSchoolLifeComplete);

        // 연애·아기 계획·좁아진 집 카드는 꺼 둔 진행을 안 멈춰요 (E-08). 접고 진행하면 남은 것은 Update가 다시 띄워요.
        // CloseWorkCard는 저장 때를 지금으로 바꿔서 여기서 쓰지 않아요.
        private void FoldFamilyCard()
        {
            if (_familyCardOpen && !FamilyStopsDue && !NothingLeftToRun && _workCard.gameObject.activeSelf)
            {
                _workCard.Hide();
                _familyCardOpen = false;
            }
        }

        // 직접 연 카드와 옷장·업적 화면이에요 (93차 결정 681). 노후는 시간이 없어서 그대로 둬요. CloseWorkCard는 저장 때를
        // 지금으로 바꿔서 여기서 쓰지 않아요.
        private void FoldOpenedScreens()
        {
            if (Retired)
            {
                return;
            }

            if (_openedCard && _workCard.gameObject.activeSelf)
            {
                _workCard.Hide();
                _openedCard = false;
            }

            _closetView.Hide();
            _achievements.Hide();
        }

        private OfflineRun NewOfflineRun(IOfflineHost host)
        {
            var run = new OfflineRun(_loop, _session, _work, host, _shop);
            run.SlotBegan += _presenter.Snapshot; // 화면처럼 용돈을 받은 뒤부터 바뀐 값을 재요 (StartSlot)
            return run;
        }

        // 꺼 둔 시간만큼 마을(또는 한 해 기간)을 진행해요. 칸 사이 쉬는 시간은 건너뛰어요 (O8). 결과와 멈춘 곳의 화면을
        // 띄울 동작을 돌려줘요 (화면은 아직 띄우지 않아요).
        private (OfflineReport, Action) RunOffline(long millis)
        {
            var host = new ControllerOfflineHost(this);
            OfflineRun run = NewOfflineRun(host);
            _offlineRunning = true;
            _offlineRepaid = 0;
            _offlineLiving = 0;
            _offlineSubsidy = 0;
            _offlineBenefit = 0;
            _offlineShop = _offlineReserve = 0;
            _offlineDebt = _shop?.Debt ?? 0;
            try
            {
                (OfflineReport report, Action showStop) =
                    _span != null ? EndSpanRun(run, millis) : EndTownRun(run.Run(millis), host);
                AddHousingLines(report);
                return (report, showStop);
            }
            finally
            {
                _offlineRunning = false;
                _daySaveDue = false; // 끝에 한 번 저장해요
            }
        }

        // 꺼 둔 동안 받은 청년월세 지원금·부모급여와 낸 대출 상환액·생활비 대출 납입액을 요약 줄로 더해요 (구현계획_주거 H5·H12, 결정 437). 번 돈
        // 줄에는 이미 셈해져 있어요. 사건 줄이 많아 "그 밖에 N건"으로 잘려도 남게 맨 앞에 두고, 지원금 줄이 상환 줄 앞이에요
        // (최종 리뷰 B M-1).
        private void AddHousingLines(OfflineReport report)
        {
            InsertLivingLine(report);
            InsertShopLines(report);

            if (_offlineRepaid > 0)
            {
                HomeLoan loan = _finance.Housing.Loan;
                report.Lines.Insert(0, OfflinePresenter.LoanLine(_offlineRepaid, _finance.Housing.LoanBalance,
                    loan != null && loan.InterestOnly));
            }

            if (_offlineSubsidy > 0)
            {
                report.Lines.Insert(0, OfflinePresenter.SubsidyLine(_offlineSubsidy));
            }

            if (_offlineBenefit > 0)
            {
                report.Lines.Insert(0, OfflinePresenter.BenefitLine(_offlineBenefit));
            }
        }

        // 가게로 늘거나 준 돈 줄이고, 그 뒤가 깬 예금·주식 줄이에요.
        private void InsertShopLines(OfflineReport report)
        {
            if (_offlineReserve > 0)
            {
                report.Lines.Insert(0, ShopPresenter.ReserveLine(_offlineReserve));
            }

            string shop = ShopPresenter.ChangeLine(_offlineShop, (_shop?.Debt ?? 0) - _offlineDebt);
            if (shop.Length > 0)
            {
                report.Lines.Insert(0, shop);
            }
        }

        private void InsertLivingLine(OfflineReport report)
        {
            if (_offlineLiving > 0)
            {
                report.Lines.Insert(0, OfflinePresenter.LivingLine(_offlineLiving, _finance.LivingLoan.Balance));
            }
        }

        // 기간이 끝났으면 기간을 비우고 끝 동작을 돌려줘요. 기간의 끝(세션 쪽)은 RunSpan이 이미 했어요 (FinishSpan 한 번).
        // 하루도 안 지났으면 다시 그릴 것이 없어요 (상태 줄을 지우지 않게).
        private (OfflineReport, Action) EndSpanRun(OfflineRun run, long millis)
        {
            int from = _span.DayIndex;
            OfflineReport report = run.RunSpan(_span, millis);
            if (report.Stop == OfflineStop.SpanEnded)
            {
                return (report, EndSpan());
            }

            int to = _span.DayIndex;
            Action show = () =>
            {
                ShowResumedTown();
                ShowSpanCard(UniversityPresenter.SpanCard(_spanKind, from, to)); // 지나간 카드는 마지막 것만 (E-08)
            };
            return (report, report.Days > 0 ? show : null);
        }

        // 칸 사이에서 멈췄으면 쉬는 시간을 맞춰 저장한 판이 같은 곳을 다시 띄우게 해요: 단계 화면이면 곧바로 NextSlot,
        // 아니면(가족 팝업·시간을 다 씀) 쉬는 시간 뒤 NextSlot이에요.
        private (OfflineReport, Action) EndTownRun(OfflineReport report, ControllerOfflineHost host)
        {
            report.StopName = StopName(report.Stop, host.ResultDue);
            if (report.Stop == OfflineStop.StageStep)
            {
                _delay = 0f;
            }
            else if (_loop.Slot == null && _delay <= 0f)
            {
                _delay = RestSeconds;
            }

            if (report.Days == 0 && report.Stop == OfflineStop.TimeUsed && !host.Began)
            {
                return (report, null); // 짧게 다녀왔어요: 걷던 길·상태 줄을 그대로 둬요 (다시 그리면 장소로 순간 이동해요)
            }

            bool resultDue = host.ResultDue;
            return (report, () => ShowOfflineStop(resultDue));
        }

        // 어느 화면 앞에서 멈췄는지 이름이에요. NextSlot과 같은 차례예요 (게시판 79). 결산을 기다리면 엔딩은 그 뒤예요 (결정 506).
        private string StopName(OfflineStop stop, bool resultDue)
        {
            if (stop != OfflineStop.StageStep)
            {
                return stop == OfflineStop.Hospital && BurnoutLeave ? SchoolLifeSession.LeaveLabel : string.Empty;
            }

            if (resultDue)
            {
                return "선택 결과";
            }

            return _session.IsEarlyEnded ? string.Empty : StepName(); // 조기 종료 팝업은 이름이 없어요
        }

        // 칸을 시작하기 전에 뜰 화면의 이름이에요: 엔딩 → 은퇴 → 직장 → 취업·대학 → 학교의 끝.
        private string StepName()
        {
            if (ShopOwner)
            {
                return UiText.StageName(ShopFlow.BeforeSlot(_shop, EndingDue));
            }

            if (_session.DropoutDue || _session.GedDue) // ShowDropoutStep과 같아요. 고교 나이에는 엔딩·직장 화면이 없어요
            {
                return _session.DropoutDue ? "자퇴" : "검정고시";
            }

            string step = WorkFlow.BeforeSlot(_work, EndingDue) == WorkStep.Ending ? UiText.StageName(WorkStep.Ending)
                : RetireAfterPrepDue ? UiText.StageName(WorkStep.OldAge)
                : Employed != null ? UiText.StageName(WorkFlow.BeforeSlot(_work))
                : UiText.StageName(JobFlow.BeforeSlot(_job), _university.NextStep());
            return step.Length > 0 || !_session.IsSchoolLifeComplete ? step
                : _university.Started ? "대학 졸업" : GedFailed ? "검정고시" : "수능 준비"; // ShowSchoolLifeEnd와 같아요
        }

        // 멈춘 곳의 화면: 끝난 선택·입원 칸이면 결과 화면, 아니면 이어 하기와 같은 규칙(S5)으로 정하고 가족 카드를 얹어요.
        private void ShowOfflineStop(bool resultDue)
        {
            if (resultDue)
            {
                OnSlotDone();
                return;
            }

            ShowResumePoint(ResumeRules.PointOf(ResumeStateOf(_claimedEvent >= 0)));
            ShowFamilyCards();
        }

        // 업적을 한 번 살피고 저장해요. 하루라도 지났거나 시계가 거꾸로 갔으면 요약 팝업을 띄우고, 닫으면 멈춘 곳이에요 (O10).
        private void FinishOffline(OfflineReport report, Action showStop)
        {
            _lastOfflineStop = report.Stop; // 멈춤 로그용 (결정 528)
            CheckWorkAchievements();
            EarnYearCoinsOffline();
            SaveLifeOrAccount();
            if (!OfflinePresenter.Worth(report))
            {
                showStop?.Invoke();
                return;
            }

            ShowResumedTown();
            _afterPopup = showStop;
            _familyEvent.Bind(OfflinePresenter.Summary(report));
            _familyEvent.Show();
        }

        // 칸 사이 단계 화면이 있는지예요 (NextSlot의 ShowStageStep과 같은 차례, 화면은 띄우지 않아요).
        // 라이벌 카드는 빼요: 꺼 둔 진행에서는 안 띄우고 돌아온 뒤 NextSlot에서 떠요.
        private bool StageStepDue() => ShopOwner
            ? ShopFlow.BeforeSlot(_shop, EndingDue) != ShopStep.None
            : EndingDue || _session.DropoutDue || _session.GedDue || (Employed != null
                ? WorkFlow.BeforeSlot(_work) != WorkStep.None
                : JobFlow.BeforeSlot(_job) != JobStep.None || _university.NextStep() != CampusStep.None);

        // 진행이 끝난 뒤 지난 해만큼 해마다 코인을 줘요 (ForYears는 이미 준 해를 빼요). 판과 함께 저장해요. 진행 중에 주면
        // 오류로 판을 다시 되살릴 때 계정의 코인만 남아 같은 해를 또 받아요.
        private void EarnYearCoinsOffline()
        {
            _closet.Earn(_coins.ForYears(_session.SlotsDone / _rules.slots_per_year));
            _grade.SetCoins(_closet.Coins);
        }

        // 꺼 둔 동안의 돈 하루: 월급날 적금 납입·신문값, 월말 이자·그래프·추첨이에요 (OnWorkDay의 돈 부분). 기간에는 없어요.
        // 직장이 없는 취준 해는 PassJobSeekingDayOffline이 생활비 대출만 봐요 (결정 548).
        private void PassFinanceDayOffline(bool payday, OfflineReport report)
        {
            if ((Employed == null && !ShopRunning) || _span != null)
            {
                return;
            }

            if (HoldPayday(payday))
            {
                // 받거나 끝내지 않고 멈춰요. 켜서 요약을 닫으면 온라인과 같은 카드가 떠요 (결정 536·357)
                // 앞쪽 줄이에요: 뒤에 AddHousingLines가 지원금·부모급여·상환 줄을 더 앞에 끼워서 색인 0이 아닐 수 있어요
                report.Lines.Insert(0, OfflinePresenter.ShortLine(_finance.PaydayShort));
                _heldPay = 0;
                return;
            }

            int slotInYear = _session.SlotsDone % _rules.slots_per_year;
            ShowLotteryResult(_finance?.PassDay(slotInYear, _loop.DayIndex - 1, payday)); // 하루가 지난 뒤라 날 번호 - 1
            if (_finance != null)
            {
                CountFinanceDayOffline(report);
            }
        }

        // 꺼 둔 동안 돈 하루의 합계와 쪽지 줄이에요. 생활비 대출 마감을 넘겨 빚으로 끝났으면 그 자리에서 멈춰요 (L9).
        private void CountFinanceDayOffline(OfflineReport report)
        {
            _offlineRepaid += _finance.PaydayRepaid;
            _offlineLiving += _finance.PaydayLivingRepaid;
            _offlineSubsidy += _finance.PaydaySubsidy;
            _offlineBenefit += _finance.PaydayParentBenefit;
            string notes = DrainHousingNotes(int.MaxValue); // 잔소리·청년월세 끝은 요약 줄로 (구현계획_주거 H12)
            if (notes.Length > 0)
            {
                report.Lines.Add(notes);
            }

            StopAtDebtEndOffline(report);
        }

        // 꺼 둔 동안 취준 해의 하루예요: 달력 월급날이면 생활비 대출만 내요. 월급 횟수(report.Pays)는 직장 월급날만 세서 쓰지
        // 않아요. 하루가 지난 뒤라 날 번호 - 1이에요. 기간 중에는 온라인(기간은 OnWorkDay를 안 불러요)처럼 내지 않아요 (결정 548).
        private void PassJobSeekingDayOffline(OfflineReport report)
        {
            if (_span == null && PayLivingLoanIfJobSeeking(_loop.DayIndex - 1))
            {
                _offlineLiving += _finance.PaydayLivingRepaid;
                StopAtDebtEndOffline(report);
            }
        }

        // 생활비 대출 마감을 넘겨 빚으로 끝났으면 그 자리에서 진행을 멈추고 까닭 줄을 넣어요 (L9).
        private void StopAtDebtEndOffline(OfflineReport report)
        {
            if (_session.EndedByDebt && !_loop.Held)
            {
                _loop.Held = true;
                // 앞쪽 줄이에요: AddHousingLines가 나중에 줄을 더 앞에 끼울 수 있어서 색인 0이 아닐 수 있어요
                report.Lines.Insert(0, OfflinePresenter.DebtEndLine);
            }
        }

        /// <summary>
        /// <see cref="OfflineRun"/>이 칸 사이·칸 끝·날마다 묻는 컨트롤러 쪽 규칙이에요. 화면은 띄우지 않고 멈출 까닭만 알려요.
        /// 번아웃 칸 세기(WU-03)는 칸이 끝날 때 직장 세션이 스스로 해서 여기서 하지 않아요.
        /// </summary>
        private sealed class ControllerOfflineHost : IOfflineHost
        {
            private readonly PrototypeGameController _c;
            private int _pays;

            public ControllerOfflineHost(PrototypeGameController controller)
            {
                _c = controller;
            }

            // 끝난 칸이 선택·입원 칸이라 결과 화면을 띄울 차례예요.
            public bool ResultDue { get; private set; }

            // 칸이 끝나며 굴린 대학 가족 사건이에요 (없으면 None). 직장 연애 쪽지·청혼은 컨트롤러가 들고 있어요.

            // 진행 중에 새 칸을 시작했는지예요 (그러면 끝난 뒤 마을을 다시 그려요).
            public bool Began { get; private set; }

            // 결과 화면·가족 팝업·단계 화면이 기다리면 멈춰요 (화면 흐름과 같은 차례: 가족 팝업 뒤 쉬는 시간이 끝나야 NextSlot이
            // 단계 화면을 띄워요). 아니면 쉬는 시간을 건너뛰고 StartSlot처럼 앞 칸의 이름·결과 계열을 비워요 (앞 진행이 결과 화면
            // 전에 끝나 남은 값이 새 칸의 결과로 뜨지 않게). 새 칸의 효과 기준은 SlotBegan에서 잡아요.
            public OfflineStop BeforeNextSlot()
            {
                if (ResultDue)
                {
                    return OfflineStop.StageStep;
                }

                if (_c.FamilyStopsDue) // 청혼·결혼·아기·휴직 카드. 연애 카드는 멈추지 않아요 (E-08)
                {
                    return OfflineStop.Popup;
                }

                if (_c.StageStepDue())
                {
                    return OfflineStop.StageStep;
                }

                _c._delay = 0f;
                _c._runningTitle = null;
                _c._resultCategory = null;
                Began = true;
                return OfflineStop.TimeUsed;
            }

            // 칸 끝(OnSlotDone·FinishPlaceSlot의 화면 없는 몫): 개발자 소식은 글자뿐이라 버리고 가족 사건을 굴려요. 자녀 나이·손주
            // 글자는 요약 줄로 옮겨요. 해 코인은 진행이 끝난 뒤 한 번이에요 (FinishOffline).
            public void AfterSlot(OfflineReport report)
            {
                _c._work?.TakeNews();
                if (_c._resultCategory != null)
                {
                    ResultDue = true; // 가족 사건은 결과 화면을 닫을 때 굴려요 (OnResultConfirmed)
                    return;
                }

                _c.RollFamilyAtSlotEnd();
                while (_c._familyFloats.Count > 0)
                {
                    report.Lines.Add(_c._familyFloats.Dequeue());
                }
            }

            // 날마다: 월급날은 보고의 월급 횟수가 는 날이에요. 취준 해는 직장이 없어 앞은 쉬고 뒤가 생활비 대출만 내요 (결정 548).
            public void AfterDay(OfflineReport report)
            {
                bool payday = report.Pays > _pays;
                _pays = report.Pays;
                ShopMonth? shopMonth = _c.PassShopDayOffline();
                _c.PassFinanceDayOffline(_c.ShopRunning ? shopMonth.HasValue : payday, report);
                _c.PassJobSeekingDayOffline(report);
                _c.SettleShopDebt(shopMonth);
            }
        }
    }
}
