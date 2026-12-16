using System;
using System.Collections.Generic;
using System.Linq;
using NthLife.Core;
using NthLife.DataModels;
using NthLife.Gauges;

namespace NthLife.Life
{
    /// <summary>노후 카드에서 고르는 일이에요 (결정 440).</summary>
    public enum RetireActivity
    {
        HealthCare,
        Hobby,
        Grandchild,
        HomeRest,
    }

    /// <summary>한 묶음을 보낸 결과예요. 결과 카드에 보여 줘요.</summary>
    public sealed class BundleReport
    {
        public int FromAge { get; set; }

        public int ToAge { get; set; }

        public long MoneyChange { get; set; }

        public int HealthChange { get; set; }

        public int MentalChange { get; set; }

        /// <summary>묶음 동안 낸 생활비 합계(양수)예요 (결정 529). MoneyChange에 이미 들어 있어요.</summary>
        public long Living { get; set; }

        /// <summary>묶음 동안 받은 연금 합계(양수)예요. 생활비와 빼지 않고 따로 쌓아요. MoneyChange에 이미 들어 있어요.</summary>
        public long PensionPaid { get; set; }

        /// <summary>묶음 동안 받은 복권 상금 합계예요 (결정 508). MoneyChange에 이미 들어 있어요.</summary>
        public long LotteryPrize { get; set; }

        /// <summary>묶음 동안 입원 회복을 받았는지.</summary>
        public bool Hospital { get; set; }

        /// <summary>두 번째 0으로 끝났는지 (G9).</summary>
        public bool SecondZero { get; set; }

        /// <summary>묶음 동안 나온 자녀 쪽지예요 (나온 차례).</summary>
        public IReadOnlyList<(Child child, FamilyNote note)> Notes { get; set; }
    }

    /// <summary>
    /// 노후예요: 세 칸을 고르면 5년을 한 번에 계산해요 (구현계획_엔딩대물림 G7~G11, 결정 160·440). 돈은 날마다
    /// FinanceSession.PassDay를 그대로 돌려요. 가진 상태는 학교·돈 세션과 은퇴 직전 월급뿐이라 저장할 것은 그 월급이에요.
    /// </summary>
    public sealed class RetirementSession
    {
        private readonly SchoolLifeSession _school;
        private readonly FinanceSession _finance;
        private readonly int _lastPay;
        private readonly ChoiceData _rest;
        private readonly IRandom _random;
        private long _livingPaid;
        private long _pensionPaid;

        /// <summary>rest는 직장의 [집 쉬기](<see cref="WorkSession.RestId"/>), random은 자녀 결혼 굴림에 써요.</summary>
        public RetirementSession(
            SchoolLifeSession school, FinanceSession finance, int lastPay, ChoiceData rest, IRandom random)
        {
            _school = school ?? throw new ArgumentNullException(nameof(school));
            _finance = finance ?? throw new ArgumentNullException(nameof(finance));
            _lastPay = lastPay;
            _rest = rest ?? throw new ArgumentNullException(nameof(rest));
            _random = random ?? throw new ArgumentNullException(nameof(random));
        }

        /// <summary>65세 전이라 연금이 아직 없는지 (소득 공백).</summary>
        public bool GapNotice => _school.Age < RetirementRules.PensionAge;

        /// <summary>지금 받는 월 연금(원). 65세 전에는 0이에요.</summary>
        public int Pension => GapNotice ? 0 : (int)((long)_lastPay * RetirementRules.PensionPercent / 100);

        /// <summary>월 생활비(원): 은퇴 직전 월급의 70%예요 (결정 529). 연금과 달리 65세 전에도 나가요.</summary>
        public long Living => (long)_lastPay * RetirementRules.LivingPercent / 100;

        /// <summary>100세가 됐거나 두 번째 0이에요. 학교 세션의 저장 값만 봐서 다시 켜도 같아요.</summary>
        public bool Over => _school.Age >= RetirementRules.EndAge || _school.ZeroLimitReached;

        /// <summary>손주는 자녀가 결혼한(손주 쪽지가 나온) 뒤에만 고를 수 있어요.</summary>
        public bool CanPick(RetireActivity a) =>
            a != RetireActivity.Grandchild || _finance.Family.Children.Any(child => child.Married);

        /// <summary>
        /// 고른 세 칸으로 5년(100세나 두 번째 0이면 거기까지)을 보내요. 끝난 판이면 InvalidOperationException, 세 칸이
        /// 아니거나 고를 수 없는 일이 있으면 ArgumentException이고 아무것도 바꾸지 않아요.
        /// </summary>
        public BundleReport Pass(IReadOnlyList<RetireActivity> picks)
        {
            CheckPicks(picks);
            var notes = new List<(Child child, FamilyNote note)>();
            var report = new BundleReport { FromAge = _school.Age, Notes = notes };
            long money = _school.Money;
            int health = _school.Gauges.Get(GaugeType.Health);
            int mental = _school.Gauges.Get(GaugeType.Mental);
            long won = _finance.Lottery.TotalWon;
            (_livingPaid, _pensionPaid) = (0, 0);
            PassYears(picks, report, notes);
            report.Living = _livingPaid;
            report.PensionPaid = _pensionPaid;
            report.LotteryPrize = _finance.Lottery.TotalWon - won;
            report.ToAge = _school.Age;
            report.MoneyChange = _school.Money - money;
            report.HealthChange = _school.Gauges.Get(GaugeType.Health) - health;
            report.MentalChange = _school.Gauges.Get(GaugeType.Mental) - mental;
            return report;
        }

