using System;
using System.Collections.Generic;
using NUnit.Framework;
using NthLife.DataModels;
using NthLife.Gauges;
using NthLife.Life;

namespace NthLife.Tests
{
    /// <summary>
    /// 꺼 둔 동안 장소 칸 진행 (구현계획_오프라인 Task 1, O1·O4~O8·O11, 결정 236·357).
    /// </summary>
    public sealed class OfflineRunTests
    {
        private sealed class FakeHost : IOfflineHost
        {
            private readonly Func<OfflineStop> _before;

            public FakeHost(Func<OfflineStop> before = null) => _before = before;

            public int Slots { get; private set; }

            public int Days { get; private set; }

            /// <summary>날마다 불린 때의 사건 줄 수 (하루 번호 순서).</summary>
            public List<int> LinesPerDay { get; } = new List<int>();

            /// <summary>날마다 불린 때 Watch가 돌려준 값 (게이지를 지켜봐요).</summary>
            public List<int> WatchedPerDay { get; } = new List<int>();

            /// <summary>칸이 끝날 때 Watch가 돌려준 값.</summary>
            public List<int> WatchedPerSlot { get; } = new List<int>();

            public Func<int> Watch { get; set; }

            /// <summary>날마다 불릴 때 호스트가 직접 하는 일이에요 (주거가 체력을 깎는 것처럼).</summary>
            public Action DayEffect { get; set; }

            public OfflineStop BeforeNextSlot() => _before != null ? _before() : OfflineStop.TimeUsed;

            public void AfterSlot(OfflineReport report)
            {
                Slots++;
                WatchedPerSlot.Add(Watch != null ? Watch() : 0);
            }

            public void AfterDay(OfflineReport report)
            {
                Days++;
                DayEffect?.Invoke();
                LinesPerDay.Add(report.Lines.Count);
                WatchedPerDay.Add(Watch != null ? Watch() : 0);
            }
        }

        private PrototypeRulesData _rules;
        private SchoolLifeSession _school;
        private WorkSession _work;
        private TownLoop _loop;

        [SetUp]
        public void SetUp() => _rules = TestData.Rules();

        // 경고 기준보다 낮아 위험한 멘탈 (기준 값은 데이터에서 읽어요).
        private int DangerMental => _rules.warning_threshold - 10;

        private static long Millis(double days) => (long)Math.Ceiling(days * GameCalendar.DaySeconds * 1000.0);

        private static void Refill(SchoolLifeSession school)
        {
            foreach (GaugeType type in GaugeTypes.Survival)
            {
                school.Gauges.Set(type, 100);
            }
        }

        private static void SetGauge(SchoolLifeSession school, GaugeType type, int value) =>
            school.AddGauge(type, value - school.Gauges.Get(type));

        // 직장 첫 칸 앞의 판이에요 (칸 사이). 사건은 비워 둬요 (테스트가 Schedule로 넣어요).
        private void WorkRig(Career career = Career.Office)
        {
            _school = new SchoolLifeSession(TestData.Choices(), TestData.Schools(), _rules, new FakeRandom());
            _school.Start(4, "male", TestData.GeneralHigh);
            for (var i = 0; i < 3 * GameCalendar.SlotsPerYear; i++)
            {
                _school.Choose(_school.BeginSlot().Affordable[0]);
            }

            _school.AddJobPrepYear();
            for (var i = 0; i < GameCalendar.SlotsPerYear; i++)
            {
                _school.Choose(_school.BeginSlot().Affordable[0]);
            }

            Refill(_school);
            var start = new WorkStart
            {
                CompanyGrade = "C", CompanyName = "테스트", Career = career, Education = Education.University,
                BasePay = 2000000, FirstPromotionYears = 1,
            };
            _work = new WorkSession(_school, start, new LoanLedger(), new FakeRandom());
            _work.Begin();
            _work.Events.Clear();
            _loop = new TownLoop(_school, _rules);
        }

        // 직장 첫 칸을 시작해 집에 도착해 있어요 (칸 안).
        private void WorkSlotRig(Career career = Career.Office)
        {
            WorkRig(career);
            Assert.That(_loop.Begin(), Is.EqualTo(SlotKind.Place));
            _loop.Arrive();
        }

        private OfflineReport Run(long millis, FakeHost host = null) =>
            new OfflineRun(_loop, _school, _work, host ?? new FakeHost()).Run(millis);

