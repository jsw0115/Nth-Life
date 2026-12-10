using System;
using System.Globalization;
using NthLife.DataModels;

namespace NthLife.Characters
{
    /// <summary>도장 한 번의 결과예요.</summary>
    public readonly struct AttendanceResult
    {
        /// <summary>새 도장을 찍었는지. 같은 날 두 번째거나 날짜가 거꾸로 가면 false예요.</summary>
        public bool Stamped { get; }

        /// <summary>이어서 출석한 날 수.</summary>
        public int Streak { get; }

        /// <summary>이번에 받은 환생석.</summary>
        public int Stones { get; }

        /// <summary>7일 보너스를 받았는지.</summary>
        public bool Bonus { get; }

        /// <summary>결과를 만들어요.</summary>
        public AttendanceResult(bool stamped, int streak, int stones, bool bonus)
        {
            Stamped = stamped;
            Streak = streak;
            Stones = stones;
            Bonus = bonus;
        }
    }

    /// <summary>
    /// 기기 날짜로 찍는 출석 도장이에요. 하루 1개, 이어서 7일째마다 3개를 더 받아요 (결정 6, 358).
    /// 같은 날 두 번째거나 날짜가 거꾸로 가면 보상이 없어요.
    /// </summary>
    public sealed class Attendance
    {
        /// <summary>하루 환생석 (인생 초안 7장).</summary>
        public const int DailyStones = 1;

        /// <summary>몇 일마다 보너스를 주는지.</summary>
        public const int BonusEvery = 7;

        /// <summary>보너스 환생석.</summary>
        public const int BonusStones = 3;

        private const string DateFormat = "yyyy-MM-dd";

        private readonly AccountData _account;

        /// <summary>계정의 출석 기록을 읽고 써요.</summary>
        public Attendance(AccountData account)
        {
            _account = account;
        }

        /// <summary>이어서 출석한 날 수.</summary>
        public int Streak
        {
            get { return _account.attendance.streak; }
        }

        /// <summary>다음 보너스 날까지 남은 날 수. 1일째는 6, 7일째는 7이에요.</summary>
        public int DaysToBonus
        {
            get { return BonusEvery - Streak % BonusEvery; }
        }

        /// <summary>오늘 도장을 찍고 보상을 환생석에 더해요.</summary>
        public AttendanceResult Stamp(DateTime today)
        {
            DateTime day = today.Date;
            AttendanceData data = _account.attendance;
            DateTime? last = ReadLast(data.last_date);
            if (last.HasValue && day <= last.Value)
            {
                return new AttendanceResult(false, data.streak, 0, false);
            }

            bool nextDay = last.HasValue && day == last.Value.AddDays(1);
            data.streak = nextDay ? data.streak + 1 : 1;
            data.last_date = day.ToString(DateFormat, CultureInfo.InvariantCulture);
            bool bonus = data.streak % BonusEvery == 0;
            int stones = DailyStones + (bonus ? BonusStones : 0);
            _account.rebirth_stones += stones;
            return new AttendanceResult(true, data.streak, stones, bonus);
        }

        private static DateTime? ReadLast(string text)
        {
            DateTime parsed;
            if (DateTime.TryParseExact(text, DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out parsed))
            {
                return parsed;
            }

            return null;
        }
    }
}
