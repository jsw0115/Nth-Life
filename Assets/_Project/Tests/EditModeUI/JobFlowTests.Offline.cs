using NthLife.Life;
using NthLife.Tests;
using NUnit.Framework;
using TMPro;

namespace NthLife.UI.Tests
{
    /// <summary>
    /// 앱을 꺼 둔 동안 진행을 컨트롤러에 이은 것이에요 (구현계획_오프라인 Task 4, 결정 357·382·384). 켤 때(이어 하기 뒤)와
    /// 백그라운드에서 돌아올 때 지난 시간만큼 진행하고, 골라야 하는 곳에서 멈춘 채 요약 팝업을 띄워요.
    /// </summary>
    public sealed partial class JobFlowTests
    {
        private const long Minute = 60000L;

        // 결산 대기에서 멈춘 진행: 다음 칸을 시작하지 않고, 요약을 닫으면 연말 결산 카드예요 (O5).
        [Test]
        public void OfflineStopShowsStep()
        {
            using (TownRig rig = WorkingRig())
            {
                BackgroundFor(rig, 10 * Minute);
                Assert.That(FamilyTitle(rig), Is.EqualTo(OfflinePresenter.Title), "요약 팝업");
                Assert.That(WorkFlow.BeforeSlot(rig.Get<WorkSession>("_work")), Is.EqualTo(WorkStep.YearEnd));
                Assert.That(rig.Loop.Slot, Is.Null, "다음 칸을 시작하지 않았어요");
                rig.Call("OnPopupConfirmed");
                Assert.That(rig.Get<YearEndView>("_yearEnd").gameObject.activeSelf, Is.True, "연말 결산 카드");
            }
        }

        // 꺼 둔 진행이 도는 동안 컨트롤러의 하루 처리(OnWorkDay)는 쉬어요: 월급은 한 번만 들어와요 (같은 날수를 화면에서
        // 흘린 판과 돈이 같아요).
        [Test]
        public void OfflinePaysOnce()
        {
            using (TownRig offline = WorkingRig())
            using (TownRig online = WorkingRig())
            {
                offline.Get<WorkSession>("_work").Events.Clear();
                online.Get<WorkSession>("_work").Events.Clear();
                long millis = (long)(30 * GameCalendar.DaySeconds * 1000f) + 1;
                var run = ((OfflineReport, System.Action))offline.Call("RunOffline", millis);
                OfflineReport report = run.Item1;
                PassDays(online, report.Days);
                Assert.That(report.Days, Is.EqualTo(30));
                Assert.That(report.Pays, Is.EqualTo(1), "25일에 한 번");
                Assert.That(offline.Session.Money, Is.EqualTo(online.Session.Money));
            }
        }

        // 켤 때: 저장한 뒤 지난 시간만큼 진행해요. 학원 칸이 끝나면 결과 화면 앞에서 멈추고, 요약을 띄운 뒤 저장해요.
        [Test]
        public void ResumeRunsOffline()
        {
            using (TownRig saved = TownRig.AtAcademy())
            {
                saved.Get<FakeClock>("_clock").UtcNow = TownRig.DefaultDay.AddMinutes(-3);
                saved.Call("OnApplicationPause", true);
                using (TownRig resumed = TownRig.Resumed(saved.Files))
                {
                    Assert.That(FamilyTitle(resumed), Is.EqualTo(OfflinePresenter.Title), "요약 팝업");
                    Assert.That(resumed.Loop.Slot, Is.Null, "학원 칸이 끝났어요");
                    long now = new System.DateTimeOffset(System.DateTime.SpecifyKind(
                        TownRig.DefaultDay, System.DateTimeKind.Utc)).ToUnixTimeMilliseconds();
                    Assert.That(saved.Reload().Data.header.settled_until, Is.EqualTo(now), "진행한 뒤 저장해요");
                    resumed.Call("OnPopupConfirmed");
                    Assert.That(resumed.Get<ScreenView>("_result").gameObject.activeSelf, Is.True, "결과 화면");
                }
            }
        }

