using System;
using System.Collections.Generic;
using NUnit.Framework;
using NthLife.Life;

namespace NthLife.Tests
{
    /// <summary>
    /// 달력: 한 해는 3월 1일부터 다음 해 2월 28일까지 365일이고, 칸 4개(1학기 122일, 여름방학 62일,
    /// 2학기 122일, 겨울방학 59일)가 하루씩 차례로 지나가요. 1배속 한 해는 300초예요 (결정 385·387·393·722).
    /// </summary>
    public sealed class GameCalendarTests
    {
        private static readonly int[] MonthDays = { 31, 30, 31, 30, 31, 31, 30, 31, 30, 31, 31, 28 };

        [Test]
        public void FourSlotsAddUpToAYear()
        {
            int total = 0;
            for (int slot = 0; slot < GameCalendar.SlotsPerYear; slot++)
            {
                total += GameCalendar.DaysIn(slot);
            }

            Assert.That(GameCalendar.SlotsPerYear, Is.EqualTo(4));
            Assert.That(total, Is.EqualTo(GameCalendar.DaysInYear));
            Assert.That(GameCalendar.DaysInYear, Is.EqualTo(365));
        }

        [TestCase(0, 122)]
        [TestCase(1, 62)]
        [TestCase(2, 122)]
        [TestCase(3, 59)]
        public void SlotDays(int slot, int days)
        {
            Assert.That(GameCalendar.DaysIn(slot), Is.EqualTo(days));
        }

        [TestCase(0, 0, "3월 1일")]
        [TestCase(0, 121, "6월 30일")]
        [TestCase(1, 0, "7월 1일")]
        [TestCase(1, 61, "8월 31일")]
        [TestCase(2, 0, "9월 1일")]
        [TestCase(2, 121, "12월 31일")]
        [TestCase(3, 0, "1월 1일")]
        [TestCase(3, 58, "2월 28일")]
        public void TextShowsMonthAndDay(int slot, int day, string expected)
        {
            Assert.That(GameCalendar.Text(slot, day), Is.EqualTo(expected));
        }

        [Test]
        public void DateReturnsMonthAndDay()
        {
            Assert.That(GameCalendar.Date(3, 58), Is.EqualTo((2, 28)));
            Assert.That(GameCalendar.Date(1, 0), Is.EqualTo((7, 1)));
        }

