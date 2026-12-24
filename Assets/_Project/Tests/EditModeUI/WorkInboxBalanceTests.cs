using System.Collections.Generic;
using System.Linq;
using NthLife.Core;
using NthLife.Life;
using NthLife.Tests;
using NUnit.Framework;

namespace NthLife.UI.Tests
{
    /// <summary>
    /// 업무함이 생긴 뒤의 균형이에요 (게시판 48·72, 결정 580): 회사 일을 바로 하는 사람, 모두 늦게 하는 사람, 아무것도 안 하는 사람의
    /// 첫 10년 실적과 승진 해를 견줘요. 표는 시험 출력에 남아요. 시드·시험 점수가 같아서 결과가 늘 같아요.
    /// </summary>
    public sealed class WorkInboxBalanceTests
    {
        private const int Years = 10;
        private const int ExamScore = 70;

        private enum Habit
        {
            Now,
            Late,
            Nothing,
        }

        private sealed class Result
        {
            public readonly List<int> Performance = new List<int>();
            public readonly List<int> Promoted = new List<int>();
        }

        [TestCase(Career.Developer, 40)]
        [TestCase(Career.Developer, 60)]
        [TestCase(Career.Office, 40)]
        [TestCase(Career.Office, 60)]
        public void DoingTheWorkPaysAndSkippingItIsNotPunished(Career career, int ability)
        {
            Result now = Run(career, ability, Habit.Now);
            Result late = Run(career, ability, Habit.Late);
            Result nothing = Run(career, ability, Habit.Nothing);
            for (var year = 0; year < Years; year++)
            {
                Assert.That(now.Performance[year], Is.GreaterThanOrEqualTo(late.Performance[year]), "바로 ≥ 늦게");
                Assert.That(late.Performance[year], Is.GreaterThan(nothing.Performance[year]), "늦게 > 안 함");
            }

            Assert.That(nothing.Performance[0], Is.EqualTo(ability), "안 해도 깎이지 않아요");
            Assert.That(now.Promoted.First(), Is.LessThanOrEqualTo(late.Promoted.DefaultIfEmpty(Years).First()));
            if (ability == 60)
            {
                AssertPromotionYears(career, now, late, nothing);
            }
        }

        // 결정 661(특급 78점 확정)의 승진 해예요: 바로 3·6년차, 늦게 4·8년차, 아무것도 안 하는 사무직은 9년차 (계산 값).
        private static void AssertPromotionYears(Career career, Result now, Result late, Result nothing)
        {
            Assert.That(now.Promoted.Take(2), Is.EqualTo(new[] { 3, 6 }), "바로");
            Assert.That(late.Promoted.Take(2), Is.EqualTo(new[] { 4, 8 }), "늦게");
            if (career == Career.Office)
            {
                Assert.That(nothing.Promoted.First(), Is.EqualTo(9), "안 함");
            }
        }

        private static Result Run(Career career, int ability, Habit habit)
        {
            WorkPlay play = WorkPlay.Begin(career, ability: ability, random: new SystemRandom(7));
            WorkSession work = play.Work;
            var result = new Result();
            for (var year = 1; year <= Years; year++)
            {
                HandleNow(work, habit);
                play.Year();
                ReviewInbox(work, habit);
                result.Performance.Add(work.Performance);
                if (Settle(work))
                {
                    result.Promoted.Add(year);
                }
            }

            Print($"{career} {ability} {habit}", result, work);
            return result;
        }

        private static void Print(string name, Result result, WorkSession work) =>
            TestContext.WriteLine($"{name}: 승진 {string.Join("·", result.Promoted)} | 실적 "
                + $"{string.Join(" ", result.Performance)} | 호감 {work.BossFavor} 평판 {work.Reputation} "
                + $"워라밸 {work.LifePointsEarned}");

        private static void HandleNow(WorkSession work, Habit habit)
        {
            if (habit != Habit.Now)
            {
                return;
            }

            work.Events.PassDay(GameCalendar.DaysInYear - 1, true);
            for (WorkEvent e = work.Events.Claim(); e != null; e = work.Events.Claim())
            {
                Handle(work, e.Kind, null);
            }
        }

        private static void ReviewInbox(WorkSession work, Habit habit)
        {
            if (habit == Habit.Late)
            {
                work.Inbox.Items.ToList().ForEach(item => Handle(work, item.Kind, item));
            }

            work.ClearInbox();
        }

        private static bool Settle(WorkSession work)
        {
            if (work.ExamDue)
            {
                work.RecordExam(ExamScore);
            }

            bool promoted = work.Settle().Promotion == PromotionOutcome.Promoted;
            if (work.TrackPending)
            {
                work.ChooseTrack(WorkTrack.Management);
            }

            if (work.ServerOfferPending)
            {
                work.ChooseServers(false);
            }

            return promoted;
        }

        private static void Handle(WorkSession work, WorkEventKind kind, InboxItem late)
        {
            switch (kind)
            {
                case WorkEventKind.ForcedOvertime:
                    work.AcceptOvertime(LateSnack.None, late);
                    break;
                case WorkEventKind.DeadlineOvertime:
                    work.FinishDeadline(true, LateSnack.None, late);
                    break;
                case WorkEventKind.ServerOutage:
                    work.HandleOutage(late);
                    break;
            }
        }
    }
}
