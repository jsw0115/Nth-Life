using System.Collections.Generic;
using System.Linq;
using NthLife.Characters;
using NthLife.Gauges;
using NthLife.Life;
using NthLife.Tests;
using NUnit.Framework;

namespace NthLife.UI.Tests
{
    // 합격·승진·아기·시간 멈춤의 소리와 진동이 실제 흐름에서 나는지 봐요 (게시판 7).
    public sealed partial class JobFlowTests
    {
        // 그 프레임에 난 소리 이름들이에요. 진동은 "진동"으로 함께 담아요.
        private static List<string> HeardNow(TownRig rig)
        {
            var heard = new List<string>();
            var player = rig.Get<SoundPlayer>("_sound");
            player.Output = clip => heard.Add(clip.name);
            player.Vibrator = () => heard.Add("진동");
            rig.Call("LateUpdate");
            return heard;
        }

        [TestCase(0.0, true)]
        [TestCase(0.999, false)]
        public void AdmissionSoundsOnlyWhenAdmitted(double roll, bool admitted)
        {
            using (TownRig rig = TownRig.Build())
            {
                rig.Set("_random", new ConstantRandom(roll));
                EnterAfterHighSchool(rig, "female");
                var admission = rig.Get<AdmissionSession>("_admissionSession");
                admission.ChooseTrack("science");
                admission.ContinueToPath();
                HeardNow(rig);
                MajorOption option = admission.MajorOptions()[0];
                ApplyResult result = admission.Apply(option.Universities[0].id, option.Major.id);
                Assert.That(result.Admitted, Is.EqualTo(admitted));
                rig.Call("OnApplied", result);
                Assert.That(HeardNow(rig), Is.EqualTo(admitted ? new[] { "Success", "진동" } : new string[0]));
            }
        }

        [Test]
        public void HiringSoundsSuccess()
        {
            JobPlay jobs = JobPlay.HighSchoolOnly("female");
            jobs.ReachSeason(Career.Office);
            using (TownRig rig = TownRig.WithPlay(jobs))
            {
                rig.Call("OnCompanyApply", "E");
                HeardNow(rig);
                AnswerInterviewRight(rig, jobs.Job.Current);
                Assert.That(jobs.Job.Phase, Is.EqualTo(JobPhase.Hired));
                Assert.That(HeardNow(rig), Is.EqualTo(new[] { "Success", "진동" }));
            }
        }

        // 승진은 결산 카드가 처음 뜰 때 한 번이에요. 상환 비율을 바꿔 다시 그리면 조용해요.
        [Test]
        public void PromotionSoundsOnceOnTheYearEndCard()
        {
            WorkPlay play = WorkPlay.Begin(ability: 84, firstYears: 1);
            play.Year();
            play.Work.RecordExam(100, new FakeRandom(0.99));
            play.Work.ClearInbox(); // 업무함 정리가 먼저예요 (결정 580)
            Assert.That(play.Work.Preview().Promotion, Is.EqualTo(PromotionOutcome.Promoted));
            using (TownRig rig = TownRig.AtYearEnd(play, null))
            {
                Assert.That(YearEndShown(rig), Is.True);
                Assert.That(HeardNow(rig), Does.Contain("Success").And.Contain("진동"));
                rig.Call("ShowYearEnd");
                Assert.That(HeardNow(rig), Is.Empty);
            }
        }

        [Test]
        public void WelcomingTheBabySoundsBaby()
        {
            using (TownRig rig = MarriedRig(30))
            {
                BirthAtYearEnd(rig);
                ClickCard(rig, "아이를 맞이하기");
                HeardNow(rig);
                ClickCard(rig, "하늘");
                Assert.That(HeardNow(rig), Is.EqualTo(new[] { "MoneyIn", "Baby" }), "첫만남이용권도 바로 들어와요");
            }
        }

        // 첫만남이용권은 들어올 때 한 번만 소리 나고, 나중에 뜨는 돈 칩 글자는 조용해요 (게시판 7).
        [Test]
        public void WelcomeMoneyFloatIsQuiet()
        {
            using (TownRig rig = MarriedRig(30))
            {
                BirthAtYearEnd(rig);
                ClickCard(rig, "아이를 맞이하기");
                HeardNow(rig);
                ClickCard(rig, "하늘");
                HeardNow(rig);
                ClickCard(rig, "쓰지 않기");
                rig.Grade.Hud.ClearFloat(); // 앞서 뜬 월급 글자를 지워야 다음 글자가 떠요
                HeardNow(rig);
                rig.Call("ShowFamilyFloats");
                Assert.That(rig.Grade.Hud.MoneyFloatShown, Is.True, "첫만남이용권 글자가 떠요");
                Assert.That(HeardNow(rig), Does.Not.Contain("MoneyIn"));
            }
        }

