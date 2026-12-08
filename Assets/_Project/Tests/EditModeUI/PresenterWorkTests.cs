using System.Linq;
using NthLife.Core;
using NthLife.DataModels;
using NthLife.Gauges;
using NthLife.Life;
using NthLife.Tests;
using NUnit.Framework;
using TMPro;

namespace NthLife.UI.Tests
{
    /// <summary>
    /// 직장 화면에 보여 줄 값이에요: 연말 결산 카드, 직장 HUD 시간 줄, 닫힌 이유, 정년 마무리 줄
    /// (직장 뼈대 구현 계획 Task 5, 설계 3-2·3-5·3-7). 문구는 모두 초안이에요.
    /// </summary>
    public sealed class PresenterWorkTests
    {
        [Test]
        public void HireButtonSaysFirstCommute()
        {
            JobPlay play = JobPlay.Graduated("female");
            play.ReachSeason(Career.Office);
            Assert.That(play.ApplyAndDecide("C", true).Hired, Is.True);
            play.Job.ConfirmHire();
            Assert.That(play.Presenter().Hire(() => { }).StartLabel, Is.EqualTo("첫 출근하기"));
        }

        [Test]
        public void YearEndLinesInOrder()
        {
            WorkPlay play = WorkPlay.Begin(borrowed: 10000000);
            play.Year();
            YearEndScreenData data = play.Presenter().YearEnd(p => { }, () => { });
            Assert.That(data.ShowRepay, Is.True);
            Assert.That(data.Lines.Count, Is.EqualTo(5));
            string[] heads = { "성과급", "승진", "직장 학습", "학자금", "한 해" };
            for (int i = 0; i < heads.Length; i++)
            {
                Assert.That(data.Lines[i], Does.StartWith(heads[i]), $"{i + 1}번째 줄");
            }

            YearEndReport report = play.Work.Preview();
            Assert.That(data.Lines[3], Does.Contain(UiText.Number(report.LoanLeft)));
            Assert.That(data.Lines[4], Does.Contain(UiText.Number(report.YearPay)));
            Assert.That(data.Lines[4], Does.Contain(UiText.Number(report.YearLiving)));
        }

        [Test]
        public void NoLoanHidesRepay()
        {
            WorkPlay play = WorkPlay.Begin();
            play.Year();
            YearEndScreenData data = play.Presenter().YearEnd(p => { }, () => { });
            Assert.That(data.ShowRepay, Is.False);
            Assert.That(data.Lines.Count, Is.EqualTo(4));
            Assert.That(data.Lines.Any(line => line.StartsWith("학자금")), Is.False);
            Assert.That(data.Lines[3], Does.StartWith("한 해"));
        }

        [Test]
        public void YearEndTitleHudAndActions()
        {
            WorkPlay play = WorkPlay.Begin(borrowed: 10000000);
            play.Year();
            int moneyBefore = play.School.Money;
            int picked = 0;
            var confirmed = 0;
            YearEndScreenData data = play.Presenter().YearEnd(p => picked = p, () => confirmed++);
            Assert.That(data.Title, Is.EqualTo($"{play.School.Age}세 결산"));
            Assert.That(data.Hud.Money, Is.EqualTo(moneyBefore));
            Assert.That(data.RepayPercent, Is.EqualTo(10));
            data.PickRepay(20);
            data.Confirm();
            Assert.That(picked, Is.EqualTo(20));
            Assert.That(confirmed, Is.EqualTo(1));
            Assert.That(play.School.Money, Is.EqualTo(moneyBefore), "카드를 그리기만 해서는 돈이 바뀌지 않아요");
            Assert.That(play.Work.YearEndPending, Is.True);
        }

        [Test]
        public void RepayPercentChangesTheNumbers()
        {
            WorkPlay play = WorkPlay.Begin(borrowed: 10000000);
            play.Year();
            WorkPresenter presenter = play.Presenter();
            string tenLine = presenter.YearEnd(p => { }, () => { }).Lines[3];
            play.Work.SetRepayPercent(20);
            YearEndScreenData twenty = presenter.YearEnd(p => { }, () => { });
            Assert.That(twenty.RepayPercent, Is.EqualTo(20));
            Assert.That(twenty.Lines[3], Is.Not.EqualTo(tenLine));
        }

