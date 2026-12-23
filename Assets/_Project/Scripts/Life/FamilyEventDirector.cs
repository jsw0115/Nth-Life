using System;
using NthLife.Core;

namespace NthLife.Life
{
    /// <summary>대학 가족 이벤트예요. 청혼·결혼·출산은 졸업 뒤 설계에서 다뤄서 여기에는 없어요 (결정 323).</summary>
    public enum FamilyEvent
    {
        /// <summary>아무 일 없음.</summary>
        None,
        /// <summary>연애를 시작했어요.</summary>
        MetPartner,
        /// <summary>헤어졌어요.</summary>
        BrokeUp,
        /// <summary>헤어질 위기 (게시판 3-3-2).</summary>
        Crisis,
    }

    /// <summary>
    /// 한 번 굴릴 때마다 연애 시작이나 이별이 일어나는지 정해요. 연애 중이 아니면 만남만, 연애 중이면 이별만 판정해요
    /// (구현 계획 Task 6). 확률은 생성자로 받아요.
    /// </summary>
    public sealed class FamilyEventDirector
    {
        private readonly IRandom _random;
        private readonly double _meetChance;
        private readonly double _breakupChance;

        /// <summary>
        /// 난수와 만남·이별 확률로 만들어요.
        /// </summary>
        public FamilyEventDirector(IRandom random, double meetChance, double breakupChance)
        {
            _random = random;
            _meetChance = meetChance;
            _breakupChance = breakupChance;
        }

        /// <summary>지금 연애 중인지.</summary>
        public bool Dating { get; private set; }

        /// <summary>지금까지 헤어진 횟수.</summary>
        public int Breakups { get; private set; }

        /// <summary>
        /// 저장한 연애 상태로 되살려요 (구현계획_저장 Task 3a). 무작위를 굴리지 않고 값만 넣어요. 이별 횟수가 음수면
        /// ArgumentOutOfRangeException(ArgumentException)이에요 (S9).
        /// </summary>
        public void Restore(bool dating, int breakups)
        {
            if (breakups < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(breakups), breakups, "이별 횟수는 0 이상이어야 해요.");
            }

            Dating = dating;
            Breakups = breakups;
        }

        /// <summary>헤어져요.</summary>
        public void BreakUp()
        {
            Dating = false;
            Breakups++;
        }

        /// <summary>[괜찮아요] (게시판 3-3-1): 사귀지 않은 것으로 해요. 이별로 세지 않아요.</summary>
        public void Decline() => Dating = false;

        /// <summary>
        /// 한 번 굴려요. hold면 이별이 뽑혀도 바꾸지 않고 Crisis를 돌려줘요.
        /// </summary>
        public FamilyEvent Roll(bool hold = false, double breakupFactor = 1.0)
        {
            if (Dating)
            {
                if (_random.NextDouble() >= _breakupChance * breakupFactor)
                {
                    return FamilyEvent.None;
                }

                if (hold)
                {
                    return FamilyEvent.Crisis;
                }

                BreakUp();
                return FamilyEvent.BrokeUp;
            }

            if (_random.NextDouble() >= _meetChance)
            {
                return FamilyEvent.None;
            }

            Dating = true;
            return FamilyEvent.MetPartner;
        }
    }
}
