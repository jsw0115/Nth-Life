using System;
using System.Collections.Generic;
using NthLife.Idle;

namespace NthLife.Life
{
    /// <summary>꺼 둔 동안 진행의 규칙 값이에요 (구현계획_오프라인 O1·O7, 결정 236·357).</summary>
    public static class OfflineRules
    {
        /// <summary>꺼 둔 시간의 상한(밀리초): 8시간이에요.</summary>
        public const long CapMillis = 28800000;

        /// <summary>생존 게이지의 바닥 값이에요 (결정 236 "최저 10%").</summary>
        public const int SurvivalFloor = 10;

        /// <summary>
        /// 꺼 둔 시간(밀리초)이에요: 지금 − settledUntil(유닉스 밀리초). 지금이 더 앞이면(시계 역행) 0이고 clockBack이 true예요.
        /// 상한은 여기서 자르지 않고 <see cref="OfflineRun.Run"/>이 잘라요.
        /// </summary>
        public static long Elapsed(long settledUntil, DateTime nowUtc, out bool clockBack)
        {
            DateTime utc = DateTime.SpecifyKind(nowUtc, DateTimeKind.Utc);
            long diff = new DateTimeOffset(utc).ToUnixTimeMilliseconds() - settledUntil;
            clockBack = diff < 0;
            return clockBack ? 0 : diff;
        }
    }

    /// <summary>꺼 둔 진행이 멈춘 까닭이에요 (O5).</summary>
    public enum OfflineStop
    {
        /// <summary>시간을 다 썼어요 (호스트가 멈출 일이 없을 때도 이 값을 돌려줘요).</summary>
        TimeUsed,

        /// <summary>단계 화면을 띄울 차례예요 (연말 결산, 트랙·증설·이직 제안, 시험, 입시·대학·취업 화면).</summary>
        StageStep,

        /// <summary>고르는 칸이 시작됐어요. 위험해서 멈춘 칸도 같아요.</summary>
        NeedsChoice,

        /// <summary>입원 칸이 시작됐어요.</summary>
        Hospital,

        /// <summary>가족 사건 같은 팝업을 띄울 차례예요.</summary>
        Popup,

        /// <summary>기간(휴학·병역 같은 한 해짜리)이 끝났어요.</summary>
        SpanEnded,
    }

    /// <summary>꺼 둔 동안 진행한 결과예요. 요약 팝업이 이 값을 보여 줘요 (O10).</summary>
    public sealed class OfflineReport
    {
        /// <summary>꺼 둔 시간(밀리초). 상한을 자르기 전 값이에요.</summary>
        public long OfflineMillis { get; set; }

        /// <summary>실제로 진행한 시간(밀리초). 상한과 멈춤 때문에 꺼 둔 시간보다 짧을 수 있어요.</summary>
        public long UsedMillis { get; set; }

        /// <summary>꺼 둔 시간이 상한(8시간)을 넘었는지.</summary>
        public bool Capped { get; set; }

        /// <summary>시계가 거꾸로 가서 0으로 쳤는지 (O1).</summary>
        public bool ClockBack { get; set; }

        /// <summary>지난 날 수.</summary>
        public int Days { get; set; }

        /// <summary>진행 앞의 돈.</summary>
        public long MoneyBefore { get; set; }

        /// <summary>진행 뒤의 돈.</summary>
        public long MoneyAfter { get; set; }

        /// <summary>월급을 받은 횟수.</summary>
        public int Pays { get; set; }

        /// <summary>놓친 사건 줄 (날짜 순서).</summary>
        public List<string> Lines { get; } = new List<string>();

        /// <summary>놓친 서버 장애의 장애 리포트 줄 (O6).</summary>
        public List<string> OutageReports { get; } = new List<string>();

        /// <summary>멈춘 까닭.</summary>
        public OfflineStop Stop { get; set; }
    }

