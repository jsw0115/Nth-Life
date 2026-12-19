using System;
using System.Text.RegularExpressions;
using NUnit.Framework;
using NthLife.Core;
using NthLife.DataModels;
using NthLife.Gauges;
using NthLife.Life;
using UnityEngine;

namespace NthLife.Tests
{
    /// <summary>
    /// 일터 팀의 저장·불러오기: 왕복, 팀 칸이 없는 예전 세이브, 범위 밖 값, 이름 번호 (구현계획_팀부서장비 Task 4,
    /// 결정 561~564). 저장은 팀원 이름 없이 부서·장비 비트·이름 번호만 담고 이름은 순서로 다시 만들어요.
    /// </summary>
    public sealed class WorkTeamSaveTests
    {
        // 저장 칸 묶음과 그 시점의 학교예요 (새 세션을 되살릴 때 학교도 같이 되살려요).
        private sealed class Snap
        {
            public SchoolLifeSession School;
            public WorkStartSaveData Start;
            public CareerData Career = new CareerData();
            public WorkLifeSaveData Life = new WorkLifeSaveData();
            public DevSaveData Dev = new DevSaveData();
        }

        private PrototypeRulesData _rules;

        [SetUp]
        public void SetUp() => _rules = TestData.Rules();

        // 첫 승진 1년인 사무직이 직급 level이 될 때까지 한 해씩 지나요. 돈은 넉넉히 넣어요.
        private Snap AtLevel(int level, Action<WorkSession> team = null)
        {
            var (school, work) = WorkSessionTests.BeginWork(_rules, 84, WorkSessionTests.Start(firstYears: 1));
            for (var year = 0; work.Level < level && year < 12; year++)
            {
                WorkSessionTests.Year(school, Place.Home);
                WorkSessionTests.SettleWithExam(work);
            }

            Assert.That(work.Level, Is.EqualTo(level));
            school.AddMoney(100000000);
            team?.Invoke(work);
            var snap = new Snap { School = school, Start = work.StartToSave() };
            work.ToSave(snap.Career, snap.Life, snap.Dev);
            return snap;
        }

        // 개발 2·기획 1, 모니터와 의자를 갖춘 팀이에요.
        private static void FullTeam(WorkSession work)
        {
            Dept[] depts = { Dept.Dev, Dept.Dev, Dept.Planning };
            for (var i = 0; i < depts.Length; i++)
            {
                Assert.That(work.Hire(), Is.True);
                Assert.That(work.Assign(i, depts[i]), Is.True);
            }

            Assert.That(work.Buy(Equipment.Monitor) && work.Buy(Equipment.Chair), Is.True);
        }

        private WorkSession NewTarget(Snap snap)
        {
            var school = new SchoolLifeSession(TestData.Choices(), TestData.Schools(), _rules, new FakeRandom());
            school.Restore(snap.School.ToSave());
            school.RestoreSlot(snap.School.ToSlotSave());
            return new WorkSession(school, WorkStart.From(snap.Start), new LoanLedger());
        }

        private WorkSession Revive(Snap snap)
        {
            WorkSession work = NewTarget(snap);
            work.Restore(snap.Career, snap.Life, snap.Dev);
            return work;
        }

        // 저장 칸은 JSON으로 복사해서 시험마다 따로 고쳐요 (학교는 읽기만 해요).
        private static Snap Copy(Snap snap) => new Snap
        {
            School = snap.School, Start = snap.Start, Dev = snap.Dev,
            Career = JsonUtility.FromJson<CareerData>(JsonUtility.ToJson(snap.Career)),
            Life = JsonUtility.FromJson<WorkLifeSaveData>(JsonUtility.ToJson(snap.Life)),
        };

        // 사직하고 떠난 세션의 저장 값이에요 (붙어 있지 않고, 팀은 그대로 둬요).
        private static void Left(Snap snap)
        {
            snap.Career.attached = false;
            snap.Career.resigned = true;
            snap.Career.resign_pending = false;
            snap.Career.seeking = false;
        }

        // 고친 값으로 되살리면 팀 이야기로 ArgumentException이고, 세션은 처음 그대로예요.
        private void AssertRejected(Snap snap, Action<Snap> spoil)
        {
            Snap bad = Copy(snap);
            spoil(bad);
            WorkSession work = NewTarget(bad);
            var error = Assert.Throws<ArgumentException>(() => work.Restore(bad.Career, bad.Life, bad.Dev));
            Assert.That(error.Message, Does.Contain("팀"));
            Assert.That(work.Team.Members, Is.Empty);
            Assert.That(work.Team.Has(Equipment.Monitor), Is.False);
            Assert.That(work.Team.NameCursor, Is.EqualTo(0));
            Assert.That(work.PayCount, Is.EqualTo(0));
        }