        // 요약에 보여 줄 게이지 변화예요 (게시판 46).
        [Test]
        public void ReportCountsGaugeChanges()
        {
            WorkRig();
            int before = _school.Gauges.Get(GaugeType.Stamina);
            OfflineReport report = Run(60L * 1000);
            Assert.That(report.GaugeChanges[GaugeType.Stamina],
                Is.EqualTo(_school.Gauges.Get(GaugeType.Stamina) - before));
        }

        // 멈춘 칸의 게이지가 돌아와 있으면 꺼 둔 진행도 화면처럼 저절로 풀고 이어 가요 (게시판 54).
        [Test]
        public void RecoveredPauseFlowsOfflineToo()
        {
            WorkRig();
            SetGauge(_school, GaugeType.Mental, DangerMental);
            _loop.Tap(Place.School);
            Assert.That(_loop.Begin(), Is.EqualTo(SlotKind.Place));
            _loop.Arrive();
            Assert.That(_loop.Paused, Is.True);
            Refill(_school);
            OfflineReport report = Run(Millis(3));
            Assert.That(_loop.Paused, Is.False);
            Assert.That(report.Days, Is.GreaterThan(0));
        }

        [Test]
        public void ElapsedRules()
        {
            var now = new DateTime(2026, 12, 9, 10, 0, 0, DateTimeKind.Utc);
            long settled = new DateTimeOffset(now.AddHours(-1)).ToUnixTimeMilliseconds();
            Assert.That(OfflineRules.Elapsed(settled, now, out bool back), Is.EqualTo(3600000L));
            Assert.That(back, Is.False);

            long future = new DateTimeOffset(now.AddMinutes(5)).ToUnixTimeMilliseconds();
            Assert.That(OfflineRules.Elapsed(future, now, out back), Is.EqualTo(0L));
            Assert.That(back, Is.True);
        }

        [Test]
        public void CapEightHours()
        {
            WorkRig();
            OfflineReport report = Run(10L * 3600 * 1000);
            Assert.That(report.OfflineMillis, Is.EqualTo(10L * 3600 * 1000));
            Assert.That(report.UsedMillis, Is.EqualTo(OfflineRules.CapMillis));
            Assert.That(report.Capped, Is.True);
            Assert.That(report.Stop, Is.EqualTo(OfflineStop.TimeUsed));
        }

        [Test]
        public void UnderCapIsNotCapped()
        {
            WorkRig();
            OfflineReport report = Run(Millis(3));
            Assert.That(report.Capped, Is.False);
            Assert.That(report.UsedMillis, Is.EqualTo(Millis(3)));
        }

        [Test]
        public void DaysFromMillis()
        {
            WorkRig();
            OfflineReport report = Run(Millis(10));
            Assert.That(report.Days, Is.EqualTo(10));
            Assert.That(report.Stop, Is.EqualTo(OfflineStop.TimeUsed));
        }

        [Test]
        public void RestoresSpeed()
        {
            WorkSlotRig();
            _loop.Speed = 4f;
            Run(Millis(2));
            Assert.That(_loop.Speed, Is.EqualTo(4f));
        }

        [Test]
        public void MissesEventsWithSetting()
        {
            WorkSlotRig();
            _work.Events.Schedule(WorkEventKind.ForcedOvertime, 3);
            _work.MissedOvertime = OvertimeAnswer.Accept;
            int performance = _work.Performance;
            OfflineReport report = Run(Millis(8));
            Assert.That(_work.Performance, Is.EqualTo(performance + WorkRules.ForcedAcceptPerformance));
            Assert.That(_work.ForcedAccepted, Is.EqualTo(1));
            Assert.That(report.Lines.Count, Is.EqualTo(1));
            Assert.That(_work.Events.Active, Is.Null);
        }

        [Test]
        public void MissedOvertimeGivesTaxiFare()
        {
            long baseline = MoneyAfterRun(false);
            long withEvent = MoneyAfterRun(true);
            Assert.That(withEvent - baseline, Is.EqualTo((long)WorkRules.TaxiFare));
        }

        private long MoneyAfterRun(bool withEvent)
        {
            WorkSlotRig();
            if (withEvent)
            {
                _work.Events.Schedule(WorkEventKind.ForcedOvertime, 3);
                _work.MissedOvertime = OvertimeAnswer.Accept;
            }

            Run(Millis(8));
            return _school.Money;
        }

