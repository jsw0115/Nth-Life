using NthLife.Gauges;
using NthLife.Life;
using NUnit.Framework;

namespace NthLife.UI.Tests
{
    /// <summary>
    /// 알림 대기열과 어른의 위험 멈춤을 화면 단위로 못 박아요 (구현계획_알림대기열 Task 1·2, 결정 348).
    /// </summary>
    public sealed partial class JobFlowTests
    {
        // 어른도 새 칸을 시작할 때 생존 게이지가 위험하면 마을에서 시간이 멈춰요. 안내 줄이 그렇게 말하고, 날이 안 가요.
        // 장소를 누르면 풀려서 다시 하루가 지나요 (결정 348).
        [Test]
        public void AdultDangerPausesTown()
        {
            WorkPlay play = WorkPlay.Begin();
            play.Work.Events.Clear();
            using (TownRig rig = TownRig.AtWork(play))
            {
                TownLoop loop = rig.Loop;
                rig.Call("TapPlace", Place.School); // 다음 칸 예약 (직장에서는 회사)
                rig.PassDaysUntil(() => loop.Slot == null);
                rig.Session.Gauges.Set(GaugeType.Mental, play.Rules.warning_threshold - DangerBelow);
                rig.WaitForNextSlot();
                rig.StepMap();
                AssertTownHeld(rig);
                rig.Call("TapPlace", Place.School);
                Assert.That(loop.Paused, Is.False);
                rig.PassDay();
                Assert.That(loop.DayIndex, Is.GreaterThan(0), "풀리면 하루가 지나요");
            }
        }

        // 위험 기준보다 이만큼 낮게 맞춰요 (기준 값은 데이터에서 읽어요).
        private const int DangerBelow = 10;

        // 시간이 멈춘 마을이에요: 안내 줄이 그렇게 말하고, 프레임을 여러 번 돌려도 날이 안 가요.
        private static void AssertTownHeld(TownRig rig)
        {
            Assert.That(rig.Loop.Paused, Is.True);
            Assert.That(rig.Grade.StatusText, Is.EqualTo("시간이 멈췄어요. 장소를 눌러 주세요"));
            for (var i = 0; i < 10; i++)
            {
                rig.Frame(TownLoop.MaxStep);
            }

            Assert.That(rig.Loop.DayIndex, Is.EqualTo(0), "멈춘 동안 날이 안 가요");
        }
    }
}