        [Test]
        public void TeamRoundTrips()
        {
            Snap snap = AtLevel(3, FullTeam);
            Assert.That(snap.Life.team.members_dept, Is.EqualTo(new[] { 2, 2, 1 }));
            Assert.That(snap.Life.team.equipment_mask, Is.EqualTo(0b011));
            Assert.That(snap.Life.team.name_cursor, Is.EqualTo(3));

            WorkSession revived = Revive(snap);

            Assert.That(revived.Team.Members.Count, Is.EqualTo(3));
            Assert.That(revived.Team.Members[0].Name, Is.EqualTo(TeamRules.s_names[0]));
            Assert.That(revived.Team.Members[2].Name, Is.EqualTo(TeamRules.s_names[2]));
            Assert.That(revived.Team.Members[2].Dept, Is.EqualTo(Dept.Planning));
            Assert.That(revived.Team.Has(Equipment.Monitor) && revived.Team.Has(Equipment.Chair), Is.True);
            Assert.That(revived.Team.Has(Equipment.Coffee), Is.False);
            Assert.That(revived.Team.NameCursor, Is.EqualTo(3));
            LifeSaveAssert.AreSame(snap.Life.team, revived.Team.ToSave());
        }

        [Test]
        public void TeamRoundTripsThroughJson()
        {
            Snap snap = AtLevel(3, FullTeam);
            snap.Life = JsonUtility.FromJson<WorkLifeSaveData>(JsonUtility.ToJson(snap.Life));
            WorkSession revived = Revive(snap);
            Assert.That(revived.Team.Members.Count, Is.EqualTo(3));
            Assert.That(revived.Team.Members[1].Dept, Is.EqualTo(Dept.Dev));
            Assert.That(revived.Team.Has(Equipment.Chair), Is.True);
        }

        [Test]
        public void OldSaveWithoutTeamOpensEmpty()
        {
            Snap snap = AtLevel(3, FullTeam);
            string json = Regex.Replace(JsonUtility.ToJson(snap.Life), ",\"team\":\\{[^}]*\\}", string.Empty);
            Assert.That(json, Does.Not.Contain("team"), "예전 세이브처럼 team 칸이 없어요");
            snap.Life = JsonUtility.FromJson<WorkLifeSaveData>(json);

            WorkSession revived = Revive(snap);

            Assert.That(revived.Team.Members, Is.Empty);
            Assert.That(revived.Team.Has(Equipment.Monitor), Is.False);
            Assert.That(revived.Team.NameCursor, Is.EqualTo(0));
        }

        [Test]
        public void NullTeamOpensEmpty()
        {
            Snap snap = AtLevel(3);
            snap.Life.team = null;
            Assert.That(Revive(snap).Team.Members, Is.Empty);
        }

        [Test]
        public void OutOfRangeValuesAreRejected()
        {
            Snap snap = AtLevel(3, FullTeam);
            AssertRejected(snap, s => s.Life.team.members_dept = new[] { 0, 0, 0, 0 });
            AssertRejected(snap, s => s.Life.team.members_dept[1] = 9);
            AssertRejected(snap, s => s.Life.team.members_dept[1] = -1);
            AssertRejected(snap, s => s.Life.team.members_dept = null);
            AssertRejected(snap, s => s.Life.team.equipment_mask = 8);
            AssertRejected(snap, s => s.Life.team.equipment_mask = -1);
            AssertRejected(snap, s => s.Life.team.name_cursor = TeamRules.s_names.Length);
            AssertRejected(snap, s => s.Life.team.name_cursor = -1);
        }

        [Test]
        public void DeptBelowLevelOrTeamWhileDetachedIsRejected()
        {
            Snap low = AtLevel(2, work => work.Hire());
            Assert.That(low.Life.team.members_dept, Is.EqualTo(new[] { 0 }));
            Assert.DoesNotThrow(() => Revive(low), "부서가 없으면 직급 2도 돼요");
            AssertRejected(low, s => s.Life.team.members_dept[0] = (int)Dept.Sales);

            AssertRejected(AtLevel(3, FullTeam), Left);
            AssertRejected(AtLevel(3, work => work.Buy(Equipment.Coffee)), Left);
        }

        [Test]
        public void NamesFollowCursorAndWrapAround()
        {
            var team = new WorkTeam();
            team.Restore(new TeamSaveData { members_dept = new[] { 0, 1, 2 }, name_cursor = 1 });
            string[] names = TeamRules.s_names;
            Assert.That(team.Members[0].Name, Is.EqualTo(names[names.Length - 2]));
            Assert.That(team.Members[1].Name, Is.EqualTo(names[names.Length - 1]));
            Assert.That(team.Members[2].Name, Is.EqualTo(names[0]));
            Assert.That(team.Members[2].Dept, Is.EqualTo(Dept.Dev));

            team.Restore(new TeamSaveData { members_dept = new[] { 0 }, name_cursor = names.Length - 1 });
            Assert.That(team.Members[0].Name, Is.EqualTo(names[names.Length - 2]));
            Assert.That(team.Hire().Name, Is.EqualTo(names[names.Length - 1]));
            Assert.That(team.NameCursor, Is.EqualTo(0));
            Assert.That(team.Hire().Name, Is.EqualTo(names[0]), "이름이 떨어지면 처음부터 다시 써요");
        }

        [Test]
        public void FailedTeamRestoreChangesNothing()
        {
            var team = new WorkTeam();
            team.Hire();
            team.Buy(Equipment.Chair);
            var bad = new TeamSaveData { members_dept = new[] { 0, 9 } };
            Assert.Throws<ArgumentException>(() => team.Restore(bad));
            Assert.That(team.Members.Count, Is.EqualTo(1));
            Assert.That(team.Has(Equipment.Chair), Is.True);
            Assert.That(team.NameCursor, Is.EqualTo(1));
            team.Restore(null);
            Assert.That(team.Members, Is.Empty);
        }
    }
}
