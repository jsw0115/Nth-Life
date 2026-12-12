using System;
using NthLife.Core;
using NthLife.Life;

namespace NthLife.UI
{
    /// <summary>
    /// 직장 시기 연애·청혼·결혼·비혼을 컨트롤러에 이어요 (구현계획_가족 Task 5, 결정 436·446·451·469~471·474, F2·F4·F14).
    /// 돈 세션이 있으면 칸이 끝날 때마다 연애·이별을 한 번, 한 해 마지막 칸이면 청혼을 한 번 굴려요. 카드는 마을 위에 떠서
    /// 날이 멈추고 연애 카드 → 청혼 카드 차례예요. 직장 단계 화면(결산 등)은 카드를 닫고 쉬는 시간이 지난 뒤예요 (결정 451).
    /// 연애 카드는 저장하지 않고, 청혼 카드는 장부의 ProposalDue로 저장돼 켤 때·돌아올 때 꺼 둔 진행보다 먼저 다시 떠요.
    /// </summary>
    public sealed partial class PrototypeGameController
    {
        // 가족 굴림 무작위예요. 게임에서는 _random과 같은 것이고(F14), 테스트는 따로 넣어요.
        private IRandom _familyRandom;

        // 칸 끝에 굴려 아직 카드로 띄우지 않은 연애 쪽지예요 (저장하지 않아요).
        private FamilyNote _loveNote;

        // 청혼 카드가 남았어요 (장부와 함께 저장돼요).
        private bool FamilyCardDue => _finance != null && _finance.Family.ProposalDue;

        // 띄울 가족 카드가 있어요. 꺼 둔 진행은 여기서 멈춰요.
        private bool FamilyCardsWaiting => _loveNote != FamilyNote.None || FamilyCardDue;

        // 칸 끝 가족 굴림이에요. 대학 사건을 먼저 굴려 돌려주고(대학이 아니면 굴리지 않고 None), 돈 세션이 있으면 연애·이별
        // 한 번, 한 해 마지막 칸이면 청혼 한 번이에요 (F14 차례). 사내 이별이면 다음 칸 실적이 깎여요 (결정 471).
        private FamilyEvent RollFamilyAtSlotEnd()
        {
            FamilyEvent university = _university.RollFamily();
            if (_finance == null || _session.IsEarlyEnded)
            {
                return university;
            }

            _loveNote = _finance.RollFamilySlot(_familyRandom);
            if (_loveNote == FamilyNote.BrokeUpOffice)
            {
                _work.OfficeBreakup();
            }

            if (_session.IsYearComplete)
            {
                _finance.RollProposal(_familyRandom);
            }

            return university;
        }

        // 칸 끝 가족 카드를 띄워요: 연애 쪽지가 있으면 그 카드, 없으면 청혼 카드예요. 굴린 결과를 먼저 저장해요 (S3 ③).
        private void ShowFamilyCards()
        {
            if (!FamilyCardsWaiting)
            {
                return;
            }

            SaveLifeIfAllowed();
            if (_loveNote == FamilyNote.None)
            {
                ShowProposalCardIfDue();
                return;
            }

            ShowCard(FamilyPresenter.LoveCard(_loveNote, () => Guarded(OnLoveClosed)));
            _loveNote = FamilyNote.None;
        }

        private void OnLoveClosed()
        {
            CloseWorkCard();
            ShowProposalCardIfDue();
        }

        // 청혼 카드를 마을 위에 띄우고 true예요. 마을이 안 보이거나 다른 팝업이 떠 있으면 false이고, 이어 하기·매 프레임
        // (Update)·돌아올 때(RunOfflineSince)가 다시 불러요 (이사 카드와 같아요).
        private bool ShowProposalCardIfDue()
        {
            if (!FamilyCardDue || !_grade.gameObject.activeSelf || PopupOpen())
            {
                return false;
            }

            ShowCard(FamilyPresenter.ProposalCard(_finance.Family.Office, () => Guarded(OnMarry),
                () => Guarded(OnPostpone), () => Guarded(OnStayUnmarried)));
            return true;
        }

        // [결혼하기]: 결혼하고 결혼 카드로 바꿔요. 저장은 결혼 카드를 닫을 때예요 (그 전에 꺼지면 청혼 카드부터 다시예요).
        private void OnMarry()
        {
            _finance.Marry(_work, _familyRandom);
            ShowCard(FamilyPresenter.WeddingCard(_finance.Family.Spouse, _finance.CanHoneymoonMove,
                () => Guarded(OnHoneymoonMove), () => Guarded(CloseWorkCard)));
        }

        private void OnHoneymoonMove()
        {
            _finance.HoneymoonMove();
            CloseWorkCard();
        }

        // [아직은]: 카드를 닫아요. 다음 해 마지막 칸 끝에 다시 굴려요 (결정 469).
        private void OnPostpone()
        {
            _finance.Postpone();
            CloseWorkCard();
        }

        // [비혼으로 살기]: 청혼 카드와 [가족] 메뉴가 같이 써요 (결정 469).
        private void OnStayUnmarried()
        {
            _finance.StayUnmarried(_work);
            CloseWorkCard();
        }

        // [메뉴]의 [가족]: 지금 관계와 두 쪽 보상, 미혼·연애 중이면 [비혼으로 살기]예요 (화면 명세 11-6).
        private void OpenFamilyMenu()
        {
            ShowCard(FamilyPresenter.FamilyMenu(_finance.Family, _session.Age,
                () => Guarded(OnStayUnmarried), () => Guarded(CloseWorkCard)));
        }

        // 첫 입사: 대학을 다녔으면 대학 연애·이별 횟수를 이어받아요 (F3). 무작위는 쓰지 않아요.
        private void TakeOverUniversityLove()
        {
            if (_university.Started)
            {
                _finance.Family.TakeOver(_university.Dating, _university.Breakups);
            }
        }

        // [메뉴]에 넣을 [가족] 버튼이에요. 돈 세션이 없으면(직장 전) 없어요.
        private Action FamilyMenuAction() => _finance != null ? () => Guarded(OpenFamilyMenu) : (Action)null;
    }
}
