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

        [TestCase("choice_high_rest_at_home", Place.Home)]
        [TestCase("choice_high_reading", Place.School)]
        [TestCase("choice_high_workbook", Place.HomeStudy)]
        [TestCase("choice_high_certificate_study", Place.HomeStudy)]
        [TestCase("choice_high_summer_academy_special", Place.Academy)]
        [TestCase("choice_high_english_academy", Place.Academy)]
        [TestCase("choice_high_gym", Place.Academy)]
        [TestCase("choice_high_play_with_friends", Place.Playground)]
        [TestCase("choice_high_exercise", Place.Playground)]
        [TestCase("choice_univ_rest_at_home", Place.Home)]
        [TestCase("choice_univ_workbook", Place.HomeStudy)]
        [TestCase("choice_univ_study_room", Place.Academy)]
        [TestCase("choice_univ_coding_class", Place.Academy)]
        [TestCase("choice_univ_art_lesson", Place.Academy)]
        [TestCase("choice_univ_coding_club", Place.Playground)]
        [TestCase("choice_univ_part_time", Place.Playground)]
        [TestCase("choice_univ_campus_job", Place.Playground)]
        [TestCase("choice_univ_exercise", Place.Playground)]
        public void ChoicesGoToTheirPlace(string id, Place expected)
        {
            ChoiceData choice = System.Array.Find(TestData.Choices().choices, c => c.id == id);
            Assert.That(Places.Of(choice), Is.EqualTo(expected));
        }

        [Test]
        public void OutingDraftsCoverFourVenuesAndStayOutOfTheThreeChoiceDraw()
        {
            var drafts = Outings.Drafts();
            Assert.That(drafts.Count, Is.EqualTo(4));
            foreach (ChoiceData draft in drafts)
            {
                Assert.That(Places.Of(draft), Is.EqualTo(Place.Outing));
                Assert.That(draft.category, Is.EqualTo("outing"));
                Assert.That(draft.cost.money, Is.GreaterThan(0));
            }

            Assert.That(Places.VenueOf(drafts[1]), Is.EqualTo("cinema"));
            Assert.That(Places.VenueOf(null), Is.EqualTo("amusement"));
        }

        [Test]
        public void UniversityOutingDraftsKeepVenuesButUseUniversityStage()
        {
            var high = Outings.Drafts("high");
            var univ = Outings.Drafts("university");
            Assert.That(univ.Count, Is.EqualTo(4));
            Assert.That(univ.TrueForAll(d => d.stage == "university" && d.conditions.min_age == 19), Is.True);
            Assert.That(univ.TrueForAll(d => d.conditions.max_age == 22), Is.True);
            Assert.That(univ.Exists(u => high.Exists(h => h.id == u.id)), Is.False);
            Assert.That(Places.VenueOf(univ[2]), Is.EqualTo("arcade"));
            Assert.That(Outings.Drafts().ConvertAll(d => d.id), Is.EqualTo(high.ConvertAll(d => d.id)));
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
