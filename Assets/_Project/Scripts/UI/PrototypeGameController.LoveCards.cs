using System;
using System.Collections.Generic;
using NthLife.Characters;
using NthLife.Core;
using NthLife.Gauges;
using NthLife.Life;
using UnityEngine;

namespace NthLife.UI
{
    /// <summary>
    /// 연애의 굴림과 카드예요 (게시판 5·3-3-1·3-3-2, 설계 13장): 만남([만나 보기]/[괜찮아요]), 헤어질 위기(다음 칸 끝에 결판),
    /// 한 해 두 번의 데이트. 대학과 직장이 같은 카드를 써요 (E-11). 남은 카드는 <see cref="Partner"/>에 저장돼요. 연애 카드는
    /// 꺼 둔 진행을 멈추지 않고, 답이 없으면 만남은 사귀고 위기는 헤어져요 (E-08). 확률과 값은 초안이에요.
    /// </summary>
    public sealed partial class PrototypeGameController
    {
        private const double HoldChance = 0.7; // 시간을 내거나 선물하면 붙잡을 확률 (게시판 3-3-2, 초안)
        private const int DateMental = 5; // 데이트에서 함께하면 멘탈 (게시판 3-3-1, 초안)

        private static readonly Dictionary<string, string> s_venueNames = new Dictionary<string, string>
        {
            { "amusement", "놀이공원" }, { "arcade", "오락실" }, { "cinema", "영화관" }, { "cafe", "카페" },
        };

        private readonly Dictionary<string, Texture2D> _partnerFaces = new Dictionary<string, Texture2D>();
        private IRandom _loveRandom; // 위기·청혼 답의 무작위예요. 세션 난수와 따로 굴려요.

        private IRandom LoveRandom => _loveRandom = _loveRandom ?? new SystemRandom(Environment.TickCount + 5);

        // 결혼하지 않고 사귀는 중이에요 (대학·직장).
        private bool DatingNow => HasPartner && (_finance == null || _finance.Family.Relation == Relation.Dating);

        private bool CrisisPending => _partner.CrisisSlot >= 0 && _session.SlotsDone > _partner.CrisisSlot;

        private bool MeetDue => DatingNow && _partner.MeetMental >= 0;

        private bool CrisisCardDue => DatingNow && _partner.CrisisSlot >= 0 && _partner.Answer == CrisisAnswer.None;

        private bool DateCardDue => DatingNow && _partner.DateDue;

        // 꺼 둔 진행이 뽑은 위기 카드를 아직 못 봤으면 결산·휴학 같은 단계 화면보다 먼저 띄워요. 닫으면 쉬는 시간 뒤에 그
        // 화면이 떠요 (93차 결정 682).
        private bool ShowUnseenCrisis()
        {
            if (!CrisisCardDue || Retired || _loop == null || !(StageStepDue() || _session.IsSchoolLifeComplete))
            {
                return false;
            }

            ShowOnly(_grade);
            if (!ShowFamilyCardIfDue())
            {
                return false;
            }

            _delay = RestSeconds;
            return true;
        }

        private bool LoveCardsWaiting => _loveNote != FamilyNote.None || MeetDue || CrisisCardDue || DateCardDue;

        // 연애를 한 번 굴려요. 막 만났으면 true예요. 이별은 위기로만 와요.
        private bool RollLove()
        {
            int before = _session.Gauges.Get(GaugeType.Mental);
            FamilyEvent university = _university.RollFamily(true, _partner.BreakupFactor);
            FamilyNote note = _finance != null && !_session.IsEarlyEnded
                ? _finance.RollFamilySlot(_familyRandom, Employed != null, true, _partner.BreakupFactor)
                : FamilyNote.None;
            if (university == FamilyEvent.MetPartner || note == FamilyNote.Met || note == FamilyNote.MetOffice)
            {
                MeetPartner(before, note == FamilyNote.MetOffice);
                return true;
            }

            if (university == FamilyEvent.Crisis || note == FamilyNote.Crisis)
            {
                _partner.StartCrisis(_session.SlotsDone);
            }

            return false;
        }

