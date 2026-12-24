using System;
using System.Collections.Generic;
using System.Linq;
using NthLife.Characters;
using NthLife.Gauges;
using NthLife.Life;
using UnityEngine;

namespace NthLife.UI
{
    /// <summary>
    /// 엔딩 카드·은퇴·노후를 게임 흐름에 이어요 (구현계획_엔딩대물림 Task 5, 결정 439·440·494). 엔딩은 다음 칸을 시작하기
    /// 전에 판정하고, 카드에 답해야 장부에 적어서 뜬 채 꺼지면 켤 때 다시 떠요 (G3·G4). 은퇴한 판은 날이 흐르지 않고
    /// 노후 카드로 5년씩 가요.
    /// </summary>
    public sealed partial class PrototypeGameController
    {
        private RetireActivity[] _picks; // 노후 카드에서 고른 세 칸 (저장하지 않아요)
        private bool _endedByCard; // [여기서 끝내기]로 끝낸 판
        private int _bundleEnd; // 대출 카드로 멈춘 묶음의 끝 나이예요. 0이면 새 묶음이에요 (day_flow.bundle_end, C9)

        private bool Retired => (_work != null && _work.IsRetired) || ShopRetired;

        // 끝난 판(100세·두 번째 0·빚)은 묻지 않고 정산에서 적어요 (RecordFinalEndings).
        private bool LifeOver => Retired
            && (_session.Age >= RetirementRules.EndAge || _session.ZeroLimitReached || _session.IsEarlyEnded);

        private bool EndingDue => _finance != null && !LifeOver && _endings.NewlyMet(Facts()).Count > 0;

        private void ClearEnding()
        {
            _endings = new EndingLedger(); // 앞 인생의 엔딩은 따라오지 않아요
            _picks = new[] { RetireActivity.HealthCare, RetireActivity.Hobby, RetireActivity.HomeRest };
            _endedByCard = false;
            _bundleEnd = 0;
        }

        // 지금의 엔딩 판정 값이에요. 정년퇴직은 예약·취준 해·대표가 아닌 정년 은퇴에 그 회사 10년이어야 해요 (G6, 결정 491·507).
        private EndingFacts Facts() => _work != null && !ShopOwner
            ? Facts(_work.Career, _work.Track, _work.Level,
                _work.IsRetired && !_work.Resigned && !_work.RetirePending && !_work.IsCeo && _work.FullTenure)
            : Facts(Career.Shop, default, _shop.State == ShopState.Left ? 0 : _shop.Books.Stage + 1, false);

        private EndingFacts Facts(Career career, WorkTrack track, int level, bool fullTenure) => new EndingFacts(
            career, track, level, _session.Age, _finance.NetWorth(Owed),
            _finance.Market.RealizedGain + _finance.Market.UnrealizedGain, fullTenure);

        // 직장·취업 화면보다 먼저 보는 화면이에요: 엔딩 카드 → 노후. 재직 중이든 취준 해든 같아요 (G3·G5). 결산을 기다리는
        // 중이면 결산이 먼저예요 (결정 506).
        private bool ShowLifeStep()
        {
            if (ShopOwner)
            {
                return ShowShopStep();
            }

            RetireAfterPrepYear();
            WorkStep step = WorkFlow.BeforeSlot(_work, EndingDue);
            bool due = step == WorkStep.Ending || step == WorkStep.OldAge;
            if (due)
            {
                ShowWork(step);
            }

            return due;
        }

        // 사직한 사람의 취준 해가 끝나(지원 시즌 앞) 은퇴할 차례인지예요. 꺼 둔 진행이 멈춘 곳의 이름도 이것을 봐요.
        // 가게를 여는 해는 정년 나이로는 은퇴하지 않고(결정 673, R4), 예약한 은퇴만 지켜요 (결정 439).
        private bool RetireAfterPrepDue
        {
            get
            {
                if (_work == null || !_work.RetireDue)
                {
                    return false;
                }

                JobStep step = JobFlow.BeforeSlot(_job);
                return step == JobStep.OpenSeason || (step == JobStep.ShopPick && _work.RetirePending);
            }
        }

