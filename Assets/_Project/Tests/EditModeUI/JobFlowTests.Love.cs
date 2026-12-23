using System.Linq;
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

        private static TownRig PartnerRig()
        {
            TownRig rig = MarriedRig(30);
            rig.Get<Partner>("_partner").Preference = "female";
            rig.Call("RefreshTown"); // 이름이 정해져요
            return rig;
        }
    }
}
