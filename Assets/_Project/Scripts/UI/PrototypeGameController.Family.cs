using System;
using System.Collections.Generic;
using System.Linq;
using NthLife.Characters;
using NthLife.Core;
using NthLife.Life;

namespace NthLife.UI
{
    /// <summary>
    /// 직장 시기 연애·청혼·결혼·비혼을 컨트롤러에 이어요 (구현계획_가족 Task 5, 결정 436·446·451·469~471·474~479,
    /// F2·F4·F14). 돈 세션이 있으면(사직한 뒤 취준 해 포함, 사내 연애는 직장일 때만) 칸이 끝날 때마다 연애·이별을 한 번,
    /// 한 해 마지막 칸이면 청혼을 한 번 굴려요. 카드는 마을 위에 떠서 날이 멈추고, 차례는 ShowFamilyCardIfDue에 있어요.
    /// 다른 팝업이 떠 있으면 덮지 않고 기다려요. 직장 단계 화면(결산 등)은 카드를 닫고 쉬는 시간이 지난 뒤예요 (결정 451).
    /// 만남·위기·데이트 카드는 Partner의 저장 칸에 남고 꺼 둔 진행을 안 멈춰요 (E-08). 청혼·결혼 카드는
    /// 장부(ProposalDue·HoneymoonDue)에 저장돼 켤 때·돌아올 때 꺼 둔 진행보다 먼저 다시 떠요. 묶음 B(Task 8): 결혼 카드
    /// 뒤에 아기 소식(→ 이름) → 육아휴직 카드가 이어지고(BirthDue·LeaveDue로 저장, F21 ①), 자녀 나이 장면·손주 열림은
    /// 칸 끝에 돈 칩 글자로 떠요 (결정 437·446·472·473·480, F10·F14).
    /// </summary>
    public sealed partial class PrototypeGameController
    {
        // 가족 굴림 무작위예요. 게임에서는 _random과 같은 것이고(F14), 테스트는 따로 넣어요.
        private IRandom _familyRandom;

        // 헤어졌다는 아직 못 띄운 쪽지예요 (저장하지 않아요). 만남·위기·데이트 카드는 Partner의 저장 칸에서 나와요.
        private FamilyNote _loveNote;

        // 아직 돈 칩에 띄우지 않은 자녀 나이·손주·첫만남이용권 글자예요 (저장하지 않아요, 꺼 둔 진행은 요약 줄로).
        private readonly Queue<string> _familyFloats = new Queue<string>();

        // 청혼 카드가 남았어요 (장부와 함께 저장돼요).
        private bool FamilyCardDue => _finance != null && _finance.Family.ProposalDue;

        // 결혼 카드(신혼집 고르기)가 남았어요 (장부와 함께 저장돼요, 결정 476).
        private bool WeddingCardDue => _finance != null && _finance.Family.HoneymoonDue;

        // 아기 소식(이름) 카드·육아휴직 카드가 남았어요 (장부와 함께 저장돼요, F21 ①).
        private bool BirthCardDue => _finance != null && _finance.Family.BirthDue;

        private bool LeaveCardDue => _finance != null && _finance.Family.LeaveDue;

        // 꺼 둔 진행이 멈추는 가족 카드예요. 연애 카드는 멈추지 않아요 (E-08).
        private bool FamilyStopsDue => FamilyCardDue || WeddingCardDue || BirthCardDue || LeaveCardDue;

        // 띄울 가족 카드가 있어요.
        private bool FamilyCardsWaiting => FamilyStopsDue || LoveCardsWaiting || PlanCardDue || HomeCardDue;