        // 사직한 사람의 취준 해가 끝났으면 예약·정년 나이를 보고 은퇴해요 (결정 491).
        private void RetireAfterPrepYear()
        {
            if (RetireAfterPrepDue)
            {
                if (_work.RetireIfDue())
                {
                    SettleCrisisNow();
                }

                RefreshMoneyChip(); // 취준 해에 칩이 꺼져 있었다면 은퇴로 켜져요 (MoneyOpen)
                SaveLifeIfAllowed();
            }
        }

        private void ShowEnding()
        {
            ShowOnly(_grade);
            if (ShowNewsBeforeEnding())
            {
                return;
            }

            IReadOnlyList<EndingKind> kinds = _endings.NewlyMet(Facts());
            // 가게는 은퇴가 없어요 (결정 673)
            bool fire = kinds.Contains(EndingKind.Fire) && !ShopOwner && _work != null && !_work.IsRetired;
            ShowCard(EndingPresenter.Card(kinds, fire, () => Guarded(() => OnStopHere(kinds)),
                () => Guarded(() => OnEndingAnswered(kinds)), () => Guarded(() => OnRetireFromCard(kinds))));
        }

        // 칸의 마지막 날 추첨처럼 칸 사이에 남은 돈 소식은 엔딩 카드보다 먼저 띄워요 (G3). 닫으면 CloseNewsCard가
        // NextSlot으로 다시 와요.
        private bool ShowNewsBeforeEnding()
        {
            WorkCardData news = NewsCard(_finance.TakeNews());
            if (news == null)
            {
                return false;
            }

            RefreshHud();
            ShowCard(news);
            return true;
        }

        private void OnStopHere(IReadOnlyList<EndingKind> kinds)
        {
            _endings.Record(kinds);
            _endedByCard = true;
            ShowFinal();
        }

        // [은퇴하고 노후로]: 그해 결산(사직했으면 취준 해 끝)에 은퇴해요 (결정 439).
        private void OnRetireFromCard(IReadOnlyList<EndingKind> kinds)
        {
            _work.ReserveRetirement();
            OnEndingAnswered(kinds);
        }

        // [더 살아 보기]·[계속 일하기]·[은퇴하고 노후로]: 끝내지 않고 이어 가면 업적 ACH-18이에요 (결정 504).
        private void OnEndingAnswered(IReadOnlyList<EndingKind> kinds)
        {
            GrantAll(new[] { AchievementTable.EnjoyRetirement });
            _endings.Record(kinds);
            CloseWorkCard(); // 적은 장부를 저장해요
            NextSlot();
        }

        // 노후 카드예요. 100세가 됐거나 두 번째 0이면 마무리 화면이에요 (G7·G9). 돈 세션이 없는 예전 직장 세이브는 노후를
        // 보낼 수 없어서 전처럼 마무리예요.
        private void ShowOldAge()
        {
            RetirementSession retirement = _finance == null ? null : NewRetirement();
            if (retirement == null || retirement.Over)
            {
                ShowFinal();
                return;
            }

            ShowOnly(_grade);
            _grade.SetStatus(string.Empty);
            _grade.Map.Teleport(Place.Home); // 은퇴한 뒤에 [회사]가 지금 장소로 남지 않게 (게시판 76)
            _grade.Map.SetNext(null);
            _grade.Map.SetHint(string.Empty, false);
            RefreshHud();
            ShowCard(OldAgeCard(retirement));
        }

