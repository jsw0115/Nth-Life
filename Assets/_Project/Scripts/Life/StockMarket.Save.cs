using System;
using NthLife.DataModels;

namespace NthLife.Life
{
    /// <summary>
    /// 주식 시장의 저장·불러오기 쪽이에요 (구현계획_저장 Task 4b, S8·S9·S15, 결정 382). 계획(<c>PlanYear</c>)을 다시 뽑지
    /// 않고 저장한 값을 그대로 되살려요. 소문이 없음은 코드의 값(-1)이고, 힌트가 없으면 해 계획 전의 값으로 돌아가요.
    /// </summary>
    public sealed partial class StockMarket
    {
        /// <summary>시장 상태를 저장 칸에 담아요.</summary>
        public StockSaveData ToSave()
        {
            var data = new StockSaveData
            {
                recovery_left = _recoveryLeft,
                month = Month,
                crash_year = CrashYear,
                rumor_stock = RumorStock,
                rumor_up = RumorUp,
                rumor_day = RumorDay,
                has_hint = Hint != null,
                hint_sector = Hint != null ? (int)Hint.Sector : 0,
                hint_up = Hint != null && Hint.Up,
                realized_gain = RealizedGain,
            };
            CopyArrays(this, data, true);
            return data;
        }

        /// <summary>
        /// 저장한 상태로 되살려요. 무작위를 뽑지 않아요. 길이·가격·주 수·달·소문·힌트가 맞지 않으면 ArgumentException이고
        /// 그때는 아무것도 바꾸지 않아요 (S9).
        /// </summary>
        public void Restore(StockSaveData data)
        {
            if (data == null)
            {
                throw new ArgumentNullException(nameof(data));
            }

            CheckSave(data);
            CopyArrays(this, data, false);
            _recoveryLeft = data.recovery_left;
            Month = data.month;
            CrashYear = data.crash_year;
            RumorStock = data.rumor_stock;
            RumorUp = data.rumor_up;
            RumorDay = data.rumor_day;
            Hint = data.has_hint ? new StockHint((StockSector)data.hint_sector, data.hint_up) : DefaultHint();
            RealizedGain = data.realized_gain;
        }

        // 고정 길이 배열 여섯을 시장에서 저장 칸으로(toSave), 또는 저장 칸에서 시장으로 옮겨요.
        private static void CopyArrays(StockMarket market, StockSaveData data, bool toSave)
        {
            Copy(market._start, data.start, toSave);
            Copy(market._target, data.target, toSave);
            Copy(market._cost, data.cost, toSave);
            Copy(market._move, data.move, toSave);
            Copy(market._shares, data.shares, toSave);
            Copy(market._closed, data.closed, toSave);
        }

        private static void Copy<T>(T[] market, T[] saved, bool toSave)
        {
            Array.Copy(toSave ? market : saved, toSave ? saved : market, market.Length);
        }

        private static void CheckSave(StockSaveData data)
        {
            bool sized = data.start != null && data.start.Length == FinanceRules.StockCount
                && data.target != null && data.target.Length == FinanceRules.StockCount
                && data.cost != null && data.cost.Length == FinanceRules.StockCount
                && data.move != null && data.move.Length == FinanceRules.StockCount
                && data.shares != null && data.shares.Length == FinanceRules.StockCount
                && data.closed != null && data.closed.Length == FinanceRules.StockCount * (MonthsInYear + 1);
            if (!sized || !CheckValues(data) || !CheckPlan(data))
            {
                throw new ArgumentException("주식 세이브의 길이·가격·주 수·달·소문·힌트가 맞지 않아요.", nameof(data));
            }
        }

        // 가격은 가장 싼 값 이상, 주 수·산 값은 0 이상이고 다 팔면 산 값도 0이에요. 움직임은 유한한 수예요.
        private static bool CheckValues(StockSaveData data)
        {
            for (int i = 0; i < FinanceRules.StockCount; i++)
            {
                bool prices = data.start[i] >= FinanceRules.MinPrice && data.target[i] >= FinanceRules.MinPrice;
                bool held = data.shares[i] > 0 ? data.cost[i] >= 0 : data.shares[i] == 0 && data.cost[i] == 0;
                bool move = !double.IsNaN(data.move[i]) && !double.IsInfinity(data.move[i]);
                if (!prices || !held || !move || !CheckClosed(data, i))
                {
                    return false;
                }
            }

            return true;
        }

        // 닫은 달(1~Month)의 달말 가격은 가장 싼 값 이상이고, 나머지 칸은 0 이상이에요 (해가 바뀌면 지난 값이 남아요).
        private static bool CheckClosed(StockSaveData data, int i)
        {
            for (int m = 0; m <= MonthsInYear; m++)
            {
                long price = data.closed[i * (MonthsInYear + 1) + m];
                bool closed = m >= 1 && m <= data.month;
                if (price < 0 || (closed && price < FinanceRules.MinPrice))
                {
                    return false;
                }
            }

            return true;
        }

        // 달·회복·소문·힌트: 소문은 기업 번호와 날이 함께 있거나 함께 없고(-1), 폭락 해에는 없어요.
        private static bool CheckPlan(StockSaveData data)
        {
            bool time = data.month >= 0 && data.month <= MonthsInYear
                && data.recovery_left >= 0 && data.recovery_left <= FinanceRules.RecoveryYears;
            bool rumorStock = data.rumor_stock >= -1 && data.rumor_stock < FinanceRules.StockCount;
            bool rumorDay = data.rumor_day >= -1 && data.rumor_day < GameCalendar.DaysInYear;
            bool rumor = rumorStock && rumorDay && (data.rumor_stock < 0) == (data.rumor_day < 0)
                && (!data.crash_year || data.rumor_stock < 0);
            bool hint = !data.has_hint || Enum.IsDefined(typeof(StockSector), data.hint_sector);
            return time && rumor && hint;
        }
    }
}