        [TestCase(0, -1)]
        [TestCase(0, 122)]
        [TestCase(1, 62)]
        [TestCase(2, 122)]
        [TestCase(3, 59)]
        public void DayOutOfRangeThrows(int slot, int day)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => GameCalendar.Date(slot, day));
            Assert.Throws<ArgumentOutOfRangeException>(() => GameCalendar.Text(slot, day));
            Assert.Throws<ArgumentOutOfRangeException>(() => GameCalendar.DayOfYear(slot, day));
        }

        [TestCase(-1)]
        [TestCase(4)]
        public void SlotOutOfRangeThrows(int slot)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => GameCalendar.DaysIn(slot));
            Assert.Throws<ArgumentOutOfRangeException>(() => GameCalendar.Date(slot, 0));
        }

        [Test]
        public void YearIs300Seconds()
        {
            Assert.That(GameCalendar.YearSeconds, Is.EqualTo(300f));
            Assert.That(GameCalendar.DaySeconds * GameCalendar.DaysInYear, Is.EqualTo(300f).Within(1e-3f));
        }

        [Test]
        public void SlotSecondsIsDaysTimesDaySeconds()
        {
            float sum = 0f;
            for (int slot = 0; slot < GameCalendar.SlotsPerYear; slot++)
            {
                float expected = GameCalendar.DaysIn(slot) * GameCalendar.DaySeconds;
                Assert.That(GameCalendar.SlotSeconds(slot), Is.EqualTo(expected));
                sum += GameCalendar.SlotSeconds(slot);
            }

            Assert.That(sum, Is.EqualTo(GameCalendar.YearSeconds).Within(1e-3f));
        }

        [Test]
        public void CalendarContinuous()
        {
            var seen = new HashSet<(int, int)>();
            int index = 0;
            for (int slot = 0; slot < GameCalendar.SlotsPerYear; slot++)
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

        [Test]
        public void DateOfYearMatchesSlots()
        {
            int index = 0;
            for (int slot = 0; slot < GameCalendar.SlotsPerYear; slot++)
            {
                for (int day = 0; day < GameCalendar.DaysIn(slot); day++, index++)
                {
                    Assert.That(GameCalendar.DayOfYear(slot, day), Is.EqualTo(index));
                    Assert.That(GameCalendar.DateOfYear(index), Is.EqualTo(GameCalendar.Date(slot, day)));
                }
            }

            Assert.Throws<ArgumentOutOfRangeException>(() => GameCalendar.DateOfYear(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => GameCalendar.DateOfYear(365));
        }

        [Test]
        public void RulesMatchCalendar()
        {
            Assert.That(TestData.Rules().slots_per_year, Is.EqualTo(GameCalendar.SlotsPerYear));
        }

        // 한 해 안에서 month월 day일이 몇 번째 날(0부터)인지.
        private static int DayOf(int month, int day)
        {
            for (int index = 0; index < GameCalendar.DaysInYear; index++)
            {
                if (GameCalendar.DateOfYear(index) == (month, day))
                {
                    return index;
                }
            }

            throw new ArgumentException($"{month}월 {day}일은 없어요");
        }

        [Test]
        public void NightIsLastSevenDays()
        {
            Assert.That(GameCalendar.NightDays, Is.EqualTo(7));
            Assert.That(GameCalendar.IsNight(DayOf(3, 25)), Is.True, "31일 달은 25일부터 밤");
            Assert.That(GameCalendar.IsNight(DayOf(3, 24)), Is.False);
            Assert.That(GameCalendar.IsNight(DayOf(4, 24)), Is.True, "30일 달은 24일부터 밤");
            Assert.That(GameCalendar.IsNight(DayOf(4, 23)), Is.False);
            Assert.That(GameCalendar.IsNight(DayOf(2, 22)), Is.True, "2월은 22일부터 밤");
            Assert.That(GameCalendar.IsNight(DayOf(2, 21)), Is.False);
            Assert.That(GameCalendar.IsNight(DayOf(3, 1)), Is.False);
            Assert.Throws<ArgumentOutOfRangeException>(() => GameCalendar.IsNight(GameCalendar.DaysInYear));
        }

        [Test]
        public void ClockEdges()
        {
            const int wake = GameCalendar.WakeMinutes;
            const int bed = GameCalendar.BedMinutes;
            int first = 0;
            foreach (int days in MonthDays)
            {
                int awake = days - GameCalendar.NightDays;
                Assert.That(GameCalendar.ClockMinutes(first, 0f), Is.EqualTo(wake), "달 첫날 07:00");
                Assert.That(GameCalendar.ClockMinutes(first + awake - 1, 1f), Is.EqualTo(bed), "깨어 있는 마지막 날 끝 22:00");
                Assert.That(GameCalendar.ClockMinutes(first + awake, 0f), Is.EqualTo(bed), "밤 첫날");
                Assert.That(GameCalendar.ClockMinutes(first + days - 1, 1f), Is.EqualTo(wake), "달 끝");
                first += days;
            }

            Assert.That(GameCalendar.WakeMinutes, Is.EqualTo(420));
            Assert.That(GameCalendar.BedMinutes, Is.EqualTo(1320));
        }

        [Test]
        public void ClockMonotonic()
        {
            int first = 0;
            foreach (int days in MonthDays)
            {
                int previous = GameCalendar.WakeMinutes;
                for (int step = 0; step <= days * 4; step++)
                {
                    int day = first + Math.Min(step / 4, days - 1);
                    int minutes = GameCalendar.ClockMinutes(day, StepProgress(step, days));
                    int unwrapped = minutes < GameCalendar.WakeMinutes || step == days * 4 ? minutes + 1440 : minutes;
                    Assert.That(unwrapped, Is.GreaterThanOrEqualTo(previous), $"{first}번째 날부터 {step}번째");
                    previous = unwrapped;
                }

                Assert.That(previous, Is.EqualTo(GameCalendar.WakeMinutes + 1440), "한 바퀴 돌아 07:00");
                first += days;
            }
        }

        // 하루를 4번에 나눈 걸음의 그날 지난 비율. 달의 마지막 걸음은 마지막 날 끝(1)이에요.
        private static float StepProgress(int step, int days) => step == days * 4 ? 1f : step % 4 / 4f;

        [TestCase(0, 94)]
        [TestCase(1, 48)]
        [TestCase(2, 94)]
        [TestCase(3, 45)]
        public void AwakeCounts(int slot, int awake)
        {
            Assert.That(GameCalendar.AwakeDaysIn(slot), Is.EqualTo(awake));
            Assert.That(GameCalendar.AwakeDaysInYear, Is.EqualTo(281));
            int count = 0;
            for (int day = 0; day < GameCalendar.DaysIn(slot); day++)
            {
                Assert.That(GameCalendar.AwakeIndex(slot, day), Is.EqualTo(count), $"{day}번째 날 앞의 깨어 있는 날");
                int ofYear = GameCalendar.DayOfYear(slot, day);
                int ofSlot = GameCalendar.AwakeIndexOfYear(ofYear) - GameCalendar.AwakeIndexOfYear(ofYear - day);
                Assert.That(ofSlot, Is.EqualTo(count));
                count += GameCalendar.IsNight(ofYear) ? 0 : 1;
            }

            Assert.That(count, Is.EqualTo(awake));
        }

        [Test]
        public void MonthIndexAndEnd()
        {
            Assert.That(GameCalendar.MonthIndex(0, 0), Is.EqualTo(0));
            Assert.That(GameCalendar.MonthIndex(3, 58), Is.EqualTo(11));
            Assert.That(GameCalendar.IsMonthEnd(0, 30), Is.True);
            Assert.That(GameCalendar.IsMonthEnd(0, 29), Is.False);
            Assert.That(GameCalendar.IsMonthEnd(1, 61), Is.True);
            Assert.That(GameCalendar.IsMonthEnd(3, 58), Is.True);
        }

        [Test]
        public void MonthEndHappensTwelveTimesAYear()
        {
            int ends = 0;
            for (int slot = 0; slot < GameCalendar.SlotsPerYear; slot++)
            {
                for (int day = 0; day < GameCalendar.DaysIn(slot); day++)
                {
                    ends += GameCalendar.IsMonthEnd(slot, day) ? 1 : 0;
                }
            }

            Assert.That(ends, Is.EqualTo(12));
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