        // 노후에는 마을 글자가 안 떠서 소식을 카드에 붙여요. 다시 그려도 남게 묶음을 보낼 때 지워요 (결정 521).
        private WorkCardData OldAgeCard(RetirementSession retirement)
        {
            WorkCardData card = EndingPresenter.OldAge(retirement, _picks, _session, FirstOldAgeCard,
                slot => Guarded(() => OnPickCycled(slot)), () => Guarded(() => OnBundlePassed(false)),
                () => Guarded(ShowSpending), () => Guarded(OpenMoneyFromOldAge), () => Guarded(OpenMenu), _bundleEnd);
            _oldAgeNews = PendingNews();
            EndingPresenter.AddNews(card, _oldAgeNews);
            return card;
        }

        // 생활비 단계를 골라요. 고르면 바로 저장하고 노후 카드로 돌아가요 (게시판 77).
        private void ShowSpending() => ShowCard(EndingPresenter.Spending(NewRetirement(), _picks, InDebt,
            level => Guarded(() => OnSpendingChosen(level)), () => Guarded(ShowOldAge), StudentLoan > 0));

        private void OnSpendingChosen(int level)
        {
            _finance.SetSpending(level);
            SaveLifeIfAllowed();
            ShowOldAge();
        }

        // 은퇴 뒤의 칸은 선택 기록이 없어서, 마지막 기록이 바로 앞 칸이면 아직 한 묶음도 안 보냈어요 (G10).
        private bool FirstOldAgeCard => _session.History.Count > 0
            && _session.History[_session.History.Count - 1].SlotIndex == _session.SlotsDone - 1;

        // 노후 세션은 가진 상태가 없어서 쓸 때마다 만들어요. 은퇴 월급이 없는 예전 세이브는 지금 월급이에요.
        private RetirementSession NewRetirement() => new RetirementSession(_session, _finance,
            RetiredPay, _session.FindChoice(WorkSession.RestId),
            _familyRandom);

        private int RetiredPay => ShopRetired ? _shop.LastPay : _work.LastPay > 0 ? _work.LastPay : _work.MonthlyPay;

        // 칸 버튼은 고를 수 있는 다음 일로 바꿔요. 손주는 열렸을 때만이에요.
        private void OnPickCycled(int slot)
        {
            RetirementSession retirement = NewRetirement();
            int count = Enum.GetValues(typeof(RetireActivity)).Length;
            do
            {
                _picks[slot] = (RetireActivity)(((int)_picks[slot] + 1) % count);
            }
            while (!retirement.CanPick(_picks[slot]));

            ShowOldAge();
        }

        // [5년 보내기]: 바로 계산하고 결과 카드를 띄워요 (결정 488). 자녀 결혼을 굴린 결과라 바로 저장해요. 돈이 모자랄 칸
        // 앞에서 멈췄으면 그때까지의 결과 뒤에 대출 카드예요(한 칸도 안 지났고 입원도 없으면 바로 대출 카드, 결정 535). 묶음 도중에는
        // NextSlot을 거치지 않아서 다른 카드가 끼지 않아요.
        private void OnBundlePassed(bool afterLoan)
        {
            ClearOldAgeNews();
            int slots = _session.SlotsDone;
            BundleReport report = PassBundle(NewRetirement(), afterLoan);
            LoanOffer offer = report.LoanOffer;
            _bundleEnd = offer != null ? report.EndAge : 0;
            RefreshTown(); // 지난 해의 코인 (결정 300·359)
            SaveLifeIfAllowed();
            Action next = offer == null ? (Action)(() => ShowStory(report)) : () => ShowShortCard(offer);
            if (offer != null && _session.SlotsDone == slots && !report.Hospital)
            {
                next();
                return;
            }

            ShowCard(EndingPresenter.Result(report, () => Guarded(next), HobbyPicture()));
        }

        // 멈춘 칸을 다시 묻지 않는 것은 [대출 받기] 바로 뒤뿐이에요. 다시 켜서 멈춘 묶음을 이어 가면 첫 칸부터 물어요 (C9).
        private BundleReport PassBundle(RetirementSession retirement, bool afterLoan) => afterLoan
            ? retirement.Resume(_picks, _bundleEnd)
            : _bundleEnd > 0 ? retirement.Pass(_picks, _bundleEnd) : retirement.Pass(_picks);

