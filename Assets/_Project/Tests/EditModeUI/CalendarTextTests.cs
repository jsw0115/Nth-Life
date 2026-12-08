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
            Assert.That(UiText.SlotDate(3, 0, SkyPhase.Day), Is.EqualTo("1월 1일 · 겨울방학 · 낮"));
            Assert.That(UiText.SlotDate(2, 0, SkyPhase.Day), Is.EqualTo("9월 1일 · 2학기 · 낮"));
        }

        // 마을 날짜 줄은 날짜 · 칸 이름 · 시간대예요 (결정 396, 달력 Q7 A). 시:분은 적지 않아요.
        [Test]
        public void DateLineWithPhase()
        {
            Assert.That(UiText.SlotDate(0, 11, SkyPhase.Evening), Is.EqualTo("3월 12일 · 1학기 · 저녁"));
            Assert.That(UiText.WorkDate(1, 24, SkyPhase.Night), Is.EqualTo("7월 25일 · 여름 · 밤"));
            Assert.That(UiText.SpanDate(0, NthLife.Life.LeaveKind.Military, SkyPhase.Dawn),
                Is.EqualTo("3월 1일 · 병역 중 · 새벽"));
        }
    }
}