        [Test]
        public void PromotionLineReadsTheOutcome()
        {
            WorkPlay play = WorkPlay.Begin();
            play.Year();
            string line = play.Presenter().YearEnd(p => { }, () => { }).Lines[1];
            Assert.That(line, Does.StartWith("승진"));
            Assert.That(play.Work.Preview().Promotion, Is.EqualTo(PromotionOutcome.NotYet));
            Assert.That(line, Does.Contain("아직"));
        }

        [Test]
        public void WorkHudTime()
        {
            WorkPlay play = WorkPlay.Begin();
            var town = new PrototypePresenter(play.School, play.Rules, TestData.Schools());
            town.SetWork(play.Work);
            Assert.That(town.Grade(false).Hud.Time, Is.EqualTo($"{play.School.Age}세 · 사원 · 상반기"));
            play.Slot(Place.Home);
            Assert.That(town.Grade(false).Hud.Time, Is.EqualTo($"{play.School.Age}세 · 사원 · 여름"));
            play.Slot(Place.Home);
            Assert.That(town.Grade(false).Hud.Time, Is.EqualTo($"{play.School.Age}세 · 사원 · 하반기"));
        }

        [Test]
        public void WorkTermsAndTownNames()
        {
            Assert.That(UiText.WorkTime(34, "과장", 0), Is.EqualTo("34세 · 과장 · 상반기"));
            Assert.That(UiText.WorkTerm(1), Is.EqualTo("여름"));
            Assert.That(UiText.WorkTerm(2), Is.EqualTo("하반기"));
            Assert.That(UiText.TownName(Place.Home, "work"), Is.EqualTo("집 쉬기"));
            Assert.That(UiText.TownName(Place.HomeStudy, "work"), Is.EqualTo("공부"));
            Assert.That(UiText.TownName(Place.School, "work"), Is.EqualTo("회사"));
            Assert.That(UiText.TownName(Place.Academy, "work"), Is.EqualTo("부업"));
            Assert.That(UiText.TownName(Place.Playground, "work"), Is.EqualTo("취미"));
            Assert.That(UiText.TownName(Place.Outing, "work"), Is.EqualTo("여행"));
        }

        [Test]
        public void WorkTimeWinter()
        {
            Assert.That(UiText.WorkTime(34, "과장", 3), Is.EqualTo("34세 · 과장 · 겨울"));
            Assert.That(UiText.WorkTerm(GameCalendar.WinterSlot), Is.EqualTo("겨울"));
        }

        [Test]
        public void WorkDateUsesWorkTermsAndSchoolDateIsUnchanged()
        {
            Assert.That(UiText.WorkDate(1, 24), Is.EqualTo("7월 25일 · 여름"));
            Assert.That(UiText.WorkDate(0, 0), Is.EqualTo("3월 1일 · 상반기"));
            Assert.That(UiText.WorkDate(2, 999), Is.EqualTo("12월 31일 · 하반기"), "날 번호는 칸 안으로 맞춰요");
            Assert.That(UiText.WorkDate(3, 999), Is.EqualTo("2월 28일 · 겨울"));
            Assert.That(UiText.SlotDate(1, 24), Is.EqualTo("7월 25일 · 여름방학"));
        }

        [Test]
        public void WorkPhraseHasNoVacation()
        {
            Assert.That(UiText.SlotPhrase("쉬기 하는 중", Place.Home, true, false), Is.EqualTo("방학 · 집에서 쉬는 중"));
            Assert.That(UiText.SlotPhrase("쉬기 하는 중", Place.Home, true, true), Is.EqualTo("쉬기 하는 중"));
            Assert.That(UiText.SlotPhrase("공부 하는 중", Place.Academy, true, true), Is.EqualTo("공부 하는 중"));
            Assert.That(UiText.SlotPhrase("공부 하는 중", Place.Academy, false, false), Is.EqualTo("공부 하는 중"));
        }

