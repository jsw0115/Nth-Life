using System;
using System.Linq;
using System.Collections.Generic;
using NUnit.Framework;
using NthLife.Life;

namespace NthLife.Tests
{
    /// <summary>
    /// 직장 사건 일정과 대기열: 날짜 뽑기, 한 번에 하나씩 띄우기, 놓침, 다음 해 넘기기 (구현계획_직장말풍선 E5·E6·E13).
    /// </summary>
    public sealed class WorkEventsTests
    {
        // 날 d의 한가운데 값 (int(r × 365) == d). 같은 날을 두 번 뽑으면 둘째는 다음 날(d+1)로 밀려요.
        private const int DaysLast = WorkEvents.DaysPerYear - 1;

        private static double At(int day)
        {
            return (day + 0.5) / WorkEvents.DaysPerYear;
        }

        private static WorkEvents One(WorkEventKind kind, int day)
        {
            var events = new WorkEvents();
            int forced = kind == WorkEventKind.ForcedOvertime ? 1 : 0;
            int deadline = kind == WorkEventKind.DeadlineOvertime ? 1 : 0;
            int outage = kind == WorkEventKind.ServerOutage ? 1 : 0;
            events.PlanYear(forced, deadline, outage, new FakeRandom(At(day)));
            return events;
        }

        [Test]
        public void DayOfYearMatchesSlotStarts()
        {
            Assert.That(GameCalendar.DayOfYear(0, 0), Is.EqualTo(0));
            Assert.That(GameCalendar.DayOfYear(1, 0), Is.EqualTo(122));
            Assert.That(GameCalendar.DayOfYear(2, 0), Is.EqualTo(184));
            Assert.That(GameCalendar.DayOfYear(3, 0), Is.EqualTo(306));
            Assert.That(GameCalendar.DayOfYear(3, 58), Is.EqualTo(364));
        }

        [Test]
        public void DayOfYearRejectsOutOfRange()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => GameCalendar.DayOfYear(4, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => GameCalendar.DayOfYear(1, 62));
            Assert.Throws<ArgumentOutOfRangeException>(() => GameCalendar.DayOfYear(0, -1));
        }

        [Test]
        public void PlanPicksDays()
        {
            var events = new WorkEvents();
            events.PlanYear(1, 1, 1, new FakeRandom(0.0, 0.5, 0.0));

            var shown = new List<(int day, WorkEventKind kind)>();
            for (int d = 0; d < WorkEvents.DaysPerYear; d++)
            {
                events.PassDay(d, true);
                if (events.Active != null)
                {
                    shown.Add((d, events.Claim().Kind));
                }
            }

            Assert.That(shown, Is.EqualTo(new List<(int, WorkEventKind)>
            {
                (0, WorkEventKind.ForcedOvertime),
                (1, WorkEventKind.ServerOutage),
                (182, WorkEventKind.DeadlineOvertime),
            }));
        }

        [Test]
        public void PickingWrapsPastLastDay()
        {
            var events = new WorkEvents();
            events.PlanYear(1, 1, 0, new FakeRandom(At(364), At(364)));

            events.PassDay(0, true);
            Assert.That(events.Claim().Kind, Is.EqualTo(WorkEventKind.DeadlineOvertime));
            events.PassDay(363, true);
            Assert.That(events.Active, Is.Null);
            events.PassDay(364, true);
            Assert.That(events.Claim().Kind, Is.EqualTo(WorkEventKind.ForcedOvertime));
        }

        // 주식 소문은 PlanYear 밖에서 Schedule로 날을 넣어요 (구현계획_돈메뉴 M10). 날이 음수면 폭락 해라 소문이 없어요.
        [Test]
        public void ScheduleRumor()
        {
            var events = new WorkEvents();
            events.Schedule(WorkEventKind.StockRumor, 5);
            Assert.That(events.Waiting, Is.EqualTo(1));

            events.PassDay(4, true);
            Assert.That(events.Active, Is.Null);
            events.PassDay(5, true);

            Assert.That(events.Active.Kind, Is.EqualTo(WorkEventKind.StockRumor));
            Assert.That(events.Waiting, Is.EqualTo(0));
        }

        [Test]
        public void ScheduleRumorIgnoresNegativeDay()
        {
            var events = new WorkEvents();
            events.Schedule(WorkEventKind.StockRumor, -1);
            Assert.That(events.Waiting, Is.EqualTo(0));

            events.PassDay(100, true);
            Assert.That(events.Active, Is.Null);
        }

