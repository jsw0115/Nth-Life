using NthLife.DataModels;
using NthLife.Life;
using NUnit.Framework;

namespace NthLife.Tests
{
    /// <summary>연애 상대의 이름·성별이에요 (게시판 69, 결정 630).</summary>
    public sealed class PartnerTests
    {
        [Test]
        public void GenderIsTheOtherOneUnlessChosen()
        {
            var partner = new Partner();
            Assert.That(partner.GenderFor("male"), Is.EqualTo("female"));
            Assert.That(partner.GenderFor("female"), Is.EqualTo("male"));
            partner.Preference = "male";
            Assert.That(partner.GenderFor("male"), Is.EqualTo("male"));
        }

        [Test]
        public void SaveAndRestoreKeepNameAndPreference()
        {
            var partner = new Partner { Preference = "female" };
            partner.Meet("바다");
            var data = new FamilySaveData();
            partner.Save(data);
            Partner restored = Partner.From(data);
            Assert.That((restored.Name, restored.Preference), Is.EqualTo(("바다", "female")));
        }

        // 깨진 저장의 큰 값은 지금 칸과 게이지 끝까지로 잘라요. 판은 버리지 않아요.
        [Test]
        public void HugeValuesAreCapped()
        {
            var data = new FamilySaveData { crisis_slot = 999, partner_since = 999, meet_wait = 999 };
            Partner partner = Partner.From(data, 5);
            Assert.That((partner.CrisisSlot, partner.Since, partner.MeetMental), Is.EqualTo((5, 5, 100)));
        }

        [Test]
        public void BadValuesFallBackInsteadOfDroppingTheLife()
        {
            var data = new FamilySaveData { partner_name = "이름에 공백", partner_gender = "?" };
            Partner restored = Partner.From(data);
            Assert.That((restored.Name, restored.Preference), Is.EqualTo((string.Empty, string.Empty)));
        }
    }
}
