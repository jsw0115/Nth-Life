using System;
using System.Collections.Generic;
using System.Linq;
using NthLife.Core;
using NthLife.DataModels;
using NthLife.Gauges;
using NthLife.Life;

namespace NthLife.UI
{
    /// <summary>
    /// 연애 상대와 집의 가족이에요 (게시판 69·5·70·3-3, 결정 630). 대학 연애와 직장 연애가 같은 한 사람(<see cref="Partner"/>)을
    /// 써요. 이름은 내 이름과 만난 칸으로 정해서 세션 난수를 쓰지 않고, 저장 전에 꺼져도 같아요.
    /// </summary>
    public sealed partial class PrototypeGameController
    {
        // 자녀 모습의 나이 경계예요 (설계 9장, 초안).
        private const int BabyUntil = 2; // 0~1살은 침대와 기는 아기
        private const int ToddlerUntil = 8; // 2~7살은 작은 어린이와 장난감
        private const int MiddleFrom = 14; // 중학교 교복
        private const int HighFrom = 17; // 고등학교 교복
        private const int AdultAge = 20; // 이때부터 자녀는 집에 없어요 (명절에만 와요)
        private const float ToddlerSize = 0.7f; // 초등 그림에서 다리·몸을 줄여요 (초안)
        private const double CryChance = 0.3; // 아기가 있는 밤에 우는 확률 (초안)
        private const int CryMental = 1;

        private Partner _partner = new Partner();
        private IRandom _cryRandom;
        private bool _crying; // 지금 밤에 아기가 울어요 (저장하지 않아요)

        private bool HasPartner => _finance != null
            ? _finance.Family.Relation == Relation.Dating || _finance.Family.Relation == Relation.Married
            : _university.Dating;

        private string PartnerGender => _partner.GenderFor(_session.Gender);

        // 새 판·이어 하기의 세션을 만들 때 앞 판의 연애를 남기지 않아요.
        private void ClearFamily()
        {
            _crying = false;
            _celebrate = 0f;
            _partnerFaces.Clear();
            _loveNote = FamilyNote.None; // 앞 판에서 못 띄운 연애 쪽지를 남기지 않아요
            _familyFloats.Clear();
            _partner = new Partner();
        }

        // 연애 중이거나 결혼했는데 이름이 없으면(막 만났거나 옛 저장) 정해요. 헤어지면 헤어진 곳에서 Forget해요.
        private void SyncPartner()
        {
            if (HasPartner && _partner.Name.Length == 0)
            {
                _partner.Fill(NewPartnerName());
            }
        }

        private string NewPartnerName()
        {
            var random = new SystemRandom(Partner.Seed($"{_name}:{_session.SlotsDone}"));
            return ChildNames.Pick(random, 1, TakenNames())[0];
        }

        // 가족 이름에서 빼는 이름이에요: 나, 소꿉친구, 자녀, 연애 상대.
        private IEnumerable<string> TakenNames()
        {
            IEnumerable<string> children = _finance?.Family.Children.Select(c => c.Name) ?? Enumerable.Empty<string>();
            return children.Append(_name).Append(_rival.Name).Append(_partner.Name);
        }

        // 집에 배우자와 아직 어른이 안 된 자녀를 세워요 (게시판 69). 0~1살은 서지 않고 침대·기는 아기로 보여요 (3-3-6).
        private void ShowFamilyAtHome()
        {
            SyncPartner();
            _visit = Visit;
            List<int> ages = ChildAges();
            _grade.Map.SetFamily(Household(), ages.Contains(0), ages.Contains(1),
                ages.Any(age => age >= BabyUntil && age < ToddlerUntil),
                _finance?.Family.Relation == Relation.Married);
            _grade.Map.SetSweetheart(DatingNow ? PartnerMember() : null); // 카페와 거리에 함께 서요 (3-3-1)
        }

        private List<int> ChildAges() => _finance?.Family.Children.Select(c => c.AgeAt(_session.SlotsDone)).ToList()
            ?? new List<int>();

        private List<FamilyMember> Household()
        {
            var home = new List<FamilyMember>();
            if (_finance == null)
            {
                return home;
            }

            if (_finance.Family.Relation == Relation.Married)
            {
                home.Add(PartnerMember());
            }

            home.AddRange(_finance.Family.Children
                .Where(c => c.AgeAt(_session.SlotsDone) >= BabyUntil && c.AgeAt(_session.SlotsDone) < AdultAge)
                .Select(ChildMember));
            home.AddRange(Visitors());
            return home;
        }

        private FamilyMember PartnerMember()
        {
            string stage = _grade.Map.Stage;
            return new FamilyMember
            {
                Name = _partner.Name, Gender = PartnerGender,
                Stage = stage == "senior" || stage == "university" ? stage : "worker",
            };
        }

        private FamilyMember ChildMember(Child child)
        {
            int age = child.AgeAt(_session.SlotsDone);
            if (age >= AdultAge) // 명절에 온 어른 자녀
            {
                return new FamilyMember
                {
                    Name = child.Name, Gender = child.Sex == Sex.Girl ? "female" : "male", MySkin = true,
                    Stage = "worker",
                };
            }

            return new FamilyMember
            {
                Name = child.Name, Gender = child.Sex == Sex.Girl ? "female" : "male", MySkin = true,
                Stage = age < MiddleFrom ? "elementary" : age < HighFrom ? "middle" : "high",
                Size = age < ToddlerUntil ? ToddlerSize : 1f,
            };
        }

        // ---- 아기가 있는 밤 (3-3-6) -------------------------------------------------------------

        // 잠들 때 가끔 아기가 울어요. 안 눌러도 벌점은 없어요. 세션 난수와 따로 굴려요.
        private void RollCry()
        {
            _cryRandom = _cryRandom ?? new SystemRandom(Environment.TickCount + 3);
            _crying = _span == null && ChildAges().Any(age => age < BabyUntil) && _cryRandom.NextDouble() < CryChance;
        }

        private bool ShowCryBubble()
        {
            if (!_crying || !_nightWalk)
            {
                return false;
            }

            _grade.Map.SetTapBubble("으앙", float.MaxValue, PixelIcons.CryBubble());
            return true;
        }

        private bool ClaimCry()
        {
            if (!_crying || !_nightWalk || _touring || PopupOpen())
            {
                return false;
            }

            _crying = false;
            _session.AddGauge(GaugeType.Mental, CryMental);
            _grade.Map.SetTapBubble(null);
            _grade.Map.Float($"아이를 달랬어요 · 멘탈 +{CryMental}");
            _dayPassed = true; // 게이지를 바로 새로 보여 줘요
            return true;
        }
    }
}
