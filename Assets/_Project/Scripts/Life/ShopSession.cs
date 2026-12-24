using System;
using NthLife.Core;
using NthLife.DataModels;

namespace NthLife.Life
{
    /// <summary>가게 판의 상태예요. 저장에 숫자로 적으니 새 값은 맨 끝에만 더해요.</summary>
    public enum ShopState
    {
        /// <summary>아직 문을 안 열었어요.</summary>
        NotOpened,

        /// <summary>장사 중이에요.</summary>
        Open,

        /// <summary>접었고 그해가 아직 안 끝났어요. 벌지도 생활비를 쓰지도 않아요.</summary>
        Closed,

        /// <summary>접고 그해를 마쳤어요. 남은 창업 대출과 가게 빚은 다른 일을 하면서 갚아요.</summary>
        Left,

        /// <summary>가게 일이 끝났어요 (59세 이상에 접었거나 100세에 넘겼어요).</summary>
        Retired,
    }

    /// <summary>월급날 하루의 가게 셈이에요 (원).</summary>
    public struct ShopMonth
    {
        /// <summary>순이익이에요 (적자는 음수, 장사 중이 아니면 0). 병역 중에는 내 몫이에요.</summary>
        public long Profit;

        /// <summary>생활비예요.</summary>
        public int Living;

        /// <summary>창업 대출 납입액이에요.</summary>
        public long Installment;

        /// <summary>65세부터 받는 연금이에요 (93차 결정 677). 순이익과 따로라 기준 월급에 안 들어가요.</summary>
        public int Pension;
    }

    /// <summary>가게의 한 해 결산이에요.</summary>
    public sealed class ShopYearReport
    {
        /// <summary>올해 순이익 합계예요.</summary>
        public long Profit;

        /// <summary>넓히는 데 든 돈이에요. 안 넓혔거나 값이 없는 단계(단골집)면 0이에요.</summary>
        public int StageCost;

        /// <summary>학자금 이자와 상환이에요 (돈 세션이 신용을 볼 때 써요).</summary>
        public YearEndReport Student;
    }

    /// <summary>
    /// 자영업 한 판이에요 (게시판 13, 결정 655). 월급·승진·퇴직금이 없어 직장 세션과 따로예요. 돈은 0 아래로 내려가지 않고
    /// (무료 보기도 못 고르게 돼요) 모자란 돈은 가게 빚(연 5%)이 돼요. 화면은 모르고 무작위는 따로 받은 것만 써요.
    /// </summary>
    public sealed partial class ShopSession : IDisposable
    {
        /// <summary>공방 주인의 미술 공부 보기예요.</summary>
        public const string StudyArtId = "choice_work_study_art";

        private const string StudyPrefix = "choice_work_study_";

        private readonly SchoolLifeSession _school;
        private readonly IRandom _random;
        private readonly Func<FinanceSession> _finance;
        private readonly IRandom _eventRandom;
        private bool _attached;
        private int _startSlot;
        private int _months;

        /// <summary>
        /// 학교 세션, 학자금 장부, 가게 전용 무작위를 받아요. finance는 지금 돈 세션(없으면 null)이에요. 되살릴 때는 돈 세션이
        /// 가게보다 늦게 생겨서 쓸 때마다 물어요. eventRandom은 사건 날짜만 뽑고, 없으면 사건이 없어요 (결정 699).
        /// </summary>
        public ShopSession(SchoolLifeSession school, LoanLedger studentLoan, IRandom random,
            Func<FinanceSession> finance = null, IRandom eventRandom = null)
        {
            _school = school ?? throw new ArgumentNullException(nameof(school));
            StudentLoan = studentLoan ?? throw new ArgumentNullException(nameof(studentLoan));
            _random = random ?? throw new ArgumentNullException(nameof(random));
            _finance = finance;
            _eventRandom = eventRandom;
        }

        /// <summary>폐업·확장 판정에서 예금·주식을 깼을 때 알려요. 값은 마련한 돈이에요 (결정 702).</summary>
        public event Action<long> ReserveUsed;

        /// <summary>상태예요.</summary>
        public ShopState State { get; private set; }

        /// <summary>장사 장부예요. 문을 열기 전에는 null이에요.</summary>
        public ShopBooks Books { get; private set; }

        /// <summary>창업 대출이에요. 문을 열기 전에는 null이에요.</summary>
        public HomeLoan Startup { get; private set; }

        /// <summary>모자라서 진 가게 빚이에요.</summary>
        public long Debt { get; private set; }

        /// <summary>학자금 장부예요.</summary>
        public LoanLedger StudentLoan { get; }

