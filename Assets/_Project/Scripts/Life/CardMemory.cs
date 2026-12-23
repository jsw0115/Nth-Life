using System;
using System.Collections.Generic;
using System.Linq;
using NthLife.DataModels;
using NthLife.Gauges;

namespace NthLife.Life
{
    /// <summary>
    /// 화면에 보이는 카드 칸(해마다 첫 뽑기)의 규칙이에요 (게시판 15·6, 91차 665). 특목고는 공부 칸을 학교 과목 카드에서 뽑고,
    /// 지난 카드 칸에 나온 보기는 빼요. 장소 칸에서 뒤로 뽑는 보기는 건드리지 않아요. 무작위를 뽑는 수는 그대로예요.
    /// </summary>
    public sealed class CardMemory
    {
        private const int SchoolFocus = 2; // 학교가 키우는 능력이 이 수 이하면 그 과목을 보장해요

        private readonly List<string> _last = new List<string>();

        /// <summary>카드를 마지막으로 뽑은 해 + 1. 0이면 아직이거나 옛 세이브예요.</summary>
        public int Year { get; private set; }

        /// <summary>지난 카드 칸의 보기 id예요.</summary>
        public IReadOnlyList<string> Last => _last;

        /// <summary>그 해의 지금 칸 뽑기가 카드 칸인지. 옛 세이브는 해의 첫 칸만 카드 칸으로 봐요.</summary>
        public bool IsCardDraw(int year, int slotInYear) => Year == 0 ? slotInYear == 0 : Year != year + 1;

        /// <summary>그 계열의 후보를 좁혀요. abilities는 그 칸에 보장할 학교 과목이고 없으면 null이에요.</summary>
        public List<ChoiceData> Narrow(string category, List<ChoiceData> pool, string[] abilities,
            Predicate<ChoiceData> canPay)
        {
            if (category == "study" && abilities != null && abilities.Length <= SchoolFocus)
            {
                List<ChoiceData> mine = pool.FindAll(c => abilities.Any(a => c.effects.Get(GaugeTypes.FromKey(a)) > 0));
                if (mine.Count > 0)
                {
                    List<ChoiceData> payable = mine.FindAll(canPay);
                    pool = payable.Count > 0 ? payable : mine;
                }
            }

            List<ChoiceData> rest = pool.FindAll(c => !_last.Contains(c.id));
            return rest.Count > 0 ? rest : pool;
        }

        /// <summary>카드 칸에 나온 보기를 적어요.</summary>
        public void Remember(int year, IEnumerable<ChoiceData> shown) => Restore(year + 1, shown.Select(c => c.id));

        /// <summary>저장한 값으로 되살려요. 새 인생은 (0, null)이에요.</summary>
        public void Restore(int year, IEnumerable<string> last)
        {
            Year = Math.Max(0, year);
            _last.Clear();
            _last.AddRange(last ?? Enumerable.Empty<string>());
        }
    }
}
