using System;
using System.Collections.Generic;
using NthLife.Gauges;

namespace NthLife.Life
{
    /// <summary>
    /// 앱을 꺼 둔 시간만큼 마을 진행을 빨리 돌려요 (구현계획_오프라인 Task 1, 결정 236·357). 1배속 걸음(<see cref="TownLoop.MaxStep"/>)
    /// 으로 장소 칸을 이어 가고, 직장의 하루 처리(월급·사건 놓침)도 여기서 해요 (O6). 돈 세션 같은 곁다리는 호스트 몫이에요.
    /// 휴학·병역 같은 기간은 <see cref="RunSpan"/>이 같은 예산·보고·생존 바닥으로 한 해를 하루씩 지나요 (Task 2).
    /// </summary>
    public sealed class OfflineRun
    {
        private const long StepMillis = (long)(TownLoop.MaxStep * 1000f);

        private readonly TownLoop _loop;
        private readonly SchoolLifeSession _school;
        private readonly WorkSession _work;
        private readonly ShopSession _shop;
        private readonly IOfflineHost _host;
        private readonly Dictionary<GaugeType, int> _floors = new Dictionary<GaugeType, int>();
        private readonly Dictionary<GaugeType, int> _before = new Dictionary<GaugeType, int>();
        private OfflineReport _report;
        private long _left;

        /// <summary>새 칸을 시작해 용돈과 줄어든 몫을 넣은 바로 뒤예요. 화면은 여기서부터 바뀐 값을 재요.</summary>
        public event Action SlotBegan;

        /// <summary>work는 직장 전이면, shop은 가게가 없으면 null이에요.</summary>
        public OfflineRun(TownLoop loop, SchoolLifeSession school, WorkSession work, IOfflineHost host,
            ShopSession shop = null)
        {
            _shop = shop;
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
            Open(offlineMillis);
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

            return Close();
        }

        /// <summary>
        /// 기간(휴학·병역 같은 한 해)을 꺼 둔 시간(밀리초)만큼 지나요. 상한·1배속(끝나면 원래 배속)은 <see cref="Run"/>과 같아요.
        /// 기간이 끝나면 <see cref="OfflineStop.SpanEnded"/>로 멈춰요: 끝난 뒤 동작은 기간을 만든 쪽의 끝 동작이 하고,
        /// 그다음 화면은 받는 쪽이 이어요. 기간에는 칸이 없어서 직장 하루 처리는 하지 않아요(컨트롤러도 기간 중에는 안 해요).
        /// </summary>
        public OfflineReport RunSpan(SpanLoop span, long offlineMillis)
        {
            Open(offlineMillis);
            float speed = span.Speed;
            span.Speed = 1f;
            span.DayPassed += OnSpanDay;
            try
            {
                _report.Stop = AdvanceSpan(span);
            }
            finally
            {
                span.DayPassed -= OnSpanDay;
                span.Speed = speed;
            }

            return Close();
        }

        // 보고와 예산을 새로 열어요.
        private void Open(long offlineMillis)
        {
            _report = new OfflineReport
            {
                OfflineMillis = offlineMillis,
                Capped = offlineMillis > OfflineRules.CapMillis,
                MoneyBefore = _school.Money,
            };
            _left = Math.Min(Math.Max(0L, offlineMillis), OfflineRules.CapMillis);
            CaptureFloors();
        }

        // 게이지마다 바닥을 정해요: 10과 시작할 때 값 가운데 작은 쪽이에요. 꺼 둔 진행은 그 아래로 내리지 않고, 10보다
        // 낮던 게이지를 올리지도 않아요 (결정 236 "최저 10%"의 오너 해석, 2026-12-11).
        private void CaptureFloors()
        {
            _floors.Clear();
            foreach (GaugeType type in GaugeTypes.Survival)
            {
                _before[type] = _school.Gauges.Get(type);
                _floors[type] = Math.Min(OfflineRules.SurvivalFloor, _school.Gauges.Get(type));
            }
        }

        private OfflineReport Close()
        {
            _report.MoneyAfter = _school.Money;
            foreach (GaugeType type in GaugeTypes.Survival)
            {
                _report.GaugeChanges[type] = _school.Gauges.Get(type) - _before[type];
            }

            return _report;
        }

        // 걸음 하나만큼 예산을 쓰고 그 길이(밀리초)를 돌려줘요. 마지막 걸음은 남은 만큼만이라 UsedMillis가 예산과 딱 맞아요.
        private long Spend()
        {
            long step = Math.Min(StepMillis, _left);
            _left -= step;
            _report.UsedMillis += step;
            return step;
        }