        // 종류는 정수로 저장해서 앞의 값은 그대로이고 새 종류는 맨 뒤예요 (게시판 74: 동료의 부탁).
        [Test]
        public void NewKindsAreOnlyAppended()
        {
            var kinds = (WorkEventKind[])Enum.GetValues(typeof(WorkEventKind));
            Assert.That(kinds, Is.EqualTo(new[]
            {
                WorkEventKind.ForcedOvertime, WorkEventKind.DeadlineOvertime, WorkEventKind.ServerOutage,
                WorkEventKind.StockRumor, WorkEventKind.TeamResignation, WorkEventKind.ColleagueFavor,
                WorkEventKind.GroupGuests, WorkEventKind.SupplyPrice, WorkEventKind.PartTimer,
            }));
            Assert.That(kinds.Select(kind => (int)kind), Is.EqualTo(new[] { 0, 1, 2, 3, 4, 5, 6, 7, 8 }));
        }

        [Test]
        public void CountsPerYear()
        {
            var events = new WorkEvents();
            var random = new FakeRandom(At(3), At(90), At(150), At(300), At(20), At(250), At(60), At(200));
            events.PlanYear(4, 2, 2, random);

            var counts = new Dictionary<WorkEventKind, int>();
            for (int d = 0; d < WorkEvents.DaysPerYear; d++)
            {
                events.PassDay(d, true);
                while (events.Active != null)
                {
                    WorkEventKind kind = events.Claim().Kind;
                    counts[kind] = counts.TryGetValue(kind, out int n) ? n + 1 : 1;
                }
            }

            Assert.That(counts[WorkEventKind.ForcedOvertime], Is.EqualTo(4));
            Assert.That(counts[WorkEventKind.DeadlineOvertime], Is.EqualTo(2));
            Assert.That(counts[WorkEventKind.ServerOutage], Is.EqualTo(2));
            Assert.That(events.Waiting, Is.EqualTo(0));
        }

        // 육아 칸은 그날 날짜의 사건만 버려요. 휴직 전 날짜의 사건은 기다렸다가 휴직 뒤에 떠요 (결정 472, Task 8 리뷰).
        [Test]
        public void ParentingDropsOnlyItsOwnDays()
        {
            WorkEvents events = One(WorkEventKind.DeadlineOvertime, 4);
            events.Schedule(WorkEventKind.ForcedOvertime, 6);
            events.PassDay(5, false, true);
            events.PassDay(6, false, true);
            Assert.That(events.Waiting, Is.EqualTo(1), "4일 사건은 남고 6일 사건은 버려요");
            events.PassDay(7, true);
            Assert.That(events.Active.Kind, Is.EqualTo(WorkEventKind.DeadlineOvertime));
        }

        // 사직서는 육아 칸 날짜여도 남아서 휴직 뒤에 한 번 떠요: 해 시작(0일)에만 오는 일이라 버리면 그해 답할 길이 없어요.
        [Test]
        public void ParentingKeepsTheResignation()
        {
            var events = new WorkEvents();
            events.Schedule(WorkEventKind.TeamResignation, 0);
            events.Schedule(WorkEventKind.ForcedOvertime, 0);
            events.PassDay(0, false, true);
            Assert.That(events.Waiting, Is.EqualTo(1), "야근만 버려요");
            events.PassDay(100, true);
            Assert.That(events.Active.Kind, Is.EqualTo(WorkEventKind.TeamResignation));
            events.Claim();
            events.PassDay(101, true);
            Assert.That(events.Active, Is.Null, "한 번뿐이에요");
        }

        [Test]
        public void ActivatesOnDay()
        {
            WorkEvents events = One(WorkEventKind.DeadlineOvertime, 10);

            events.PassDay(9, true);
            Assert.That(events.Active, Is.Null);
            events.PassDay(10, true);

            Assert.That(events.Active.Kind, Is.EqualTo(WorkEventKind.DeadlineOvertime));
            Assert.That(events.Active.Remaining, Is.EqualTo(8f));
            Assert.That(events.Waiting, Is.EqualTo(0));
        }

        [Test]
        public void DeferredWhileIneligible()
        {
            WorkEvents events = One(WorkEventKind.ServerOutage, 10);

            for (int d = 10; d <= 20; d++)
            {
                events.PassDay(d, false);
                Assert.That(events.Active, Is.Null);
            }

            Assert.That(events.Waiting, Is.EqualTo(1));
            events.PassDay(21, true);
            Assert.That(events.Active.Kind, Is.EqualTo(WorkEventKind.ServerOutage));
        }

