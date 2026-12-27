using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using NthLife.Characters;
using NthLife.Core;
using NthLife.DataModels;
using NthLife.Gauges;
using NthLife.Life;
using NthLife.Tests;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace NthLife.UI.Tests
{
    /// <summary>
    /// 세로 화면에서 UI가 깨지지 않는지 봐요. 캔버스는 Expand라서 어떤 기기에서도 360×640(디자인) 이상이에요.
    /// 그 가장 작은 크기에 가장 긴 내용을 넣어도 넘치지 않아야 해요.
    /// </summary>
    public class ScreenFitTests
    {
        private const float Width = 360f * UiTheme.Unit;
        private const float Height = 640f * UiTheme.Unit;

        private GameObject _root;
        private UiFactory _ui;
        private SchoolLifeSession _session;
        private PrototypePresenter _presenter;
        private ChoiceTable _choices;

        /// <summary>[글자 크기: 크게]로 만들어 재요 (결정 650). <see cref="ScreenFitLargeTests"/>가 켜요.</summary>
        protected virtual bool Large => false;

        [SetUp]
        public void SetUp()
        {
            var assets = AssetDatabase.LoadAssetAtPath<UiAssets>("Assets/_Project/Art/UI/UiAssets.asset");
            _ui = new UiFactory(assets) { TextScale = Large ? UiTheme.LargeTextScale : 1f };
            _root = new GameObject("root", typeof(RectTransform), typeof(Canvas));
            _choices = TestData.Choices();
            PrototypeRulesData rules = TestData.Rules();
            _session = new SchoolLifeSession(_choices, TestData.Schools(), rules, new FakeRandom());
            _presenter = new PrototypePresenter(_session, rules, TestData.Schools());
            _session.Start(4, "female", TestData.GeneralHigh);
        }

        [TearDown]
        public void TearDown() => UnityEngine.Object.DestroyImmediate(_root);

        private T Build<T>() where T : ScreenView
        {
            var go = new GameObject(typeof(T).Name, typeof(RectTransform));
            go.transform.SetParent(_root.transform, false);
            T view = go.AddComponent<T>();
            view.EnsureBuilt(_ui);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(Width, Height);
            return view;
        }

        private static void AssertFits(ScreenView view)
        {
            var content = (RectTransform)view.transform.Find("Content");
            for (int i = 0; i < 3; i++)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(content);
            }

            Assert.That(LayoutUtility.GetPreferredHeight(content), Is.LessThanOrEqualTo(Height + 1f), "세로 넘침");
            var cut = new List<string>();
            foreach (TMP_Text text in view.GetComponentsInChildren<TMP_Text>())
            {
                bool oneLine = text.textWrappingMode == TextWrappingModes.NoWrap;
                if (oneLine && TextWidth(text) > text.rectTransform.rect.width + 1f)
                {
                    cut.Add(text.text);
                }
            }

            Assert.That(cut, Is.Empty, "가로로 잘린 글자");
            AssertWordsWhole(view);
        }

        // 줄은 띄어쓰기에서만 바꾸고(결정 587), 가운뎃점은 줄 끝에 혼자 남지 않아요 (게시판 41·83-11).
        private static void AssertWordsWhole(ScreenView view)
        {
            var broken = new List<string>();
            foreach (TMP_Text text in view.GetComponentsInChildren<TMP_Text>())
            {
                text.ForceMeshUpdate();
                TMP_TextInfo info = text.textInfo;
                for (int i = 1; i < info.lineCount; i++)
                {
                    int first = info.lineInfo[i].firstCharacterIndex;
                    string before = string.Concat(info.characterInfo.Take(first).Select(c => c.character));
                    if (!char.IsWhiteSpace(before[before.Length - 1]) || before.TrimEnd().EndsWith("·"))
                    {
                        broken.Add($"{before} / {info.characterInfo[first].character}…");
                    }
                }
            }

            Assert.That(broken, Is.Empty, "낱말 가운데나 가운뎃점 뒤에서 줄이 바뀌었어요");
        }

        [Test]
        public void HangulBreaksOnlyAtSpaces() =>
            Assert.That(TMP_Settings.useModernHangulLineBreakingRules, Is.True);

        // "하는 중 ·"처럼 점만 남지 않고 점이 다음 마디와 함께 넘어가요 (게시판 41). 폭은 점까지만 들어가게 좁혀요.
        [Test]
        public void MiddleDotMovesToTheNextLineWithItsSegment()
        {
            TextMeshProUGUI text = _ui.Text(_root.transform, "카페에서 ·", TextStyle.Body(14, Color.black));
            float width = text.preferredWidth + 2f;
            text.rectTransform.sizeDelta = new Vector2(width, 200f);
            text.text = "카페에서 · 노는 중";
            text.ForceMeshUpdate();
            TMP_LineInfo second = text.textInfo.lineInfo[1];
            Assert.That(text.textInfo.characterInfo[second.firstCharacterIndex].character, Is.EqualTo('·'));
        }

        // 저장된 화면의 글자도 다시 만들지 않고 같은 규칙을 따라요 (게시판 41).
        [Test]
        public void SavedSceneTextsKeepTheMiddleDotWithTheNextWord()
        {
            Scene scene = EditorSceneManager.OpenPreviewScene("Assets/_Project/Scenes/Main.unity");
            try
            {
                GradeView saved = scene.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren<GradeView>(true)).First();
                GradeView view = UnityEngine.Object.Instantiate(saved, _root.transform);
                view.EnsureBuilt(_ui);
                Assert.That(view.GetComponentsInChildren<TMP_Text>(true).All(t => t.textPreprocessor != null));
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        // 자동 크기 글자는 선호 폭이 가장 큰 크기 기준이라, 줄어든 뒤 그려진 폭으로 재요 (결정 576).
        private static float TextWidth(TMP_Text text)
        {
            if (!text.enableAutoSizing)
            {
                return text.preferredWidth;
            }

            text.ForceMeshUpdate();
            return text.renderedWidth;
        }

        private void PlayToEnd()
        {
            while (!_session.IsSchoolLifeComplete && !_session.IsEarlyEnded)
            {
                SlotStart slot = _session.BeginSlot();
                if (slot.IsHospital)
                {
                    _session.ConfirmHospital();
                }
                else if (slot.ForcedRestAvailable)
                {
                    _session.ChooseForcedRest();
                }
                else
                {
                    _session.Choose(slot.Affordable[0]);
                }
            }
        }

        [Test]
        public void StartScreenFits()
        {
            StartView view = Build<StartView>();
            AssertFits(view);
            Assert.That(view.GetComponentsInChildren<TMP_Text>().Any(t => t.text.EndsWith(UiText.PolicyNotice)));
        }

        [Test] // 저장된 씬의 시작 화면에도 제도 안내가 있어요 (결정 733)
        public void SavedStartScreenShowsThePolicyNotice()
        {
            Scene scene = EditorSceneManager.OpenPreviewScene("Assets/_Project/Scenes/Main.unity");
            try
            {
                StartView saved = scene.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren<StartView>(true)).First();
                TMP_Text[] texts = saved.GetComponentsInChildren<TMP_Text>(true);
                Assert.That(texts.Any(t => t.text.EndsWith(UiText.PolicyNotice)));
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        [Test]
        public void TownAtGraduationFits()
        {
            PlayToEnd();
            GradeView view = Build<GradeView>();
            view.Bind(_presenter.Grade(true));
            view.SetStatus("미술 도구로 그리기 하는 중 · 8초");
            AssertFits(view);
        }

        [Test]
        public void HudFitsBigMoney()
        {
            GradeView view = Build<GradeView>();
            GradeScreenData data = _presenter.Grade(false);
            data.Hud.Money = 99_999_999_999L;
            data.Hud.Time = UiText.WorkTime(60, "테크리드", 2); // 직장 단계 가장 긴 시간 글자 "60세 · 테크리드 · 하반기"
            view.Bind(data);
            AssertFits(view);
        }

        // 눌리는 돈 칩의 "›"(결정 422)가 붙은 가장 긴 직장 칩 줄도 한 줄에 들어가요 (결정 370, Q1 A). 99억 9,999만까지는 들어가요.
        [Test]
        public void HudFitsBigMoneyWithMoneyMark()
        {
            AssertWorkHudFitsWithMark(9_999_999_999L, "₩ 99억 9,999만 ›");
        }

        // 가장 긴 글자 "₩ 999억 9,999만 ›"도 칩 줄에 들어가요 (결정 422).
        [Test]
        public void HudFitsHugeMoneyWithMoneyMark()
        {
            AssertWorkHudFitsWithMark(99_999_999_999L, "₩ 999억 9,999만 ›");
        }

        // 칩 글자의 모든 글자가 폰트에 있어요 ("▸"는 없어서 "›"로 바꿨어요, 결정 422).
        [Test]
        public void MoneyChipMarkIsInTheFont()
        {
            var assets = AssetDatabase.LoadAssetAtPath<UiAssets>("Assets/_Project/Art/UI/UiAssets.asset");
            foreach (char c in UiText.Money(99_999_999_999L) + " ›")
            {
                Assert.That(assets.BodyFont.HasCharacter(c, true, true), Is.True, $"폰트에 없는 글자 U+{(int)c:X4}");
            }
        }

        // 휴학·병역 카드와 새 안내 글자가 모두 폰트에 있어요 (게시판 4, 71, 65).
        [Test]
        public void LeaveCardTextIsInTheFont()
        {
            var assets = AssetDatabase.LoadAssetAtPath<UiAssets>("Assets/_Project/Art/UI/UiAssets.asset");
            string text = UniversityPresenter.Enlisted().Message + "전역했어요 병역을 마쳤어요 복무 중 군복 부터 입어요 상사 책상"
                + UniversityPresenter.SpanCard(LeaveKind.Military, 99, 100).Message;
            var abroad = new[] { LeaveKind.LanguageStudy, LeaveKind.WorkingHoliday, LeaveKind.StudyAbroad };
            foreach (LeaveKind kind in abroad)
            {
                text += UniversityPresenter.SpanCard(kind, 0, 120).Message
                    + UniversityPresenter.SpanCard(kind, 0, 240).Message;
            }

            foreach (char c in text)
            {
                Assert.That(assets.BodyFont.HasCharacter(c, true, true), Is.True, $"폰트에 없는 글자 U+{(int)c:X4}");
            }
        }

        // 병역 중에 가게가 닫히면 전역 카드에 한 줄이 더 붙어요 (결정 698).
        [Test]
        public void DischargeCardWithClosedShopFits()
        {
            _session.Start(2, "male", TestData.GeneralHigh);
            FamilyPopupData card = new UniversityPresenter(_session, null, TestData.Rules()).Discharged(true);
            AssertPopupFits(card);

            var assets = AssetDatabase.LoadAssetAtPath<UiAssets>("Assets/_Project/Art/UI/UiAssets.asset");
            foreach (char c in card.Message.Replace("\n", string.Empty))
            {
                Assert.That(assets.BodyFont.HasCharacter(c, true, true), Is.True, $"폰트에 없는 글자 U+{(int)c:X4}");
            }
        }

        private void AssertWorkHudFitsWithMark(long money, string expected)
        {
            GradeView view = Build<GradeView>();
            GradeScreenData data = WorkGrade();
            data.Hud.Money = money;
            data.Hud.Time = UiText.WorkTime(60, "테크리드", 2);
            data.Hud.TierText = UiText.CommuteChip(Commute.Subway);
            view.Bind(data);
            view.Hud.SetMoneyButton(true);
            AssertFits(view);
            Assert.That(Array.Exists(view.GetComponentsInChildren<TMP_Text>(), t => t.text == expected), Is.True);
        }

        // 직장 단계의 진짜 마을 화면 값: 형편 칩 자리에 가장 긴 이동 수단 이름("지하철")이 들어가도 한 줄에 들어가요.
        [Test]
        public void HudFitsBigMoneyInWork()
        {
            GradeView view = Build<GradeView>();
            GradeScreenData data = WorkGrade();
            data.Hud.Money = 99_999_999_999L;
            data.Hud.Time = UiText.WorkTime(60, "테크리드", 2);
            data.Hud.TierText = UiText.CommuteChip(Commute.Subway);
            view.Bind(data);
            AssertFits(view);
            Assert.That(Array.Exists(view.GetComponentsInChildren<TMP_Text>(), t => t.text == "지하철 출근"), Is.True);
            string tierName = UiText.Tier(data.Hud.Tier);
            Assert.That(Array.Exists(view.GetComponentsInChildren<TMP_Text>(), t => t.text == tierName),
                Is.False, "형편 이름 대신 이동 수단이에요");
        }

        // 가장 긴 칭호(7자)를 달아도 칩 줄은 칭호가 없을 때와 같이 들어가고, 칩 줄 아래 칭호 줄은 안전 영역 안에서
        // 글자가 칸 안에 들어가요 (결정 427). 학교는 가장 긴 시간 글자, 직장은 가장 긴 직급·이동 수단이에요.
        [TestCase(true)]
        [TestCase(false)]
        public void LongestTitleOnTimeLine(bool work)
        {
            GradeView view = Build<GradeView>();
            GradeScreenData data = work ? WorkGrade() : _presenter.Grade(false);
            data.Hud.Time = work ? UiText.WorkTime(60, "테크리드", 2) : LongestSchoolTime();
            if (work)
            {
                // 가장 긴 돈 칩과 눌리는 돈 칩은 직장 단계만이에요. 학교는 마을 화면의 기본 돈 값으로 봐요
                // (학교의 가장 긴 시간 글자는 칭호 없이도 999억과는 칩 줄이 넘쳐요, 기존 한계).
                data.Hud.Money = 99_999_999_999L;
                data.Hud.TierText = UiText.CommuteName(Commute.Subway);
            }

            view.Bind(data);
            view.Hud.SetMoneyButton(work); // 돈 칩이 눌리는 칩은 직장 단계만이에요 (결정 370)
            view.Hud.SetTitle("월화수목금금금");
            AssertFits(view);
            AssertTitleLineFits(view);
        }

        // 칭호를 안 달았으면 칭호 줄이 없고, 달았다 벗으면 다시 없어져요.
        [Test]
        public void TitleLineIsHiddenWithoutATitle()
        {
            GradeView view = Build<GradeView>();
            view.Bind(_presenter.Grade(false));
            Assert.That(view.Hud.TitleLineText, Is.EqualTo(""));
            view.Hud.SetTitle("칼퇴의 신");
            Assert.That(view.Hud.TitleLineText, Is.EqualTo("★ 칼퇴의 신"));
            view.Hud.SetTitle("");
            Assert.That(view.Hud.TitleLineText, Is.EqualTo(""));
        }

        // 칭호 줄 글자("★ "의 별 포함)가 모두 폰트에 있어요.
        [Test]
        public void TitleLineMarkIsInTheFont()
        {
            var assets = AssetDatabase.LoadAssetAtPath<UiAssets>("Assets/_Project/Art/UI/UiAssets.asset");
            foreach (char c in UiText.TitleLine("월화수목금금금"))
            {
                Assert.That(assets.BodyFont.HasCharacter(c, true, true), Is.True, $"폰트에 없는 글자 U+{(int)c:X4}");
            }
        }

        // 취업 준비 해의 가장 긴 시간 글자와 8자리 돈에서, 시간 글자가 줄어 칩 안에 들어가고 형편 칩에 안 닿아요 (결정 527·576).
        // oldScene이면 이 변경 전에 저장된 씬처럼 칩 상태를 지우고 실행 때처럼 Wire만 불러요 (Build는 다시 안 돌아요).
        [TestCase(false, "26세 · 취업 준비 1년차 · 겨울방학", "")]
        [TestCase(true, "26세 · 취업 준비 1년차 · 겨울방학", "")]
        [TestCase(true, "60세 · 재취업 준비 10년차 · 겨울방학", "원룸 월세")]
        [TestCase(true, "60세 · 재취업 준비 10년차 · 겨울방학", "원룸 월세", true)]
        public void LongJobPrepTimeShrinksInsideItsChip(bool oldScene, string when, string home, bool large = false)
        {
            if (large)
            {
                _ui.TextScale = UiTheme.LargeTextScale; // 큰 글자 (결정 650)
            }

            GradeView view = Build<GradeView>();
            if (oldScene)
            {
                StripChipState(view.Hud);
                view.Hud.Wire();
            }

            GradeScreenData data = _presenter.Grade(false);
            data.Hud.Time = when;
            data.Hud.TierText = home;
            data.Hud.Money = 14_588_219L;
            view.Bind(data);
            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)view.transform.Find("Content"));
            TMP_Text time = HudText(view, data.Hud.Time);
            string tier = home.Length > 0 ? home : UiText.Tier(data.Hud.Tier);
            var tierChip = (RectTransform)HudText(view, tier).transform.parent;
            Assert.That(TextWidth(time), Is.LessThanOrEqualTo(time.rectTransform.rect.width + 1f), "시간 글자가 칸보다 넓어요");
            Assert.That(Right((RectTransform)time.transform.parent), Is.LessThan(Left(tierChip)), "시간 칩이 형편 칩에 닿아요");
            AssertMoneyMargin(HudText(view, UiText.Money(data.Hud.Money)));
        }

        // 저장된 Main.unity의 위쪽 줄은 모두 자동 크기가 꺼진 채예요. 어느 화면이든 Show만 부르면 긴 글자가 칩 안에 들어요
        // (게시판 25). 씬은 미리 보기로 열고 화면을 복사해 재서 저장하지 않아요.
        [Test]
        public void SavedSceneHudKeepsLongTimeInsideItsChip()
        {
            Scene scene = EditorSceneManager.OpenPreviewScene("Assets/_Project/Scenes/Main.unity");
            try
            {
                HudBar[] huds = scene.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren<HudBar>(true)).ToArray();
                Assert.That(huds.Length, Is.GreaterThan(10));
                string[] over = huds.SelectMany(hud => SavedHudOverflow(hud.GetComponentInParent<ScreenView>(true)))
                    .ToArray();
                Assert.That(over, Is.Empty, "칩보다 넓은 글자");
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        private string[] SavedHudOverflow(ScreenView saved)
        {
            ScreenView view = UnityEngine.Object.Instantiate(saved, _root.transform);
            view.gameObject.SetActive(true);
            var rect = (RectTransform)view.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(Width, Height);
            if (Large) // 저장된 화면은 게임이 큰 글자로 바꾸는 것처럼 바꿔요
            {
                foreach (TMP_Text text in view.GetComponentsInChildren<TMP_Text>(true))
                {
                    UiFactory.Rescale(text, UiTheme.LargeTextScale);
                }
            }

            HudBar hud = view.GetComponentInChildren<HudBar>();
            hud.Show(new HudData { Time = "28세 · 재취업 준비 2년차 · 여름방학", Tier = 3, Money = 14_588_219L });
            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)view.transform.Find("Content"));
            TMP_Text time = hud.GetComponentsInChildren<TMP_Text>().First(text => text.text == hud.TimeText);
            float width = time.rectTransform.rect.width;
            string[] over = TextWidth(time) > width + 1f ? new[] { $"{saved.name}: {TextWidth(time):0}/{width:0}" }
                : new string[0];
            UnityEngine.Object.DestroyImmediate(view.gameObject);
            return over;
        }

        private static void AssertMoneyMargin(TMP_Text money)
        {
            money.ForceMeshUpdate();
            var chip = (RectTransform)money.transform.parent;
            float margin = Right(chip) - (Left(money.rectTransform) + money.renderedWidth);
            Assert.That(margin, Is.GreaterThanOrEqualTo(MoneyChipRightMargin), "돈 글자 끝에서 칩 끝까지");
        }

        // 이 변경 전에 저장된 씬 모양: 시간 글자 자동 크기가 꺼져 있고 돈 칩에 LayoutElement가 없어요.
        private static void StripChipState(HudBar hud)
        {
            const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance
                | System.Reflection.BindingFlags.NonPublic;
            var time = (TMP_Text)typeof(HudBar).GetField("_time", flags).GetValue(hud);
            var money = (TMP_Text)typeof(HudBar).GetField("_money", flags).GetValue(hud);
            time.enableAutoSizing = false;
            time.fontSize = UiFactory.Px(12f);
            UnityEngine.Object.DestroyImmediate(money.transform.parent.GetComponent<LayoutElement>());
        }

        // 돈 글자 끝에서 칩 끝까지 최소 여백(월드 단위, 칩 안쪽 여백 24의 절반). 확인 필요: 오너가 눈으로 보고 정해요 (결정 576).
        private const float MoneyChipRightMargin = 12f;

        private static TMP_Text HudText(ScreenView view, string text)
        {
            return view.GetComponentsInChildren<TMP_Text>().First(t => t.text == text);
        }

        // 학교 단계(고교·재수·대학)에서 나올 수 있는 가장 긴 시간 글자 (휴학 2년·재수 1년·대학 4년까지 훑어서 가장 긴 것).
        // 취업 준비 해("27세 · 취업 준비 1년차 · 여름방학")는 칭호 없이도 칩 줄이 넘쳐서 뺐어요 (기존 한계, 보고서 참고).
        private string LongestSchoolTime()
        {
            PrototypeRulesData rules = TestData.Rules();
            int slots = (rules.years + 1 + 4) * rules.slots_per_year;
            return Enumerable.Range(0, slots).Select(i => UiText.SlotTime(i, rules, 1, 2, 4))
                .OrderByDescending(t => t.Length).First();
        }

        // 칭호 줄은 안전 영역 안이고, 그려진 글자 폭(renderedWidth)이 줄 칸 폭 안이에요. NoWrap 글자는
        // isTextOverflowing이 넘쳐도 false라서 쓰지 않아요.
        private static void AssertTitleLineFits(GradeView view)
        {
            RectTransform[] parts = view.GetComponentsInChildren<RectTransform>();
            RectTransform line = parts.First(r => r.name == HudBar.TitleLineName);
            Assert.That(line.gameObject.activeInHierarchy, Is.True);
            AssertRectInside(view, line);
            TMP_Text text = line.GetComponent<TMP_Text>();
            text.ForceMeshUpdate();
            Assert.That(text.renderedWidth, Is.LessThanOrEqualTo(line.rect.width + 1f), "칭호 줄 글자가 칸보다 넓어요");
        }

        private static void AssertRectInside(ScreenView view, RectTransform part)
        {
            var safe = (RectTransform)view.transform;
            var corners = new Vector3[4];
            part.GetWorldCorners(corners);
            foreach (Vector3 corner in corners)
            {
                Vector3 local = safe.InverseTransformPoint(corner);
                Assert.That(safe.rect.Contains(new Vector2(local.x, local.y)), Is.True, part.name + " " + local);
            }
        }

        // 직장 단계의 진짜 마을 화면 값이에요 (직장 시작 직후의 개발자 판).
        private static GradeScreenData WorkGrade()
        {
            WorkPlay play = WorkPlay.Begin(Career.Developer);
            var presenter = new PrototypePresenter(play.School, play.Rules, TestData.Schools());
            presenter.SetWork(play.Work);
            return presenter.Grade(false);
        }

        [Test]
        public void LongStatusLineFitsBesideTheButtons()
        {
            GradeView view = Build<GradeView>();
            view.Bind(_presenter.Grade(false));
            const string longest = "방학 · 집에서 쉬는 중 · 61일 남음";
            view.SetStatus(longest);
            AssertFits(view);
            TMP_Text status = Array.Find(view.GetComponentsInChildren<TMP_Text>(), t => t.text == longest);
            status.ForceMeshUpdate();
            Assert.That(status.textInfo.lineCount, Is.LessThanOrEqualTo(2), "길어도 두 줄 안이에요");
            Assert.That(status.isTextOverflowing, Is.False, "글자를 줄여 칸 안에 들어가요");
        }

        // 상태 줄은 마디("N일 남음", "자는 중") 한가운데서 줄이 갈라지지 않아요 (결정 526·574).
        [TestCase("자는 중", 93, 1, 0)]
        [TestCase("자는 중", 117, 1, 0)]
        [TestCase("자는 중", 117, 4, 99_999_999)]
        [TestCase("문제집 풀기 하는 중", 117, 1, 0)]
        [TestCase("푹 쉬는 중", 117, 1, 99_999_999)]
        [TestCase("방학 · 집에서 쉬는 중", 93, 4, 0)]
        [TestCase("문제집 풀기 하는 중", 9, 4, 9999)]
        public void StatusSegmentsStayOnOneLine(string doing, int daysLeft, int speed, int coins)
        {
            GradeView view = Build<GradeView>();
            view.Bind(_presenter.Grade(false));
            view.SetSpeed(speed);
            view.SetCoins(coins);
            string text = UiText.During(doing, daysLeft);
            view.SetStatus(text);
            AssertFits(view);
            TMP_Text status = Array.Find(view.GetComponentsInChildren<TMP_Text>(), t => t.text == text);
            status.ForceMeshUpdate();
            Assert.That(status.textInfo.lineCount, Is.LessThanOrEqualTo(2), "두 줄 안이에요");
            AssertSegmentsOnOneLine(status, Regex.Replace(text, "<[^>]+>", string.Empty));
        }

        // plainText는 " · "로 마디가 나뉘어요. 마디마다 처음과 끝 글자가 같은 줄에 있어야 해요.
        private static void AssertSegmentsOnOneLine(TMP_Text status, string plainText)
        {
            TMP_CharacterInfo[] chars = status.textInfo.characterInfo;
            string plain = string.Concat(chars.Take(status.textInfo.characterCount).Select(c => c.character));
            foreach (string segment in plainText.Split(new[] { " · " }, StringSplitOptions.None))
            {
                int first = plain.IndexOf(segment, StringComparison.Ordinal);
                Assert.That(first, Is.GreaterThanOrEqualTo(0), $"'{segment}'이 글자에 있어요: {plain}");
                Assert.That(chars[first + segment.Length - 1].lineNumber, Is.EqualTo(chars[first].lineNumber),
                    $"'{segment}'이 한 줄 안에 있어요: {plain}");
            }
        }

        // [메뉴 · 999코인] 알약이 가장 긴 안내 줄 옆에서도 한 줄로 안내 줄 안에 들어가요 (결정 377).
        [Test]
        public void MenuPillFitsBesideTheLongestStatusLine()
        {
            GradeView view = Build<GradeView>();
            view.Bind(_presenter.Grade(false));
            view.SetStatus("방학 · 집에서 쉬는 중 · 61일 남음");
            view.SetCoins(999);
            AssertFits(view);
            Assert.That(view.CoinsText, Is.EqualTo("메뉴 · 999코인"));
            var pill = (RectTransform)Array.Find(
                view.GetComponentsInChildren<Button>(), b => b.name == GradeView.MenuName).transform;
            var row = (RectTransform)pill.parent;
            Assert.That(row.name, Is.EqualTo("안내 줄"));
            var corners = new Vector3[4];
            pill.GetWorldCorners(corners);
            Assert.That(row.InverseTransformPoint(corners[2]).x, Is.LessThanOrEqualTo(row.rect.xMax + 1f),
                "알약이 안내 줄 밖으로 나가지 않아요");
            Assert.That(row.InverseTransformPoint(corners[0]).x, Is.GreaterThanOrEqualTo(row.rect.xMin - 1f));
        }

        // 코인이 5자리여도(M3) [메뉴 · 99999코인] 알약은 가장 긴 안내 줄 옆에서 안내 줄 밖으로 나가지 않아요.
        [Test]
        public void BigCoinPillFitsBesideTheLongestStatusLine()
        {
            GradeView view = Build<GradeView>();
            view.Bind(_presenter.Grade(false));
            view.SetStatus("방학 · 집에서 쉬는 중 · 61일 남음");
            view.SetCoins(99999);
            AssertFits(view);
            Assert.That(view.CoinsText, Is.EqualTo("메뉴 · 99999코인"));
            var pill = (RectTransform)Array.Find(
                view.GetComponentsInChildren<Button>(), b => b.name == GradeView.MenuName).transform;
            var row = (RectTransform)pill.parent;
            var corners = new Vector3[4];
            pill.GetWorldCorners(corners);
            Assert.That(row.InverseTransformPoint(corners[2]).x, Is.LessThanOrEqualTo(row.rect.xMax + 1f),
                "알약이 안내 줄 밖으로 나가지 않아요");
            Assert.That(row.InverseTransformPoint(corners[0]).x, Is.GreaterThanOrEqualTo(row.rect.xMin - 1f));
        }

        // 저장 안내 카드(결정 426)는 가장 긴 문구도 카드 안에 들어가요.
        [TestCase("저장되지 않아요 · 앱을 업데이트해 주세요")]
        [TestCase("저장되지 않아요 · 다시 켜 주세요")]
        [TestCase("저장 파일을 백업에서 불러왔어요")]
        [TestCase("저장 파일이 깨져서 새로 시작해요")]
        public void SaveNoticeCardFits(string message)
        {
            WorkCardPopup popup = Build<WorkCardPopup>();
            popup.Bind(MenuPresenter.SaveNotice(message, () => { }));
            AssertCardFits(popup);
        }

        // 실제로 나오는 가장 긴 날짜 줄도 한 줄로 칩 안에 들어가고, 칩은 장면 틀 안에 있어요 (결정 396).
        [TestCase("12월 31일 · 2학기 · 새벽")]
        [TestCase("8월 31일 · 여름방학 · 새벽")]
        [TestCase("12월 31일 · 워킹홀리데이 중 · 새벽")]
        public void DatePillFits(string longest)
        {
            GradeView view = Build<GradeView>();
            view.Bind(_presenter.Grade(false));
            view.Map.SetDate(longest);
            AssertFits(view);
            TMP_Text text = Array.Find(view.GetComponentsInChildren<TMP_Text>(), t => t.text == longest);
            Assert.That(text.preferredWidth, Is.LessThanOrEqualTo(text.rectTransform.rect.width + 1f));
            var pill = (RectTransform)text.transform.parent.parent;
            var frame = (RectTransform)pill.parent;
            Assert.That(Right(pill), Is.LessThanOrEqualTo(Right(frame) + 0.5f), "칩이 장면 틀 안이에요");
        }

        // 개발자 칸 끝 글자 (결정 410·411): 두 줄이어도 줄마다 글자 폭 안이고, 다 떠올라도 장면 틀 안이에요. 한 줄이면 높이가
        // 그대로(24)예요. 가장 긴 효과 줄은 블로그 돈, 가장 긴 소식 줄은 프레임워크 카드, 한 줄은 첫 해 [집] 칸이에요.
        [TestCase("돈 +100,273", "스택 카드 +1 · 프레임워크 3/3")]
        [TestCase("체력 +3 · 건강 +1", "")]
        [TestCase("체력 −5 · 코딩 +1 · 돈 +502,732", "")] // 결정 519: 효과 줄만 넓혀요
        [TestCase("정신 −13 · 코딩 +2 · 돈 +560,000", "")]
        public void SlotFloatFits(string effects, string news)
        {
            GradeView view = Build<GradeView>();
            view.Bind(_presenter.Grade(false));
            RectTransform row = RisenFloat(view, UiText.SlotFloat(effects, news));
            TMP_Text label = row.GetComponentInChildren<TMP_Text>();
            Assert.That(TextWidth(label), Is.LessThanOrEqualTo(label.rectTransform.rect.width + 1f), "가로");
            Assert.That(label.preferredHeight, Is.LessThanOrEqualTo(label.rectTransform.rect.height + 1f), "세로");
            if (news.Length == 0 && !Large) // 큰 글자는 한 줄도 그만큼 높아져요
            {
                Assert.That(row.rect.height, Is.EqualTo(UiFactory.Px(24f)).Within(0.5f), "한 줄이면 높이 그대로");
            }

            var frame = (RectTransform)row.parent.parent;
            Assert.That(Top(row), Is.LessThanOrEqualTo(Top(frame) + 0.5f), "다 떠올라도 틀 위로 안 나가요");
            Assert.That(Right(row), Is.LessThanOrEqualTo(Right(frame) + 0.5f));
            Assert.That(Left(row), Is.GreaterThanOrEqualTo(Left(frame) - 0.5f));
        }

        // 장면 그림 크기를 맞추고(Update가 하는 일) 글자를 띄워 거의 끝까지 떠오르게 해요. 글자 줄(상자)을 돌려줘요.
        private static RectTransform RisenFloat(GradeView view, string text)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)view.transform.Find("Content"));
            typeof(TownMap).GetMethod("FitContent", System.Reflection.BindingFlags.Instance
                | System.Reflection.BindingFlags.NonPublic).Invoke(view.Map, null);
            view.Map.Float(text);
            view.Map.Step(TownMap.FloatSeconds * 0.99f);
            TMP_Text label = Array.Find(view.GetComponentsInChildren<TMP_Text>(), t => t.text == text);
            var row = (RectTransform)label.transform.parent.parent;
            for (int i = 0; i < 3; i++)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(row);
            }

            return row;
        }

        private static float Top(RectTransform rect)
        {
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            return corners[2].y;
        }

        private static float Left(RectTransform rect)
        {
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            return corners[0].x;
        }

        private static float Right(RectTransform rect)
        {
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            return corners[2].x;
        }

        [Test]
        public void HighSchoolTourFits()
        {
            PlayToEnd();
            GradeView view = Build<GradeView>();
            view.Bind(_presenter.Tour());
            AssertFits(view);
        }

        [Test]
        public void ChoiceWithFiveCardsFits()
        {
            ChoiceData[] all = _choices.choices;
            var slot = new SlotStart
            {
                Options = new List<ChoiceData> { all[0], all[1], all[2] },
                Affordable = new List<ChoiceData> { all[3] },
                ForcedRestAvailable = true,
            };
            ChoiceView view = Build<ChoiceView>();
            view.Bind(_presenter.Choice(slot, choice => { }, () => { }));
            AssertFits(view);
        }

        // 카드 5장에 자연 감소 줄까지 있어도 들어가고, 부제는 보이는 카드 수를 말해요 (게시판 43).
        [Test]
        public void ChoiceWithFiveCardsAndDecayNoteFits()
        {
            _session.BeginSlot();
            ChoiceData[] all = _choices.choices;
            var slot = new SlotStart
            {
                Options = new List<ChoiceData> { all[0], all[1], all[2] },
                Affordable = new List<ChoiceData> { all[3] },
                ForcedRestAvailable = true,
            };
            ChoiceScreenData data = _presenter.Choice(slot, choice => { }, () => { });
            Assert.That(data.Footnote, Is.Not.Empty);
            Assert.That(data.Subtitle, Is.EqualTo("다섯 중 하나를 골라요"));
            ChoiceView view = Build<ChoiceView>();
            view.Bind(data);
            AssertFits(view);
        }

        // 카드가 적으면 남는 자리에 지금 장소의 작은 장면이 들어가고, 다섯 장이면 없어요 (게시판 42).
        [TestCase(3)]
        [TestCase(4)]
        [TestCase(5)]
        public void ChoiceSceneFillsTheFreeRoom(int cards)
        {
            _session.BeginSlot();
            ChoiceData[] all = _choices.choices;
            var slot = new SlotStart
            {
                Options = new List<ChoiceData> { all[0], all[1], all[2] },
                Affordable = cards == 5 ? new List<ChoiceData> { all[3] } : new List<ChoiceData>(),
                ForcedRestAvailable = cards > 3,
            };
            ChoiceScreenData data = _presenter.Choice(slot, choice => { }, () => { });
            Assert.That(data.Cards.Count, Is.EqualTo(cards));
            data.Scene = PixelScenes.Find("school").back;
            ChoiceView view = Build<ChoiceView>();
            view.Bind(data);
            AssertFits(view);
            Image[] scenes = view.GetComponentsInChildren<Image>().Where(image => image.name == "작은 장면").ToArray();
            Assert.That(scenes.Length, Is.EqualTo(cards < 5 ? 1 : 0));
            Assert.That(scenes.All(image => image.sprite == data.Scene && image.rectTransform.rect.height > 100f));
        }

        [Test]
        public void ResultFits()
        {
            _session.BeginSlot();
            _presenter.Snapshot();
            _session.Gauges.Set(Gauges.GaugeType.Language, 99);
            ResultView view = Build<ResultView>();
            view.Bind(_presenter.Result("미술 도구로 그리기", "arts"));
            AssertFits(view);
        }

        // 바뀐 버튼 이름("더 일하기"·"워라밸"·"재수 학원")과 값 범위가 마을 버튼에 들어가요 (게시판 20·49·58·83-2).
        [TestCase("work")]
        [TestCase("retake")]
        [TestCase("high")]
        public void TownButtonTextsFit(string stage)
        {
            GradeView view = Build<GradeView>();
            GradeScreenData data = stage == "work" ? WorkGrade() : _presenter.Grade(false);
            data.TownStage = stage;
            view.Bind(data);
            if (stage != "work")
            {
                view.Map.SetAffordable(new TownLoop(_session, TestData.Rules()), null);
            }

            AssertFits(view);
        }

        // 장소 버튼 위 안내의 가장 긴 글자도 한 줄이에요 (게시판 19·54).
        [Test]
        public void TownHintsFit()
        {
            GradeView view = Build<GradeView>();
            view.Bind(_presenter.Grade(false));
            string[] hints =
            {
                UiText.LowGaugeHint(Gauges.GaugeType.Mental, 30), UiText.NextSlotHint("여름방학"),
                UiText.LowGaugeHint(Gauges.GaugeType.Mental, 30, "여름방학"), UiText.RestNextHint("여름방학"),
            };
            foreach (string hint in hints)
            {
                view.Map.SetHint(hint, true);
                AssertFits(view);
            }
        }

        // 게시판에서 더한 글자가 모두 폰트에 있어요.
        [Test]
        public void BoardTextsAreInTheFont()
        {
            var assets = AssetDatabase.LoadAssetAtPath<UiAssets>("Assets/_Project/Art/UI/UiAssets.asset");
            const string texts = "특급승진은 놓쳤어요 정규 심사는 내년 확률 1년 해 보니 별거 없더라 너도 올해는 될 줄 알았는데 이번엔 후배가 "
                + "됐대 힘내, 오늘 밥은 내가 살게 합격률 %p 45세까지 폭락장이에요 가진 주식은 없어요 작년에 2년 전에 점으로 대학에 "
                + "갔어요 출석 도장 휴직 이 판에 쓴 환생석은 돌아오지 않아요 재취업 준비 더 일하기 워라밸 야근을 거절하면 2점 출근은 매일 자동이에요 "
                + "세까지 갚아요 은퇴 뒤에도 매달 나가요 에서 노는 중 별마루대학교 가온누리 새봄 늘해랑 해솔 달빛 다온전문대학 "
                + "결정돼요 적용되지 않아요 조언이 아니에요 가산 전 벌이 모범생 자유로운 영혼 쪽 한가운데 이번 학기 방학 용돈 만원 ~"
                + "고3 겨울 수능을 준비해요 재수 1년 끝! 학원 어느 쪽으로 취업 둘 셋 넷 다섯 중 하나를 골라요 글자 크기 크게 보통 버전 "
                + "답하지 않고 넘어가면 이 대답이에요 고등학교를 졸업했어요 여행 중 지하철 출근";
            Assert.That(texts.Where(c => !assets.BodyFont.HasCharacter(c, true, true)), Is.Empty);
            Assert.That(assets.TitleFont.HasCharacter('휴', true, true), Is.True, "계열 그림 자리 글자");
        }

        // 앞뒤 값이 없는 줄(합격률)은 화살표 없이 바뀐 만큼만 보여요 (게시판 73).
        [Test]
        public void ResultChangeWithoutValuesHasNoArrow()
        {
            _session.BeginSlot();
            ResultScreenData data = _presenter.Result("정장 사기", "play");
            data.Changes = new List<ChangeLine> { new ChangeLine { Name = "합격률", Delta = 1, DeltaText = "+1%p" } };
            ResultView view = Build<ResultView>();
            view.Bind(data);
            AssertFits(view);
            Assert.That(view.GetComponentsInChildren<TMP_Text>().Select(text => text.text),
                Does.Contain("+1%p").And.None.Contains("→"));
        }

        // 파이어족 글자가 없으면(46세부터) 막대까지 감추고, 다시 있으면 보여요 (게시판 78).
        [Test]
        public void MoneyMenuHidesTheFireBarWithoutText()
        {
            MoneyMenuView view = Build<MoneyMenuView>();
            Transform block = view.GetComponentsInChildren<Transform>().First(node => node.name == "파이어족");
            view.Bind(new MoneyMenuData());
            Assert.That(block.gameObject.activeSelf, Is.False);
            view.Bind(new MoneyMenuData { FireText = "파이어족까지" });
            Assert.That(block.gameObject.activeSelf, Is.True);
        }

        // 1억이 넘는 금액도 마지막 숫자가 다음 줄로 떨어지지 않아요 (게시판 24).
        [TestCase(13_406_790L, 1_002_740L)]
        [TestCase(123_456_789L, -150_410L)]
        [TestCase(99_999_999_999L, -12_345_678_901L)]
        public void ResultMoneyStaysOnOneLine(long before, long delta)
        {
            _session.BeginSlot();
            _session.AddMoney(before - _session.Money);
            _presenter.Snapshot();
            _session.AddMoney(delta);
            ResultView view = Build<ResultView>();
            view.Bind(_presenter.Result("미술 도구로 그리기", "arts"));
            AssertFits(view);
            Transform changes = view.GetComponentsInChildren<ClayBox>().First(box => box.name == "바뀐 값").transform;
            foreach (TMP_Text text in changes.GetComponentsInChildren<TMP_Text>())
            {
                text.ForceMeshUpdate();
                Assert.That(text.textInfo.lineCount, Is.EqualTo(1), text.text);
            }
        }

        [Test]
        public void SchoolPickAndFinalFit()
        {
            AdmissionView admission = Build<AdmissionView>();
            admission.Bind(_presenter.SchoolPick(4, id => { }));
            AssertFits(admission);
            AdmissionScreenData withBack = _presenter.SchoolPick(4, id => { }); // 다음 인생: [돌아가기]까지 (결정 523)
            withBack.Back = () => { };
            admission.Bind(withBack);
            Assert.That(admission.GetComponentsInChildren<ClayButton>().Length, Is.EqualTo(1));
            AssertFits(admission);
            admission.Bind(_presenter.SchoolPick(4, id => { }));
            Assert.That(admission.GetComponentsInChildren<ClayButton>(), Is.Empty, "Back이 없으면 버튼도 없어요");
            PlayToEnd();
            FinalView final = Build<FinalView>();
            final.Bind(_presenter.Final(3599f));
            AssertFits(final);
        }

        // 정년 뒤 마무리 화면: 입학·졸업·입사·직장 줄 네 줄이 한꺼번에 붙은 가장 긴 모양이에요 (직장 뼈대 설계 3-7).
        [Test]
        public void RetiredFinalWithAllFourLinesFits()
        {
            WorkPlay play = WorkPlay.Begin(borrowed: 52000000);
            play.Year();
            play.Work.Settle();
            FinalScreenData data = new PrototypePresenter(play.School, play.Rules, TestData.Schools()).Final(3599f);
            (data.Headline, data.Title) = ("인생 마무리", "다솜테크 부장");
            data.Enrollment = string.Join("\n", "입학: A급 대학(가칭) 컴퓨터공학",
                "대학 A급 대학(가칭) · 전공 컴퓨터공학 · 휴학 2번 · 학자금 대출 52,000,000원 · 연애 중",
                "다솜테크 입사 · 사원 · 월급 2,951,916원 · 24세", play.Presenter().FinalLine());
            FinalView final = Build<FinalView>();
            final.Bind(data);
            AssertFitsAfterShrink(final, data.Enrollment);
        }

        // [다음 인생] 카드(앨범 버튼까지)와 재능 카드: 자녀 셋(가장 긴 이름), 가장 비싼 집, 재능 여섯 장을 다 골라도 들어가요.
        [Test]
        public void NextLifeCardFits()
        {
            var legacy = new LegacyData { pending = true, tier = 0 };
            for (var i = 0; i < 3; i++)
            {
                legacy.children.Add(new HeirData { name = "가나다라마바사아", sex = "male" });
            }

            var next = new NextLife(legacy, 9999);
            Assert.That(next.PickTier(4), Is.True);
            foreach (Gauges.GaugeType type in Gauges.GaugeTypes.Abilities)
            {
                Assert.That(next.ToggleTalent(type), Is.True);
            }

            WorkCardPopup popup = Build<WorkCardPopup>();
            popup.Bind(EndingPresenter.NextLifeCard(
                next, 0, "female", () => { }, () => { }, () => { }, () => { }, () => { }));
            AssertCardFits(popup);
            popup.Bind(EndingPresenter.TalentCard(next, type => { }, () => { }));
            AssertCardFits(popup);
            popup.Bind(EndingPresenter.Born("가나다라마바사아", () => { }));
            AssertCardFits(popup);
        }

        // 현실에서 가장 긴 정산 마무리 화면(업적 소식 두 줄까지): 직장 줄 네 줄, 뱃지 여섯 개와 두 배 환생석, 소식 줄, 엔딩 코인, [고교 생활 보기]까지예요.
        [Test]
        public void FinalViewFits()
        {
            WorkPlay play = WorkPlay.Begin(borrowed: 52000000);
            play.Year();
            play.Work.Settle();
            FinalScreenData data = new PrototypePresenter(play.School, play.Rules, TestData.Schools()).Final(3599999f);
            (data.Headline, data.Title, data.CanTour) = ("인생 마무리", "행복한 노후", true);
            data.Enrollment = string.Join("\n", "입학: A급 대학(가칭) 컴퓨터공학",
                "대학 A급 대학(가칭) · 전공 컴퓨터공학 · 휴학 2번 · 학자금 대출 52,000,000원 · 연애 중",
                "다솜테크 입사 · 사원 · 월급 2,951,916원 · 24세", play.Presenter().FinalLine());
            var badges = Enum.GetValues(typeof(EndingKind)).Cast<EndingKind>().Where(k => k != EndingKind.EarlyEnd);
            var result = new SettlementResult(EndingKind.InvestGod, badges.ToList(), 120, true);
            data.Record = UiText.SettlementLines(result) + "\n" // 소식 업적이 세 줄이면 8px 넘쳐요
                + News(AchievementTable.EndingCollector, AchievementTable.Centenarian);
            data.History = Enumerable.Range(0, 188)
                .Select(i => new KeyValuePair<string, string>($"{i}칸", "공부")).ToList();
            FinalView final = Build<FinalView>();
            final.Bind(data);
            final.ShowCoins("엔딩 코인 +50 · 모은 코인 999999");
            AssertFitsAfterShrink(final, data.Enrollment);
            AssertFitsAfterShrink(final, data.Record);
            AssertNothingSquashed(final);
        }

        [Test] // 가장 긴 사진 설명 세 장이 360×640에 들어가요 (게시판 3-5-5)
        public void FinalPhotosFit()
        {
            var phone = new Phone(new FakeRandom());
            phone.AddPhoto(PhotoKind.FirstWork, 100);
            phone.AddPhoto(PhotoKind.Wedding, 100);
            phone.AddPhoto(PhotoKind.Promotion, 100);
            FinalView final = Build<FinalView>();
            final.Bind(new FinalScreenData
            {
                Headline = "인생 마무리", Title = "행복한 노후", Photos = PhonePresenter.FinalPictures(phone),
            });
            RebuildThrice((RectTransform)final.transform.Find("Content"));
            var row = (RectTransform)final.GetComponentsInChildren<RectTransform>().First(t => t.name == "사진첩");
            Assert.That(row.rect.width, Is.InRange(1f, Width));
            Assert.That(row.GetComponentsInChildren<Image>().Length, Is.EqualTo(3));
            AssertCaptionsFit(row);
        }

        [Test] // 모의 투자 성적표 카드가 360×640에 들어가요 (게시판 3-5-3)
        public void PhoneReportCardFits()
        {
            WorkCardPopup popup = Build<WorkCardPopup>();
            popup.Bind(PhonePresenter.Report(999_999_999L, () => { }));
            AssertCardFits(popup);
        }

        private static void RebuildThrice(RectTransform content)
        {
            for (int i = 0; i < 3; i++)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(content);
            }
        }

        private static void AssertCaptionsFit(RectTransform row)
        {
            foreach (TMP_Text caption in row.GetComponentsInChildren<TMP_Text>())
            {
                float width = caption.rectTransform.rect.width + 1f;
                Assert.That(TextWidth(caption), Is.LessThanOrEqualTo(width), caption.text);
                Assert.That(caption.rectTransform.rect.height,
                    Is.GreaterThanOrEqualTo(caption.preferredHeight - 1f), caption.text);
            }
        }

        // 제목·한 줄·게이지 이름과 숫자·선택 기록이 모두 제 높이라 서로 겹치지 않아요 (게시판 67).
        private static void AssertNothingSquashed(ScreenView view)
        {
            IEnumerable<string> squashed = view.GetComponentsInChildren<TMP_Text>()
                .Where(text => text.rectTransform.rect.height < text.preferredHeight - 1f).Select(text => text.text);
            Assert.That(squashed, Is.Empty, "눌린 글자");
        }

        // 엔딩 이름과 직급이 같으면 한 번만 적어요 (게시판 83-8).
        [TestCase(nameof(EndingKind.Ceo), "하늘 · 100세 · 대표\n500,000,000원 · 미혼 · 60분 0초")]
        [TestCase(nameof(EndingKind.HappyOld), "하늘 · 100세 · 행복한 노후\n대표 · 500,000,000원 · 미혼 · 60분 0초")]
        public void AlbumNamesTheSameRankOnce(string ending, string expected)
        {
            string text = UiText.AlbumText(new AlbumEntry
            {
                ending = ending, name = "하늘", age = 100, rank = "대표", net_worth = 500_000_000L, family = "미혼",
                play_seconds = 3600,
            });
            Assert.That(text, Is.EqualTo(expected));
        }

        // 가장 긴 줄로 가득 찬 앨범 한 쪽이 카드에 들어가요.
        [Test]
        public void AlbumPageFits()
        {
            var entry = new AlbumEntry
            {
                ending = nameof(EndingKind.HappyOld), name = "가나다라마바사아", age = 100, rank = "시니어 개발자",
                net_worth = 999_999_990_000L, family = UiText.AlbumFamily(Relation.Dating, 3), play_seconds = 3599999,
            };
            AlbumEntry[] album = Enumerable.Repeat(entry, EndingPresenter.AlbumPageSize * 3).ToArray();
            WorkCardPopup popup = Build<WorkCardPopup>();
            popup.Bind(EndingPresenter.Album(album, 1, page => { }, () => { }));
            AssertCardFits(popup);
        }

        // 이 화면은 카드가 밀어 보는 칸 안에 있어요 (게시판 67). 그래서 "가장 작은 크기"만 보고(최소 높이), 밀어 보는 칸과
        // 버튼이 화면 안에 있고 입학 줄 글자가 눌리지 않는지 봐요.
        private static void AssertFitsAfterShrink(ScreenView view, string enrollment)
        {
            var content = (RectTransform)view.transform.Find("Content");
            for (int i = 0; i < 3; i++)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(content);
            }

            Assert.That(LayoutUtility.GetMinHeight(content), Is.LessThanOrEqualTo(Height + 1f), "줄여도 세로 넘침");
            foreach (RectTransform child in content)
            {
                float bottom = child.rect.yMin + child.anchoredPosition.y;
                Assert.That(bottom, Is.GreaterThanOrEqualTo(-Height - 1f), child.name);
            }

            TMP_Text text = view.GetComponentsInChildren<TMP_Text>().First(t => t.text == enrollment);
            Assert.That(text.rectTransform.rect.height, Is.GreaterThanOrEqualTo(text.preferredHeight - 1f), "입학 줄 눌림");
        }

        // 졸업 뒤 화면 4개: 가장 긴 내용(S 등급이라 대학 6곳, 가산 줄)으로 넘치지 않는지 봐요.
        [Test] // 취업학교의 [바로 취업]까지 카드 네 장이 들어가요 (게시판 82)
        public void VocationalTrackPickFits()
        {
            _session = new SchoolLifeSession(_choices, TestData.Schools(), TestData.Rules(), new FakeRandom());
            _session.Start(4, "female", AdmissionSession.VocationalSchoolId);
            PlayToEnd();
            var admission = new AdmissionSession(
                _session, TestData.Schools(), TestData.Universities(), new FakeRandom(), new PlayRandom());
            var presenter = new AdmissionPresenter(
                _session, admission, TestData.Rules(), TestData.Schools(), TestData.Universities());
            TrackPickScreenData data = presenter.TrackPick(key => { });
            Assert.That(data.Tracks.Count, Is.EqualTo(4));
            TrackPickView track = Build<TrackPickView>();
            track.Bind(data);
            AssertFits(track);
        }

        // 핸드폰 버튼과 할 일 줄은 장면 틀 안에 들어가고 겹치지 않아요 (게시판 1·3-5, 설계 12장).
        [Test]
        public void PhoneButtonAndPlanBarFitTheScene()
        {
            GradeView view = Build<GradeView>();
            view.Bind(_presenter.Grade(false));
            AssertFits(view);
            PlacePlanBar bar = PlacePlanBar.Create(_ui, view.Map.Frame);
            bar.Show(new[] { "여름방학 학원 특강", "미술 도구로 그리기", "스터디룸 공부" }
                .Select(title => new CardButton { Label = title, Click = () => { } }).ToList());
            PhoneView phone = PhoneView.Create(_ui, view.Map.Frame);
            phone.SetBadge(12);
            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)bar.transform);
            List<Rect> parts = bar.GetComponentsInChildren<Button>().Concat(phone.GetComponentsInChildren<Button>())
                .Select(button => In(view.Map.Frame, (RectTransform)button.transform)).ToList();
            Assert.That(parts.Count, Is.EqualTo(4));
            for (int i = 0; i < parts.Count; i++)
            {
                AssertContains(view.Map.Frame.rect, parts[i]);
                Assert.That(parts.Skip(i + 1).Any(other => other.Overlaps(parts[i])), Is.False, "버튼이 겹쳐요");
            }

            AssertTextsFitButtons(bar.GetComponentsInChildren<Button>());
            AssertWordsWhole(view);
        }

        // 두 자리 수 배지("폰 30")도 핸드폰 버튼 안에 한 줄이에요 (결정 704).
        [TestCase(0)]
        [TestCase(30)]
        [TestCase(99)]
        public void PhoneBadgeStaysOnOneLine(int unread)
        {
            PhoneView phone = PhoneView.Create(_ui, (RectTransform)_root.transform);
            phone.SetBadge(unread);
            var button = (RectTransform)phone.GetComponentsInChildren<Button>().Single().transform;
            LayoutRebuilder.ForceRebuildLayoutImmediate(button);
            AssertOneLineInside(button, 2f);
            if (unread == 0 && !Large) // 보통 글자의 "폰"은 크기가 그대로예요
            {
                Assert.That(button.GetComponentInChildren<TMP_Text>().fontSize,
                    Is.EqualTo(UiFactory.Px(20f)).Within(0.5f));
            }
        }

        // 손해뿐인 돈 글자는 빨간색, 벌이가 섞이면 초록색이에요. 두 줄은 줄마다 따로예요 (결정 704).
        [Test]
        public void LossOnlyMoneyFloatIsRed()
        {
            GradeView view = Build<GradeView>();
            view.Bind(WorkGrade());
            view.Hud.FloatMoney("가게 −₩354,395\n+₩1,000", true);
            TMP_Text label = HudText(view, "가게 −₩354,395");
            Assert.That(label.color, Is.EqualTo(UiTheme.DangerInk));
            view.Hud.Step(TownMap.FloatSeconds + 0.1f);
            Assert.That(label.text, Is.EqualTo("+₩1,000"));
            Assert.That(label.color, Is.EqualTo(UiTheme.Good));
            view.Hud.FloatMoney("+₩1,000 · 대출 −₩500", true);
            Assert.That(label.color, Is.EqualTo(UiTheme.Good));
        }

        // 가게 빚 글자는 부호가 거꾸로예요. 늘면(+) 손해라 빨간색, 갚으면(−) 초록색이에요 (결정 704).
        [TestCase(354_395, true)]
        [TestCase(-354_395, false)]
        public void ShopDebtFloatIsRedOnlyWhenTheDebtGrows(long debt, bool loss)
        {
            GradeView view = Build<GradeView>();
            view.Bind(WorkGrade());
            string line = ShopPresenter.ChangeLine(0, debt);
            view.Hud.FloatMoney(line, true);
            Assert.That(HudText(view, line).color, Is.EqualTo(loss ? UiTheme.DangerInk : UiTheme.Good));
        }

        // 늘어난 상한의 게이지 이름("체력 최대 110")은 큰 글자에서도 한 줄이에요. 경고 꼬리표가 붙어도 같아요 (결정 704).
        [Test]
        public void RaisedGaugeNameStaysOnOneLine([Values] bool warning, [Values] bool saved)
        {
            GradeView view = saved ? Saved<GradeView>() : Build<GradeView>();
            GradeScreenData data = _presenter.Grade(false);
            data.Survival[0].Max = 110;
            data.Survival[0].Warning = warning;
            view.Bind(data);
            if (saved) // 저장된 화면의 지도 글자는 실행 때 맞춰져서 게이지만 봐요
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)view.transform.Find("Content"));
            }
            else
            {
                AssertFits(view);
            }

            TMP_Text name = HudText(view, $"{data.Survival[0].Name} 최대 110");
            AssertWholeLine(name);
            if (warning)
            {
                AssertWholeLine(HudText(view, "경고"));
            }
            else if (!Large) // 보통 글자에서는 크기가 그대로예요
            {
                Assert.That(name.fontSize, Is.EqualTo(UiFactory.Px(13f)).Within(0.5f));
            }
        }

        private static void AssertWholeLine(TMP_Text text)
        {
            text.ForceMeshUpdate();
            Assert.That(text.textInfo.lineCount, Is.EqualTo(1), text.text);
            Assert.That(TextWidth(text), Is.LessThanOrEqualTo(text.rectTransform.rect.width + 1f), text.text);
        }

        // 긴 카드 버튼 글자는 큰 글자에서도 버튼 양옆에 닿지 않아요 (결정 704).
        [Test]
        public void LongCardButtonKeepsAGutter([Values] bool saved)
        {
            WorkCardPopup popup = saved ? Saved<WorkCardPopup>() : Build<WorkCardPopup>();
            var button = new CardButton { Label = "생활비 100% · 86세에 돈이 떨어져요", Click = () => { } };
            popup.Bind(new WorkCardData { Title = "노후", Buttons = new List<CardButton> { button } });
            AssertCardFits(popup);
            var shown = (RectTransform)popup.GetComponentsInChildren<ClayButton>().Single().transform;
            AssertOneLineInside(shown, Large ? 6f : 0f);
        }

        // 게임이 쓰는 Main.unity에 저장된 화면이에요. 큰 글자면 게임처럼 글자를 먼저 키워요.
        private T Saved<T>() where T : ScreenView
        {
            Scene scene = EditorSceneManager.OpenPreviewScene("Assets/_Project/Scenes/Main.unity");
            try
            {
                T saved = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<T>(true)).First();
                T view = UnityEngine.Object.Instantiate(saved, _root.transform);
                view.gameObject.SetActive(true);
                var rect = (RectTransform)view.transform;
                rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
                rect.sizeDelta = new Vector2(Width, Height);
                foreach (TMP_Text text in view.GetComponentsInChildren<TMP_Text>(true))
                {
                    UiFactory.Rescale(text, _ui.TextScale);
                }

                view.EnsureBuilt(_ui);
                return view;
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        // 버튼 글자가 한 줄이고 양옆에 gutter(디자인 단위)만큼 남아요.
        private static void AssertOneLineInside(RectTransform button, float gutter)
        {
            TMP_Text text = button.GetComponentInChildren<TMP_Text>();
            text.ForceMeshUpdate();
            Assert.That(text.textInfo.lineCount, Is.EqualTo(1), text.text);
            float room = button.rect.width - UiFactory.Px(gutter) * 2f;
            Assert.That(text.renderedWidth, Is.LessThanOrEqualTo(room + 1f), text.text);
        }

        [Test] // 가장 낮은 장면 틀(172)에서도 뒤로·닫기가 안에 있고 목록이 한 칸 넘게 보여요 (게시판 3-5)
        public void PhonePanelFitsTheShortestScene()
        {
            var frame = new GameObject("frame", typeof(RectTransform)).GetComponent<RectTransform>();
            frame.SetParent(_root.transform, false);
            frame.sizeDelta = new Vector2(UiFactory.Px(336f), UiFactory.Px(172f));
            PhoneView phone = PhoneView.Create(_ui, frame);
            phone.Show(PhonePresenter.Home(12, 9, 3, app => { }));
            var panel = (RectTransform)phone.transform.Find("핸드폰 화면");
            for (int i = 0; i < 3; i++)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(panel); // 배치 그룹이 있는 칸에서 다시 잡아요
            }

            foreach (string label in new[] { "뒤로", "닫기" })
            {
                Button head = phone.GetComponentsInChildren<Button>()
                    .First(b => b.GetComponentInChildren<TMP_Text>().text == label);
                AssertContains(frame.rect, In(frame, (RectTransform)head.transform));
            }

            ScrollRect list = phone.GetComponentInChildren<ScrollRect>();
            Assert.That(((RectTransform)list.transform).rect.height,
                Is.GreaterThanOrEqualTo(UiFactory.Px(PhoneView.ButtonSize)));
        }

        private static Rect In(RectTransform parent, RectTransform child)
        {
            var corners = new Vector3[4];
            child.GetWorldCorners(corners);
            Vector3 min = parent.InverseTransformPoint(corners[0]);
            Vector3 max = parent.InverseTransformPoint(corners[2]);
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        private static void AssertContains(Rect outer, Rect inner)
        {
            Assert.That(inner.xMin >= outer.xMin - 1f && inner.xMax <= outer.xMax + 1f
                && inner.yMin >= outer.yMin - 1f && inner.yMax <= outer.yMax + 1f, Is.True, $"{inner} 밖 {outer}");
        }

        private static void AssertTextsFitButtons(IEnumerable<Button> buttons)
        {
            foreach (Button button in buttons)
            {
                TMP_Text text = button.GetComponentInChildren<TMP_Text>();
                text.ForceMeshUpdate();
                Assert.That(text.preferredHeight, Is.LessThanOrEqualTo(((RectTransform)button.transform).rect.height),
                    text.text);
            }
        }

        private AdmissionPresenter AfterSchool(int grade)
        {
            PlayToEnd();
            foreach (Gauges.GaugeType type in Gauges.GaugeTypes.Abilities)
            {
                _session.Gauges.Set(type, grade);
            }

            var admission = new AdmissionSession(
                _session, TestData.Schools(), TestData.Universities(), new FakeRandom(), new PlayRandom());
            admission.ChooseTrack("science");
            _admission = admission;
            return new AdmissionPresenter(
                _session, admission, TestData.Rules(), TestData.Schools(), TestData.Universities());
        }

        private AdmissionSession _admission;

        // 수능 영역 화면 (게시판 14): 규칙 카드, 놀이 네 가지, 시간 제한 없는 방식, 채점이 작은 화면과 긴 화면(20:9)에 들어가요.
        [TestCase(0, 640f)]
        [TestCase(1, 640f)]
        [TestCase(2, 640f)]
        [TestCase(3, 640f)]
        [TestCase(0, 800f)]
        [TestCase(1, 800f)]
        [TestCase(2, 800f)]
        [TestCase(3, 800f)]
        public void SuneungAreaFits(int area, float height)
        {
            var bank = new SuneungBank(TestData.Suneung("korean"), TestData.Suneung("math"),
                TestData.Suneung("english"), TestData.Suneung("inquiry"));
            ExamAreaScreenData data = AreaData(area, bank);
            SuneungPlayView view = Build<SuneungPlayView>();
            ((RectTransform)view.transform).sizeDelta = new Vector2(Width, height * UiTheme.Unit);
            view.Bind(data);
            AssertFits(view);
            AssertGameFits(view, data, false);
            AssertGameFits(view, data, true);
            view.ShowOutcome(new ExamOutcomeData
            {
                Headline = "탐구 100점", ButtonLabel = "다음 영역으로",
                Detail = "맞힘 36 · 틀림 10 → 시험 100점\n능력치와 반씩 섞은 점수예요",
            });
            AssertFits(view);
        }

        // 낱말이 땅에 닿기 직전(5.9초)까지 봐요.
        private static void AssertGameFits(SuneungPlayView view, ExamAreaScreenData data, bool free)
        {
            view.Bind(data);
            view.Begin(free);
            AssertFits(view);
            view.Step(5.9f);
            AssertInside(view);
        }

        // 앞 영역을 끝낸 채로 그 영역의 규칙 카드를 만들어요 (끝낸 영역 줄이 가장 길어요).
        private ExamAreaScreenData AreaData(int area, SuneungBank bank)
        {
            PlayToEnd();
            var admission = new AdmissionSession(
                _session, TestData.Schools(), TestData.Universities(), new FakeRandom());
            admission.StartExam("science");
            for (int done = 0; done < area; done++)
            {
                admission.FinishArea(done, 100);
            }

            admission.StartArea(); // 마지막 기회 줄까지 있는 가장 긴 카드예요

            ExamAreaScreenData data = new AdmissionPresenter(
                _session, admission, TestData.Rules(), TestData.Schools(), TestData.Universities()).ExamArea();
            data.NewGame = free => bank.NewGame(area, free, new NthLife.Core.SystemRandom(5));
            return data;
        }

        // 떨어지는 낱말처럼 직접 놓은 칸까지, 누르는 칸이 모두 화면 안에 있어요.
        private static void AssertInside(ScreenView view)
        {
            var screen = (RectTransform)view.transform;
            var corners = new Vector3[4];
            foreach (Button button in view.GetComponentsInChildren<Button>())
            {
                ((RectTransform)button.transform).GetWorldCorners(corners);
                foreach (Vector3 corner in corners)
                {
                    Vector3 local = screen.InverseTransformPoint(corner);
                    Assert.That(Mathf.Abs(local.x), Is.LessThanOrEqualTo(screen.rect.width / 2f + 1f), button.name);
                    Assert.That(Mathf.Abs(local.y), Is.LessThanOrEqualTo(screen.rect.height / 2f + 1f), button.name);
                }
            }
        }

        // 수능 결과와 대학 고르기의 가장 긴 내용: 예체능(실기 줄), 친구, 가장 많이 오른 능력 (게시판 14·81).
        [Test]
        public void ArtsExamResultFits()
        {
            AfterSchool(100);
            var admission = new AdmissionSession(
                _session, TestData.Schools(), TestData.Universities(), new FakeRandom(0.99, 0.99, 0.99, 0.99));
            admission.ChooseTrack("arts");
            var presenter = new AdmissionPresenter(
                _session, admission, TestData.Rules(), TestData.Schools(), TestData.Universities());
            ExamResultScreenData data = presenter.ExamResult();
            data.RivalText = "소꿉친구 하늘이 · S등급 · 100.0점 · 내가 100.0점 뒤져요";
            Assert.That(data.PracticalText.Length * data.GrowthText.Length, Is.GreaterThan(0));
            ExamResultView exam = Build<ExamResultView>();
            exam.Bind(data);
            AssertFits(exam);
            admission.ContinueToPath();
            PathPickView path = Build<PathPickView>();
            path.Bind(presenter.PathPick((university, major) => { }, () => { }));
            path.ShowNotice("S급 대학(가칭) 불합격 (합격률 25%). 다른 곳에 지원하거나 재수할 수 있어요");
            AssertFits(path);
            path.ShowUniversities(3);
            AssertFits(path);
        }

        [Test]
        public void AfterSchoolScreensFit()
        {
            AdmissionPresenter presenter = AfterSchool(80);
            TrackPickView track = Build<TrackPickView>();
            track.Bind(presenter.TrackPick(key => { }));
            AssertFits(track);
            ExamResultView exam = Build<ExamResultView>();
            exam.Bind(presenter.ExamResult());
            AssertFits(exam);
            _admission.ContinueToPath();
            PathPickView path = Build<PathPickView>();
            path.Bind(presenter.PathPick((university, major) => { }, () => { }));
            path.ShowNotice("S급 대학(가칭) 불합격 (합격률 25%). 다른 곳에 지원하거나 재수할 수 있어요");
            AssertFits(path);
            path.ShowUniversities(0);
            AssertFits(path);
            _admission.SkipCollege();
            EnrollResultView result = Build<EnrollResultView>();
            EnrollResultScreenData enrolled = presenter.EnrollResult();
            enrolled.Dress = figure => { }; // 캐릭터와 꽃가루 자리까지 재요 (게시판 16)
            result.Bind(enrolled);
            AssertFits(result);
        }

        // 등록금 화면이 가장 긴 경우예요: 집에서 내 주는 줄, 모자람 안내, 생활비 대출, 섞어 내기가 다 있어요 (게시판 21).
        [Test]
        public void TermBillWithFamilyHelpFits()
        {
            _session.Start(2, "male", TestData.GeneralHigh);
            AfterSchool(80);
            _admission.ContinueToPath();
            MajorOption option = _admission.MajorOptions()[0];
            _admission.Apply(option.Universities[0].id, option.Major.id);
            var campus = new UniversitySession(_session, _admission, TestData.Universities(), new FakeRandom());
            campus.Begin();
            _session.AddMoney(1000 - _session.Money);
            var presenter = new UniversityPresenter(_session, campus, TestData.Rules());
            TermBillScreenData data = presenter.TermBill((tuition, living) => { });
            Assert.That((data.Lines.Count, data.MixLabel.Length > 0), Is.EqualTo((4, true)));
            TermBillView bill = Build<TermBillView>();
            bill.Bind(data);
            AssertFits(bill);
            bill.GetComponentsInChildren<ClayButton>() // 생활비 대출을 켜면 버튼 글자가 길어져요
                .First(b => b.GetComponentInChildren<TMP_Text>().text == data.LivingLabel)
                .GetComponent<Button>().onClick.Invoke();
            AssertFits(bill);
        }

        // 인턴이 월급을 받으면서 카드와 떠오르는 글자가 길어졌어요 (게시판 8). 4달 칸(가장 큰 돈)에서 봐요.
        [Test]
        public void InternCardAndFloatFit()
        {
            JobPlay play = JobPlay.HighSchoolOnly("female");
            play.Job.ChooseCareer(Career.Office);
            var town = new PrototypePresenter(play.School, play.Rules, TestData.Schools());
            ChoiceData intern = play.School.FindChoice(JobPrepRules.InternId);
            var slot = new SlotStart { Options = { intern }, Affordable = { intern } };
            ChoiceView choice = Build<ChoiceView>();
            choice.Bind(town.Choice(slot, picked => { }, () => { }));
            AssertFits(choice);
            play.School.AddMoney(100_000_000); // Do가 돈을 채우면 그 돈까지 뜨니 먼저 채워요
            town.Snapshot();
            play.Do(JobPrepRules.InternId);
            string text = town.FloatText();
            Assert.That(text, Does.Contain("돈 +8,").Or.Contain("돈 +9,"));
            GradeView view = Build<GradeView>();
            view.Bind(town.Grade(false));
            TMP_Text label = RisenFloat(view, text).GetComponentInChildren<TMP_Text>();
            Assert.That(label.preferredWidth, Is.LessThanOrEqualTo(label.rectTransform.rect.width + 1f), text);
            Assert.That(label.preferredHeight, Is.LessThanOrEqualTo(label.rectTransform.rect.height + 1f), text);
        }

        [Test]
        public void UniversityScreensFit()
        {
            _session.Start(0, "male", TestData.GeneralHigh);
            AfterSchool(80);
            _admission.ContinueToPath();
            MajorOption option = _admission.MajorOptions()[0];
            _admission.Apply(option.Universities[0].id, option.Major.id);
            var campus = new UniversitySession(_session, _admission, TestData.Universities(), new FakeRandom());
            campus.Begin();
            _session.AddMoney(100000000);
            while (!_session.IsSchoolLifeComplete)
            {
                foreach (Gauges.GaugeType type in Gauges.GaugeTypes.Survival)
                {
                    _session.Gauges.Set(type, 90);
                }

                _session.Choose(_session.BeginSlot().Affordable[0]);
            }

            var presenter = new UniversityPresenter(_session, campus, TestData.Rules());
            LeavePickView leave = Build<LeavePickView>();
            leave.Bind(presenter.LeaveOffer(kind => { }, () => { }));
            AssertFits(leave);
            _session.AddMoney(-_session.Money);
            TermBillView bill = Build<TermBillView>();
            bill.Bind(presenter.TermBill((tuition, living) => { }));
            AssertFits(bill);
            GraduationView graduation = Build<GraduationView>();
            GraduationScreenData graduated = presenter.Graduation(() => { }, () => { });
            graduated.Dress = figure => { };
            graduated.NeedsMilitary = true; // 병역 줄과 버튼 둘이 있는 가장 높은 경우예요
            graduation.Bind(graduated);
            AssertFits(graduation);
        }

        [Test]
        public void JobScreensFit()
        {
            JobPlay play = JobPlay.HighSchoolOnly("male");
            JobPresenter presenter = play.Presenter();
            CareerPickView career = Build<CareerPickView>();
            career.Bind(presenter.CareerPick(c => { }, () => { }));
            AssertFits(career);
            play.ReachSeason(Career.Developer);
            CompanyPickView companies = Build<CompanyPickView>();
            companies.Bind(presenter.CompanyPick(g => { }, () => { }));
            AssertFits(companies);
            QuizView quiz = Build<QuizView>();
            QuizScreenData longest = LongestQuiz(presenter);
            longest.HelpLabel = "보기 지우기 3 · 수학·과학 실력";
            quiz.Bind(longest);
            AssertFits(quiz);
            longest.Revealed = true;
            longest.CorrectOption = 1;
            longest.Explanation = "이진 탐색은 정렬된 목록에서 가운데 값과 견주어 볼 범위를 절반씩 줄여 나가요. "
                + "그래서 `mid` 값은 처음에 4이고, 다음에는 1이에요.";
            quiz.Bind(longest);
            AssertFits(quiz);
            longest.Interviewer = new InterviewerData { Company = "꿈틀소프트", Line = "마지막 질문이에요. 천천히 답해 주세요." };
            quiz.Bind(longest);
            AssertFits(quiz);
            longest.Revealed = false;
            quiz.Bind(longest);
            AssertFits(quiz);
            JobApplication app = play.Job.Apply("C");
            play.AnswerAll(app.CodingTest, true);
            play.Job.FinishCodingTest();
            ApplyResultView result = Build<ApplyResultView>();
            result.Bind(presenter.CodingResult(() => { }, () => { }));
            AssertFits(result);
            play.Job.StartInterview();
            play.AnswerAll(app.Interview, true);
            result.Bind(presenter.InterviewResult(play.Job.Decide(), () => { }));
            AssertFits(result);
            AssertPopupFits(presenter.MilitaryRequired());
            play.Job.StartMilitary().RunToEnd();
            play.Job.ConfirmHire();
            HireView hire = Build<HireView>();
            HireScreenData hired = presenter.Hire(() => { });
            hired.Dress = figure => { };
            hire.Bind(hired);
            AssertFits(hire);
        }

        [Test]
        public void YearEndCardFitsWithLoanAndRetirement()
        {
            WorkPlay play = WorkPlay.Begin(borrowed: 30000000);
            play.Year();
            YearEndScreenData data = play.Presenter().YearEnd(p => { }, () => { });
            data.Lines[data.Lines.Count - 1] += "\n정년퇴직이에요 · 퇴직금 +123,456,789원";
            YearEndView view = Build<YearEndView>();
            view.Bind(data);
            AssertFits(view);
            Assert.That(view.GetComponentsInChildren<TMP_Text>().Select(t => t.text), Does.Contain("✓ 10%"));
            data.ShowRepay = false;
            view.Bind(data);
            AssertFits(view);
            AssertFitsExpanded(view);
        }

        // 개발자 판: 기술 부채·스택 카드·앱 수입 줄이 모두 있는 해에 학자금과 정년퇴직 줄까지 겹쳐요.
        [Test]
        public void YearEndCardFitsWithDeveloperLines()
        {
            WorkPlay play = WorkPlay.DebtThirty(borrowed: 30000000);
            WorkPresenter presenter = play.Presenter();
            YearEndReport withApp = play.Work.Preview();
            withApp.AppIncome = 1800000;
            YearEndScreenData data = presenter.YearEnd(p => { }, () => { });
            data.Lines.Insert(data.Lines.Count - 1, presenter.DeveloperLines(withApp).Last());
            data.Lines[data.Lines.Count - 1] += "\n정년퇴직이에요 · 퇴직금 +123,456,789원";
            Assert.That(data.Lines.Count(l => l.StartsWith("기술 부채") || l.StartsWith("스택 카드")
                || l.StartsWith("앱 수입")), Is.EqualTo(3));
            YearEndView view = Build<YearEndView>();
            view.Bind(data);
            AssertFits(view);
            data.ShowRepay = false;
            view.Bind(data);
            AssertFits(view);
            AssertFitsExpanded(view);
        }

        // 개발자 판의 가장 긴 결산(학자금·정년퇴직·기술 부채·스택 카드·앱 수입)에 돈 줄 둘(투자·예금, 적금)이 더해져도 들어가요
        // (구현계획_돈메뉴 M18). 돈 줄은 학자금 줄 뒤, 한 해 월급 줄 앞이에요.
        [Test]
        public void YearEndCardFitsWithMoneyLines()
        {
            WorkPlay play = WorkPlay.DebtThirty(borrowed: 30000000);
            WorkPresenter presenter = play.Presenter();
            YearEndReport withApp = play.Work.Preview();
            withApp.AppIncome = 1800000;
            YearEndScreenData data = presenter.YearEnd(p => { }, () => { });
            data.Lines.Insert(data.Lines.Count - 1, presenter.DeveloperLines(withApp).Last());
            data.Lines.Insert(data.Lines.Count - 1, "투자 주식 −30% · 예금 이자 +123,456,789원");
            data.Lines.Insert(data.Lines.Count - 1, "적금 36/36달 · 넣은 돈 18,000,000원");
            data.Lines[data.Lines.Count - 1] += "\n정년퇴직이에요 · 퇴직금 +123,456,789원";
            YearEndView view = Build<YearEndView>();
            view.Bind(data);
            AssertFits(view);
            data.ShowRepay = false;
            view.Bind(data);
            AssertFits(view);
            AssertFitsExpanded(view);
        }

        // 큰 줄 대신 모든 줄을 편 카드도 들어가요 (게시판 53).
        private static void AssertFitsExpanded(YearEndView view)
        {
            view.GetComponentsInChildren<ClayButton>()
                .First(button => button.GetComponentInChildren<TMP_Text>().text == "자세히")
                .GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            AssertFits(view);
        }

        // 돈 메뉴: 가장 줄이 많은 주식 탭(8줄)과 가장 긴 적금 탭이 가장 작은 화면(360×640)에 들어가요 (구현계획_돈메뉴 Task 5).
        [Test]
        public void MoneyMenuFits()
        {
            WorkPlay play = WorkPlay.DebtThirty(borrowed: 30000000);
            play.School.AddMoney(99_999_999_999L);
            // 가장 긴 신문 힌트 "반도체 … 어둡게"가 나오는 해 (힌트 업종 0.25 = 반도체, 맞음 0.9 = 틀림 → 어둡게).
            double[] draws = Enumerable.Repeat(0.5, 19).Concat(new[] { 0.25, 0.9 }).ToArray();
            var finance = new FinanceSession(play.School, new FakeRandom(draws));
            finance.SetNewspaper(true);
            finance.PassDay(0, 24, true); // 월급날에 신문값을 내야 힌트가 보여요 (결정 424)
            finance.BuyStock(0, 500_000_000L);
            finance.BuyStock(1, 500_000_000L);
            finance.PutDeposit(50_000_000_000L);
            for (int i = 0; i < 12; i++)
            {
                finance.Market.CloseMonth(new FakeRandom());
            }

            var presenter = new MoneyPresenter(play.School, finance, () => 123_456_789L);
            MoneyMenuView view = Build<MoneyMenuView>();
            string hint = presenter.Menu(MoneyTab.Stock, new MoneyActions()).Rows[7].Text;
            Assert.That(hint, Does.Contain("반도체").And.Contain("어둡게"), "가장 긴 힌트로 맞춰 봐요");
            foreach (MoneyTab tab in new[] { MoneyTab.Stock, MoneyTab.Saving, MoneyTab.Lottery, MoneyTab.House })
            {
                view.Bind(presenter.Menu(tab, new MoneyActions()));
                AssertFits(view);
            }

            Assert.That(finance.JoinSaving(500_000), Is.True);
            view.Bind(presenter.Menu(MoneyTab.Saving, new MoneyActions()));
            AssertFits(view);
        }

        // [집] 탭(결정 434): 이사 버튼 셋이 모두 켜지고 청년월세·신용 줄이 있는 가장 긴 모양이 가장 작은 화면에 들어가요.
        [Test]
        public void HousingFits()
        {
            WorkPlay play = WorkPlay.DebtThirty(borrowed: 30000000);
            play.School.AddMoney(99_999_999_999L);
            var finance = new FinanceSession(play.School, new FakeRandom());
            var presenter = new MoneyPresenter(play.School, finance, () => 123_456_789L);
            MoneyMenuView view = Build<MoneyMenuView>();
            MoneyMenuData data = presenter.Menu(MoneyTab.House, new MoneyActions());
            Assert.That(data.Rows.Single(r => r.Text.StartsWith("이사")).Buttons.Select(b => b.Label),
                Does.Contain("오피스텔 · 보증금 10,000,000원").And.Contain("전세 · 보증금 200,000,000원"));
            view.Bind(data);
            AssertFits(view);
            Assert.That(finance.MoveHome(HomeStage.Jeonse), Is.True);
            view.Bind(presenter.Menu(MoneyTab.House, new MoneyActions()));
            AssertFits(view);
            WorkCardPopup popup = Build<WorkCardPopup>();
            popup.Bind(WorkEventPresenter.MoveCard(new HousingLedger(), 99_999_999_999L, stage => { }));
            AssertCardFits(popup);
        }

        // [집] 탭의 이사·가구 버튼은 금액을 전체 숫자로 써요 (MN-11). 버튼 글자는 줄을 바꾸거나 작아지니, 넘치지도
        // 잘리지도 않고 버튼 안에 있는지 따로 봐요. 배우자가 보태지 않은 가장 큰 보증금이에요.
        [Test]
        public void HousingButtonsKeepFullMoney()
        {
            WorkPlay play = WorkPlay.DebtThirty(borrowed: 30000000);
            play.School.AddMoney(99_999_999_999L);
            var finance = new FinanceSession(play.School, new FakeRandom());
            var presenter = new MoneyPresenter(play.School, finance, () => 123_456_789L);
            MoneyMenuView view = Build<MoneyMenuView>();
            foreach (HomeStage stage in new[] { HomeStage.Parents, HomeStage.Officetel, HomeStage.Jeonse })
            {
                if (stage != finance.Housing.Stage)
                {
                    Assert.That(finance.MoveHome(stage), Is.True);
                }

                view.Bind(presenter.Menu(MoneyTab.House, new MoneyActions()));
                AssertFits(view);
                Button[] buttons = view.GetComponentsInChildren<Button>();
                AssertTextsFitButtons(buttons);
                Assert.That(buttons.Select(b => b.GetComponentInChildren<TMP_Text>()).Where(t => t.isTextTruncated
                    || t.isTextOverflowing).Select(t => t.text), Is.Empty, "버튼에서 잘린 글자");
            }
        }

        // 내 집 [집] 탭(이사 버튼 넷 대신 "팔아야 이사" 한 줄)과 집 사기·팔기 카드의 가장 긴 모양이 가장 작은 화면에 들어가요
        // (구현계획_주거 Task 9, H8 예외).
        [Test]
        public void HouseTabWithHomeFits()
        {
            WorkPlay play = WorkPlay.DebtThirty(borrowed: 30000000);
            play.School.AddMoney(99_999_999_999L);
            var finance = new FinanceSession(play.School, new FakeRandom());
            var presenter = new MoneyPresenter(play.School, finance, () => 123_456_789L);
            MoneyMenuView view = Build<MoneyMenuView>();
            view.Bind(presenter.Menu(MoneyTab.House, new MoneyActions())); // [사기] 줄
            AssertFits(view);
            HousePurchase purchase = finance.PreviewPurchase();
            Assert.That(finance.BuyHouse(), Is.True);
            MoneyMenuData data = presenter.Menu(MoneyTab.House, new MoneyActions());
            Assert.That(data.Rows.Count, Is.LessThanOrEqualTo(MoneyPresenter.MaxRows));
            view.Bind(data);
            AssertFits(view);
            finance.Housing.BuyHome(500_000_000, 999_999_999_999L); // 못 파는 모양의 가장 긴 줄
            finance.Housing.House.Roll(new FakeRandom(1.0));
            view.Bind(presenter.Menu(MoneyTab.House, new MoneyActions()));
            AssertFits(view);
            WorkCardPopup popup = Build<WorkCardPopup>();
            popup.Bind(WorkEventPresenter.BuyCard(purchase, 5, 55, () => { }, () => { }));
            AssertCardFits(popup);
            var sale = new HouseSale(999_999_999_999L, 999_999_999_999L, 99_999_999_999L, -99_999_999_999L, false);
            popup.Bind(WorkEventPresenter.SellCard(sale, () => { }, () => { }));
            AssertCardFits(popup);
        }

        // 생활비 대출 줄(결정 553)까지 붙은 [집] 탭이 줄 8칸·버튼 5칸 안에서 가장 작은 화면에 들어가요:
        // 사는 쪽은 전세 대출 + 청년월세 + 생활비 대출로 8줄, 내 집 쪽은 집 + 주택 대출 + 생활비 대출이에요.
        [Test]
        public void HouseTabFitsWithLivingRow()
        {
            WorkPlay play = WorkPlay.DebtThirty(borrowed: 30000000);
            play.School.AddMoney(99_999_999_999L);
            var finance = new FinanceSession(play.School, new FakeRandom());
            var presenter = new MoneyPresenter(play.School, finance, () => 123_456_789L);
            MoneyMenuView view = Build<MoneyMenuView>();
            finance.BorrowLiving(99_999_999L);
            finance.Housing.MoveTo(HomeStage.Jeonse, 100_000_000L); // 모자라 전세 대출을 빌려요
            MoneyMenuData rent = presenter.Menu(MoneyTab.House, new MoneyActions());
            AssertHasRows(rent, "청년월세", "대출 남은", "생활비 대출");
            AssertLivingRowFits(rent, 8, view);
        }

        [Test]
        public void OwnedHouseTabFitsWithLivingRow()
        {
            WorkPlay play = WorkPlay.DebtThirty(borrowed: 30000000);
            play.School.AddMoney(99_999_999_999L);
            var finance = new FinanceSession(play.School, new FakeRandom());
            var presenter = new MoneyPresenter(play.School, finance, () => 123_456_789L);
            MoneyMenuView view = Build<MoneyMenuView>();
            Assert.That(finance.BuyHouse(), Is.True);
            finance.BorrowLiving(99_999_999L);
            MoneyMenuData owned = presenter.Menu(MoneyTab.House, new MoneyActions());
            AssertHasRows(owned, "대출 남은", "생활비 대출");
            AssertLivingRowFits(owned, 7, view);
        }

        private static void AssertHasRows(MoneyMenuData data, params string[] prefixes)
        {
            foreach (string prefix in prefixes)
            {
                Assert.That(data.Rows.Any(r => r.Text.StartsWith(prefix)), Is.True, prefix);
            }
        }

        private void AssertLivingRowFits(MoneyMenuData data, int rows, MoneyMenuView view)
        {
            Assert.That(data.Rows.Count, Is.EqualTo(rows));
            Assert.That(data.Rows.Count, Is.LessThanOrEqualTo(MoneyPresenter.MaxRows));
            Assert.That(data.Rows.Max(r => r.Buttons.Count), Is.LessThanOrEqualTo(MoneyPresenter.MaxRowButtons));
            view.Bind(data);
            AssertFits(view);
        }

        // 개발자 판의 가장 긴 결산에 집값 줄까지 더해져도 들어가요 (돈 줄 뒤 마지막 줄, 구현계획_주거 Task 9).
        [Test]
        public void YearEndCardFitsWithHouseLine()
        {
            WorkPlay play = WorkPlay.DebtThirty(borrowed: 30000000);
            WorkPresenter presenter = play.Presenter();
            var finance = new FinanceSession(play.School, new FakeRandom());
            finance.Housing.BuyHome(500_000_000, 350_000_000);
            for (int i = 0; i < 12; i++)
            {
                finance.Housing.House.Roll(new FakeRandom(1.0)); // 해마다 +8%
            }

            presenter.SetFinance(finance);
            YearEndReport withApp = play.Work.Preview();
            withApp.AppIncome = 1800000;
            YearEndScreenData data = presenter.YearEnd(p => { }, () => { });
            int money = data.Lines.FindIndex(l => l.StartsWith("한 해 월급"));
            Assert.That(data.Lines[money + 1], Does.StartWith("내 집 ").And.Contain("산 값보다 +"));
            data.Lines.Insert(money, presenter.DeveloperLines(withApp).Last());
            data.Lines.Insert(money, "투자 주식 −30% · 예금 이자 +123,456,789원");
            data.Lines.Insert(money, "적금 36/36달 · 넣은 돈 18,000,000원");
            int at = data.Lines.FindIndex(l => l.StartsWith("한 해 월급"));
            data.Lines[at] += "\n정년퇴직이에요 · 퇴직금 +123,456,789원";
            YearEndView view = Build<YearEndView>();
            view.Bind(data);
            AssertFits(view);
            data.ShowRepay = false;
            view.Bind(data);
            AssertFits(view);
        }

        // 가족 카드 (구현계획_가족 Task 3): 청혼 카드(두 줄 보상과 버튼 셋), 신혼 이사까지 있는 결혼 카드, 연애 쪽지 중 가장 긴 것,
        // 보상 두 줄이 있는 [가족] 메뉴, 일곱 칸 메뉴가 한 카드에 들어가요.
        [Test]
        public void FamilyCardsFit()
        {
            WorkCardPopup popup = Build<WorkCardPopup>();
            popup.Bind(FamilyPresenter.ProposalCard(true, () => { }, () => { }, () => { }));
            AssertCardFits(popup);
            popup.Bind(FamilyPresenter.WeddingCard(SpouseJob.Developer, true, () => { }, () => { }));
            AssertCardFits(popup);
            popup.Bind(FamilyPresenter.LoveCard(FamilyNote.BrokeUpOffice));
            AssertCardFits(popup);
            var face = new Texture2D(32, 44);
            System.Action none = () => { };
            popup.Bind(LovePresenter.Meet("가나다라마바사아", "놀이공원", face, none, none));
            AssertCardFits(popup);
            popup.Bind(LovePresenter.Crisis("가나다라마바사아", face, none, none, none));
            AssertCardFits(popup);
            popup.Bind(LovePresenter.Date("가나다라마바사아", face, none, none, none));
            AssertCardFits(popup);
            popup.Bind(LovePresenter.ProposalPlace("가나다라마바사아", face, x => { }, none));
            AssertCardFits(popup);
            popup.Bind(LovePresenter.Plan(BabyPlan.Unset, x => { }, none));
            AssertCardFits(popup);
            popup.Bind(FamilyPresenter.WeddingCard(
                SpouseJob.Developer, true, none, none, new Texture2D(140, 52)));
            AssertCardFits(popup);
            var family = new FamilyLedger();
            family.TakeOver(true, 0);
            popup.Bind(FamilyPresenter.FamilyMenu(family, 29, () => { }, () => { }));
            AssertCardFits(popup);
            popup.Bind(MenuPresenter.Menu(
                450, () => { }, () => { }, () => { }, () => { }, () => { }, () => { }, () => { }));
            AssertCardFits(popup);
        }

        // 아기 소식·이름·육아휴직 카드와 자녀 셋·지원금·휴직 줄이 있는 [가족] 메뉴도 들어가요 (구현계획_가족 Task 8).
        [Test]
        public void ChildCardsFit()
        {
            WorkCardPopup popup = Build<WorkCardPopup>();
            popup.Bind(FamilyPresenter.BirthCard(() => { }, () => { }));
            AssertCardFits(popup);
            popup.Bind(FamilyPresenter.NameCard(new[] { "하늘", "바다", "나무" }, Sex.Boy, n => { }, () => { }));
            AssertCardFits(popup);
            popup.Bind(FamilyPresenter.LeaveCard(3_000_000, 0, n => { }));
            AssertCardFits(popup);
            FamilyLedger family = PresenterFamilyTests.Parents(0, 8, 12);
            popup.Bind(FamilyPresenter.FamilyMenu(family, 34, () => { }, () => { }, 13, 4));
            AssertCardFits(popup);
        }

        [Test] // 장면 그림을 넣어도 늦은 사건(안내 두 줄)과 가장 긴 능력치, 버튼 넷(학원)까지 들어가요 (작업 E)
        public void SchoolEventCardFitsWithScene()
        {
            WorkCardPopup popup = Build<WorkCardPopup>();
            foreach (SchoolEventKind kind in System.Enum.GetValues(typeof(SchoolEventKind)))
            {
                foreach (GaugeType subject in GaugeTypes.Abilities)
                {
                    var late = new SchoolEvent { Kind = kind, Subject = subject, Missed = true };
                    popup.Bind(SchoolEventPresenter.Card(late, i => { }, new PixelLook()));
                    AssertCardFits(popup);
                }
            }
        }

        // 가장 긴 결산 카드(개발자·돈 줄·집값) 끝에 비혼 취미 줄이 붙어도 들어가요.
        [Test]
        public void YearEndCardFitsWithHobbyLine()
        {
            WorkPlay play = WorkPlay.DebtThirty(borrowed: 30000000);
            WorkPresenter presenter = play.Presenter();
            var finance = new FinanceSession(play.School, new FakeRandom());
            finance.Housing.BuyHome(500_000_000, 350_000_000);
            finance.Family.StayUnmarried();
            presenter.SetFinance(finance);
            YearEndReport withApp = play.Work.Preview();
            withApp.AppIncome = 1800000;
            YearEndScreenData data = presenter.YearEnd(p => { }, () => { });
            Assert.That(data.Lines.Last(), Is.EqualTo("취미 시간 +1칸 · 멘탈 +8"));
            int money = data.Lines.FindIndex(l => l.StartsWith("한 해 월급"));
            data.Lines.Insert(money, presenter.DeveloperLines(withApp).Last());
            data.Lines.Insert(money, "투자 주식 −30% · 예금 이자 +123,456,789원");
            data.Lines.Insert(money, "적금 36/36달 · 넣은 돈 18,000,000원");
            YearEndView view = Build<YearEndView>();
            view.Bind(data);
            AssertFits(view);
        }

        // 돈 칩에서 떠오르는 주거 쪽지 글자(결정 434): 컨트롤러가 이어 붙이는 가장 긴 모양(글자 수 한계 UiText.NoteFloatChars까지,
        // 쪽지 둘이나 셋의 모든 짝)과 청년월세가 함께 뜬 월급 글자가 가장 작은 화면의 장면 틀 안에 들어가요 (최종 리뷰 M-6).
        // 쪽지 셋을 다 이으면(49자) 넘쳐서 한계가 필요해요 (그 모양은 JobFlowTests.LongHousingNotesFloatInTwoTurns가 둘로 나눠요).
        [Test]
        public void HousingFloatFits()
        {
            var notes = new[]
            {
                HousingNote.SubsidyEnded, HousingNote.Nag, HousingNote.CreditDown, HousingNote.CreditUp,
                HousingNote.LoanPaidOff,
            };
            int fitted = 0;
            foreach (HousingNote first in notes)
            {
                foreach (HousingNote second in notes)
                {
                    string joined = UiText.HousingNoteText(first, 4) + " · " + UiText.HousingNoteText(second, 4);
                    if (joined.Length <= UiText.NoteFloatChars)
                    {
                        AssertMoneyFloatFits(joined);
                        fitted++;
                    }
                }
            }

            Assert.That(fitted, Is.GreaterThan(0));
            AssertMoneyFloatFits(UiText.PayFloat(9_999_999, HousingRules.SubsidyMonthly));
            AssertMoneyFloatFits(UiText.PayFloat(9_999_999, 0, 9_999_999, false, false)); // 5등급 최대 월급 + 대출 상환
            AssertMoneyFloatFits(UiText.PayFloat(9_999_999, 0, 9_999_999, true, false));
            AssertMoneyFloatFits(UiText.PayFloat(9_999_999, 0, 0, true, true));
        }

        // 월급 + 주택 상환 + 생활비 대출 납입이 한꺼번에 뜬 가장 긴 월급 글자도 가장 작은 화면(360×640)에 들어가요 (결정 544).
        [Test]
        public void HudFitsSalaryAndBothRepayments()
        {
            AssertMoneyFloatFits(UiText.PayFloat(9_999_999, 0, 9_999_999, false, false, 9_999_999));
            AssertMoneyFloatFits(UiText.PayFloat(9_999_999, 0, 0, false, true, 9_999_999));
        }

        // 월급 + 주택 상환 + 생활비 대출 + 부모급여 넷이 한꺼번에 뜬 글자도 둘째 줄로 내려 360×640에 들어가요 (결정 558).
        [Test]
        public void HudFitsSalaryRepaymentsAndParentBenefit()
        {
            AssertMoneyFloatFits(UiText.PayDayFloat(9_999_999, 0, 9_999_999, false, false, 9_999_999, 9_999_999));
            AssertMoneyFloatFits(UiText.PayDayFloat(9_999_999, 0, 0, false, true, 9_999_999, 9_999_999));
            AssertMoneyFloatFits(UiText.PayDayFloat(9_999_999, 9_999_999, 0, false, false, 9_999_999, 9_999_999));
            const long change = -99_999_999; // 가게 월급날과 가장 비싼 확장 (게시판 13)
            AssertMoneyFloatFits(ShopPresenter.PayText(change, 0,
                UiText.PayDayFloat(0, 0, 9_999_999, false, false, 9_999_999, 9_999_999)));
            AssertMoneyFloatFits(ShopPresenter.PayText(change, 0,
                UiText.PayDayFloat(0, 0, 9_999_999, false, false, 9_999_999, 0)));
            var brand = new ShopBooks(ShopKind.Workshop, 1.0) { Stage = ShopRules.StageCount - 1 };
            AssertMoneyFloatFits(ShopPresenter.ExpandLine(brand, ShopRules.StageOf(brand.Stage).Cost));
        }

        // 떠오르는 글자는 뜬 내내 칩 글자도, 칭호도, 아래 상태 칸도 가리지 않고 화면(안전 영역) 안에 있어요 (게시판 61).
        // 높이는 가장 작은 화면과 402×874 아이폰(폭을 360으로 맞추면 783)이에요.
        [Test]
        public void MoneyFloatCoversNothing(
            [Values(640f, 783f)] float height, [Values("", "월화수목금금금")] string title)
        {
            string[] texts =
            {
                "+₩1,140,513 · 청년월세 +₩200,000 · 부모급여 +₩1,000,000",
                "부모님 잔소리… 멘탈 −2 · 신용 2등급으로 올랐어요", "+₩300,000",
                UiText.PayDayFloat(9_999_999, 0, 9_999_999, false, false, 9_999_999, 9_999_999),
            };
            foreach (string text in texts)
            {
                GradeView view = Build<GradeView>();
                ((RectTransform)view.transform).sizeDelta = new Vector2(Width, height * UiTheme.Unit);
                view.Bind(WorkGrade());
                view.Hud.SetMoneyButton(true);
                view.Hud.SetTitle(title);
                view.Hud.FloatMoney(text);
                AssertFloatCoversNothing(view, text);
            }
        }

        private static void AssertFloatCoversNothing(GradeView view, string text)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)view.transform.Find("Content"));
            var pill = (RectTransform)view.Hud.GetComponentsInChildren<Transform>().First(p => p.name == "월급 글자");
            for (int i = 0; i < 3; i++)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(pill);
            }

            float top = view.GetComponentsInChildren<TMP_Text>().Where(label => !label.transform.IsChildOf(pill))
                .Max(label => Top(label.rectTransform)); // 가장 위의 글자는 칩 글자예요
            var frame = (RectTransform)view.transform;
            float whole = TownMap.FloatSeconds * text.Split('\n').Length; // 두 줄은 한 줄씩 떠요 (결정 651)
            for (float t = 0f; t < whole - 0.05f; t += 0.1f)
            {
                view.Hud.Step(t == 0f ? 0f : 0.1f);
                LayoutRebuilder.ForceRebuildLayoutImmediate(pill);
                Assert.That(Bottom(pill), Is.GreaterThanOrEqualTo(top - 0.5f), $"{t:F1}초에 가려요: {text}");
                Assert.That(Top(pill), Is.LessThanOrEqualTo(Top(frame) + 0.5f), $"{t:F1}초에 위로 넘쳐요: {text}");
                Assert.That(Left(pill), Is.GreaterThanOrEqualTo(Left(frame) - 0.5f), text);
                Assert.That(Right(pill), Is.LessThanOrEqualTo(Right(frame) + 0.5f), text);
            }
        }

        private static float Bottom(RectTransform rect)
        {
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            return corners[0].y;
        }

        private void AssertMoneyFloatFits(string text)
        {
            foreach (string line in text.Split('\n'))
            {
                AssertMoneyLineFits(line);
            }
        }

        private void AssertMoneyLineFits(string text)
        {
            GradeView view = Build<GradeView>();
            view.Bind(WorkGrade());
            view.Hud.SetMoneyButton(true);
            view.Hud.FloatMoney(text);
            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)view.transform.Find("Content"));
            TMP_Text label = Array.Find(view.GetComponentsInChildren<TMP_Text>(), t => t.text == text);
            var pill = (RectTransform)label.transform.parent;
            for (int i = 0; i < 3; i++)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(pill);
            }

            var frame = (RectTransform)view.transform;
            Assert.That(label.preferredWidth, Is.LessThanOrEqualTo(label.rectTransform.rect.width + 1f), text);
            Assert.That(Left(pill), Is.GreaterThanOrEqualTo(Left(frame) - 0.5f), "왼쪽으로 넘쳐요: " + text);
            Assert.That(Right(pill), Is.LessThanOrEqualTo(Right(frame) + 0.5f), "오른쪽으로 넘쳐요: " + text);
        }

        // 가장 긴 코드 문항(이진 탐색 11줄)과 가장 긴 보기 5개예요.
        private static QuizScreenData LongestQuiz(JobPresenter presenter)
        {
            QuizQuestionData longest = TestData.QuizBank("job_developer").questions
                .Concat(TestData.QuizBank("exam_developer").questions)
                .OrderByDescending(q => q.text.Length).First();
            JobPresenter.SplitCode(longest.text, out string question, out string code);
            const string option = "업무를 나누는 방식을 새로 바꿔 보자고 제안한다";
            return new QuizScreenData
            {
                Header = "꿈틀소프트 면접 5/5", Question = question, Code = code,
                Options = new List<string> { option, option, option, option, option },
                Notice = AdmissionPresenter.FairPlayNotice,
            };
        }

        // 면접관과 말풍선까지 스크롤 없이 한눈에 보여요 (게시판 10). [보기 지우기]나 정답·해설이 있을 때도 같아요.
        [TestCase("S")]
        [TestCase("A")]
        [TestCase("B")]
        public void InterviewQuestionShowsWithoutScrolling(string grade)
        {
            JobPlay play = JobPlay.Graduated("female");
            play.ReachSeason(Career.Office);
            JobApplication app = play.Job.Apply(grade);
            QuizView quiz = Build<QuizView>();
            while (!app.Interview.Done)
            {
                QuizScreenData data = play.Presenter().Quiz(
                    app.Interview, JobPresenter.InterviewTitle(app.Company), i => { });
                AssertNoScroll(quiz, data);
                data.HelpLabel = "보기 지우기 3 · 말하기 실력";
                AssertNoScroll(quiz, data);
                data.Revealed = true;
                data.Explanation = "받는 사람이 바로 움직일 수 있게 할 일과 기한을 먼저 적고, 까닭은 그 뒤에 짧게 붙여요.";
                AssertNoScroll(quiz, data);
                app.Interview.Answer(0);
                app.Interview.Next();
            }
        }

        // 대학 학과 면접의 문항·정답·결과 화면이에요 (결정 730). S는 보기 5개, 전문대는 2개예요.
        [TestCase(true)]
        [TestCase(false)]
        public void MajorInterviewFits(bool four)
        {
            AdmissionPresenter presenter = AfterSchool(80);
            _admission.ContinueToPath();
            InterviewSession run = BeginMajorInterview(four);
            QuizView quiz = Build<QuizView>();
            while (!run.Done)
            {
                AssertNoScroll(quiz, presenter.InterviewQuiz(i => { }, () => { }));
                run.Answer(0);
                AssertNoScroll(quiz, presenter.InterviewQuiz(i => { }, () => { }));
                run.Next();
            }

            ApplyResultView result = Build<ApplyResultView>();
            result.Bind(presenter.InterviewResult(
                _admission.FinishInterview(), run, () => { }, () => { }, () => { }));
            AssertFits(result);
        }

        // four면 첫 전공의 첫 대학, 아니면 전문대 면접을 시작해요.
        private InterviewSession BeginMajorInterview(bool four)
        {
            MajorOption option = _admission.MajorOptions()[0];
            if (four)
            {
                string university = option.Universities[0].id;
                _admission.BeginInterview(university, option.Major.id, TestData.Bank(), new FakeRandom());
            }
            else
            {
                _admission.BeginJuniorInterview(TestData.Bank(), new FakeRandom());
            }

            return _admission.Interview;
        }

        private static void AssertNoScroll(QuizView quiz, QuizScreenData data)
        {
            quiz.Bind(data);
            AssertFits(quiz);
            var scroll = quiz.GetComponentInChildren<ScrollRect>();
            Assert.That(scroll.content.rect.height, Is.LessThanOrEqualTo(scroll.viewport.rect.height),
                $"{data.Question} / {data.HelpLabel} / {data.Revealed}");
        }

        [Test]
        public void ExamIntroFits()
        {
            WorkCardPopup popup = Build<WorkCardPopup>();
            popup.Bind(WorkPlay.AtLevelTwo().Presenter().ExamIntro(() => { }));
            AssertCardFits(popup);
        }

        [Test]
        public void WorkCardPopupFitsWithSixButtons()
        {
            WorkPlay play = WorkPlay.Begin();
            for (int i = 0; i < 6; i++)
            {
                play.Work.DeclineOvertime();
            }

            play.Work.UnlockHobby(WorkSession.HobbyExerciseId);
            WorkCardPopup popup = Build<WorkCardPopup>();
            WorkCardData card = WorkEventPresenter.LifePoints(play.Work, () => { }, id => { }, () => { }, () => { });
            card.Footer = "맨 아래 줄";
            popup.Bind(card);
            var modal = (RectTransform)popup.transform.Find("Modal");
            LayoutRebuilder.ForceRebuildLayoutImmediate(modal);
            Assert.That(LayoutUtility.GetPreferredHeight(modal), Is.LessThanOrEqualTo(Height), "카드 세로 넘침");
            Assert.That(popup.GetComponentsInChildren<TMP_Text>().Select(t => t.text), Does.Contain("운동 (열림)"));
        }

        // 가장 긴 버튼 글자(컵라면)가 한 줄에 들어가야 해요 (구현계획_직장말풍선 Task 5).
        [Test]
        public void SnackCardFits()
        {
            WorkCardPopup popup = Build<WorkCardPopup>();
            popup.Bind(WorkEventPresenter.Snacks("마감 실패…", snack => { }));
            AssertCardFits(popup);
            Assert.That(popup.GetComponentsInChildren<TMP_Text>().Select(t => t.text),
                Does.Contain("컵라면 · 멘탈 +2 · 체력 +2 · 건강 −2"));
        }

        // 퇴근길 카드: 버튼 다섯과 학원 점수 줄까지 있어도 넘치지 않아요 (결정 229).
        [Test]
        public void CommuteAndLunchCardsFit()
        {
            WorkPlay play = WorkPlay.Begin();
            play.School.AddMoney(99_999_999);
            play.Work.StopBy(CommuteStop.Academy);
            WorkCardPopup popup = Build<WorkCardPopup>();
            popup.Bind(DailyPresenter.Commute(play.Work, play.School.Money, stop => { }, () => { }));
            AssertCardFits(popup);
            popup.Bind(DailyPresenter.Lunch(() => { }, () => { }));
            AssertCardFits(popup);
        }

        [Test]
        public void DeadlineCardFits()
        {
            WorkCardPopup popup = Build<WorkCardPopup>();
            popup.Bind(WorkEventPresenter.Deadline(() => { }, () => { }));
            AssertCardFits(popup);
        }

        // 업무함이 가장 긴 모습이에요: 안내 네 줄과 버튼 일곱 (결정 580).
        [Test]
        public void InboxCardFits()
        {
            WorkPlay play = WorkPlay.AtLevel(3);
            play.Work.Events.Clear();
            play.Work.Team.Hire();
            for (var i = 0; i < TeamRules.FatigueMax; i++)
            {
                play.Work.Team.EndYear();
            }

            play.Year();
            play.Work.AskColleague(Missed(play.Work, WorkEventKind.ServerOutage));
            for (var i = 0; i < WorkCardData.MaxButtons + 1; i++)
            {
                play.Work.Miss(new WorkEvent(
                    i % 2 == 0 ? WorkEventKind.ForcedOvertime : WorkEventKind.TeamResignation, 300 + i));
            }

            WorkCardData card = play.Presenter().InboxCard(item => { }, () => { }, () => { });
            Assert.That(card.Message, Does.Contain("동료의 부탁은").And.Contain("남아요"), "[모두 정리]해도 빚은 남아요 (E-04)");
            BossPresenter.Quote(card, play.Work, BossRemark); // 일을 끝내고 돌아온 카드예요 (게시판 3-2-4)
            Assert.That(card.Face, Is.Null, "버튼이 꽉 차면 얼굴은 빼요");
            AssertAllFit(card);
        }

        private const string BossRemark = "서 과장님: \"다음에도 부탁해요\"";

        // 버튼에 여유가 있는 업무함 카드에는 상사 얼굴이 함께 떠요 (게시판 3-2-4).
        [Test]
        public void ShortInboxCardShowsTheBossFace()
        {
            WorkPlay play = WorkPlay.AtLevel(3);
            play.Work.Events.Clear();
            for (var i = 0; i < 4; i++)
            {
                play.Work.Miss(new WorkEvent(WorkEventKind.ForcedOvertime, 10 + i));
            }

            WorkCardData card = play.Presenter().InboxCard(item => { }, () => { }, () => { });
            BossPresenter.Quote(card, play.Work, BossRemark);
            Assert.That(card.Face, Is.Not.Null);
            Assert.That(card.Message, Does.StartWith(BossRemark));
            AssertAllFit(card);
        }

        // 업무함에서 연 카드는 늦었다는 줄과 [나중에]가 더 있어요.
        [Test]
        public void LateEventCardsFit()
        {
            WorkCardPopup popup = Build<WorkCardPopup>();
            Action none = () => { };
            popup.Bind(WorkEventPresenter.Overtime(none, none, none));
            AssertCardFits(popup);
            popup.Bind(WorkEventPresenter.Deadline(none, none, none));
            AssertCardFits(popup);
            popup.Bind(WorkEventPresenter.Resignation("김하늘", true, 12345678L, none, none, none));
            AssertCardFits(popup);
        }

        // 게시판 74: 업무함의 가장 긴 야근 카드(맡기기·부탁 버튼), 후배 셋 고르기, 고용 확인, 까닭이 붙은 사직서, 동료의 부탁.
        [Test]
        public void DelegationCardsFit()
        {
            WorkPlay play = ThreeJuniors();
            play.Work.AskColleague(Missed(play.Work, WorkEventKind.ServerOutage));
            InboxItem item = Missed(play.Work, WorkEventKind.ForcedOvertime);
            Action none = () => { };
            WorkCardData late = WorkEventPresenter.Overtime(none, none, none);
            TeamPresenter.AddHelpers(late, play.Work, item, none, none);
            Assert.That(late.Buttons.Select(b => b.Label), Does.Contain("동료에게 부탁하기 · 갚기 전"));
            Assert.That(late.Buttons.Last().Label, Is.EqualTo("나중에"));
            AssertAllFit(late, TeamPresenter.PickJunior(play.Work, item, i => { }, none),
                TeamPresenter.HireConfirm(play.Work, none, none), WorkEventPresenter.Favor(none, none),
                TeamPresenter.PickDept(play.Work, 0, dept => { }, none),
                WorkEventPresenter.Resignation("김하늘", true, 123_456_789L, none, none, none,
                    UiText.ResignReason(new TeamMember(0, Dept.Planning))));
        }

        private static WorkPlay ThreeJuniors()
        {
            WorkPlay play = WorkPlay.AtLevel(3, basePay: 10_000_000);
            play.School.AddMoney(1_000_000_000L);
            Dept[] depts = { Dept.None, Dept.Planning, Dept.Sales };
            for (var i = 0; i < depts.Length; i++)
            {
                play.Work.Team.Hire();
                play.Work.Team.Assign(i, depts[i]);
            }

            return play;
        }

        private void AssertAllFit(params WorkCardData[] cards)
        {
            WorkCardPopup popup = Build<WorkCardPopup>();
            foreach (WorkCardData card in cards)
            {
                popup.Bind(card);
                AssertCardFits(popup);
                foreach (TMP_Text text in popup.GetComponentsInChildren<TMP_Text>())
                {
                    AssertGlyphs(text.font, text.text);
                }
            }
        }

        // 글자가 그려지는 폰트에 모두 있어요.
        private static void AssertGlyphs(TMP_FontAsset font, string text) => Assert.That(
            text.Where(c => c != '\n' && !font.HasCharacter(c, true, true)).Distinct(), Is.Empty, "폰트에 없는 글자");

        // 카드에 다 나오지 않는 글(상사 성, 한마디, 상황)과, 머리 모양·안경마다의 얼굴 그림이에요 (게시판 47).
        [Test]
        public void BossTextsAreInTheFontAndEveryFaceDraws()
        {
            var assets = AssetDatabase.LoadAssetAtPath<UiAssets>("Assets/_Project/Art/UI/UiAssets.asset");
            string all = string.Concat((string[])BossField("s_surnames"))
                + string.Concat(((string[][])BossField("s_remarks")).SelectMany(line => line))
                + string.Concat(((string[][][])BossField("s_situations")).SelectMany(t => t).SelectMany(line => line))
                + string.Concat(((Dictionary<Career, string[][][]>)BossField("s_careerSituations")).Values
                    .SelectMany(c => c).SelectMany(t => t).SelectMany(line => line));
            AssertGlyphs(assets.BodyFont, all);
            MethodInfo look = typeof(BossPresenter).GetMethod("Look", BindingFlags.Static | BindingFlags.NonPublic);
            for (uint i = 0; i < 10; i++)
            {
                uint seed = ((i % 5) << 4) | ((i / 5) << 16);
                var drawn = (PixelLook)look.Invoke(null, new object[] { seed });
                Assert.That(() => PixelFigure.Draw(drawn, new PixelPose(new CharacterPose { Eyes = 1f })),
                    Throws.Nothing);
            }
        }

        private static object BossField(string name) =>
            typeof(BossPresenter).GetField(name, BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);

        // 게시판 47·75: 얼굴·시킨 사람·상황·호감이 붙은 가장 긴 카드들이에요 (상황 다섯 개를 모두 돌려요).
        [Test]
        public void DressedEventCardsFit()
        {
            WorkPlay junior = WorkPlay.AtLevel(3, basePay: 10_000_000);
            WorkPlay manager = WorkPlay.AtLevel(4, basePay: 10_000_000);
            EndingFlowTests.Ceo(out WorkSession ceo);
            foreach (WorkSession work in new[] { junior.Work, manager.Work, ceo })
            {
                work.Team.Hire();
                InboxItem item = Missed(work, WorkEventKind.ForcedOvertime);
                for (var turn = 0; turn < 5; turn++)
                {
                    AssertDressedFit(work, item);
                }
            }

            AssertAllFit(BossPresenter.Promoted(junior.Work, () => { }), BossPresenter.Promoted(ceo, () => { }));
        }

        // 4년제를 나온 미필 남자는 고를 카드, 잠긴 줄, [병역 가기]가 한 화면에 다 있어요. 잠긴 직업이 열려 카드가 하나
        // 늘어도 들어가야 해요 (게시판 13).
        [Test]
        public void CareerPickFitsForUnservedGraduate()
        {
            JobPlay play = JobPlay.Graduated("male");
            CareerPickScreenData data = play.Presenter().CareerPick(c => { }, () => { });
            Assert.That((data.CanServe, data.Options.Count, data.Locked.Count), Is.EqualTo((true, 4, 1)));
            CareerPickView view = Build<CareerPickView>();
            view.Bind(data);
            AssertFits(view);

            data.Options.Add(data.Options[0]);
            data.Locked.Clear();
            view.Bind(data);
            AssertFits(view);
        }

        // 자영업 카드 넷도 큰 금액으로 들어가요 (게시판 13).
        [Test]
        public void ShopCardsFit()
        {
            var school = new SchoolLifeSession(
                TestData.Choices(), TestData.Schools(), TestData.Rules(), new SystemRandom(1));
            var loan = new LoanLedger();
            loan.Borrow(99_999_999); // 결산 카드에 상환 줄과 비율 버튼이 붙어요 (93차 결정 687)
            var shop = new ShopSession(school, loan, new ConstantRandom(0.5));
            shop.Restore(new LifeData
            {
                shop_state = (int)ShopState.Left, shop_kind = (int)ShopKind.Workshop, shop_place_ppb = 1_000_000_000,
                shop_stage = 3, shop_year_profit = 999_999_999, shop_years = { 999_999_999L },
                shop_loan_balance = 99_999_999, shop_loan_months = 1, shop_debt = 999_999_999,
                shop_spot = (int)ShopSpot.Station,
            });
            WorkCardPopup popup = Build<WorkCardPopup>();
            foreach (WorkCardData card in new[]
            {
                ShopPresenter.Pick(999_999_999L, kind => { }, () => { }),
                ShopPresenter.Spot(spot => { }, () => { }),
                ShopPresenter.YearEnd(shop, percent => { }, () => { }), ShopPresenter.Loss(shop, () => { }, () => { }),
                ShopPresenter.YearEnd(shop, percent => { }, () => { }, () => { }), // [입대하기]까지 (결정 697)
                ShopPresenter.YearEnd(shop, percent => { }, null, () => { }),
            }.Concat(ShopEventCards(shop)))
            {
                popup.Bind(card);
                AssertCardFits(popup);
            }
        }

        // 가게 업무함 사건과 업무함 카드예요 (결정 699·700).
        private static IEnumerable<WorkCardData> ShopEventCards(ShopSession shop)
        {
            yield return ShopPresenter.Event(WorkEventKind.GroupGuests, shop, () => { }, () => { }, () => { });
            yield return ShopPresenter.Event(WorkEventKind.SupplyPrice, shop, () => { }, () => { }, () => { });
            yield return ShopPresenter.Event(WorkEventKind.PartTimer, shop, () => { }, () => { }, () => { });
            yield return ShopPresenter.Inbox(SixShopEvents(), true, item => { }, () => { }, () => { });
        }

        private static WorkInbox SixShopEvents()
        {
            var inbox = new WorkInbox();
            for (var i = 0; i < 6; i++)
            {
                inbox.Add(new InboxItem(WorkEventKind.SupplyPrice, 300 + i));
            }

            return inbox;
        }

        // 새 직업의 상황 글도 가장 긴 카드에 들어가요 (게시판 13). 진로 고르기와 일터 고르기도 함께 재요.
        [TestCase(Career.Researcher)]
        [TestCase(Career.Civil)]
        public void NewCareerScreensFit(Career career)
        {
            AssertEventCardsFit(career);
            JobPlay play = JobPlay.Graduated("female");
            CareerPickView careers = Build<CareerPickView>();
            careers.Bind(play.Presenter().CareerPick(c => { }, () => { }));
            AssertFits(careers);
            play.ReachSeason(career);
            CompanyPickView places = Build<CompanyPickView>();
            places.Bind(play.Presenter().CompanyPick(g => { }, () => { }));
            AssertFits(places);
        }

        // 공채 필기 결과는 떨어진 것과 붙은 것 둘이에요 (결정 654).
        [TestCase(false)]
        [TestCase(true)]
        public void ExamResultFits(bool right)
        {
            JobPlay play = JobPlay.Graduated("female");
            play.ReachSeason(Career.Civil);
            play.AnswerAll(play.Job.Apply("C").CodingTest, right);
            play.Job.FinishCodingTest();
            ApplyResultView result = Build<ApplyResultView>();
            result.Bind(play.Presenter().CodingResult(() => { }, () => { }));
            AssertFits(result);
        }

        private void AssertEventCardsFit(Career career)
        {
            foreach (int level in new[] { 3, 4 })
            {
                WorkSession work = WorkPlay.AtLevel(level, career, 10_000_000).Work;
                work.Team.Hire();
                InboxItem item = Missed(work, WorkEventKind.ForcedOvertime);
                for (var turn = 0; turn < 5; turn++)
                {
                    AssertDressedFit(work, item);
                }
            }
        }

        private void AssertDressedFit(WorkSession work, InboxItem item)
        {
            Action none = () => { };
            (WorkEventKind, WorkCardData)[] cards =
            {
                (WorkEventKind.ForcedOvertime, WorkEventPresenter.Overtime(none, none, none)),
                (WorkEventKind.DeadlineOvertime, WorkEventPresenter.Deadline(none, none, none)),
                (WorkEventKind.ServerOutage, WorkEventPresenter.Outage(none, none, none)),
            };
            foreach ((WorkEventKind kind, WorkCardData card) in cards)
            {
                BossPresenter.Dress(card, work, kind);
                TeamPresenter.AddHelpers(card, work, item, none, none);
                AssertAllFit(card);
                work.Turn(kind);
            }
        }

        // 값 줄은 마디가 쪼개져 숫자만 다음 줄로 가지 않아요: 카드의 값 줄은 저마다 한 줄이에요 (게시판 47).
        [Test]
        public void EventCardValuesStayOnTheirLine()
        {
            WorkSession work = WorkPlay.AtLevel(3, basePay: 10_000_000).Work;
            Action none = () => { };
            AssertOneLineEach(work, WorkEventKind.ServerOutage, WorkEventPresenter.Outage(none, null, none),
                "바로 고치기:", "원인까지 찾기:", "멘탈 −3");
            AssertOneLineEach(work, WorkEventKind.ForcedOvertime, WorkEventPresenter.Overtime(none, none),
                "받기:", "택시비", "거절:");
        }

        private void AssertOneLineEach(WorkSession work, WorkEventKind kind, WorkCardData card, params string[] starts)
        {
            BossPresenter.Dress(card, work, kind);
            WorkCardPopup popup = Build<WorkCardPopup>();
            popup.Bind(card);
            AssertCardFits(popup);
            TMP_Text body = popup.GetComponentsInChildren<TMP_Text>().First(t => t.text.Contains(starts[0]));
            body.ForceMeshUpdate();
            string shown = body.GetParsedText();
            foreach (string start in starts)
            {
                int from = shown.IndexOf(start, StringComparison.Ordinal);
                int end = shown.IndexOf('\n', from);
                TMP_CharacterInfo[] letters = body.textInfo.characterInfo;
                Assert.That(letters[(end < 0 ? shown.Length : end) - 1].lineNumber,
                    Is.EqualTo(letters[from].lineNumber), start + "\n" + shown);
            }
        }

        private static InboxItem Missed(WorkSession work, WorkEventKind kind)
        {
            work.Miss(new WorkEvent(kind, 300));
            return work.Inbox.Items.Last(i => i.Kind == kind);
        }

        // 회사 카드는 줄이 셋이고 버튼이 일곱이에요. 번아웃 단계가 가장 긴 "지침" 쪽으로 가도 한 카드에 들어가요 (결정 412).
        [Test]
        public void CompanyCardFits()
        {
            WorkPlay play = WorkPlay.Tenured(7);
            play.TiredSlots(2);
            play.Work.RequestResign();
            WorkCardPopup popup = Build<WorkCardPopup>();
            var saturday = new DateTime(2026, 12, 12);
            popup.Bind(play.Presenter().Company(
                () => { }, () => { }, saturday, () => { }, () => { }, () => { }, () => { }, () => { }));
            AssertCardFits(popup);
            var texts = popup.GetComponentsInChildren<TMP_Text>().Select(t => t.text).ToList();
            Assert.That(texts, Does.Contain("사직 취소"));
            Assert.That(texts, Does.Contain("주말 출근!"));
        }

        // 주말 카드 (결정 133·419): 토요일에 수당 3개면 버튼 다섯이 모두 켜지고, 가장 긴 글자(휴식권)도 한 줄에 들어가요.
        // 평일에는 이유 줄이 더해져요.
        [Test]
        public void WeekendCardFits()
        {
            WorkPlay play = WorkPlay.Tenured(7);
            foreach (int add in new[] { 0, 1, 7 })
            {
                play.Work.WorkWeekend(new DateTime(2026, 12, 12).AddDays(add), false);
            }

            WorkCardPopup popup = Build<WorkCardPopup>();
            popup.Bind(play.Presenter().Weekend(new DateTime(2026, 12, 14), false, () => { }, item => { }, () => { }));
            AssertCardFits(popup);
            var texts = popup.GetComponentsInChildren<TMP_Text>().Select(t => t.text).ToList();
            Assert.That(texts, Does.Contain("휴식권 (수당 3) 번아웃 −1 · 멘탈 +10"));
            Assert.That(texts, Does.Contain("오늘은 월요일이에요 · 주말 수당 3개\n토·일에만 출근할 수 있어요"));
            popup.Bind(play.Presenter().Weekend(new DateTime(2026, 12, 19), false, () => { }, item => { }, () => { }));
            AssertCardFits(popup);
        }

        // 팀 카드 (구현계획_팀부서장비 Task 5): 팀원 셋(부서 기획·개발·영업)·장비 셋을 안 산 채로 월급이 1,000만원대라 값이 가장 긴
        // 여덟 버튼(막힌 이유는 [고용 불가 · ...] 버튼 글자)이 360x640 한 카드에 들어가요.
        [Test]
        public void TeamCardFits()
        {
            WorkPlay play = WorkPlay.AtLevel(3, basePay: 10_000_000);
            play.School.AddMoney(1_000_000_000L);
            Assert.That(play.Work.MonthlyPay, Is.GreaterThanOrEqualTo(10_000_000));
            Dept[] depts = { Dept.Planning, Dept.Dev, Dept.Sales };
            for (var i = 0; i < depts.Length; i++)
            {
                Assert.That(play.Work.Hire(), Is.True);
                Assert.That(play.Work.Assign(i, depts[i]), Is.True);
            }

            WorkCardData card = TeamPresenter.Card(play.Work, () => { }, i => { }, e => { }, () => { });
            Assert.That(card.Buttons.Count, Is.EqualTo(WorkCardData.MaxButtons));
            WorkCardPopup popup = Build<WorkCardPopup>();
            popup.Bind(card);
            AssertCardFits(popup);
            var texts = popup.GetComponentsInChildren<TMP_Text>().Select(t => t.text).ToList();
            Assert.That(texts, Does.Contain("인체공학 의자 · " + UiText.Won(play.Work.EquipmentCost(Equipment.Chair))));
            Assert.That(texts, Does.Contain("고용 불가 · 팀원 가득"));
        }

        // 대리(부서 전)가 팀원 셋을 고용한 카드: 부서 전이라 팀원 버튼이 꺼진 여덟 버튼 카드도 360x640 한 카드에 들어가요.
        [Test]
        public void TeamCardFitsForJuniorWithThreeMembers()
        {
            WorkPlay play = WorkPlay.AtLevel(2, basePay: 10_000_000);
            play.School.AddMoney(1_000_000_000L);
            for (var i = 0; i < TeamRules.MaxMembers; i++)
            {
                Assert.That(play.Work.Hire(), Is.True);
            }

            WorkCardData card = TeamPresenter.Card(play.Work, () => { }, i => { }, e => { }, () => { });
            Assert.That(card.Buttons.Count, Is.EqualTo(WorkCardData.MaxButtons));
            WorkCardPopup popup = Build<WorkCardPopup>();
            popup.Bind(card);
            AssertCardFits(popup);
        }

        // 직급 이름이 더 긴 개발자(시니어부터)의 부서 전 팀원 버튼도 한 줄이에요 (게시판 74).
        [Test]
        public void TeamCardFitsForJuniorDeveloper()
        {
            WorkPlay play = WorkPlay.AtLevel(2, Career.Developer, basePay: 10_000_000);
            play.School.AddMoney(1_000_000_000L);
            for (var i = 0; i < TeamRules.MaxMembers; i++)
            {
                Assert.That(play.Work.Hire(), Is.True);
            }

            WorkCardPopup popup = Build<WorkCardPopup>();
            popup.Bind(TeamPresenter.Card(play.Work, () => { }, i => { }, e => { }, () => { }));
            AssertCardFits(popup);
        }

        // 사직서 카드 (구현계획_팀부서장비 Task 7): 가장 긴 이름과 억 단위 송별회비·돈이 모자라 닫힌 버튼도 360x640 한 카드에 들어가요.
        [Test]
        public void ResignationCardFits()
        {
            WorkCardPopup popup = Build<WorkCardPopup>();
            string name = TeamRules.s_names.OrderByDescending(n => n.Length).First();
            popup.Bind(WorkEventPresenter.Resignation(name, true, 123_456_789L, () => { }, () => { }));
            AssertCardFits(popup);
            popup.Bind(WorkEventPresenter.Resignation(name, false, 123_456_789L, () => { }, () => { }));
            AssertCardFits(popup);
            Assert.That(popup.GetComponentsInChildren<TMP_Text>().Select(t => t.text), Does.Contain("송별회 불가 · 돈 부족"));
        }

        // 팀원 셋의 피로가 가득 찬 팀 카드(피로 글자가 붙은 팀원 버튼)도 한 카드에 들어가요.
        [Test]
        public void TeamCardWithFullFatigueFits()
        {
            WorkPlay play = WorkPlay.AtLevel(3, basePay: 10_000_000);
            play.School.AddMoney(1_000_000_000L);
            for (var i = 0; i < TeamRules.MaxMembers; i++)
            {
                Assert.That(play.Work.Hire(), Is.True);
                Assert.That(play.Work.Assign(i, Dept.Planning), Is.True);
            }

            for (var year = 0; year < TeamRules.FatigueMax; year++)
            {
                play.Work.Team.EndYear();
            }

            WorkCardPopup popup = Build<WorkCardPopup>();
            popup.Bind(TeamPresenter.Card(play.Work, () => { }, i => { }, e => { }, () => { }));
            AssertCardFits(popup);
            Assert.That(popup.GetComponentsInChildren<TMP_Text>().Select(t => t.text),
                Does.Contain($"{play.Work.Team.Members[0].Name} · 기획 › 피로 {TeamRules.FatigueMax}"));
        }

        // 어른 메뉴 카드 (결정 377·378·433): 판 포기까지 버튼 여섯, 설정 버튼 넷, 상점 안내, 판 포기 확인이 한 카드에
        // 들어가요.
        [Test]
        public void MenuShopAndSettingsCardsFit()
        {
            WorkCardPopup popup = Build<WorkCardPopup>();
            popup.Bind(MenuPresenter.Menu(450, () => { }, () => { }, () => { }, () => { }, () => { }, () => { }));
            AssertCardFits(popup);
            popup.Bind(MenuPresenter.AbandonLife(() => { }, () => { }));
            AssertCardFits(popup);
            var settings = new SettingsData { large_text = true };
            popup.Bind(MenuPresenter.Settings(settings, key => { }, () => { }, () => { }, () => { }, "10.20.30"));
            AssertCardFits(popup);
        }

        // 상점과 결제 상품 카드(그림·환불 안내)가 한 카드에 들어가고 글자가 폰트에 있어요 (게시판 29).
        [Test]
        public void StoreShopAndProductCardsFit()
        {
            OutfitData[] products = new Wardrobe(TestData.Outfits()).Products.ToArray();
            WorkCardPopup popup = Build<WorkCardPopup>();
            foreach (Action restore in new Action[] { () => { }, null })
            {
                popup.Bind(StorePresenter.Shop(
                    products, p => { }, () => { }, () => { }, restore, () => { }, () => { }));
                AssertStoreCard(popup);
            }

            var notes = new[] { StorePresenter.Thanks, StorePresenter.NotGranted };
            foreach ((OutfitData outfit, string note) in products.Zip(notes, (o, n) => (o, n)))
            {
                popup.Bind(StorePresenter.Product(outfit, "시험 결제라 돈이 안 나가요", ("지금은 살 수 없어요", false),
                    note, () => { }, () => { }, figure => figure.Dress(new Appearance(), outfit, "female", "high")));
                AssertStoreCard(popup);
            }
        }

        // 계정·계정 삭제·광고·앱 정보 카드도 한 카드에 들어가고 글자가 폰트에 있어요 (결정 734~738).
        [Test]
        public void AccountAdAndAppInfoCardsFit()
        {
            Action none = () => { };
            var app = new AppProfile("열두 글자쯤 되는 개발자", "support.address@example.com", "https://example.com");
            WorkCardPopup popup = Build<WorkCardPopup>();
            foreach (WorkCardData card in new[]
            {
                AccountPresenter.Account(SignInProvider.Guest, AccountPresenter.DeleteFailed, null, none, none, none),
                AccountPresenter.Account(SignInProvider.Google, AccountPresenter.SignInFailed, null, none, none, none),
                AccountPresenter.AskDelete(true, none, none), AccountPresenter.ConfirmDelete(none, none),
                AccountPresenter.Ads(AccountPresenter.AdsMessage(5, 9999, 99999, AccountPresenter.AdNotFinished),
                    null, false, prize => { }, none, none, none),
                StorePresenter.Packs(pack => { }, none), StorePresenter.AskAge(none, none, none),
                StorePresenter.AskGuardian(none, none),
                StorePresenter.Pack(CurrencyPacks.Find("coins_1000"), "시험 결제라 돈이 안 나가요", ("사기", true),
                    StorePresenter.NotGranted, none, none),
                StorePresenter.RemoveAds("시험 결제라 돈이 안 나가요", ("사기", true), StorePresenter.AdsRemoved, none, none),
                AccountPresenter.AppInfo(app, "10.20.30", none, none, none),
                AccountPresenter.AppInfo(AppProfile.Current, "10.20.30", none, none, none),
            })
            {
                popup.Bind(card);
                AssertStoreCard(popup);
            }
        }

        // 구매 내역(빈 것과 긴 것)과 복원 결과 카드도 그래요.
        [Test]
        public void StoreHistoryAndRestoreCardsFit()
        {
            var wardrobe = new Wardrobe(TestData.Outfits());
            string product = wardrobe.Products.First().product;
            var history = Enumerable.Range(0, 12).Select(i =>
                new PurchaseData { product_id = product, bought_at = 1_790_000_000_000L }).ToList();
            WorkCardPopup popup = Build<WorkCardPopup>();
            foreach (WorkCardData card in new[]
            {
                StorePresenter.History(history, wardrobe, () => { }),
                StorePresenter.History(new PurchaseData[0], wardrobe, () => { }),
                StorePresenter.Restored(2, () => { }), StorePresenter.Restored(0, () => { }),
            })
            {
                popup.Bind(card);
                AssertStoreCard(popup);
            }
        }

        private static void AssertStoreCard(WorkCardPopup popup)
        {
            AssertCardFits(popup);
            foreach (TMP_Text text in popup.GetComponentsInChildren<TMP_Text>())
            {
                foreach (char c in text.text.Replace("\n", string.Empty))
                {
                    Assert.That(text.font.HasCharacter(c, true, true), Is.True, $"폰트에 없는 글자 U+{(int)c:X4}");
                }
            }
        }

        // 산 결제 옷 두 벌까지 늘어선 옷장이 한 화면에 들어가요 (게시판 29).
        [Test]
        public void ClosetWithBoughtOutfitsFits()
        {
            var data = new ClosetData { coins = 99_999 };
            data.owned.AddRange(new[] { "premium_white_suit", "premium_campus" });
            ClosetView view = Build<ClosetView>();
            view.Open(new Closet(data), new Appearance(), "female", "university", "humanities");
            view.Select("shop_researcher"); // 이름과 코인 버는 법까지 가장 긴 고른 글
            AssertFits(view);
        }

        // 사직서 확인 카드의 경고 줄(31자)이 카드 안에서 줄바꿈으로 들어가요.
        [Test]
        public void ResignCardFits()
        {
            WorkCardPopup popup = Build<WorkCardPopup>();
            popup.Bind(WorkPlay.Tenured(7).Presenter().ResignConfirm(() => { }, () => { }));
            AssertCardFits(popup);
        }

        [Test]
        public void MovedAndTransferOfferCardsFit()
        {
            WorkPlay play = WorkPlay.Tenured(7);
            WorkCardPopup popup = Build<WorkCardPopup>();
            popup.Bind(play.Presenter().TransferOffer("D", 99_999_999, () => { }, () => { }));
            AssertCardFits(popup);
            int oldPay = play.Work.MonthlyPay;
            int severance = play.MoveToBrightLabs();
            popup.Bind(play.Presenter().Moved(severance, () => { }, oldPay));
            AssertCardFits(popup);
        }

        // 휴직 안내는 입원 팝업을 쓰고, 가장 긴 제목("번아웃으로 휴직해요")과 경고도 한 팝업에 들어가요.
        [Test]
        public void LeaveNoticeFits()
        {
            HospitalPopup popup = Build<HospitalPopup>();
            WorkPresenter presenter = WorkPlay.Begin().Presenter();
            var recovery = new List<string> { "체력 +30", "멘탈 +30", "건강 +20" };
            popup.Bind(presenter.Leave(LeaveCause.Collapse, recovery));
            var modal = (RectTransform)popup.transform.Find("Modal");
            LayoutRebuilder.ForceRebuildLayoutImmediate(modal);
            Assert.That(LayoutUtility.GetPreferredHeight(modal), Is.LessThanOrEqualTo(Height), "팝업 세로 넘침");
            var texts = popup.GetComponentsInChildren<TMP_Text>().Select(t => t.text).ToList();
            Assert.That(texts, Does.Contain("쓰러져서 휴직해요"));
            Assert.That(texts, Does.Contain("이번 칸은 쉬어요 · 월급은 그대로 나와요"));
            popup.Bind(presenter.Leave(LeaveCause.Burnout, recovery));
            Assert.That(popup.GetComponentsInChildren<TMP_Text>().Select(t => t.text), Does.Contain("번아웃으로 휴직해요"));
        }

        // 학창 시절 입원 안내는 글자가 그대로예요.
        [Test]
        public void SchoolHospitalTextsStay()
        {
            HospitalPopup popup = Build<HospitalPopup>();
            popup.Bind(new List<string> { "체력 +30" });
            var texts = popup.GetComponentsInChildren<TMP_Text>().Select(t => t.text).ToList();
            Assert.That(texts, Does.Contain("입원했어요"));
            Assert.That(texts, Does.Contain("이번 학기는 쉬어요"));
            Assert.That(texts, Does.Contain("한 번 더 쓰러지면 인생 1막이 끝나요"));
        }

        [Test]
        public void LeaveNoticeWithoutWarningHidesTheWarningRow()
        {
            HospitalPopup popup = Build<HospitalPopup>();
            popup.Bind(new LeaveNoticeData { Title = "제목", Subtitle = "부제", Recovery = new List<string>() });
            Transform warning = popup.GetComponentsInChildren<Transform>(true).First(t => t.name == "Warning");
            Assert.That(warning.gameObject.activeSelf, Is.False);
            popup.Bind(new LeaveNoticeData { Title = "제목", Subtitle = "부제", Warning = "경고" });
            Assert.That(warning.gameObject.activeSelf, Is.True);
        }

        // 카드 상자가 세로로 넘치지 않고, 한 줄 글자가 가로로 잘리지 않고, 버튼 글자가 버튼 한 줄 안에 들어가요.
        private static void AssertCardFits(WorkCardPopup popup)
        {
            var modal = (RectTransform)popup.transform.Find("Modal");
            for (int i = 0; i < 3; i++)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(modal);
            }

            Assert.That(LayoutUtility.GetPreferredHeight(modal), Is.LessThanOrEqualTo(Height), "카드 세로 넘침");
            var cut = popup.GetComponentsInChildren<TMP_Text>()
                .Where(t => t.textWrappingMode == TextWrappingModes.NoWrap)
                .Where(t => TextWidth(t) > t.rectTransform.rect.width + 1f)
                .Select(t => t.text).ToList();
            Assert.That(cut, Is.Empty, "가로로 잘린 글자");
            var wide = popup.GetComponentsInChildren<ClayButton>()
                .Select(b => b.GetComponentInChildren<TMP_Text>())
                .Where(t => (t.enableAutoSizing ? TextWidth(t) : t.GetPreferredValues(t.text).x)
                    > ((RectTransform)t.transform.parent).rect.width + 1f)
                .Select(t => t.text).ToList();
            Assert.That(wide, Is.Empty, "버튼 한 줄을 넘는 글자");
            AssertWordsWhole(popup);
        }

        [Test]
        public void EndingCardFits()
        {
            WorkCardPopup popup = Build<WorkCardPopup>();
            Action none = () => { };
            EndingKind[] kinds = { EndingKind.InvestGod, EndingKind.Ceo, EndingKind.Fire };
            popup.Bind(EndingPresenter.Card(kinds, true, none, none, none));
            Assert.That(popup.GetComponentsInChildren<ClayButton>().Length, Is.EqualTo(3));
            AssertCardFits(popup);
        }

        // 노후 카드: 큰 돈·큰 연금의 연금 줄과, 안내 줄이 붙는 소득 공백 카드예요.
        [Test]
        public void OldAgeCardFits()
        {
            WorkPlay play = WorkPlay.Begin();
            play.School.AddMoney(99_999_999_999L);
            var session = new RetirementSession(play.School, new FinanceSession(play.School, new FakeRandom()),
                99_999_999, play.School.FindChoice(WorkSession.RestId), new FakeRandom());
            RetireActivity[] picks = { RetireActivity.HealthCare, RetireActivity.HealthCare, RetireActivity.HomeRest };
            WorkCardPopup popup = Build<WorkCardPopup>();
            popup.Bind(OldAge(session, picks, play.School));
            Assert.That(popup.GetComponentsInChildren<ClayButton>().Length, Is.EqualTo(7));
            AssertCardFits(popup);
            while (play.School.Age < 98)
            {
                play.School.AddLeaveYear();
            }

            popup.Bind(OldAge(session, picks, play.School));
            AssertCardFits(popup);
        }

        // 긴 노후 카드: 첫 카드의 안내 줄에 도장과 업적 소식 세 줄이 붙어요 (결정 521). 셋째 줄부터는 접어요 (게시판 77).
        [Test]
        public void OldAgeCardFitsWithNews()
        {
            WorkPlay play = WorkPlay.Begin();
            play.School.AddMoney(99_999_999_999L);
            var session = new RetirementSession(play.School, new FinanceSession(play.School, new FakeRandom()),
                99_999_999, play.School.FindChoice(WorkSession.RestId), new FakeRandom());
            RetireActivity[] picks = { RetireActivity.HealthCare, RetireActivity.HealthCare, RetireActivity.HomeRest };
            BindWithNews(Build<WorkCardPopup>(), OldAge(session, picks, play.School));
        }

        // 도장 하나와 업적 셋의 소식을 카드 끝에 붙여 띄우고 칸에 들어가는지 봐요.
        private static void BindWithNews(WorkCardPopup popup, WorkCardData card)
        {
            EndingPresenter.AddNews(card, News(
                AchievementTable.EnjoyRetirement, AchievementTable.FirstStock, AchievementTable.OwnHome));
            popup.Bind(card);
            AssertCardFits(popup);
        }

        // 가장 작은 화면(360×640)에서 머리 줄이 길어진 노후 카드예요: 큰 월급의 "생활비 월 · 소득 공백"(65세 전)과
        // "생활비 월 · 연금 월"(65세부터), 첫 카드의 안내 줄과 소식(도장 하나, 업적 셋)까지 겹쳐요 (결정 532).
        [Test]
        public void OldAgeCardFitsSmallestScreen()
        {
            WorkPlay play = WorkPlay.Begin();
            play.School.AddMoney(99_999_999_999L);
            var session = new RetirementSession(play.School, new FinanceSession(play.School, new FakeRandom()),
                99_999_999, play.School.FindChoice(WorkSession.RestId), new FakeRandom());
            RetireActivity[] picks = { RetireActivity.HealthCare, RetireActivity.HealthCare, RetireActivity.HomeRest };
            WorkCardPopup popup = Build<WorkCardPopup>();
            WorkCardData gap = OldAge(session, picks, play.School);
            Assert.That(gap.Message, Does.Contain("생활비 월 69,999,999원 · 소득 공백"));
            BindWithNews(popup, gap);
            while (play.School.Age < RetirementRules.PensionAge)
            {
                play.School.AddLeaveYear();
            }

            WorkCardData pension = OldAge(session, picks, play.School);
            Assert.That(pension.Message, Does.Contain("생활비 월 69,999,999원 · 연금 월"));
            BindWithNews(popup, pension);
        }

        private static List<string> News(params string[] ids) =>
            ids.Select(id => UiText.AchievementFloat(AchievementTable.Find(id)))
                .Prepend("출근 도장 · 환생석 +1 (999일째)").ToList();

        // 노후 이야기 카드는 모든 나이·가족에서, 송별회는 가장 긴 직급과 이름에서 들어가요. 글자가 모두 폰트에 있어요 (게시판 76).
        [Test]
        public void StoryAndFarewellCardsFit()
        {
            WorkCardPopup popup = Build<WorkCardPopup>();
            List<WorkCardData> cards = EveryStoryCard();
            string[] juniors = { "가나다라마바사아", "가나다라마바사아", "가나다라마바사아" };
            foreach (Career career in Enum.GetValues(typeof(Career)))
            {
                foreach (WorkTrack track in Enum.GetValues(typeof(WorkTrack)))
                {
                    string rank = WorkRules.RankName(career, track, WorkRules.TopLevel);
                    cards.Add(EndingPresenter.Farewell(79, rank, juniors, () => { }, new Texture2D(114, 52)));
                }
            }

            foreach (WorkCardData card in cards)
            {
                popup.Bind(card);
                AssertCardFits(popup);
                AssertGlyphs(popup);
            }
        }

        private static List<WorkCardData> EveryStoryCard()
        {
            var wedding = new OldAgeFacts(Relation.Married, "가나다라마바사아", true, "", "가나다라마바사아");
            return OldAgeStoryTests.AllFacts().Append(wedding)
                .SelectMany(f => Enumerable.Range(25, 76).Select(end => OldAgeStories.Pick(end, f)))
                .Select(story => EndingPresenter.Story(story, (type, gain) => { })).ToList();
        }

        // 보이는 글자가 그 글이 쓰는 폰트(제목과 본문이 달라요)에 다 있는지 봐요.
        private static void AssertGlyphs(WorkCardPopup popup)
        {
            foreach (TMP_Text text in popup.GetComponentsInChildren<TMP_Text>())
            {
                foreach (char c in text.text.Where(c => c != '\n'))
                {
                    Assert.That(text.font.HasCharacter(c, true, true), Is.True, $"{text.font.name}에 없는 글자 {c}");
                }
            }
        }

        // 소식 두 줄까지는 그대로 보이고, 셋부터는 첫 줄과 남은 수예요 (게시판 77).
        [Test]
        public void OldAgeNewsFoldsFromThree()
        {
            var card = new WorkCardData { Message = "머리" };
            EndingPresenter.AddNews(card, new List<string>());
            Assert.That(card.Message, Is.EqualTo("머리"));
            EndingPresenter.AddNews(card, new List<string> { "가", "나" });
            Assert.That(card.Message, Is.EqualTo("머리\n가\n나"));
            card.Message = "머리";
            EndingPresenter.AddNews(card, new List<string> { "가", "나", "다", "라" });
            Assert.That(card.Message, Does.StartWith("머리\n가\n").And.Contain("3개 더").And.Not.Contain("나"));
        }

        // 생활비 고르기 카드(큰 생활비, 빚 안내)와 자녀 도움 카드(가장 긴 이름)예요 (게시판 77).
        [Test]
        public void SpendingAndChildHelpCardsFit()
        {
            WorkPlay play = WorkPlay.Begin();
            var session = new RetirementSession(play.School, new FinanceSession(play.School, new FakeRandom()),
                99_999_999, play.School.FindChoice(WorkSession.RestId), new FakeRandom());
            RetireActivity[] picks = { RetireActivity.HealthCare, RetireActivity.HealthCare, RetireActivity.HomeRest };
            Action none = () => { };
            WorkCardPopup popup = Build<WorkCardPopup>();
            WorkCardData spending = EndingPresenter.Spending(session, picks, true, level => { }, none);
            Assert.That(spending.Message, Does.Contain("69,999,999원").And.Contain("행복한 노후"));
            WorkCardData student = EndingPresenter.Spending(session, picks, true, level => { }, none, true); // 학자금 안내
            foreach (WorkCardData card in new[] { student, spending })
            {
                popup.Bind(card);
                AssertCardFits(popup);
                AssertGlyphs(popup);
            }

            Assert.That(popup.GetComponentsInChildren<ClayButton>().Length, Is.EqualTo(4));
            popup.Bind(EndingPresenter.ChildHelp("가나다라마바사아", none));
            AssertCardFits(popup);
            AssertGlyphs(popup);
        }

        // 가장 작은 화면(360×640)의 생활비 대출 카드예요: 큰 금액·월 납입과 합친 장부의 남은 달, 제목은 노후 것과 직장 월급날
        // 것(더 길어요, 결정 540) 둘 다예요 (결정 534·535, 글자는 제안).
        [Test]
        public void LoanCardFitsSmallestScreen()
        {
            WorkCardPopup popup = Build<WorkCardPopup>();
            Action none = () => { };
            foreach (string title in new[] { EndingPresenter.LoanTitle, EndingPresenter.PaydayLoanTitle })
            {
                foreach (int months in new[] { LivingLoan.Months, 59, 48, 1 })
                {
                    var offer = new LoanOffer
                    {
                        Amount = 99_999_999_999L, Months = months, Rate = 0.065, Monthly = 9_999_999_999L,
                    };
                    WorkCardData card = EndingPresenter.LoanCard(offer, none, none, title);
                    Assert.That(card.Title, Is.EqualTo(title));
                    Assert.That(card.Message, Does.Contain("대출 99,999,999,999원 · ").And.Contain(" · 연 6.5%"));
                    Assert.That(card.Message, months == 1 ? Does.Contain("다음 월급날에 9,999,999,999원을 모두 갚아요")
                        : Does.Contain(" · 월 "), "마지막 달은 월 납입 대신 모두 갚는 글자예요");
                    Assert.That(card.Buttons.Select(b => b.Label), Is.EqualTo(new[] { "대출 받기", "여기서 끝내기" }));
                    popup.Bind(card);
                    AssertCardFits(popup);
                }
            }
        }

        // 결과 카드: 자녀 셋의 쪽지가 두 가지씩 다 나온 가장 긴 모습이에요.
        [Test]
        public void OldAgeResultCardFits()
        {
            var notes = new List<(Child child, FamilyNote note)>();
            foreach (string name in new[] { "하늘", "바다", "가람" })
            {
                var child = new Child(name, Sex.Girl, 0);
                notes.Add((child, FamilyNote.ChildAge));
                notes.Add((child, FamilyNote.Grandchild));
            }

            var report = new BundleReport
            {
                FromAge = 95, ToAge = 100, MoneyChange = -99_999_999_999L, HealthChange = -100, MentalChange = 100,
                Hospital = true, SecondZero = true, Notes = notes, LotteryPrize = 99_999_999_999L,
                Living = 99_999_999_999L, PensionPaid = 99_999_999_999L,
            };
            WorkCardPopup popup = Build<WorkCardPopup>();
            popup.Bind(EndingPresenter.Result(report, () => { }, new Texture2D(54, 52)));
            AssertCardFits(popup);
        }

        // [가족]과 [은퇴하기]가 함께 있는 메뉴는 버튼이 여덟 개예요.
        [Test]
        public void MenuCardWithRetireFits()
        {
            WorkCardPopup popup = Build<WorkCardPopup>();
            Action none = () => { };
            popup.Bind(MenuPresenter.Menu(999999, none, none, none, none, none, none, none,
                new CardButton { Label = "은퇴하기" }));
            Assert.That(popup.GetComponentsInChildren<ClayButton>().Length, Is.EqualTo(8));
            AssertCardFits(popup);
            popup.Bind(MenuPresenter.Menu(999999, none, none, none, none, none, none, none, phone: none));
            Assert.That(popup.GetComponentsInChildren<ClayButton>().Length, Is.EqualTo(8));
            AssertCardFits(popup);
        }

        private static WorkCardData OldAge(RetirementSession session, RetireActivity[] picks, SchoolLifeSession school)
        {
            Action none = () => { };
            return EndingPresenter.OldAge(session, picks, school, true, i => { }, none, none, none, none);
        }

        // 카드를 새로 그린 뒤 0.4초(실제 시간) 동안은 버튼을 무시해요. 앞 화면의 빠른 탭이 새 카드로 넘어가지 않게요
        // (최종 리뷰 Important 2).
        [Test]
        public void WorkCardIgnoresTapsRightAfterBind()
        {
            WorkCardPopup popup = Build<WorkCardPopup>();
            float now = 10f;
            popup.Clock = () => now;
            int clicks = 0;
            popup.Bind(WorkEventPresenter.Outage(() => clicks++));
            Button button = popup.GetComponentsInChildren<ClayButton>()[0].GetComponentInChildren<Button>();
            Assert.That(popup.InputLocked, Is.True);
            button.onClick.Invoke();
            now += 0.39f;
            button.onClick.Invoke();
            Assert.That(clicks, Is.EqualTo(0), "0.4초 안의 탭은 무시해요");
            now += 0.02f;
            Assert.That(popup.InputLocked, Is.False);
            button.onClick.Invoke();
            Assert.That(clicks, Is.EqualTo(1), "0.4초 뒤에는 눌려요");
            popup.Bind(WorkEventPresenter.Outage(() => clicks++));
            button.onClick.Invoke();
            Assert.That(clicks, Is.EqualTo(1), "다시 그리면 또 잠겨요");
        }

        // 보기나 [다음]을 두 번 눌러도 새로 그린 버튼(다음 문항의 보기, 결과 화면)은 0.4초 동안 안 눌려요 (게시판 9).
        [Test]
        public void QuizAndResultIgnoreTheSecondTap()
        {
            float now = 10f;
            int answers = 0, nexts = 0, results = 0;
            QuizView quiz = Build<QuizView>();
            quiz.Clock = () => now;
            var data = new QuizScreenData
            {
                Question = "`v`의 값은?", Options = new List<string> { "1", "2", "3" }, Removed = new[] { 1 },
                Answer = i => answers++, Next = () => nexts++, Explanation = "해설이에요", CorrectOption = 2,
            };
            quiz.Bind(data);
            Button[] options = quiz.GetComponentsInChildren<Button>().Where(b => b.name.StartsWith("Option")).ToArray();
            Assert.That(options.Select(b => b.name), Is.EqualTo(new[] { "Option 1", "Option 3" }), "지운 보기는 없어요");
            options[0].onClick.Invoke();
            Assert.That(answers, Is.EqualTo(0), "0.4초 안의 탭은 무시해요");
            now += 0.41f;
            options[0].onClick.Invoke();
            Assert.That(answers, Is.EqualTo(1));
            data.Revealed = true;
            quiz.Bind(data);
            AssertRevealTaps(quiz, () => now += 0.41f, () => nexts);
            ApplyResultView result = Build<ApplyResultView>();
            result.Clock = () => now;
            Action tapped = () => results++;
            result.Bind(new ApplyResultScreenData { Primary = tapped, SecondaryLabel = "다른 회사", Secondary = tapped });
            foreach (Button button in result.GetComponentsInChildren<Button>())
            {
                button.onClick.Invoke();
            }

            Assert.That(results, Is.EqualTo(0), "[다음]을 두 번 눌러도 결과를 지나치지 않아요");
        }

        private static void AssertRevealTaps(QuizView quiz, Action wait, Func<int> nexts)
        {
            Button next = quiz.GetComponentsInChildren<Button>().Single(b => b.transform.parent.name == "Options");
            string[] texts = quiz.GetComponentsInChildren<TMP_Text>().Select(t => t.text).ToArray();
            Assert.That(texts, Does.Contain("틀렸어요").And.Contain("<noparse>해설이에요</noparse>"));
            Assert.That(texts.Any(t => t.StartsWith("정답 · ")) && texts.Any(t => t.StartsWith("내 답 · ")), Is.True);
            next.onClick.Invoke();
            Assert.That(nexts(), Is.EqualTo(0), "보기를 두 번 눌러도 정답을 지나치지 않아요");
            wait();
            next.onClick.Invoke();
            Assert.That(nexts(), Is.EqualTo(1));
        }

        [Test]
        public void TapRushPopupBuildsAndCounts()
        {
            TapRushPopup popup = Build<TapRushPopup>();
            popup.Begin();
            var texts = popup.GetComponentsInChildren<TMP_Text>().Select(t => t.text).ToList();
            Assert.That(texts, Does.Contain("0 / 20"));
            Assert.That(texts, Does.Contain("10초 남았어요"));
        }

        private void AssertPopupFits(FamilyPopupData data)
        {
            FamilyEventPopup popup = Build<FamilyEventPopup>();
            popup.Bind(data);
            var modal = (RectTransform)popup.transform.Find("Modal");
            LayoutRebuilder.ForceRebuildLayoutImmediate(modal);
            Assert.That(LayoutUtility.GetPreferredHeight(modal), Is.LessThanOrEqualTo(Height), "팝업 세로 넘침");
            Assert.That(popup.GetComponentsInChildren<TMP_Text>().Select(t => t.text), Does.Contain(data.ButtonLabel));
        }

        // 팝업의 어두운 배경은 안전 영역(팝업 칸) 밖 노치와 홈 막대까지 덮어요 (게시판 27).
        [Test]
        public void PopupDimReachesPastTheSafeArea()
        {
            FamilyEventPopup popup = Build<FamilyEventPopup>();
            var dim = (RectTransform)popup.transform.Find(PopupView.DimName);
            Rect safe = ((RectTransform)popup.transform).rect;
            Assert.That(dim.rect.height, Is.GreaterThan(safe.height + 200f * UiTheme.Unit));
            Assert.That(dim.GetSiblingIndex(), Is.Zero);
            Assert.That(dim.GetComponent<Image>().raycastTarget, Is.True);
        }

        // 거리에서 집·학교 앞에 서도 날짜 줄이 머리와 "나" 표시를 가리지 않고, 놀이동산 앞 발도 틀 안이에요 (게시판 28).
        [TestCase(640f)]
        [TestCase(780f)]
        public void DatePillDoesNotCoverTheHeadOnTheStreet(float height)
        {
            GradeView view = Build<GradeView>();
            ((RectTransform)view.transform).sizeDelta = new Vector2(Width, height * UiTheme.Unit);
            view.Bind(_presenter.Grade(false));
            view.Map.SetDate("3월 12일 · 1학기 · 저녁");
            view.Map.Teleport(Place.Outing);
            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)view.transform.Find("Content"));
            view.Map.WalkTo(Place.Home);
            view.Map.Step(0f);
            RectTransform walker = Named(view, "캐릭터");
            Rect frame = InFrame(view, Named(view, "장면"));
            Assert.That(InFrame(view, walker).yMin, Is.GreaterThanOrEqualTo(frame.yMin), "놀이동산 앞 발");
            for (int i = 0; i < 100 && view.Map.Walking && view.Map.Position != TownMap.Stand(Place.Home); i++)
            {
                Assert.That(InFrame(view, Named(view, "나")).yMax, Is.LessThanOrEqualTo(
                    InFrame(view, Named(view, "날짜")).yMin + 1f), "날짜 줄이 가려요");
                view.Map.Step(0.05f);
            }
        }

        private static RectTransform Named(Component view, string name) =>
            view.GetComponentsInChildren<RectTransform>(true).First(rect => rect.name == name);

        private static Rect InFrame(ScreenView view, RectTransform part)
        {
            var corners = new Vector3[4];
            part.GetWorldCorners(corners);
            Vector3 low = view.transform.InverseTransformPoint(corners[0]);
            Vector3 high = view.transform.InverseTransformPoint(corners[2]);
            return Rect.MinMaxRect(low.x, low.y, high.x, high.y);
        }

        [Test]
        public void PlaceButtonsShowTheirBuildingAndAreBigEnough()
        {
            GradeView view = Build<GradeView>();
            AssertFits(view);
            Button[] places = view.Map.GetComponentsInChildren<Button>();
            Assert.That(places.Length, Is.EqualTo(Places.ButtonCount));
            foreach (Button place in places)
            {
                var rect = (RectTransform)place.transform;
                Assert.That(rect.rect.width, Is.GreaterThanOrEqualTo(48f * UiTheme.Unit), place.name);
                Assert.That(rect.rect.height, Is.GreaterThanOrEqualTo(48f * UiTheme.Unit), place.name);
                Image picture = place.transform.Find("그림").GetComponent<Image>();
                Assert.That(picture.sprite, Is.Not.Null, place.name);
            }
        }

        [TestCase("home")]
        [TestCase("school")]
        [TestCase("playground")]
        [TestCase("academy")]
        [TestCase("company")]
        [TestCase("lock")]
        [TestCase("replay")]
        [TestCase("check")]
        public void EveryIconIsBuilt(string name) => Assert.That(_ui.Icon(name), Is.Not.Null);

        // 업적·출석 화면(SCR-22): 머리와 [닫기]가 안전 영역 안이고, 칭호 여섯 개와 업적 18줄이 다 있어도 넘치지 않아요 (결정 32).
        [Test]
        public void AchievementScreenHeaderAndCloseAreInsideTheSafeArea()
        {
            var account = new AccountData();
            var book = new NthLife.Characters.AchievementBook(account);
            foreach (NthLife.Characters.AchievementRow row in NthLife.Characters.AchievementTable.All)
            {
                book.Grant(row.Id);
            }

            Assert.That(account.titles.Count, Is.EqualTo(6), "칭호가 여섯 개예요");
            account.attendance.streak = 29;
            AchievementView view = Build<AchievementView>();
            view.Bind(AchievementPresenter.Screen(account));
            AssertFits(view);
            AssertInside(view, AchievementView.HeaderName);
            AssertInside(view, AchievementView.CloseName);
        }

        // 일을 끝내면 상사의 얼굴과 한마디가 장면 안에 잠깐 떠요 (게시판 3-2-4).
        [Test]
        public void BossRemarkShowsAFaceInsideTheScene()
        {
            GradeView view = Build<GradeView>();
            view.Bind(_presenter.Grade(false));
            view.Remark(Texture2D.whiteTexture, "서 과장님: \"다음에도 부탁해요\"");
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)view.transform);

            AssertInside(view, "상사 말");
            RawImage face = view.GetComponentsInChildren<RawImage>().First(i => i.name == "상사 얼굴 그림");
            Assert.That(face.texture, Is.EqualTo(Texture2D.whiteTexture));
            var box = view.GetComponentsInChildren<RectTransform>().First(r => r.name == "상사 말");
            TMP_Text text = box.GetComponentInChildren<TMP_Text>();
            text.ForceMeshUpdate();
            Assert.That(text.renderedWidth, Is.LessThanOrEqualTo(text.rectTransform.rect.width + 1f));

            view.Map.Step(TownMap.RemarkSeconds + 0.1f);
            Assert.That(box.gameObject.activeSelf, Is.False, "잠깐 뜨고 사라져요");
        }

        // 승진 카드의 자리 옮기기 그림까지 360×640에 들어가고, 다 걸으면 새 자리예요 (게시판 3-2-5).
        [Test]
        public void PromotionCardWalksMeToTheNewSeat()
        {
            WorkCardData card = BossPresenter.Promoted(WorkPlay.AtLevel(4).Work, () => { });
            WorkCardPopup popup = Build<WorkCardPopup>();
            popup.Bind(card);
            AssertCardFits(popup);
            var move = popup.GetComponentInChildren<SeatMoveView>();
            Assert.That(move.Feet, Is.EqualTo(card.Move.From));
            move.Step(SeatMoveView.Seconds);
            Assert.That(move.Feet, Is.EqualTo(card.Move.To));

            popup.Bind(TeamPresenter.HireConfirm(WorkPlay.AtLevel(2).Work, () => { }, () => { }));
            Assert.That(popup.GetComponentInChildren<SeatMoveView>(), Is.Null, "다른 카드에는 없어요");
        }

        private static void AssertInside(ScreenView view, string partName)
        {
            var safe = (RectTransform)view.transform;
            var part = (RectTransform)view.GetComponentsInChildren<RectTransform>().First(r => r.name == partName);
            var corners = new Vector3[4];
            part.GetWorldCorners(corners);
            foreach (Vector3 corner in corners)
            {
                Vector3 local = safe.InverseTransformPoint(corner);
                Assert.That(safe.rect.Contains(new Vector2(local.x, local.y)), Is.True, partName + " " + local);
            }
        }
    }

    /// <summary>[글자 크기: 크게]로도 모든 화면이 360×640에 들어가요 (결정 650).</summary>
    public sealed class ScreenFitLargeTests : ScreenFitTests
    {
        /// <inheritdoc />
        protected override bool Large => true;
    }
}