        private OfflineStop AdvanceSpan(SpanLoop span)
        {
            while (!span.Done && _left > 0)
            {
                span.Tick(Spend() / 1000f);
            }

            return span.Done ? OfflineStop.SpanEnded : OfflineStop.TimeUsed;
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
            if (_loop.Held)
            {
                return OfflineStop.Popup; // 월급날 대출 카드를 기다려요. 시간이 다 돼도 멈춘 까닭은 이것이에요 (결정 536)
            }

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

            SlotKind kind = _loop.Begin();
            if (kind == SlotKind.Place || kind == SlotKind.Parenting)
            {
                ApplyFloor(); // 시간이 흐를 칸만: 칸을 시작하며 줄어든 몫도 바닥 아래로 가지 않게 해요
            }

            SlotBegan?.Invoke();
            return null;
        }

        // 칸이 시간을 흘릴 수 없는 때예요: 위험으로 멈췄거나, 고르거나 입원을 확인해야 해요 (육아 칸은 Begin이 곧바로 흘려요). 걸어가는 동안은 건너뛰어요 (O8).
        private OfflineStop? Blocked()
        {
            _loop.ReleaseIfRecovered(); // 화면과 같은 규칙이에요 (게시판 54)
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
            if (_loop.Tick(Spend() / 1000f))
            {
                _host.AfterSlot(_report);
            }

            return null;
        }

        private void ApplyFloor()
        {
            foreach (KeyValuePair<GaugeType, int> floor in _floors)
            {
                if (_school.Gauges.Get(floor.Key) < floor.Value)
                {
                    _school.Gauges.Set(floor.Key, floor.Value);
                }
            }
        }

        // 하루가 지났어요. 직장 하루 처리, 생존 바닥, 호스트, 생존 바닥 순서예요 (호스트가 깎은 값도 바닥에서 멈춰요).
        private void OnDayPassed(int dayInSlot)
        {
            if (_work != null && !_work.Resigned)
            {
                WorkDay(dayInSlot);
            }

            EndDay();
            if (_shop != null && _shop.State == ShopState.Open)
            {
                PassEvents(_shop.Events, _shop.Miss, dayInSlot); // 화면처럼 월급날(폐업 판정) 뒤예요
            }
        }

        // 기간의 하루가 지났어요 (직장 하루 처리 없이 생존 바닥과 호스트만).
        private void OnSpanDay(int dayInSpan) => EndDay();

        private void EndDay()
        {
            _report.Days++;
            ApplyFloor();
            _host.AfterDay(_report);
            ApplyFloor(); // 호스트의 하루 처리(본가 월말 체력 -1)도 바닥 밑으로 내리지 못해요
        }

        // 컨트롤러의 OnWorkDay와 같은 규칙이에요: 월급날 순수입, 사건 날짜 넘기기.
        private void WorkDay(int dayInSlot)
        {
            int slotInYear = _school.SlotsDone % GameCalendar.SlotsPerYear;
            if (_work.PassDay(slotInYear, dayInSlot) > 0)
            {
                _report.Pays++;
            }

            PassEvents(_work.Events, _work.Miss, dayInSlot);
        }

        // 화면(WorkFlow.EventsOpen)과 같은 규칙: 입원·육아 칸·여행·밤에는 사건이 뜨지 않고(O11), 육아 칸의 사건은 사직서만
        // 남겨요. 뜬 사건은 바로 놓친 것으로 쳐서 그 일의 업무함에 넣어요 (O6, 결정 580·699).
        private void PassEvents(WorkEvents events, Func<WorkEvent, bool> miss, int dayInSlot)
        {
            bool open = WorkEvents.OpenIn(_loop.Kind, _loop.Place) && !_loop.Asleep;
            int day = GameCalendar.DayOfYear(_school.SlotsDone % GameCalendar.SlotsPerYear, dayInSlot);
            events.PassDay(day, open, _loop.Kind == SlotKind.Parenting);
            WorkEvent shown;
            while (open && (shown = events.Claim()) != null)
            {
                if (miss(shown))
                {
                    Note(shown);
                }
            }
        }

        // 업무함에 넣은 일을 원래 날짜로 요약에 적어요 (게시판 72). 줄이 넘치면 요약이 "그 밖에 N건"으로 줄여요.
        private void Note(WorkEvent missed)
        {
            string date = missed.Day == WorkEvents.UnknownDay ? string.Empty : GameCalendar.Text(missed.Day) + " ";
            _report.Lines.Add($"{date}{MissedName(missed.Kind)} · 업무함에 넣었어요");
        }

        // 요약 줄에 쓰는 이름이에요. UiText는 UI 쪽이라 여기 따로 둬요.
        private static string MissedName(WorkEventKind kind)
        {
            switch (kind)
            {
                case WorkEventKind.ForcedOvertime: return "강제 야근";
                case WorkEventKind.DeadlineOvertime: return "마감 야근";
                case WorkEventKind.ServerOutage: return "서버 장애";
                case WorkEventKind.TeamResignation: return "사직서";
                case WorkEventKind.GroupGuests: return "단체 손님";
                case WorkEventKind.SupplyPrice: return "재료값 오름";
                case WorkEventKind.PartTimer: return "알바 지원";
                default: throw new ArgumentOutOfRangeException(nameof(kind), kind, "업무함에 없는 종류예요.");
            }
        }
    }
}
