using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NthLife.Gauges;
using NthLife.Tests;
using NthLife.Life;
using NUnit.Framework;

namespace NthLife.UI.Tests
{
    // 가족·연애 (게시판 69·5·70·3-3, CB-06 Task 8, CB-10).
    public sealed partial class JobFlowTests
    {
        private static string[] AtHomeNames(TownRig rig)
        {
            rig.Call("RefreshTown");
            rig.Map.SetCompanions(null); // 회사에서 나와 집에 있어요
            rig.Map.SetAway(null);
            rig.Map.Teleport(Place.Home);
            return rig.Map.Standing.Select(p => p.name).Where(n => n != null).ToArray();
        }

        [Test]
        public void SpouseAndChildStandAtHome()
        {
            using (TownRig rig = MarriedRig(30, child: true))
            {
                string[] names = AtHomeNames(rig);
                Assert.That(names, Is.EqualTo(new[] { rig.Get<Partner>("_partner").Name, "하늘" }), "배우자, 아이 차례");
                Assert.That(names[0], Is.Not.EqualTo("하늘").And.Not.Empty);
                Assert.That(rig.Map.Standing[0].look, Is.Not.Null);
                Assert.That(rig.Map.Standing[0].who, Does.EndWith("_worker"));

                rig.Map.SetAway("company");
                Assert.That(rig.Map.Standing.Select(p => p.name), Does.Not.Contain("하늘"), "회사에는 가족이 없어요");
            }
        }

        // 이름이 없는 옛 저장의 배우자는 켤 때 이름을 받고, 다시 켜도 같은 이름이에요.
        [Test]
        public void OldSpouseGetsANameAndKeepsIt()
        {
            using (TownRig saved = MarriedRig(30, child: true))
            {
                saved.Call("SaveLife");
                saved.Saves.Data.life.family.partner_name = string.Empty;
                MemorySaveStore files = OldFiles(saved.Saves.Data);
                string name;
                using (TownRig first = TownRig.Resumed(files))
                {
                    name = first.Get<Partner>("_partner").Name;
                    Assert.That(name, Is.Not.Empty.And.Not.EqualTo("하늘"));
                    first.Call("SaveLife");
                    Assert.That(first.Saves.Data.life.family.partner_name, Is.EqualTo(name));
                }

                using (TownRig second = TownRig.Resumed(files))
                {
                    Assert.That(second.Get<Partner>("_partner").Name, Is.EqualTo(name));
                }
            }
        }

        // 나이에 따라 침대(0살)·기는 아기(1살)·작은 어린이와 장난감(2~7살)·교복, 20살부터는 집에 없어요 (게시판 3-3-6).
        [Test]
        public void ChildrenGrowAtHome()
        {
            using (TownRig rig = MarriedRig(34))
            {
                Assert.That(AtHomeAged(rig, 0), Is.EqualTo(("", 1)), "0살은 침대만");
                Assert.That(AtHomeAged(rig, 1), Is.EqualTo(("", 1)), "1살은 기는 아기만");
                Assert.That(AtHomeAged(rig, 5), Is.EqualTo(("female_elementary", 1)), "장난감");
                Assert.That(AtHomeAged(rig, 10), Is.EqualTo(("female_elementary", 0)));
                Assert.That(AtHomeAged(rig, 15), Is.EqualTo(("female_middle", 0)));
                Assert.That(AtHomeAged(rig, 19), Is.EqualTo(("female_high", 0)));
                Assert.That(AtHomeAged(rig, 20), Is.EqualTo(("", 0)), "독립했어요");
            }
        }

        // 집에 선 아이의 모습 키와 아이 물건 수예요.
        private static (string, int) AtHomeAged(TownRig rig, int age)
        {
            FamilyLedger family = rig.Get<FinanceSession>("_finance").Family;
            SetChild(family, rig.Session.SlotsDone - age * GameCalendar.SlotsPerYear);
            AtHomeNames(rig);
            string who = rig.Map.Standing.Where(p => p.name == "하늘").Select(p => p.who).FirstOrDefault() ?? "";
            return (who, rig.Map.Things.Count);
        }