        [Test]
        public void DeclineIsDefault()
        {
            WorkSlotRig();
            _work.Events.Schedule(WorkEventKind.ForcedOvertime, 3);
            OfflineReport report = Run(Millis(8));
            Assert.That(_work.LifePoints, Is.EqualTo(1));
            Assert.That(report.Lines.Count, Is.EqualTo(1));
        }

        [Test]
        public void DeadlineAndRumorMissedQuietly()
        {
            WorkSlotRig();
            _work.Events.Schedule(WorkEventKind.DeadlineOvertime, 2);
            _work.Events.Schedule(WorkEventKind.StockRumor, 4);
            int performance = _work.Performance;
            OfflineReport report = Run(Millis(8));
            Assert.That(_work.Performance, Is.EqualTo(performance));
            Assert.That(_work.Events.Active, Is.Null);
            Assert.That(_work.Events.Waiting, Is.EqualTo(0));
            Assert.That(report.Lines.Count, Is.EqualTo(1), "마감만 줄이 남고 소문은 조용히 지나가요");
            Assert.That(report.OutageReports, Is.Empty);
        }

        [Test]
        public void MissedResignationMakesTheTiredMemberLeaveQuietly()
        {
            WorkSlotRig();
            AddTiredMembers(2);
            _work.Team.Hire();
            _work.Events.Schedule(WorkEventKind.TeamResignation, 3);
            int reputation = _work.Reputation;
            OfflineReport report = Run(Millis(8));
            Assert.That(_work.Team.Members.Count, Is.EqualTo(2));
            Assert.That(_work.Team.Members[0].Name, Is.EqualTo(TeamRules.s_names[1]));
            Assert.That(report.Lines.Count, Is.EqualTo(1));
            Assert.That(report.Lines[0], Does.EndWith($"팀원 {TeamRules.s_names[0]}, 사직서를 내고 조용히 떠났어요"));
            Assert.That(_work.Reputation, Is.EqualTo(reputation));
            Assert.That(_work.Events.Active, Is.Null);
        }

        [Test]
        public void MissedResignationWithNoTiredMemberLeavesNoLine()
        {
            WorkSlotRig();
            _work.Team.Hire();
            _work.Events.Schedule(WorkEventKind.TeamResignation, 3);
            OfflineReport report = Run(Millis(8));
            Assert.That(_work.Team.Members.Count, Is.EqualTo(1));
            Assert.That(report.Lines, Is.Empty);
        }

        private void AddTiredMembers(int count)
        {
            for (var i = 0; i < count; i++)
            {
                _work.Team.Hire();
            }

            for (var year = 0; year < TeamRules.FatigueMax; year++)
            {
                _work.Team.EndYear();
            }
        }

        [Test]
        public void OutageReport()
        {
            (int performance, int mental, OfflineReport _) = OutageRun(false);
            (int missedPerformance, int missedMental, OfflineReport report) = OutageRun(true);
            Assert.That(missedPerformance - performance, Is.EqualTo(WorkRules.OutageMissPerformance));
            Assert.That(missedMental - mental, Is.EqualTo(WorkRules.OutageMissMental));
            Assert.That(report.OutageReports.Count, Is.EqualTo(1));
            Assert.That(report.OutageReports[0], Does.EndWith("서버 장애를 놓쳤어요 (실적 −5, 멘탈 −5)"), "빼기는 −예요");
        }

        // 개발자가 장애 날(3일째)을 지난 뒤의 실적·멘탈이에요. 같은 판을 장애 없이 돌린 값과 견줘요.
        private (int performance, int mental, OfflineReport report) OutageRun(bool withOutage)
        {
            WorkSlotRig(Career.Developer);
            SetGauge(_school, GaugeType.Mental, 50);
            if (withOutage)
            {
                _work.Events.Schedule(WorkEventKind.ServerOutage, 3);
            }

            OfflineReport report = Run(Millis(8));
            return (_work.Performance, _school.Gauges.Get(GaugeType.Mental), report);
        }

        [Test]
        public void SurvivalFloor()
        {
            WorkSlotRig();
            SetGauge(_school, GaugeType.Mental, 12);
            _work.Events.Schedule(WorkEventKind.ServerOutage, 0);
            var host = new FakeHost { Watch = () => _school.Gauges.Get(GaugeType.Mental) };
            Run(Millis(3), host);
            Assert.That(host.WatchedPerDay[0], Is.EqualTo(OfflineRules.SurvivalFloor));
            Assert.That(_school.IsEarlyEnded, Is.False);
        }

