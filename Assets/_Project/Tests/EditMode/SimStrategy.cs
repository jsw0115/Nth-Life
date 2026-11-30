using System.Collections.Generic;
using NthLife.DataModels;
using NthLife.Gauges;
using NthLife.Life;

namespace NthLife.Tests
{
    /// <summary>
    /// 수치 초안 8장과 같은 전략이에요: 경고면 강제 휴식, 아니면 목표 능력치를 가장 많이 올리는 보기
    /// (verify_prototype.py pick_for_target).
    /// </summary>
    public static class SimStrategy
    {
        /// <summary>
        /// 한 판을 끝까지 돌리고 목표 학교 조건을 채웠는지 돌려줘요. 조기 종료면 false예요.
        /// </summary>
        public static bool Play(SchoolLifeSession session, int tier, GaugeType target, int need)
        {
            session.Start(tier);
            while (!session.IsSchoolLifeComplete && !session.IsEarlyEnded)
            {
                PlaySlot(session, target);
            }

            return !session.IsEarlyEnded && session.Gauges.Get(target) >= need;
        }

        private static void PlaySlot(SchoolLifeSession session, GaugeType target)
        {
            SlotStart slot = session.BeginSlot();
            if (slot.IsHospital)
            {
                session.ConfirmHospital();
            }
            else if (slot.ForcedRestAvailable)
            {
                session.ChooseForcedRest();
            }
            else
            {
                session.Choose(Pick(session.Gauges, slot.Affordable, target));
            }
        }

        private static ChoiceData Pick(GaugeSet gauges, List<ChoiceData> affordable, GaugeType target)
        {
            ChoiceData best = FirstMax(affordable, choice => Score(gauges, choice, target));
            if (Score(gauges, best, target) == 0)
            {
                best = FirstMax(affordable, SurvivalSum);
            }

            return best;
        }

        private static int Score(GaugeSet gauges, ChoiceData choice, GaugeType target)
        {
            int top = gauges.HighestAbility() == target ? choice.effects.highest_ability : 0;
            return top + choice.effects.Get(target);
        }

        private static int SurvivalSum(ChoiceData choice)
        {
            return choice.effects.stamina + choice.effects.mental + choice.effects.health;
        }

        private static ChoiceData FirstMax(List<ChoiceData> choices, System.Func<ChoiceData, int> score)
        {
            ChoiceData best = choices[0];
            foreach (ChoiceData choice in choices)
            {
                if (score(choice) > score(best))
                {
                    best = choice;
                }
            }

            return best;
        }
    }
}
