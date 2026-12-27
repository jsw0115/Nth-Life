using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NthLife.Life;
using NUnit.Framework;
using UnityEngine;

namespace NthLife.UI.Tests
{
    // 아이 생일의 친구 방문 (게시판 3-3-7, 작업 F).
    public sealed partial class JobFlowTests
    {
        // 생일인 날에만 친구가 서요. 날짜가 바뀌면 다음 프레임에 바로 돌아가요.
        [Test]
        public void FriendComesOnTheBirthdayOnly()
        {
            using (TownRig rig = BirthdayRig())
            {
                Child child = AgedChild("하늘", rig.Session.SlotsDone, 10);
                SetChildren(rig, child);
                SetDay(rig, child.BirthdayInSlot);
                long money = rig.Session.Money;

                string[] names = AtHomeNames(rig);
                Assert.That(names.Length, Is.EqualTo(3), "배우자, 아이, 친구");
                Assert.That(names.Take(2), Is.EqualTo(new[] { rig.Get<Partner>("_partner").Name, "하늘" }));
                Assert.That(rig.Map.Standing[2].who, Does.EndWith("_elementary"));
                Assert.That(rig.Map.Standing[2].look, Is.Not.Null);
                Assert.That(rig.Session.Money, Is.EqualTo(money), "돈은 그대로");
                SetDay(rig, child.BirthdayInSlot + 1);
                rig.Call("Update"); // 게임처럼 다음 프레임에 바뀌어요
                Assert.That(StandingNames(rig).Length, Is.EqualTo(2), "생일이 지나면 돌아가요");
                SetDay(rig, child.BirthdayInSlot);
                rig.Call("Update"); // 게임처럼 다음 프레임에 바뀌어요
                Assert.That(StandingNames(rig), Is.EqualTo(names), "같은 생일에는 같은 친구");
            }
        }

        // 아이가 둘이면 그 아이 생일에 그 아이 친구만 와요. 생일이 같아도 가족 자리(4곳)를 넘지 않아요.
        [Test]
        public void EachChildHasTheirOwnBirthdayFriend()
        {
            using (TownRig rig = BirthdayRig())
            {
                Child first = AgedChild("하늘", rig.Session.SlotsDone, 10);
                Child second = AgedChild("바다", rig.Session.SlotsDone, 6);
                SetChildren(rig, first, second);
                Assert.That(second.BirthdayInSlot, Is.Not.EqualTo(first.BirthdayInSlot));

                SetDay(rig, first.BirthdayInSlot);
                string[] onFirst = AtHomeNames(rig);
                SetDay(rig, second.BirthdayInSlot);
                string[] onSecond = AtHomeNames(rig);
                Assert.That((onFirst.Length, onSecond.Length), Is.EqualTo((4, 4)));
                Assert.That(onSecond[3], Is.Not.EqualTo(onFirst[3]));

                Child same = AgedChild("바다", rig.Session.SlotsDone, 5); // 5년 터울은 생일이 같아요
                SetChildren(rig, first, same);
                Assert.That(same.BirthdayInSlot, Is.EqualTo(first.BirthdayInSlot));
                SetDay(rig, first.BirthdayInSlot);
                Assert.That(AtHomeNames(rig).Length, Is.EqualTo(4), "친구 둘 가운데 한 명만 자리가 있어요");
            }
        }