        [Test]
        public void SurvivalFloorOnPlaceSlot()
        {
            SchoolPlaceSlot(Place.Academy); // 학원은 멘탈이 줄어요
            SetGauge(_school, GaugeType.Mental, OfflineRules.SurvivalFloor);
            var host = new FakeHost { Watch = () => _school.Gauges.Get(GaugeType.Mental) };
            Run(Millis(70), host); // 여름방학 칸(62일)이 끝나고 다음 칸까지
            Assert.That(host.Slots, Is.EqualTo(1));
            Assert.That(host.WatchedPerDay, Has.All.EqualTo(OfflineRules.SurvivalFloor));
            Assert.That(host.WatchedPerSlot, Has.All.EqualTo(OfflineRules.SurvivalFloor), "칸이 끝난 때도 바닥이에요");
            Assert.That(_school.Gauges.Get(GaugeType.Mental), Is.EqualTo(OfflineRules.SurvivalFloor));
            Assert.That(_school.IsEarlyEnded, Is.False);
        }

        // 꺼 둔 진행은 10보다 낮던 게이지를 올리지 않아요 (결정 236 오너 해석, 2026-12-11): 학원 칸에서 멘탈이 줄어도
        // 시작한 3에서 멈춰요.
        [Test]
        public void FloorKeepsLowGaugeOnPlaceSlot()
        {
            SchoolPlaceSlot(Place.Academy);
            SetGauge(_school, GaugeType.Mental, 3);
            OfflineReport report = Run(Millis(30));
            Assert.That(report.Days, Is.EqualTo(30));
            Assert.That(_school.Gauges.Get(GaugeType.Mental), Is.EqualTo(3));
        }

        [Test]
        public void PaysCounted()
        {
            WorkSlotRig();
            long before = _school.Money;
            OfflineReport report = Run(Millis(26));
            Assert.That(report.Pays, Is.EqualTo(1));
            Assert.That(report.MoneyBefore, Is.EqualTo(before));
            Assert.That(report.MoneyAfter, Is.EqualTo(_school.Money));
            Assert.That(report.MoneyAfter - report.MoneyBefore, Is.EqualTo(_work.PaidTotal));
        }

        // 월급날 대출 카드를 기다리면(Held) 꺼 둔 진행이 그 월급날 바로 뒤에서 멈춰요. 시간이 남지 않아도 멈춘 까닭은 팝업이에요
        // (결정 536·357).
        [Test]
        public void HeldLoopStops()
        {
            WorkSlotRig();
            var host = new FakeHost { DayEffect = () => _loop.Held = _loop.Held || _work.PayCount > 0 };

            OfflineReport report = Run(Millis(40), host);

            Assert.That(report.Stop, Is.EqualTo(OfflineStop.Popup));
            Assert.That(report.Pays, Is.EqualTo(1));
            int slot = _school.SlotsDone % GameCalendar.SlotsPerYear;
            Assert.That(GameCalendar.Date(slot, _loop.DayIndex - 1).day, Is.EqualTo(WorkRules.PayDay));
            Assert.That(Run(0).Stop, Is.EqualTo(OfflineStop.Popup));
        }

        // 일반 고교 첫 해: 고르는 칸을 마치고 그 장소로 간 장소 칸을 시작해 도착해요.
        private void SchoolPlaceSlot(Place place)
        {
            _school = new SchoolLifeSession(TestData.Choices(), TestData.Schools(), _rules, new FakeRandom());
            _school.Start(2, "male", TestData.GeneralHigh);
            _loop = new TownLoop(_school, _rules);
            Assert.That(_loop.Begin(), Is.EqualTo(SlotKind.Choice));
            _school.Choose(_loop.Slot.Affordable[0]);
            _loop.Finish(Place.School);
            _loop.Tap(place);
            Assert.That(_loop.Begin(), Is.EqualTo(SlotKind.Place));
            _loop.Arrive();
            _work = null;
        }