        // 만난 때·곳과 이번에 오른 멘탈을 적어요 ([괜찮아요]면 그만큼 되돌려요).
        private void MeetPartner(int mentalBefore, bool office)
        {
            int gained = Math.Max(0, _session.Gauges.Get(GaugeType.Mental) - mentalBefore);
            _partner.Meet(NewPartnerName(), _session.SlotsDone, MetPlace(office), gained);
        }

        // 만난 곳은 그 칸에 있던 장소예요 (게시판 3-3-1). 사내 연애는 회사예요.
        private string MetPlace(bool office)
        {
            if (office)
            {
                return "회사";
            }

            Place place = _loop?.Place ?? Place.Home;
            if (place == Place.Outing && _loop.Pick != null
                && s_venueNames.TryGetValue(Places.VenueOf(_loop.Pick), out string venue))
            {
                return venue;
            }

            switch (place)
            {
                case Place.School: return _finance == null ? "학교" : "거리";
                case Place.Academy: return "도서관";
                case Place.Playground: return "거리";
                default: return "동네";
            }
        }

        // 지난 칸의 위기를 결판내요. 붙잡으려 했으면 70%로 남아요.
        private void ResolveCrisis()
        {
            bool held = _partner.Answer == CrisisAnswer.Tried && LoveRandom.NextDouble() < HoldChance;
            _partner.EndCrisis();
            if (held)
            {
                _familyFloats.Enqueue(UiText.CrisisHeldText(_partner.Name));
            }
            else
            {
                BreakUpNow();
            }
        }

        // 은퇴(다음 칸이 없음)와 한 해 기간(다음 칸이 한 해 뒤) 앞에서는 남은 위기를 지금 결판내요 (게시판 3-3-2).
        // 노후에는 마을 카드·글자가 안 떠서 결판 소식을 노후 카드 소식에 붙여요.
        private void SettleCrisisNow()
        {
            if (_partner.CrisisSlot < 0 || !DatingNow)
            {
                return;
            }

            ResolveCrisis();
            ShowFamilyAtHome();
            if (Retired)
            {
                MoveFamilyNewsToOldAge();
            }
        }

        private void MoveFamilyNewsToOldAge()
        {
            if (_loveNote != FamilyNote.None)
            {
                _achievementNews.Add(UiText.FamilyNoteText(_loveNote));
                _loveNote = FamilyNote.None;
            }

            while (_familyFloats.Count > 0)
            {
                _achievementNews.Add(_familyFloats.Dequeue());
            }
        }

        private void BreakUpNow()
        {
            FamilyNote note = FamilyNote.BrokeUp;
            if (_finance != null && _finance.Family.Relation == Relation.Dating)
            {
                note = _finance.BreakUp(Employed != null && !Retired);
                if (note == FamilyNote.BrokeUpOffice)
                {
                    _work.OfficeBreakup();
                }
            }
            else if (_finance == null && _university.Dating)
            {
                _university.BreakUpPartner();
            }
            else
            {
                return;
            }

            _loveNote = note;
            _partner.BreakUp(_session.SlotsDone);
        }

        // ---- 카드 ----------------------------------------------------------------------------

        private WorkCardData NextLoveCard()
        {
            if (_loveNote != FamilyNote.None)
            {
                // [확인]해야 지워요. 꺼 둔 진행에 앞서 접힌 카드가 다시 떠야 해요.
                return FamilyPresenter.LoveCard(_loveNote, () => Guarded(OnLoveNoteClosed));
            }

            return MeetDue ? MeetCard() : CrisisCardDue ? CrisisCard() : DateCard();
        }

        private WorkCardData MeetCard() => LovePresenter.Meet(_partner.Name, _partner.Place, PartnerFace(),
            () => Guarded(OnMeetKept), () => Guarded(OnMeetDeclined));

        private void OnMeetKept()
        {
            _partner.Keep();
            OnLoveClosed();
        }

