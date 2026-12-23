using System.Collections.Generic;
using NthLife.Core;
using NthLife.Gauges;
using NthLife.Life;

namespace NthLife.UI
{
    /// <summary>
    /// 소꿉친구 라이벌의 카드 두 장이에요 (구현계획_라이벌장면, 결정 514~518): 고1 입학 소개와 고3 모의고사. 효과는 없어요.
    /// </summary>
    public sealed partial class PrototypeGameController
    {
        private IReadOnlyList<string> _rivalNames = ChildNames.All; // 흐름 테스트는 비워서 라이벌 없이 돌려요
        private IRandom _rivalRandom; // 기존 무작위 순서가 바뀌지 않게 따로 써요

        // 수능을 한 번도 안 본 고교 판에서만이에요. 재수 뒤 진로 성향 고르기도 PickTrack이라 재수 횟수도 봐요.
        // 저장 안내는 새 판 첫 칸만 피해요 (NextSlot 뒤에 떠요). 이어 하기에서 못 띄운 안내가 남아도 다음 칸은 막지 않아요.
        private bool RivalCardDue => _rival.Known && _admissionSession.Phase == AdmissionPhase.PickTrack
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
            _familyEvent.Bind(_rival.Seen == 0 ? IntroCard() : RivalPresenter.Mock(_rival, RivalMyScore));
            _afterPopup = OnRivalConfirmed;
            _familyEvent.Show();
            return true;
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
            _rival.Seen++;
            SaveLifeIfAllowed();
            NextSlot();
        }
    }
}