        [Test]
        public void FinalHistoryLabelsWorkSlotsAsWorkYears()
        {
            WorkPlay play = WorkPlay.Begin();
            play.Year();
            play.Year();
            var presenter = new PrototypePresenter(play.School, play.Rules, TestData.Schools());
            var rows = presenter.Final(0f).History;
            int start = play.School.WorkStartSlot;
            Assert.That(start, Is.EqualTo(4 * GameCalendar.SlotsPerYear));
            Assert.That(rows[start - 1].Key, Is.EqualTo("취업 준비 1년차 · 겨울방학"), "직장 앞 칸은 그대로예요");
            string[] expected =
            {
                "직장 1년차 · 상반기", "직장 1년차 · 여름", "직장 1년차 · 하반기", "직장 1년차 · 겨울",
                "직장 2년차 · 상반기", "직장 2년차 · 여름", "직장 2년차 · 하반기", "직장 2년차 · 겨울",
            };
            for (int i = 0; i < expected.Length; i++)
            {
                Assert.That(rows[start + i].Key, Is.EqualTo(expected[i]), $"{i + 1}번째 직장 칸");
            }
        }

        [Test]
        public void ShortSlotWithoutWorkIsUnchanged()
        {
            PrototypeRulesData rules = TestData.Rules();
            int perYear = GameCalendar.SlotsPerYear;
            Assert.That(UiText.ShortSlot(3 * perYear + 1, rules, 0), Is.EqualTo("대학 1학년 · 여름방학"));
            Assert.That(UiText.ShortSlot(3 * perYear + 1, rules, 0, 4, -1), Is.EqualTo("대학 1학년 · 여름방학"));
            Assert.That(UiText.ShortSlot(perYear + 1, rules, 0, 0, 4 * perYear), Is.EqualTo("고2 · 여름방학"),
                "직장 앞 칸은 학교 이름이에요");
        }

        [Test]
        public void ClosedReasons()
        {
            WorkPresenter office = WorkPlay.Begin().Presenter();
            Assert.That(office.ClosedReason(Place.Academy), Is.EqualTo("개발자만 할 수 있어요"));
            foreach (Place open in new[] { Place.Home, Place.HomeStudy, Place.Work, Place.Outing, Place.Playground })
            {
                Assert.That(office.ClosedReason(open), Is.Null, open.ToString());
            }

            WorkPresenter developer = WorkPlay.Begin(Career.Developer).Presenter();
            Assert.That(developer.ClosedReason(Place.Academy), Is.Null, "개발자는 부업을 할 수 있어요");
            Assert.That(developer.ClosedReason(Place.Playground), Is.Null, "[취미]는 워라밸 카드를 열어요");
        }