        // 돈이 모자라면 어른 자녀가 한 번 먼저 도와줘요. 자녀가 없거나 이미 도와줬으면 대출 카드예요 (게시판 77).
        private void ShowShortCard(LoanOffer offer)
        {
            Child helper = NewRetirement().Helper;
            if (helper == null)
            {
                ShowLoanCard(offer);
                return;
            }

            ShowCard(EndingPresenter.ChildHelp(helper.Name, () => Guarded(OnChildHelped)));
        }

        // 받은 돈으로 멈춘 칸부터 다시 봐요. 그래도 모자라면 바로 대출 카드예요.
        private void OnChildHelped()
        {
            _finance.TakeChildHelp();
            OnBundlePassed(false);
        }

        private void ShowLoanCard(LoanOffer offer) => ShowCard(EndingPresenter.LoanCard(offer,
            () => Guarded(() => OnLoanTaken(offer)), () => Guarded(OnLoanDeclined)));

        // [대출 받기]: 빌린 돈으로 남은 해를 이어서 계산해요. 또 모자라면 다시 멈춰요.
        private void OnLoanTaken(LoanOffer offer)
        {
            _finance.BorrowLiving(offer.Amount);
            OnBundlePassed(true);
        }

        // [여기서 끝내기]: 생활비를 못 내서 그 자리에서 끝나요. 조기 종료 팝업 없이 마무리 화면이에요 (결정 533).
        private void OnLoanDeclined()
        {
            _bundleEnd = 0;
            _session.EndByDebt();
            ShowFinal();
        }

        // 끝까지 보낸 묶음이면 결과 카드 뒤에 이야기 한 장이에요. 100세도 마무리 앞에 봐요. 두 번째 0이나 빚으로 끝난 판은 바로
        // 마무리예요. 카드가 뜬 채 꺼지면 결과 카드처럼 다시 안 떠요 (게시판 76).
        private void ShowStory(BundleReport report)
        {
            OldAgeStory story = report.SecondZero || report.DebtEnd ? null
                : OldAgeStories.Pick(report.EndAge, new OldAgeFacts(_finance.Family, _rival.Name, _session.SlotsDone));
            if (story == null)
            {
                OnBundleClosed();
                return;
            }

            ShowCard(EndingPresenter.Story(story, (type, gain) => Guarded(() => OnStoryChosen(type, gain))));
        }

        private void OnStoryChosen(GaugeType type, int gain)
        {
            _session.AddGauge(type, gain);
            OnBundleClosed();
        }

        // 결산 뒤예요: 은퇴한 해면 노후로 가기 전에 송별회 카드를 한 번 띄워요. 100세에 끝난 판은 바로 마무리예요 (게시판 76).
        private void ShowFarewellOrNext(YearEndReport report)
        {
            if (!report.Retired || LifeOver)
            {
                NextAfterYearEnd();
                return;
            }

            ShowCard(EndingPresenter.Farewell(_work.TotalYears, _work.RankName, report.Juniors,
                () => Guarded(OnFarewellClosed), FarewellPicture(report.Juniors)));
        }

        // 꽃다발 옆에 나와 후배 셋까지 서요 (게시판 76).
        private Texture2D FarewellPicture(IReadOnlyList<string> juniors) => CardPictures.Group("송별회",
            new[] { _grade.Map.Look }.Concat(juniors.Take(3)
                .Select((name, i) => Look(name, i % 2 == 0 ? "female" : "male", "worker"))), "flowers");

