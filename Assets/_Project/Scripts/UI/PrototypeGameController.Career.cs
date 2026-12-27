using System;
using NthLife.Life;
using UnityEngine;

namespace NthLife.UI
{
    /// <summary>
    /// 이직·사직·재입사를 화면에 이어요 (구현계획_이직휴직 Task 6, 결정 345·412). 직장 마을에서 HUD 시간 칩을 누르면 회사
    /// 카드가 열리고, [이직 알아보기]나 이직 제안 [면접 보기]는 이직 시즌(회사 고르기 → 면접 → 결과)으로 가요. 합격하면
    /// 곧바로 회사를 바꾸고 옮김 카드를 띄워요. 사직서는 올해 결산 때 처리되고, 결산 뒤 취준 해(같은 진로)를 지나 합격하면
    /// 재입사해요. 이직 시즌 화면이 떠 있는 동안은 마을이 안 보여 날짜가 흐르지 않아요 (R1).
    /// </summary>
    public sealed partial class PrototypeGameController
    {
        private Action _afterTransfer; // 이직 시즌이 끝난 뒤(옮김 카드 [확인]·[그만 알아보기]) 이어 갈 동작

        // 재직 중인 직장이에요. 직장 전이거나 사직해 취준 해를 지나는 동안은 null이에요.
        private WorkSession Employed => _work != null && !_work.Resigned ? _work : null;

        private void SubscribeCareer()
        {
            _grade.Hud.TimeTapped += () => Guarded(OpenCompanyCard);
        }

        // 시간 칩을 눌렀어요 (결정 412). 결산을 기다리는 동안(한 해 끝 마을)이나 팝업이 떠 있으면 열지 않아요.
        private void OpenCompanyCard()
        {
            if (ShopRunning)
            {
                OpenShopInbox(); // 가게 주인은 업무함이에요 (결정 699)
                return;
            }

            if (Employed == null || _work.IsRetired || _work.YearEndPending || _touring || PopupOpen())
            {
                return;
            }

            ShowCompanyCard();
        }

        private void ShowCompanyCard()
        {
            ShowOpened(_workPresenter.Company(
                () => Guarded(OnSeekTransfer), () => Guarded(OnResignAsked), _clock.Today,
                () => Guarded(OpenWeekendCard), () => Guarded(OpenTeamCard),
                () => Guarded(ShowInbox),
                _work.CanTakeDaysOff(WorkFlow.OnLeave(_loop.Kind)) ? () => Guarded(AskDaysOff) : (Action)null,
                () => Guarded(CloseWorkCard)));
        }

        // 회사 카드 [연차]: 실적이 깎여서 한 번 더 물어요 (결정 750).
        private void AskDaysOff() =>
            ShowConfirm("연차", _workPresenter.DaysOffMessage(), "연차 쓰기", OnDaysOff, ShowCompanyCard);

        private void OnDaysOff()
        {
            if (_work.TakeDaysOff(WorkFlow.OnLeave(_loop.Kind)))
            {
                RefreshHud();
                CheckWorkAchievements(); // 연차 장인
            }

            ShowCompanyCard();
        }

        // 회사 카드 [주말 출근]: 같은 카드 자리를 주말 카드로 다시 그려요. 열 때마다 오늘 날짜를 새로 읽어요 (결정 419).
        private void OpenWeekendCard()
        {
            ShowOpened(_workPresenter.Weekend(_clock.Today, WorkFlow.OnLeave(_loop.Kind),
                () => Guarded(OnWeekendWork), item => Guarded(() => OnExchange(item)), () => Guarded(ShowCompanyCard)));
        }

        // [출근하기]: 실적·수당을 얻고 캐릭터 위에 알려요. 막혀 있으면 아무 일도 없어요 (결정 376: 칸을 쓰지 않음).
        private void OnWeekendWork()
        {
            if (_work.WorkWeekend(_clock.Today, WorkFlow.OnLeave(_loop.Kind)))
            {
                _grade.Map.Float(UiText.WeekendWorked());
                CheckWorkAchievements(); // 월화수목금금금
                Debug.Log($"[Prototype] 주말 출근: 수당 {_work.WeekendTokenCount}개, 누적 {_work.WeekendWorkTotal}번");
            }

            OpenWeekendCard();
        }