        [Test]
        public void OneAtATime()
        {
            var events = new WorkEvents();
            events.PlanYear(1, 1, 0, new FakeRandom(At(5), At(5)));

            events.PassDay(6, true);
            Assert.That(events.Active.Kind, Is.EqualTo(WorkEventKind.ForcedOvertime));
            Assert.That(events.Waiting, Is.EqualTo(1));

            WorkEvent claimed = events.Claim();
            Assert.That(claimed.Kind, Is.EqualTo(WorkEventKind.ForcedOvertime));
            Assert.That(events.Active.Kind, Is.EqualTo(WorkEventKind.DeadlineOvertime));
            Assert.That(events.Active.Remaining, Is.EqualTo(8f));
            Assert.That(events.Waiting, Is.EqualTo(0));
        }

        [Test]
        public void QueueFollowsKindOrderThenDate()
        {
            var events = new WorkEvents();
            events.PlanYear(1, 1, 1, new FakeRandom(At(8), At(2), At(1)));

            events.PassDay(10, true);

            Assert.That(events.Claim().Kind, Is.EqualTo(WorkEventKind.ForcedOvertime));
            Assert.That(events.Claim().Kind, Is.EqualTo(WorkEventKind.DeadlineOvertime));
            Assert.That(events.Claim().Kind, Is.EqualTo(WorkEventKind.ServerOutage));
            Assert.That(events.Claim(), Is.Null);
        }

        [Test]
        public void QueuedEventWaitsWhileIneligible()
        {
            var events = new WorkEvents();
            events.PlanYear(1, 1, 0, new FakeRandom(At(5), At(5)));
            events.PassDay(6, true);

            events.Claim();
            events.PassDay(6, false);

            Assert.That(events.Active.Kind, Is.EqualTo(WorkEventKind.DeadlineOvertime));
        }

        [Test]
        public void TickExpires()
        {
            var events = new WorkEvents();
            events.PlanYear(1, 1, 0, new FakeRandom(At(5), At(5)));
            events.PassDay(6, true);

            Assert.That(events.Tick(7.9f), Is.Null);
            Assert.That(events.Active.Kind, Is.EqualTo(WorkEventKind.ForcedOvertime));

            WorkEvent missed = events.Tick(0.2f);

            Assert.That(missed.Kind, Is.EqualTo(WorkEventKind.ForcedOvertime));
            Assert.That(events.Active.Kind, Is.EqualTo(WorkEventKind.DeadlineOvertime));
            Assert.That(events.Active.Remaining, Is.EqualTo(8f));
        }

        [Test]
        public void TickExpiresLastEventLeavesNoActive()
        {
            WorkEvents events = One(WorkEventKind.ServerOutage, 0);
            events.PassDay(0, true);

            Assert.That(events.Tick(8f).Kind, Is.EqualTo(WorkEventKind.ServerOutage));
            Assert.That(events.Active, Is.Null);
            Assert.That(events.Tick(1f), Is.Null);
        }

        [Test]
        public void TickOnlyMovesActive()
        {
            WorkEvents events = One(WorkEventKind.ForcedOvertime, 3);

            events.PassDay(2, true);
            Assert.That(events.Tick(5f), Is.Null);
            Assert.That(events.Active, Is.Null);

            events.PassDay(3, true);
            events.Tick(2f);
            events.PassDay(4, true);
            events.PassDay(6, true);

            Assert.That(events.Active.Remaining, Is.EqualTo(6f).Within(0.001f));
        }

        // 해가 끝나면 떠 있거나 줄 서거나 날이 안 된 사건을 원래 날짜로 모두 꺼내요 (게시판 72).
        [Test]
        public void TakeAllKeepsOriginalDays()
        {
            var events = new WorkEvents();
            events.PlanYear(1, 1, 1, new FakeRandom(At(5), At(6), At(300)));
            events.PassDay(6, true);

            List<WorkEvent> left = events.TakeAll();

            Assert.That(left.ConvertAll(e => (e.Kind, e.Day)), Is.EqualTo(new[]
            {
                (WorkEventKind.ForcedOvertime, 5), (WorkEventKind.DeadlineOvertime, 6),
                (WorkEventKind.ServerOutage, 300),
            }));
            Assert.That(events.Active, Is.Null);
            Assert.That(events.Waiting, Is.EqualTo(0));
        }