        // [괜찮아요]: 사귀지 않은 것으로 하고, 만났을 때 오른 멘탈을 되돌려요.
        private void OnMeetDeclined()
        {
            if (_finance != null)
            {
                _finance.DeclinePartner(_partner.MeetMental);
            }
            else
            {
                _university.DeclinePartner(_partner.MeetMental);
            }

            _partner.Clear();
            ShowFamilyAtHome();
            OnLoveClosed();
        }

        private WorkCardData CrisisCard() => LovePresenter.Crisis(_partner.Name, PartnerFace(),
            () => Guarded(() => OnCrisisPicked(CrisisAnswer.Tried)),
            () => Guarded(() => OnCrisisPicked(CrisisAnswer.Tried)),
            () => Guarded(() => OnCrisisPicked(CrisisAnswer.LetBe)));

        private void OnCrisisPicked(CrisisAnswer answer)
        {
            _partner.Answer = answer;
            OnLoveClosed();
        }

        private WorkCardData DateCard() => LovePresenter.Date(_partner.Name, PartnerFace(),
            () => Guarded(() => OnDatePicked(DateMood.Close)),
            () => Guarded(() => OnDatePicked(DateMood.Close)),
            () => Guarded(() => OnDatePicked(DateMood.Distant)));

        private void OnDatePicked(DateMood mood)
        {
            _partner.DateDue = false;
            _partner.Mood = mood;
            if (mood == DateMood.Close)
            {
                _session.AddGauge(GaugeType.Mental, DateMental);
            }

            OnLoveClosed();
        }

        private void OnLoveNoteClosed()
        {
            _loveNote = FamilyNote.None;
            OnLoveClosed();
        }

        private void OnLoveClosed()
        {
            CloseWorkCard();
            ShowFamilyCardIfDue();
        }

        // ---- 내가 청혼하기 (3-3-3, E-13) ------------------------------------------------------

        // 26~45세, 사귄 지 한 해, 거절당했으면 한 해 뒤, 위기·상대의 청혼이 없을 때예요.
        private bool CanPropose => _finance != null && _finance.Family.Relation == Relation.Dating
            && !_finance.Family.ProposalDue && _partner.CrisisSlot < 0
            && _session.Age >= FamilyRules.MyProposalMinAge && _session.Age <= FamilyRules.MyProposalMaxAge
            && YearSince(_partner.Since) && YearSince(_partner.RejectedSlot);

        private bool YearSince(int slot) => slot < 0 || _session.SlotsDone - slot >= GameCalendar.SlotsPerYear;

        // 장소는 분위기만이에요 (확률은 같아요).
        private void OnProposeMenu() => ShowLoveMenuCard(LovePresenter.ProposalPlace(_partner.Name, PartnerFace(),
            _ => Guarded(OnProposed), () => Guarded(OpenFamilyMenu)));

        // [가족]에서 연 연애 카드도 앱을 내렸다 오면 접어요. 꺼 둔 시간은 흘러요 (E-08).
        private void ShowLoveMenuCard(WorkCardData card)
        {
            ShowCard(card);
            _familyCardOpen = true;
        }

        private void OnProposed()
        {
            if (LoveRandom.NextDouble() < FamilyRules.MyProposalAccept)
            {
                OnMarry();
                return;
            }

            _partner.RejectedSlot = _session.SlotsDone;
            SaveLifeIfAllowed();
            ShowLoveMenuCard(LovePresenter.Rejected(_partner.Name, PartnerFace(), () => Guarded(CloseWorkCard)));
        }

        // 상대의 얼굴이에요. 이름으로 정해서 늘 같아요.
        private Texture2D PartnerFace()
        {
            FamilyMember member = PartnerMember();
            string key = $"{member.Name}:{member.Gender}:{member.Stage}";
            if (!_partnerFaces.TryGetValue(key, out Texture2D face) || face == null)
            {
                PixelLook look = _grade.Map.LookOf(member);
                face = look == null ? null
                    : PixelFigure.Draw(look, new PixelPose(CharacterPose.Still)).ToTexture("상대 얼굴");
                _partnerFaces[key] = face;
            }

            return face;
        }
    }
}
