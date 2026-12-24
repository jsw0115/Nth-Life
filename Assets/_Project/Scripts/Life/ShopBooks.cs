using System;
using System.Collections.Generic;
using NthLife.Core;

namespace NthLife.Life
{
    /// <summary>
    /// 가게 한 판의 장부예요 (게시판 13). 달마다 Month, 해가 끝나면 CloseYear를 불러요. 돈을 옮기는 일은 부르는 쪽이 해요.
    /// </summary>
    public sealed class ShopBooks
    {
        private readonly List<long> _years = new List<long>();

        /// <summary>종류, 자리 운, 자리로 만들어요.</summary>
        public ShopBooks(ShopKind kind, double placeLuck, ShopSpot spot = ShopSpot.Commercial)
        {
            Kind = kind;
            PlaceLuck = placeLuck;
            Spot = spot;
        }

        /// <summary>가게 종류예요.</summary>
        public ShopKind Kind { get; }

        /// <summary>자리 운이에요 (1이 보통). 문을 열 때 정해지고 안 바뀌어요.</summary>
        public double PlaceLuck { get; }

        /// <summary>자리예요 (결정 701). 문을 열 때 고르고 안 바뀌어요.</summary>
        public ShopSpot Spot { get; }

        /// <summary>단계예요 (0 작은 가게 ~ 3 브랜드).</summary>
        public int Stage { get; set; }

        /// <summary>단골 수예요.</summary>
        public int Regulars { get; set; }

        /// <summary>올해 순이익이에요.</summary>
        public long YearProfit { get; set; }

        /// <summary>지난달이 불경기였는지예요.</summary>
        public bool Slump { get; private set; }

        /// <summary>이어진 적자 달 수예요.</summary>
        public int LossStreak { get; private set; }

        /// <summary>[더 버티기]·[가게 접기]를 아직 안 골랐는지예요.</summary>
        public bool LossCard { get; private set; }

        /// <summary>가게를 접었는지예요.</summary>
        public bool Closed { get; private set; }

        /// <summary>끝난 해마다의 순이익이에요 (해 수 = 장사한 햇수).</summary>
        public IReadOnlyList<long> Years => _years;

        /// <summary>문을 열어요. 자리 운을 뽑아요.</summary>
        public static ShopBooks Open(ShopKind kind, IRandom random, ShopSpot spot = ShopSpot.Commercial)
        {
            double place = ShopRules.Of(kind).Place;
            // 저장에 담는 자리(10억분의 1)까지만 써서 되살린 판과 같게 해요.
            return new ShopBooks(kind, Math.Round(1 + place * (2 * random.NextDouble() - 1), 9), spot);
        }

        /// <summary>
        /// 불경기와 흔들림을 차례로 뽑아(난수 두 번) 한 달 순이익을 셈해요. 올해 순이익·단골·적자 달은 안 바꿔요 (병역 해,
        /// 결정 698).
        /// </summary>
        public long Roll(int ability, IRandom random)
        {
            Slump = ShopRules.Slumps(Slump, random.NextDouble());
            return ShopRules.Profit(Kind, Stage, PlaceLuck, ability, Slump, random.NextDouble(), Spot);
        }

        /// <summary>한 달 장사를 해서 장부에 적어요. 순이익(적자는 음수)을 돌려줘요.</summary>
        public long Month(int ability, IRandom random)
        {
            long profit = Roll(ability, random);
            YearProfit += profit;
            Regulars = Math.Max(0, Regulars + (profit >= 0 ? 1 : -1));
            LossStreak = profit < 0 ? LossStreak + 1 : 0;
            if (LossStreak >= ShopRules.AskMonths)
            {
                LossStreak = 0;
                LossCard = true;
            }

            return profit;
        }

        /// <summary>저장한 값을 되살려요. 단계·단골·올해 순이익은 속성으로 넣어요.</summary>
        public void Restore(bool slump, int lossStreak, bool lossCard, bool closed, IEnumerable<long> years)
        {
            Slump = slump;
            LossStreak = lossStreak;
            LossCard = lossCard;
            Closed = closed;
            _years.Clear();
            _years.AddRange(years);
        }

        /// <summary>[더 버티기]예요. 적자 달을 처음부터 다시 세요.</summary>
        public void KeepOpen() => LossCard = false;

        /// <summary>가게를 접어요.</summary>
        public void Close()
        {
            LossCard = false;
            Closed = true;
        }

        /// <summary>
        /// 한 해를 마쳐요. 단골·지난해 순이익·쓸 수 있는 돈(funds: 가진 돈 + 예금 + 주식, 결정 702)이 되면 한 단계 넓히고,
        /// 넓히는 데 든 돈을 돌려줘요 (없으면 0).
        /// </summary>
        public int CloseYear(long funds)
        {
            long profit = YearProfit;
            _years.Add(profit);
            YearProfit = 0;
            if (Stage + 1 >= ShopRules.StageCount)
            {
                return 0;
            }

            ShopStage next = ShopRules.StageOf(Stage + 1);
            if (Regulars < next.Regulars || profit < next.MonthlyProfit * 12L || funds < next.Cost)
            {
                return 0;
            }

            Stage++;
            return next.Cost;
        }
    }
}
