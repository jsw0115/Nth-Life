using System;
using System.Collections.Generic;
using System.Linq;
using NthLife.DataModels;
using NthLife.Gauges;
using NthLife.Life;
using NthLife.Tests;
using NUnit.Framework;
using TMPro;
using UnityEngine.UI;
using static NthLife.UI.Tests.EndingFlowTests;

namespace NthLife.UI.Tests
{
    /// <summary>
    /// 고객 게시판 둘째 묶음의 "글자·작은 고침과 새 규칙" 줄이에요 (게시판 8·20·21·39, 시뮬레이터에서 본 것, 결정 657~660).
    /// </summary>
    public sealed class Board2TextTests
    {
        private const int TermTuition = 3500000;

        // "-기"로 끝나는 일은 "-는 중"이에요. ㄹ 받침은 떨어져요.
        [TestCase("집에서 쉬기", "집에서 쉬는 중")]
        [TestCase("회사에서 더 일하기", "회사에서 더 일하는 중")]
        [TestCase("친구랑 놀기", "친구랑 노는 중")]
        [TestCase("문제집 풀기", "문제집 푸는 중")]
        [TestCase("앱 만들기", "앱 만드는 중")]
        [TestCase("책 읽기", "책 읽는 중")]
        [TestCase("미술 도구로 그리기", "미술 도구로 그리는 중")]
        [TestCase("정장 사기", "정장 사는 중")]
        [TestCase("운동하기", "운동하는 중")]
        [TestCase("인턴", "인턴 하는 중")]
        [TestCase("알바", "알바 하는 중")]
        public void TitlesReadAsDoing(string title, string expected) =>
            Assert.That(UiText.DoingPhrase(title, null), Is.EqualTo(expected));

        // 버는 보기는 "놀기"가 아니라 "일"이에요 (게시판 20).
        [TestCase("choice_univ_campus_job")]
        [TestCase("choice_univ_part_time")]
        public void EarningCardsAreTaggedAsWork(string id)
        {
            SchoolLifeSession school = HighSchool(2);
            var presenter = new PrototypePresenter(school, TestData.Rules(), TestData.Schools());
            var choices = new List<ChoiceData> { Choice(id) };
            var slot = new SlotStart { Options = choices, Affordable = choices };
            ChoiceCardData card = presenter.Choice(slot, c => { }, () => { }).Cards[0];
            Assert.That(UiText.Category(card.CategoryKey), Is.EqualTo("일"));
        }

        // 집에서 국가장학금을 빼고 남은 등록금의 0·0·20·50·100%를 내요 (결정 659).
        [TestCase(0, 500000)]
        [TestCase(1, 1300000)]
        [TestCase(2, 1360000)]
        [TestCase(3, 1500000)]
        [TestCase(4, 0)]
        public void FamilyPaysPartOfTuitionByWealth(int tier, int mine)
        {
            Enrolled(tier, out UniversitySession univ);
            Assert.That(univ.CurrentBill().Tuition, Is.EqualTo(TermTuition));
            Assert.That(univ.CurrentBill().NetTuition, Is.EqualTo(mine));
        }

        [Test]
        public void FullyPaidTermNeedsNoMoneyAndNoLoan()
        {
            SchoolLifeSession school = Enrolled(4, out UniversitySession univ);
            univ.DeclineLeave();
            school.AddMoney(-school.Money - 1000); // 빚처럼 음수여도 낼 돈이 없어요
            Assert.That(univ.CurrentBill().MustBorrowTuition, Is.False);
            univ.SettleTerm(false, false);
            Assert.That((school.Money, univ.Loan.Borrowed), Is.EqualTo((-1000L, 0)));
            Assert.That(univ.NextStep(), Is.EqualTo(CampusStep.None));
        }

        // 대학생 용돈은 고등학생의 2배예요 (결정 660).
        [TestCase(0)]
        [TestCase(4)]
        public void CollegeAllowanceIsDouble(int tier)
        {
            SchoolLifeSession school = Enrolled(tier, out UniversitySession univ);
            univ.DeclineLeave();
            univ.SettleTerm(true, false);
            int expected = school.SlotMoney(TestData.Rules().allowance_per_slot[tier] * 2);
            school.BeginSlot();
            Assert.That(school.SlotAllowance, Is.EqualTo(expected));
        }