        [Test]
        public void PlanYearKeepsNothingFromLastYear()
        {
            var events = new WorkEvents();
            events.PlanYear(2, 1, 0, new FakeRandom(At(5), At(300), At(5)));
            events.PassDay(6, true);

            events.PlanYear(0, 0, 1, new FakeRandom(At(100)));

            Assert.That(events.Active, Is.Null);
            Assert.That(events.Waiting, Is.EqualTo(1), "새 해의 장애 하나만이에요");
        }

        // 서버 증설은 아직 날이 안 된 장애만 빼요. 떠 있거나 줄 선 장애는 그대로예요 (구현계획_개발자특화 D8).
        [Test]
        public void DropRemovesPending()
        {
            var events = new WorkEvents();
            events.PlanYear(0, 0, 2, new FakeRandom(At(10), At(20)));

            Assert.That(events.Drop(WorkEventKind.ServerOutage), Is.True);
            Assert.That(events.Waiting, Is.EqualTo(1));
            Assert.That(events.Drop(WorkEventKind.ServerOutage), Is.True);
            Assert.That(events.Waiting, Is.EqualTo(0));
            Assert.That(events.Drop(WorkEventKind.ServerOutage), Is.False);

            events.PlanYear(1, 0, 2, new FakeRandom(At(50), At(5), At(5)));
            Assert.That(events.Drop(WorkEventKind.DeadlineOvertime), Is.False, "그 종류가 없으면 false");
            events.PassDay(6, true);
            Assert.That(events.Active.Kind, Is.EqualTo(WorkEventKind.ServerOutage));
            Assert.That(events.Waiting, Is.EqualTo(2), "줄 선 장애 하나 + 날이 안 된 강제 야근");
            Assert.That(events.Drop(WorkEventKind.ServerOutage), Is.False, "떠 있거나 줄 선 장애는 안 빼요");
            Assert.That(events.Active, Is.Not.Null);
            Assert.That(events.Waiting, Is.EqualTo(2));
        }

        // 해가 바뀔 때 못 뜬 주식 소문은 그 해 시장 계획에 딸려 있어서 다음 해로 가지 않아요. Cancel은 날이 안 된 것, 줄 선 것,
        // 떠 있는 것을 모두 빼요. 다른 종류는 그대로고, 떠 있던 소문이 빠지면 줄 선 다음 사건이 떠요 (구현계획_돈메뉴 Task 6).
        [Test]
        public void CancelRemovesEveryEntryOfThatKind()
        {
            var events = new WorkEvents();
            events.PlanYear(1, 0, 0, new FakeRandom(At(12)));
            events.Schedule(WorkEventKind.StockRumor, 10);
            events.Schedule(WorkEventKind.StockRumor, 20);
            events.PassDay(10, true);
            events.PassDay(12, true);
            Assert.That(events.Active.Kind, Is.EqualTo(WorkEventKind.StockRumor));
            Assert.That(events.Waiting, Is.EqualTo(2), "줄 선 강제 야근 + 날이 안 된 소문");

            events.Cancel(WorkEventKind.StockRumor);

            Assert.That(events.Active.Kind, Is.EqualTo(WorkEventKind.ForcedOvertime), "줄 선 다음 사건이 떠요");
            Assert.That(events.Waiting, Is.EqualTo(0));
            events.PassDay(DaysLast, true);
            Assert.That(events.Claim().Kind, Is.EqualTo(WorkEventKind.ForcedOvertime));
            Assert.That(events.Active, Is.Null, "소문은 어디에도 남지 않았어요");
        }

        [Test]
        public void CancelWithoutThatKindChangesNothing()
        {
            var events = new WorkEvents();
            events.PlanYear(1, 0, 0, new FakeRandom(At(3)));
            events.PassDay(3, true);

            events.Cancel(WorkEventKind.StockRumor);

            Assert.That(events.Active.Kind, Is.EqualTo(WorkEventKind.ForcedOvertime));
            Assert.That(events.Waiting, Is.EqualTo(0));
        }

        [Test]
        public void ClearEmpties()
        {
            var events = new WorkEvents();
            events.PlanYear(1, 1, 1, new FakeRandom(At(0), At(0), At(0)));
            events.PassDay(2, true);

            events.Clear();

            Assert.That(events.Active, Is.Null);
            Assert.That(events.Waiting, Is.EqualTo(0));
            Assert.That(events.Claim(), Is.Null);
        }
    }
}