        // 칸 끝 가족 굴림이에요. 헤어질 위기가 있었으면 이번 칸에 결판나고 연애를 굴리지 않아요 (게시판 3-3-2). 아니면 대학이나
        // 직장의 연애를 한 번 굴리고, 돈 세션이 있으면 청혼, 그 뒤 출산·자녀 나이예요 (F14 차례). 사직한 뒤 취준 해에도
        // 굴리지만 사내 연애는 없어요 (결정 475). 조기 종료한 인생의 위기·데이트는 안 건드려요.
        private void RollFamilyAtSlotEnd()
        {
            bool crisis = CrisisPending;
            if (crisis && !_session.IsEarlyEnded)
            {
                ResolveCrisis();
            }

            KeepUnansweredMeet();
            bool met = !crisis && RollLove();
            _partner.DateDue = !crisis && !met && DateSlot;
            RollMarriageAtSlotEnd(met);
            ShowFamilyAtHome(); // 만남·이별·자녀 나이를 이름과 집에 바로 보여요
        }

        // 답 없는 만남은 다음 칸 끝이면 사귀는 걸로 정해요 (E-08). 꺼 둔 동안이면 카드 대신 요약 줄로 알아요.
        private void KeepUnansweredMeet()
        {
            if (MeetDue && !_session.IsEarlyEnded)
            {
                _familyFloats.Enqueue(UiText.MetKeptText(_partner.Name));
                _partner.Keep();
            }
        }

        // 한 해의 첫째·셋째 칸 끝에 데이트 카드예요(초안). 안 연 카드는 다음 칸에 끝나서 청혼 카드를 안 가려요.
        private bool DateSlot => !_session.IsEarlyEnded && DatingNow && _partner.CrisisSlot < 0
            && _session.SlotsDone % 2 == 1;

        // 한 해 마지막 칸의 청혼과 출산·자녀 나이예요. 막 만난 칸(결정 479)과 위기가 남은 칸에는 청혼을 안 굴려요.
        private void RollMarriageAtSlotEnd(bool met)
        {
            if (_finance == null || _session.IsEarlyEnded)
            {
                return;
            }

            if (_session.IsYearComplete && !met && _partner.CrisisSlot < 0)
            {
                _finance.RollProposal(_familyRandom);
            }

            RollChildrenAtSlotEnd();
        }

        // 한 해 마지막 칸이면 출산 한 번(→ 성별), 그리고 칸마다 자녀 나이를 한 번 넘겨요 (F14·결정 480). 취준 해에도 해요.
        // 자녀 나이 장면·손주 열림은 멈춤 카드가 아니라 돈 칩 글자예요 (F10).
        private void RollChildrenAtSlotEnd()
        {
            if (_session.IsYearComplete)
            {
                _finance.RollBirth(_familyRandom);
            }

            foreach ((Child child, FamilyNote note) in _finance.PassChildSlot(_familyRandom))
            {
                _familyFloats.Enqueue(note == FamilyNote.Grandchild ? UiText.GrandchildText(child.Name)
                    : UiText.ChildAgeText(child.Name, child.AgeAt(_session.SlotsDone)));
            }
        }

        // 가족 소식(과 주식 없는 폭락) 돈 칩 글자를 하나 띄워요. 마을이 보이고 팝업·다른 돈 칩 글자가 없을 때만이고, 직장이 아닌 취준 해에도 띄워요.
        private void ShowFamilyFloats()
        {
            if (_familyFloats.Count > 0 && _grade.gameObject.activeSelf && !PopupOpen() && !_grade.Hud.MoneyFloatBusy)
            {
                // 첫만남이용권은 이름을 고른 카드에서 돈이 늘 때 소리 났어요. 다른 가족 글자에는 돈이 없어요 (게시판 7).
                _grade.Hud.FloatMoney(_familyFloats.Dequeue(), true);
            }
        }

        // 칸 끝 가족 카드를 띄워요. 굴린 결과를 먼저 저장해요 (S3 ③).
        private void ShowFamilyCards()
        {
            if (FamilyCardsWaiting)
            {
                SaveLifeIfAllowed();
                ShowFamilyCardIfDue();
            }
        }

