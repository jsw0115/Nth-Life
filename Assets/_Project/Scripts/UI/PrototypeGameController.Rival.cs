using System.Collections.Generic;
using NthLife.Core;
using NthLife.Gauges;
using NthLife.Life;

namespace NthLife.UI
{
    /// <summary>
    /// 소꿉친구 라이벌의 카드예요 (구현계획_라이벌장면, 결정 514~518): 고1 입학 소개와 고3 모의고사. 모의고사 앞에는
    /// 내기를 고르고, 이기면 멘탈이 올라요 (게시판 3-1-6, 결정 628).
    /// </summary>
    public sealed partial class PrototypeGameController
    {
        private IReadOnlyList<string> _rivalNames = ChildNames.All; // 흐름 테스트는 비워서 라이벌 없이 돌려요
        private IRandom _rivalRandom; // 기존 무작위 순서가 바뀌지 않게 따로 써요
        private bool _rivalBet; // 내기를 받았는지. 두 카드가 이어지고, 끄면 내기부터 다시 골라서 저장하지 않아요

        // 수능을 한 번도 안 본 고교 판에서만이에요. 재수 뒤 진로 성향 고르기도 PickTrack이라 재수 횟수도 봐요.
        // 저장 안내는 새 판 첫 칸만 피해요 (NextSlot 뒤에 떠요). 이어 하기에서 못 띄운 안내가 남아도 다음 칸은 막지 않아요.
        private bool RivalCardDue => _rival.Known && !_session.DroppedOut // 자퇴생은 모의고사를 안 봐요 (구현계획_고교자퇴 R1)
            && _admissionSession.Phase == AdmissionPhase.PickTrack
            && _admissionSession.Exam == null && _admissionSession.RetakeCount == 0
            && (_saveNotice.Length == 0 || _session.SlotsDone > 0)
            && (_rival.Seen == 0 || (_rival.Seen == 1 && _session.SlotsDone >= RivalRules.MockSlots));

        // 고3 모의고사의 내 점수예요. 진로 성향을 고르기 전이라 언어와 수리·과학의 평균(반올림)이에요.
        private int RivalMyScore => SuneungSystem.Estimate(
            (_session.Gauges.Get(GaugeType.Language) + _session.Gauges.Get(GaugeType.MathScience) + 1) / 2);

        private bool ShowRivalStep()
        {
            if (!RivalCardDue)
            {
                return false;
            }

            SaveLifeIfAllowed(); // 카드를 띄운 채 꺼도 다시 뜨게, 본 것으로 적기 전의 판을 저장해요
            _rivalBet = false;
            if (_rival.Seen == 0)
            {
                ShowRivalCard(IntroCard());
            }
            else if (_session.EnrolledSchoolId == AdmissionSession.VocationalSchoolId)
            {
                ShowRivalCard(RivalPresenter.Practice(_rival));
            }
            else
            {
                ShowCard(RivalPresenter.Bet(_rival, () => Guarded(() => OnRivalBet(true)),
                    () => Guarded(() => OnRivalBet(false))));
            }

            return true;
        }

        private void OnRivalBet(bool accept)
        {
            _workCard.Hide();
            _rivalBet = accept;
            ShowRivalCard(RivalPresenter.Mock(_rival, RivalMyScore, accept));
        }

        private void ShowRivalCard(FamilyPopupData card)
        {
            _familyEvent.Bind(card);
            _afterPopup = OnRivalConfirmed;
            _familyEvent.Show();
        }

        // 소개 카드에는 친구의 얼굴을 붙여요 (게시판 18).
        private FamilyPopupData IntroCard()
        {
            FamilyPopupData card = RivalPresenter.Intro(_rival);
            card.Face = RivalPresenter.Face(_assets.Parts, _rival);
            return card;
        }

        private void OnRivalConfirmed()
        {
            if (_rivalBet && RivalMyScore > _rival.MockScore)
            {
                WorkRules.AddSurvival(_session, GaugeType.Mental, RivalRules.BetMental);
            }

            _rivalBet = false;
            _rival.Seen++;
            SaveLifeIfAllowed();
            NextSlot();
        }
    }
}
