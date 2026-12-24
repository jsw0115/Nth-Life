using System;
using System.Collections.Generic;
using NthLife.Characters;
using NthLife.DataModels;
using NthLife.Life;
using NUnit.Framework;

namespace NthLife.Tests
{
    /// <summary>
    /// 나이·직업마다 맞는 겉모습 단계와 기본 옷이에요. 어떤 조합에서도 옷이 비지 않아요 (게시판 31·65).
    /// </summary>
    public sealed class LookStageTests
    {
        private static readonly string[] s_genders = { "male", "female" };

        private Wardrobe _wardrobe;

        [SetUp]
        public void SetUp() => _wardrobe = new Wardrobe(TestData.Outfits());

        [TestCase("high", "school_science_high", "high", "science")]
        [TestCase("high", TestData.GeneralHigh, "high", "general")]
        [TestCase("jobprep", "school_science_high", "university", "casual")]
        public void SchoolUniformIsOnlyForHighSchool(string session, string school, string stage, string track)
        {
            Assert.That(LookStage.Of(session, false, false, school, null, Career.Office), Is.EqualTo((stage, track)));
        }

        [TestCase("major_engineering", "campus_engineering")]
        [TestCase("major_natural_science", "campus_science")]
        [TestCase("major_humanities", "campus_humanities")]
        [TestCase("major_arts", "campus_arts")]
        [TestCase(null, "casual")]
        public void StudentsDressForTheirMajor(string major, string outfit)
        {
            string worn = Worn("university", false, false, "school_science_high", major, Career.Office);
            Assert.That(worn, Is.EqualTo(outfit));
        }

        [TestCase(Career.Office, "job_office")]
        [TestCase(Career.Developer, "job_developer")]
        public void WorkersDressForTheirJobAndRetireesForTheirAge(Career career, string outfit)
        {
            Assert.That(Worn("work", true, false, null, "major_arts", career), Is.EqualTo(outfit));
            Assert.That(Worn("work", true, true, null, "major_arts", career), Is.EqualTo("senior_cardigan"));
            Assert.That(Worn("jobprep", true, true, null, null, career), Is.EqualTo("senior_cardigan"));
        }

        [Test]
        public void RepeatersAndGraduatesTakeTheUniformOff()
        {
            Assert.That(Worn("high", true, false, "school_science_high", null, Career.Office), Is.EqualTo("casual"));
        }

        // 옷이 비면 사람이 안 보여요. 단계 × 고교 × 전공 × 직업 × 은퇴 × 계절의 모든 조합에 맞는 옷이 있어요.
        [Test]
        public void EveryCombinationHasAnOutfitThatFits()
        {
            var checkedCount = 0;
            foreach ((string stage, string track) in Looks())
            {
                foreach (string gender in s_genders)
                {
                    foreach (Season season in Enum.GetValues(typeof(Season)))
                    {
                        OutfitData worn = _wardrobe.Wear(gender, stage, track, null, season);
                        string at = $"{gender} {stage}:{track} {season}";
                        Assert.That(worn, Is.Not.Null, at);
                        Assert.That(Wardrobe.Fits(worn, gender, stage), Is.True, at);
                        Assert.That(Exact(gender, stage, track), Is.True, at + " 계열 옷이 따로 있어야 해요");
                        Assert.That(CharacterLayers.For(_wardrobe.Table, new Appearance(), worn, gender, stage),
                            Is.Not.Empty, at);
                        checkedCount++;
                    }
                }
            }

            Assert.That(checkedCount, Is.GreaterThan(1000));
        }

        // 단계 기본 옷으로 떨어지지 않고 그 계열의 옷을 찾았는지 (은퇴는 계열이 없어요).
        private bool Exact(string gender, string stage, string track)
        {
            OutfitData found = _wardrobe.DefaultFor(gender, stage, track);
            return Array.IndexOf(found.defaults, track == null ? stage : stage + ":" + track) >= 0;
        }

        private static IEnumerable<(string, string)> Looks()
        {
            var schools = new List<string> { null, "모르는 학교" };
            Array.ForEach(TestData.Schools().schools, school => schools.Add(school.id));
            var majors = new List<string> { null, "모르는 전공" };
            Array.ForEach(TestData.Universities().majors, major => majors.Add(major.id));
            foreach (string session in new[] { "high", "university", "jobprep", "work" })
            {
                foreach (string school in schools)
                {
                    foreach (string major in majors)
                    {
                        foreach (Career career in Enum.GetValues(typeof(Career)))
                        {
                            yield return LookStage.Of(session, false, false, school, major, career);
                            yield return LookStage.Of(session, true, false, school, major, career);
                            yield return LookStage.Of(session, true, true, school, major, career);
                        }
                    }
                }
            }
        }

        private string Worn(string session, bool schoolOver, bool retired, string school, string major, Career career)
        {
            (string stage, string track) = LookStage.Of(session, schoolOver, retired, school, major, career);
            return _wardrobe.Wear("female", stage, track, null).id;
        }

        [Test]
        public void SeasonChangesOnlyTheDefaultOutfit()
        {
            OutfitData uniform = _wardrobe.Wear("male", "high", "general", null);
            OutfitData summer = _wardrobe.Wear("male", "high", "general", null, Season.Summer);
            OutfitData winter = _wardrobe.Wear("male", "high", "general", null, Season.Winter);
            Assert.That((uniform.outer, uniform.short_sleeves), Is.EqualTo(("blazer", false)), "원본은 그대로예요");
            Assert.That((summer.id, summer.outer, summer.short_sleeves), Is.EqualTo((uniform.id, "", true)));
            Assert.That((winter.id, winter.outer), Is.EqualTo((uniform.id, "coat")));
            Assert.That(_wardrobe.Wear("male", "elementary", null, null, Season.Winter).bottom, Is.EqualTo("pants"));
            Assert.That(_wardrobe.Wear("male", "university", "arts", null, Season.Winter).outer, Is.EqualTo("apron"));
        }

        [Test]
        public void BoughtOutfitKeepsItsLookInEverySeason()
        {
            var data = new ClosetData();
            data.owned.Add("shop_mint_hoodie");
            var closet = new Closet(data);
            closet.Equip("shop_mint_hoodie");
            OutfitData bought = _wardrobe.Find("shop_mint_hoodie");
            Assert.That(_wardrobe.Wear("male", "high", "general", closet, Season.Winter), Is.SameAs(bought));
        }

        [TestCase(3, Season.Spring)]
        [TestCase(5, Season.Spring)]
        [TestCase(6, Season.Summer)]
        [TestCase(8, Season.Summer)]
        [TestCase(9, Season.Autumn)]
        [TestCase(11, Season.Autumn)]
        [TestCase(12, Season.Winter)]
        [TestCase(1, Season.Winter)]
        [TestCase(2, Season.Winter)]
        public void SeasonFollowsTheMonth(int month, Season season)
        {
            Assert.That(GameCalendar.SeasonOf(month), Is.EqualTo(season));
        }

        // 방학에는 중·고등학생만 사복이에요 (게시판 31).
        [Test]
        public void TeensDressCasuallyOnBreak()
        {
            Assert.AreEqual("casual", _wardrobe.DefaultFor("male", "high", null, true).id);
            Assert.AreEqual("high_uniform", _wardrobe.DefaultFor("male", "high", null).id);
            Assert.AreEqual("casual", _wardrobe.DefaultFor("female", "middle", null, true).id);
            Assert.AreNotEqual("casual", _wardrobe.DefaultFor("female", "elementary", null, true).id);
        }
    }
}