        // 직장의 [취미]는 연 취미가 없어도 워라밸 카드를 여는 버튼이라 닫혀 보이지 않고 "워라밸 N점"이에요 (최종 리뷰 Important 1).
        [Test]
        public void WorkTownHobbyButtonLooksOpenWithPoints()
        {
            WorkPlay play = WorkPlay.Begin(Career.Developer); // 회사원은 [부업]이 닫혀 "쉬어요"가 따로 보여요
            play.Work.DeclineOvertime();
            var loop = new TownLoop(play.School, play.Rules);
            Assert.That(loop.ClosedForStage(Place.Playground), Is.True, "연 취미가 없어요");
            var assets = UnityEditor.AssetDatabase.LoadAssetAtPath<UiAssets>("Assets/_Project/Art/UI/UiAssets.asset");
            var root = new UnityEngine.GameObject(
                "root", typeof(UnityEngine.RectTransform), typeof(UnityEngine.Canvas));
            try
            {
                var go = new UnityEngine.GameObject("GradeView", typeof(UnityEngine.RectTransform));
                go.transform.SetParent(root.transform, false);
                GradeView view = go.AddComponent<GradeView>();
                view.EnsureBuilt(new UiFactory(assets));
                view.Bind(new PrototypePresenter(play.School, play.Rules, TestData.Schools()).Grade(false));
                view.Map.SetAffordable(loop, play.Work);
                TMP_Text[] texts = view.Map.GetComponentsInChildren<TMP_Text>();
                Assert.That(texts.Select(t => t.text), Does.Not.Contain("쉬어요"));
                TMP_Text note = texts.Single(t => t.text == "워라밸 1점");
                Assert.That(note.color, Is.Not.EqualTo(UiTheme.DangerInk), "닫힌 빨간 글자가 아니에요");
                view.Map.SetAffordable(loop, null);
                texts = view.Map.GetComponentsInChildren<TMP_Text>();
                Assert.That(texts.Select(t => t.text), Does.Contain("쉬어요"), "직장이 아니면 원래대로");
                Assert.That(texts.Select(t => t.text), Does.Not.Contain("워라밸 1점"));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void RetiredFinal()
        {
            WorkPlay play = WorkPlay.Begin(borrowed: 10000000);
            play.Year();
            play.Work.Settle();
            WorkPresenter presenter = play.Presenter();
            (string headline, string title) = presenter.RetiredTitle();
            Assert.That(headline, Is.EqualTo("정년퇴직!"));
            Assert.That(title, Is.EqualTo("테스트 사원"));
            string line = presenter.FinalLine();
            Assert.That(line, Does.Contain("테스트 사원"));
            Assert.That(line, Does.Contain("근속 1년"));
            Assert.That(line, Does.Contain($"모은 돈 {UiText.Number(play.School.Money)}원"));
            Assert.That(line, Does.Contain($"남은 학자금 {UiText.Number(play.Work.Loan.Balance)}원"));
        }
    }

    /// <summary>직장 화면 테스트가 함께 쓰는 판 진행 도우미예요 (Core의 WorkSessionTests 도우미와 같은 칸 진행).</summary>
    internal sealed class WorkPlay
    {
        public SchoolLifeSession School { get; private set; }
        public WorkSession Work { get; private set; }
        public PrototypeRulesData Rules { get; private set; }

        /// <summary>고교 3년·취준 한 해를 마치고 직장을 시작해요. 진로 능력치는 40이에요.</summary>
        public static WorkPlay Begin(Career career = Career.Office, int borrowed = 0)
        {
            var play = new WorkPlay { Rules = TestData.Rules() };
            play.School = new SchoolLifeSession(TestData.Choices(), TestData.Schools(), play.Rules, new FakeRandom());
            play.School.Start(4, "male", TestData.GeneralHigh);
            play.PlayRandom(3 * GameCalendar.SlotsPerYear);
            play.School.AddJobPrepYear();
            play.PlayRandom(GameCalendar.SlotsPerYear);
            play.Refill();
            var start = new WorkStart
            {
                CompanyGrade = "C", CompanyName = "테스트", Career = career, Education = Education.University,
                BasePay = 2000000, FirstPromotionYears = 4,
            };
            GaugeType ability = JobPrepRules.CareerAbility(career, Education.University);
            play.School.AddGauge(ability, 40 - play.School.Gauges.Get(ability));
            var loan = new LoanLedger();
            loan.Borrow(borrowed);
            play.Work = new WorkSession(play.School, start, loan);
            play.Work.Begin();
            return play;
        }

        public WorkPresenter Presenter() => new WorkPresenter(School, Work, Rules);

        /// <summary>칸 하나를 그 장소로 지나요.</summary>
        public void Slot(Place place)
        {
            Refill();
            School.BeginSlot();
            School.ChooseAtPlace(place, School.PickForPlace(place));
        }

        /// <summary>한 해(칸 4개)를 집에서 쉬어 지나요.</summary>
        public void Year()
        {
            for (var i = 0; i < GameCalendar.SlotsPerYear; i++)
            {
                Slot(Place.Home);
            }
        }

        private void PlayRandom(int count)
        {
            for (var i = 0; i < count; i++)
            {
                School.Choose(School.BeginSlot().Affordable[0]);
            }
        }

        private void Refill()
        {
            foreach (GaugeType type in GaugeTypes.Survival)
            {
                School.Gauges.Set(type, 100);
            }
        }
    }
}
