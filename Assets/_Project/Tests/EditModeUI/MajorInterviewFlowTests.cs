using System.Linq;
using NthLife.DataModels;
using NthLife.Gauges;
using NthLife.Life;
using NthLife.Tests;
using NUnit.Framework;
using TMPro;

namespace NthLife.UI.Tests
{
    /// <summary>
    /// 대학 학과 면접과 재수 한도가 화면에 이어졌는지 봐요 (SCR-31, 결정 728~731).
    /// </summary>
    public sealed class MajorInterviewFlowTests
    {
        private const string Engineering = "major_engineering";

        private static TownRig AtPath(double roll)
        {
            TownRig rig = TownRig.Build();
            rig.Set("_random", new ConstantRandom(roll));
            JobFlowTests.EnterAfterHighSchool(rig, "female");
            AdmissionSession admission = Admission(rig);
            admission.ChooseTrack(SuneungRules.Science);
            admission.ContinueToPath();
            rig.Call("ShowPathPick");
            return rig;
        }

        private static AdmissionSession Admission(TownRig rig) => rig.Get<AdmissionSession>("_admissionSession");

        private static AdmissionPhase SavedPhase(TownRig rig) =>
            (AdmissionPhase)rig.Reload().Data.life.education.admission.phase;

        private static void Apply(TownRig rig)
        {
            MajorOption option = Admission(rig).MajorOptions().First(o => o.Major.id == Engineering);
            rig.Set("_locked", false);
            rig.Call("OnApply", option.Universities[0].id, Engineering);
        }

        private static void AnswerAll(TownRig rig)
        {
            InterviewSession run = Admission(rig).Interview;
            while (!run.Done)
            {
                rig.Call("OnMajorAnswered", run.Current.AnswerIndex);
                rig.Call("OnMajorNext");
            }
        }

        private static bool Active(TownRig rig, string field) => rig.Get<ScreenView>(field).gameObject.activeSelf;

        private static string[] Texts(TownRig rig, string field)
        {
            Assert.That(Active(rig, field), Is.True, field);
            return rig.Get<ScreenView>(field).GetComponentsInChildren<TMP_Text>().Select(t => t.text).ToArray();
        }

        // 지원 → 문항 → 결과 → 입학 결과예요. 답할 때마다 저장해요.
        [Test]
        public void ApplyAsksThenShowsTheResult()
        {
            using (TownRig rig = AtPath(0.0))
            {
                Apply(rig);
                int count = Admission(rig).Interview.Items.Count;
                Assert.That(Texts(rig, "_quiz"), Has.Some.Contain($"면접 1/{count} · 합격률 "));
                Assert.That(SavedPhase(rig), Is.EqualTo(AdmissionPhase.Interview));
                AnswerAll(rig);
                Assert.That(Texts(rig, "_applyResult"), Has.Member("합격!").And.Some.StartWith("기본 합격률 ")
                    .And.Some.StartWith("최종 합격률 ").And.Member("다음"));
                Assert.That(SavedPhase(rig), Is.EqualTo(AdmissionPhase.Result));
            }
        }

        [Test]
        public void RejectedOffersOtherMajorAndRetake()
        {
            using (TownRig rig = AtPath(0.999))
            {
                Apply(rig);
                AnswerAll(rig);
                Assert.That(Texts(rig, "_applyResult"),
                    Has.Member("불합격").And.Member("다른 학과 지원").And.Member("재수하기"));
                Assert.That(Admission(rig).Phase, Is.EqualTo(AdmissionPhase.PickPath));
            }
        }

        // 껐다 켜도 같은 문항부터 이어요 (결정 386).
        [Test]
        public void ResumesTheSameQuestion()
        {
            using (TownRig saved = AtPath(0.0))
            {
                Apply(saved);
                InterviewSession run = Admission(saved).Interview;
                saved.Call("OnMajorAnswered", run.Current.AnswerIndex);
                using (TownRig resumed = TownRig.Resumed(saved.Files))
                {
                    InterviewSession again = Admission(resumed).Interview;
                    Assert.That(again.Items.Select(i => i.QuestionId), Is.EqualTo(run.Items.Select(i => i.QuestionId)));
                    Assert.That((again.Index, again.Revealed, Active(resumed, "_quiz")), Is.EqualTo((1, true, true)));
                }
            }
        }

        [Test]
        public void JuniorCollegeAsksThreeQuestions()
        {
            using (TownRig rig = AtPath(0.0))
            {
                rig.Set("_locked", false);
                rig.Call("OnJunior");
                Assert.That(Texts(rig, "_quiz"), Has.Some.Contain("면접 1/3 · 합격률 85%"));
            }
        }
    }
}
