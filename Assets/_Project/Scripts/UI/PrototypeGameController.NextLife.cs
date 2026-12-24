using System;
using System.Collections.Generic;
using NthLife.Characters;
using NthLife.DataModels;
using NthLife.Gauges;
using NthLife.Life;

namespace NthLife.UI
{
    /// <summary>
    /// 인생 정산·앨범·다음 인생 카드를 게임 흐름에 이어요 (구현계획_엔딩대물림 Task 8, 결정 21·25·442·443·487·509·510).
    /// 마무리 화면을 띄우기 전에 정산을 저장하고, [다음 인생]에서 고른 것은 학교를 골라 인생이 시작될 때 확정해요.
    /// </summary>
    public sealed partial class PrototypeGameController
    {
        private NextLife _next; // [다음 인생] 카드에서 고르는 중인 값이에요. 태어나면 비워요.
        private string _nextGender; // 이어받을 자녀가 없을 때 고른 성별이에요
        private string _name = string.Empty; // 이어받은 자녀의 이름이에요. 없으면 정산 때 지어요 (결정 509)

        // 정산 → 판 비우기 → 엔딩 코인 → 업적 → 저장 한 번이에요. 이미 정산했거나 세이브가 없으면 판만 비워요.
        // 엔딩 코인을 돌려줘요.
        private int SettleLife(FinalScreenData summary, long playSeconds)
        {
            AccountData account = _saves?.Data?.account;
            if (account == null || account.legacy.pending)
            {
                ClearSavedLife();
                SaveAccount();
                return 0;
            }

            SettlementResult result = Settlement.Apply(account, SettlementFacts(playSeconds));
            summary.Record = UiText.SettlementLines(result);
            ClearSavedLife();
            int bonus = _coins.ForEnding();
            _closet.Earn(bonus);
            Grant(AchievementJudge.LifeEnd(account.badges, _session.Age));
            AppendNews(summary);
            SaveAccount();
            return bonus;
        }

        // 고교에서 끝난 판·입사한 적 없는 판·돈 세션이 없는 예전 세이브도 정산해요 (직장·돈·대학 세션이 없을 수 있어요).
        private SettlementInput SettlementFacts(long playSeconds)
        {
            IReadOnlyList<Child> children = _finance?.Family.Children ?? (IReadOnlyList<Child>)Array.Empty<Child>();
            return new SettlementInput
            {
                Filled = _endings.Filled, Age = _session.Age, Health = _session.Gauges.Get(GaugeType.Health),
                Mental = _session.Gauges.Get(GaugeType.Mental), EarlyEnded = _session.IsEarlyEnded,
                SecondZero = _session.ZeroLimitReached, Retired = Retired, StartTier = _session.WealthTier,
                InDebt = InDebt,
                NetWorth = FinalNetWorth(), Children = children, PlaySeconds = playSeconds,
                Name = _name.Length > 0 ? _name : ChildNames.Pick(_random, 1)[0],
                Rank = !ShopOwner && _work != null ? _work.RankName
                    : _shop?.Books != null ? ShopPresenter.StageName(_shop.Books) : string.Empty,
                Family = FamilyText(),
            };
        }

        // 지금 가족 글자예요 (마무리 화면과 앨범이 같이 써요). 직장 전이라 돈 세션이 없으면 대학의 연애로 봐요.
        private string FamilyText()
        {
            Relation before = _university != null && _university.Dating ? Relation.Dating : Relation.Single;
            FamilyLedger family = _finance?.Family;
            return UiText.AlbumFamily(family?.Relation ?? before, family?.Children.Count ?? 0);
        }

        private long StudentLoan => (_work?.Loan ?? _university?.Loan)?.Balance ?? 0;

        // 남은 빚은 어떤 것이든 행복한 노후를 막아요. 돈 세션이 없는 판의 학자금도요 (게시판 77).
        private bool InDebt => Owed > 0 || (_finance != null && _finance.HasDebt);

        // 순자산이에요. 돈 세션이 없으면 가진 돈에서 학자금을 빼요. 0 아래는 정산이 0으로 봐요.
        private long FinalNetWorth() =>
            _finance != null ? _finance.NetWorth(Owed) : _session.Money - Owed;