    /// <summary>
    /// <see cref="OfflineRun"/>이 칸 사이마다 부르는 호스트예요. 컨트롤러가 맡아요: 멈출 일(단계 화면·팝업)을 알려 주고,
    /// 돈 세션 같은 곁다리 하루 처리를 해요.
    /// </summary>
    public interface IOfflineHost
    {
        /// <summary>다음 칸을 시작하기 전에 불러요. 멈출 일이 없으면 <see cref="OfflineStop.TimeUsed"/>, 있으면 그 종류예요.</summary>
        OfflineStop BeforeNextSlot();

        /// <summary>칸 하나가 끝날 때마다 불러요.</summary>
        void AfterSlot(OfflineReport report);

        /// <summary>하루가 지날 때마다(직장 하루 처리와 생존 바닥을 끝낸 뒤) 불러요.</summary>
        void AfterDay(OfflineReport report);
    }

    /// <summary>
    /// 앱을 꺼 둔 시간만큼 마을 진행을 빨리 돌려요 (구현계획_오프라인 Task 1, 결정 236·357). 1배속 걸음(<see cref="TownLoop.MaxStep"/>)
    /// 으로 장소 칸을 이어 가고, 직장의 하루 처리(월급·사건 놓침)도 여기서 해요 (O6). 돈 세션 같은 곁다리는 호스트 몫이에요.
    /// </summary>
    public sealed class OfflineRun
    {
        private const long StepMillis = (long)(TownLoop.MaxStep * 1000f);

        private readonly TownLoop _loop;
        private readonly SchoolLifeSession _school;
        private readonly WorkSession _work;
        private readonly IOfflineHost _host;
        private OfflineReport _report;
        private long _left;

        /// <summary>work는 직장 전이면 null이에요.</summary>
        public OfflineRun(TownLoop loop, SchoolLifeSession school, WorkSession work, IOfflineHost host)
        {
            _loop = loop;
            _school = school;
            _work = work;
            _host = host;
        }

        /// <summary>
        /// 꺼 둔 시간(밀리초)만큼 진행해요. 상한은 8시간이고, 도는 동안 1배속이에요(끝나면 원래 배속).
        /// 칸 사이에서도, 칸 안에서도 시작해요. 고르는 칸·입원 칸·위험으로 멈춘 칸이 시작되면 그 칸을 시작한 채로 멈춰요
        /// (받는 쪽이 그 칸의 화면을 띄워요). 시간이 줄어드는 걸음마다 한 걸음씩 가서 늘 끝나요.
        /// </summary>
        public OfflineReport Run(long offlineMillis)
        {
            _report = new OfflineReport
            {
                OfflineMillis = offlineMillis,
                Capped = offlineMillis > OfflineRules.CapMillis,
                MoneyBefore = _school.Money,
            };
            _left = Math.Min(Math.Max(0L, offlineMillis), OfflineRules.CapMillis);
            float speed = _loop.Speed;
            _loop.Speed = 1f;
            _loop.DayPassed += OnDayPassed;
            try
            {
                _report.Stop = Advance();
            }
            finally
            {
                _loop.DayPassed -= OnDayPassed;
                _loop.Speed = speed;
            }

            _report.MoneyAfter = _school.Money;
            return _report;
        }

        private OfflineStop Advance()
        {
            OfflineStop? stop = null;
            while (stop == null)
            {
                stop = Step();
            }

            return stop.Value;
        }

        // 한 걸음이에요. 멈출 까닭이 생기면 그 까닭을, 아니면 null이에요.
        private OfflineStop? Step()
        {
            if (_left <= 0)
            {
                return OfflineStop.TimeUsed;
            }

            if (_loop.Slot == null)
            {
                return NextSlot();
            }

            return Blocked() ?? TickOnce();
        }