        // 다 내 주면 고를 것이 없어서 [확인] 하나예요. 일부만 내 주면 그 줄이 보여요.
        [Test]
        public void TermBillShowsWhatTheFamilyPays()
        {
            SchoolLifeSession school = Enrolled(4, out UniversitySession univ);
            TermBillScreenData paid = Presenter(school, univ).TermBill((t, l) => { });
            Assert.That(paid.Lines.Select(l => l.Name),
                Is.EqualTo(new[] { "등록금", "국가장학금 (2026년 기준)", "집에서 내 줘요", "낼 돈" }));
            Assert.That(paid.Lines.Select(l => l.Text),
                Is.EqualTo(new[] { "3,500,000원", "0원", "3,500,000원", "0원" }));
            Assert.That((paid.CashOk, paid.CashLabel, paid.LoanLabel), Is.EqualTo((true, "확인", string.Empty)));

            school = Enrolled(0, out univ);
            TermBillScreenData mine = Presenter(school, univ).TermBill((t, l) => { });
            Assert.That(mine.Lines.Select(l => l.Name), Is.EqualTo(new[] { "등록금", "국가장학금 (2026년 기준)", "낼 돈" }));
        }

        // 생활비 대출을 켜면 버튼 글자가 바뀌고, 낼 돈이 없으면 [확인] 하나만 남아요 (게시판 21).
        [Test]
        public void TermBillViewTogglesTheLivingLoanLabel()
        {
            SchoolLifeSession school = Enrolled(4, out UniversitySession univ);
            using (TownRig rig = TownRig.Build())
            {
                var view = rig.Get<TermBillView>("_termBill");
                var calls = new List<string>();
                view.Bind(Presenter(school, univ).TermBill((tuition, living) => calls.Add($"{tuition}/{living}")));
                Assert.That(Labels(view), Is.EqualTo(new[] { "생활비 대출 2,000,000원 받기", "확인" }));
                Press(view, "생활비 대출 2,000,000원 받기");
                Assert.That(Labels(view), Is.EqualTo(new[] { "생활비 대출 2,000,000원 안 받기", "확인" }));
                Press(view, "확인");
                Assert.That(calls, Is.EqualTo(new[] { "False/True" }));
            }
        }

        // 이직 제안은 한 등급 위예요. 맨 위이거나 고졸이라 아직 못 가는 회사면 한 등급 아래예요 (게시판 49).
        [TestCase("E", Education.HighSchool, 2, "D")]
        [TestCase("B", Education.University, 2, "A")]
        [TestCase("B", Education.HighSchool, 2, "C")]
        [TestCase("B", Education.HighSchool, 3, "A")]
        [TestCase("S", Education.University, 9, "A")]
        public void TransferOfferPicksTheCompanyNextUp(string now, Education education, int years, string offered) =>
            Assert.That(HiringRules.OfferedGrade(now, education, years), Is.EqualTo(offered));

        // 노후에 생활비 빚으로 끝난 판에도 입학·대학·가족 줄이 있어요 (시뮬레이터에서 본 것).
        [Test]
        public void DebtEndedFinalKeepsEducationAndFamily()
        {
            JobPlay jobs = JobPlay.Graduated("female");
            using (TownRig rig = TownRig.WithPlay(jobs))
            {
                jobs.School.EndByDebt();
                rig.Call("ShowFinal");
                Assert.That(FinalTexts(rig), Does.Contain("입학: ").And.Contain("전공 ").And.Contain("미혼"));
            }
        }

        // 인턴은 달마다 최저임금이에요 (결정 658). 한 칸 값은 4달치라 4달 칸에 4달, 2달 칸에 2달치를 받아요.
        [Test]
        public void InternPaysTheMinimumWageForTheSlot()
        {
            int monthly = HiringRules.MinWageHourly * HiringRules.MonthlyHours;
            int earn = Choice(JobPrepRules.InternId).earn_money;
            Assert.That(earn, Is.EqualTo(monthly * 4));
            foreach (int slot in Enumerable.Range(0, GameCalendar.SlotsPerYear))
            {
                int months = GameCalendar.DaysIn(slot) > 90 ? 4 : 2;
                var carry = 0;
                Assert.That(SlotWeight.ApplyMoney(earn, slot, ref carry), Is.EqualTo(monthly * months).Within(150000),
                    $"{slot}번 칸");
            }
        }

