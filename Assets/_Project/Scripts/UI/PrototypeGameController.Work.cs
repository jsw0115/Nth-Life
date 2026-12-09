using NthLife.Life;
using UnityEngine;

namespace NthLife.UI
{
    /// <summary>
    /// 직장 흐름을 화면에 이어요 (직장 뼈대 구현 계획 Task 6, 설계 3-1). 입사(SCR-37) [첫 출근하기] → 직장 마을(한 해
    /// 4칸, 25일마다 월급) → 연말 결산 카드 → 다음 해, 60세 결산 뒤에는 마무리 화면(정년퇴직)이에요.
    /// 결산 카드가 떠 있는 동안은 마을이 안 보여 날짜가 흐르지 않아요.
    /// </summary>
    public sealed partial class PrototypeGameController
    {
        [SerializeField] private YearEndView _yearEnd;
        [SerializeField] private WorkCardPopup _workCard;
        [SerializeField] private TapRushPopup _tapRush;

        private WorkSession _work;
        private WorkPresenter _workPresenter;

        private ScreenView[] WorkViews() => new ScreenView[] { _yearEnd, _workCard, _tapRush };

        // 새 판마다 직장을 비워요. 이전 판의 직장 세션은 같은 고교 세션에서 떼어 내요.
        private void ClearWork()
        {
            _work?.Detach();
            _work = null;
            HideWorkPopups();
            _workPresenter = null;
            _presenter.SetWork(null);
        }

        // [첫 출근하기]: 취업 세션을 먼저 떼어 낸 뒤 직장을 시작해요 (WorkFlow.Start). 학자금은 대학 장부를 이어 써요.
        private void StartWork()
        {
            LoanLedger loan = _university.Started ? _university.Loan : new LoanLedger();
            _work = new WorkSession(_session, WorkStart.From(_job.Hire), loan) { MissedOvertime = _missedOvertime };
            WorkFlow.Start(_job, _work);
            _workPresenter = new WorkPresenter(_session, _work, _rules);
            _presenter.SetWork(_work);
            Debug.Log($"[Prototype] 첫 출근: {_work.CompanyName} {_work.RankName}, 월급 {_work.MonthlyPay}원");
            _grade.SetStatus(string.Empty);
            RefreshTown();
            ShowOnly(_grade);
            NextSlot();
        }

        // 칸을 시작하기 전에 직장 쪽 화면(연말 결산, 정년 마무리)이 있으면 띄우고 true예요.
        private bool ShowWorkStep()
        {
            switch (WorkFlow.BeforeSlot(_work))
            {
                case WorkStep.YearEnd:
                    ShowYearEnd();
                    return true;
                case WorkStep.Retire:
                    ShowFinal();
                    return true;
                default:
                    return false;
            }
        }

        // 카드는 미리 보기 숫자라서 상환 비율을 바꿔 다시 그려도 돈이 바뀌지 않아요 (구현 계획 W7).
        private void ShowYearEnd()
        {
            _yearEnd.Bind(_workPresenter.YearEnd(
                percent => Guarded(() => OnRepayPicked(percent)), () => Guarded(OnYearEndConfirmed)));
            ShowOnly(_yearEnd);
        }

        private void OnRepayPicked(int percent)
        {
            _work.SetRepayPercent(percent);
            ShowYearEnd();
        }

        // [확인]: 결산을 하고 마을로 돌아가요. 정년이면 다음 칸 대신 마무리 화면으로 가요 (ShowWorkStep).
        private void OnYearEndConfirmed()
        {
            YearEndReport report = _work.Settle();
            Debug.Log($"[Prototype] 연말 결산: {report.Promotion}, {_work.RankName}, 근속 {_work.TotalYears}년");
            _grade.SetStatus(string.Empty);
            RefreshTown();
            ShowOnly(_grade);
            NextSlot();
            ShowKaltoeIfPending(); // 승진으로 칼퇴 문화가 열렸을 수 있어요 (구현계획_직장말풍선 E9)
        }

        // 하루가 지날 때마다 불려요. 25일이면 월급에서 생활비를 뗀 금액을 "+₩"로 띄워요 (설계 3-3).
        // 직장 사건 일정도 하루 넘겨요.
        private void OnWorkDay(int dayInSlot)
        {
            if (_work == null)
            {
                return;
            }

            int slotInYear = _session.SlotsDone % _rules.slots_per_year;
            int net = _work.PassDay(slotInYear, dayInSlot);
            if (net > 0)
            {
                _grade.Hud.FloatMoney(UiText.PayFloat(net));
            }

            // 사건은 날마다 차례로 날짜를 넘겨요. 여행·입원 칸이면 줄에서 기다려요 (구현계획_직장말풍선 E1).
            // 밤에도 기다렸다가 아침 첫날에 떠요 (결정 388, 달력 개편 1-3).
            int day = GameCalendar.DayOfYear(slotInYear, dayInSlot);
            _work.Events.PassDay(day, WorkFlow.EventsOpen(_loop.Kind, _loop.Place) && !_loop.Asleep);
        }

        // 새 칸 아침(BeginSlotAtDawn): 앞 칸 마지막 밤까지 날짜가 된 사건을 줄에 세워요. 밤에는 기다렸으니 깬 지금 떠요
        // (리뷰 Minor 4). 해의 첫 칸은 전날이 없어요(안 뜬 사건은 연말 결산이 새 해 첫 날로 옮겨 둬요).
        private void PassWorkEventsAtDawn()
        {
            int yesterday = GameCalendar.DayOfYear(_session.SlotsDone % _rules.slots_per_year, 0) - 1;
            if (_work != null && yesterday >= 0)
            {
                _work.Events.PassDay(yesterday, WorkFlow.EventsOpen(_loop.Kind, _loop.Place));
            }
        }

        // 닫힌 [부업]·[취미]를 눌렀을 때의 이유 (설계 3-2). 직장이 아니거나 이유가 없으면 null이에요.
        private string WorkClosedReason(Place place) => _workPresenter?.ClosedReason(place);

        // 직장을 시작한 판의 마무리 화면: 정년이면 머리글·제목을 바꾸고, 조기 종료한 판에도 직장 줄을 붙여요 (설계 3-7).
        private void MarkWork(FinalScreenData summary)
        {
            if (_work == null)
            {
                return;
            }

            if (_work.IsRetired)
            {
                (string headline, string title) = _workPresenter.RetiredTitle();
                summary.Headline = headline;
                summary.Title = title;
            }

            string line = _workPresenter.FinalLine();
            summary.Enrollment = string.IsNullOrEmpty(summary.Enrollment) ? line : summary.Enrollment + "\n" + line;
        }
    }
}