        // 하루도 안 지났으면 진행은 하되 요약은 띄우지 않아요. 지난 시간이 0이면 아무것도 하지 않아요 (O10).
        [TestCase(0L)]
        [TestCase(100L)]
        public void ShortResumeNoSummary(long millis)
        {
            using (TownRig saved = TownRig.AtAcademy())
            {
                saved.Get<FakeClock>("_clock").UtcNow = TownRig.DefaultDay.AddMilliseconds(-millis);
                saved.Call("OnApplicationPause", true);
                float elapsed = saved.Loop.Elapsed;
                using (TownRig resumed = TownRig.Resumed(saved.Files))
                {
                    Assert.That(FamilyTitle(resumed), Is.Null, "요약 팝업이 없어요");
                    Assert.That(resumed.Loop.Elapsed, Is.EqualTo(elapsed + millis / 1000f).Within(1e-3f));
                }
            }
        }

        // 팝업이 떠 있던 채 돌아오면 시간이 멈춘 화면이라 진행하지 않아요. 백그라운드로 간 적 없이 온 알림도 그래요.
        [Test]
        public void PopupOpenStopsOfflineRun()
        {
            using (TownRig rig = TownRig.AtAcademy())
            {
                float elapsed = rig.Loop.Elapsed;
                rig.Call("OnApplicationPause", true);
                rig.Call("OpenMenu");
                rig.Get<FakeClock>("_clock").UtcNow = TownRig.DefaultDay.AddMinutes(3);
                rig.Call("OnApplicationPause", false);
                Assert.That(rig.Loop.Slot, Is.Not.Null, "메뉴 카드가 떠 있었어요");
                Assert.That(rig.Loop.Elapsed, Is.EqualTo(elapsed), "메뉴 카드가 떠 있었어요");
                Assert.That(FamilyTitle(rig), Is.Null);
                rig.Get<WorkCardPopup>("_workCard").Hide();
                rig.Get<FakeClock>("_clock").UtcNow = TownRig.DefaultDay.AddMinutes(6);
                rig.Call("OnApplicationPause", false);
                Assert.That(rig.Loop.Elapsed, Is.EqualTo(elapsed), "백그라운드로 간 적이 없어요");
                Assert.That(FamilyTitle(rig), Is.Null);
            }
        }

        // 휴학 기간이 꺼 둔 동안 끝나면 기간의 끝 동작은 한 번이고, 요약을 닫으면 휴학 안내 팝업이에요.
        [Test]
        public void OfflineSpanEndsOnce()
        {
            using (TownRig rig = SpanRig(SpanEnd.LeavePopup))
            {
                int leaves = rig.Get<UniversitySession>("_university").LeaveCount;
                BackgroundFor(rig, 5 * Minute);
                Assert.That(rig.Get<SpanLoop>("_span"), Is.Null, "기간이 끝났어요");
                Assert.That(FamilyTitle(rig), Is.EqualTo(OfflinePresenter.Title), "요약 팝업");
                Assert.That(rig.Get<UniversitySession>("_university").LeaveCount, Is.EqualTo(leaves + 1));
                rig.Call("OnPopupConfirmed");
                Assert.That(FamilyTitle(rig), Is.Not.Null.And.Not.EqualTo(OfflinePresenter.Title), "휴학 안내");
                Assert.That(rig.Get<System.Action>("_afterPopup"), Is.Not.Null, "확인하면 대학으로 돌아가요");
            }
        }

        // 백그라운드로 갔다가 그만큼 지나 돌아와요.
        private static void BackgroundFor(TownRig rig, long millis)
        {
            var clock = rig.Get<FakeClock>("_clock");
            rig.Call("OnApplicationPause", true);
            clock.UtcNow = clock.UtcNow.AddMilliseconds(millis);
            rig.Call("OnApplicationPause", false);
        }

        private static string FamilyTitle(TownRig rig)
        {
            var popup = rig.Get<FamilyEventPopup>("_familyEvent");
            return popup.gameObject.activeSelf ? popup.GetComponentsInChildren<TMP_Text>()[0].text : null;
        }
    }
}