        /// <summary>학자금을 갚는 비율(연봉의 5·10·20%)이에요 (93차 결정 687).</summary>
        public int RepayPercent { get; private set; } = WorkRules.DefaultRepayPercent;

        /// <summary>학교 세션이 가게에서 해를 보내는 중인지예요.</summary>
        public bool IsRunning => State == ShopState.Open || State == ShopState.Closed;

        /// <summary>가게 월급날을 한 번이라도 지났는지예요 ([돈] 말풀이).</summary>
        public bool HadPayday => _months > 0;

        /// <summary>[더 버티기]·[가게 접기]를 골라야 하는지예요.</summary>
        public bool LossCard => State == ShopState.Open && Books.LossCard;

        /// <summary>한 해가 끝나 결산할 차례인지예요.</summary>
        public bool YearEndPending => IsRunning && _school.IsYearComplete
            && Books.Years.Count < (_school.SlotsDone - _startSlot) / GameCalendar.SlotsPerYear;

        /// <summary>100세에 가게를 넘기면 받는 돈이에요: 기준 월급 × 장사한 햇수 (93차 결정 675).</summary>
        public long SalePrice => (long)LastPay * Books.Years.Count;

        /// <summary>노후에 쓰는 기준 월급이에요.</summary>
        public int LastPay => ShopRules.BasePay(Books.Years);

        /// <summary>남은 창업 대출과 가게 빚이에요. 순자산에서 빼요.</summary>
        public long Liabilities => (Startup?.Balance ?? 0) + Debt;

        /// <summary>창업 자금 가운데 내 돈이 있는지예요.</summary>
        public bool CanAfford(ShopKind kind) => _school.Money >= ShopRules.OwnCost(kind);

        /// <summary>가게를 열어요. 내 돈 20%를 내고 80%를 빌려요. 학교 세션은 일하는 해를 시작해요.</summary>
        public void Open(ShopKind kind, ShopSpot spot = ShopSpot.Commercial)
        {
            Require(State == ShopState.NotOpened && CanAfford(kind), "열 수 없는 가게예요.");
            _school.BeginWork();
            _school.AddMoney(-ShopRules.OwnCost(kind));
            Books = ShopBooks.Open(kind, _random, spot);
            int loan = ShopRules.Loan(kind);
            Startup = HomeLoan.Restore(
                loan, ShopRules.LoanRate, ShopRules.LoanMonths, ShopRules.Installment(loan), false);
            _startSlot = _school.SlotsDone;
            State = ShopState.Open;
            Attach();
            PlanEvents();
        }

        /// <summary>
        /// 하루가 지났어요. 월급날(25일)이면 장사·생활비·연금·창업 대출을 셈하고 돌려줘요. 아니거나 은퇴했으면 null이에요. 가게를
        /// 접은 해의 남은 달에도 생활비가 나가요 (93차 결정 690). 월급날이면 돈 세션의 월급날까지 지난 뒤
        /// <see cref="SettleDebt"/>를 불러요.
        /// </summary>
        public ShopMonth? PassDay(int slotInYear, int dayInSlot)
        {
            (_, int day) = GameCalendar.Date(slotInYear, dayInSlot);
            if (State == ShopState.NotOpened || State == ShopState.Retired || day != WorkRules.PayDay)
            {
                return null;
            }

            AccrueInterest();
            var month = new ShopMonth();
            if (IsRunning)
            {
                month.Profit = State == ShopState.Open ? Books.Month(Ability, _random) : 0;
                month.Living = ShopRules.Living(month.Profit);
                month.Pension = RetirementRules.PensionAt(_school.Age, LastPay);
                Move(month.Profit + month.Pension - month.Living);
            }

            month.Installment = PayStartup(Startup.Due);
            return month;
        }

        /// <summary>
        /// 병역 중에 하루가 지났어요 (결정 698, Ruling R5). 월급날이면 흑자의 30%를 받고 창업 대출만 내요 (생활비·연금 없음).
        /// 올해 순이익·단골·적자 달은 그대로예요. 아니면 null이에요. 월급날이면 <see cref="SettleDebt"/>를 불러요.
        /// </summary>
        public ShopMonth? PassServiceDay(int dayOfYear)
        {
            if (!IsRunning || GameCalendar.DateOfYear(dayOfYear).day != WorkRules.PayDay)
            {
                return null;
            }

            AccrueInterest();
            var month = new ShopMonth();
            if (State == ShopState.Open)
            {
                month.Profit = ShopRules.ServicePay(Books.Roll(Ability, _random));
                Move(month.Profit);
            }

            month.Installment = PayStartup(Startup.Due);
            return month;
        }

