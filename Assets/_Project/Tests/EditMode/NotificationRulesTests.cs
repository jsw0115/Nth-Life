using System;
using NthLife.Characters;
using NthLife.DataModels;
using NUnit.Framework;

namespace NthLife.Tests
{
    /// <summary>저녁 7시에, 그날 한 번도 들어오지 않았을 때만 하루 한 번 보내요 (결정 625, 752).</summary>
    public sealed class NotificationRulesTests
    {
        private static DateTime At(int day, int hour, int minute = 0) => new DateTime(2026, 12, day, hour, minute, 0);

        private static FakeNotifier Visit(DateTime now)
        {
            var notifier = new FakeNotifier();
            NotificationRules.Refresh(notifier, new SettingsData(), now);
            return notifier;
        }

        [TestCase(10)]
        [TestCase(20)]
        public void VisitBeforeOrAfterSevenSkipsToday(int hour)
        {
            FakeNotifier notifier = Visit(At(10, hour));

            Assert.IsNull(notifier.FireOn(At(10, 0)), "들어온 날에는 보내지 않아요");
            Assert.AreEqual(At(11, 19), notifier.First);
        }

        [Test]
        public void DaysWithoutAVisitGetOneEachAtSeven()
        {
            FakeNotifier notifier = Visit(At(10, 10));

            Assert.AreEqual(At(11, 19), notifier.FireOn(At(11, 0)));
            Assert.AreEqual(At(12, 19), notifier.FireOn(At(12, 0)));
            Assert.AreEqual(At(13, 19), notifier.FireOn(At(13, 0)));
        }

        [Test]
        public void ComingBackSkipsThatDayAndKeepsOneSchedule()
        {
            FakeNotifier notifier = Visit(At(10, 10));

            NotificationRules.Refresh(notifier, new SettingsData(), At(13, 10));

            Assert.IsNull(notifier.FireOn(At(13, 0)));
            Assert.AreEqual(At(14, 19), notifier.FireOn(At(14, 0)));
        }

        [Test]
        public void TheDateChangingSkipsTheNewDayToo()
        {
            FakeNotifier notifier = Visit(At(10, 23, 50));

            NotificationRules.Refresh(notifier, new SettingsData(), At(11, 0, 10));

            Assert.IsNull(notifier.FireOn(At(11, 0)));
            Assert.AreEqual(At(12, 19), notifier.First);
        }

        [Test]
        public void TheLastDayOfTheYearRollsOver()
        {
            Assert.AreEqual(new DateTime(2027, 1, 1, 19, 0, 0), NotificationRules.FirstAfterVisit(At(31, 23)));
        }

        [Test]
        public void TurningItOffCancelsAndOnSchedulesAgain()
        {
            var settings = new SettingsData();
            FakeNotifier notifier = Visit(At(10, 10));

            SettingsRules.Toggle(settings, SettingKey.Notification);
            NotificationRules.Refresh(notifier, settings, At(10, 11));
            Assert.IsNull(notifier.First, "끄면 예약을 지워요");

            SettingsRules.Toggle(settings, SettingKey.Notification);
            NotificationRules.Refresh(notifier, settings, At(10, 12));
            Assert.AreEqual(At(11, 19), notifier.First);
        }
    }
}
