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
            _session.Start(2, "female");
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
        public void NewLifeShowsElementary()
        {
            Assert.That(_presenter.Grade(false).CharacterKey, Is.EqualTo("female_elementary"));
        }

        [Test]
        public void LastElementaryYearStaysElementaryUntilNextYear()
        {
            PlaySlots(_rules.elementary_years * _rules.slots_per_year);
            Assert.That(_session.IsEarlyEnded, Is.False);
            Assert.That(_presenter.Grade(true).CharacterKey, Is.EqualTo("female_elementary"));
            Assert.That(_presenter.Grade(false).CharacterKey, Is.EqualTo("female_middle"));
        }
    }
}