        // 칸 사이: 호스트가 멈추라 하지 않으면 다음 칸을 시작해요. 시작한 칸이 장소 칸이 아니면 다음 걸음이 멈춰요.
        private OfflineStop? NextSlot()
        {
            OfflineStop host = _host.BeforeNextSlot();
            if (host != OfflineStop.TimeUsed)
            {
                return host;
            }

            if (_school.IsEarlyEnded || _school.IsSchoolLifeComplete)
            {
                return OfflineStop.StageStep;
            }

            if (_loop.Begin() == SlotKind.Place)
            {
                ApplyFloor(); // 시간이 흐를 칸만: 칸을 시작하며 줄어든 몫도 바닥 아래로 가지 않게 해요
            }

            return null;
        }

        // 칸이 시간을 흘릴 수 없는 때예요: 위험으로 멈췄거나, 고르거나 입원을 확인해야 해요. 걸어가는 동안은 건너뛰어요 (O8).
        private OfflineStop? Blocked()
        {
            if (_loop.Paused)
            {
                return OfflineStop.NeedsChoice;
            }

            if (!_loop.SlotLocked)
            {
                return _loop.Kind == SlotKind.Hospital ? OfflineStop.Hospital : OfflineStop.NeedsChoice;
            }

            if (!_loop.Arrived)
            {
                _loop.Arrive();
            }

            return null;
        }

        private OfflineStop? TickOnce()
        {
            long step = Math.Min(StepMillis, _left);
            _left -= step;
            _report.UsedMillis += step;
            if (_loop.Tick(step / 1000f))
            {
                _host.AfterSlot(_report);
            }

            return null;
        }

        private void ApplyFloor() => OfflineSettlement.ApplySurvivalFloor(_school.Gauges, OfflineRules.SurvivalFloor);

        // 하루가 지났어요. 직장 하루 처리, 생존 바닥, 호스트 순서예요.
        private void OnDayPassed(int dayInSlot)
        {
            _report.Days++;
            if (_work != null && !_work.Resigned)
            {
                WorkDay(dayInSlot);
            }

            ApplyFloor();
            _host.AfterDay(_report);
        }

        // 컨트롤러의 OnWorkDay와 같은 규칙이에요: 월급날 순수입, 사건 날짜 넘기기(여행·입원·밤에는 기다려요, O11).
        // 뜬 사건은 바로 놓친 것으로 쳐요 (O6).
        private void WorkDay(int dayInSlot)
        {
            int slotInYear = _school.SlotsDone % GameCalendar.SlotsPerYear;
            if (_work.PassDay(slotInYear, dayInSlot) > 0)
            {
                _report.Pays++;
            }

            // WorkFlow.EventsOpen(UI 쪽)과 같은 식: 입원 칸·여행에서는 사건이 뜨지 않아요.
            bool open = _loop.Kind != SlotKind.Hospital && _loop.Place != Place.Outing && !_loop.Asleep;
            _work.Events.PassDay(GameCalendar.DayOfYear(slotInYear, dayInSlot), open);
            WorkEvent shown;
            while (open && (shown = _work.Events.Claim()) != null)
            {
                Miss(shown.Kind, GameCalendar.Text(slotInYear, dayInSlot));
            }
        }

        private void Miss(WorkEventKind kind, string date)
        {
            switch (kind)
            {
                case WorkEventKind.ForcedOvertime:
                    _work.MissOvertime();
                    _report.Lines.Add(_work.MissedOvertime == OvertimeAnswer.Accept
                        ? $"{date} 강제 야근을 받았어요 (실적 +{WorkRules.ForcedAcceptPerformance})"
                        : $"{date} 강제 야근을 거절했어요 (워라밸 +1)");
                    break;
                case WorkEventKind.DeadlineOvertime:
                    _report.Lines.Add($"{date} 마감 야근을 놓쳤어요");
                    break;
                case WorkEventKind.ServerOutage:
                    _work.MissOutage();
                    _report.OutageReports.Add($"{date} 서버 장애를 놓쳤어요 (실적 {WorkRules.OutageMissPerformance}, "
                        + $"멘탈 {WorkRules.OutageMissMental})");
                    break;
            }
        }
    }
}
