using System;
using NthLife.Characters;
using NthLife.DataModels;
using NUnit.Framework;

namespace NthLife.Tests
{
    /// <summary>기기 날짜 출석 도장: 하루 1개, 7일째 +3, 날짜가 거꾸로 가면 보상 없음 (결정 6, 358).</summary>
    public sealed class AttendanceTests
    {
        private static readonly DateTime Dec8 = new DateTime(2026, 12, 8);

        [Test]
        public void FirstDay()
        {
            var account = new AccountData();
            AttendanceResult result = new Attendance(account).Stamp(Dec8);

            Assert.IsTrue(result.Stamped);
            Assert.AreEqual(1, result.Streak);
            Assert.AreEqual(1, result.Stones);
            Assert.IsFalse(result.Bonus);
            Assert.AreEqual(1, account.rebirth_stones);
            Assert.AreEqual("2026-12-08", account.attendance.last_date);
        }

        [Test]
        public void SameDayZero()
        {
            var account = new AccountData();
            var attendance = new Attendance(account);
            attendance.Stamp(Dec8);

            AttendanceResult again = attendance.Stamp(Dec8.AddHours(15));

            Assert.IsFalse(again.Stamped);
            Assert.AreEqual(0, again.Stones);
            Assert.AreEqual(1, again.Streak);
            Assert.AreEqual(1, account.rebirth_stones);
        }

        [Test]
        public void NextDayStreak()
        {
            var attendance = new Attendance(new AccountData());
            attendance.Stamp(Dec8);

            Assert.AreEqual(2, attendance.Stamp(Dec8.AddDays(1)).Streak);
            Assert.AreEqual(2, attendance.Streak);
        }

        [Test]
        public void GapResets()
        {
            var attendance = new Attendance(new AccountData());
            attendance.Stamp(Dec8);

            AttendanceResult result = attendance.Stamp(Dec8.AddDays(2));

            Assert.IsTrue(result.Stamped);
            Assert.AreEqual(1, result.Streak);
            Assert.AreEqual(1, result.Stones);
        }

        [Test]
        public void YearBoundary()
        {
            var attendance = new Attendance(new AccountData());
            attendance.Stamp(new DateTime(2026, 12, 31));

            Assert.AreEqual(2, attendance.Stamp(new DateTime(2027, 1, 1)).Streak);
        }

        [Test]
        public void SeventhDayBonus()
        {
            var account = new AccountData();
            var attendance = new Attendance(account);
            Assert.AreEqual(7, attendance.DaysToBonus, "시작 전에는 7일 남아요");

            AttendanceResult day7 = default;
            for (int i = 0; i < 7; i++)
            {
                day7 = attendance.Stamp(Dec8.AddDays(i));
                if (i == 0)
                {
                    Assert.AreEqual(6, attendance.DaysToBonus, "1일째에는 6일 남아요");
                }
            }

            Assert.AreEqual(4, day7.Stones);
            Assert.IsTrue(day7.Bonus);
            Assert.AreEqual(10, account.rebirth_stones);
            Assert.AreEqual(7, attendance.DaysToBonus, "7일째에는 다음 보너스까지 7일이에요");
        }

        [Test]
        public void FourteenthDayBonusAgain()
        {
            var attendance = new Attendance(new AccountData());
            AttendanceResult last = default;
            for (int i = 0; i < 14; i++)
            {
                last = attendance.Stamp(Dec8.AddDays(i));
            }

            Assert.AreEqual(14, last.Streak);
            Assert.AreEqual(4, last.Stones);
            Assert.IsTrue(last.Bonus);
        }

        [Test]
        public void ClockBackNoReward()
        {
            var account = new AccountData();
            var attendance = new Attendance(account);
            attendance.Stamp(Dec8);
            attendance.Stamp(Dec8.AddDays(1));
            attendance.Stamp(Dec8.AddDays(2));

            AttendanceResult result = attendance.Stamp(Dec8.AddDays(1));

            Assert.IsFalse(result.Stamped);
            Assert.AreEqual(0, result.Stones);
            Assert.AreEqual("2026-12-10", account.attendance.last_date);
            Assert.AreEqual(3, attendance.Streak);
            Assert.AreEqual(3, account.rebirth_stones);
        }

        [Test]
        public void UnreadableDateIsFirstDay()
        {
            var account = new AccountData();
            account.attendance.last_date = "garbage";
            account.attendance.streak = 5;

            AttendanceResult result = new Attendance(account).Stamp(Dec8);

            Assert.IsTrue(result.Stamped);
            Assert.AreEqual(1, result.Streak);
        }
    }
}