        // 아이가 셋이면 가족이 자리를 다 써서 친구는 서지 않아요. 가족이 먼저예요.
        [Test]
        public void FamilyKeepsTheSpotsOverTheFriend()
        {
            using (TownRig rig = BirthdayRig())
            {
                int slots = rig.Session.SlotsDone;
                Child first = AgedChild("하늘", slots, 10);
                SetChildren(rig, first, AgedChild("바다", slots, 8), AgedChild("가람", slots, 3));
                SetDay(rig, first.BirthdayInSlot);

                Assert.That(AtHomeNames(rig).Skip(1), Is.EqualTo(new[] { "하늘", "바다", "가람" }));
                var shown = (RectTransform[])typeof(TownMap)
                    .GetField("_people", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(rig.Map);
                Assert.That(shown.Count(p => p.gameObject.activeSelf), Is.EqualTo(5), "나까지 여섯 명");
            }
        }

        // 생일과 추석이 겹치면 친구가 먼저 서고, 남은 자리에 부모님이 서요. 명절만인 날에는 친구가 없어요.
        [Test]
        public void BirthdayOnChuseokSeatsTheFriendBeforeParents()
        {
            using (TownRig rig = BirthdayRig())
            {
                FinanceSession finance = rig.Get<FinanceSession>("_finance");
                rig.Session.AddMoney(300_000_000);
                Assert.That(finance.MoveHome(HomeStage.Jeonse), Is.True);
                SetSlotsDone(rig, 102); // 2학기 칸
                var child = new Child("하늘", Sex.Girl, 62); // 10살, 생일 9월 16일
                SetChildren(rig, child);
                Assert.That(GameCalendar.Date(2, child.BirthdayInSlot), Is.EqualTo((9, 16)));
                SetDay(rig, child.BirthdayInSlot);

                string[] names = AtHomeNames(rig);
                Assert.That(names.Length, Is.EqualTo(4));
                Assert.That(names[2], Is.Not.EqualTo("아버지").And.Not.EqualTo("어머니"), "친구");
                Assert.That(names[3], Is.EqualTo("아버지"));

                SetDay(rig, child.BirthdayInSlot - 1); // 9월 15일, 명절만
                Assert.That(AtHomeNames(rig).Skip(2), Is.EqualTo(new[] { "아버지", "어머니" }));
            }
        }

        // 독립한 자녀의 생일에는 친구도 자녀도 오지 않아요.
        [Test]
        public void GrownChildHasNoBirthdayVisit()
        {
            using (TownRig rig = BirthdayRig())
            {
                Child child = AgedChild("하늘", rig.Session.SlotsDone, 22);
                SetChildren(rig, child);
                SetDay(rig, child.BirthdayInSlot);

                Assert.That(AtHomeNames(rig), Is.EqualTo(new[] { rig.Get<Partner>("_partner").Name }));
            }
        }

        // 켜 둔 채 날이 흘러 생일이 되면 친구가 오고, 이어 하기 뒤에도 같은 친구예요. 꺼 둔 진행 뒤에는 돌아가요.
        [Test]
        public void BirthdayFriendSurvivesResumeAndLeavesAfterOffline()
        {
            using (TownRig rig = BirthdayRig())
            {
                Child child = AgedChild("하늘", rig.Session.SlotsDone, 10);
                SetChildren(rig, child);
                rig.Call("RefreshTown");
                rig.PassDaysUntil(() => rig.Loop.DayIndex == child.BirthdayInSlot);
                rig.Call("Update"); // 게임처럼 다음 프레임에 보여요
                string[] names = HomeNames(rig);
                Assert.That(names.Length, Is.EqualTo(3), "배우자, 아이, 친구");

                AssertSameVisitAfterResume(rig, names);
                BackgroundFor(rig, 3000); // 며칠이 지나요
                rig.Call("Update");
                Assert.That(rig.Loop.DayIndex, Is.GreaterThan(child.BirthdayInSlot));
                Assert.That(HomeNames(rig).Length, Is.EqualTo(2));
            }
        }

        // 태어난 칸은 0 이상이라(불러오기 검사) 판의 칸 수를 20년 늘려요. 해 안의 칸은 그대로예요.
        private static TownRig BirthdayRig()
        {
            TownRig rig = MarriedRig(34);
            SetSlotsDone(rig, rig.Session.SlotsDone + 20 * GameCalendar.SlotsPerYear);
            return rig;
        }

        private static void AssertSameVisitAfterResume(TownRig rig, string[] names)
        {
            rig.Call("SaveLife");
            using (TownRig again = TownRig.Resumed(rig.Files))
            {
                Assert.That(again.Loop.DayIndex, Is.EqualTo(rig.Loop.DayIndex));
                Assert.That(HomeNames(again), Is.EqualTo(names));
            }
        }

        // 화면을 새로 만들지 않고 집만 비춰요 (손님이 저절로 바뀌는지 봐요).
        private static string[] HomeNames(TownRig rig)
        {
            rig.Map.SetCompanions(null);
            rig.Map.SetAway(null);
            rig.Map.Teleport(Place.Home);
            return StandingNames(rig);
        }

        private static string[] StandingNames(TownRig rig) =>
            rig.Map.Standing.Select(p => p.name).Where(n => n != null).ToArray();

        private static Child AgedChild(string name, int slotsDone, int age) =>
            new Child(name, Sex.Girl, slotsDone - age * GameCalendar.SlotsPerYear);

        private static void SetChildren(TownRig rig, params Child[] children)
        {
            var list = (List<Child>)typeof(FamilyLedger).GetField("_children", BindingFlags.NonPublic
                | BindingFlags.Instance).GetValue(rig.Get<FinanceSession>("_finance").Family);
            list.Clear();
            list.AddRange(children);
        }

        private static void SetDay(TownRig rig, int day)
        {
            Assert.That(rig.Loop.Slot, Is.Not.Null, "진행 중인 칸");
            typeof(TownLoop).GetProperty(nameof(TownLoop.DayIndex)).SetValue(rig.Loop, day);
        }
    }
}
