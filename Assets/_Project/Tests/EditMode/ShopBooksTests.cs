using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using NthLife.Gauges;
using NthLife.Characters;
using NthLife.Life;
using NUnit.Framework;

namespace NthLife.Tests
{
    /// <summary>
    /// 가게 장사 규칙이에요 (게시판 13, 결정 655). 수치와 결과가 tools/prototype_sim/career_calc.py(8-1장 나안)와 같아야 해요.
    /// 아래 긴 글자들은 그 스크립트의 Shop을 그대로 돌려 뽑은 무작위 수와 결과예요.
    /// </summary>
    public sealed class ShopBooksTests
    {
        private const string GrowDraws =
            "0.467498 0.438009 0.663306 0.484044 0.267355 0.367481 0.067217 0.673239 0.752014 0.848040 " +
            "0.074344 0.386257 0.061004 0.978886 0.860743 0.740866 0.005753 0.521842 0.456486 0.777928 " +
            "0.983585 0.307056 0.383372 0.615766 0.136184 0.881457 0.784201 0.615653 0.062026 0.530744 " +
            "0.602050 0.005855 0.993030 0.158280 0.998226 0.407083 0.477585 0.315612 0.766001 0.622609 " +
            "0.104990 0.210369 0.971670 0.770202 0.323547 0.872453 0.194173 0.856615 0.935835 0.316827 " +
            "0.523480 0.664954 0.691691 0.767833 0.869248 0.007734 0.390959 0.861064 0.661476 0.200591 " +
            "0.912810 0.246393 0.463040 0.012777 0.598090 0.474402 0.507253 0.474988 0.448564 0.364806 " +
            "0.785228 0.575679 0.942884 0.962763 0.329211 0.655117 0.753850 0.999561 0.540239 0.374078 " +
            "0.478574 0.646430 0.873312 0.200937 0.996207 0.888550 0.159725 0.602193 0.524770 0.123641 " +
            "0.552847 0.300611 0.019134 0.861784 0.740856 0.097488 0.642134 0.097839 0.511410 0.500990 " +
            "0.427846 0.798798 0.537647 0.814991 0.089936 0.844571 0.797160 0.892016 0.418576 0.423161 " +
            "0.080698 0.039111 0.402365 0.718843 0.032921 0.332550 0.319368 0.813233 0.033750 0.240917 " +
            "0.151675 0.426378 0.568302 0.274262 0.917739 0.317467 0.118411 0.061722 0.504703 0.697378 " +
            "0.617067 0.942626 0.937805 0.221763 0.812533 0.607068 0.909945 0.717624 0.459802 0.024562 " +
            "0.740027 0.376336 0.874184 0.742088 0.786177 0.016909 0.700245 0.435648 0.165774 0.461188 " +
            "0.465795 0.295770 0.602114 0.524979 0.261807 0.681858 0.681207 0.189019 0.940866 0.866373 " +
            "0.754171 0.590720 0.489318 0.118478 0.025009 0.796237 0.760881 0.045580 0.028427 0.850567 " +
            "0.383261 0.886648 0.230929 0.750617 0.904291 0.952700 0.086411 0.517634 0.831989 0.324465 " +
            "0.274563 0.147967 0.251299 0.673475 0.268680 0.934363 0.275603 0.762866 0.197742 0.731184 " +
            "0.420670 0.049640 0.138099";
        private const string GrowProfits =
            "3394490 2766091 2448459 3535276 2459771 2438599 3707835 2350912 3066254 3902793 2950217 " +
            "2557915 3586359 2440220 3297273 605026 610138 97838 381633 -268788 584008 2855271 2649947 " +
            "3827011 3172578 3439539 3721333 12601 3391585 3790469 3076655 216413 127031 69283 400553 " +
            "555682 2864261 3538189 3199175 3101308 3727782 3922825 2595276 3174625 3219185 2372148 " +
            "3517566 3360888 4497120 4318080 4553333 3594097 5109348 4298219 3574304 4263487 3471941 " +
            "4085664 3473717 3726374 4619011 5367694 3655106 4482748 4723493 5410685 5142286 5350995 " +
            "4386547 1147325 1336459 1212388 1091242 337750 760717 952899 473137 1064402 1430466 5017244 " +
            "4449787 3454987 5031620 3462312 4222556 3896179 5338880 3586544 5183972 3989666 3939822 " +
            "3977063 3991894 3825076 4302706 3697287";
        private const string GrowYears =
            "0,12,7050307 0,22,1958513 0,34,-3409881 1,46,4374316 1,58,15637588 1,70,28282792 " +
            "1,82,31133046 2,94,27519526";

