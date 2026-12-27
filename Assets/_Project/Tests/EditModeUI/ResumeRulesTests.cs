using NthLife.Life;
using NUnit.Framework;

namespace NthLife.UI.Tests
{
    /// <summary>
    /// 켤 때 보여 줄 곳을 정하는 차례예요 (구현계획_저장 S5, 결정 386·429). 입시 화면 단계는 대학·취준 전에만 다시 띄워요.
    /// </summary>
    public sealed class ResumeRulesTests
    {
        private static ResumePoint Point(ResumeState state) => ResumeRules.PointOf(state);

        private static AdmissionScreen Screen(AdmissionPhase phase, bool university, bool job) =>
            ResumeRules.AdmissionScreenOf(phase, university, job);

        // 시험 중이면 다른 값과 상관없이 시험이에요. 그다음은 꺼낸 사건 → 마을(칸·기간·쉬는 시간) → 보기 → 입시 화면 → 단계 화면.
        [Test]
        public void ResumePointOrder()
        {
            var all = new ResumeState(true, true, true, true, true, true, AdmissionPhase.ExamResult);
            Assert.That(Point(all), Is.EqualTo(ResumePoint.Quiz));
            Assert.That(Point(new ResumeState(eventClaimed: true, slotRunning: true, choiceWaiting: true)),
                Is.EqualTo(ResumePoint.EventCard));
            Assert.That(Point(new ResumeState(slotRunning: true, choiceWaiting: true)),
                Is.EqualTo(ResumePoint.Town));
            Assert.That(Point(new ResumeState(spanRunning: true)), Is.EqualTo(ResumePoint.Town));
            Assert.That(Point(new ResumeState(resting: true, admissionPhase: AdmissionPhase.Result)),
                Is.EqualTo(ResumePoint.Town), "칸 쉬는 시간");
            Assert.That(Point(new ResumeState(choiceWaiting: true, admissionPhase: AdmissionPhase.Result)),
                Is.EqualTo(ResumePoint.Choice));
            Assert.That(Point(new ResumeState(admissionPhase: AdmissionPhase.PickPath)),
                Is.EqualTo(ResumePoint.Admission));
            Assert.That(Point(new ResumeState()), Is.EqualTo(ResumePoint.StageStep));
            Assert.That(Point(new ResumeState(admissionPhase: AdmissionPhase.Result, jobStarted: true)),
                Is.EqualTo(ResumePoint.StageStep), "취준을 시작한 뒤의 입학 결과는 지난 화면이에요");
        }

        // ExamResult·PickPath·Interview·Result만 화면이고, 대학·취준을 시작한 뒤의 Result는 지난 화면이에요. 고르기·재수는 NextSlot().
        [Test]
        public void AdmissionScreenOf()
        {
            Assert.That(Screen(AdmissionPhase.ExamResult, false, false),
                Is.EqualTo(AdmissionScreen.ExamResult));
            Assert.That(Screen(AdmissionPhase.PickPath, false, false),
                Is.EqualTo(AdmissionScreen.PathPick));
            Assert.That(Screen(AdmissionPhase.Interview, false, false),
                Is.EqualTo(AdmissionScreen.MajorInterview));
            Assert.That(Screen(AdmissionPhase.Result, false, false),
                Is.EqualTo(AdmissionScreen.EnrollResult));
            Assert.That(Screen(AdmissionPhase.Result, true, false), Is.EqualTo(AdmissionScreen.None));
            Assert.That(Screen(AdmissionPhase.Result, false, true), Is.EqualTo(AdmissionScreen.None));
            Assert.That(Screen(AdmissionPhase.PickTrack, false, false),
                Is.EqualTo(AdmissionScreen.None));
            Assert.That(Screen(AdmissionPhase.Exam, false, false), Is.EqualTo(AdmissionScreen.ExamArea));
            Assert.That(Screen(AdmissionPhase.Retake, false, false), Is.EqualTo(AdmissionScreen.None));
        }
    }
}
