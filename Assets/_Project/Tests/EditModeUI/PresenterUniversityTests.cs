using System.Collections.Generic;
using System.Linq;
using NthLife.Characters;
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
    /// 대학 화면(휴학 제안, 등록금, 연애 팝업, 졸업)에 보여 줄 값을 만들어요 (대학 4년 설계 4장, 구현 계획 Task 7).
    /// 문구는 모두 초안이에요.
    /// </summary>
    public sealed class PresenterUniversityTests
    {
        private SchoolLifeSession _school;
        private UniversitySession _univ;
        private AdmissionSession _admission;
        private UniversityPresenter _presenter;
        private PrototypeRulesData _rules;

        private void Enroll(string gender, int tier = 4)
        {
            _rules = TestData.Rules();
            var effects = new GaugeValues { stamina = 5, mental = 5, health = 5 };
            _school = new SchoolLifeSession(TestTables.Uniform(0, effects), TestData.Schools(), _rules, new FakeRandom());
            _school.Start(tier, gender, TestData.GeneralHigh);
            for (var i = 0; i < 3 * GameCalendar.SlotsPerYear; i++)
            {
                _school.Choose(_school.BeginSlot().Affordable[0]);
            }

            _admission = new AdmissionSession(_school, TestData.Schools(), TestData.Universities(),
                new FakeRandom(0.0), new PlayRandom());
            _admission.ChooseTrack("science");
            _admission.ContinueToPath();
            MajorOption option = _admission.MajorOptions()[0];
            _admission.Apply(option.Universities[0].id, option.Major.id);
            _univ = new UniversitySession(_school, _admission, TestData.Universities(), new FakeRandom());
            _univ.Begin();
            _presenter = new UniversityPresenter(_school, _univ, _rules);
        }

        // 대학생은 고교 계열이 아니라 전공에 맞는 옷이에요 (게시판 31).
        [Test]
        public void StudentsLookLikeTheirMajor()
        {
            Enroll("female");
            var town = new PrototypePresenter(_school, _rules, TestData.Schools());
            town.SetUniversity(_univ);
            GradeScreenData grade = town.Grade(false);
            Assert.That(grade.Stage, Is.EqualTo("university"));
            Assert.That(grade.Track, Is.EqualTo(LookStage.TrackOfMajor(_univ.Major.id)));
            Assert.That(grade.Track, Is.Not.EqualTo(LookStage.Casual));
        }

        private void SetMoney(long money) => _school.AddMoney(money - _school.Money);

        // 대학 12칸을 끝까지 다녀요. 등록금은 대출로 내고, 휴학 제안은 거절해요.
        private void Graduate()
        {
            while (!_school.IsSchoolLifeComplete)
            {
                CampusStep step;
                while ((step = _univ.NextStep()) != CampusStep.None)
                {
                    if (step == CampusStep.LeaveOffer)
                    {
                        _univ.DeclineLeave();
                    }
                    else
                    {
                        _univ.SettleTerm(true, false);
                    }
                }

                _school.Choose(_school.BeginSlot().Affordable[0]);
            }
        }

        [Test]
        public void SeasonalPhrase()
        {
            Assert.That(UiText.DoingPhrase(UniversityRules.SeasonalTitle, null), Is.EqualTo("계절학기 듣는 중"));
            Assert.That(UiText.SlotPhrase("계절학기 듣는 중", Place.School, true, false), Is.EqualTo("방학 · 계절학기 듣는 중"));
            Assert.That(UiText.DoingPhrase("전공 공부", null), Is.EqualTo("전공 공부 하는 중"));
        }

        [Test]
        public void LeaveOfferListsOnlyOptions()
        {
            Enroll("male");
            SetMoney(30000000);
            Assert.That(_presenter.LeaveOffer(kind => { }, () => { }).Options.Count, Is.EqualTo(5));
            Enroll("female");
            SetMoney(30000000);
            Assert.That(_presenter.LeaveOffer(kind => { }, () => { }).Options.Count, Is.EqualTo(4));
            SetMoney(0);
            Assert.That(_presenter.LeaveOffer(kind => { }, () => { }).Options.Count, Is.EqualTo(2));
        }

        [Test]
        public void LeaveOptionsCallTakeWithTheirKindAndUseTheDraftTexts()
        {
            Enroll("male");
            SetMoney(30000000);
            var taken = new List<LeaveKind>();
            var declined = 0;
            LeaveScreenData data = _presenter.LeaveOffer(taken.Add, () => declined++);
            data.Options.ForEach(option => option.Pick());
            data.Decline();
            Assert.That(taken, Is.EqualTo(_univ.LeaveOptions()));
            Assert.That(declined, Is.EqualTo(1));
            Assert.That(data.Title, Is.EqualTo("이번 해를 쉬어갈까요?"));
            Assert.That(data.DeclineLabel, Is.EqualTo("그대로 다니기"));
            Assert.That(data.Options.Select(option => option.Label), Is.EqualTo(new[]
            {
                "병역 · 체력 최대치 +10 · +13,050,000원",
                "어학연수 · 언어 +30 · −10,000,000원",
                "워킹홀리데이 · 언어 +10 · +13,050,000원",
                "유학 · 언어 +40 · −20,000,000원",
                "알바 1년 · +13,050,000원 · 체력 −15 · 경력 +2%p",
            }));
        }

        [Test]
        public void TermBillLinesMatchSession()
        {
            Enroll("female", 0); // 집에서 내 주는 돈이 없는 형편이에요 (결정 659)
            TermBill bill = _univ.CurrentBill();
            SetMoney(0);
            TermBillScreenData data = _presenter.TermBill((tuition, living) => { });
            Assert.That(data.Lines.Select(line => line.Name), Is.EqualTo(new[] { "등록금", "국가장학금 (2026년 기준)", "낼 돈" }));
            Assert.That(data.Lines.Select(line => line.Amount), Is.EqualTo(new[] { bill.Tuition, bill.Scholarship, bill.NetTuition }));
            Assert.That(data.CashOk, Is.False);
            Assert.That(data.CashNotice, Is.EqualTo("돈이 모자라 대출로 내요"));
            Assert.That(data.LoanLabel, Is.EqualTo("등록금 대출로 내기"));
            Assert.That(data.CashLabel, Is.EqualTo("현금으로 내기"));
            Assert.That(data.LivingLabel, Is.EqualTo("생활비 대출 2,000,000원 받기"));
            Assert.That(data.LoanNote, Does.EndWith(UiText.PolicyNotice), "제도 안내 (결정 733)");
            Assert.That(data.LoanNote, Does.Contain("연 1.7% 이자 (2026년 기준) ·"), "금리의 기준일 (AC-11)");
            SetMoney(30000000);
            Assert.That(_presenter.TermBill((tuition, living) => { }).CashOk, Is.True);
        }

        [Test] // 성적 장학금은 국가장학금과 따로 한 줄이에요 (91차 668)
        public void TermBillShowsTheMeritScholarship()
        {
            Enroll("female", 1); // 낼 돈이 남고 집에서 주는 돈은 없어요 (결정 659)
            TermBillScreenData data = GradedBill();
            Assert.That(data.Lines.Select(line => line.Name),
                Is.EqualTo(new[] { "등록금", "국가장학금 (2026년 기준)", "성적 장학금", "낼 돈" }));
            Assert.That(data.Lines[2].Amount, Is.EqualTo(UniversityRules.MeritScholarship));
        }

        [Test] // 장학금만으로 다 낸 학기는 집에서 냈다고 하지 않아요 (결정 659, 91차 668)
        public void TermBillPaidByScholarshipsDoesNotThankTheFamily()
        {
            Enroll("female", 0);
            TermBillScreenData data = GradedBill();
            Assert.That((data.Title, data.CashLabel), Is.EqualTo(("등록금은 장학금으로 다 내요", "확인")));
            Enroll("female");
            Assert.That(_presenter.TermBill((tuition, living) => { }).Title, Is.EqualTo("등록금은 집에서 내 줘요"));
        }

        // 바로 앞 학기가 A였던 대학의 청구서예요.
        private TermBillScreenData GradedBill()
        {
            UniversitySaveData save = _univ.ToSave();
            save.grade_points = save.grade_last = UniversityRules.GradeAPoints;
            save.grade_terms = 1;
            var graded = new UniversitySession(_school, _admission, TestData.Universities(), new FakeRandom());
            graded.Restore(save);
            return new UniversityPresenter(_school, graded, _rules).TermBill((tuition, living) => { });
        }

        [Test]
        public void TermBillButtonsPassTheChoicesOn()
        {
            Enroll("female");
            SetMoney(30000000);
            var calls = new List<string>();
            TermBillScreenData data = _presenter.TermBill((tuition, living) => calls.Add($"{tuition}/{living}"));
            data.Settle(true, false);
            data.Settle(false, true);
            Assert.That(calls, Is.EqualTo(new[] { "True/False", "False/True" }));
        }

        [Test]
        public void LeavePopupShowsTheLeaveAndItsEffect()
        {
            Enroll("male");
            FamilyPopupData data = _presenter.LeavePopup(LeaveKind.LanguageStudy);
            Assert.That(data.Title, Is.EqualTo("한 해를 쉬었어요"));
            Assert.That(data.Message, Is.EqualTo("어학연수 · 언어 +30 · −10,000,000원"));
        }

        // 워킹홀리데이는 번 돈과 배운 언어로 정리해요 (게시판 4). 병역의 끝은 전역 카드예요 (게시판 71).
        [Test]
        public void LeaveEndTellsWhatTheYearWas()
        {
            Enroll("male");
            FamilyPopupData working = _presenter.LeavePopup(LeaveKind.WorkingHoliday);
            Assert.That(working.Title, Is.EqualTo("워킹홀리데이를 다녀왔어요"));
            Assert.That(working.Message, Does.Contain("일하며 번 돈 +")
                .And.Contain($"배운 언어 +{UniversityRules.WorkingHolidayGain}"));
            FamilyPopupData military = _presenter.LeavePopup(LeaveKind.Military);
            Assert.That(military.Title, Is.EqualTo("전역했어요"));
            Assert.That(military.Message, Does.Contain($"최대 {_school.MaxOf(GaugeType.Stamina)}"));
        }

        [TestCase(LeaveKind.Military, false, "drill", "sports")]
        [TestCase(LeaveKind.Military, true, "barracks", "sports")] // 자면 지도가 rest로 보여요
        [TestCase(LeaveKind.LanguageStudy, false, "academy_class", "write")]
        [TestCase(LeaveKind.WorkingHoliday, false, "cafe_abroad", "idle")]
        [TestCase(LeaveKind.StudyAbroad, true, "dorm", "write")]
        [TestCase(LeaveKind.PartTimeYear, false, null, "idle")]
        public void EveryLeaveHasItsPlace(LeaveKind kind, bool asleep, string scene, string action)
        {
            Assert.That(UniversityPresenter.SpanScene(kind, asleep), Is.EqualTo(scene));
            Assert.That(UniversityPresenter.SpanAction(kind), Is.EqualTo(action));
        }

        // 엽서는 두 번, 첫 휴가는 한 번이에요. 여러 날을 건너뛰면 마지막 것만 보여요 (E-08).
        [Test]
        public void SpanCardsComeOnTheirDays()
        {
            Assert.That(UniversityPresenter.SpanCard(LeaveKind.Military, 99, 100).Title, Is.EqualTo("첫 휴가"));
            Assert.That(UniversityPresenter.SpanCard(LeaveKind.Military, 100, 364), Is.Null);
            Assert.That(UniversityPresenter.SpanCard(LeaveKind.PartTimeYear, 0, 364), Is.Null);
            FamilyPopupData first = UniversityPresenter.SpanCard(LeaveKind.StudyAbroad, 119, 120);
            FamilyPopupData last = UniversityPresenter.SpanCard(LeaveKind.StudyAbroad, 0, 364);
            Assert.That(first.Title, Is.EqualTo("엽서"));
            Assert.That(last.Message, Is.Not.EqualTo(first.Message));
            FamilyPopupData second = UniversityPresenter.SpanCard(LeaveKind.StudyAbroad, 239, 240);
            Assert.That(last.Message, Is.EqualTo(second.Message));
        }

        [Test]
        public void TheClockAgesOneYearPerLeave()
        {
            Enroll("male");
            SetMoney(30000000);
            var town = new PrototypePresenter(_school, _rules, TestData.Schools());
            Assert.That(town.Grade(false).Hud.Time, Does.StartWith("20세 · 대학 1학년"));
            _univ.TakeLeave(LeaveKind.LanguageStudy);
            Assert.That(town.Grade(false).Hud.Time, Does.StartWith("21세 · 대학 1학년"));
        }

        [Test]
        public void GraduationShowsMilitaryOnlyWhenNeeded()
        {
            Enroll("male");
            Graduate();
            var served = 0;
            GraduationScreenData male = _presenter.Graduation(() => served++, () => { });
            Assert.That(male.NeedsMilitary, Is.True);
            Assert.That(male.MilitaryText, Is.EqualTo("입사 전에 병역을 다녀와야 해요"));
            Assert.That(male.ServeLabel, Is.EqualTo("병역 가기"));
            Assert.That(male.FinishLabel, Is.EqualTo("졸업하기"));
            male.Serve();
            Assert.That(served, Is.EqualTo(1));
            Enroll("female");
            Graduate();
            Assert.That(_presenter.Graduation(() => { }, () => { }).NeedsMilitary, Is.False);
        }

        [Test]
        public void GraduationLetsFinishBeforeMilitary()
        {
            Enroll("male");
            Graduate();
            GraduationScreenData data = _presenter.Graduation(() => { }, () => { });
            Assert.That(data.NeedsMilitary, Is.True);
            Assert.That(data.CanFinish, Is.True, "병역은 입사 전까지라 졸업은 먼저 할 수 있어요 (R3)");
            var assets = AssetDatabase.LoadAssetAtPath<UiAssets>("Assets/_Project/Art/UI/UiAssets.asset");
            var root = new GameObject("root", typeof(RectTransform), typeof(Canvas));
            try
            {
                var go = new GameObject("GraduationView", typeof(RectTransform));
                go.transform.SetParent(root.transform, false);
                GraduationView view = go.AddComponent<GraduationView>();
                view.EnsureBuilt(new UiFactory(assets));
                view.Bind(data);
                // 위쪽 칩 줄의 시간 칩도 버튼이라(결정 412) 칩 줄 밖의 버튼만 세어요.
                UnityEngine.UI.Button[] buttons = view.GetComponentsInChildren<UnityEngine.UI.Button>()
                    .Where(button => button.GetComponentInParent<HudBar>() == null).ToArray();
                Assert.That(buttons.Length, Is.EqualTo(2), "[병역 가기]와 [졸업하기]");
                Assert.That(buttons.All(button => button.interactable), Is.True);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void SummaryMentionsLeaveAndLoan()
        {
            Enroll("female");
            _univ.TakeLeave(LeaveKind.PartTimeYear);
            Graduate();
            string summary = _presenter.GraduationSummary();
            Assert.That(summary, Does.Contain("휴학 1번"));
            Assert.That(summary, Does.Contain("학자금 대출 " + UiText.Number(_univ.Loan.Borrowed) + "원"));
            Assert.That(summary, Does.Not.Contain("솔로"), "연애 상태는 지금 가족 줄이 알려요 (게시판 68)");
            Assert.That(_presenter.Graduation(() => { }, () => { }).Lines, Does.Contain("휴학 1번").And.Contain("솔로"));
        }

        [Test]
        public void PlaceNamesTurnCampus()
        {
            Assert.That(UiText.TownName(Place.School, false), Is.EqualTo("학교"));
            Assert.That(UiText.TownName(Place.Academy, false), Is.EqualTo("학원"));
            Assert.That(UiText.TownName(Place.School, true), Is.EqualTo("대학"));
            Assert.That(UiText.TownName(Place.Academy, true), Is.EqualTo("도서관"));
            Assert.That(UiText.TownName(Place.Home, true), Is.EqualTo("집 쉬기"));
            Enroll("female");
            Assert.That(new PrototypePresenter(_school, _rules, TestData.Schools()).Grade(false).Campus, Is.True);
        }

        [Test]
        public void TownButtonsReadCampusNamesInUniversity()
        {
            Enroll("female");
            var assets = AssetDatabase.LoadAssetAtPath<UiAssets>("Assets/_Project/Art/UI/UiAssets.asset");
            var root = new GameObject("root", typeof(RectTransform), typeof(Canvas));
            try
            {
                var go = new GameObject("GradeView", typeof(RectTransform));
                go.transform.SetParent(root.transform, false);
                GradeView view = go.AddComponent<GradeView>();
                view.EnsureBuilt(new UiFactory(assets));
                view.Bind(new PrototypePresenter(_school, _rules, TestData.Schools()).Grade(false));
                List<string> names = view.Map.GetComponentsInChildren<TMP_Text>().Select(text => text.text).ToList();
                Assert.That(names, Does.Contain("대학"));
                Assert.That(names, Does.Contain("도서관"));
                Assert.That(names, Does.Not.Contain("학교"));
                Assert.That(names, Does.Not.Contain("학원"));
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }
    }
}