        private void CheckPicks(IReadOnlyList<RetireActivity> picks)
        {
            if (Over)
            {
                throw new InvalidOperationException("끝난 판은 더 보낼 수 없어요.");
            }

            if (picks == null || picks.Count != RetirementRules.PickCount || !picks.All(CanPick))
            {
                throw new ArgumentException("고를 수 있는 일 세 칸이 필요해요.", nameof(picks));
            }
        }

        // 쓰러졌던 것부터 회복하고 최대 다섯 해를 보내요. 끝난 판이 되면 거기서 멈춰요.
        private void PassYears(
            IReadOnlyList<RetireActivity> picks, BundleReport report, List<(Child child, FamilyNote note)> notes)
        {
            report.Hospital = _school.RecoverPendingHospital();
            for (var year = 0; year < RetirementRules.BundleYears && !Over; year++)
            {
                ZeroResult zero = PassYear(picks, notes);
                report.Hospital |= zero == ZeroResult.Hospital;
                report.SecondZero = zero == ZeroResult.EarlyEnd;
            }
        }

        // 한 해: 칸 4개 → 연말 돈 → 건강 감소와 고른 값 → 비혼 덤 → 범위 자르기와 0 판정.
        private ZeroResult PassYear(IReadOnlyList<RetireActivity> picks, List<(Child child, FamilyNote note)> notes)
        {
            int age = _school.Age;
            for (var i = 0; i < GameCalendar.SlotsPerYear; i++)
            {
                PassSlotDays(_school.SlotInYear);
                _school.PassRetiredSlot();
                notes.AddRange(_finance.PassChildSlot(_random));
            }

            SettleMoney();
            _school.Gauges.Add(GaugeType.Health, -RetirementRules.HealthDecay(age));
            foreach (RetireActivity pick in picks)
            {
                Do(pick);
            }

            _finance.YearEndHobby(); // 비혼의 덤 칸이에요 (결정 474). 여기서 범위를 잘라서 더하기를 다 한 뒤에 불러요.
            return _school.CheckRetiredZeros();
        }

        private void PassSlotDays(int slot)
        {
            for (var day = 0; day < GameCalendar.DaysIn(slot); day++)
            {
                bool payday = GameCalendar.Date(slot, day).day == WorkRules.PayDay;
                if (payday)
                {
                    PayPensionAndLiving(); // 월급처럼 먼저 정리하고, 남은 돈으로 그날 상환을 해요.
                }

                _finance.PassDay(slot, day, payday, retired: true);
            }
        }

        // 연금을 넣은 바로 뒤에 생활비를 빼요. 모자라면 일단 마이너스예요 (생활비 대출은 묶음 B).
        private void PayPensionAndLiving()
        {
            _school.AddMoney(Pension);
            _school.AddMoney(-Living);
            _pensionPaid += Pension;
            _livingPaid += Living;
        }

        // 연말 결산(이자·주가·집값)을 하고, 60달치 소식이 쌓이지 않게 비워요.
        private void SettleMoney()
        {
            _finance.Settle(string.Empty, 0);
            while (_finance.TakeNews() != FinanceNews.None)
            {
            }

            while (_finance.TakeHousingNote() != HousingNote.None)
            {
            }
        }

        private void Do(RetireActivity pick)
        {
            switch (pick)
            {
                case RetireActivity.HealthCare:
                    Buy(RetirementRules.CareCost, GaugeType.Health, RetirementRules.CareHealth);
                    break;
                case RetireActivity.Grandchild:
                    Buy(RetirementRules.GrandchildCost, GaugeType.Mental, RetirementRules.GrandchildMental);
                    break;
                case RetireActivity.Hobby:
                    _school.Gauges.Add(GaugeType.Mental, RetirementRules.HobbyMental);
                    break;
                default:
                    Rest();
                    break;
            }
        }

        // 돈이 모자라면 그해 그 칸은 없어요 (G7).
        private void Buy(int cost, GaugeType type, int gain)
        {
            if (_school.Money >= cost)
            {
                _school.AddMoney(-cost);
                _school.Gauges.Add(type, gain);
            }
        }

        // [집 쉬기] 효과에 지금 회복 덤(주거 + 결혼·비혼)을 더해요. 늘어나는 몫에만 붙어요.
        private void Rest()
        {
            foreach (GaugeType type in GaugeTypes.Survival)
            {
                int gain = _rest.effects.Get(type);
                int extra = gain > 0 ? gain * _school.RecoveryBonusPercent / 100 : 0;
                _school.Gauges.Add(type, gain + extra);
            }
        }
    }
}