        /// <summary>
        /// 월급날의 마지막이에요: 남은 돈으로 가게 빚을 갚아요. 빚이 창업 자금만큼 남으면 예금·주식을 깨서 마저 갚고, 그래도
        /// 그만큼 남으면 접어요 (결정 702).
        /// </summary>
        public void SettleDebt()
        {
            Repay();
            if (State != ShopState.Open || !ShopRules.OverDebt(Books.Kind, Debt))
            {
                return;
            }

            Raise(Debt);
            Repay();
            if (ShopRules.OverDebt(Books.Kind, Debt))
            {
                Close();
            }
        }

        /// <summary>[더 버티기]예요.</summary>
        public void KeepOpen() => Books.KeepOpen();

        /// <summary>가게를 접어요. 창업 자금의 30%를 돌려받아 빚부터 갚아요.</summary>
        public void Close()
        {
            Require(State == ShopState.Open, "장사 중이 아니에요.");
            Books.Close();
            State = ShopState.Closed;
            Events.Clear(); // 접은 가게의 일은 두고 가요
            Inbox.Clear();
            _school.AddMoney(ShopRules.Salvage(Books.Kind));
            Repay();
        }

        /// <summary>지금 접으면 다시 취업하지 않고 은퇴하는지예요. 해 중간에 접으면 결산 때 한 살 더 먹어요.</summary>
        public bool ClosingRetires => _school.Age + (_school.IsYearComplete ? 0 : 1) >= WorkRules.RetireAge - 1;

        /// <summary>결산을 마친 해 끝에 접었으면 남은 달이 없어요. 바로 취업 준비(은퇴 나이면 은퇴)예요 (결정 655).</summary>
        public void LeaveAtYearEnd()
        {
            Require(State == ShopState.Closed && _school.IsYearComplete && !YearEndPending, "해 끝에 접은 가게가 아니에요.");
            Leave();
        }

        /// <summary>
        /// [가게 빚 갚기]예요 (결정 672, 93차 676). 가게 빚을 먼저, 그다음 남은 창업 대출을 amount와 가진 돈 안에서 갚고 갚은 돈을
        /// 돌려줘요.
        /// </summary>
        public long PayDebts(long amount)
        {
            long pay = Math.Max(0, Math.Min(Math.Min(amount, _school.Money), Liabilities));
            if (pay == 0)
            {
                return 0;
            }

            long debt = Math.Min(pay, Debt);
            Debt -= debt;
            Startup.PayOff(pay - debt);
            _school.AddMoney(-pay);
            return pay;
        }

        /// <summary>학자금 상환 비율을 정해요. 5·10·20만 돼요 (93차 결정 687).</summary>
        public void SetRepayPercent(int percent)
        {
            if (!WorkRules.IsRepayPercent(percent))
            {
                throw new ArgumentOutOfRangeException(nameof(percent), percent, "상환 비율은 5, 10, 20 중 하나예요.");
            }

            RepayPercent = percent;
        }

        /// <summary>결산 카드에 보여 줄 학자금 이자와 상환이에요. 아무것도 바꾸지 않아요.</summary>
        public YearEndReport PreviewStudentLoan()
        {
            int interest = (int)Math.Round(StudentLoan.Balance * StudentLoan.Rate);
            int balance = StudentLoan.Balance + interest;
            int wanted = WorkRules.RepayAmount(LastPay, RepayPercent);
            var report = new YearEndReport { Interest = interest };
            report.Repaid = (int)Math.Min(Math.Min(wanted, balance), Math.Max(0L, _school.Money));
            report.LoanLeft = balance - report.Repaid;
            report.RepayShort = report.Repaid < Math.Min(wanted, balance);
            return report;
        }

        /// <summary>한 해를 결산해요. 접은 해면 일하는 해를 끝내고, 100세면 가게를 넘겨요.</summary>
        public ShopYearReport Settle()
        {
            Require(YearEndPending, "결산할 해가 없어요.");
            var report = new ShopYearReport { Profit = Books.YearProfit, Student = SettleStudentLoan() };
            report.StageCost = Expand();
            if (State == ShopState.Closed)
            {
                Leave();
            }
            else if (_school.Age >= RetirementRules.EndAge)
            {
                SellNow();
            }

            Inbox.Clear(); // 남은 일은 새 해로 넘기지 않아요 (직장 결산과 같아요)
            PlanEvents();
            return report;
        }

        public void Dispose() => Detach();

