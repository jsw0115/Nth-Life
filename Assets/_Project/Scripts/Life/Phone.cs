using System;
using System.Collections.Generic;
using System.Linq;
using NthLife.Core;
using NthLife.DataModels;

namespace NthLife.Life
{
    /// <summary>핸드폰 메신저 글 하나예요 (게시판 3-5-1).</summary>
    public sealed class PhoneMessage
    {
        public const int NoReply = -1;

        /// <summary><see cref="PhoneTexts"/> 번호예요.</summary>
        public int Text { get; set; }
        public int Day { get; set; }
        public bool Read { get; set; }
        /// <summary>고른 답 번호. 안 골랐으면 <see cref="NoReply"/>예요.</summary>
        public int Reply { get; set; } = NoReply;
        /// <summary>이 글에 "읽씹이야?"가 한 번 왔는지예요.</summary>
        public bool Nagged { get; set; }
    }

    /// <summary>사진첩의 사진 종류예요. 정수로 저장해서 맨 끝에만 더해요 (게시판 3-5-5).</summary>
    public enum PhotoKind
    {
        Entrance,
        Festival,
        Graduation,
        FirstWork,
        Wedding,
        Baby,
        Promotion,
    }

    /// <summary>사진 한 장이에요. 그림은 저장하지 않고 종류와 나이만 남겨요.</summary>
    public readonly struct PhonePhoto
    {
        public PhonePhoto(PhotoKind kind, int age)
        {
            Kind = kind;
            Age = age;
        }

        public PhotoKind Kind { get; }
        public int Age { get; }
    }

    /// <summary>
    /// 핸드폰의 글·용돈 내역·모의 투자·사진이에요 (게시판 3-5). 벌점이나 보상은 없어요. 모의 투자는 가짜 돈이라
    /// <c>FinanceSession</c>을 쓰지 않고 시장만 따로 둬요. 가격은 씨앗과 지난 달 수로 다시 만들어요.
    /// 날 수·주기·금액은 모두 초안이에요.
    /// </summary>
    public sealed class Phone
    {
        public const int MessageMax = 30;
        public const int AllowanceMax = 12;
        public const int MessageGap = 15;
        public const int NagAfter = 3;
        public const int MarketMonthDays = 30;
        public const long MockStart = 1_000_000;
        public const long MockStep = 100_000;
        public const long SavingsGoal = 1_000_000;
        public const int FriendTaps = 55;

        private const int MessageFields = 5;
        private const int MarketMonthsMax = 12 * 20; // 학생 때만 흘러서 넘을 일이 없어요. 깨진 값만 막아요

        private readonly IRandom _seeds;
        private readonly List<PhoneMessage> _messages = new List<PhoneMessage>();
        private readonly List<int> _allowance = new List<int>();
        private readonly List<PhonePhoto> _photos = new List<PhonePhoto>();
        private int[] _shares = new int[FinanceRules.StockCount];
        private StockMarket _market;
        private SystemRandom _marketRandom;
        private int _seed;
        private int _months;
        private int _days;
        private long _spent; // 모의 투자에 쓴 돈 − 번 돈. 옛 세이브의 0이 "처음 그대로"예요
        private bool _traded; // 같은 값에 사고 다 팔면 위 값과 주 수가 0이라 따로 봐요

        public Phone(IRandom seeds)
        {
            _seeds = seeds ?? throw new ArgumentNullException(nameof(seeds));
        }

        /// <summary>오래된 글부터예요.</summary>
        public IReadOnlyList<PhoneMessage> Messages => _messages;
        public IReadOnlyList<int> Allowance => _allowance;
        public IReadOnlyList<PhonePhoto> Photos => _photos;
        public int Unread => _messages.Count(message => !message.Read);
        public int TapBest { get; private set; }
        /// <summary>모의 시장이 지난 달 수예요. 바뀌면 열린 주식 화면을 다시 그려요.</summary>
        public int Months => _months;
        public long Cash => MockStart - _spent;

        /// <summary>모의 투자를 한 번이라도 했는지예요.</summary>
        public bool Traded => _traded || _spent != 0 || _shares.Any(count => count > 0);

        /// <summary>학생 생활이 끝난 성적표 카드를 아직 확인하지 않았는지예요 (게시판 3-5-3).</summary>
        public bool ReportDue { get; set; }

        public StockMarket Market => _market ?? (_market = BuildMarket());

        public int Shares(int i) => _shares[i];

        /// <summary>가짜 돈과 가진 주식의 지금 값이에요.</summary>
        public long Value => Cash + Enumerable.Range(0, _shares.Length).Sum(i => _shares[i] * Market.Price(i));

        /// <summary>
        /// 하루를 보내요. 글이 오고, 학생이면 모의 시장이 흘러요. <paramref name="studying"/>은 연락처는 학생이 아닌데
        /// 학생 화면을 쓰는 판(자퇴)에 줘요.
        /// </summary>
        public void PassDay(PhoneStage stage, bool partner, bool child, bool studying = false)
        {
            _days++;
            Nag();
            if (_days % MessageGap == 0)
            {
                int[] pool = PhoneTexts.Pool(stage, partner, child);
                Add(pool[(_days / MessageGap - 1) % pool.Length]);
            }

            bool student = studying || stage == PhoneStage.High || stage == PhoneStage.University;
            if (student && _days % MarketMonthDays == 0)
            {
                StockMarket market = Market;
                Advance(market, _marketRandom);
                _months++;
            }
        }

        public void MarkRead() => _messages.ForEach(message => message.Read = true);

        public void Reply(PhoneMessage message, int option)
        {
            string[] replies = PhoneTexts.Replies(message.Text);
            if (message.Reply == PhoneMessage.NoReply && replies != null && option >= 0 && option < replies.Length)
            {
                message.Reply = option;
            }
        }