        private static void SetChild(FamilyLedger family, int bornSlot)
        {
            var list = (List<Child>)typeof(FamilyLedger)
                .GetField("_children", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(family);
            list.Clear();
            list.Add(new Child("하늘", Sex.Girl, bornSlot));
        }

        // 아기가 있는 밤에는 가끔 "으앙"이 떠요. 누르면 멘탈 +1이고, 아기가 없으면 울지 않아요.
        [TestCase(0, "으앙", 1)]
        [TestCase(5, "", 0)]
        public void BabyCriesAtNight(int age, string label, int mental)
        {
            using (TownRig rig = MarriedRig(34))
            {
                SetChild(rig.Get<FinanceSession>("_finance").Family, rig.Session.SlotsDone - age * 4);
                rig.Set("_cryRandom", new ConstantRandom(0.0));
                rig.Session.AddGauge(GaugeType.Mental, -20);
                int before = rig.Session.Gauges.Get(GaugeType.Mental);
                rig.Call("OnSleepChanged", true);
                rig.Call("ShowDay");
                Assert.That(rig.Map.TapBubbleShown ? rig.Map.TapBubbleLabel : "", Is.EqualTo(label));
                rig.Call("OnBubbleTapped");
                Assert.That(rig.Session.Gauges.Get(GaugeType.Mental) - before, Is.EqualTo(mental));
            }
        }

        // 머리 위 상태는 마감 > 독기 > 연애 차례로 하나만 떠요. 결혼하면 하트가 없고, 막 헤어졌으면 깨진 하트예요 (게시판 3-4).
        [Test]
        public void HeadMarkFollowsPriority()
        {
            using (TownRig rig = DatingRig(30))
            {
                Assert.That(MarkAfterRefresh(rig), Is.EqualTo(StatusMark.Love));
                WorkSession work = WorkOf(rig);
                typeof(WorkSession).GetProperty(nameof(WorkSession.Grit)).SetValue(work, true);
                Assert.That(MarkAfterRefresh(rig), Is.EqualTo(StatusMark.Grit));
                rig.Map.Step(0.1f);
                Assert.That(rig.Map.CurrentPose.Mood, Is.EqualTo(FaceMood.Fire), "눈에 불꽃");
                work.Inbox.Add(new InboxItem(WorkEventKind.DeadlineOvertime, WorkEvents.UnknownDay));
                Assert.That(MarkAfterRefresh(rig), Is.EqualTo(StatusMark.Deadline));
            }
        }

        [Test]
        public void HeartbreakShowsForAWhile()
        {
            using (TownRig rig = AgedRig(30))
            {
                rig.Get<Partner>("_partner").BreakUp(rig.Session.SlotsDone);
                Assert.That(MarkAfterRefresh(rig), Is.EqualTo(StatusMark.Heartbreak));
                rig.Get<Partner>("_partner").BreakUp(rig.Session.SlotsDone - 2);
                Assert.That(MarkAfterRefresh(rig), Is.EqualTo(StatusMark.None));
            }
        }

        // 직장 사건 말풍선은 서버·야근·마감·주식 그림이 서로 달라요 (게시판 47·3-4-6).
        [Test]
        public void WorkBubblesHaveTheirOwnPictures()
        {
            var kinds = new[]
            {
                WorkEventKind.ServerOutage, WorkEventKind.ForcedOvertime, WorkEventKind.DeadlineOvertime,
                WorkEventKind.StockRumor,
            };
            var pictures = kinds.Select(PixelIcons.WorkBubble).ToList();
            pictures.Add(PixelIcons.NoteBubble());
            Assert.That(pictures.Distinct().Count(), Is.EqualTo(5));
        }

        // 합격·승진 반짝이는 카드가 떠 있는 동안 기다렸다가 닫힌 뒤에 보이고 사라져요 (게시판 3-4-5).
        [Test]
        public void CelebrationWaitsForTheCard()
        {
            using (TownRig rig = AgedRig(30))
            {
                rig.Set("_celebrate", 3f);
                rig.Call("OpenFamilyMenu");
                rig.Call("Advance", 5f);
                Assert.That(rig.Get<float>("_celebrate"), Is.EqualTo(3f));
                rig.Call("CloseWorkCard");
                rig.Call("Advance", 0.1f);
                Assert.That(rig.Map.Mark, Is.EqualTo(StatusMark.Celebrate));
                rig.Call("Advance", 5f);
                Assert.That(rig.Map.Mark, Is.EqualTo(StatusMark.None));
            }
        }

        private static StatusMark MarkAfterRefresh(TownRig rig)
        {
            rig.Set("_celebrate", 0f); // 첫 출근 반짝이는 3초예요
            rig.Call("ShowHeadMark");
            return rig.Map.Mark;
        }

        private static TownRig PartnerRig()
        {
            TownRig rig = MarriedRig(30);
            rig.Get<Partner>("_partner").Preference = "female";
            rig.Call("RefreshTown"); // 이름이 정해져요
            Partner partner = rig.Get<Partner>("_partner");
            typeof(Partner).GetProperty(nameof(Partner.BrokeSlot)).SetValue(partner, 1); // 헤어진 칸에도 값이 있어요
            return rig;
        }
    }
}
