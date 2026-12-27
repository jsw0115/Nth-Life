using System;
using System.Globalization;
using NthLife.DataModels;

namespace NthLife.Characters
{
    /// <summary>
    /// 하루에 한 번 하는 일이에요: 일일 퀘스트 셋(출근 도장·선택·업무 처리)과 환생석, 점심 룰렛, 퇴근길 (결정 226~228). 새 인생을
    /// 시작해 두 번 받지 못하게 계정에 적어요. 저장은 부르는 쪽이 해요.
    /// </summary>
    public sealed class DailyPlan
    {
        // shortcut: 기기 날짜로 세요. 서버를 붙이면 서버 날짜로 바꿔요 (광고 보상과 같아요).

        /// <summary>셋을 모두 하면 받는 환생석.</summary>
        public const int QuestStones = 1;

        private const string DateFormat = "yyyy-MM-dd";

        private readonly AccountData _account;

        /// <summary>계정의 하루 기록을 읽고 써요.</summary>
        public DailyPlan(AccountData account)
        {
            _account = account;
        }

        /// <summary>오늘 출근 도장을 찍었는지.</summary>
        public bool Stamped(DateTime today) => _account.attendance.last_date == Text(today);

        /// <summary>오늘 보기를 골랐는지.</summary>
        public bool ChoiceDone(DateTime today) => IsToday(today) && _account.daily.choice;

        /// <summary>오늘 업무를 처리했는지.</summary>
        public bool WorkDone(DateTime today) => IsToday(today) && _account.daily.work;

        /// <summary>오늘 퀘스트 환생석을 받았는지.</summary>
        public bool QuestPaid(DateTime today) => IsToday(today) && _account.daily.paid;

        /// <summary>지금 환생석을 받을 수 있는지.</summary>
        public bool CanClaimQuest(DateTime today) =>
            Stamped(today) && ChoiceDone(today) && WorkDone(today) && !QuestPaid(today);

        /// <summary>점심 룰렛을 아직 돌리지 않았는지. 날짜가 거꾸로 가면 false예요.</summary>
        public bool LunchLeft(DateTime today) => IsNewDay(today) || IsToday(today) && !_account.daily.lunch;

        /// <summary>퇴근길에 아직 들르지 않았는지. 날짜가 거꾸로 가면 false예요.</summary>
        public bool CommuteLeft(DateTime today) => IsNewDay(today) || IsToday(today) && !_account.daily.commute;

        /// <summary>보기를 골랐어요. 오늘 처음이면 true예요.</summary>
        public bool DidChoice(DateTime today)
        {
            if (!Open(today) || _account.daily.choice)
            {
                return false;
            }

            return _account.daily.choice = true;
        }

        /// <summary>업무를 처리했어요. 오늘 처음이면 true예요.</summary>
        public bool DidWork(DateTime today)
        {
            if (!Open(today) || _account.daily.work)
            {
                return false;
            }

            return _account.daily.work = true;
        }

        /// <summary>셋을 다 했으면 환생석을 한 번 받아요.</summary>
        public bool ClaimQuest(DateTime today)
        {
            if (!CanClaimQuest(today))
            {
                return false;
            }

            _account.rebirth_stones += QuestStones;
            return _account.daily.paid = true;
        }

        /// <summary>오늘 점심을 써요. 이미 썼으면 false예요.</summary>
        public bool UseLunch(DateTime today)
        {
            if (!LunchLeft(today))
            {
                return false;
            }

            Open(today);
            return _account.daily.lunch = true;
        }

        /// <summary>오늘 퇴근길을 써요. 이미 썼으면 false예요.</summary>
        public bool UseCommute(DateTime today)
        {
            if (!CommuteLeft(today))
            {
                return false;
            }

            Open(today);
            return _account.daily.commute = true;
        }

        // 새 날이면 기록을 비우고, 오늘 적을 수 있으면 true예요. 날짜가 거꾸로 가면 그대로 두고 false예요.
        private bool Open(DateTime today)
        {
            if (IsNewDay(today))
            {
                _account.daily = new DailyData { date = Text(today) };
            }

            return IsToday(today);
        }

        private bool IsToday(DateTime today) => _account.daily.date == Text(today);

        private bool IsNewDay(DateTime today) => !DateTime.TryParseExact(_account.daily.date, DateFormat,
            CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime last) || today.Date > last;

        private static string Text(DateTime day) => day.ToString(DateFormat, CultureInfo.InvariantCulture);
    }
}
