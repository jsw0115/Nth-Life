using System;
using NthLife.Characters;
using NthLife.DataModels;
using NUnit.Framework;

namespace NthLife.Tests
{
    /// <summary>
    /// 하루에 한 번 하는 일이에요: 일일 퀘스트 셋과 환생석, 점심 룰렛, 퇴근길 (결정 226~228). 날짜는 기기 날짜예요.
    /// </summary>
    public sealed class DailyPlanTests
    {
        private static readonly DateTime Today = new DateTime(2026, 12, 27);

        private AccountData _account;
        private DailyPlan _plan;

        [SetUp]
        public void SetUp()
        {
            _account = new AccountData();
            _plan = new DailyPlan(_account);
        }

        [Test]
        public void ThreeQuestsPayOneStoneOnce()
        {
            new Attendance(_account).Stamp(Today);
            int stones = _account.rebirth_stones;
            Assert.That(_plan.ClaimQuest(Today), Is.False);
            Assert.That(_plan.DidChoice(Today), Is.True);
            Assert.That(_plan.DidChoice(Today), Is.False, "두 번째는 달라진 것이 없어요");
            Assert.That(_plan.ClaimQuest(Today), Is.False);
            Assert.That(_plan.DidWork(Today), Is.True);
            Assert.That(_plan.CanClaimQuest(Today), Is.True);
            Assert.That(_plan.ClaimQuest(Today.AddHours(20)), Is.True);
            Assert.That((_plan.ClaimQuest(Today), _plan.QuestPaid(Today)), Is.EqualTo((false, true)));
            Assert.That(_account.rebirth_stones, Is.EqualTo(stones + 1));
        }

        [Test]
        public void WithoutTodaysStampThereIsNoStone()
        {
            new Attendance(_account).Stamp(Today.AddDays(-1));
            _plan.DidChoice(Today);
            _plan.DidWork(Today);
            Assert.That((_plan.Stamped(Today), _plan.CanClaimQuest(Today)), Is.EqualTo((false, false)));
        }

        [Test]
        public void LunchAndCommuteAreOnceADay()
        {
            Assert.That((_plan.LunchLeft(Today), _plan.CommuteLeft(Today)), Is.EqualTo((true, true)));
            Assert.That((_plan.UseLunch(Today), _plan.UseLunch(Today)), Is.EqualTo((true, false)));
            Assert.That(_plan.CommuteLeft(Today), Is.True, "점심과 퇴근길은 따로 세요");
            Assert.That((_plan.UseCommute(Today), _plan.UseCommute(Today)), Is.EqualTo((true, false)));
        }

        [Test]
        public void NextDayStartsOver()
        {
            UseAll(Today);
            DateTime next = Today.AddDays(1);
            Assert.That((_plan.ChoiceDone(next), _plan.WorkDone(next), _plan.QuestPaid(next)),
                Is.EqualTo((false, false, false)));
            Assert.That((_plan.UseLunch(next), _plan.UseCommute(next)), Is.EqualTo((true, true)));
            Assert.That(_plan.ChoiceDone(next), Is.False, "점심을 먹어도 어제 한 일이 살아나지 않아요");
        }

        [Test] // 날짜를 뒤로 돌려도 다시 받지 못하고, 적어 둔 날도 그대로예요
        public void ClockGoingBackGivesNothing()
        {
            UseAll(Today);
            DateTime back = Today.AddDays(-1);
            Assert.That((_plan.DidChoice(back), _plan.DidWork(back), _plan.ClaimQuest(back)),
                Is.EqualTo((false, false, false)));
            Assert.That((_plan.UseLunch(back), _plan.UseCommute(back)), Is.EqualTo((false, false)));
            Assert.That((_account.daily.date, _plan.QuestPaid(Today)), Is.EqualTo(("2026-12-27", true)));
        }

        private void UseAll(DateTime day)
        {
            new Attendance(_account).Stamp(day);
            _plan.DidChoice(day);
            _plan.DidWork(day);
            Assert.That(_plan.ClaimQuest(day), Is.True);
            _plan.UseLunch(day);
            _plan.UseCommute(day);
        }
    }
}