        private const string AskDraws =
            "0.222215 0.737389 0.373825 0.410968 0.248220 0.576622 0.272729 0.202520 0.136457 0.838967 " +
            "0.759341 0.013292 0.816297 0.680686 0.937675 0.638630 0.568649 0.441505 0.827339 0.202367 " +
            "0.293101 0.580195 0.156076 0.487851 0.628494 0.672698 0.652605 0.515490 0.475814 0.751930 " +
            "0.928299 0.849397 0.763359 0.134109 0.474017 0.594013 0.476602 0.484158 0.823920 0.940624 " +
            "0.797798 0.582041 0.609756 0.407820 0.696410 0.292244 0.276280 0.531133 0.427599 0.884947 " +
            "0.278847 0.009214 0.133671 0.929829 0.303186 0.117496 0.316229 0.463265 0.845245 0.070604 " +
            "0.197247 0.366979 0.955878 0.213935 0.976671 0.886481 0.177360 0.836702 0.023745 0.893979 " +
            "0.346091 0.946286 0.116243";
        private const string AskProfits =
            "2863180 2624456 2671038 2412040 3595891 -337516 -199101 -619923 -324924 -934146 -1090404 " +
            "-551679 -524182 -725788 3917012 3603528 3053605 3058519 3718630 3668981 3311590 3476284 " +
            "2677786 2965383 2682665 -1115954 2728923 2753713 3759160 2527576 3969428 4008947 2489779 " +
            "2197819 2810469 2373620";
        private const string AskYears =
            "0,0,-16200497 0,10,-16790832 0,20,-16082959";

        private const string ForcedDraws =
            "0.013468 0.177594 0.743326 0.090740 0.466447 0.061188 0.099035 0.063925 0.271457 0.828711 " +
            "0.568059 0.128194 0.875212 0.374898 0.873829 0.006574 0.913374 0.089279 0.404667 0.154781 " +
            "0.226936 0.898180 0.813273 0.909099 0.888116 0.045677 0.001595 0.207024 0.114073 0.234955 " +
            "0.754228 0.001154 0.189802 0.441348 0.101898 0.202191 0.286933 0.271739 0.845261";
        private const string ForcedProfits =
            "3111208 2624801 1979350 2282253 2803307 3342898 3340469 -1154832 -1619540 -1781899 3234087 " +
            "3365568 1808173 2005768 3130361 -1815821 -1896122 -1727091 -1217053";
        private const string ForcedYears =
            "0,6,-4324640 0,5,-12921554";

        private const int Ability = 60; // 계산 스크립트의 능력
        private const int Months = 12;

        private static double[] Numbers(string text) =>
            text.Split(' ').Select(x => double.Parse(x, CultureInfo.InvariantCulture)).ToArray();

        // 8-1장 표의 "보통 달 (불경기 달)"이에요. 자리 운과 흔들림이 없고 능력 50이에요.
        [TestCase(ShopKind.Snack, 0, 3_000_000, 36_000)]
        [TestCase(ShopKind.Snack, 1, 4_290_000, 688_740)]
        [TestCase(ShopKind.Snack, 2, 5_940_000, 308_400)]
        [TestCase(ShopKind.Snack, 3, 7_980_000, 1_311_000)]
        [TestCase(ShopKind.Cafe, 0, 3_350_000, -550_000)]
        [TestCase(ShopKind.Cafe, 1, 4_842_500, 104_000)]
        [TestCase(ShopKind.Cafe, 2, 6_685_000, -725_000)]
        [TestCase(ShopKind.Cafe, 3, 9_015_000, 240_000)]
        [TestCase(ShopKind.Workshop, 0, 3_650_000, -1_030_000)]
        [TestCase(ShopKind.Workshop, 1, 5_232_500, -453_700)]
        [TestCase(ShopKind.Workshop, 2, 7_240_000, -1_652_000)]
        [TestCase(ShopKind.Workshop, 3, 9_735_000, -795_000)]
        public void MonthlyProfitTable(ShopKind kind, int stage, int normal, int slump)
        {
            Assert.That(ShopRules.Profit(kind, stage, 1.0, 50, false, 0.5), Is.EqualTo(normal));
            Assert.That(ShopRules.Profit(kind, stage, 1.0, 50, true, 0.5), Is.EqualTo(slump));
        }

