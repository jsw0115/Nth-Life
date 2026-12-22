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

        // 직장 단계의 [공부]·[부업]은 돈이 들지 않아요(부업은 돈을 벌어요). 버튼에 "유료"를 붙이지 않아요.
        [Test]
        public void WorkStagePaidPlacesAreOnlyWhereMoneyIsNeeded()
        {
            foreach (ChoiceData choice in TestData.Choices().choices)
            {
                Place place = Places.Of(choice);
                if (choice.stage == "work" && !Places.Paid(place, "work"))
                {
                    Assert.That(choice.cost.money, Is.EqualTo(0), choice.id + " → " + place);
                }
            }

            Assert.That(Places.Paid(Place.Academy, "work"), Is.False, "부업");
            Assert.That(Places.Paid(Place.HomeStudy, "work"), Is.False, "공부");
            Assert.That(Places.Paid(Place.Outing, "work"), Is.True, "여행");
            Assert.That(Places.Paid(Place.Academy, "high"), Is.EqualTo(Places.Paid(Place.Academy)), "다른 단계는 그대로");
        }

        // 대학 겨울방학 칸의 캠퍼스는 계절학기라 "유료"예요 (결정 398·405). 다른 칸·단계의 학교는 무료예요.
        [Test]
        public void UniversityWinterCampusIsPaid()
        {
            int winter = GameCalendar.WinterSlot;
            Assert.That(Places.Paid(Place.School, "university", winter), Is.True);
            for (int slot = 0; slot < winter; slot++)
            {
                Assert.That(Places.Paid(Place.School, "university", slot), Is.False, $"{slot}번째 칸");
            }

            Assert.That(Places.Paid(Place.School, "high", winter), Is.False, "고교는 겨울에 학교가 쉬어요");
            Assert.That(Places.Paid(Place.School, "university", -1), Is.False, "칸을 모르면 그대로");
            Assert.That(Places.Paid(Place.Outing, "work", winter), Is.True);
            Assert.That(Places.Paid(Place.Academy, "work", winter), Is.False);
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
        [TestCase("choice_job_intern", Place.Work)]
        [TestCase("choice_job_suit", Place.Outing)]
        [TestCase("choice_job_certificate", Place.HomeStudy)]
        [TestCase("choice_job_interview_study", Place.Academy)]
        [TestCase("choice_job_rest_at_home", Place.Home)]
        public void ChoicesGoToTheirPlace(string id, Place expected)
        {
            ChoiceData choice = System.Array.Find(TestData.Choices().choices, c => c.id == id);
            Assert.That(Places.Of(choice), Is.EqualTo(expected));
        }

        [Test]
        public void JobPrepPracticeChoicesStudyAtHomeButHighPracticeStaysAtAcademy()
        {
            var practice = new ChoiceData { id = "choice_job_practice_coding", category = "study" };
            Assert.That(Places.Of(practice), Is.EqualTo(Place.HomeStudy));
            var hands = System.Array.Find(TestData.Choices().choices, c => c.id == "choice_high_hands_on_practice");
            Assert.That(Places.Of(hands), Is.EqualTo(Place.Academy));
        }

        // 부업은 책상 앞에서 해요. 저장과 버튼의 장소는 그대로 학원 자리예요 (게시판 8).
        [TestCase("choice_work_side_job")]
        [TestCase("choice_work_side_job_blog")]
        [TestCase("choice_work_side_job_app")]
        public void SideJobIsDeskWork(string id)
        {
            ChoiceData side = System.Array.Find(TestData.Choices().choices, c => c.id == id);
            Assert.That(Places.Of(side), Is.EqualTo(Place.Academy));
            Assert.That(Places.ActionFor(Place.Academy, side), Is.EqualTo("type")); // 앉아서 타자 (게시판 3)
        }

        // 앉아서 쓰고, 코딩·부업은 타자를 쳐요 (게시판 3).
        [TestCase(Place.School, "choice_high_any", "write")]
        [TestCase(Place.HomeStudy, "choice_high_workbook", "write")]
        [TestCase(Place.HomeStudy, "choice_job_practice_coding", "type")]
        [TestCase(Place.Academy, "choice_high_cram_school", "write")]
        [TestCase(Place.Academy, "choice_high_coding_class", "type")]
        public void DeskWorkHasItsOwnAction(Place place, string id, string action)
        {
            var pick = new ChoiceData { id = id, category = "study" };
            Assert.That(Places.ActionFor(place, pick), Is.EqualTo(action));
        }

        [Test]
        public void WorkSharesSchoolBuilding()
        {
            Assert.That(Places.StopOf(Place.Work), Is.EqualTo(Places.StopOf(Place.School)));
            Assert.That(Places.SceneOf(Place.Work, null), Is.EqualTo("company"), "회사와 인턴은 사무실이에요 (게시판 8)");
            Assert.That(Places.ActionFor(Place.Work, null), Is.EqualTo("type"));
            Assert.That(Places.Paid(Place.Work), Is.False);
            Assert.That(Places.ButtonCount, Is.EqualTo(6));
            Assert.That((int)Place.Work, Is.EqualTo(Places.ButtonCount));
        }

        [Test]
        public void SchoolBecomesWorkInJobPrep()
        {
            Assert.That(Places.InStage(Place.School, "jobprep"), Is.EqualTo(Place.Work));
            Assert.That(Places.InStage(Place.School, "university"), Is.EqualTo(Place.School));
            Assert.That(Places.InStage(Place.Home, "jobprep"), Is.EqualTo(Place.Home));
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
