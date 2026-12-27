using System;
using NthLife.DataModels;
using NthLife.Gauges;

namespace NthLife.Life
{
    /// <summary>
    /// 연차예요: 한 번에 3일, 한 해 5번이라 모두 15일이에요 (결정 750, 인생 초안 3-5). 칸도 날짜도 쓰지 않아요 (제안).
    /// </summary>
    public sealed partial class WorkSession
    {
        /// <summary>이번 해에 연차를 쓴 횟수예요. 다음 해에 0이 되고, 해 중간에 이직해도 이어져요.</summary>
        public int DaysOffUsed { get; private set; }

        /// <summary>이번 해에 더 쓸 수 있는 횟수예요.</summary>
        public int DaysOffLeft => WorkRules.DaysOffPerYear - DaysOffUsed;

        /// <summary>연차를 쓸 수 있는지예요. 휴직·입원·육아 칸(onLeave)에는 못 써요.</summary>
        public bool CanTakeDaysOff(bool onLeave) => IsEmployed && !onLeave && DaysOffLeft > 0;

        /// <summary>
        /// 연차 3일을 써요. 효과는 여행 칸과 같아요: 멘탈 +15, 실적 −5, 번아웃을 처음부터 세요 (결정 750·758). 못 쓰면 false예요.
        /// </summary>
        public bool TakeDaysOff(bool onLeave)
        {
            if (!CanTakeDaysOff(onLeave))
            {
                return false;
            }

            DaysOffUsed++;
            BurnoutStreak = 0;
            AddPerformance(WorkRules.TripPerformance);
            WorkRules.AddSurvival(_school, GaugeType.Mental, Outings.WorkMental);
            return true;
        }

        private static void CheckDaysOffSave(WorkLifeSaveData life)
        {
            if (life.days_off_used < 0 || life.days_off_used > WorkRules.DaysOffPerYear)
            {
                throw new ArgumentException("직장 세이브의 연차 횟수가 맞지 않아요.", nameof(life));
            }
        }
    }
}
