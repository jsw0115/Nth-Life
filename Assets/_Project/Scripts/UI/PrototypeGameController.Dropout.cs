using NthLife.Life;

namespace NthLife.UI
{
    // 고교 자퇴와 검정고시의 버튼·카드예요 (구현계획_고교자퇴 Task 2, 결정 710~721). 규칙은 SchoolLifeSession에 있어요.
    public sealed partial class PrototypeGameController
    {
        // 해와 해 사이에 예약하면 곧바로 적용돼서 취소할 틈이 없어요 (결정 711).
        private bool CanReserveDropoutNow => _session.CanReserveDropout
            && !(_loop.Slot == null && _session.IsYearComplete);

        // 검정고시에 붙지 않은 자퇴생은 수능을 못 봐요. 대학에 간 판은 여기에 오지 않아요.
        private bool GedFailed => _session.DroppedOut && !_session.GedPassed;

        // [메뉴]의 자퇴 버튼이에요: 예약했으면 늘 [자퇴 취소], 지금 예약할 수 있으면 [자퇴하기].
        private CardButton DropoutMenuButton()
        {
            if (!LifeStarted)
            {
                return null;
            }

            if (_session.DropoutReserved)
            {
                return WorkEventPresenter.Button("자퇴 취소", () => Guarded(OnDropoutCancelled));
            }

            return CanReserveDropoutNow ? WorkEventPresenter.Button("자퇴하기", () => Guarded(AskDropout)) : null;
        }

        private void AskDropout() => ShowOpened(DropoutPresenter.Confirm(
            () => Guarded(OnDropoutReserved), () => Guarded(OpenMenu)));

        // 확인 카드를 띄운 사이에 해가 끝났을 수 있어서 다시 봐요.
        private void OnDropoutReserved()
        {
            if (CanReserveDropoutNow)
            {
                _session.ReserveDropout();
            }

            CloseWorkCard();
        }

        private void OnDropoutCancelled()
        {
            _session.CancelDropout();
            SaveLifeIfAllowed();
            OpenMenu();
        }

        // 해가 끝난 칸 사이의 자퇴 적용·검정고시 카드예요. 카드를 띄운 채 꺼도 다시 뜨게 [확인] 전의 판을 저장해요.
        private bool ShowDropoutStep()
        {
            if (!_session.DropoutDue && !_session.GedDue)
            {
                return false;
            }

            SaveLifeIfAllowed();
            ShowCard(_session.DropoutDue ? DropoutPresenter.Dropped(() => Guarded(OnDropoutApplied)) : GedCard());
            return true;
        }

        // 결과는 점수로만 만들어요. 봤다고 적는 TakeGed는 [확인]에서 불러요.
        private WorkCardData GedCard()
        {
            int score = _session.GedScore;
            return DropoutPresenter.GedResult(score >= DropoutRules.PassSum / 2, score, () => Guarded(OnGedSeen));
        }

        private void OnDropoutApplied()
        {
            _workCard.Hide();
            _session.ApplyDropout();
            ResumeCampus(); // 저장하고 마을을 다시 그린 뒤 다음 칸이에요
        }

        private void OnGedSeen()
        {
            _workCard.Hide();
            _session.TakeGed();
            ResumeCampus();
        }

        private void ShowFailedAtGraduation()
        {
            SaveLifeIfAllowed();
            ShowCard(DropoutPresenter.FailedAtGraduation(() => Guarded(OnExtraYear),
                () => Guarded(() => OnTrackPicked(AdmissionPresenter.WorkKey)))); // [바로 취업]과 같은 길이에요
        }

        // 재수처럼 4칸을 더 보내요. 재수 횟수로는 세지 않아요 (결정 720, 구현계획_고교자퇴 R10).
        private void OnExtraYear()
        {
            _workCard.Hide();
            _session.AddRetakeYear();
            ResumeCampus();
        }
    }
}
