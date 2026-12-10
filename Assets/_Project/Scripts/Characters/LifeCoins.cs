using System;
using NthLife.DataModels;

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

        /// <summary>
        /// 이미 준 코인 기록으로 되살려요 (구현계획_저장 Task 3a). 받은 3년이면 <c>ForYears(3)</c>이 0이에요.
        /// 해 수가 음수면 ArgumentOutOfRangeException(ArgumentException)이에요 (S9).
        /// </summary>
        public LifeCoins(int paidYears, bool endingPaid)
        {
            if (paidYears < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(paidYears), paidYears, "준 해 수는 0 이상이어야 해요.");
            }

            _paidYears = paidYears;
            _endingPaid = endingPaid;
        }

        /// <summary>아직 아무것도 주지 않은 새 기록이에요.</summary>
        public LifeCoins()
        {
        }

        /// <summary>준 해 수와 엔딩 코인을 줬는지를 저장 칸에 담아요.</summary>
        public LifeCoinsSaveData ToSave()
        {
            return new LifeCoinsSaveData { paid_years = _paidYears, ending_paid = _endingPaid };
        }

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
