using System;
using NthLife.Core;

namespace NthLife.Life
{
    /// <summary>
    /// 해 계획(PlanYear)과 결산(SettleYear)이에요. 해 시작 뽑기는 21번 고정이에요 (M19):
    /// 폭락 1 → 업종 뉴스 5 → 기업 10 → 소문(기업·결과·날) 3 → 힌트(업종·맞음) 2. 쓰지 않는 값도 뽑아요.
    /// </summary>
    public sealed partial class StockMarket
    {
        private const int StockSectorCount = 5;

        /// <summary>
        /// 올해를 정해요. 폭락이면 모든 기업이 -35%, 아니면 기업 변동(-30%~+40%)에 업종 뉴스(-10%~+10%)를 더해요
        /// (결정 143, 인생 초안 5장; 고른 분포는 제안값). 소문 기업은 그 변동 대신 ±30%를 받아요 (결정 242).
        /// 폭락 다음 두 해는 모든 기업에 +20%를 더해요 (결정 372). 폭락 해에는 소문이 없어요 (RumorStock -1).
        /// </summary>
        public void PlanYear(IRandom random)
        {
            YearDraw draw = YearDraw.Read(random);
            CrashYear = draw.Crash < FinanceRules.CrashChance;
            bool boost = UpdateRecovery();
            PlanMoves(draw, boost);
            PlanRumor(draw, boost);
            PlanHint(draw);
            for (int i = 0; i < FinanceRules.StockCount; i++)
            {
                _target[i] = PriceAfter(_start[i], _move[i]);
            }
        }

        /// <summary>
        /// 연말 결산이에요. 결산 가격(목표, 내 회사는 성과 ±3% 더해서)이 다음 해 처음 가격이 되고 Month가 0이 돼요.
        /// 돌려주는 값은 가진 주식의 올해 변동률이에요 (없으면 0). 다음 PlanYear까지 목표는 처음 가격과 같아요.
        /// </summary>
        public double SettleYear(int employerIndex, int performance)
        {
            double percent = YearPercent(employerIndex, performance);
            for (int i = 0; i < FinanceRules.StockCount; i++)
            {
                _start[i] = SettlePrice(i, employerIndex, performance);
                _target[i] = _start[i];
                _move[i] = 0;
            }

            Month = 0;
            return percent;
        }

        /// <summary>SettleYear와 같은 변동률을 계산만 해요. 아무것도 바꾸지 않아요.</summary>
        public double PreviewYear(int employerIndex, int performance)
        {
            return YearPercent(employerIndex, performance);
        }

        private bool UpdateRecovery()
        {
            if (CrashYear)
            {
                _recoveryLeft = FinanceRules.RecoveryYears;
                return false;
            }

            if (_recoveryLeft <= 0)
            {
                return false;
            }

            _recoveryLeft--;
            return true;
        }

        private void PlanMoves(YearDraw draw, bool boost)
        {
            for (int i = 0; i < FinanceRules.StockCount; i++)
            {
                if (CrashYear)
                {
                    _move[i] = FinanceRules.CrashDrop;
                    continue;
                }

                double span = FinanceRules.YearHigh - FinanceRules.YearLow;
                double company = FinanceRules.YearLow + draw.Company[i] * span;
                double recovery = boost ? FinanceRules.RecoveryBoost : 0;
                _move[i] = company + NewsMove(draw, Companies[i].Sector) + recovery;
            }
        }

        private void PlanRumor(YearDraw draw, bool boost)
        {
            if (CrashYear)
            {
                RumorStock = -1;
                RumorDay = -1;
                RumorUp = false;
                return;
            }

            RumorStock = Pick(draw.RumorStock, FinanceRules.StockCount);
            RumorUp = draw.RumorResult >= FinanceRules.RumorDownChance;
            RumorDay = Pick(draw.RumorDay, GameCalendar.DaysInYear);
            double move = RumorUp ? FinanceRules.RumorMove : -FinanceRules.RumorMove;
            _move[RumorStock] = move + (boost ? FinanceRules.RecoveryBoost : 0);
        }

        private void PlanHint(YearDraw draw)
        {
            var sector = (StockSector)Pick(draw.HintSector, StockSectorCount);
            bool up = NewsMove(draw, sector) >= 0;
            bool correct = draw.HintCorrect < FinanceRules.NewspaperHit;
            Hint = new StockHint(sector, correct ? up : !up);
        }

        private double YearPercent(int employerIndex, int performance)
        {
            long before = 0;
            long after = 0;
            for (int i = 0; i < FinanceRules.StockCount; i++)
            {
                before += _shares[i] * _start[i];
                after += _shares[i] * SettlePrice(i, employerIndex, performance);
            }

            return before == 0 ? 0 : (double)after / before - 1;
        }

        private long SettlePrice(int i, int employerIndex, int performance)
        {
            double move = _move[i] + (i == employerIndex ? EmployerAdjust(performance) : 0);
            return PriceAfter(_start[i], move);
        }

        private static double EmployerAdjust(int performance)
        {
            if (performance >= FinanceRules.EmployerHigh)
            {
                return FinanceRules.EmployerMove;
            }

            return performance < FinanceRules.EmployerLow ? -FinanceRules.EmployerMove : 0;
        }

        private static long PriceAfter(long start, double move)
        {
            long price = (long)Math.Round(start * (1 + move), MidpointRounding.AwayFromZero);
            return Math.Max(FinanceRules.MinPrice, price);
        }

        private static double NewsMove(YearDraw draw, StockSector sector)
        {
            return (draw.News[(int)sector] * 2 - 1) * FinanceRules.NewsRange;
        }

        private static int Pick(double r, int count)
        {
            return Math.Min((int)(r * count), count - 1);
        }

        private sealed class YearDraw
        {
            public double Crash;
            public double[] News = new double[StockSectorCount];
            public double[] Company = new double[FinanceRules.StockCount];
            public double RumorStock;
            public double RumorResult;
            public double RumorDay;
            public double HintSector;
            public double HintCorrect;

            public static YearDraw Read(IRandom random)
            {
                var draw = new YearDraw { Crash = random.NextDouble() };
                for (int i = 0; i < draw.News.Length; i++)
                {
                    draw.News[i] = random.NextDouble();
                }

                for (int i = 0; i < draw.Company.Length; i++)
                {
                    draw.Company[i] = random.NextDouble();
                }

                draw.RumorStock = random.NextDouble();
                draw.RumorResult = random.NextDouble();
                draw.RumorDay = random.NextDouble();
                draw.HintSector = random.NextDouble();
                draw.HintCorrect = random.NextDouble();
                return draw;
            }
        }
    }
}