        [Test]
        public void SchoolPlaceRuns()
        {
            SchoolPlaceSlot(Place.School);
            Tick(_loop, 5);
            var host = new FakeHost();
            OfflineReport report = Run(100000L, host);
            string ran = Snapshot(_school);

            SchoolPlaceSlot(Place.School);
            Tick(_loop, 5);
            Tick(_loop, 400); // 100000ms = 250ms 400걸음
            Assert.That(report.Stop, Is.EqualTo(OfflineStop.TimeUsed));
            Assert.That(host.Slots, Is.GreaterThanOrEqualTo(1), "칸이 끝나고 다음 칸도 이어서 갔어요");
            Assert.That(Snapshot(_school), Is.EqualTo(ran));
        }

        // 걸음마다 칸이 끝나면 다음 칸으로 이어요 (끊지 않은 판).
        private static void Tick(TownLoop loop, int steps)
        {
            for (var i = 0; i < steps; i++)
            {
                if (loop.Tick(TownLoop.MaxStep))
                {
                    loop.Begin();
                    loop.Arrive();
                }
            }
        }

        private static string Snapshot(SchoolLifeSession school)
        {
            var text = $"{school.SlotsDone}|{school.Money}";
            foreach (GaugeType type in Enum.GetValues(typeof(GaugeType)))
            {
                text += $"|{school.Gauges.Get(type)}";
            }

            return text;
        }

        [Test]
        public void NightEventsDeferred()
        {
            WorkSlotRig();
            _work.Events.Schedule(WorkEventKind.ForcedOvertime, 26); // 3월 27일, 밤 (3월 25~31일)
            var host = new FakeHost();
            Run(Millis(40), host);
            int first = host.LinesPerDay.FindIndex(count => count > 0);
            Assert.That(GameCalendar.IsNight(26), Is.True);
            Assert.That(first, Is.EqualTo(30), "밤을 건너뛴 3월 31일(날 번호 30) 하루가 지날 때 놓쳐요");
        }

        [Test]
        public void HostCalled()
        {
            WorkSlotRig();
            var host = new FakeHost();
            Run(Millis(10), host);
            Assert.That(host.Days, Is.EqualTo(10));
            Assert.That(host.Slots, Is.EqualTo(0));

            WorkSlotRig();
            int slotDays = _loop.DaysInSlot;
            host = new FakeHost();
            OfflineReport report = Run(Millis(slotDays), host);
            Assert.That(host.Slots, Is.EqualTo(1));
            Assert.That(host.Days, Is.EqualTo(slotDays));
            Assert.That(report.Stop, Is.EqualTo(OfflineStop.TimeUsed));
        }

        [Test]
        public void HostStopsBeforeNextSlot()
        {
            WorkSlotRig();
            var host = new FakeHost(() => OfflineStop.StageStep);
            OfflineReport report = Run(Millis(1000), host);
            Assert.That(host.Slots, Is.EqualTo(1));
            Assert.That(report.Stop, Is.EqualTo(OfflineStop.StageStep));
            Assert.That(_loop.Slot, Is.Null, "다음 칸은 시작하지 않았어요");
        }

        // 고르는 칸 앞의 일반고 판이에요 (칸 사이). 체력은 바닥보다 낮아요.
        private void ChoiceRig()
        {
            _school = new SchoolLifeSession(TestData.Choices(), TestData.Schools(), _rules, new FakeRandom());
            _school.Start(2, "male", TestData.GeneralHigh);
            SetGauge(_school, GaugeType.Stamina, 5);
            _loop = new TownLoop(_school, _rules);
            _work = null;
        }

        // 체력이 0 아래라 입원 칸이 올 직장 판이에요 (칸 사이).
        private void HospitalRig()
        {
            WorkRig();
            _school.Gauges.Set(GaugeType.Stamina, -100);
            _school.Choose(_school.BeginSlot().Affordable[0]);
        }

        [Test]
        public void ChoiceSlotStops()
        {
            ChoiceRig();
            OfflineReport report = Run(Millis(5));
            Assert.That(report.Stop, Is.EqualTo(OfflineStop.NeedsChoice));
            Assert.That(report.Days, Is.EqualTo(0));
            Assert.That(_loop.Kind, Is.EqualTo(SlotKind.Choice));
            Assert.That(_loop.Slot, Is.Not.Null);
            string ran = Snapshot(_school);

            ChoiceRig();
            _loop.Begin();
            Assert.That(ran, Is.EqualTo(Snapshot(_school)), "멈춘 칸의 게이지는 바닥으로 올리지 않아요");
            Assert.That(_school.Gauges.Get(GaugeType.Stamina), Is.LessThan(OfflineRules.SurvivalFloor));
        }