        // 수당 교환: 체력·멘탈·번아웃이 바뀌니 카드 뒤 마을의 게이지도 바로 맞춰요 (게시판 59).
        private void OnExchange(WeekendItem item)
        {
            if (_work.Exchange(item))
            {
                RefreshHud();
            }

            OpenWeekendCard();
        }

        // [이직 알아보기]: 칸 도중이면 시즌이 끝난 뒤 그 칸의 마을로 돌아와요.
        private void OnSeekTransfer()
        {
            _afterTransfer = null;
            _offeredGrade = null;
            StartTransfer();
        }

        // 올해 한 번으로 표시하고 이직 시즌(지금 회사 카드는 닫힘)을 열어요. 날짜는 흐르지 않아요. "올해 알아봄"이 남도록 연
        // 바로 뒤 저장해요: 시즌 중에 꺼지면 켤 때 시즌을 닫아요 (S12, 결정 428).
        private void StartTransfer()
        {
            _workCard.Hide();
            _work.BeginTransfer();
            _job.OpenTransfer(_work.TotalYears, _work.CompanyGrade);
            SaveLifeIfAllowed();
            Debug.Log($"[Prototype] 이직 알아보기: {_work.CompanyName} {_work.CompanyGrade}급, 근속 {_work.TotalYears}년");
            ShowCompanyPick();
        }

        // [사직서]는 확인 카드를, 이미 냈으면 [사직 취소]라서 거두고 회사 카드로 돌아가요.
        private void OnResignAsked()
        {
            if (_work.ResignPending)
            {
                _work.CancelResign();
                ShowCompanyCard();
                return;
            }

            ShowOpened(_workPresenter.ResignConfirm(() => Guarded(OnResignConfirmed), () => Guarded(ShowCompanyCard)));
        }

        private void OnResignConfirmed()
        {
            _work.RequestResign();
            Debug.Log("[Prototype] 사직서 냄: 올해 결산 때 그만둬요");
            ShowCompanyCard();
        }

        // 사직 결산이었으면 취업 세션을 다시 붙여요. 다음 칸은 그 진로의 취준 해예요 (C11, Q2 A). 사직 결산 뒤에만 불러요.
        private void RejoinJobSearchIfResigned(YearEndReport report)
        {
            if (report.Resigned)
            {
                _job.Rejoin(_work.TotalYears);
                Debug.Log($"[Prototype] 사직: 퇴직금 {report.Severance}원, 다시 취업 준비 (근속 {_work.TotalYears}년)");
            }
        }

        // 이어 하기 (S12, 결정 428): 이직 시즌(Season) 중에 꺼졌으면 시즌을 닫고 그해 시도로 셈해요([그만 알아보기]와 같음).
        private void CloseTransferSeason()
        {
            if (_job.IsTransfer && _job.Phase == JobPhase.Season)
            {
                _job.EndSeason();
            }
        }

        // 이어 하기: 이직 합격 판정을 본 뒤(Hired)에 꺼졌으면 정해진 결과라 회사를 옮기고 옮김 카드를 띄워요 (Task 5a 판정: 결정
        // 428은 시즌만 닫음). 칸·쉬는 시간·기간이 없던 때(결산 뒤 이직 제안)면 카드를 닫은 뒤 다음 칸으로 가요.
        private bool ResumeTransferHire()
        {
            if (!_job.IsTransfer || _job.Phase != JobPhase.Hired)
            {
                return false;
            }

            ShowResumedTown();
            bool busy = _loop.Slot != null || _delay > 0f || _span != null;
            _afterTransfer = busy ? null : (Action)NextAfterYearEnd;
            OnTransferHired();
            return true;
        }