        // 자리마다 매출·월세 배율이 달라요 (결정 701). 카페 작은 가게의 보통 달과 불경기 달이에요.
        [TestCase(ShopSpot.Alley, 2_960_500, 35_500)]
        [TestCase(ShopSpot.Commercial, 3_350_000, -550_000)]
        [TestCase(ShopSpot.Station, 3_882_500, -1_382_500)]
        public void SpotChangesSalesAndRent(ShopSpot spot, int normal, int slump)
        {
            Assert.That(ShopRules.Profit(ShopKind.Cafe, 0, 1.0, 50, false, 0.5, spot), Is.EqualTo(normal));
            Assert.That(ShopRules.Profit(ShopKind.Cafe, 0, 1.0, 50, true, 0.5, spot), Is.EqualTo(slump));
        }

        // 확장 조건의 지난해 순이익은 자리의 매출·월세로 번 돈이에요. 같은 가게라도 역세권만 2호점이 돼요.
        [TestCase(ShopSpot.Alley, 1)]
        [TestCase(ShopSpot.Commercial, 1)]
        [TestCase(ShopSpot.Station, 2)]
        public void ExpansionFollowsTheSpotProfit(ShopSpot spot, int stage)
        {
            var books = new ShopBooks(ShopKind.Cafe, 0.92, spot) { Stage = 1, Regulars = 84 };
            for (var month = 0; month < Months; month++)
            {
                books.Month(30, new ConstantRandom(0.5));
            }

            books.CloseYear(100_000_000);

            Assert.That(books.Stage, Is.EqualTo(stage));
        }

        [TestCase(ShopKind.Snack, 4_000_000, 16_000_000, 301_940, 6_000_000)]
        [TestCase(ShopKind.Cafe, 6_000_000, 24_000_000, 452_910, 9_000_000)]
        [TestCase(ShopKind.Workshop, 3_000_000, 12_000_000, 226_455, 4_500_000)]
        public void StartingMoney(ShopKind kind, int own, int loan, int installment, int salvage)
        {
            Assert.That(ShopRules.OwnCost(kind), Is.EqualTo(own));
            Assert.That(ShopRules.Loan(kind), Is.EqualTo(loan));
            Assert.That(ShopRules.Installment(ShopRules.Loan(kind)), Is.EqualTo(installment));
            Assert.That(ShopRules.Salvage(kind), Is.EqualTo(salvage));
        }

        [Test]
        public void EachKindHasItsOwnAbility()
        {
            Assert.That(Enum.GetValues(typeof(ShopKind)).Cast<ShopKind>().Select(k => ShopRules.Of(k).Ability),
                Is.EqualTo(new[] { GaugeType.Technical, GaugeType.Language, GaugeType.Art }));
        }

        [TestCase(3_000_000, 2_100_000)]
        [TestCase(2_000_000, 1_565_410)] // 최저임금 월 환산의 70%는 늘 써요
        [TestCase(-500_000, 1_565_410)]
        public void LivingCost(long profit, long living) =>
            Assert.That(ShopRules.Living(profit), Is.EqualTo(living));

        [Test]
        public void BasePayIsThreeYearAverageWithFloor()
        {
            Assert.That(ShopRules.BasePay(new List<long>()), Is.EqualTo(2_236_300));
            Assert.That(ShopRules.BasePay(new List<long> { 12_000_000 }), Is.EqualTo(2_236_300));
            Assert.That(ShopRules.BasePay(new List<long> { 999, 36_000_000, 48_000_000, 60_000_000 }),
                Is.EqualTo(4_000_000)); // 마지막 세 해만 봐요
        }

