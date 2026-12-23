using System.Collections.Generic;
using NthLife.Gauges;
using NthLife.Life;
using NUnit.Framework;

namespace NthLife.UI.Tests
{
    /// <summary>
    /// 학교 사건의 말풍선, 카드, 성적표, 축제 장면이에요 (게시판 3-1, 구현계획_고객게시판사건 Task 6).
    /// </summary>
    public sealed class SchoolEventFlowTests
    {
        [TestCase(SchoolEventKind.Class, "수업!", "수업 중")]
        [TestCase(SchoolEventKind.GroupWork, "조별!", "조별 과제")]
        [TestCase(SchoolEventKind.Academy, "학원!", "학원 반 편성")]
        public void BubbleOpensCardAndPickRewardsOnce(SchoolEventKind kind, string bubble, string title)
        {
            using (TownRig rig = WithEvent(kind))
            {
                Assert.That(rig.Map.TapBubbleLabel, Is.EqualTo(bubble));
                int language = rig.Session.Gauges.Get(GaugeType.Language);
                rig.Call("OnBubbleTapped");
                Assert.That(EndingFlowTests.Title(rig), Is.EqualTo(title));
                EndingFlowTests.Click(rig, EndingFlowTests.Buttons(rig)[0]);
                Assert.That(rig.Session.Gauges.Get(GaugeType.Language), Is.EqualTo(language + 1));
                Assert.That(CardShown(rig), Is.False);
                Assert.That(Events(rig).ToSave(), Is.Empty);
                Assert.That(rig.Reload().Data.life.school_events, Is.Empty, "고른 뒤 저장해요");
            }
        }

        [Test]
        public void ExamEndsWithReportCard()
        {
            using (TownRig rig = WithEvent(SchoolEventKind.Exam))
            {
                rig.Call("OnBubbleTapped");
                EndingFlowTests.Click(rig, "일찍 자기 · 멘탈 +3");
                Assert.That(EndingFlowTests.Title(rig), Is.EqualTo("성적표"));
                Assert.That(EndingFlowTests.Message(rig), Does.Contain("이번 시험: 멘탈 +3"));
                EndingFlowTests.Click(rig, "확인");
                Assert.That(CardShown(rig), Is.False);
            }
        }

        [Test]
        public void FestivalShowsItsSceneWhileTheCardIsOpen()
        {
            using (TownRig rig = WithEvent(SchoolEventKind.Festival))
            {
                string before = rig.Map.CurrentScene;
                rig.Call("OnBubbleTapped");
                Assert.That(rig.Map.CurrentScene, Is.EqualTo("festival"));
                EndingFlowTests.Click(rig, "음식 팔기 · ₩ 20,000");
                Assert.That(rig.Map.CurrentScene, Is.EqualTo(before));
            }
        }

        // 학원 칸의 첫 달에 그 사건 하나가 떠 있는 판이에요.
        private static TownRig WithEvent(SchoolEventKind kind)
        {
            TownRig rig = TownRig.AtAcademy();
            rig.Set("_schoolEventsOff", false);
            Events(rig).Restore(new List<int> { (int)kind, rig.Loop.DayIndex, (int)GaugeType.Language, 0 });
            rig.Frame(0f);
            return rig;
        }

        private static SchoolEvents Events(TownRig rig) => rig.Get<SchoolEvents>("_schoolEvents");

        private static bool CardShown(TownRig rig) => rig.Get<WorkCardPopup>("_workCard").gameObject.activeSelf;

        [Test] // 장소를 누르면 다음에 할 일을 고를 수 있고, 고르면 예약돼요 (게시판 1)
        public void TappingAPlaceOffersWhatToDoNext()
        {
            using (TownRig rig = TownRig.AtAcademy())
            {
                rig.Call("OnPlaceTapped", Place.Academy);
                var bar = rig.Get<PlacePlanBar>("_planBar");
                Assert.That(bar, Is.Not.Null);
                Assert.That(bar.gameObject.activeSelf, Is.True);
                bar.GetComponentInChildren<UnityEngine.UI.Button>().onClick.Invoke();
                Assert.That(rig.Loop.Reserved, Is.Not.Empty);
                Assert.That(bar.gameObject.activeSelf, Is.False);
            }
        }
    }
}
