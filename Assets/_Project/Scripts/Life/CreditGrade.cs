using System;
using NthLife.DataModels;

namespace NthLife.Life
{
    /// <summary>신용 등급이 바뀐 결과예요. 끝(1·5)에 닿아 안 바뀌면 None이에요.</summary>
    public enum CreditChange
    {
        None,
        Down,
        Up,
    }

    /// <summary>
    /// 신용 등급(1~5, 1이 가장 좋아요)과 제때 갚은 연속 달 수예요 (결정 458, 인생 초안 4-2, 초안).
    /// 12달 연속 제때 갚으면 +1, 못 갚은 달은 −1이고, 학자금은 결산에서 모자라면 −1(연속 그대로)·다 갚으면 +1이에요.
    /// </summary>
    public sealed class CreditGrade
    {
        /// <summary>지금 등급이에요 (1~5). 처음은 3이에요.</summary>
        public int Grade { get; private set; } = HousingRules.StartGrade;

        /// <summary>연속으로 제때 갚은 달 수예요. 등급이 오르면 0으로 돌아가요.</summary>
        public int Streak { get; private set; }

        /// <summary>제때 갚은 달이에요. 12번째에 등급이 한 칸 오르고 연속은 0이 돼요.</summary>
        public CreditChange PaidOnTime()
        {
            Streak++;
            if (Streak < HousingRules.OnTimeMonths)
            {
                return CreditChange.None;
            }

            Streak = 0;
            return Raise();
        }

        /// <summary>주택·전세 대출을 못 갚은 달이에요. 연속이 0이 되고 등급이 한 칸 내려요.</summary>
        public CreditChange Missed()
        {
            Streak = 0;
            return Lower();
        }

        /// <summary>학자금을 결산에서 다 못 갚았어요. 등급이 한 칸 내리고 연속은 그대로예요 (결정 458).</summary>
        public CreditChange StudentLoanShort()
        {
            return Lower();
        }

        /// <summary>학자금을 다 갚았어요. 등급이 한 칸 올라요 (결정 458).</summary>
        public CreditChange StudentLoanCleared()
        {
            return Raise();
        }

        /// <summary>신용을 저장 칸에 담아요 (구현계획_주거 Task 5, <c>life.credit_grade</c>).</summary>
        public CreditSaveData ToSave()
        {
            return new CreditSaveData { grade = Grade, streak = Streak };
        }

        /// <summary>
        /// 저장한 신용으로 되살려요. 처음 그대로인 신용에만 되고(아니면 InvalidOperationException), 등급이 1~5 밖이거나 연속이
        /// 0~11 밖이면 ArgumentException이에요 (S9).
        /// </summary>
        public void Restore(CreditSaveData data)
        {
            Check(data);
            if (Grade != HousingRules.StartGrade || Streak != 0)
            {
                throw new InvalidOperationException("이미 쓴 신용에는 되살릴 수 없어요.");
            }

            Grade = data.grade;
            Streak = data.streak;
        }

        // 값이 맞는지만 봐요 (장부가 되살리기 전에 먼저 확인할 때도 써요).
        internal static void Check(CreditSaveData data)
        {
            if (data == null)
            {
                throw new ArgumentNullException(nameof(data));
            }

            bool grade = data.grade >= HousingRules.BestGrade && data.grade <= HousingRules.WorstGrade;
            bool streak = data.streak >= 0 && data.streak < HousingRules.OnTimeMonths;
            if (!grade || !streak)
            {
                throw new ArgumentException("신용 세이브의 등급이나 연속 달이 맞지 않아요.", nameof(data));
            }
        }

        private CreditChange Raise()
        {
            if (Grade <= HousingRules.BestGrade)
            {
                return CreditChange.None;
            }

            Grade--;
            return CreditChange.Up;
        }

        private CreditChange Lower()
        {
            if (Grade >= HousingRules.WorstGrade)
            {
                return CreditChange.None;
            }

            Grade++;
            return CreditChange.Down;
        }
    }
}
