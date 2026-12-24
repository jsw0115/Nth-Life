using System;
using System.Collections.Generic;
using NthLife.Gauges;

namespace NthLife.Life
{
    /// <summary>가게 종류예요. 저장에 숫자로 적으니 새 값은 맨 끝에만 더해요.</summary>
    public enum ShopKind
    {
        Snack,
        Cafe,
        Workshop,
    }

    /// <summary>가게 자리예요 (결정 701). 저장에 숫자로 적으니 새 값은 맨 끝에만 더해요. 0(상가)은 예전 저장이에요.</summary>
    public enum ShopSpot
    {
        Commercial,
        Alley,
        Station,
    }

    /// <summary>가게 한 종류의 값이에요 (수치초안 8-1장 자영업 표, 원).</summary>
    public sealed class ShopInfo
    {
        /// <summary>화면 이름이에요.</summary>
        public string Name;

        /// <summary>장사에 쓰는 능력치예요 (결정 655).</summary>
        public GaugeType Ability;

        /// <summary>창업 자금이에요.</summary>
        public int Cost;

        /// <summary>작은 가게의 보통 달 매출이에요.</summary>
        public int Sales;

        /// <summary>매출에서 재료비가 차지하는 몫이에요.</summary>
        public double Material;

        /// <summary>월세·관리비·직원 월급을 더한 한 달 돈이에요.</summary>
        public int Rent;

        /// <summary>불경기에 줄어드는 매출 몫이에요.</summary>
        public double Slump;

        /// <summary>자리 운의 폭이에요. 문을 열 때 한 번 정해져요.</summary>
        public double Place;
    }

    /// <summary>가게 단계 하나의 값이에요. 뒤의 세 칸은 이 단계로 올라가는 조건이에요.</summary>
    public sealed class ShopStage
    {
        /// <summary>화면 이름이에요.</summary>
        public string Name;

        /// <summary>매출 배율이에요.</summary>
        public double Sales;

        /// <summary>월세 배율이에요.</summary>
        public double Rent;

        /// <summary>불경기 배율이에요.</summary>
        public double Slump;

        /// <summary>필요한 단골 수예요 (흑자 달 +1, 적자 달 -1).</summary>
        public int Regulars;

        /// <summary>필요한 지난해 한 달 평균 순이익이에요.</summary>
        public int MonthlyProfit;

        /// <summary>넓히는 돈이에요.</summary>
        public int Cost;
    }

    /// <summary>
    /// 자영업의 수치와 계산이에요 (게시판 13, 결정 655). tools/prototype_sim/career_calc.py의 Shop과 같은 식이에요.
    /// 모든 수치는 초안이에요.
    /// </summary>
    public static class ShopRules
    {
        /// <summary>창업 자금에서 빌리는 몫이에요.</summary>
        public const double LoanShare = 0.8;

        /// <summary>창업 대출을 갚는 달 수예요.</summary>
        public const int LoanMonths = 60;

        /// <summary>창업 대출의 연 금리예요.</summary>
        public const double LoanRate = 0.05;

        /// <summary>이만큼 이어서 적자면 계속할지 물어요.</summary>
        public const int AskMonths = 6;

        /// <summary>결산 때 나이(다음 해 나이)가 이 이상인 병역 전 주인은 입대를 미룰 수 없어요. 초안 (결정 697).</summary>
        public const int EnlistAge = 28;

        /// <summary>병역 해에 주인이 받는 흑자 몫(%)이에요. 초안 (결정 698).</summary>
        public const int ServicePercent = 30;

        /// <summary>한 해에 가게 사건 하나가 오는 수예요. 셋이라 한 해 6번이에요. 초안 (결정 699).</summary>
        public const int EventsPerKind = 2;

        /// <summary>단체 손님을 받으면 더 버는 몫(기본 월 매출의 %)이에요. 초안 (결정 700).</summary>
        public const int GroupPercent = 8;

        /// <summary>단체 손님의 체력 변화예요. 초안 (결정 700).</summary>
        public const int GroupStamina = -8;

        /// <summary>새 거래처를 찾아 아끼는 몫(기본 월 매출의 %)이에요. 초안 (결정 700).</summary>
        public const int SupplyPercent = 4;

