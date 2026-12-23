using NUnit.Framework;
using NthLife.Core;
using NthLife.DataModels;
using NthLife.Gauges;
using NthLife.Life;

namespace NthLife.Tests
{
    /// <summary>
    /// WorkSession에 이은 팀: 고용·부서·장비, 해 시작 실적·평판·성과급, 이직·사직 초기화 (구현계획_팀부서장비 Task 2,
    /// 결정 561~568). 세션 만들기와 칸 진행은 뼈대 WorkSessionTests의 도우미를 써요.
    /// </summary>
    public sealed class WorkTeamSessionTests
    {
        private PrototypeRulesData _rules;

        [SetUp]
        public void SetUp() => _rules = TestData.Rules();

        // 첫 승진 1년인 사무직이 직급 level이 될 때까지 한 해씩 지나요. 돈은 넉넉히 넣어요.
        private (SchoolLifeSession school, WorkSession work) AtLevel(int level)
        {
            var (school, work) = WorkSessionTests.BeginWork(_rules, 84, WorkSessionTests.Start(firstYears: 1));
            for (var year = 0; work.Level < level && year < 12; year++)
            {
                WorkSessionTests.Year(school, Place.Home);
                WorkSessionTests.SettleWithExam(work);
            }

            Assert.That(work.Level, Is.EqualTo(level));
            school.AddMoney(100000000);
            return (school, work);
        }

        private static void HireAll(WorkSession work, params Dept[] depts)
        {
            for (var i = 0; i < depts.Length; i++)
            {
                Assert.That(work.Hire(), Is.True);
                Assert.That(work.Assign(i, depts[i]), Is.True);
            }
        }

        [Test]
        public void HireNeedsLevelTwo()
        {
            var (school, work) = WorkSessionTests.BeginWork(_rules, 50);
            school.AddMoney(100000000);
            Assert.That(work.Level, Is.EqualTo(1));
            Assert.That(work.CanHire, Is.False);
            Assert.That(work.Hire(), Is.False);
            Assert.That(work.Team.Members, Is.Empty);
        }

        [Test]
        public void HirePaysAndRaisesPerformance()
        {
            var (school, work) = AtLevel(2);
            long money = school.Money;
            int performance = work.Performance;

            Assert.That(work.CanHire, Is.True);
            Assert.That(work.Hire(), Is.True);

            Assert.That(money - school.Money, Is.EqualTo(work.MonthlyPay * 2L));
            Assert.That(work.Performance, Is.EqualTo(performance + TeamRules.MemberPerformance));
            Assert.That(work.Team.Members.Count, Is.EqualTo(1));
        }

        [Test]
        public void HireFailsWithoutMoneyOrRoom()
        {
            var (school, work) = AtLevel(2);
            school.AddMoney(-school.Money + work.MonthlyPay * 2L - 1);
            Assert.That(work.Hire(), Is.False);
            Assert.That(school.Money, Is.EqualTo(work.MonthlyPay * 2L - 1));
            Assert.That(work.Team.Members, Is.Empty);

            school.AddMoney(100000000);
            for (var i = 0; i < TeamRules.MaxMembers; i++)
            {
                Assert.That(work.Hire(), Is.True);
            }

            Assert.That(work.CanHire, Is.False, "팀원은 3명까지예요");
        }

        // 부서 없음에서 처음 정하는 것은 세지 않고, 바꾸기는 후배마다 한 해에 한 번이에요 (결정 664).
        [Test]
        public void DeptChangesOnceAYear()
        {
            var (school, work) = AtLevel(3);
            HireAll(work, Dept.Planning, Dept.Sales);
            Assert.That(work.Assign(0, Dept.Dev), Is.True, "한 번");
            Assert.That(work.Assign(0, Dept.Sales), Is.False, "두 번째");
            Assert.That(work.Assign(0, Dept.Dev), Is.True, "같은 부서는 바꾸는 게 아니에요");
            Assert.That(work.Team.Members[0].Dept, Is.EqualTo(Dept.Dev));
            Assert.That(work.Assign(1, Dept.Dev), Is.True, "후배마다 따로 세요");

            WorkSessionTests.Year(school, Place.Home);
            WorkSessionTests.SettleWithExam(work);
            Assert.That(work.Assign(0, Dept.Sales), Is.True, "해가 바뀌면 다시 돼요");
        }

        [Test]
        public void AssignNeedsLevelThree()
        {
            var (_, work) = AtLevel(2);
            work.Hire();
            Assert.That(work.CanAssign(0), Is.False);
            Assert.That(work.Assign(0, Dept.Dev), Is.False);
            Assert.That(work.Team.Members[0].Dept, Is.EqualTo(Dept.None));

            var (_, third) = AtLevel(3);
            third.Hire();
            Assert.That(third.CanAssign(1), Is.False, "없는 번호예요");
            Assert.That(third.Assign(0, Dept.Dev), Is.True);
            Assert.That(third.Team.Members[0].Dept, Is.EqualTo(Dept.Dev));
        }

