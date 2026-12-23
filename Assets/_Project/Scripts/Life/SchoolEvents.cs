using System;
using System.Collections.Generic;
using System.Linq;
using NthLife.Core;
using NthLife.Gauges;

namespace NthLife.Life
{
    /// <summary>학교 사건의 종류예요 (게시판 3-1). 저장에 번호로 남아서 새 종류는 맨 뒤에만 더해요.</summary>
    public enum SchoolEventKind
    {
        Exam,
        Class,
        GroupWork,
        Festival,
        Academy,
    }

    /// <summary>학교 사건 하나예요.</summary>
    public sealed class SchoolEvent
    {
        /// <summary>종류.</summary>
        public SchoolEventKind Kind { get; set; }

        /// <summary>그 학기 칸에서 뜨는 날.</summary>
        public int Day { get; set; }

        /// <summary>능력치를 올리는 고르기의 과목.</summary>
        public GaugeType Subject { get; set; }

        /// <summary>놓쳐서 "할 일"에 남았는지. 늦게 하면 보상이 절반이에요 (E-06).</summary>
        public bool Missed { get; set; }
    }

    /// <summary>고르기 하나의 보상이에요. 능력치는 한 번에 1까지예요 (E-07).</summary>
    public readonly struct SchoolReward
    {
        /// <summary>보상을 담아요.</summary>
        public SchoolReward(GaugeType? ability, int stamina, int mental, int money = 0)
        {
            Ability = ability;
            Stamina = stamina;
            Mental = mental;
            Money = money;
        }

        /// <summary>1 올리는 능력치. 없으면 null이에요.</summary>
        public GaugeType? Ability { get; }

        /// <summary>체력 변화.</summary>
        public int Stamina { get; }

        /// <summary>멘탈 변화.</summary>
        public int Mental { get; }

        /// <summary>받는 돈(원).</summary>
        public int Money { get; }

        /// <summary>늦게 한 일이에요: 받는 것만 절반(올림이라 능력치 +1은 그대로)이고 드는 것은 그대로예요 (E-06).</summary>
        public SchoolReward Halved() => new SchoolReward(Ability, Half(Stamina), Half(Mental), Half(Money));

        private static int Half(int value) => value > 0 ? (value + 1) / 2 : value;
    }

    /// <summary>
    /// 고교와 대학의 학기 칸에 뜨는 사건이에요 (게시판 2·3-1, 결정 580). 학기마다 두 번 뜨고, 안 누르면 "할 일"에 남았다가
    /// 그 학년이 끝나면 조용히 사라져요 (E-06). 방학·입원·재수 해에는 안 뜨고, 휴학·병역 해에는 마을의 날이 안 가서 안 떠요.
    /// 직장 사건과 따로 저장해요. 무작위도 따로 써서 다른 결과가 바뀌지 않아요. 값은 모두 초안이에요.
    /// </summary>
    public sealed class SchoolEvents
    {
        /// <summary>학기 칸에서 첫 사건이 뜨는 가장 이른 날.</summary>
        public const int FirstDay = 20;

        /// <summary>학기 끝 시험이 뜨는 날.</summary>
        public const int ExamDay = 90;

        /// <summary>마을에 떠 있는 날 수. 지나면 "할 일"로 가요.</summary>
        public const int ShowDays = 24;

        /// <summary>축제에서 음식을 팔아 버는 돈.</summary>
        public const int FestivalMoney = 20000;

        private const int FirstSpread = 40;
        private const int SavedFields = 4; // 종류, 날, 과목, 놓침

        private static readonly SchoolEventKind[] s_springPool =
        {
            SchoolEventKind.Class, SchoolEventKind.GroupWork, SchoolEventKind.Academy,
        };

        private readonly IRandom _random;
        private readonly List<SchoolEvent> _events = new List<SchoolEvent>();

        /// <summary>학교 진행과 따로 쓰는 무작위를 받아 만들어요.</summary>
        public SchoolEvents(IRandom random)
        {
            _random = random ?? throw new ArgumentNullException(nameof(random));
        }

        /// <summary>고른 사건 수예요 (게시판 34).</summary>
        public int Done { get; private set; }

        /// <summary>"할 일"에 남은 사건이에요.</summary>
        public IReadOnlyList<SchoolEvent> Missed => _events.FindAll(e => e.Missed);

        /// <summary>그 날 마을에 떠 있는 사건. 없으면 null이에요.</summary>
        public SchoolEvent Shown(int day) => _events.Find(e => !e.Missed && e.Day <= day && day < e.Day + ShowDays);

        /// <summary>
        /// 마을의 하루(passed, 칸 안 번호)가 지난 뒤에 불러요. 켜 둔 때와 꺼 둔 진행이 같이 써요. 학기 칸의 첫날에 새 사건을
        /// 정하고, 떠 있던 날이 지났거나 학기가 끝난 사건은 "할 일"로 보내요. 겨울방학 끝(학년 끝)에는 모두 비워요.
        /// </summary>
        public void PassDay(int passed, SchoolLifeSession school, SlotKind kind, bool covered = false)
        {
            int slot = school.SlotInYear;
            if (passed == 0 && slot % 2 == 0 && Attends(school) && (kind == SlotKind.Place || kind == SlotKind.Choice))
            {
                Plan(school, slot);
            }

            bool termEnd = passed >= GameCalendar.DaysIn(slot) - 1;
            if (termEnd && slot == GameCalendar.WinterSlot)
            {
                _events.Clear();
            }

            Age(passed, termEnd, covered);
        }