        private void OpenNextLife()
        {
            AccountData account = _saves.Data.account;
            _next = new NextLife(account.legacy, account.rebirth_stones);
            _nextGender = "female";
            ReturnToNextLifeCard();
        }

        private void ReturnToNextLifeCard()
        {
            ShowOnly(_workCard);
            ShowNextLifeCard();
        }

        private void ShowNextLifeCard()
        {
            AccountData account = _saves.Data.account;
            Action album = account.life_album.Count > 0 ? () => Guarded(() => ShowAlbum(0)) : (Action)null;
            ShowCard(EndingPresenter.NextLifeCard(_next, account.legacy.tier, _nextGender,
                () => Guarded(OnWhoCycled), () => Guarded(OnHouseCycled), () => Guarded(ShowTalentCard),
                () => Guarded(OnBorn), album));
        }

        // 자녀가 있으면 다음 자녀, 없으면 다른 성별이에요.
        private void OnWhoCycled()
        {
            List<HeirData> children = _saves.Data.account.legacy.children;
            if (children.Count > 0)
            {
                _next.PickHeir((children.IndexOf(_next.Heir) + 1) % children.Count);
            }
            else
            {
                _nextGender = _nextGender == "female" ? "male" : "female";
            }

            ShowNextLifeCard();
        }

        // 환생석으로 갈 수 있는 다음 집이에요. 유산 단계는 무료라 늘 돌아올 수 있어요.
        private void OnHouseCycled()
        {
            int count = LegacyRules.TierCost.Length;
            for (int step = 1; step < count; step++)
            {
                if (_next.PickTier((_next.Tier + step) % count))
                {
                    break;
                }
            }

            ShowNextLifeCard();
        }

        private void ShowTalentCard() => ShowCard(EndingPresenter.TalentCard(_next,
            type => Guarded(() => OnTalentToggled(type)), () => Guarded(ShowNextLifeCard)));

        private void OnTalentToggled(GaugeType type)
        {
            _next.ToggleTalent(type);
            ShowTalentCard();
        }

        // 자녀를 이어받으면 "○○ 태어남" 카드를 한 장 보여 줘요 (결정 487).
        private void OnBorn()
        {
            if (_next.Heir == null)
            {
                PickName(_nextGender, ShowNextSchoolPick, ReturnToNextLifeCard); // 자녀가 아니면 이름을 골라요 (게시판 18)
                return;
            }

            _pendingName = string.Empty;
            _pendingPartner = string.Empty; // 자녀를 이어받으면 다른 성별이에요

            ShowCard(EndingPresenter.Born(_next.Heir.name, () => Guarded(ShowNextSchoolPick)));
        }

        // 다음 인생의 학교 고르기에만 [돌아가기]가 있어요. _next는 태어날 때까지 남아서 고른 것이 그대로예요 (결정 523).
        private void ShowNextSchoolPick() => ShowSchoolPick(
            _next.Tier, _next.Heir?.sex ?? _nextGender, () => Guarded(ReturnToNextLifeCard));

        // 인생이 시작될 때 환생석을 빼고 대기를 풀어요. 첫 칸의 저장이 새 판과 함께 써서, 그 전에 끄면 유산과 환생석이 남아요.
        private void TakeNextLife()
        {
            if (_next == null)
            {
                return;
            }

            _next.Commit(_saves.Data.account);
            _name = _next.Heir?.name ?? string.Empty;
            _next = null;
        }

        // 앨범은 마무리 화면과 [다음 인생] 카드에서 열어요 (결정 511).
        private void ShowAlbum(int page) => ShowCard(EndingPresenter.Album(_saves.Data.account.life_album, page,
            turned => Guarded(() => ShowAlbum(turned)), () => Guarded(CloseAlbum)));

        // 닫으면 연 곳이에요. _next는 [다음 인생]에서 고르는 동안에만 있고, 고른 값이 그대로 남아요.
        private void CloseAlbum()
        {
            if (_next != null)
            {
                ShowNextLifeCard();
                return;
            }

            _workCard.Hide();
        }
    }
}
