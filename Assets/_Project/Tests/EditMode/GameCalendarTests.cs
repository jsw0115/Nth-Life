using System;
using System.Collections.Generic;
using NUnit.Framework;
using NthLife.Life;

namespace NthLife.Tests
{
    /// <summary>
    /// 달력: 한 해는 3월 1일부터 다음 해 2월 28일까지 365일이고, 칸 3개(1학기 122일, 여름방학 62일,
    /// 2학기 181일)가 하루씩 차례로 지나가요.
    /// </summary>
    public sealed class GameCalendarTests
    {
        private static readonly int[] MonthDays = { 31, 30, 31, 30, 31, 31, 30, 31, 30, 31, 31, 28 };

        [Test]
        public void ThreeSlotsAddUpToAYear()
        {
            int total = GameCalendar.DaysIn(0) + GameCalendar.DaysIn(1) + GameCalendar.DaysIn(2);
            Assert.That(total, Is.EqualTo(GameCalendar.DaysInYear));
            Assert.That(GameCalendar.DaysInYear, Is.EqualTo(365));
        }

        [TestCase(0, 122)]
        [TestCase(1, 62)]
        [TestCase(2, 181)]
        public void DaysInEachSlot(int slot, int days)
        {
            Assert.That(GameCalendar.DaysIn(slot), Is.EqualTo(days));
        }

        [TestCase(0, 0, "3월 1일")]
        [TestCase(0, 121, "6월 30일")]
        [TestCase(1, 0, "7월 1일")]
        [TestCase(1, 61, "8월 31일")]
        [TestCase(2, 0, "9월 1일")]
        [TestCase(2, 180, "2월 28일")]
        public void TextShowsMonthAndDay(int slot, int day, string expected)
        {
            Assert.That(GameCalendar.Text(slot, day), Is.EqualTo(expected));
        }

        [Test]
        public void DateReturnsMonthAndDay()
        {
            Assert.That(GameCalendar.Date(2, 180), Is.EqualTo((2, 28)));
            Assert.That(GameCalendar.Date(1, 0), Is.EqualTo((7, 1)));
        }

        [TestCase(0, -1)]
        [TestCase(0, 122)]
        [TestCase(1, 62)]
        [TestCase(2, 181)]
        public void DayOutOfRangeThrows(int slot, int day)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => GameCalendar.Date(slot, day));
            Assert.Throws<ArgumentOutOfRangeException>(() => GameCalendar.Text(slot, day));
        }

        [TestCase(-1)]
        [TestCase(3)]
        public void SlotOutOfRangeThrows(int slot)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => GameCalendar.DaysIn(slot));
            Assert.Throws<ArgumentOutOfRangeException>(() => GameCalendar.Date(slot, 0));
        }

        [Test]
        public void SlotSecondsIsDaysTimesDaySeconds()
        {
            Assert.That(GameCalendar.DaySeconds, Is.EqualTo(0.25f));
            Assert.That(GameCalendar.SlotSeconds(0), Is.EqualTo(122 * 0.25f));
            Assert.That(GameCalendar.SlotSeconds(1), Is.EqualTo(62 * 0.25f));
            Assert.That(GameCalendar.SlotSeconds(2), Is.EqualTo(181 * 0.25f));
        }

        [Test]
        public void EveryDayOfTheYearFollowsTheOneBeforeWithoutGaps()
        {
            var seen = new HashSet<(int, int)>();
            int index = 0;
            for (int slot = 0; slot < 3; slot++)
            {
                for (int day = 0; day < GameCalendar.DaysIn(slot); day++, index++)
                {
                    (int month, int dayOfMonth) = GameCalendar.Date(slot, day);
                    Assert.That(seen.Add((month, dayOfMonth)), Is.True, $"중복: {month}월 {dayOfMonth}일");
                    Assert.That((month, dayOfMonth), Is.EqualTo(ExpectedDate(index)), $"{index}번째 날");
                }
            }

            Assert.That(index, Is.EqualTo(365));
        }

        private static (int month, int day) ExpectedDate(int index)
        {
            int monthIndex = 0;
            while (index >= MonthDays[monthIndex])
            {
                index -= MonthDays[monthIndex];
                monthIndex++;
            }

            return ((monthIndex + 2) % 12 + 1, index + 1);
        }
    }
}