        // 취미를 고른 노후 묶음이면 결과 카드에 직장에서 연 취미(악기·독서)를, 없으면 여행을 보여 줘요 (게시판 76).
        private Texture2D HobbyPicture()
        {
            if (!_picks.Contains(RetireActivity.Hobby))
            {
                return null;
            }

            string hobby = _work == null ? "suitcase"
                : _work.Hobbies.Contains(WorkSession.HobbyInstrumentId) ? "guitar"
                : _work.Hobbies.Contains(WorkSession.HobbyReadingId) ? "book" : "suitcase";
            return CardPictures.Group("취미", new[] { _grade.Map.Look }, hobby);
        }

        private void OnFarewellClosed()
        {
            CloseWorkCard();
            NextAfterYearEnd();
        }

        private void OnBundleClosed()
        {
            CloseWorkCard();
            NextSlot();
        }

        private void OpenMoneyFromOldAge()
        {
            _workCard.Hide();
            OpenMoneyMenu(_moneyTab);
        }

        // 카드를 접고 핸드폰을 열어요. 카드의 어두운 배경이 핸드폰 버튼을 가려요.
        private void OpenPhoneFromOldAge()
        {
            _workCard.Hide();
            ShowPhone(PhoneApp.Home);
        }

        // [돈]·[메뉴]·옷장·업적·핸드폰을 닫아 노후에 아무 팝업도 없으면 노후 화면을 다시 띄워요 (결정 496). Update가 불러요.
        private void ReturnToOldAge()
        {
            if (Retired && LifeStarted && _grade.gameObject.activeSelf && !PopupOpen() && !PhoneOpen)
            {
                NextSlot();
            }
        }

        // [메뉴]의 은퇴 버튼이에요: 예약했으면(파이어족 예약도) [은퇴 취소], 대표면 [은퇴하기] (결정 161·439·499).
        private CardButton RetireMenuButton()
        {
            if (_work == null || ShopOwner || !LifeStarted || _work.IsRetired)
            {
                return null;
            }

            if (_work.RetirePending)
            {
                return WorkEventPresenter.Button("은퇴 취소", () => Guarded(OnRetireCancelled));
            }

            // 이직을 알아보는 중에는 예약하지 않아요: 예약하면 회사를 바꿀 수 없어요 (결정 500).
            return _work.CanRetire && _job?.IsTransfer != true
                ? WorkEventPresenter.Button("은퇴하기", () => Guarded(AskRetire)) : null;
        }

        private void AskRetire() => ShowOpened(EndingPresenter.RetireConfirm(
            () => Guarded(OnRetireReserved), () => Guarded(OpenMenu)));

        private void OnRetireReserved()
        {
            _work.ReserveRetirement();
            CloseWorkCard();
        }

        private void OnRetireCancelled()
        {
            _work.CancelRetirement();
            SaveLifeIfAllowed();
            OpenMenu();
        }

        // 노후에서 끝난 판(100세·두 번째 0)은 카드 없이 남은 엔딩을 적어요 (G12). 100세면 행복한 노후도 봐요 (두 번째 0은 빼요).
        private void RecordFinalEndings()
        {
            if (!Retired || _finance == null)
            {
                return;
            }

            _endings.Record(_endings.NewlyMet(Facts()));
            GaugeSet gauges = _session.Gauges;
            if (!_session.ZeroLimitReached && EndingRules.IsHappyOld(
                _session.Age, gauges.Get(GaugeType.Health), gauges.Get(GaugeType.Mental), InDebt))
            {
                _endings.Record(new[] { EndingKind.HappyOld });
            }
        }

        // 은퇴했거나 [여기서 끝내기]로 끝난 판의 머리글과 제목이에요. 조기 종료한 판은 그대로예요.
        private void MarkEnding(FinalScreenData summary)
        {
            RecordFinalEndings();
            if (_session.IsEarlyEnded || !(Retired || _endedByCard))
            {
                return;
            }

            EndingKind? best = _endings.Best();
            summary.Headline = "인생 마무리";
            summary.Title = best.HasValue ? UiText.EndingName(best.Value) : $"{_session.Age}세 인생";
        }
    }
}
