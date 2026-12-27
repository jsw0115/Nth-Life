using System;
using NthLife.DataModels;
using NthLife.Gauges;

namespace NthLife.Life
{
    /// <summary>점심 룰렛과 퇴근길이에요 (결정 227~230·751). 하루 한 번은 계정의 <c>DailyPlan</c>이 세요.</summary>
    public sealed partial class WorkSession
    {
        /// <summary>다음 승진 시험에 더할 점수예요. 학원에 들르면 생기고 시험을 보면 없어져요.</summary>
        public int ExamBoost { get; private set; }

        /// <summary>점심을 먹어요. 값은 없어요.</summary>
        public void EatLunch(LunchMenu menu)
        {
            if (!IsEmployed)
            {
                throw new InvalidOperationException("일하는 중이 아니에요.");
            }

            if (menu == LunchMenu.PorkCutlet)
            {
                AddPerformance(CommuteRules.LunchPerformance);
                return;
            }

            GaugeType type = menu == LunchMenu.KimchiStew ? GaugeType.Stamina
                : menu == LunchMenu.Salad ? GaugeType.Health : GaugeType.Mental;
            WorkRules.AddSurvival(_school, type, CommuteRules.LunchBody);
        }

        /// <summary>
        /// 퇴근길에 들를 수 있는지예요. 학원은 볼 승진 시험이 남았고 아직 점수를 받지 않았을 때만이에요 (점수는 쌓이지 않아요, 제안).
        /// </summary>
        public bool CanStopBy(CommuteStop stop) => IsEmployed && _school.Money >= CommuteRules.CostOf(stop)
            && (stop != CommuteStop.Academy || ExamBoost == 0 && Level < TopLevel);

        /// <summary>돈을 내고 들러요. 못 들르면 false예요.</summary>
        public bool StopBy(CommuteStop stop)
        {
            if (!CanStopBy(stop))
            {
                return false;
            }

            _school.AddMoney(-CommuteRules.CostOf(stop));
            (int stamina, int mental, int health) = CommuteRules.BodyOf(stop);
            WorkRules.AddSurvival(_school, GaugeType.Stamina, stamina);
            WorkRules.AddSurvival(_school, GaugeType.Mental, mental);
            WorkRules.AddSurvival(_school, GaugeType.Health, health);
            ExamBoost = stop == CommuteStop.Academy ? CommuteRules.AcademyExam : ExamBoost;
            return true;
        }

        /// <summary>퇴근길에 생긴 일이에요. 상사 전화는 강제 야근 카드가 값을 바꿔서 여기서는 그대로예요.</summary>
        public void MeetOnCommute(CommuteEvent met)
        {
            int mental = met == CommuteEvent.PackedTrain ? -CommuteRules.EventMental
                : met == CommuteEvent.Sunset ? CommuteRules.EventMental : 0;
            WorkRules.AddSurvival(_school, GaugeType.Mental, mental);
        }

        // 시험 점수에 학원 점수를 더하고 비워요. 100점을 넘지 않아요 (제안).
        private int BoostExam(int score)
        {
            int boosted = Math.Min(MaxExamScore, score + ExamBoost);
            ExamBoost = 0;
            return boosted;
        }

        private static void CheckCommuteSave(WorkLifeSaveData life)
        {
            if (life.exam_boost != 0 && life.exam_boost != CommuteRules.AcademyExam)
            {
                throw new ArgumentException("직장 세이브의 학원 점수가 맞지 않아요.", nameof(life));
            }
        }
    }
}
