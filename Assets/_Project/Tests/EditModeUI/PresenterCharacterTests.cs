using NUnit.Framework;
using NthLife.DataModels;
using NthLife.Life;
using NthLife.Tests;

namespace NthLife.UI.Tests
{
    /// <summary>
    /// 학년 화면에 보여 주는 해의 단계와 성별로 그림 이름을 정해요.
    /// </summary>
    public sealed class PresenterCharacterTests
    {
        private SchoolLifeSession _session;
        private PrototypePresenter _presenter;
        private PrototypeRulesData _rules;

        [SetUp]
        public void SetUp()
        {
            _rules = TestData.Rules();
            _session = new SchoolLifeSession(TestData.Choices(), TestData.Schools(), _rules, new FakeRandom());
            _presenter = new PrototypePresenter(_session, _rules, TestData.Schools());
            _session.Start(2, "female", TestData.GeneralHigh);
        }

        private void PlaySlots(int count)
        {
            for (int i = 0; i < count; i++)
            {
                SlotStart slot = _session.BeginSlot();
                if (slot.IsHospital)
                {
                    _session.ConfirmHospital();
                }
                else if (slot.ForcedRestAvailable)
                {
                    _session.ChooseForcedRest();
                }
                else
                {
                    _session.Choose(slot.Affordable[0]);
                }
            }
        }

        [Test]
        public void NewLifeShowsHighSchool()
        {
            Assert.That(_presenter.Grade(false).CharacterKey, Is.EqualTo("female_high"));
        }

        [Test]
        public void CharacterStaysHighSchoolAndFollowsTheSchoolTrack()
        {
            _session.Start(2, "female", "school_science_high");
            PlaySlots(_rules.years * _rules.slots_per_year);
            Assert.That(_session.IsEarlyEnded, Is.False);
            GradeScreenData grade = _presenter.Grade(true);
            Assert.That(grade.CharacterKey, Is.EqualTo("female_high"));
            Assert.That(grade.Track, Is.EqualTo("science"));
        }

        [Test]
        public void GradesAreHighSchoolYears()
        {
            Assert.That(UiText.SlotTime(0, _rules), Is.EqualTo("17세 · 고1 · 1학기"));
            Assert.That(UiText.SlotTime(3 * GameCalendar.SlotsPerYear - 1, _rules), Is.EqualTo("19세 · 고3 · 겨울방학"));
            Assert.That(UiText.ShortSlot(GameCalendar.SlotsPerYear + 1, _rules), Is.EqualTo("고2 · 여름방학"));
        }

        [Test]
        public void FamilyTierShowsAHomeNameInsteadOfANumber()
        {
            Assert.That(UiText.Tier(0), Is.EqualTo("알뜰한 집"));
            Assert.That(UiText.Tier(1), Is.EqualTo("소박한 집"));
            Assert.That(UiText.Tier(2), Is.EqualTo("포근한 집"));
            Assert.That(UiText.Tier(3), Is.EqualTo("여유로운 집"));
            Assert.That(UiText.Tier(4), Is.EqualTo("넉넉한 집"));
        }

        [Test]
        public void SchoolPickCardsShowTuitionAndDimTheUnaffordable()
        {
            AdmissionScreenData pick = _presenter.SchoolPick(1, id => { });
            Assert.That(pick.Schools.Count, Is.EqualTo(6));
            var cannot = pick.Schools.FindAll(card => !card.Eligible).ConvertAll(card => card.Name);
            Assert.That(cannot, Is.EquivalentTo(new[] { "영재고", "예체능고" }), "형편 2단계(150만 원)");
            Assert.That(pick.Schools.Find(card => card.Name == "영재고").State, Is.EqualTo("돈 부족"));
            Assert.That(pick.Schools.Find(card => card.Name == "과학고").Condition, Does.Contain("1,500,000"));
            Assert.That(pick.Schools.Find(card => card.Name == "일반고").Condition, Is.EqualTo("입학금 무료"));
            Assert.That(pick.Schools.Find(card => card.Name == "과학고").Bonus, Does.Contain("+2%/년"));
        }

        [Test]
        public void FinalAfterRetakeSaysTheRetakeYearIsOver()
        {
            PlaySlots(_rules.years * _rules.slots_per_year);
            _session.AddRetakeYear();
            PlaySlots(_rules.slots_per_year);
            Assert.That(_presenter.Final(10f).Headline, Is.EqualTo("재수 1년 끝!"));
        }

        [Test]
        public void FinalSaysHighSchoolGraduation()
        {
            PlaySlots(_rules.years * _rules.slots_per_year);
            FinalScreenData final = _presenter.Final(10f);
            Assert.That(final.Headline, Is.EqualTo("고교 졸업!"));
            Assert.That(final.Title, Is.EqualTo("일반고 졸업"));
        }

        [Test]
        public void EarlyEndFinalKeepsEarlyEndText()
        {
            _session.Gauges.Set(Gauges.GaugeType.Stamina, 3);
            _session.Gauges.Set(Gauges.GaugeType.Mental, 2);
            SlotStart slot = _session.BeginSlot();
            _session.Choose(slot.Affordable[0]);
            Assert.That(_session.IsEarlyEnded, Is.True);
            Assert.That(_presenter.Final(10f).Headline, Is.EqualTo("인생 1막 종료"));
        }
    }
}