        // 남은 가족 카드 하나를 마을 위에 띄우고 true예요: 연애 → 청혼 → 결혼(신혼집) → 아기 계획 → 아기 소식 → 육아휴직
        // → 좁아진 집 차례예요. 마을이 안 보이거나 다른 팝업(돈 소식 카드 등)이 떠 있으면 덮지 않고 false이고, 이어 하기·
        // 매 프레임(Update)·돌아올 때(RunOfflineSince)가 다시 불러요 (이사 카드와 같아요).
        private bool ShowFamilyCardIfDue()
        {
            if (!FamilyCardsWaiting || !_grade.gameObject.activeSelf || CardOpen())
            {
                return false;
            }

            ShowCard(LoveCardsWaiting ? NextLoveCard() : FamilyCardDue ? ProposalCard()
                : WeddingCardDue ? WeddingCard() : PlanCardDue ? PlanCard(CloseWorkCard)
                : BirthCardDue ? BirthCard() : LeaveCardDue ? LeaveCard() : CrowdedHomeCard());
            _familyCardOpen = true;

            return true;
        }

        private WorkCardData ProposalCard() => FamilyPresenter.ProposalCard(_finance.Family.Office,
            () => Guarded(OnMarry), () => Guarded(OnPostpone),
            () => Guarded(() => AskUnmarried(() => ShowCard(ProposalCard()))), _partner.Name);

        private WorkCardData WeddingCard() => FamilyPresenter.WeddingCard(_finance.Family.Spouse,
            _finance.CanHoneymoonMove, () => Guarded(OnHoneymoonMove), () => Guarded(OnStayHome), WeddingPicture());

        // [결혼하기]: 결혼하고 결혼 카드로 바꿔요. 신혼 이사를 할 수 있으면 장부에 결혼 카드가 남아 저장되므로, 고르기 전에
        // 꺼져도 켤 때 결혼 카드부터 다시 떠요 (결정 476).
        private void OnMarry()
        {
            _finance.Marry(ShopOwner ? null : _work, _familyRandom); // 사직하고 가게를 하면 가게 주인이에요
            _partner.Wed();
            ShowFamilyAtHome();
            if (CanSaveLife) // 받은 기록을 못 남기면 코인도 주지 않아요 (게시판 30)
            {
                PayCoins(_coins.ForMoment(CoinMoment.Married), "결혼");
            }

            SaveLifeIfAllowed();
            ShowCard(WeddingCard());
        }

        private void OnHoneymoonMove()
        {
            _finance.HoneymoonMove();
            CloseWorkCard();
        }

        // [지금 집에 살기]·[확인]: 결혼 카드를 끝내요 (결정 476).
        private void OnStayHome()
        {
            _finance.Family.SetHoneymoonDue(false);
            CloseWorkCard();
        }

        // [아직은]: 카드를 닫아요. 다음 해 마지막 칸 끝에 다시 굴려요 (결정 469).
        private void OnPostpone()
        {
            _finance.Postpone();
            CloseWorkCard();
        }

        // [비혼으로 살기]는 확인 카드를 먼저 띄워요. [취소]는 온 카드(청혼 카드나 [가족] 메뉴)로 돌아가요. 확인 카드는 저장하지
        // 않아요: 청혼 카드에서 왔으면 ProposalDue가 남아 있어 켤 때 청혼 카드부터예요 (결정 478).
        private void AskUnmarried(Action back)
        {
            ShowCard(FamilyPresenter.UnmarriedConfirm(() => Guarded(OnStayUnmarried), () => Guarded(back)));
        }

        // 확인 카드의 [비혼으로 살기]: 청혼 카드와 [가족] 메뉴가 같이 써요 (결정 469·478).
        private void OnStayUnmarried()
        {
            _finance.StayUnmarried(_work);
            _partner.Clear();
            ShowFamilyAtHome();
            CloseWorkCard();
        }

