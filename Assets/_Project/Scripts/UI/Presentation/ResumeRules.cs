using NthLife.Life;

namespace NthLife.UI
{
    /// <summary>판을 이어 할 때 처음 보여 줄 곳이에요 (구현계획_저장 S5).</summary>
    public enum ResumePoint
    {
        /// <summary>시험(코딩 테스트·면접·승진 시험)의 다음 문항 (결정 386).</summary>
        Quiz,
        /// <summary>마을 위에 꺼낸 직장 사건 카드 (결정 429, 카드는 Task 5b).</summary>
        EventCard,
        /// <summary>칸·기간이 흐르거나 칸 쉬는 시간인 마을.</summary>
        Town,
        /// <summary>보기를 뽑은 채 기다리는 선택 칸(입원 칸은 입원 안내).</summary>
        Choice,
        /// <summary>입시 화면 (수능 결과·대학 고르기·학과 면접·입학 결과).</summary>
        Admission,
        /// <summary>그 밖(칸 사이): 지금의 NextSlot()이 단계 화면을 다시 정해요.</summary>
        StageStep,
    }

    /// <summary>
    /// 한 해 기간(휴학·병역 등)이 끝난 뒤 컨트롤러가 할 일이에요 (구현계획_저장 S6). 함수는 저장할 수 없어서 열거로 들고 있다가
    /// 기간이 끝날 때 동작으로 바꿔요. 저장 칸 <c>day_flow.span_end</c>에 정수로 담아요.
    /// </summary>
    public enum SpanEnd
    {
        /// <summary>할 일이 없어요 (기간이 없을 때).</summary>
        None,
        /// <summary>휴학 결과 안내 팝업 (<c>ShowLeavePopup</c>).</summary>
        LeavePopup,
        /// <summary>대학 졸업 화면 (졸업 뒤 병역, <c>ShowGraduation</c>).</summary>
        Graduation,
        /// <summary>진로 고르기 (취준 해 시작 병역, <c>ShowCareerPick</c>).</summary>
        CareerPick,
        /// <summary>입사 (합격 뒤 병역, <c>ShowJoin</c>).</summary>
        Join,
        /// <summary>가게로 돌아가기 (가게 결산의 [입대하기], <c>CloseShopCard</c>, 결정 697).</summary>
        Shop,
    }

    /// <summary>다시 띄울 입시 화면이에요 (S5 ⑤). None이면 입시 화면이 아니에요.</summary>
    public enum AdmissionScreen
    {
        /// <summary>입시 화면이 아니에요 (NextSlot()이 정해요).</summary>
        None,
        /// <summary>진로 성향 고르기 (NextSlot()이 다시 띄워서 이어 하기에서는 쓰지 않아요).</summary>
        TrackPick,
        /// <summary>수능 결과.</summary>
        ExamResult,
        /// <summary>대학 고르기.</summary>
        PathPick,
        /// <summary>입학 결과 (진학 안 함 포함).</summary>
        EnrollResult,
        /// <summary>수능의 지금 영역 (게시판 14).</summary>
        ExamArea,
        /// <summary>대학 학과 면접의 다음 문항 (결정 730).</summary>
        MajorInterview,
    }

    /// <summary>이어 할 곳을 정하는 데 필요한 되살린 판의 상태예요 (S5).</summary>
    public readonly struct ResumeState
    {
        /// <summary>모든 값을 받아요. 테스트가 필요한 값만 넘기게 기본값이 있어요.</summary>
        public ResumeState(bool quizRunning = false, bool eventClaimed = false, bool slotRunning = false,
            bool spanRunning = false, bool resting = false, bool choiceWaiting = false,
            AdmissionPhase admissionPhase = AdmissionPhase.PickTrack, bool universityStarted = false,
            bool jobStarted = false)
        {
            QuizRunning = quizRunning;
            EventClaimed = eventClaimed;
            SlotRunning = slotRunning;
            SpanRunning = spanRunning;
            Resting = resting;
            ChoiceWaiting = choiceWaiting;
            AdmissionPhase = admissionPhase;
            UniversityStarted = universityStarted;
            JobStarted = jobStarted;
        }

        /// <summary>시험 문항을 푸는 중인지.</summary>
        public bool QuizRunning { get; }

        /// <summary>꺼낸 직장 사건이 있는지.</summary>
        public bool EventClaimed { get; }

        /// <summary>칸의 날짜가 흐르는지 (장소 칸, 고른 뒤의 선택·입원 칸).</summary>
        public bool SlotRunning { get; }

        /// <summary>한 해 기간(휴학·병역)이 흐르는지.</summary>
        public bool SpanRunning { get; }

        /// <summary>칸 사이 쉬는 시간인지.</summary>
        public bool Resting { get; }

        /// <summary>선택 칸(또는 입원 칸)이 고르기를 기다리는지.</summary>
        public bool ChoiceWaiting { get; }

        /// <summary>입시 단계.</summary>
        public AdmissionPhase AdmissionPhase { get; }

        /// <summary>대학을 시작했는지.</summary>
        public bool UniversityStarted { get; }

        /// <summary>취업을 시작했는지.</summary>
        public bool JobStarted { get; }
    }

    /// <summary>켤 때 보여 줄 곳을 정하는 순수 규칙이에요 (구현계획_저장 S5, 결정 386·429).</summary>
    public static class ResumeRules
    {
        /// <summary>S5 차례: 시험 → 꺼낸 사건 → 마을(칸·기간·쉬는 시간) → 보기 → 입시 화면 → 단계 화면.</summary>
        public static ResumePoint PointOf(ResumeState s)
        {
            if (s.QuizRunning || s.EventClaimed)
            {
                return s.QuizRunning ? ResumePoint.Quiz : ResumePoint.EventCard;
            }

            if (s.SlotRunning || s.SpanRunning || s.Resting)
            {
                return ResumePoint.Town;
            }

            if (s.ChoiceWaiting)
            {
                return ResumePoint.Choice;
            }

            AdmissionScreen screen = AdmissionScreenOf(s.AdmissionPhase, s.UniversityStarted, s.JobStarted);
            return screen != AdmissionScreen.None ? ResumePoint.Admission : ResumePoint.StageStep;
        }

        /// <summary>
        /// 다시 띄울 입시 화면이에요. 수능 영역·수능 결과·대학 고르기·학과 면접·입학 결과 단계이고 대학·취준을 시작하기 전일
        /// 때만이에요. 진로 고르기와 재수는 None이라 NextSlot()이 정해요 (입시 중 NextSlot()은 늘 진로 고르기로 가요, S5 ⑤).
        /// </summary>
        public static AdmissionScreen AdmissionScreenOf(AdmissionPhase phase, bool universityStarted, bool jobStarted)
        {
            if (universityStarted || jobStarted)
            {
                return AdmissionScreen.None;
            }

            switch (phase)
            {
                case AdmissionPhase.Exam:
                    return AdmissionScreen.ExamArea;
                case AdmissionPhase.ExamResult:
                    return AdmissionScreen.ExamResult;
                case AdmissionPhase.PickPath:
                    return AdmissionScreen.PathPick;
                case AdmissionPhase.Interview:
                    return AdmissionScreen.MajorInterview;
                case AdmissionPhase.Result:
                    return AdmissionScreen.EnrollResult;
                default:
                    return AdmissionScreen.None;
            }
        }
    }
}