        [Test]
        public void DangerPauseSoundsOnce()
        {
            WorkPlay play = WorkPlay.Begin();
            play.Work.Events.Clear();
            using (TownRig rig = TownRig.AtWork(play))
            {
                rig.Call("TapPlace", Place.School);
                rig.PassDaysUntil(() => rig.Loop.Slot == null);
                rig.Session.Gauges.Set(GaugeType.Mental, play.Rules.warning_threshold - DangerBelow);
                rig.WaitForNextSlot();
                HeardNow(rig);
                rig.StepMap();
                Assert.That(rig.Loop.Paused, Is.True);
                Assert.That(HeardNow(rig), Is.EqualTo(new[] { "TimeStop" }));
                Assert.That(HeardNow(rig), Is.Empty);
            }
        }

        // 업무 끝 소리는 일을 한 카드에만 나요. 거절·넘기기·닫기는 조용해요 (게시판 7).
        [TestCase(WorkEventKind.ForcedOvertime, true, "받기", "치킨 · 멘탈 +5")]
        [TestCase(WorkEventKind.ForcedOvertime, false, "거절")]
        [TestCase(WorkEventKind.DeadlineOvertime, false, "넘기기")]
        [TestCase(WorkEventKind.ServerOutage, true, "바로 고치기")]
        [TestCase(WorkEventKind.ServerOutage, true, "원인까지 찾기")]
        [TestCase(WorkEventKind.StockRumor, false)]
        public void WorkDoneSoundsOnlyWhenTheWorkWasDone(WorkEventKind kind, bool done, params string[] clicks)
        {
            // 부채가 있어야 [원인까지 찾기]가 나와요.
            WorkPlay play = clicks.Contains("원인까지 찾기") ? WorkPlay.DebtThirty() : WorkPlay.Begin();
            using (TownRig rig = TownRig.AtWork(play))
            {
                rig.Call("OpenWorkEvent", new WorkEvent(kind), null);
                rig.Set("_claimedEvent", (int)kind);
                HeardNow(rig);
                foreach (string label in clicks)
                {
                    ClickCard(rig, label);
                }

                if (clicks.Length == 0)
                {
                    rig.Call("CloseWorkCard"); // 소문 카드의 [넘기기]예요
                }

                Assert.That(HeardNow(rig).Contains("WorkDone"), Is.EqualTo(done));
            }
        }

        // 후배에게 맡기거나 동료에게 부탁해도 일 하나가 끝난 소리예요 (게시판 7·74).
        [TestCase("후배에게 맡기기")]
        [TestCase("동료에게 부탁하기")]
        public void WorkDoneSoundsWhenHandedOver(string way)
        {
            using (TownRig rig = YearEndRig(WorkEventKind.ServerOutage))
            {
                InboxWork(rig).Team.Hire();
                ClickCard(rig, "3월 4일 · 서버 장애");
                ClickCard(rig, way);
                if (CardTitle(rig) == "누구에게 맡길까요?")
                {
                    Assert.That(HeardNow(rig), Does.Not.Contain("WorkDone"), "아직 고르는 중이에요");
                    ClickCard(rig, CardButtons(rig)[0]);
                }

                Assert.That(HeardNow(rig), Does.Contain("WorkDone"));
            }
        }

        // 마감 야근은 실패해도 야근을 한 것이라 업무 끝이에요 (게시판 7).
        [TestCase(true)]
        [TestCase(false)]
        public void WorkDoneSoundsAfterTheDeadline(bool success)
        {
            using (TownRig rig = TownRig.AtWork(WorkPlay.Begin()))
            {
                rig.Set("_claimedEvent", (int)WorkEventKind.DeadlineOvertime);
                rig.Call("OnRushFinished", success);
                HeardNow(rig);
                ClickCard(rig, "치킨 · 멘탈 +5");
                Assert.That(HeardNow(rig), Does.Contain("WorkDone"));
            }
        }
    }
}
