namespace NthLife.Life
{
    /// <summary>
    /// 성향 점수와 재능 횟수예요 (결정 44, 54).
    /// </summary>
    public sealed class Tendency
    {
        private const string Diligent = "diligent";
        private const string Free = "free";

        /// <summary>
        /// 성향 점수. +는 모범생 쪽, −는 자유로운 영혼 쪽이에요.
        /// </summary>
        public int Score { get; private set; }

        /// <summary>
        /// 예체능 계열을 고른 횟수예요.
        /// </summary>
        public int TalentCount { get; private set; }

        /// <summary>
        /// 보기의 tendency 값으로 성향을 움직여요. category로 판단하지 않아요 (기술 설계 6장).
        /// </summary>
        public void Move(string tendency)
        {
            if (tendency == Diligent)
            {
                Score++;
            }
            else if (tendency == Free)
            {
                Score--;
            }
        }

        /// <summary>
        /// 재능 횟수를 1 늘려요.
        /// </summary>
        public void AddTalent()
        {
            TalentCount++;
        }

        /// <summary>저장한 값으로 되돌려요 (판 저장, 구현계획_저장 Task 2a). 새 객체에만 불러요.</summary>
        public void Restore(int score, int talentCount)
        {
            Score = score;
            TalentCount = talentCount;
        }

        /// <summary>모범생인지 알려 줘요.</summary>
        public bool IsDiligent(int threshold)
        {
            return Score >= threshold;
        }

        /// <summary>자유로운 영혼인지 알려 줘요.</summary>
        public bool IsFree(int threshold)
        {
            return Score <= -threshold;
        }
    }
}
