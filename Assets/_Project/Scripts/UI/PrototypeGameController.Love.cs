using System.Collections.Generic;
using System.Linq;
using NthLife.Core;
using NthLife.Life;

namespace NthLife.UI
{
    /// <summary>
    /// 연애 상대와 집의 가족이에요 (게시판 69·5·70·3-3, 결정 630). 대학 연애와 직장 연애가 같은 한 사람(<see cref="Partner"/>)을
    /// 써요. 이름은 내 이름과 만난 칸으로 정해서 세션 난수를 쓰지 않고, 저장 전에 꺼져도 같아요.
    /// </summary>
    public sealed partial class PrototypeGameController
    {
        private const int AdultAge = 20; // 이때부터 자녀는 집에 없어요 (설계 9장, 명절에만 와요)

        private Partner _partner = new Partner();

        private bool HasPartner => _finance != null
            ? _finance.Family.Relation == Relation.Dating || _finance.Family.Relation == Relation.Married
            : _university.Dating;

        private string PartnerGender => _partner.GenderFor(_session.Gender);

        // 새 판·이어 하기의 세션을 만들 때 앞 판의 연애를 남기지 않아요.
        private void ClearFamily()
        {
            _loveNote = FamilyNote.None; // 앞 판에서 못 띄운 연애 쪽지를 남기지 않아요
            _familyFloats.Clear();
            _partner = new Partner();
        }

        // 연애 중이거나 결혼했는데 이름이 없으면(막 만났거나 옛 저장) 정해요. 헤어지면 헤어진 곳에서 Forget해요.
        private void SyncPartner()
        {
            if (HasPartner && _partner.Name.Length == 0)
            {
                _partner.Meet(NewPartnerName());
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

        // 집에 배우자와 아직 어른이 안 된 자녀를 세워요 (게시판 69).
        private void ShowFamilyAtHome()
        {
            SyncPartner();
            _grade.Map.SetFamily(Household());
        }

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

            home.AddRange(_finance.Family.Children.Where(c => c.AgeAt(_session.SlotsDone) < AdultAge)
                .Select(ChildMember));
            return home;
        }

        private FamilyMember PartnerMember() => new FamilyMember
        {
            Name = _partner.Name, Gender = PartnerGender, Stage = _grade.Map.Stage == "senior" ? "senior" : "worker",
        };

        private FamilyMember ChildMember(Child child)
        {
            int age = child.AgeAt(_session.SlotsDone);
            return new FamilyMember
            {
                Name = child.Name, Gender = child.Sex == Sex.Girl ? "female" : "male", MySkin = true,
                Stage = age < 14 ? "elementary" : age < 17 ? "middle" : "high",
            };
        }
    }
}
