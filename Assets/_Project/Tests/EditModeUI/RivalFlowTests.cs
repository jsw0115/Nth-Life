using System;
using System.Linq;
using NthLife.DataModels;
using NthLife.Gauges;
using NthLife.Life;
using NthLife.Tests;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace NthLife.UI.Tests
{
    /// <summary>
    /// 소꿉친구 라이벌의 장면 셋이 게임 흐름에 이어졌는지 봐요 (구현계획_라이벌장면 Task 2, 결정 514~518).
    /// </summary>
    public sealed class RivalFlowTests
    {
        private const string IntroTitle = "소꿉친구";
        private const string MockTitle = "고3 모의고사";
        private const int SchoolSlots = 12;

        [Test] // 친구 얼굴 그림은 한 번만 만들어요. 카드를 띄울 때마다 새 텍스처가 쌓이지 않게요 (게시판 18).
        public void RivalFaceIsDrawnOnce()
        {
            var parts = AssetDatabase.LoadAssetAtPath<CharacterParts>("Assets/_Project/Art/UI/CharacterParts.asset");
            Rival rival = Rival.From(new RivalSaveData { name = "민지", gender = "female" });
            Texture2D face = RivalPresenter.Face(parts, rival);
            Assert.That(face, Is.Not.Null);
            Assert.That(RivalPresenter.Face(parts, rival), Is.SameAs(face));
        }

        [Test]
        public void IntroThenMockThenExamLine()
        {
            using (TownRig rig = NewLife())
            {
                Rival rival = rig.Get<Rival>("_rival");
                AssertIntro(rig, rival);
                ConfirmWithoutEffect(rig);
                Assert.That(rig.Reload().Data.life.rival.seen, Is.EqualTo(1));
                PlayUntil(rig, () => BetShown(rig));
                Assert.That(rig.Session.SlotsDone, Is.EqualTo(RivalRules.MockSlots), "9번째 칸을 시작하기 전이에요");
                EndingFlowTests.Click(rig, "피하기");
                AssertMock(rig, rival);
                AssertMockComesBack(rig);
                ConfirmWithoutEffect(rig);
                Assert.That(rig.Reload().Data.life.rival.seen, Is.EqualTo(2));
                TakeExam(rig);
                int score = rival.ExamScore(SuneungRules.NewestCuts);
                string line = $"소꿉친구 {rival.Name} · {SuneungSystem.GradeOf(score, false)}등급 · {score:0.0}점 · ";
                Assert.That(ExamTexts(rig), Has.Some.StartWith(line), "나와의 차이도 보여요 (게시판 14)");
            }
        }

        // 재수하면 친구는 이미 대학에 갔어요. 같은 점수를 올해 점수처럼 다시 적지 않아요 (게시판 83-3).
        [TestCase(1, "작년에")]
        [TestCase(2, "2년 전에")]
        public void RetakeExamLineSaysTheRivalAlreadyEnrolled(int retakes, string when)
        {
            using (TownRig rig = SeenIntro(SchoolSlots))
            {
                for (var i = 0; i < retakes; i++)
                {
                    ToPathPick(rig).StartRetake();
                    PassSlots(rig, rig.Session.HighSchoolSlots - rig.Session.SlotsDone);
                    rig.Call("ShowTrackPick");
                }

                rig.Get<AdmissionSession>("_admissionSession").ChooseTrack(SuneungRules.Science);
                rig.Call("ShowExamResult");
                // 실력 40을 놀이 수능 점수로 바꾸면 55점이에요 (게시판 14).
                Assert.That(ExamTexts(rig), Has.Member($"소꿉친구 바다 · {when} 53.0점으로 대학에 갔어요"));
            }
        }

        // 고3 모의고사 카드는 고2 마지막 칸이 끝난 뒤(해 끝) 떠요. 상단 칩도 카드와 같은 고3 첫 칸이에요 (결정 527·575).
        [Test]
        public void MockCardChipIsNewYear()
        {
            using (TownRig rig = NewLife())
            {
                ConfirmWithoutEffect(rig);
                PlayUntil(rig, () => BetShown(rig));
                EndingFlowTests.Click(rig, "피하기");
                Assert.That(Title(rig), Is.EqualTo(MockTitle));
                rig.AssertTimeChipIsNextSlot("모의고사 카드");
            }
        }

        [Test]
        public void RivalWaitsForSaveNotice()
        {
            using (TownRig rig = TownRig.Build())
            {
                rig.Set("_rivalNames", ChildNames.All);
                rig.Set("_saveNotice", "백업에서 불러왔어요");
                Begin(rig);
                Assert.That(CardShown(rig), Is.False, "저장 안내와 겹치지 않아요");
                Assert.That(rig.Get<WorkCardPopup>("_workCard").gameObject.activeSelf, Is.True);
                rig.Set("_locked", false);
                rig.Call("CloseWorkCard");
                PlayUntil(rig, () => CardShown(rig));
                Assert.That(rig.Session.SlotsDone, Is.EqualTo(1), "다음 칸에 떠요");
                AssertIntro(rig, rig.Get<Rival>("_rival"));
            }
        }

        [Test]
        public void RivalCardComesBackIfNotConfirmed()
        {
            using (TownRig rig = NewLife())
            {
                Rival rival = rig.Get<Rival>("_rival");
                Assert.That(CardShown(rig), Is.True);
                Assert.That(rig.Reload().Data.life.in_progress, Is.True);
                using (TownRig resumed = TownRig.Resumed(rig.Files))
                {
                    AssertIntro(resumed, rival);
                    Assert.That(resumed.Reload().Data.life.rival.seen, Is.EqualTo(0));
                }
            }
        }

        [TestCase(1, "\"이번엔 졌네. 수능은 몰라.\"")]
        [TestCase(-1, "\"수능까지 따라올 수 있겠어?\"")]
        [TestCase(0, "\"똑같네. 수능에서 보자.\"")]
        public void MockLineFollowsWhoIsAhead(int lead, string line)
        {
            var rival = Rival.From(new RivalSaveData { name = "바다", gender = "male", score = 40 });
            FamilyPopupData card = RivalPresenter.Mock(rival, rival.MockScore + lead);
            Assert.That(card.Message.Split('\n').Last(), Is.EqualTo(line));
        }

        [Test]
        public void NoRivalNoCards()
        {
            using (TownRig rig = TownRig.Build())
            {
                Begin(rig);
                Assert.That(CardShown(rig), Is.False);
                PlayUntil(rig, () => CardShown(rig) || TrackPickShown(rig));
                Assert.That(CardShown(rig), Is.False);
                TakeExam(rig);
                Assert.That(ExamTexts(rig).Where(text => text.StartsWith(IntroTitle)), Is.Empty);
            }
        }

        [Test]
        public void MockShowsLateButNotAfterSchool()
        {
            using (TownRig rig = SeenIntro(RivalRules.MockSlots + 1))
            {
                rig.Call("NextSlot");
                Assert.That(BetShown(rig), Is.True);
            }
        }

        // 이어 하기에서 저장 안내를 못 띄우면 글이 남아요. 첫 칸이 아니면 카드를 막지 않아요.
        [Test]
        public void PendingSaveNoticeDoesNotBlockLaterSlots()
        {
            using (TownRig rig = SeenIntro(RivalRules.MockSlots))
            {
                rig.Set("_saveNotice", "저장 파일을 백업에서 불러왔어요");
                Assert.That(rig.Call("ShowRivalStep"), Is.True);
                Assert.That(BetShown(rig), Is.True);
            }
        }

        [Test]
        public void NoMockInRetakeYearOrAfterSchool()
        {
            using (TownRig rig = SeenIntro(SchoolSlots))
            {
                AdmissionSession admission = ToPathPick(rig);
                admission.StartRetake();
                Assert.That(rig.Call("ShowRivalStep"), Is.False, "재수 해");
                PassSlots(rig, rig.Session.HighSchoolSlots - rig.Session.SlotsDone);
                admission.FinishRetake();
                Assert.That(rig.Call("ShowRivalStep"), Is.False, "재수 뒤 진로 성향 고르기");
            }

            using (TownRig rig = SeenIntro(SchoolSlots))
            {
                ToPathPick(rig).SkipCollege();
                Assert.That(rig.Call("ShowRivalStep"), Is.False, "대학·직장 판");
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void NewLifeRollsNewRival(bool emptyPool)
        {
            using (TownRig rig = NewLife())
            {
                ConfirmWithoutEffect(rig);
                Rival old = rig.Get<Rival>("_rival");
                old.Seen = 2;
                if (emptyPool)
                {
                    rig.Set("_rivalNames", Array.Empty<string>());
                }

                NextLifeFromEnding(rig);
                Rival rival = rig.Get<Rival>("_rival");
                Assert.That(rival, Is.Not.SameAs(old));
                Assert.That(rival.Known, Is.EqualTo(!emptyPool), "앞 인생의 라이벌이 남지 않아요");
                Assert.That(rival.Seen, Is.EqualTo(0));
                Assert.That(rival.Name, Is.Not.EqualTo(rig.Get<string>("_name")).Or.Empty);
            }
        }

        // 이어받은 자녀 이름이 정해진 뒤에 뽑아요: 남는 이름이 내 이름뿐이면 라이벌이 없어요.
        [Test]
        public void RivalIsRolledAfterHeirName()
        {
            using (TownRig rig = TownRig.Build(NextLifeFlowTests.SeedParent()))
            {
                rig.Set("_rivalNames", new[] { "하늘" });
                NextLifeFlowTests.ChooseSecondChild(rig);
                Begin(rig, "OnSchoolPicked");
                Assert.That(rig.Get<string>("_name"), Is.EqualTo("하늘"));
                Assert.That(rig.Get<Rival>("_rival").Known, Is.False);
            }
        }

        // 내기를 받아 이기면 멘탈이 오르고, 져도 벌점은 없어요 (게시판 3-1-6, 결정 628).
        [TestCase(100, RivalRules.BetMental, "내기에서 이겼어요 · 멘탈 +5")]
        [TestCase(0, 0, "내기는 못 이겼어요 · 벌점은 없어요")]
        public void BetPaysOnlyAWin(int ability, int reward, string line)
        {
            using (TownRig rig = NewLife())
            {
                ConfirmWithoutEffect(rig);
                PlayUntil(rig, () => BetShown(rig));
                rig.Session.Gauges.Set(GaugeType.Language, ability);
                rig.Session.Gauges.Set(GaugeType.MathScience, ability);
                rig.Session.Gauges.Set(GaugeType.Mental, 50);
                EndingFlowTests.Click(rig, "내기 받기");
                Assert.That(Text(rig, 1), Does.Contain(line));
                rig.Set("_locked", false);
                rig.Call("OnPopupConfirmed");
                int mental = rig.Session.Gauges.Get(GaugeType.Mental) + rig.Session.SlotDecay(GaugeType.Mental);
                Assert.That(mental, Is.EqualTo(50 + reward));
            }
        }

        private static TownRig NewLife()
        {
            TownRig rig = TownRig.Build();
            rig.Set("_rivalNames", ChildNames.All);
            Begin(rig);
            return rig;
        }

        private static void Begin(TownRig rig) => rig.Call("BeginLife", 0, "female", TestData.GeneralHigh);

        private static void Begin(TownRig rig, string schoolPick)
        {
            rig.Set("_locked", false);
            rig.Call(schoolPick, TestData.GeneralHigh);
        }

        // 마무리 화면에서 [다음 인생] 카드로 태어나요 (판 버리기를 거치지 않는 길).
        private static void NextLifeFromEnding(TownRig rig)
        {
            JobFlowTests.EndEarly(rig);
            rig.Call("ShowFinal");
            rig.Controller.ShowOnlyStart();
            EndingFlowTests.Click(rig, "태어나기");
            Begin(rig, "OnSchoolPicked");
        }

        // 소개 카드를 본 라이벌이 있는 고교 판이에요. 칸은 수만 넘겨요.
        private static TownRig SeenIntro(int slotsDone)
        {
            TownRig rig = TownRig.Build();
            Begin(rig);
            var data = new RivalSaveData { name = "바다", gender = "female", score = 40, seen = 1 };
            rig.Set("_rival", Rival.From(data));
            PassSlots(rig, slotsDone);
            return rig;
        }

        private static void PassSlots(TownRig rig, int count)
        {
            for (int i = 0; i < count; i++)
            {
                rig.Session.PassRetiredSlot();
            }
        }

        private static AdmissionSession ToPathPick(TownRig rig)
        {
            var admission = rig.Get<AdmissionSession>("_admissionSession");
            admission.ChooseTrack(SuneungRules.Science);
            admission.ContinueToPath();
            return admission;
        }

        // 칸을 하나씩 끝까지 지나요 (고르는 칸은 첫 보기, 결과 화면은 확인). 학교 칸 수보다 많이 돌지 않아요.
        private static void PlayUntil(TownRig rig, Func<bool> done)
        {
            for (int i = 0; i < SchoolSlots && !done(); i++)
            {
                FinishSlot(rig);
            }

            Assert.That(done(), Is.True);
        }

        private static void FinishSlot(TownRig rig)
        {
            int slots = rig.Session.SlotsDone;
            rig.Refill();
            if (rig.Get<ChoiceView>("_choice").gameObject.activeSelf)
            {
                rig.Set("_locked", false);
                rig.Call("OnChoicePicked", rig.Loop.Slot.Affordable[0]);
            }

            rig.StepMap();
            rig.PassDaysUntil(() => rig.Session.SlotsDone > slots);
            if (rig.Get<ResultView>("_result").gameObject.activeSelf)
            {
                rig.Set("_locked", false);
                rig.Call("OnResultConfirmed");
            }

            bool Stopped() => rig.Loop.Slot != null || CardShown(rig) || BetShown(rig) || TrackPickShown(rig);
            for (int i = 0; i < 400 && !Stopped(); i++)
            {
                rig.Frame(TownLoop.MaxStep);
            }
        }

        private static void TakeExam(TownRig rig)
        {
            PlayUntil(rig, () => TrackPickShown(rig));
            rig.Get<AdmissionSession>("_admissionSession").ChooseTrack(SuneungRules.Science);
            rig.Call("ShowExamResult");
        }

        private static bool TrackPickShown(TownRig rig) => rig.Get<TrackPickView>("_trackPick").gameObject.activeSelf;

        private static bool CardShown(TownRig rig) =>
            rig.Get<FamilyEventPopup>("_familyEvent").gameObject.activeSelf;

        private static bool BetShown(TownRig rig) =>
            rig.Get<WorkCardPopup>("_workCard").gameObject.activeSelf && EndingFlowTests.Title(rig) == "모의고사 내기";

        private static string Text(TownRig rig, int index) => CardShown(rig)
            ? rig.Get<FamilyEventPopup>("_familyEvent").GetComponentsInChildren<TMP_Text>()[index].text
            : null;

        private static string Title(TownRig rig) => Text(rig, 0);

        private static string[] ExamTexts(TownRig rig) =>
            rig.Get<ExamResultView>("_examResult").GetComponentsInChildren<TMP_Text>().Select(t => t.text).ToArray();

        private static void AssertIntro(TownRig rig, Rival rival)
        {
            string sex = rival.Gender == "male" ? "남" : "여";
            Assert.That(Title(rig), Is.EqualTo(IntroTitle));
            Assert.That(Text(rig, 1),
                Is.EqualTo($"{rival.Name} · {sex} · 같은 동네에서 자랐어요\n\"고등학교에서도 지지 않을 거야.\""));
            var popup = rig.Get<FamilyEventPopup>("_familyEvent");
            Assert.That(popup.GetComponentsInChildren<UnityEngine.UI.RawImage>().Count(i => i.texture != null),
                Is.EqualTo(1), "친구의 얼굴 (게시판 18)");
        }

        private static void AssertMock(TownRig rig, Rival rival)
        {
            var gauges = rig.Session.Gauges;
            int mine = SuneungSystem.Estimate( // 내 점수도 수능과 같은 자예요 (게시판 14)
                (gauges.Get(GaugeType.Language) + gauges.Get(GaugeType.MathScience) + 1) / 2);
            string first = $"나 {mine}점 · {SuneungSystem.GradeOf(mine, false)}등급\n";
            string second = $"{rival.Name} {rival.MockScore}점 · {SuneungSystem.GradeOf(rival.MockScore, false)}등급\n";
            Assert.That(Title(rig), Is.EqualTo(MockTitle));
            Assert.That(Text(rig, 1), Does.StartWith(first + second));
        }

        private static void AssertMockComesBack(TownRig rig)
        {
            using (TownRig resumed = TownRig.Resumed(rig.Files))
            {
                EndingFlowTests.Click(resumed, "피하기"); // 저장은 내기 앞이라 내기부터 다시 골라요
                Assert.That(Title(resumed), Is.EqualTo(MockTitle));
                Assert.That(Text(resumed, 1), Is.EqualTo(Text(rig, 1)));
            }
        }

        // [확인]은 게이지·돈을 바꾸지 않아요. 이어서 시작한 칸의 용돈과 자연 감소만 반영돼요.
        private static void ConfirmWithoutEffect(TownRig rig)
        {
            long money = rig.Session.Money;
            int[] gauges = Gauges(rig);
            rig.Set("_locked", false);
            rig.Call("OnPopupConfirmed");
            Assert.That(rig.Session.Money - rig.Session.SlotAllowance, Is.EqualTo(money));
            int[] withoutDecay = Gauges(rig);
            foreach (GaugeType type in GaugeTypes.Survival)
            {
                withoutDecay[(int)type] += rig.Session.SlotDecay(type);
            }

            Assert.That(withoutDecay, Is.EqualTo(gauges));
        }

        private static int[] Gauges(TownRig rig) =>
            Enum.GetValues(typeof(GaugeType)).Cast<GaugeType>().Select(rig.Session.Gauges.Get).ToArray();
    }
}
