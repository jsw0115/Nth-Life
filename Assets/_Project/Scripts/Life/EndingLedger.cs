using System.Collections.Generic;

namespace NthLife.Life
{
    /// <summary>
    /// 채운 엔딩 장부예요 (결정 145·448). 카드에 답한 뒤에 <see cref="Record"/>로 적어요. 적은 엔딩은 다시 묻지 않고,
    /// 조건이 깨져도 잃지 않아요.
    /// </summary>
    public sealed class EndingLedger
    {
        private readonly List<EndingKind> _filled = new List<EndingKind>();

        /// <summary>적은 엔딩이에요. 우선순위 차례예요.</summary>
        public IReadOnlyList<EndingKind> Filled => _filled;

        /// <summary>지금 채웠고 아직 안 적은 엔딩이에요. 적지는 않아요.</summary>
        public IReadOnlyList<EndingKind> NewlyMet(EndingFacts f)
        {
            var met = new List<EndingKind>(EndingRules.Met(f));
            met.RemoveAll(_filled.Contains);
            return met;
        }

        /// <summary>엔딩을 적어요. 이미 적은 것은 넘어가요.</summary>
        public void Record(IEnumerable<EndingKind> kinds)
        {
            foreach (EndingKind kind in kinds)
            {
                if (!_filled.Contains(kind))
                {
                    _filled.Add(kind);
                }
            }

            _filled.Sort();
        }

        /// <summary>앨범에 남길 가장 앞선 엔딩이에요. 적은 것이 없으면 null이에요 (결정 441).</summary>
        public EndingKind? Best()
        {
            return _filled.Count > 0 ? _filled[0] : (EndingKind?)null;
        }
    }
}