        /// <summary>새 거래처를 찾는 멘탈 변화예요. 초안 (결정 700).</summary>
        public const int SupplyMental = -4;

        /// <summary>아르바이트생을 뽑는 돈이에요. 초안 (결정 700).</summary>
        public const int HireCost = 500_000;

        /// <summary>아르바이트생을 뽑으면 얻는 체력이에요. 초안 (결정 700).</summary>
        public const int HireStamina = 8;

        /// <summary>문을 열 때 정해지는 자리 운과 달마다의 순이익에 쓰는 흔들림 폭이에요.</summary>
        public const double Noise = 0.1;

        private const double AbilityStep = 0.002;
        private const double SlumpStart = 0.03;
        private const double SlumpStay = 0.75;
        private const double SalvageShare = 0.3;
        private const int BaseYears = 3;

        private static readonly ShopInfo[] s_kinds =
        {
            new ShopInfo
            {
                Name = "분식집", Ability = GaugeType.Technical, Cost = 20_000_000, Sales = 13_000_000,
                Material = 0.4, Rent = 4_800_000, Slump = 0.38, Place = 0.04,
            },
            new ShopInfo
            {
                Name = "카페", Ability = GaugeType.Language, Cost = 30_000_000, Sales = 15_000_000,
                Material = 0.35, Rent = 6_400_000, Slump = 0.4, Place = 0.08,
            },
            new ShopInfo
            {
                Name = "공방", Ability = GaugeType.Art, Cost = 15_000_000, Sales = 13_000_000,
                Material = 0.25, Rent = 6_100_000, Slump = 0.48, Place = 0.12,
            },
        };

        private static readonly ShopStage[] s_stages =
        {
            new ShopStage { Name = "작은 가게", Sales = 1.0, Rent = 1.0, Slump = 1.0 },
            new ShopStage { Name = "단골집", Sales = 1.35, Rent = 1.3, Slump = 0.9, Regulars = 36 },
            new ShopStage
            {
                Name = "2호점", Sales = 1.9, Rent = 1.85, Slump = 1.0, Regulars = 84,
                MonthlyProfit = 3_600_000, Cost = 20_000_000,
            },
            new ShopStage
            {
                Name = "브랜드", Sales = 2.5, Rent = 2.4, Slump = 0.9, Regulars = 168,
                MonthlyProfit = 4_900_000, Cost = 30_000_000,
            },
        };

        // 자리마다의 매출·월세 배율이에요. ShopSpot 차례(상가·골목·역세권)예요. 초안 · 결정 701
        private static readonly (double Sales, double Rent)[] s_spots = { (1.0, 1.0), (0.75, 0.68), (1.35, 1.45) };

        /// <summary>그 자리의 매출·월세 배율이에요.</summary>
        public static (double Sales, double Rent) SpotOf(ShopSpot spot) => s_spots[(int)spot];

        /// <summary>단계 수예요.</summary>
        public static int StageCount => s_stages.Length;

        /// <summary>최저임금의 한 달 환산액이에요. 생활비와 기준 월급의 하한이에요 (결정 655).</summary>
        public static int FloorPay => HiringRules.MinWageHourly * HiringRules.MonthlyHours;

        /// <summary>그 종류의 값이에요.</summary>
        public static ShopInfo Of(ShopKind kind) => s_kinds[(int)kind];

        /// <summary>그 단계(0부터)의 값이에요.</summary>
        public static ShopStage StageOf(int stage) => s_stages[stage];

        /// <summary>창업 대출 금액이에요.</summary>
        public static int Loan(ShopKind kind) => (int)Math.Round(Of(kind).Cost * LoanShare);

        /// <summary>창업 자금 가운데 내 돈이에요.</summary>
        public static int OwnCost(ShopKind kind) => Of(kind).Cost - Loan(kind);

        /// <summary>창업 대출의 한 달 납입액이에요.</summary>
        public static int Installment(int loan) => (int)HomeLoan.MonthlyPayment(loan, LoanRate, LoanMonths);

        /// <summary>접을 때 돌려받는 돈이에요.</summary>
        public static int Salvage(ShopKind kind) => (int)Math.Round(Of(kind).Cost * SalvageShare);