        // 24일은 마을에 보인 날만 세요. 능력치 말풍선이나 앞 사건에 가려진 날은 하루 밀려요 (게시판 2, 결정 580).
        private void Age(int passed, bool termEnd, bool covered)
        {
            SchoolEvent visible = covered ? null : Shown(passed);
            foreach (SchoolEvent e in _events)
            {
                if (e != visible && !e.Missed && e.Day <= passed && passed < e.Day + ShowDays)
                {
                    e.Day++;
                }

                e.Missed |= termEnd || e.Day + ShowDays <= passed + 1;
            }
        }

        /// <summary>고른 보상을 더하고 사건을 지워요. 이미 지운 사건이면 아무것도 안 하고 false예요.</summary>
        public bool Choose(SchoolEvent e, int option, SchoolLifeSession school)
        {
            SchoolReward reward = RewardOf(e, option);
            if (!_events.Remove(e))
            {
                return false;
            }

            if (reward.Ability.HasValue)
            {
                school.ClaimBubble(reward.Ability.Value);
            }

            Done++;
            WorkRules.AddSurvival(school, GaugeType.Stamina, reward.Stamina);
            WorkRules.AddSurvival(school, GaugeType.Mental, reward.Mental);
            school.AddMoney(reward.Money);
            return true;
        }

        /// <summary>그 종류의 고르기 수.</summary>
        public static int OptionCount(SchoolEventKind kind) => Rewards(kind, GaugeType.Language).Length;

        /// <summary>그 사건의 그 고르기가 주는 보상이에요. 놓친 사건은 절반이에요.</summary>
        public static SchoolReward RewardOf(SchoolEvent e, int option)
        {
            SchoolReward full = Rewards(e.Kind, e.Subject)[option];
            return e.Missed ? full.Halved() : full;
        }

        /// <summary>저장할 값이에요. 사건 하나가 숫자 네 개예요.</summary>
        public List<int> ToSave() =>
            _events.SelectMany(e => new[] { (int)e.Kind, e.Day, (int)e.Subject, e.Missed ? 1 : 0 }).ToList();

        /// <summary>저장한 값으로 되살려요. 읽을 수 없는 사건은 버려요 (사건 때문에 판을 버리지 않아요).</summary>
        public void Restore(List<int> data, int done = 0)
        {
            Done = Math.Max(0, done);
            _events.Clear();
            for (int i = 0; data != null && i + SavedFields <= data.Count; i += SavedFields)
            {
                var kind = (SchoolEventKind)data[i];
                var subject = (GaugeType)data[i + 2];
                if (Enum.IsDefined(typeof(SchoolEventKind), kind) && data[i + 1] >= 0
                    && Enum.IsDefined(typeof(GaugeType), subject) && GaugeTypes.IsAbility(subject))
                {
                    Add(kind, data[i + 1], subject, data[i + 3] == 1);
                }
            }
        }

        // 고르기 차례예요 (E-07로 줄인 3-1 표, 초안). 화면 글은 같은 차례로 SchoolEventPresenter에 있어요.
        private static SchoolReward[] Rewards(SchoolEventKind kind, GaugeType subject)
        {
            switch (kind)
            {
                case SchoolEventKind.Exam: // 밤새우기, 일찍 자기, 노트 빌리기
                    return Three(new SchoolReward(subject, -5, 0), Calm(0, 3), Calm(1, 1));
                case SchoolEventKind.Class: // 대답하기, 신호 보내기, 자는 척
                    return Three(new SchoolReward(subject, 0, 0), Calm(0, 2), Calm(2, 0));
                case SchoolEventKind.GroupWork: // 혼자 하기, 설득하기, 이름 빼기
                    return Three(new SchoolReward(subject, 0, -3), Calm(1, 1), Calm(0, 2));
                case SchoolEventKind.Festival: // 무대, 음식, 구경
                    return Three(Calm(-3, 5), new SchoolReward(null, 0, 0, FestivalMoney), Calm(0, 3));
                default: // 학원: 어려운 반(언어, 수리, 코딩), 맞는 반
                    return new[] { Hard(GaugeType.Language), Hard(GaugeType.MathScience), Hard(GaugeType.Coding), Calm(0, 2) };
            }
        }

        private static SchoolReward[] Three(SchoolReward a, SchoolReward b, SchoolReward c) => new[] { a, b, c };

        private static SchoolReward Calm(int stamina, int mental) => new SchoolReward(null, stamina, mental);

        private static SchoolReward Hard(GaugeType subject) => new SchoolReward(subject, 0, -2);

        private static bool Attends(SchoolLifeSession school) =>
            school.TownStage == "high" || school.TownStage == "university";

        // 한 해 안 0번 칸이 1학기, 2번 칸이 2학기예요. 앞 학기의 남은 사건은 "할 일"로 보내요.
        private void Plan(SchoolLifeSession school, int slot)
        {
            _events.ForEach(e => e.Missed = true);
            bool university = school.TownStage == "university";
            SchoolEventKind first = university ? SchoolEventKind.GroupWork
                : slot != 0 ? SchoolEventKind.Festival : s_springPool[_random.Next(s_springPool.Length)];
            Add(first, FirstDay + _random.Next(FirstSpread), Subject(school), false);
            Add(SchoolEventKind.Exam, ExamDay, Subject(school), false);
        }

        // 고교는 언어나 수리, 대학은 가장 높은 능력치예요.
        private GaugeType Subject(SchoolLifeSession school)
        {
            if (school.TownStage == "university")
            {
                return school.Gauges.HighestAbility();
            }

            return _random.Next(2) == 0 ? GaugeType.Language : GaugeType.MathScience;
        }

        private void Add(SchoolEventKind kind, int day, GaugeType subject, bool missed) =>
            _events.Add(new SchoolEvent { Kind = kind, Day = day, Subject = subject, Missed = missed });
    }
}
