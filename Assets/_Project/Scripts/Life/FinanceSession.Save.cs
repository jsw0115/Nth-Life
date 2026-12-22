using System;
using NthLife.Core;
using NthLife.DataModels;

namespace NthLife.Life
{
    /// <summary>
    /// 돈 세션의 저장·불러오기 쪽이에요 (구현계획_저장 Task 4b, S8·S9·S15, 결정 357·370). 예금·적금·복권·주식은 각자
    /// <c>ToSave</c>·<c>Restore</c>가 담고 되살려요. 컨트롤러가 들고 있는 당첨 카드 상금·돈 칩 글자(<c>lottery_prize</c>·
    /// <c>lottery_float</c>)는 Task 5a가 채워요. 돈 칩이 눌리는지는 직장의 사직 여부에서 다시 알 수 있어서 따로 안 담아요.
    /// </summary>
    public sealed partial class FinanceSession
    {
        /// <summary>돈 세션 상태를 저장 칸에 담아요 (<c>life.finance</c>, <c>has_finance</c>는 참이에요).</summary>
        public FinanceSaveData ToSave()
        {
            var data = new FinanceSaveData
            {
                has_finance = true,
                newspaper = Newspaper,
                newspaper_paid = NewspaperPaid,
                last_payout = LastPayout,
                deposit = Deposit.ToSave(),
                saving = Saving.ToSave(),
                lottery = Lottery.ToSave(),
                stock = Market.ToSave(),
                living_loan = LivingLoan.ToSave(),
                spending_level = SpendingLevel,
                child_helped = ChildHelped,
            };
            foreach (FinanceNews news in _news)
            {
                data.news.Add((int)news);
            }

            return data;
        }

        /// <summary>
        /// 저장한 값으로 돈 세션을 되살려요. 생성자와 달리 첫 해를 계획하지 않고 무작위를 하나도 뽑지 않아요. 저장한 시장 계획
        /// 그대로 이어져요. <c>has_finance</c>가 거짓이거나 값이 맞지 않으면 ArgumentException이에요 (S9).
        /// </summary>
        public static FinanceSession Resume(SchoolLifeSession school, IRandom random, FinanceSaveData data)
        {
            if (data == null)
            {
                throw new ArgumentNullException(nameof(data));
            }

            var session = new FinanceSession(school, random, false);
            session.Restore(data);
            return session;
        }

        // 새로 만든 세션에만 불러와요. 소식·금액·생활비 대출을 먼저 검사하고, 예금·적금·복권·주식은 각자 검사한 뒤 되살려요.
        private void Restore(FinanceSaveData data)
        {
            if (!data.has_finance || data.last_payout < 0 || !ValidSpending(data.spending_level))
            {
                throw new ArgumentException("돈 세션 세이브가 없거나 만기 금액·생활비 단계가 맞지 않아요.", nameof(data));
            }

            FinanceNews[] news = ReadNews(data);
            LivingLoanSaveData d = data.living_loan;
            LivingLoan living = LivingLoan.Restore(d.balance, d.rate, d.due_months, d.monthly, d.defaulted);
            Deposit.Restore(data.deposit);
            Saving.Restore(data.saving);
            Lottery.Restore(data.lottery);
            Market.Restore(data.stock);
            LivingLoan = living;
            (SpendingLevel, ChildHelped) = (data.spending_level, data.child_helped);
            Newspaper = data.newspaper;
            NewspaperPaid = data.newspaper_paid;
            LastPayout = data.last_payout;
            Array.ForEach(news, _news.Enqueue);
        }

        // 쌓인 소식 목록을 검사해서 종류로 바꿔요 (없음은 큐에 들어가지 않아요).
        private static FinanceNews[] ReadNews(FinanceSaveData data)
        {
            if (data.news == null)
            {
                throw new ArgumentException("돈 소식 목록이 없어요.", nameof(data));
            }

            var news = new FinanceNews[data.news.Count];
            for (int i = 0; i < news.Length; i++)
            {
                int kind = data.news[i];
                if (kind == (int)FinanceNews.None || !Enum.IsDefined(typeof(FinanceNews), kind))
                {
                    throw new ArgumentException("돈 소식 종류가 맞지 않아요.", nameof(data));
                }

                news[i] = (FinanceNews)kind;
            }

            return news;
        }
    }
}
