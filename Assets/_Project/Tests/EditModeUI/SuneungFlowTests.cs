using System.Collections.Generic;
using System.Linq;
using NthLife.DataModels;
using NthLife.Life;
using NthLife.Tests;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NthLife.UI.Tests
{
    /// <summary>수능 미니게임이 게임 흐름에 이어졌는지 봐요 (게시판 14): 영역마다 저장, 이어 하기, 마지막 순간의 누르기.</summary>
    public sealed class SuneungFlowTests
    {
        private const string Begin = "시작하기";
        private const string Free = "시간 제한 없이 풀기";
        private const string Delegate = "맡기기";
        private const string LastChance = "도중에 또 끄면";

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

        // [다음 영역으로]와 [맡기기]는 같은 맨 아래 자리라, 두 번 누르면 다음 영역을 맡겨 버릴 수 있어요.
        [Test]
        public void SecondTapAfterNextDoesNotDelegate()
        {
            using (TownRig rig = AtExam())
            {
                Click(rig, Delegate);
                View(rig).Step(SuneungPlayView.OutcomeWait);
                Tap(rig, "다음 영역으로");
                Tap(rig, Delegate);
                Tap(rig, Begin);
                Tap(rig, Free);
                Assert.That(Admission(rig).ExamScores.Count, Is.EqualTo(1));
                Assert.That(Button(rig, Delegate).interactable, Is.False);
                View(rig).Step(SuneungPlayView.OutcomeWait);
                Tap(rig, Delegate);
                Assert.That(Admission(rig).ExamScores.Count, Is.EqualTo(2));
            }
        }

        // 도중에 한 번 끄면 다시 풀 수 있어요(폰이 앱을 닫아도 손해가 없어요). 다시 풀다가 또 끄면 맡긴 점수로 끝나요.
        // OnApplicationPause 없이 켜요: 갑자기 꺼져도 시작한 것이 남아 있어야 해요.
        [TestCase(0)]
        [TestCase(3)]
        public void SecondQuitMidAreaSettlesThatArea(int area)
        {
            using (TownRig rig = AtExam())
            {
                for (int i = 0; i < area; i++)
                {
                    Click(rig, Delegate);
                    Next(rig, false);
                }

                Assert.That(Texts(rig), Has.None.Contain(LastChance));
                Click(rig, Begin);
                using (TownRig once = TownRig.Resumed(rig.Files))
                {
                    Assert.That(Admission(once).ExamScores.Count, Is.EqualTo(area));
                    Assert.That(Texts(once), Has.Some.Contain(LastChance));
                    Click(once, Begin);
                    AssertSettledOnResume(rig.Files, area);
                }
            }
        }

        private static void AssertSettledOnResume(MemorySaveStore files, int area)
        {
            bool last = area == SuneungRules.Areas - 1;
            using (TownRig rig = TownRig.Resumed(files))
            {
                AdmissionSaveData saved = TownRig.NewSaves(files, true).Data.life.education.admission;
                Assert.That(saved.has_exam, Is.EqualTo(last), "맡긴 점수를 바로 저장해요");
                Assert.That(saved.exam_scores.Count, Is.EqualTo(last ? 0 : area + 1));
                Next(rig, last);
                if (!last)
                {
                    Assert.That(Texts(rig), Has.None.Contain(LastChance), "다음 영역은 처음부터예요");
                    Click(rig, Begin);
                    using (TownRig next = TownRig.Resumed(files))
                    {
                        Assert.That(Admission(next).ExamScores.Count, Is.EqualTo(area + 1));
                        Assert.That(Button(next, Begin), Is.Not.Null);
                    }
                }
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

        // 문항의 모든 글자(□ × ÷ √ ² 등)가 폰트에 있어요. 문제와 찾을 것은 제목 글꼴, 보기는 본문 글꼴이에요.
        [Test]
        public void EveryQuestionCharacterIsInTheFont()
        {
            var assets = AssetDatabase.LoadAssetAtPath<UiAssets>("Assets/_Project/Art/UI/UiAssets.asset");
            List<SuneungQuestionData> all = new[] { "korean", "math", "english", "inquiry" }
                .SelectMany(f => TestData.Suneung(f).questions).ToList();
            TMP_FontAsset title = assets.TitleFont;
            Assert.That(title.fallbackFontAssetTable, Has.Member(assets.BodyFont), "제목 글꼴에 없는 × ÷ □ √ ²를 그려요");
            AssertInFonts(all.Select(q => q.text + q.target).Append("찾을 것: "), title, assets.BodyFont);
            AssertInFonts(all.SelectMany(q => q.options.Append(q.word)), assets.BodyFont);
        }

        // 대체 글꼴 찾기(searchFallbacks)는 TMP 기본 글꼴까지 건드려서, 볼 글꼴을 직접 줘요.
        private static void AssertInFonts(IEnumerable<string> texts, params TMP_FontAsset[] fonts)
        {
            string missing = string.Concat(string.Concat(texts).Distinct()
                .Where(c => c != '\n' && !fonts.Any(font => font.HasCharacter(c, false, true))));
            Assert.That(missing, Is.Empty, fonts[0].name + "에 없는 글자");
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

        // 손가락으로 누른 것과 같아요. 눌리지 않는 버튼은 아무 일도 안 해요 (onClick.Invoke는 그냥 눌러져요).
        private static void Tap(TownRig rig, string label)
        {
            rig.Set("_locked", false);
            ExecuteEvents.Execute(Button(rig, label).gameObject, new PointerEventData(null),
                ExecuteEvents.pointerClickHandler);
        }

        private static void Next(TownRig rig, bool last)
        {
            View(rig).Step(SuneungPlayView.OutcomeWait);
            Click(rig, last ? "수능 결과 보기" : "다음 영역으로");
        }
    }
}
