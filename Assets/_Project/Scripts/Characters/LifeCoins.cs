namespace NthLife.Characters
{
    /// <summary>
    /// 한 인생에서 받는 코인이에요: 한 해를 마칠 때마다 조금, 엔딩에서 한 번 (결정 300). 같은 해를 두 번 주지 않아요.
    /// </summary>
    public sealed class LifeCoins
    {
        /// <summary>한 해를 마칠 때 (초안).</summary>
        public const int PerYear = 10;

        /// <summary>엔딩에서 (초안).</summary>
        public const int EndingBonus = 50;

        private int _paidYears;
        private bool _endingPaid;

        /// <summary>지금까지 마친 해 수를 받아 아직 주지 않은 해만큼의 코인을 돌려줘요.</summary>
        public int ForYears(int yearsDone)
        {
            if (yearsDone <= _paidYears)
            {
                return 0;
            }

            int coins = (yearsDone - _paidYears) * PerYear;
            _paidYears = yearsDone;
            return coins;
        }

        /// <summary>엔딩 코인. 두 번째부터는 0이에요.</summary>
        public int ForEnding()
        {
            if (_endingPaid)
            {
                return 0;
            }

            _endingPaid = true;
            return EndingBonus;
        }
    }
}
