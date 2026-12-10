using System;
using NthLife.Core;
using NthLife.DataModels;

namespace NthLife.Life
{
    /// <summary>복권 한 달 추첨 결과예요.</summary>
    public sealed class LotteryResult
    {
        /// <summary>이번에 추첨한 장 수.</summary>
        public int Tickets { get; }

        /// <summary>가장 높은 등수 (1~4, 모두 꽝이면 0).</summary>
        public int BestRank { get; }

        /// <summary>상금 합계(원).</summary>
        public long Prize { get; }

        /// <summary>등수별 장 수. 길이 5, 0번이 꽝이에요.</summary>
        public int[] RankCounts { get; }

        /// <summary>결과를 만들어요. rankCounts는 길이 5(0 꽝, 1~4등)예요.</summary>
        public LotteryResult(int tickets, int bestRank, long prize, int[] rankCounts)
        {
            Tickets = tickets;
            BestRank = bestRank;
            Prize = prize;
            RankCounts = rankCounts;
        }
    }

    /// <summary>
    /// 행운 복권이에요: 20세부터, 한 달 5장, 한 장 10,000원. 산 장은 월말에 한꺼번에 추첨해요
    /// (결정 140·153, 인생 초안 5-2). 돈은 이 클래스가 옮기지 않고 FinanceSession이 옮겨요. 값은 초안이에요.
    /// </summary>
    public sealed class LotteryBox
    {
        /// <summary>이번 달에 산 장 수. 추첨하면 0이 돼요.</summary>
        public int BoughtThisMonth { get; private set; }

        /// <summary>지금까지 산 장 수.</summary>
        public int BoughtTotal { get; private set; }

        /// <summary>지금까지 받은 상금 합계(원).</summary>
        public long TotalWon { get; private set; }

        /// <summary>나이·이번 달 장 수·가진 돈으로 한 장을 살 수 있는지.</summary>
        public bool CanBuy(int age, long money)
        {
            return age >= FinanceRules.LotteryMinAge
                && BoughtThisMonth < FinanceRules.TicketsPerMonth
                && money >= FinanceRules.TicketPrice;
        }

        /// <summary>한 장 샀다고 기록해요. 돈은 빼지 않아요. 한도가 찼으면 InvalidOperationException이에요.</summary>
        public void Buy()
        {
            if (BoughtThisMonth >= FinanceRules.TicketsPerMonth)
            {
                throw new InvalidOperationException("이번 달 복권 한도를 다 썼어요");
            }

            BoughtThisMonth++;
            BoughtTotal++;
        }

        /// <summary>산 장을 장마다 NextDouble() 한 번으로 추첨해요. 산 장이 없으면 null이고 난수를 쓰지 않아요.</summary>
        public LotteryResult Draw(IRandom random)
        {
            int tickets = BoughtThisMonth;
            if (tickets == 0)
            {
                return null;
            }

            var counts = new int[FinanceRules.RankOdds.Length + 1];
            for (int i = 0; i < tickets; i++)
            {
                counts[Rank(random.NextDouble())]++;
            }

            BoughtThisMonth = 0;
            var result = Summarize(counts);
            TotalWon += result.Prize;
            return result;
        }

        /// <summary>복권 기록을 저장 칸에 담아요 (구현계획_저장 Task 4b).</summary>
        public LotterySaveData ToSave() => new LotterySaveData
        {
            bought_this_month = BoughtThisMonth,
            bought_total = BoughtTotal,
            total_won = TotalWon,
        };

        /// <summary>
        /// 저장한 기록으로 되살려요. 장 수가 한도를 넘거나 음수면 ArgumentException이고 그때는 아무것도 바꾸지 않아요 (S9).
        /// </summary>
        public void Restore(LotterySaveData data)
        {
            if (data == null)
            {
                throw new ArgumentNullException(nameof(data));
            }

            bool month = data.bought_this_month >= 0 && data.bought_this_month <= FinanceRules.TicketsPerMonth;
            if (!month || data.bought_total < data.bought_this_month || data.total_won < 0)
            {
                throw new ArgumentException("복권 세이브의 장 수·상금이 맞지 않아요.", nameof(data));
            }

            BoughtThisMonth = data.bought_this_month;
            BoughtTotal = data.bought_total;
            TotalWon = data.total_won;
        }

        private static LotteryResult Summarize(int[] counts)
        {
            long prize = 0;
            int best = 0;
            int tickets = 0;
            for (int rank = counts.Length - 1; rank >= 0; rank--)
            {
                tickets += counts[rank];
                if (rank > 0 && counts[rank] > 0)
                {
                    prize += counts[rank] * FinanceRules.RankPrize[rank - 1];
                    best = rank;
                }
            }

            return new LotteryResult(tickets, best, prize, counts);
        }

        /// <summary>
        /// 0 이상 1 미만의 수 하나를 등수로 바꿔요 (0 꽝, 1~4등). 1등부터 확률을 차례로 더한 구간에 들어가는 등수예요
        /// (제안).
        /// </summary>
        public static int Rank(double r)
        {
            double edge = 0.0;
            for (int i = 0; i < FinanceRules.RankOdds.Length; i++)
            {
                edge += FinanceRules.RankOdds[i];
                if (r < edge)
                {
                    return i + 1;
                }
            }

            return 0;
        }
    }
}