        public void AddAllowance(int amount)
        {
            if (amount <= 0)
            {
                return;
            }

            _allowance.Add(amount);
            if (_allowance.Count > AllowanceMax)
            {
                _allowance.RemoveAt(0);
            }
        }

        /// <summary>종류마다 처음 한 장만 남겨요. 새로 남겼으면 true예요.</summary>
        public bool AddPhoto(PhotoKind kind, int age)
        {
            if (_photos.Any(photo => photo.Kind == kind))
            {
                return false;
            }

            _photos.Add(new PhonePhoto(kind, age));
            return true;
        }

        public void RecordTaps(int count) => TapBest = Math.Max(TapBest, count);

        /// <summary>가짜 돈 10만 원어치를 사요. 1주도 못 사면 false예요.</summary>
        public bool Buy(int i)
        {
            long price = Market.Price(i);
            long count = Math.Min(Cash, MockStep) / price;
            if (count <= 0)
            {
                return false;
            }

            _shares[i] += (int)count;
            _spent += count * price;
            _traded = true;
            return true;
        }

        public bool Sell(int i)
        {
            if (_shares[i] == 0)
            {
                return false;
            }

            _spent -= _shares[i] * Market.Price(i);
            _shares[i] = 0;
            return true;
        }

        public void Save(LifeData life)
        {
            life.phone_days = _days;
            life.phone_messages = _messages.SelectMany(m => new[]
                { m.Text, m.Day, m.Read ? 1 : 0, m.Reply, m.Nagged ? 1 : 0 }).ToList();
            life.phone_allowance = new List<int>(_allowance);
            life.phone_photos = _photos.SelectMany(p => new[] { (int)p.Kind, p.Age }).ToList();
            life.phone_tap_best = TapBest;
            life.phone_seed = _seed;
            life.phone_months = _months;
            life.phone_spent = _spent;
            life.phone_shares = Traded ? _shares.ToList() : new List<int>();
            life.phone_report_due = ReportDue;
        }

        /// <summary>저장한 값으로 되살려요. 덤이라 읽을 수 없는 값은 버려요 (핸드폰 때문에 판을 버리지 않아요).</summary>
        public void Restore(LifeData life)
        {
            _days = Math.Max(0, life.phone_days);
            RestoreMessages(life.phone_messages);
            _allowance.Clear();
            _allowance.AddRange((life.phone_allowance ?? new List<int>()).Where(a => a > 0).Take(AllowanceMax));
            RestorePhotos(life.phone_photos);
            TapBest = Math.Max(0, life.phone_tap_best);
            RestoreStocks(life);
            ReportDue = life.phone_report_due;
        }

        private void RestoreStocks(LifeData life)
        {
            _seed = life.phone_seed;
            _months = Math.Max(0, Math.Min(life.phone_months, MarketMonthsMax));
            _spent = life.phone_spent;
            _traded = life.phone_shares != null && life.phone_shares.Count > 0; // 투자한 판만 주 수를 남겨요
            _shares = new int[FinanceRules.StockCount];
            for (int i = 0; life.phone_shares != null && i < Math.Min(life.phone_shares.Count, _shares.Length); i++)
            {
                _shares[i] = Math.Max(0, life.phone_shares[i]);
            }

            _market = null;
        }

        private void RestoreMessages(List<int> data)
        {
            _messages.Clear();
            for (int i = 0; data != null && i + MessageFields <= data.Count; i += MessageFields)
            {
                if (PhoneTexts.IsKnown(data[i]) && _messages.Count < MessageMax)
                {
                    _messages.Add(new PhoneMessage
                    {
                        Text = data[i], Day = data[i + 1], Read = data[i + 2] != 0,
                        Reply = data[i + 3] == 0 || data[i + 3] == 1 ? data[i + 3] : PhoneMessage.NoReply,
                        Nagged = data[i + 4] != 0,
                    });
                }
            }
        }

        private void RestorePhotos(List<int> data)
        {
            _photos.Clear();
            for (int i = 0; data != null && i + 1 < data.Count; i += 2)
            {
                if (Enum.IsDefined(typeof(PhotoKind), data[i]))
                {
                    AddPhoto((PhotoKind)data[i], data[i + 1]);
                }
            }
        }

        // 마지막으로 답을 기다리는 글에 한 번만 재촉해요.
        private void Nag()
        {
            PhoneMessage last = _messages.FindLast(m => PhoneTexts.Replies(m.Text) != null);
            if (last != null && PhoneTexts.Nags(last.Text) && last.Reply == PhoneMessage.NoReply && !last.Nagged
                && _days - last.Day >= NagAfter)
            {
                last.Nagged = true;
                Add(PhoneTexts.NagOf(last.Text));
            }
        }

        private void Add(int text)
        {
            _messages.Add(new PhoneMessage { Text = text, Day = _days });
            if (_messages.Count > MessageMax)
            {
                _messages.RemoveAt(0);
            }
        }

        private StockMarket BuildMarket()
        {
            if (_seed == 0)
            {
                _seed = 1 + _seeds.Next(int.MaxValue - 1);
            }

            _marketRandom = new SystemRandom(_seed);
            var market = new StockMarket();
            market.PlanYear(_marketRandom);
            for (int i = 0; i < _months; i++)
            {
                Advance(market, _marketRandom);
            }

            return market;
        }

        private static void Advance(StockMarket market, IRandom random)
        {
            if (market.Month >= 12)
            {
                market.SettleYear(-1, 0);
                market.PlanYear(random);
            }

            market.CloseMonth(random);
        }
    }
}
