using System;
using System.Collections.Generic;
using System.Linq;
using NthLife.Core;
using NthLife.Life;
using UnityEngine;

namespace NthLife.UI
{
    /// <summary>
    /// 결혼 뒤의 카드와 그림이에요 (게시판 3-3-4·3-3-5·70·3-3-7, 설계 13장): 결혼식 그림, 아기 계획, 태어나는 그림,
    /// "집이 좁아졌어요" 카드, 명절·생일 손님.
    /// </summary>
    public sealed partial class PrototypeGameController
    {
        private const int ParentVisitUntil = 60; // 내가 이 나이 전까지 부모님이 명절에 와요 (초안)

        private (bool holiday, int birthday) _visit; // 지금 세운 손님의 날 (저장하지 않아요)

        private bool PlanCardDue => _finance != null && _finance.Family.PlanDue
            && _finance.Family.CanHaveChild(_session.Age);

        private bool HomeCardDue => _finance != null && _finance.Family.HomeDue
            && _finance.Housing.Stage < HomeStage.Owned
            // 전세는 [집] 탭에서 사야 해서 [돈] 메뉴를 못 여는 때(대출 없는 취준 해)에는 미뤄요 (HomeDue는 저장돼요)
            && (_finance.Housing.Stage != HomeStage.Jeonse || MoneyOpen);

        private WorkCardData PlanCard(Action back) => LovePresenter.Plan(_finance.Family.Plan,
            plan => Guarded(() => OnPlanPicked(plan, back)), () => Guarded(() => OnPlanClosed(back)),
            _finance.Family.Children.Count > 0);

        private void OnPlanPicked(BabyPlan plan, Action back)
        {
            _finance.Family.Choose(plan);
            _finance.ApplyRestBonus(); // 둘이 살면 쉬기 회복이 바로 늘어요
            SaveLifeIfAllowed();
            back();
        }

        // [닫기]: 고른 것은 그대로예요. 결혼 뒤 카드는 끝나요.
        private void OnPlanClosed(Action back) => OnPlanPicked(_finance.Family.Plan, back);

        // 한 단계 위 집을 권해요. 전세에서는 사야 해서 [집] 탭으로 가요.
        private WorkCardData CrowdedHomeCard()
        {
            HomeStage stage = _finance.Housing.Stage;
            Action stay = () => Guarded(() => OnCrowdedPicked(null));
            if (stage == HomeStage.Jeonse)
            {
                return FamilyPresenter.CrowdedHomeCard("집 사러 가기", "집을 사면 더 넓게 살 수 있어요", true,
                    () => Guarded(OnCrowdedHouseTab), stay);
            }

            HomeStage next = stage < HomeStage.Officetel ? HomeStage.Officetel : HomeStage.Jeonse;
            long shortage = _finance.Housing.Shortage(next, _session.Money);
            return FamilyPresenter.CrowdedHomeCard($"{UiText.HomeStageName(next)}로 옮기기",
                WorkEventPresenter.MoveLine(next, shortage), _finance.Housing.CanMoveTo(next, _session.Money),
                () => Guarded(() => OnCrowdedPicked(next)), stay);
        }

        private void OnCrowdedHouseTab()
        {
            _finance.Family.CloseHomeCard();
            CloseWorkCard();
            OpenMoneyMenu(MoneyTab.House);
        }

        private void OnCrowdedPicked(HomeStage? next)
        {
            if (next != null && !_finance.MoveHome(next.Value))
            {
                return;
            }

            _finance.Family.CloseHomeCard();
            CloseWorkCard();
        }

        // ---- 그림 -----------------------------------------------------------------------------

        private Texture2D WeddingPicture()
        {
            var looks = new List<PixelLook>
            {
                Look("아버지", "male", "parent"), Look("어머니", "female", "parent"),
                _grade.Map.Look, _grade.Map.LookOf(PartnerMember()),
            };
            if (_rival.Name.Length > 0)
            {
                looks.Add(Look(_rival.Name, _rival.Gender, "worker")); // 소꿉친구
            }

            return CardPictures.Group("결혼식", looks);
        }

        private Texture2D BirthPicture() => CardPictures.Group(
            "아기", new[] { _grade.Map.Look, _grade.Map.LookOf(PartnerMember()) }, "baby");

        private PixelLook Look(string name, string gender, string stage) =>
            _grade.Map.LookOf(new FamilyMember { Name = name, Gender = gender, Stage = stage });

        // ---- 명절·생일 손님 (3-3-7) -----------------------------------------------------------

        /// <summary>설(2월 1~3일)과 추석(9월 14~16일)이에요 (초안).</summary>
        public static bool IsHolidayDate(int month, int day) =>
            (month == 2 && day <= 3) || (month == 9 && day >= 14 && day <= 16);

        private bool IsHoliday
        {
            get
            {
                if (_loop?.Slot == null)
                {
                    return false;
                }

                (int slot, int day) = ShownDay;
                (int month, int date) = GameCalendar.Date(slot, Mathf.Clamp(day, 0, GameCalendar.DaysIn(slot) - 1));
                return IsHolidayDate(month, date);
            }
        }

        // 오늘 손님이 오는 날이에요. birthday는 친구가 오는 생일의 날 번호이고(1부터) 아니면 0이에요.
        private (bool holiday, int birthday) Visit =>
            (IsHoliday, BirthdayChildren().Any() ? ShownDay.day : 0);

        private void ShowHolidayVisit()
        {
            if (Visit != _visit)
            {
                ShowFamilyAtHome();
            }
        }

        private IEnumerable<Child> BirthdayChildren()
        {
            if (_finance == null || _loop?.Slot == null)
            {
                return Enumerable.Empty<Child>();
            }

            int day = ShownDay.day;
            return _finance.Family.Children.Where(c => c.HasFriendOver(_session.SlotsDone, day));
        }

        // 생일 아이의 친구예요. 아이와 성별·학교 모습이 같고(초안), 이름은 가족 이름이 그대로면 늘 같아요. 게임 난수는 안 써요.
        private FamilyMember FriendMember(Child child)
        {
            FamilyMember friend = ChildMember(child);
            var random = new SystemRandom(Partner.Seed($"friend:{child.Name}:{child.BornSlot}"));
            friend.Name = ChildNames.Pick(random, 1, TakenNames())[0];
            friend.MySkin = false;
            return friend;
        }

        // 명절에는 독립한 자녀가 오고 따로 살면 부모님도 와요. 생일에는 아이 친구가 와요. 앞에서부터 집의 가족 자리
        // (4곳)까지만 서서, 함께 사는 가족이 먼저이고 겹친 날에는 친구가 부모님보다 먼저예요 (초안).
        private IEnumerable<FamilyMember> Visitors()
        {
            bool holiday = IsHoliday;
            var visitors = new List<FamilyMember>();
            if (holiday)
            {
                visitors.AddRange(_finance.Family.Children.Where(c => c.AgeAt(_session.SlotsDone) >= AdultAge)
                    .Select(ChildMember));
            }

            visitors.AddRange(BirthdayChildren().Select(FriendMember));
            if (holiday && _finance.Housing.Stage != HomeStage.Parents && _session.Age < ParentVisitUntil)
            {
                visitors.Add(new FamilyMember { Name = "아버지", Gender = "male", Stage = "parent" });
                visitors.Add(new FamilyMember { Name = "어머니", Gender = "female", Stage = "parent" });
            }

            return visitors;
        }
    }
}
