using NUnit.Framework;
using NthLife.UI;

namespace NthLife.UI.Tests
{
    /// <summary>칸 4개의 화면 이름 (결정 385·387).</summary>
    public sealed class CalendarTextTests
    {
        [Test]
        public void WorkTermHasFourSlots()
        {
            Assert.That(UiText.WorkTerm(0), Is.EqualTo("상반기"));
            Assert.That(UiText.WorkTerm(1), Is.EqualTo("여름"));
            Assert.That(UiText.WorkTerm(2), Is.EqualTo("하반기"));
            Assert.That(UiText.WorkTerm(3), Is.EqualTo("겨울"));
        }

        [Test]
        public void SlotDateNamesWinterBreak()
        {
            Assert.That(UiText.SlotDate(3, 0), Is.EqualTo("1월 1일 · 겨울방학"));
            Assert.That(UiText.SlotDate(2, 0), Is.EqualTo("9월 1일 · 2학기"));
        }
    }
}