        [Test]
        public void HospitalSlotStops()
        {
            HospitalRig();
            OfflineReport report = Run(Millis(5));
            Assert.That(report.Stop, Is.EqualTo(OfflineStop.Hospital));
            Assert.That(_loop.Kind, Is.EqualTo(SlotKind.Hospital));
            Assert.That(report.Days, Is.EqualTo(0));
            string ran = Snapshot(_school);

            HospitalRig();
            _loop.Begin();
            Assert.That(ran, Is.EqualTo(Snapshot(_school)), "입원 칸의 게이지는 바닥으로 올리지 않아요");
            Assert.That(_school.Gauges.Get(GaugeType.Stamina), Is.LessThan(OfflineRules.SurvivalFloor));
        }

        [Test]
        public void PausedSlotStops()
        {
            _school = new SchoolLifeSession(TestData.Choices(), TestData.Schools(), _rules, new FakeRandom());
            _school.Start(2, "male", TestData.GeneralHigh);
            _loop = new TownLoop(_school, _rules);
            Assert.That(_loop.Begin(), Is.EqualTo(SlotKind.Choice));
            _school.Choose(_loop.Slot.Affordable[0]);
            _loop.Finish(Place.School);
            SetGauge(_school, GaugeType.Mental, 20);
            _loop.Tap(Place.Academy); // 여름방학 칸에는 학교가 쉬어서 학원으로 가요
            Assert.That(_loop.Begin(), Is.EqualTo(SlotKind.Place));
            _loop.Arrive();
            Assert.That(_loop.Paused, Is.True, "위험해서 멈춘 칸이에요");
            OfflineReport report = Run(Millis(5));
            Assert.That(report.Stop, Is.EqualTo(OfflineStop.NeedsChoice));
            Assert.That(report.Days, Is.EqualTo(0));
        }

        // 직장 단계도 같아요: 위험해서 멈춘 장소 칸은 꺼 둔 진행이 골라야 하는 곳으로 보고 멈춰요 (결정 348).
        [Test]
        public void WorkPausedSlotStops()
        {
            WorkRig();
            SetGauge(_school, GaugeType.Mental, DangerMental);
            _loop.Tap(Place.School); // 직장 단계에서 학교 버튼은 회사예요
            Assert.That(_loop.Begin(), Is.EqualTo(SlotKind.Place));
            _loop.Arrive();
            Assert.That(_loop.Paused, Is.True, "위험해서 멈춘 칸이에요");
            OfflineReport report = Run(Millis(5));
            Assert.That(report.Stop, Is.EqualTo(OfflineStop.NeedsChoice));
            Assert.That(report.Days, Is.EqualTo(0));
        }

        // 기간 앞의 판이에요: 일반고 시작 판에서 효과 없는 기간을 시작해 요청한 날까지 지나 둬요.
        private SpanLoop SpanRig(EffectPlan plan, int startDay = 0)
        {
            ChoiceRig();
            var span = new SpanLoop(_school, plan);
            for (var i = 0; i < startDay; i++)
            {
                span.TickDay();
            }

            return span;
        }

        private OfflineReport RunSpan(SpanLoop span, long millis, FakeHost host = null) =>
            new OfflineRun(_loop, _school, _work, host ?? new FakeHost()).RunSpan(span, millis);

        [Test]
        public void SpanRuns()
        {
            SpanLoop span = SpanRig(EffectPlan.Of(0), 100);
            Assert.That(span.DayIndex, Is.EqualTo(100));
            OfflineReport report = RunSpan(span, Millis(30));
            Assert.That(span.DayIndex, Is.EqualTo(130));
            Assert.That(report.Days, Is.EqualTo(30));
            Assert.That(report.Stop, Is.EqualTo(OfflineStop.TimeUsed));
            Assert.That(span.Done, Is.False);
        }

        [Test]
        public void SpanEndsWhenTheYearEnds()
        {
            SpanLoop span = SpanRig(EffectPlan.Of(0), 100);
            OfflineReport report = RunSpan(span, Millis(400));
            Assert.That(span.Done, Is.True);
            Assert.That(span.DayIndex, Is.EqualTo(SpanLoop.DaysInSpan));
            Assert.That(report.Stop, Is.EqualTo(OfflineStop.SpanEnded));
            Assert.That(report.Days, Is.EqualTo(SpanLoop.DaysInSpan - 100));
            Assert.That(report.UsedMillis, Is.LessThan(Millis(400)), "기간이 끝난 뒤의 시간은 쓰지 않아요");
            Assert.That(_school.IsSpanRunning, Is.False);
        }

