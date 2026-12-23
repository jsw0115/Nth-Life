using System.Collections.Generic;
using System.Linq;
using NthLife.Life;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace NthLife.UI.Tests
{
    /// <summary>면접관 얼굴·말풍선·면접실과 회사 분위기별 말투예요 (게시판 10). 문구는 모두 초안이에요.</summary>
    public sealed class InterviewerTests
    {
        private GameObject _root;
        private QuizView _view;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("root", typeof(RectTransform), typeof(Canvas));
            var go = new GameObject("QuizView", typeof(RectTransform));
            go.transform.SetParent(_root.transform, false);
            _view = go.AddComponent<QuizView>();
            _view.EnsureBuilt(new UiFactory(
                AssetDatabase.LoadAssetAtPath<UiAssets>("Assets/_Project/Art/UI/UiAssets.asset")));
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_root);

        private static List<QuizScreenData> Interview(string grade)
        {
            JobPlay play = JobPlay.Graduated("female");
            play.ReachSeason(Career.Office);
            JobApplication app = play.Job.Apply(grade);
            var screens = new List<QuizScreenData>();
            while (!app.Interview.Done)
            {
                screens.Add(play.Presenter().Quiz(app.Interview, JobPresenter.InterviewTitle(app.Company), i => { }));
                app.Interview.Answer(0);
                app.Interview.Next();
            }

            return screens;
        }

        [Test]
        public void OnlyInterviewsHaveAnInterviewer()
        {
            JobPlay play = JobPlay.Graduated("female");
            play.ReachSeason(Career.Developer);
            InterviewSession coding = play.Job.Apply("C").CodingTest;
            Assert.That(play.Presenter().Quiz(coding, JobPresenter.CodingTitle, i => { }).Interviewer, Is.Null);
            Assert.That(Interview("C").All(screen => screen.Interviewer.Company == "다솜테크"), Is.True);
        }

        [Test]
        public void ToneFollowsTheCompanyMood()
        {
            Dictionary<string, List<string>> lines = Companies.All.ToDictionary(
                c => c.Grade, c => Interview(c.Grade).Select(screen => screen.Interviewer.Line).ToList());
            foreach (List<string> said in lines.Values)
            {
                Assert.That(said.Distinct().Count(), Is.EqualTo(3), "처음·중간·마지막 말이 달라요");
                Assert.That(said.Skip(1).Take(said.Count - 2).Distinct().Count(), Is.EqualTo(1));
            }

            Assert.That(new[] { "S", "A", "B" }.Select(g => lines[g][0]).Distinct().Count(), Is.EqualTo(3));
            Assert.That(lines["C"][0], Is.EqualTo(lines["S"][0]), "분위기가 같은 회사는 말투도 같아요");
            foreach (string word in new[] { "협업", "도전", "안정" })
            {
                Assert.That(string.Concat(lines.Values.SelectMany(said => said)), Does.Not.Contain(word), "결정 134");
            }
        }

        [Test]
        public void InterviewShowsTheRoomFaceAndBubble()
        {
            QuizScreenData data = Interview("S")[0];
            _view.Bind(data);
            Assert.That(Rig().Dressed, Is.True);
            string bubble = string.Join("\n", Find("말풍선").GetComponentsInChildren<TMP_Text>().Select(t => t.text));
            Assert.That(bubble, Does.Contain(data.Interviewer.Line).And.Contain(data.Question));
            data.Interviewer = null;
            _view.Bind(data);
            Assert.That(Find("면접실"), Is.Null, "코딩 테스트와 승진 시험은 지금 그대로예요");
        }

        [Test]
        public void SameCompanyKeepsTheSameFace()
        {
            var faces = new HashSet<string>();
            foreach (Company company in Companies.All)
            {
                string first = FaceOf(company.Name);
                Assert.That(FaceOf(company.Name), Is.EqualTo(first));
                faces.Add(first);
            }

            Assert.That(faces.Count, Is.GreaterThanOrEqualTo(4), "회사마다 다른 사람으로 보여요");
        }

        private string FaceOf(string company)
        {
            _view.Bind(new QuizScreenData { Interviewer = new InterviewerData { Company = company, Line = "네" } });
            return Rig().Look.Key;
        }

        private CharacterRig Rig() => Find("면접실").GetComponentInChildren<CharacterRig>();

        private Transform Find(string name) =>
            _view.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name);
    }
}
