using System;
using NthLife.DataModels;

namespace NthLife.Life
{
    /// <summary>
    /// 기간이 끝난 뒤 불리는 동작의 주인이에요 (구현계획_저장 S6). 함수는 저장할 수 없어서 주인을 저장하고, 켤 때
    /// 대학·취준 세션이 같은 끝 동작을 다시 만들어요. 값은 저장 칸(<c>span.owner</c>)에 정수로 들어가요.
    /// </summary>
    public enum SpanOwner
    {
        /// <summary>정해지지 않았어요 (끝 동작이 없거나 부르는 쪽이 따로 가져요).</summary>
        None,

        /// <summary>대학의 휴학 한 해 (<c>FinishLeave(kind, true)</c>).</summary>
        UniversityLeave,

        /// <summary>대학을 마친 뒤의 병역 (<c>FinishLeave(Military, false)</c>).</summary>
        UniversityMilitary,

        /// <summary>취준·입사 확정 전의 병역 (<c>FinishMilitary</c>).</summary>
        JobMilitary,
    }

    /// <summary>
    /// 휴학·병역·어학연수·워킹홀리데이·유학처럼 한 해짜리 기간을 3월 1일부터 다음 해 2월 28일까지 하루씩 지나요
    /// (하루 흐름 구현 계획 R3). 시간 흐름 규칙은 TownLoop.Tick과 같고, 효과는 깨어 있는 날(한 해 281일)에만 나눠
    /// 세션에 쌓여요 (결정 391). 날 번호는 해 안 날(0~364)이라 밤(달의 마지막 7일)은 GameCalendar로 봐요.
    /// 만들면 곧바로 세션에서 기간을 시작해요(저장에서 되살릴 때는 <see cref="Resume"/>이 시작하지 않고 이어요). 칸은 쓰지 않아요.
    /// </summary>
    public sealed class SpanLoop
    {
        /// <summary>기간의 날수 (한 해).</summary>
        public const int DaysInSpan = GameCalendar.DaysInYear;

        private readonly SchoolLifeSession _session;
        private readonly Action _onComplete;
        private float _speed = 1f;

        /// <summary>
        /// 세션과 한 해 동안의 효과 합으로 기간을 시작해요. onComplete는 마지막 날이 지나 세션이 기간을 끝낸 뒤 불러요.
        /// 칸 도중이거나 이미 기간이 진행 중이면 예외예요.
        /// </summary>
        public SpanLoop(SchoolLifeSession session, EffectPlan plan, Action onComplete = null)
            : this(session, onComplete)
        {
            session.BeginSpanAccrual(plan);
        }

        // 기간을 새로 시작하지 않고 만들어요 (Resume이 써요).
        private SpanLoop(SchoolLifeSession session, Action onComplete)
        {
            _session = session ?? throw new ArgumentNullException(nameof(session));
            _onComplete = onComplete;
        }

        /// <summary>흐른 시간(초, 배속을 곱한 값).</summary>
        public float Elapsed { get; private set; }

        /// <summary>기간 안의 오늘 (0부터). 지나간 날 수와 같아요.</summary>
        public int DayIndex { get; private set; }

        /// <summary>마지막 날이 지나 기간이 끝났는지.</summary>
        public bool Done { get; private set; }

        /// <summary>하루가 지날 때마다 그날 번호(0부터)로 불려요. 날마다 쌓기를 한 뒤예요. 밤에도 불려요.</summary>
        public event Action<int> DayPassed;

        /// <summary>자는지: 오늘이 달의 마지막 7일(밤)이에요 (결정 388·392). 기간이 끝나도 그대로예요.</summary>
        public bool Asleep { get; private set; }

        /// <summary>끝난 뒤 동작의 주인 (S6). 만든 대학·취준 세션이 정하고, 저장할 때 담아요. 기본은 None이에요.</summary>
        public SpanOwner Owner { get; internal set; }

        /// <summary>휴학·병역의 종류 (S6). 주인이 대학 휴학일 때 끝 동작을 다시 만드는 데 써요.</summary>
        public LeaveKind LeaveKind { get; internal set; }

        /// <summary>잠들거나(true) 깰 때(false) 불려요.</summary>
        public event Action<bool> SleepChanged;

        /// <summary>시계(분, 0~1439). 한 달이 하루 한 바퀴예요 (결정 389). 끝난 뒤에는 07:00이에요.</summary>
        public int ClockMinutes
        {
            get
            {
                if (Done)
                {
                    return GameCalendar.WakeMinutes;
                }

                int day = Math.Min(DayIndex, DaysInSpan - 1);
                return GameCalendar.ClockMinutes(day, Elapsed / GameCalendar.DaySeconds - day);
            }
        }

        /// <summary>배속 (1·2·4, 기본 1). 0보다 커야 해요.</summary>
        public float Speed
        {
            get => _speed;
            set => _speed = value > 0f
                ? value
                : throw new ArgumentOutOfRangeException(nameof(value), value, "배속은 0보다 커요");
        }

        /// <summary>오늘 날짜 "3월 1일" 모양.</summary>
        public string DateText => DateOf(Math.Min(DayIndex, DaysInSpan - 1));

        /// <summary>기간의 dayInSpan번째 날(0부터)의 날짜. 칸 0~3의 날짜를 차례로 이어요.</summary>
        public static string DateOf(int dayInSpan)
        {
            if (dayInSpan < 0 || dayInSpan >= DaysInSpan)
            {
                throw new ArgumentOutOfRangeException(nameof(dayInSpan), dayInSpan, "기간 안의 날 번호가 범위를 벗어났어요");
            }

            int slot = 0;
            while (slot < GameCalendar.SlotsPerYear - 1 && dayInSpan >= GameCalendar.DaysIn(slot))
            {
                dayInSpan -= GameCalendar.DaysIn(slot);
                slot++;
            }

            return GameCalendar.Text(slot, dayInSpan);
        }