        [Test]
        public void BuyPaysOnceAndMonitorRaisesPerformance()
        {
            var (school, work) = AtLevel(2);
            long money = school.Money;
            int performance = work.Performance;

            Assert.That(work.Buy(Equipment.Monitor), Is.True);
            Assert.That(money - school.Money, Is.EqualTo(work.MonthlyPay * 3L));
            Assert.That(work.Performance, Is.EqualTo(performance + TeamRules.MonitorPerformance));
            Assert.That(work.Buy(Equipment.Monitor), Is.False, "이미 있어요");
            Assert.That(work.Buy(Equipment.Chair), Is.True);
            Assert.That(work.TeamChairPercent, Is.EqualTo(TeamRules.ChairRestPercent));
        }

        [Test]
        public void BuyWorksAtLevelOneButNeedsMoney()
        {
            var (school, work) = WorkSessionTests.BeginWork(_rules, 50);
            Assert.That(work.CanBuy(Equipment.Coffee), Is.EqualTo(school.Money >= work.MonthlyPay));
            school.AddMoney(-school.Money);
            Assert.That(work.Buy(Equipment.Coffee), Is.False);
            Assert.That(work.Team.Has(Equipment.Coffee), Is.False);
            school.AddMoney(work.MonthlyPay);
            Assert.That(work.Buy(Equipment.Coffee), Is.True);
        }

        [Test]
        public void NextYearStartAddsTeam()
        {
            var (school, work) = AtLevel(3);
            HireAll(work, Dept.Dev, Dept.Dev, Dept.Dev);
            work.Buy(Equipment.Monitor);

            WorkSessionTests.Year(school, Place.Home);
            WorkSessionTests.SettleWithExam(work);

            int ability = school.Gauges.Get(JobPrepRules.CareerAbility(Career.Office, Education.University));
            Assert.That(work.Performance, Is.EqualTo(System.Math.Min(100, ability + 9 + 3)));
        }

        [Test]
        public void NextYearStartClampsAt100()
        {
            var (school, work) = AtLevel(3);
            HireAll(work, Dept.Dev, Dept.Dev, Dept.Dev);
            school.AddGauge(JobPrepRules.CareerAbility(Career.Office, Education.University), 100);
            WorkSessionTests.Year(school, Place.Home);
            WorkSessionTests.SettleWithExam(work);
            Assert.That(work.Performance, Is.EqualTo(100));
        }

        [Test]
        public void PlanningRaisesReputationEachYear()
        {
            var (school, work) = AtLevel(3);
            HireAll(work, Dept.Planning, Dept.Planning);
            int reputation = work.Reputation;

            WorkSessionTests.Year(school, Place.Home);
            WorkSessionTests.SettleWithExam(work);

            Assert.That(work.Reputation, Is.EqualTo(System.Math.Min(100, reputation + 2)));
        }

        [Test]
        public void PlanningReputationStopsAt100()
        {
            var (school, work) = AtLevel(3);
            HireAll(work, Dept.Planning, Dept.Planning);
            for (var i = 0; work.Reputation < 100 && i < 60; i++)
            {
                work.HandleOutage();
            }

            Assert.That(work.Reputation, Is.EqualTo(100));
            WorkSessionTests.Year(school, Place.Home);
            WorkSessionTests.SettleWithExam(work);
            Assert.That(work.Reputation, Is.EqualTo(100));
        }

        [Test]
        public void SalesRaiseBonus()
        {
            Assert.That(TeamRules.SalesBonus(1000000, 0), Is.EqualTo(1000000));
            Assert.That(TeamRules.SalesBonus(1000000, 2), Is.EqualTo(1200000));
            Assert.That(TeamRules.SalesBonus(0, 3), Is.EqualTo(0));
            Assert.That(TeamRules.SalesBonus(15, 1), Is.EqualTo(17), "16.5는 0에서 먼 쪽(17)이에요");
            Assert.That(TeamRules.SalesBonus(35, 1), Is.EqualTo(39), "38.5도 짝수(38)가 아니라 39예요");

            var (school, work) = AtLevel(3);
            WorkSessionTests.Year(school, Place.Home);
            HireAll(work, Dept.Sales, Dept.Sales);
            int plain = WorkRules.Bonus(work.MonthlyPay, work.Performance);
            Assert.That(plain, Is.GreaterThan(0));
            Assert.That(work.Preview().Bonus, Is.EqualTo(TeamRules.SalesBonus(plain, 2)));
        }

        [Test]
        public void ChangeCompanyClearsTeam()
        {
            var (_, work) = AtLevel(3);
            HireAll(work, Dept.Dev);
            work.Buy(Equipment.Chair);

            work.BeginTransfer();
            work.ChangeCompany(WorkSessionTests.Start(grade: "A"));

            Assert.That(work.Team.Members, Is.Empty);
            Assert.That(work.Team.Has(Equipment.Chair), Is.False);
            Assert.That(work.TeamChairPercent, Is.EqualTo(0));
            Assert.That(work.Team.NameCursor, Is.EqualTo(0));
        }

