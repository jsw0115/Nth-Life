using NUnit.Framework;
using NthLife.DataModels;
using NthLife.Life;

namespace NthLife.Tests
{
    /// <summary>
    /// 선택지와 장소의 대응, 놀러가기 초안 (결정 310, 311).
    /// </summary>
    public sealed class PlacesTests
    {
        [Test]
        public void EveryChoiceHasAPlaceAndPaidPlacesAreOnlyWhereMoneyIsNeeded()
        {
            foreach (ChoiceData choice in TestData.Choices().choices)
            {
                Place place = Places.Of(choice);
                if (!Places.Paid(place))
                {
                    Assert.That(choice.cost.money, Is.EqualTo(0), choice.id + " → " + place);
                }
            }
        }

        [TestCase("choice_mid_rest_at_home", Place.Home)]
        [TestCase("choice_mid_reading", Place.School)]
        [TestCase("choice_mid_workbook", Place.HomeStudy)]
        [TestCase("choice_mid_high_school_prep", Place.HomeStudy)]
        [TestCase("choice_mid_english_academy", Place.Academy)]
        [TestCase("choice_mid_gym", Place.Academy)]
        [TestCase("choice_mid_play_with_friends", Place.Playground)]
        [TestCase("choice_mid_exercise", Place.Playground)]
        [TestCase("choice_elem_raise_pet", Place.Outing)]
        public void ChoicesGoToTheirPlace(string id, Place expected)
        {
            ChoiceData choice = System.Array.Find(TestData.Choices().choices, c => c.id == id);
            Assert.That(Places.Of(choice), Is.EqualTo(expected));
        }

        [Test]
        public void OutingDraftsCoverFourVenuesForBothStagesAndStayOutOfTheThreeChoiceDraw()
        {
            var drafts = Outings.Drafts();
            Assert.That(drafts.Count, Is.EqualTo(8));
            foreach (ChoiceData draft in drafts)
            {
                Assert.That(Places.Of(draft), Is.EqualTo(Place.Outing));
                Assert.That(draft.category, Is.EqualTo("outing"));
                Assert.That(draft.cost.money, Is.GreaterThan(0));
            }

            Assert.That(Places.VenueOf(drafts[1]), Is.EqualTo("cinema"));
            Assert.That(Places.VenueOf(null), Is.EqualTo("amusement"));
            Assert.That(drafts[4].cost.money, Is.EqualTo(drafts[0].cost.money * 2), "초등은 돈이 절반이에요");
        }

        [TestCase(Place.Home, 0)]
        [TestCase(Place.HomeStudy, 0)]
        [TestCase(Place.School, 1)]
        [TestCase(Place.Academy, 2)]
        [TestCase(Place.Playground, 3)]
        [TestCase(Place.Outing, 4)]
        public void PlacesStandInFrontOfTheirBuilding(Place place, int stop)
        {
            Assert.That(Places.StopOf(place), Is.EqualTo(stop));
        }
    }
}
