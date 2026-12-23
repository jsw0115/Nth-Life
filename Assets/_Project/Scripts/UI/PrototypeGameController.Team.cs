using NthLife.Life;
using UnityEngine;

namespace NthLife.UI
{
    /// <summary>
    /// 회사 카드 [팀]에서 여는 팀 카드를 컨트롤러에 이어요 (구현계획_팀부서장비 Task 5, 결정 561~568). 고용·부서 돌리기·장비
    /// 구입은 WorkSession이 하고, 여기서는 누른 뒤 같은 카드 자리를 다시 그려 값을 새로 보여 줘요. 의자 쉬기 덤은 일하는 팀에서
    /// 나오는 값이라 저장하지 않고, 팀이 바뀌는 때마다 <see cref="SyncTeamRest"/>로 돈 세션에 다시 넣어요 (R1).
    /// </summary>
    public sealed partial class PrototypeGameController
    {
        // 회사 카드 [팀]: 같은 카드 자리를 팀 카드로 다시 그려요. [닫기]는 회사 카드로 돌아가요.
        private void OpenTeamCard()
        {
            ShowCard(TeamPresenter.Card(_work,
                () => Guarded(AskHire), index => Guarded(() => AskDept(index)),
                equipment => Guarded(() => OnBuy(equipment)), () => Guarded(ShowCompanyCard)));
        }

        // 돈이 크게 드는 일이라 먼저 물어요 (게시판 74). [그만두기]는 팀 카드로 돌아가요.
        private void AskHire()
        {
            ShowCard(TeamPresenter.HireConfirm(_work, () => Guarded(OnHire), () => Guarded(OpenTeamCard)));
        }

        private void OnHire()
        {
            if (_work.Hire())
            {
                Debug.Log($"[Prototype] 팀원 고용: {_work.Team.Members.Count}명, 실적 {_work.Performance}");
            }

            AfterTeamAction();
        }

        // 팀원 버튼: 부서를 없음 → 기획 → 개발 → 영업 → 없음으로 돌려요.
        // 부서를 골라요 (결정 664). [뒤로]는 팀 카드로 돌아가요.
        private void AskDept(int index)
        {
            if (!_work.CanAssign(index))
            {
                AfterTeamAction();
                return;
            }

            ShowCard(TeamPresenter.PickDept(
                _work, index, dept => Guarded(() => OnAssign(index, dept)), () => Guarded(OpenTeamCard)));
        }

        private void OnAssign(int index, Dept dept)
        {
            if (_work.Assign(index, dept))
            {
                Debug.Log($"[Prototype] 팀원 {index + 1}번 부서: {UiText.DeptName(dept)}");
            }

            AfterTeamAction();
        }

        private void OnBuy(Equipment equipment)
        {
            if (_work.Buy(equipment))
            {
                Debug.Log($"[Prototype] 장비 구입: {UiText.EquipmentName(equipment)}, 실적 {_work.Performance}");
            }

            AfterTeamAction();
        }

        // 사직서 카드: 사직서를 낸 첫 팀원으로 띄워요. 팀이 이미 비었으면 카드가 없어요 (이직·사직 뒤 남은 말풍선).
        private void ShowResignationCard(InboxItem late)
        {
            int index = _work.ResigningIndex;
            if (index < 0)
            {
                return;
            }

            ShowCard(WorkEventPresenter.Resignation(_work.Team.Members[index].Name, _work.CanFarewell,
                _work.FarewellCost, () => Guarded(() => OnInterview(late)), () => Guarded(() => OnFarewell(late)),
                LaterButton(late), UiText.ResignReason(_work.Team.Members[index])));
        }

        private void OnInterview(InboxItem late)
        {
            _work.Interview(late);
            SoundPlayer.Play(SfxId.WorkDone);
            FinishEventCard(late);
        }

        private void OnFarewell(InboxItem late)
        {
            _work.Farewell(late);
            SoundPlayer.Play(SfxId.WorkDone);
            FinishEventCard(late);
        }

        private void AfterTeamAction()
        {
            SyncTeamRest();
            OpenTeamCard();
        }

        // 팀 의자의 쉬기 덤을 돈 세션에 맞춰요. 의자를 사거나, 이직·사직·재입사로 팀이 비거나, 세이브를 불러온 뒤에 불러요.
        // 직장 전(돈 세션·직장이 없을 때)은 건너뛰어요.
        private void SyncTeamRest() => _finance?.SetTeamRestPercent(_work?.TeamChairPercent ?? 0);
    }
}