        // 한 판을 계산 스크립트와 같은 차례로 돌려요. 달마다 순이익이 같고, 해마다 단계·단골·남은 돈이 같아야 해요.
        // cash는 계산 스크립트의 "남은 돈"이에요 (해마다 4.5%, 마이너스면 5%가 붙어요).
        private static ShopBooks Replay(ShopKind kind, string draws, string profits, string years, int askMonth)
        {
            var random = new FakeRandom(Numbers(draws));
            double[] expected = Numbers(profits);
            string[] ends = years.Split(' ');
            ShopBooks books = ShopBooks.Open(kind, random);
            double cash = 0, saving = 0;
            for (var month = 1; month <= expected.Length; month++)
            {
                long profit = books.Month(Ability, random);
                Assert.That(profit, Is.EqualTo(expected[month - 1]).Within(12), $"{month}번째 달");
                Assert.That(books.LossCard, Is.EqualTo(month == askMonth), $"{month}번째 달 카드");
                books.KeepOpen();
                int due = month > ShopRules.LoanMonths ? 0 : ShopRules.Installment(ShopRules.Loan(kind));
                saving += profit - ShopRules.Living(profit) - due;
                if (ShopRules.OverDebt(kind, -(long)(cash + saving)))
                {
                    books.Close();
                    Assert.That(month, Is.EqualTo(expected.Length), "빚 때문에 접는 달");
                    saving += ShopRules.Salvage(kind);
                }

                if (month % 12 == 0 || books.Closed)
                {
                    cash = EndYear(books, cash, saving, ends[(month - 1) / 12]);
                    saving = 0;
                }
            }

            Assert.That(random.Remaining, Is.Zero, "문 열 때 한 번, 달마다 두 번만 뽑아요");
            return books;
        }

        private static double EndYear(ShopBooks books, double cash, double saving, string expected)
        {
            cash = cash * (cash > 0 ? 1.045 : 1.05) + saving;
            if (!books.Closed)
            {
                cash -= books.CloseYear((long)cash);
            }

            double[] end = Numbers(expected.Replace(',', ' '));
            Assert.That((books.Stage, books.Regulars), Is.EqualTo(((int)end[0], (int)end[1])));
            Assert.That(cash, Is.EqualTo(end[2]).Within(2000));
            return cash;
        }

        [Test]
        public void SnackShopGrowsLikeTheCalculator()
        {
            ShopBooks books = Replay(ShopKind.Snack, GrowDraws, GrowProfits, GrowYears, 0);
            Assert.That((books.Stage, books.Years.Count), Is.EqualTo((2, 8)));
        }

        [Test]
        public void SixLossMonthsAskOnce()
        {
            ShopBooks books = Replay(ShopKind.Cafe, AskDraws, AskProfits, AskYears, 11);
            Assert.That(books.Closed, Is.False);
        }

        [Test]
        public void DebtOfStartingCostCloses()
        {
            ShopBooks books = Replay(ShopKind.Workshop, ForcedDraws, ForcedProfits, ForcedYears, 0);
            Assert.That(books.Closed, Is.True);
        }

        [Test]
        public void ExpansionNeedsRegularsProfitAndCash()
        {
            var books = new ShopBooks(ShopKind.Cafe, 1.0) { Stage = 1, Regulars = 84, YearProfit = 43_200_000 };
            Assert.That(books.CloseYear(19_999_999), Is.Zero, "확장 비용 2,000만 원이 있어야 해요");
            books.YearProfit = 43_199_999;
            Assert.That(books.CloseYear(20_000_000), Is.Zero, "지난해 한 달 평균 360만 원");
            books.YearProfit = 43_200_000;
            Assert.That(books.CloseYear(20_000_000), Is.EqualTo(20_000_000));
            Assert.That((books.Stage, books.Years.Count), Is.EqualTo((2, 3)));
        }

        // 맨 위 단계가 자영업의 정점 엔딩이에요. 새 직업의 정점이라 "엔딩 수집가"에는 안 세요 (결정 656).
        [Test]
        public void BrandStageIsThePeakEnding()
        {
            var brand = new EndingFacts(Career.Shop, default, 4, 40, 0, 0, false);

            Assert.That(string.Join(" ", EndingRules.Met(brand)), Is.EqualTo("LocalBrand"));
            Assert.That(EndingRules.Met(new EndingFacts(Career.Shop, default, 3, 40, 0, 0, false)), Is.Empty);
            Assert.That(AchievementJudge.CollectorEndings, Does.Not.Contain("LocalBrand"));
        }
    }
}