        /// <summary>빚이 창업 자금만큼 쌓였는지예요. 그러면 묻지 않고 접어요 (결정 655).</summary>
        public static bool OverDebt(ShopKind kind, long debt) => debt >= Of(kind).Cost;

        /// <summary>가게 업무함 사건인지예요 (결정 699).</summary>
        public static bool IsShopEvent(WorkEventKind kind) =>
            kind == WorkEventKind.GroupGuests || kind == WorkEventKind.SupplyPrice || kind == WorkEventKind.PartTimer;

        /// <summary>그 단계·자리의 기본 월 매출이에요. 운·능력·불경기는 안 봐요 (Ruling R6).</summary>
        public static int BaseSales(ShopKind kind, int stage, ShopSpot spot) =>
            (int)Math.Round(Of(kind).Sales * StageOf(stage).Sales * SpotOf(spot).Sales);

        /// <summary>
        /// 가게 사건을 하면 바뀌는 돈(원)과 게이지예요. late(업무함에서 늦게)면 이로운 값만 절반이에요 (E-02, 결정 700).
        /// </summary>
        public static (int money, GaugeType gauge, int change) EventEffect(WorkEventKind kind, int sales, bool late)
        {
            switch (kind)
            {
                case WorkEventKind.GroupGuests:
                    int earned = WorkRules.Gain(WorkRules.Share(sales, GroupPercent), late);
                    return (earned, GaugeType.Stamina, GroupStamina);
                case WorkEventKind.SupplyPrice:
                    int saved = WorkRules.Gain(WorkRules.Share(sales, SupplyPercent), late);
                    return (saved, GaugeType.Mental, SupplyMental);
                case WorkEventKind.PartTimer:
                    return (-HireCost, GaugeType.Stamina, WorkRules.Gain(HireStamina, late));
                default:
                    throw new ArgumentOutOfRangeException(nameof(kind), kind, "가게 사건이 아니에요.");
            }
        }

        /// <summary>
        /// 한 달 순이익이에요. roll은 0~1 난수로 흔들림을 정해요 (0.5면 흔들림 없음). 적자면 음수예요.
        /// </summary>
        public static long Profit(ShopKind kind, int stage, double placeLuck, int ability, bool slump, double roll,
            ShopSpot spot = ShopSpot.Commercial)
        {
            ShopInfo shop = Of(kind);
            ShopStage step = StageOf(stage);
            (double sales, double rent) = SpotOf(spot);
            double skill = placeLuck * (1 + (ability - 50) * AbilityStep);
            double wave = 1 + Noise * (2 * roll - 1);
            double cut = slump ? 1 - shop.Slump * step.Slump : 1;
            double margin = shop.Sales * step.Sales * sales * skill * wave * cut * (1 - shop.Material);
            return (long)Math.Round(margin - shop.Rent * step.Rent * rent);
        }

        /// <summary>이번 달이 불경기인지 뽑아요. 지난달이 불경기면 이어지기 쉬워요.</summary>
        public static bool Slumps(bool wasSlump, double roll) => roll < (wasSlump ? SlumpStay : SlumpStart);

        /// <summary>한 달 생활비예요. 순이익의 70%이고, 적게 벌거나 적자인 달에도 최저임금의 70%는 써요.</summary>
        public static int Living(long profit) => WorkRules.LivingCost((int)Math.Max(profit, FloorPay));

        /// <summary>병역 해의 한 달 내 몫이에요. 흑자의 <see cref="ServicePercent"/>%이고 적자 달은 0이에요 (결정 698).</summary>
        public static long ServicePay(long profit) => (long)Math.Round(Math.Max(0L, profit) * ServicePercent / 100.0);

        /// <summary>노후에 쓰는 기준 월급이에요: 마지막 세 해의 한 달 평균 순이익, 하한은 최저임금 월 환산액이에요.</summary>
        public static int BasePay(IReadOnlyList<long> yearProfits)
        {
            int from = Math.Max(0, yearProfits.Count - BaseYears);
            long sum = 0;
            for (int i = from; i < yearProfits.Count; i++)
            {
                sum += yearProfits[i];
            }

            long average = yearProfits.Count == 0 ? 0 : sum / (12 * (yearProfits.Count - from));
            return (int)Math.Max(FloorPay, average);
        }
    }
}
