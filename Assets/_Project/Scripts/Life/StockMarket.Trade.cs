using System;

namespace NthLife.Life
{
    /// <summary>
    /// 사고팔기예요. 지금 그래프 가격으로 거래하고, 산 값은 기업마다 합으로 들고 있다가
    /// 팔 때 산 값 × 판 수 ÷ 가진 수만큼 덜어요 (수수료·세금은 없어요, 제안).
    /// </summary>
    public sealed partial class StockMarket
    {
        /// <summary>돈(budget)으로 살 수 있는 만큼 사요. 쓴 돈을 돌려주고, 1주도 못 사면 0이에요.</summary>
        public long Buy(int i, long budget)
        {
            long price = Price(i);
            long count = Math.Min(budget / price, int.MaxValue - _shares[i]);
            if (budget <= 0 || count <= 0)
            {
                return 0;
            }

            long spent = count * price;
            _shares[i] += (int)count;
            _cost[i] += spent;
            return spent;
        }

        /// <summary>shares주를 팔아요 (가진 수보다 많으면 가진 만큼). 받은 돈을 돌려줘요.</summary>
        public long Sell(int i, int shares)
        {
            CheckIndex(i);
            int count = Math.Min(shares, _shares[i]);
            if (count <= 0)
            {
                return 0;
            }

            long received = count * Price(i);
            long cost = CostShare(_cost[i], count, _shares[i]);
            _shares[i] -= count;
            _cost[i] -= cost;
            RealizedGain += received - cost;
            return received;
        }

        // cost × count ÷ shares를 넘치지 않게 계산해요: 몫 × count에 나머지 × count ÷ shares를 더해요 (count <= shares).
        private static long CostShare(long cost, int count, int shares)
        {
            return cost / shares * count + cost % shares * count / shares;
        }

        /// <summary>가진 주식을 모두 팔고 받은 돈을 돌려줘요.</summary>
        public long SellAll()
        {
            long total = 0;
            for (int i = 0; i < FinanceRules.StockCount; i++)
            {
                total += Sell(i, _shares[i]);
            }

            return total;
        }
    }
}