        [Test]
        public void SpanCapsAndRestoresSpeed()
        {
            SpanLoop span = SpanRig(EffectPlan.Of(0));
            span.Speed = 4f;
            OfflineReport report = RunSpan(span, 10L * 3600 * 1000);
            Assert.That(span.Speed, Is.EqualTo(4f));
            Assert.That(report.Capped, Is.True);
            Assert.That(report.Stop, Is.EqualTo(OfflineStop.SpanEnded), "한 해는 8시간보다 훨씬 짧아요");
            Assert.That(span.Done, Is.True);
        }

        [Test]
        public void SpanHostAndFloor()
        {
            SpanLoop span = SpanRig(EffectPlan.Of(GaugeType.Stamina, -15, 0));
            SetGauge(_school, GaugeType.Stamina, OfflineRules.SurvivalFloor);
            var host = new FakeHost { Watch = () => _school.Gauges.Get(GaugeType.Stamina) };
            OfflineReport report = RunSpan(span, Millis(400), host);
            Assert.That(host.Days, Is.EqualTo(report.Days));
            Assert.That(host.Slots, Is.EqualTo(0), "기간에는 칸이 없어요");
            Assert.That(host.WatchedPerDay, Is.All.GreaterThanOrEqualTo(OfflineRules.SurvivalFloor));
        }

        // 호스트의 하루 처리(본가 월말 체력 -1 같은 것)가 바닥 아래로 내려도 하루가 끝나면 바닥이에요: 바닥은 호스트 뒤에
        // 맞춰요 (구현계획_주거 Task 6, 결정 236).
        [Test]
        public void AfterDayKeepsFloor()
        {
            WorkSlotRig();
            SetGauge(_school, GaugeType.Stamina, 12);
            var host = new FakeHost { Watch = () => _school.Gauges.Get(GaugeType.Stamina) };
            host.DayEffect = () => _school.AddGauge(GaugeType.Stamina, -5);
            Run(Millis(1), host);
            Assert.That(_school.Gauges.Get(GaugeType.Stamina), Is.EqualTo(OfflineRules.SurvivalFloor));
        }

        // 줄지 않는 기간이면 3인 게이지는 3 그대로예요 (바닥까지 올리지 않아요).
        [Test]
        public void FloorDoesNotHeal()
        {
            SpanLoop span = SpanRig(EffectPlan.Of(0), 100);
            SetGauge(_school, GaugeType.Stamina, 3);
            OfflineReport report = RunSpan(span, Millis(30));
            Assert.That(report.Days, Is.EqualTo(30));
            Assert.That(_school.Gauges.Get(GaugeType.Stamina), Is.EqualTo(3));
        }

        // 바닥은 10과 시작할 때 값 가운데 작은 쪽이에요: 12에서 줄면 10, 3에서 줄면 3에서 멈춰요.
        [TestCase(12, OfflineRules.SurvivalFloor)]
        [TestCase(3, 3)]
        public void FloorIsStartOrTen(int start, int floor)
        {
            SpanLoop span = SpanRig(EffectPlan.Of(GaugeType.Stamina, -15, 0));
            SetGauge(_school, GaugeType.Stamina, start);
            var host = new FakeHost { Watch = () => _school.Gauges.Get(GaugeType.Stamina) };
            RunSpan(span, Millis(400), host);
            Assert.That(host.WatchedPerDay, Is.All.GreaterThanOrEqualTo(floor));
            Assert.That(_school.Gauges.Get(GaugeType.Stamina), Is.EqualTo(floor), "줄어서 바닥에 닿아요");
        }

        [Test]
        public void SpanCleansUpWhenTheHostThrows()
        {
            SpanLoop span = SpanRig(EffectPlan.Of(0));
            span.Speed = 2f;
            var run = new OfflineRun(_loop, _school, _work, new ThrowingHost());
            Assert.Throws<InvalidOperationException>(() => run.RunSpan(span, Millis(5)));
            Assert.That(span.Speed, Is.EqualTo(2f));
            int days = span.DayIndex;
            span.TickDay();
            Assert.That(span.DayIndex, Is.EqualTo(days + 1), "기간은 계속 흐르고, 구독은 풀렸어요");
            Assert.That(ThrowingHost.Calls, Is.EqualTo(1), "풀린 뒤에는 호스트를 부르지 않아요");
        }

