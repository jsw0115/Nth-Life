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