        /// <summary>
        /// 시간을 흘려요. min(max(seconds, 0), MaxStep) × Speed만큼 흐르고, 넘어간 날을 하루씩 차례로 쌓아요.
        /// 마지막 날이 지나 기간을 끝냈으면 true. 끝난 뒤에는 늘 false예요.
        /// </summary>
        public bool Tick(float seconds)
        {
            if (Done)
            {
                return false;
            }

            Elapsed += Math.Min(Math.Max(0f, seconds), TownLoop.MaxStep) * Speed;
            while (DayIndex < DaysInSpan && Elapsed >= (DayIndex + 1) * GameCalendar.DaySeconds)
            {
                PassDay();
            }

            return DayIndex >= DaysInSpan && Finish();
        }

        /// <summary>남은 날을 모두 하루씩 지나 기간을 끝내요 (즉시 적용하던 옛 메서드의 포장용).</summary>
        public void RunToEnd()
        {
            if (Done)
            {
                return;
            }

            while (DayIndex < DaysInSpan)
            {
                PassDay();
            }

            Finish();
        }

        /// <summary>
        /// 흐르는 기간을 저장 칸에 담아요 (구현계획_저장 Task 2b, S6·S7). <c>Asleep</c>은 날짜로 다시 계산하니 담지 않고,
        /// 끝난 뒤 동작은 주인(<see cref="Owner"/>)으로 다시 만들어요.
        /// </summary>
        public SpanSaveData ToSave()
        {
            return new SpanSaveData
            {
                has_span = true,
                elapsed = Elapsed,
                day_index = DayIndex,
                done = Done,
                owner = (int)Owner,
                leave_kind = (int)LeaveKind,
            };
        }

        /// <summary>
        /// 저장한 기간을 이어서 흘릴 루프로 되살려요 (S14, 결정 383). 세션은 <c>Restore</c>·<c>RestoreSlot</c>으로 이미
        /// 기간 중이어야 하고(끝난 기간이면 기간이 아니어야 해요) <c>BeginSpanAccrual</c>은 부르지 않아요.
        /// <paramref name="onComplete"/>는 주인으로 다시 만든 끝 동작이에요. 저장이 맞지 않으면 ArgumentException,
        /// 세션 상태가 저장과 어긋나면 InvalidOperationException이에요 (S9).
        /// 하루가 짧던 때(한 해 240초)의 저장은 시간이 오늘보다 앞이라 오늘의 시작으로 올려요 (결정 722).
        /// </summary>
        public static SpanLoop Resume(SchoolLifeSession session, SpanSaveData data, Action onComplete)
        {
            if (session == null)
            {
                throw new ArgumentNullException(nameof(session));
            }

            CheckSave(data);
            if (data.done == session.IsSpanRunning)
            {
                throw new InvalidOperationException("세션의 기간 상태가 저장과 맞지 않아요.");
            }

            return new SpanLoop(session, onComplete)
            {
                Elapsed = Math.Max(data.elapsed, data.day_index * GameCalendar.DaySeconds),
                DayIndex = data.day_index,
                Done = data.done,
                Owner = (SpanOwner)data.owner,
                LeaveKind = (LeaveKind)data.leave_kind,
                Asleep = GameCalendar.IsNight(Math.Min(data.day_index, DaysInSpan - 1)),
            };
        }

        // 끝났으면 날이 마지막까지 지난 것이고(Tick·RunToEnd 둘 다), 아니면 아직 남아 있어요. 안 끝났을 때만 시간이 오늘이 끝나기
        // 전이에요(Tick이 넘어간 날을 곧바로 지나요). 끝난 기간은 마지막 Tick이 넘친 시간이 그대로 남아요 (Finish가 안 비워요).
        private static void CheckSave(SpanSaveData data)
        {
            if (data == null)
            {
                throw new ArgumentNullException(nameof(data));
            }

            bool valid = data.has_span
                && Enum.IsDefined(typeof(SpanOwner), data.owner) && Enum.IsDefined(typeof(LeaveKind), data.leave_kind)
                && data.day_index >= 0 && data.day_index <= DaysInSpan
                && data.done == (data.day_index == DaysInSpan)
                && data.elapsed >= 0f && !float.IsInfinity(data.elapsed)
                && (data.done || data.elapsed < (data.day_index + 1) * GameCalendar.DaySeconds);
            if (!valid)
            {
                throw new ArgumentException("기간 세이브의 값이 맞지 않아요.", nameof(data));
            }
        }

        // 깨어 있는 날만 쌓아요. 다음 날이 밤이면 잠들고 아침이면 깨요.
        private void PassDay()
        {
            if (!GameCalendar.IsNight(DayIndex))
            {
                _session.AccrueSpanDay(GameCalendar.AwakeIndexOfYear(DayIndex), GameCalendar.AwakeDaysInYear);
            }

            int passed = DayIndex;
            DayIndex++;
            if (DayIndex < DaysInSpan && GameCalendar.IsNight(DayIndex) != Asleep)
            {
                Asleep = !Asleep;
                SleepChanged?.Invoke(Asleep);
            }

            DayPassed?.Invoke(passed);
        }

        private bool Finish()
        {
            _session.CompleteSpan();
            Done = true;
            _onComplete?.Invoke();
            return true;
        }
    }
}