        [Test]
        public void ResignClearsTeam()
        {
            var (school, work) = AtLevel(2);
            work.Hire();
            work.Buy(Equipment.Monitor);

            work.RequestResign();
            WorkSessionTests.Year(school, Place.Home);
            WorkSessionTests.SettleWithExam(work);

            Assert.That(work.Resigned, Is.True);
            Assert.That(work.Team.Members, Is.Empty);
            Assert.That(work.Team.Has(Equipment.Monitor), Is.False);
            Assert.That(work.CanHire, Is.False, "일하는 중이 아니에요");
        }

        // 정년퇴직 결산도 팀과 장비를 비워요 (결정 571): 노후 쉬기에 의자 덤이 안 붙고, 저장 검사와도 맞아요.
        [Test]
        public void RetirementClearsTeamAndSaveStaysValid()
        {
            var (school, work) = AtLevel(3);
            HireAll(work, Dept.Dev, Dept.Sales);
            work.Buy(Equipment.Chair);

            work.ReserveRetirement();
            WorkSessionTests.Year(school, Place.Home);
            WorkSessionTests.SettleWithExam(work);

            Assert.That(work.IsRetired, Is.True);
            Assert.That(work.Team.Members, Is.Empty);
            Assert.That(work.TeamChairPercent, Is.EqualTo(0));
            var career = new CareerData();
            var life = new WorkLifeSaveData();
            var dev = new DevSaveData();
            work.ToSave(career, life, dev);
            Assert.That(WorkTeam.IsValid(life.team), Is.True);
            Assert.That(life.team.members_dept, Is.Empty);
            Assert.That(life.team.equipment_mask, Is.EqualTo(0));
        }

        [Test]
        public void ParentingYearStaysInRange()
        {
            var (school, work) = AtLevel(3);
            HireAll(work, Dept.Dev, Dept.Dev, Dept.Dev);
            work.Buy(Equipment.Monitor);
            WorkSessionTests.Slot(school, Place.Work);
            WorkSessionTests.Slot(school, Place.Work);
            work.StartParentalLeave(2);
            WorkSessionTests.ParentingSlot(school);
            WorkSessionTests.ParentingSlot(school);
            Assert.That(work.Performance, Is.InRange(0, 100));

            YearEndReport report = work.Settle();

            Assert.That(report.Bonus, Is.GreaterThanOrEqualTo(0));
            Assert.That(work.Performance, Is.InRange(0, 100));
            Assert.That(work.Team.Members.Count, Is.EqualTo(3), "육아휴직에서는 팀이 그대로예요");
        }

        // ---- 팀원 피로와 사직서 대기 (Task 6, 결정 565) ----

        private static void NextYear(SchoolLifeSession school, WorkSession work)
        {
            WorkSessionTests.Year(school, Place.Home);
            WorkSessionTests.SettleWithExam(work);
        }

        // 사건 대기열에 있는 사직서(날이 안 된 것, 줄 선 것, 떠 있는 것)의 수예요.
        private static int ResignationBubbles(WorkSession work)
        {
            WorkEventsSaveData events = work.Events.ToSave();
            int kind = (int)WorkEventKind.TeamResignation;
            return events.pending_kinds.FindAll(k => k == kind).Count + events.queue.FindAll(k => k == kind).Count
                + (events.has_active && events.active_kind == kind ? 1 : 0);
        }

        [Test]
        public void SettleRaisesFatigueEachYear()
        {
            var (school, work) = AtLevel(2);
            Assert.That(work.Hire(), Is.True);
            NextYear(school, work);
            Assert.That(work.Team.Members[0].Fatigue, Is.EqualTo(1));
            NextYear(school, work);
            Assert.That(work.Team.Members[0].Fatigue, Is.EqualTo(2));
        }

        [Test]
        public void FatiguedMemberQueuesOneResignationAtYearStart()
        {
            var (school, work) = AtLevel(2);
            Assert.That(work.Hire(), Is.True);
            for (var year = 1; year <= 3; year++)
            {
                NextYear(school, work);
                Assert.That(ResignationBubbles(work), Is.EqualTo(0), year + "년째");
            }

            NextYear(school, work);
            Assert.That(work.Team.ResigningMembers().Count, Is.EqualTo(1));
            Assert.That(ResignationBubbles(work), Is.EqualTo(1));
            Assert.That(work.Events.Waiting, Is.GreaterThanOrEqualTo(1));

            NextYear(school, work);
            Assert.That(ResignationBubbles(work), Is.EqualTo(1), "안 눌러도 쌓이지 않아요 (R4)");
        }

        [Test]
        public void ResignSettleLeavesNoTeamAndNoResignationBubble()
        {
            var (school, work) = AtLevel(2);
            Assert.That(work.Hire(), Is.True);
            for (var year = 1; year <= 3; year++)
            {
                NextYear(school, work);
            }

            work.RequestResign();
            NextYear(school, work);

            Assert.That(work.Resigned, Is.True);
            Assert.That(work.Team.Members, Is.Empty);
            Assert.That(ResignationBubbles(work), Is.EqualTo(0));
        }
    }
}
