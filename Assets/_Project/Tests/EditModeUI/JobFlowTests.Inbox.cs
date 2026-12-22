using System.Collections.Generic;
using NthLife.Core;
using NthLife.Life;
using NUnit.Framework;

namespace NthLife.UI.Tests
{
    /// <summary>
    /// 업무함을 화면 단위로 못 박아요 (구현설계_고객게시판 3-2-2·48·72, 결정 580): 놓친 일은 벌점 없이 쌓이고, 해가 끝나면 시험·결산
    /// 앞에서 정리해요.
    /// </summary>
    public sealed partial class JobFlowTests
    {
        private const string YearEndInboxTitle = "올해 남은 일";
        private const int IdleYears = 10;
        private const int IdleFrameLimit = 2000;

        // 아무것도 안 누르고 10년: 배속과 관계없이 해마다 새로 잡은 일(개발자 8건)만 있고 앞 해의 일이 넘어오지 않아요
        // (게시판 72: 고치기 전에는 4배속만 7건이 밀렸어요).
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(4)]
        public void TenIdleYearsCarryNothingOver(int speed)
        {
            int planned = WorkRules.ForcedPerYear + WorkRules.DeadlinePerYear + WorkRules.OutagePerYear;
            var carried = new List<int>();
            WorkPlay play = WorkPlay.Begin(Career.Developer, firstYears: 20, random: new SystemRandom(7));
            using (TownRig rig = TownRig.AtWork(play))
            {
                rig.PressSpeedTo(speed);
                for (var year = 0; year < IdleYears; year++)
                {
                    IdleYear(rig);
                    rig.Call("OnYearEndConfirmed");
                    WorkEvents events = play.Work.Events;
                    carried.Add(events.Waiting + (events.Active != null ? 1 : 0) - planned);
                }
            }

            Assert.That(carried, Has.All.EqualTo(0), "해마다 넘어온 건수: " + string.Join(" ", carried));
        }

        // 결산 카드가 뜰 때까지 아무것도 누르지 않아요 (올해 남은 일은 [모두 정리]).
        private static void IdleYear(TownRig rig)
        {
            for (var i = 0; i < IdleFrameLimit && !YearEndShown(rig); i++)
            {
                rig.Refill();
                if (rig.Map.Walking)
                {
                    rig.StepMap();
                }

                rig.Frame(TownLoop.MaxStep);
                if (CardTitle(rig) == YearEndInboxTitle)
                {
                    ClickCard(rig, "모두 정리");
                }
            }

            Assert.That(YearEndShown(rig), Is.True, "한 해가 끝나요");
        }
    }
}