        // [메뉴]의 [가족]: 지금 관계와 두 쪽 보상, 미혼·연애 중이면 [비혼으로 살기], 자녀·부모급여·남은 육아 칸이에요
        // (화면 명세 11-6).
        private void OpenFamilyMenu()
        {
            SyncPartner();
            Action propose = CanPropose ? () => Guarded(OnProposeMenu) : (Action)null;
            Action plan = _finance.Family.CanHaveChild(_session.Age)
                ? () => Guarded(ShowPlanFromMenu) : (Action)null;
            ShowOpened(FamilyPresenter.FamilyMenu(_finance.Family, _session.Age,
                () => Guarded(() => AskUnmarried(OpenFamilyMenu)), () => Guarded(CloseWorkCard),
                _session.SlotsDone, _work?.ParentalSlotsLeft ?? 0, HasPartner ? _partner.Name : null, propose, plan));
        }

        // [가족]에서 연 아기 계획은 띄운 채 앱을 내리면 접고 진행해요 (E-08).
        private void ShowPlanFromMenu()
        {
            ShowCard(PlanCard(OpenFamilyMenu));
            _familyCardOpen = true;
        }

        private WorkCardData BirthCard() => FamilyPresenter.BirthCard(() => Guarded(ShowNameCard),
            () => Guarded(OnBirthDeclined), _finance.Family.Children.Count, BirthPicture());

        // [아이를 맞이하기]·[다시 뽑기]: 이름 세 개를 뽑아 이름 카드를 띄워요. 이름 카드는 저장하지 않아요: 켤 때는 BirthDue로
        // 아기 소식 카드부터예요 (결정 473).
        private void ShowNameCard()
        {
            ShowCard(FamilyPresenter.NameCard(ChildNames.Pick(_familyRandom, NameChoices, TakenNames()),
                _finance.Family.PendingSex, name => Guarded(() => OnNamePicked(name)), () => Guarded(ShowNameCard)));
        }

        private const int NameChoices = 3;

        // 이름을 골랐어요: 아이를 맞이하고 첫만남이용권을 돈 칩에 띄워요. 회사에 다니면(사직을 앞두지 않았으면) 육아휴직 카드를
        // 남기고 저장한 뒤 띄워요. 회사가 없으면 휴직 카드는 건너뛰어요 (결정 437, F21 ①②).
        private void OnNamePicked(string name)
        {
            SoundPlayer.Play(SfxId.Baby);
            _familyFloats.Enqueue("첫만남이용권 " + UiText.PayFloat(_finance.AcceptBirth(name)));
            ShowFamilyAtHome();
            if (!CanTakeLeave)
            {
                CloseWorkCard();
                return;
            }

            _finance.Family.SetLeaveDue(true);
            SaveLifeIfAllowed();
            ShowCard(LeaveCard());
        }

        // 육아휴직을 쓸 수 있는지: 일하는 중이고 정년·휴직 중이 아니에요. 사직서를 냈어도 결산 전에 거둘 수 있어 카드를
        // 띄워요: 사직하면 결산에서 휴직이 사라져요 (F21 ③).
        private bool CanTakeLeave => Employed != null && !_work.IsRetired && !_work.OnParentalLeave;

        // [지금은 아니에요]: 아기 소식 카드를 닫아요. 다음 해 마지막 칸 끝에 다시 굴려요.
        private void OnBirthDeclined()
        {
            _finance.DeclineBirth();
            CloseWorkCard();
        }

        // 휴직은 다음 칸부터예요. 입원이 잡혀 있으면 입원 칸 다음부터라 버튼 달 수도 그 칸부터 셈해요 (결정 486).
        private WorkCardData LeaveCard()
        {
            int start = (_session.SlotsDone + (_session.HospitalPending ? 1 : 0)) % GameCalendar.SlotsPerYear;
            return FamilyPresenter.LeaveCard(_work.MonthlyPay, start, option => Guarded(() => OnLeavePicked(option)));
        }

        // [쓰지 않기][4개월][6개월][1년](결정 486): 다음 칸부터 육아 칸 0·1·2·4칸이에요. 카드를 끝내고 저장해요 (결정 472).
        private void OnLeavePicked(int option)
        {
            _work.StartParentalLeave(ParentalLeave.Slots(option));
            _finance.Family.SetLeaveDue(false);
            CloseWorkCard();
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