        private sealed class ThrowingHost : IOfflineHost
        {
            public static int Calls { get; private set; }

            public ThrowingHost() => Calls = 0;

            public OfflineStop BeforeNextSlot() => OfflineStop.TimeUsed;

            public void AfterSlot(OfflineReport report)
            {
            }

            public void AfterDay(OfflineReport report)
            {
                Calls++;
                throw new InvalidOperationException("호스트 오류");
            }
        }

        [Test]
        public void StopsAtYearEnd()
        {
            WorkRig();
            int yearEnd = _school.SlotsDone + GameCalendar.SlotsPerYear;
            var host = new FakeHost(() => _school.SlotsDone >= yearEnd ? OfflineStop.StageStep : OfflineStop.TimeUsed);
            OfflineReport report = Run(Millis(5 * GameCalendar.DaysInYear), host);
            Assert.That(report.Stop, Is.EqualTo(OfflineStop.StageStep));
            Assert.That(_school.SlotsDone, Is.EqualTo(yearEnd), "결산 앞에서 멈추고 다음 해로 넘어가지 않아요");
            Assert.That(report.Days, Is.EqualTo(GameCalendar.DaysInYear));
            Assert.That(host.Slots, Is.EqualTo(GameCalendar.SlotsPerYear));
            Assert.That(_loop.Slot, Is.Null);
        }

        // 일반고 첫 해 장소 칸을 마치면 다음 칸이 고르는 칸이에요. 보기는 칸이 시작될 때 이미 뽑혀 있어요.
        [Test]
        public void StopsAtChoice()
        {
            SchoolPlaceSlot(Place.School);
            OfflineReport report = Run(Millis(1000));
            Assert.That(report.Stop, Is.EqualTo(OfflineStop.NeedsChoice));
            Assert.That(_loop.Kind, Is.EqualTo(SlotKind.Choice));
            Assert.That(_loop.SlotLocked, Is.False);
            Assert.That(_loop.Slot.Options, Has.Count.EqualTo(3), "보기는 이미 뽑혀 있어요");
            Assert.That(_loop.Slot.Affordable, Is.Not.Empty);
            List<string> ids = _loop.Slot.Options.ConvertAll(choice => choice.id);

            SchoolPlaceSlot(Place.School);
            while (!_loop.Tick(TownLoop.MaxStep))
            {
            }

            _loop.Begin();
            Assert.That(ids, Is.EqualTo(_loop.Slot.Options.ConvertAll(choice => choice.id)),
                "멈춘 칸의 보기는 끊김 없이 이어 간 판과 같아요");
        }

        // 게이지는 날마다 바닥으로 올라 가서, 꺼 둔 동안 새로 입원 칸이 오는 일은 없어요. 입원 칸 앞에서 시작한 판이에요.
        [Test]
        public void StopsAtHospital()
        {
            HospitalRig();
            var host = new FakeHost();
            long money = _school.Money;
            OfflineReport report = Run(Millis(1000), host);
            Assert.That(report.Stop, Is.EqualTo(OfflineStop.Hospital));
            Assert.That(_loop.Kind, Is.EqualTo(SlotKind.Hospital));
            Assert.That(report.UsedMillis, Is.EqualTo(0L), "입원 칸에서는 시간을 쓰지 않아요");
            Assert.That(host.Days, Is.EqualTo(0));
            Assert.That(host.Slots, Is.EqualTo(0));
            Assert.That(report.MoneyAfter, Is.EqualTo(money));
        }

        [Test]
        public void StopsAtFamilyPopup()
        {
            WorkSlotRig();
            int popupAt = _school.SlotsDone + 2;
            var host = new FakeHost(() => _school.SlotsDone >= popupAt ? OfflineStop.Popup : OfflineStop.TimeUsed);
            OfflineReport report = Run(Millis(1000), host);
            Assert.That(report.Stop, Is.EqualTo(OfflineStop.Popup));
            Assert.That(_school.SlotsDone, Is.EqualTo(popupAt));
            Assert.That(host.Slots, Is.EqualTo(2));
            Assert.That(_loop.Slot, Is.Null, "팝업을 띄우기 전에 다음 칸을 시작하지 않아요");
        }
    }
}