        // 켜 둔 진행과 꺼 둔 진행이 같은 돈을 벌어요.
        [Test]
        public void OfflineInternEarnsTheSameAsLive()
        {
            long live = InternSlot(false);
            Assert.That(live, Is.GreaterThan(4000000L));
            Assert.That(InternSlot(true), Is.EqualTo(live));
        }

        private static long InternSlot(bool offline)
        {
            JobPlay play = JobPlay.HighSchoolOnly("female");
            play.Job.ChooseCareer(Career.Office);
            var loop = new TownLoop(play.School, play.Rules);
            Assert.That(loop.Begin(), Is.EqualTo(SlotKind.Choice));
            ChoiceData intern = play.School.FindChoice(JobPrepRules.InternId);
            if (!loop.Slot.Affordable.Contains(intern))
            {
                loop.Slot.Affordable.Add(intern); // 뽑히지 않았으면 더해요. 보려는 것은 돈이에요
            }

            long before = play.School.Money;
            loop.StartChosen(intern);
            if (offline)
            {
                new OfflineRun(loop, play.School, null, new OneSlot()).Run(OfflineRules.CapMillis);
            }
            else
            {
                loop.Arrive();
                for (var i = 0; i < 10000 && !loop.Tick(TownLoop.MaxStep); i++)
                {
                }
            }

            Assert.That(play.School.History.Last().Label, Is.EqualTo("인턴"));
            return play.School.Money - before;
        }

        // 한 칸만 돌고 멈춰요.
        private sealed class OneSlot : IOfflineHost
        {
            private bool _done;

            public OfflineStop BeforeNextSlot() => _done ? OfflineStop.StageStep : OfflineStop.TimeUsed;

            public void AfterSlot(OfflineReport report) => _done = true;

            public void AfterDay(OfflineReport report)
            {
            }
        }

        private static ChoiceData Choice(string id) => Array.Find(TestData.Choices().choices, c => c.id == id);

        private static SchoolLifeSession HighSchool(int tier)
        {
            var effects = new GaugeValues { stamina = 5, mental = 5, health = 5 };
            var school = new SchoolLifeSession(
                TestTables.Uniform(0, effects), TestData.Schools(), TestData.Rules(), new FakeRandom());
            school.Start(tier, "female", TestData.GeneralHigh);
            return school;
        }

        private static SchoolLifeSession Enrolled(int tier, out UniversitySession univ)
        {
            SchoolLifeSession school = HighSchool(tier);
            for (var i = 0; i < 3 * GameCalendar.SlotsPerYear; i++)
            {
                school.Choose(school.BeginSlot().Affordable[0]);
            }

            var admission = new AdmissionSession(school, TestData.Schools(), TestData.Universities(),
                new FakeRandom(0.0), new PlayRandom()); // 맡긴 놀이 점수는 따로 뽑아요 (91차 670)
            admission.ChooseTrack("science");
            admission.ContinueToPath();
            MajorOption option = admission.MajorOptions()[0];
            admission.Apply(option.Universities[0].id, option.Major.id);
            univ = new UniversitySession(school, admission, TestData.Universities(), new FakeRandom());
            univ.Begin();
            return school;
        }

        private static UniversityPresenter Presenter(SchoolLifeSession school, UniversitySession univ) =>
            new UniversityPresenter(school, univ, TestData.Rules());

        private static string[] Labels(TermBillView view) => view.GetComponentsInChildren<ClayButton>()
            .Select(b => b.GetComponentInChildren<TMP_Text>().text).ToArray();

        private static void Press(TermBillView view, string label) => view.GetComponentsInChildren<ClayButton>()
            .First(b => b.GetComponentInChildren<TMP_Text>().text == label)
            .GetComponent<Button>().onClick.Invoke();
    }
}
