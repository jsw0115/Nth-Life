using System.Linq;
using NthLife.Characters;
using NthLife.Core;
using NthLife.Gauges;
using NthLife.Life;
using NthLife.Tests;
using NUnit.Framework;
using TMPro;
using UnityEngine.UI;

namespace NthLife.UI.Tests
{
    /// <summary>핸드폰의 오늘의 업무 지시를 화면 단위로 봐요: 퀘스트 환생석, 점심 룰렛, 퇴근길 (결정 226~230·751).</summary>
    public sealed partial class JobFlowTests
    {
        private static void OpenToday(TownRig rig) => rig.Call("ShowPhone", PhoneApp.Today);

        private static string[] PhoneTextsShown(TownRig rig) => rig.Get<PhoneView>("_phoneView")
            .GetComponentsInChildren<TMP_Text>().Select(t => t.text).ToArray();

        private static void ClickPhone(TownRig rig, string label) => rig.Get<PhoneView>("_phoneView")
            .GetComponentsInChildren<Button>().First(b => b.GetComponentInChildren<TMP_Text>().text == label)
            .onClick.Invoke();

        private static DailyPlan PlanOf(TownRig rig) => new DailyPlan(rig.Saves.Data.account);

        // 야근 요청 하나를 처리하고 보기를 고르면 환생석 1개를 한 번 받아요.
        [Test]
        public void HandlingAnEventAndChoosingPaysTheQuest()
        {
            using (TownRig rig = WorkingRig())
            {
                rig.Get<WorkSession>("_work").Miss(new WorkEvent(WorkEventKind.ForcedOvertime, 5));
                rig.Call("ShowInbox");
                ClickCard(rig, CardButtons(rig).First(label => label.EndsWith("야근 요청")));
                ClickCard(rig, "거절");
                Assert.That(PlanOf(rig).WorkDone(TownRig.DefaultDay), Is.True);
                PlanOf(rig).DidChoice(TownRig.DefaultDay);
                int stones = rig.Saves.Data.account.rebirth_stones;
                OpenToday(rig);
                ClickPhone(rig, "환생석 1개 받기");
                Assert.That(CardTitle(rig), Is.EqualTo("환생석 1개를 받았어요"));
                Assert.That(rig.Reload().Data.account.rebirth_stones, Is.EqualTo(stones + 1), "바로 저장해요");
                ClickCard(rig, "확인");
                OpenToday(rig);
                Assert.That(PhoneTextsShown(rig), Does.Not.Contain("환생석 1개 받기"));
            }
        }

        [Test]
        public void LunchIsSpunOnceADay()
        {
            using (TownRig rig = WorkingRig())
            {
                rig.Set("_dailyRandom", new FakeRandom()); // 늘 첫 메뉴(김치찌개)예요
                rig.Session.AddGauge(GaugeType.Stamina, 50 - rig.Session.Gauges.Get(GaugeType.Stamina));
                OpenToday(rig);
                ClickPhone(rig, "점심 룰렛");
                Assert.That(rig.Get<PhoneView>("_phoneView").IsOpen, Is.False);
                ClickCard(rig, "돌리기");
                Assert.That(CardTitle(rig), Is.EqualTo("오늘 점심은 김치찌개"));
                Assert.That(rig.Session.Gauges.Get(GaugeType.Stamina), Is.EqualTo(55));
                ClickCard(rig, "확인");
                OpenToday(rig);
                Assert.That(PhoneTextsShown(rig), Does.Contain("점심 룰렛 · 오늘은 했어요").And.Contain("퇴근길"));
            }
        }

        // 바로 집으로 가면 하루 몫을 쓰지 않아요.
        [Test]
        public void GoingStraightHomeKeepsTheDay()
        {
            using (TownRig rig = WorkingRig())
            {
                OpenToday(rig);
                ClickPhone(rig, "퇴근길");
                ClickCard(rig, "바로 집으로");
                Assert.That(CardTitle(rig), Is.Null);
                Assert.That(PlanOf(rig).CommuteLeft(TownRig.DefaultDay), Is.True);
            }
        }

        // 퇴근길의 상사 전화는 강제 야근 카드로 이어지고, 앱이 꺼져도 그 카드부터예요.
        [Test]
        public void BossCallOnTheWayHomeOpensOvertime()
        {
            using (TownRig rig = WorkingRig())
            {
                rig.Set("_dailyRandom", new FakeRandom(0.15));
                rig.Session.AddMoney(1_000_000);
                OpenToday(rig);
                ClickPhone(rig, "퇴근길");
                long money = rig.Session.Money;
                ClickCard(rig, "편의점 1만 원 · 체력 +5");
                Assert.That(rig.Session.Money, Is.EqualTo(money - 10_000));
                Assert.That(rig.Get<int>("_claimedEvent"), Is.EqualTo((int)WorkEventKind.ForcedOvertime));
                ClickCard(rig, "전화 받기");
                Assert.That(CardButtons(rig), Does.Contain("받기").And.Contain("거절"));
                ClickCard(rig, "거절");
                Assert.That(rig.Get<int>("_claimedEvent"), Is.EqualTo(-1));
                Assert.That(PlanOf(rig).CommuteLeft(TownRig.DefaultDay), Is.False);
            }
        }

        // 회사 카드 [연차]는 한 번 더 묻고, 쓰면 회사 카드로 돌아와요. 돌아가면 그대로예요 (결정 750).
        [Test]
        public void DaysOffAsksThenComesBack()
        {
            using (TownRig rig = WorkingRig())
            {
                rig.Session.AddGauge(GaugeType.Mental, 50 - rig.Session.Gauges.Get(GaugeType.Mental));
                rig.Call("OpenCompanyCard");
                ClickCard(rig, "연차 (남은 5번)");
                Assert.That(CardTitle(rig), Is.EqualTo("연차"));
                ClickCard(rig, "돌아가기");
                Assert.That(CardButtons(rig), Does.Contain("연차 (남은 5번)"));
                ClickCard(rig, "연차 (남은 5번)");
                ClickCard(rig, "연차 쓰기");
                Assert.That(CardButtons(rig), Does.Contain("연차 (남은 4번)"));
                Assert.That(rig.Session.Gauges.Get(GaugeType.Mental), Is.EqualTo(65));
            }
        }

        // 학생에게는 점심과 퇴근길이 없고 퀘스트만 있어요.
        [Test]
        public void StudentPhoneHasNoLunchOrCommute()
        {
            using (TownRig rig = TownRig.AtAcademy())
            {
                Assert.That(PlanOf(rig).ChoiceDone(TownRig.DefaultDay), Is.True, "첫 칸에서 보기를 골랐어요");
                OpenToday(rig);
                Assert.That(PhoneTextsShown(rig), Has.None.StartsWith("점심 룰렛").And.None.StartsWith("퇴근길"));
            }
        }
    }
}
