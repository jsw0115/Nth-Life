using System.Collections.Generic;
using System.Linq;
using NthLife.DataModels;
using NthLife.Life;
using NthLife.Tests;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace NthLife.UI.Tests
{
    /// <summary>수능 미니게임이 게임 흐름에 이어졌는지 봐요 (게시판 14): 영역마다 저장, 이어 하기, 마지막 순간의 누르기.</summary>
    public sealed class SuneungFlowTests
    {
        private const string Begin = "시작하기";
        private const string Free = "시간 제한 없이 풀기";
        private const string Delegate = "맡기기";

        [Test]
        public void DelegateAllReachesResultAndSavesEachArea()
        {
            using (TownRig rig = AtExam())
            {
                for (int area = 0; area < SuneungRules.Areas; area++)
                {
                    Click(rig, Delegate);
                    AdmissionSaveData saved = rig.Reload().Data.life.education.admission;
                    bool last = area == SuneungRules.Areas - 1;
                    Assert.That(saved.exam_scores.Count, Is.EqualTo(last ? 0 : area + 1), "끝낸 영역은 바로 저장해요");
                    Assert.That(saved.has_exam, Is.EqualTo(last));
                    Next(rig, last);
                }

                Assert.That(rig.Get<ExamResultView>("_examResult").gameObject.activeSelf, Is.True);
            }
        }

        [Test]
        public void QuitMidAreaRestartsThatAreaOnly()
        {
            using (TownRig rig = AtExam())
            {
                Click(rig, Delegate);
                Next(rig, false);
                Click(rig, Begin);
                View(rig).Step(3f);
                int korean = Admission(rig).ExamScores[0];
                rig.Call("OnApplicationPause", true);
                using (TownRig resumed = TownRig.Resumed(rig.Files))
                {
                    Assert.That(View(resumed).gameObject.activeSelf, Is.True);
                    Assert.That(Texts(resumed), Has.Some.Contain("2교시 · 수학"));
                    Assert.That(Texts(resumed), Has.Member($"끝낸 영역: 국어 {korean}점"));
                    Assert.That(Button(resumed, Begin), Is.Not.Null, "하던 영역은 규칙 카드부터예요");
                }
            }
        }

        // 놀이가 끝나는 프레임에 같은 보기를 두 번 눌러도, 채점 카드를 바로 눌러도 다음 영역이 넘어가지 않아요.
        [Test]
        public void LastFrameTapsCountOnce()
        {
            using (TownRig rig = AtExam())
            {
                Click(rig, Free);
                for (int i = 0; i < SuneungPlayRules.FreeQuestions - 1; i++)
                {
                    Press(Option(rig));
                }

                Button last = Option(rig);
                Press(last);
                Press(last);
                Assert.That(Admission(rig).ExamScores.Count, Is.EqualTo(1));
                Assert.That(Button(rig, "다음 영역으로").interactable, Is.False, "급한 손이 채점을 넘기지 않아요");
                View(rig).Step(SuneungPlayView.OutcomeWait);
                Assert.That(Button(rig, "다음 영역으로").interactable, Is.True);
            }
        }

        [Test]
        public void TimeUpFinishesOnce()
        {
            using (TownRig rig = AtExam())
            {
                Click(rig, Begin);
                View(rig).Step(SuneungPlayRules.Seconds);
                View(rig).Step(1f);
                Assert.That(Admission(rig).ExamScores.Count, Is.EqualTo(1));
                Assert.That(Texts(rig), Has.Some.StartWith("국어 "));
            }
        }

        [Test]
        public void EveryPictureNameHasAnIcon()
        {
            var names = new List<string>();
            foreach (string file in new[] { "english", "inquiry" })
            {
                SuneungBankData data = TestData.Suneung(file);
                names.AddRange(data.questions.SelectMany(q => q.others.Append(q.target).Append(q.word)));
            }

            foreach (string name in names.Where(n => n.Length > 0).Distinct())
            {
                Assert.That(PixelExamIcons.Has(name), Is.True, name);
                PixelCanvas icon = PixelExamIcons.Draw(name);
                int painted = Enumerable.Range(0, PixelExamIcons.Size * PixelExamIcons.Size)
                    .Count(i => icon.Get(i % PixelExamIcons.Size, i / PixelExamIcons.Size).a > 0);
                Assert.That(painted, Is.GreaterThan(30), name);
            }
        }

        // 문항의 모든 글자(□ × ÷ √ ² 등)가 폰트에 있어요.
        [Test]
        public void EveryQuestionCharacterIsInTheFont()
        {
            var assets = AssetDatabase.LoadAssetAtPath<UiAssets>("Assets/_Project/Art/UI/UiAssets.asset");
            string all = string.Concat(new[] { "korean", "math", "english", "inquiry" }.Select(
                f => string.Concat(TestData.Suneung(f).questions
                    .SelectMany(q => q.options.Append(q.text).Append(q.word).Append(q.target)))));
            foreach (char c in all.Distinct().Where(c => c != '\n'))
            {
                Assert.That(assets.BodyFont.HasCharacter(c, true, true), Is.True, $"본문 폰트 U+{(int)c:X4} {c}");
            }
        }

        private static TownRig AtExam()
        {
            TownRig rig = TownRig.Build();
            JobFlowTests.EnterAfterHighSchool(rig, "female");
            Admission(rig).StartExam(SuneungRules.Science);
            rig.Call("ShowExamArea");
            return rig;
        }

        private static AdmissionSession Admission(TownRig rig) => rig.Get<AdmissionSession>("_admissionSession");

        private static SuneungPlayView View(TownRig rig) => rig.Get<SuneungPlayView>("_suneungPlay");

        private static IEnumerable<string> Texts(TownRig rig) =>
            View(rig).GetComponentsInChildren<TMP_Text>().Select(t => t.text);

        private static Button Button(TownRig rig, string label) => View(rig).GetComponentsInChildren<Button>()
            .FirstOrDefault(b => b.GetComponentsInChildren<TMP_Text>().Any(t => t.text == label));

        private static Button Option(TownRig rig) =>
            View(rig).GetComponentsInChildren<Button>().First(b => b.name == "Option 1");

        private static void Press(Button button) => button.onClick.Invoke();

        private static void Click(TownRig rig, string label)
        {
            rig.Set("_locked", false); // 다음 프레임이에요
            Press(Button(rig, label));
        }

        private static void Next(TownRig rig, bool last)
        {
            View(rig).Step(SuneungPlayView.OutcomeWait);
            Click(rig, last ? "수능 결과 보기" : "다음 영역으로");
        }
    }
}