        // 넓히는 조건은 가진 돈 + 예금 + 주식 값이에요. 가진 돈이 모자란 만큼만 깨요 (결정 702).
        // 마지막 해에는 바로 넘기고(SellNow) 넘기는 값은 단계를 안 봐서 넓히지 않아요.
        private int Expand()
        {
            bool grows = State == ShopState.Open && _school.Age < RetirementRules.EndAge;
            long reserve = _finance?.Invoke()?.Reserve ?? 0;
            int cost = Books.CloseYear(grows ? _school.Money + reserve : -1);
            if (cost > 0)
            {
                Raise(cost - _school.Money);
                _school.AddMoney(-cost);
            }

            return cost;
        }

        private void Raise(long need)
        {
            long raised = _finance?.Invoke()?.Raise(need) ?? 0;
            if (raised > 0)
            {
                ReserveUsed?.Invoke(raised);
            }
        }

        /// <summary>보기 거르기를 떼요.</summary>
        public void Detach()
        {
            if (_attached)
            {
                _school.SetChoiceFilter(null);
                _school.SlotCompleted -= OnSlotCompleted;
                _attached = false;
            }
        }

        /// <summary>가게 주인에게 나오는 보기인지예요: 공부는 가게에 맞는 하나, 야근·부업은 없어요. 취미는 다 나와요 (688).</summary>
        public bool Allows(ChoiceData choice)
        {
            string id = choice.id;
            if (id.StartsWith(StudyPrefix, StringComparison.Ordinal))
            {
                return id == StudyId;
            }

            return id != WorkSession.OvertimeId && !id.StartsWith(WorkSession.SideJobId, StringComparison.Ordinal);
        }

        private string StudyId
        {
            get
            {
                switch (ShopRules.Of(Books.Kind).Ability)
                {
                    case Gauges.GaugeType.Technical: return WorkSession.StudyTechnicalId;
                    case Gauges.GaugeType.Language: return WorkSession.StudyLanguageId;
                    default: return StudyArtId;
                }
            }
        }

        private int Ability => _school.Gauges.Get(ShopRules.Of(Books.Kind).Ability);

        private void Attach()
        {
            _school.SetChoiceFilter(Allows);
            _school.SlotCompleted += OnSlotCompleted;
            _attached = true;
        }

        // 지난 12달이 지날 때마다 남은 가게 빚에 한 해 이자가 붙어요 (계산 스크립트의 grow).
        private void AccrueInterest()
        {
            if (_months > 0 && _months % 12 == 0)
            {
                Debt += (long)Math.Round(Debt * ShopRules.LoanRate);
            }

            _months++;
        }

        // 들어온 돈은 더하고, 나갈 돈은 가진 돈에서 내고 모자라면 가게 빚이 돼요.
        private void Move(long amount)
        {
            if (amount >= 0)
            {
                _school.AddMoney(amount);
                return;
            }

            long paid = Math.Min(_school.Money, -amount);
            _school.AddMoney(-paid);
            Debt += -amount - paid;
        }

        private void Repay()
        {
            long paid = Math.Max(0, Math.Min(Debt, _school.Money));
            _school.AddMoney(-paid);
            Debt -= paid;
        }

        private long PayStartup(long due)
        {
            Move(-due);
            Startup.Pay();
            return due;
        }

        private YearEndReport SettleStudentLoan()
        {
            YearEndReport report = PreviewStudentLoan();
            StudentLoan.AddInterest(StudentLoan.Rate);
            StudentLoan.Repay(report.Repaid);
            _school.AddMoney(-report.Repaid);
            return report;
        }

        // 100세에는 넘기는 값을 받고 남은 창업 대출과 가게 빚을 갚은 뒤 정산해요 (93차 결정 675). 버튼으로 갚을 때가 없어서요.
        private void SellNow()
        {
            _school.AddMoney(SalePrice);
            long left = Startup.Balance;
            Move(-left);
            Startup.PayOff(left);
            Repay();
            State = ShopState.Retired;
        }

        // 접은 해가 끝났어요. 다음 취준 해가 끝나면 60세가 되는 나이면 다시 취업하지 않고 바로 은퇴해요.
        private void Leave()
        {
            if (ClosingRetires)
            {
                State = ShopState.Retired; // 남은 빚은 [가게 빚 갚기]로 갚아요 (672, 93차 690)
                return;
            }

            _school.EndWork();
            Detach();
            State = ShopState.Left;
        }

        private static void Require(bool ok, string message)
        {
            if (!ok)
            {
                throw new InvalidOperationException(message);
            }
        }
    }
}