        // 두 번째 누락부터 결산 뒤에 떠요 (C9). 고를 때까지 다음 칸이 시작되지 않아요.
        private void ShowTransferOffer() => ShowCard(_workPresenter.TransferOffer(
            OfferedGrade(), OfferedPay(), () => Guarded(OnOfferInterview), () => Guarded(OnOfferDeclined)));

        private string OfferedGrade() => HiringRules.OfferedGrade(_work.CompanyGrade, _job.Education, _work.TotalYears);

        private int OfferedPay() => _work.PayAt(
            HiringRules.StartingPay(_job.Career, OfferedGrade(), _job.Education, _job.UniversityGrade));

        // 지금 연봉보다 낮은 제안은 띄우지 않고 [남기]로 넘겨요 (93차 결정 678).
        private void DropLowOffer()
        {
            if (_work.TransferOfferPending && OfferedPay() < _work.MonthlyPay)
            {
                _work.DeclineTransferOffer();
            }
        }

        // [면접 보기]: 정장을 살 수 있는 회사 고르기를 거쳐 제안한 회사의 시험으로 가요 (게시판 49, 93차 결정 678). 이직 시즌이
        // 끝나면 다음 칸으로 가요.
        private void OnOfferInterview()
        {
            _afterTransfer = NextAfterYearEnd;
            _offeredGrade = OfferedGrade();
            StartTransfer();
        }

        private void OnOfferDeclined()
        {
            _work.DeclineTransferOffer();
            ResumeAfterWorkStep();
        }

        // 이직 합격: 옛 월급을 먼저 읽고 회사를 바꾼 뒤 옮김 카드(퇴직금 포함)를 띄워요. 학자금 장부는 그대로 써요.
        private void OnTransferHired()
        {
            int oldPay = _work.MonthlyPay;
            _job.ConfirmHire();
            int severance = _work.ChangeCompany(WorkStart.From(_job.Hire));
            SyncTeamRest(); // 이직하면 팀이 비어요
            Debug.Log($"[Prototype] 이직: {_work.CompanyName} {_work.CompanyGrade}급, 월급 {oldPay} → {_work.MonthlyPay}원, "
                + $"퇴직금 {severance}원");
            CheckWorkAchievements(); // 이직 성공
            ShowMoved(severance, oldPay);
        }

        // 재입사: 사직 퇴직금은 결산 카드에서 보여 줬으니 옮김 카드에는 없어요. 다음 칸으로 가요.
        private void OnRejoinHired()
        {
            int oldPay = _work.MonthlyPay;
            _job.ConfirmHire();
            WorkFlow.Rejoin(_job, _work, WorkStart.From(_job.Hire));
            SyncTeamRest();
            ResumeFinance(); // 사직한 해에 꺼 둔 돈 칩을 다시 켜고 새 해 소문을 잡아요
            Debug.Log($"[Prototype] 재입사: {_work.CompanyName} {_work.CompanyGrade}급, 월급 {_work.MonthlyPay}원");
            _afterTransfer = NextAfterYearEnd;
            ShowMoved(0, oldPay);
        }

        // 옮김 카드예요. 회사를 바꾼(이직·재입사) 바로 뒤라 먼저 저장해요 (S3 ③).
        private void ShowMoved(int severance, int oldPay)
        {
            _celebrate = CelebrateSeconds;
            SaveLifeIfAllowed();
            RefreshTown();
            ShowOnly(_grade);
            ShowCard(_workPresenter.Moved(severance, () => Guarded(CloseTransfer), oldPay));
        }

        // 이직 시즌을 마치고(옮김 카드 [확인]·[그만 알아보기]) 마을로 돌아가 이어 갈 동작을 해요.
        private void CloseTransfer()
        {
            _workCard.Hide();
            RefreshTown();
            ShowOnly(_grade);
            Action next = _afterTransfer;
            _afterTransfer = null;
            next?.Invoke();
        }
    }
}
