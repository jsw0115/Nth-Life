using System.Collections.Generic;
using System.Linq;
using NthLife.Core;
using NthLife.DataModels;
using NthLife.Gauges;
using NthLife.Life;
using NUnit.Framework;

namespace NthLife.Tests
{
    /// <summary>
    /// 카드 칸의 보기예요 (게시판 15·6, 91차 665): 특목고는 그해 첫 카드에 학교 과목 공부 카드가 꼭 있고, 지난 카드 칸의 보기는
    /// 빼요. 외고는 [학교]에서도 동아리를 해요 (91차 666).
    /// </summary>
    public sealed class SchoolCardTests
    {
        private const string Science = "school_science_high";
        private const string Foreign = "school_foreign_language_high";

        [TestCase(Science, "math_science")]
        [TestCase(Foreign, "language")]
        [TestCase("school_vocational_high", "technical")]
        public void EveryYearsCardHasTheSchoolSubject(string schoolId, string ability)
        {
            GaugeType type = GaugeTypes.FromKey(ability);
            for (int seed = 0; seed < 40; seed++)
            {
                foreach (SlotStart card in CardSlots(Start(schoolId, seed)))
                {
                    Assert.That(card.Options.Any(c => c.category == "study" && c.effects.Get(type) > 0), Is.True,
                        schoolId + " 시드 " + seed + ": " + string.Join(", ", card.Options.Select(c => c.id)));
                }
            }
        }

        [TestCase(Science)]
        [TestCase(TestData.GeneralHigh)]
        public void LastCardsAreLeftOut(string schoolId)
        {
            for (int seed = 0; seed < 40; seed++)
            {
                List<string[]> drawn = CardSlots(Start(schoolId, seed))
                    .Select(s => s.Options.Select(c => c.id).Where(id => id != ChoiceSystem.SuneungStudyId).ToArray())
                    .ToList();
                for (int year = 1; year < drawn.Count; year++)
                {
                    Assert.That(drawn[year].Intersect(drawn[year - 1]), Is.Empty, "시드 " + seed + ", " + year + "년째");
                }
            }
        }

        // 저장해 되살려도 지난 카드를 기억해서 같은 보기가 나와요.
        [Test]
        public void LastCardsSurviveSave()
        {
            SchoolLifeSession school = Start(Science, 3);
            SlotStart first = school.BeginSlot();
            school.Choose(first.Affordable[0]);
            SchoolSaveData saved = school.ToSave();
            Assert.That(saved.card_year, Is.EqualTo(1));
            Assert.That(saved.last_cards, Is.EquivalentTo(first.Options.Select(c => c.id)));

            var revived = new SchoolLifeSession(
                TestData.Choices(), TestData.Schools(), TestData.Rules(), new SystemRandom(3));
            revived.Restore(saved);
            SchoolSaveData again = revived.ToSave();
            Assert.That((again.card_year, again.last_cards.Count), Is.EqualTo((1, saved.last_cards.Count)));
        }

        // 옛 세이브(칸 없음)를 한 해 중간에 되살리면 그해의 남은 뽑기는 카드 칸이 아니에요.
        [Test]
        public void OldSaveMidYearDoesNotRememberHiddenDraws()
        {
            SchoolLifeSession school = Start(Science, 5);
            school.Choose(school.BeginSlot().Affordable[0]);
            SchoolSaveData old = school.ToSave();
            old.card_year = 0;
            old.last_cards = new List<string>();
            var revived = new SchoolLifeSession(
                TestData.Choices(), TestData.Schools(), TestData.Rules(), new SystemRandom(5));
            revived.Restore(old);
            revived.BeginSlot();
            Assert.That(revived.ToSave().last_cards, Is.Empty);
        }

        [TestCase(Foreign, true)]
        [TestCase(TestData.GeneralHigh, false)]
        public void OnlyForeignHighHasClubsAtSchool(string schoolId, bool clubs)
        {
            SchoolLifeSession school = Start(schoolId, 1);
            school.BeginSlot();
            var picked = new HashSet<string>();
            for (int i = 0; i < 300; i++)
            {
                picked.Add(school.PickForPlace(Place.School).id);
            }

            Assert.That(picked.Any(id => id.EndsWith("_club")), Is.EqualTo(clubs), string.Join(", ", picked));
            if (clubs)
            {
                ChoiceData club = school.FindChoice("choice_high_coding_club");
                school.BeginAccrualAt(Place.School, club);
            }
        }

        private static SchoolLifeSession Start(string schoolId, int seed)
        {
            var session = new SchoolLifeSession(
                TestData.Choices(), TestData.Schools(), TestData.Rules(), new SystemRandom(seed));
            session.Start(4, "female", schoolId);
            return session;
        }

        // 고교 3년의 해마다 첫 카드 칸(입원 칸 빼고)의 보기예요.
        private static IEnumerable<SlotStart> CardSlots(SchoolLifeSession school)
        {
            int cardYear = -1;
            while (!school.IsEarlyEnded && !school.IsSchoolLifeComplete)
            {
                int year = school.SlotsDone / GameCalendar.SlotsPerYear;
                SlotStart slot = school.BeginSlot();
                if (slot.IsHospital)
                {
                    school.ConfirmHospital();
                    continue;
                }

                if (year != cardYear)
                {
                    cardYear = year;
                    yield return slot;
                }

                school.Choose(slot.Affordable[0]);
            }
        }
    }
}
