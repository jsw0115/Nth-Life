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

        [Test]
        public void BadValuesFallBackInsteadOfDroppingTheLife()
        {
            var data = new FamilySaveData { partner_name = "이름에 공백", partner_gender = "?" };
            Partner restored = Partner.From(data);
            Assert.That((restored.Name, restored.Preference), Is.EqualTo((string.Empty, string.Empty)));
        }
    }
}
