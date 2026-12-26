using System;
using System.Collections.Generic;
using System.Linq;
using NthLife.Core;
using NthLife.DataModels;
using NthLife.Gauges;
using NthLife.Life;
using NUnit.Framework;

namespace NthLife.Tests
{
    /// <summary>
    /// 고교 자퇴와 검정고시의 규칙과 저장이에요 (결정 710~717).
    /// </summary>
    public sealed class DropoutTests
    {
        private const string Science = "school_science_high";
        private const string Foreign = "school_foreign_language_high";
        private const int PerYear = GameCalendar.SlotsPerYear;

        // 자퇴 규칙을 넣기 전 코드에서 뽑아 둔 보기예요 (시드 11, 과학고, 칸마다 그 칸의 카드 + 놀이터 한 번).
        private static readonly string[] s_before =
        {
            "workbook play_with_friends art_lesson exercise",
            "science_academy play_with_friends gym exercise",
            "study_room rest_at_home art_lesson play_with_friends",
            "science_academy play_with_friends draw_with_art_tools exercise",
            "study_room sports_club gym art_club",
            "workbook coding_club gym exercise",
            "certificate_study art_club art_lesson art_club",
            "hands_on_practice sports_club exercise coding_club",
            "summer_academy_special rest_at_home art_lesson suneung_study coding_club",
            "english_academy sports_club exercise coding_club",
            "contest art_club art_lesson art_club",
            "certificate_study coding_club exercise sports_club",
        };

        [Test] // 자퇴하지 않은 판의 보기와 뽑는 차례는 그대로예요
        public void NonDropoutPoolUnchanged()
        {
            var school = new SchoolLifeSession(
                TestData.Choices(), TestData.Schools(), TestData.Rules(), new SystemRandom(11));
            school.Start(4, "female", Science);
            var drawn = new List<string>();
            while (!school.IsSchoolLifeComplete)
            {
                SlotStart slot = school.BeginSlot();
                string town = school.PickForPlace(Place.Playground).id;
                IEnumerable<string> ids = slot.Options.Select(c => c.id).Append(town);
                drawn.Add(string.Join(" ", ids).Replace("choice_high_", string.Empty));
                school.Choose(slot.Affordable[0]);
            }

            Assert.That(drawn, Is.EqualTo(s_before));
        }

        [Test]
        public void ReserveOnlyGradeOneAndTwo()
        {
            SchoolLifeSession school = New();
            for (int slot = 0; slot < 3 * PerYear; slot++)
            {
                Assert.That(school.CanReserveDropout, Is.EqualTo(slot < 2 * PerYear), slot + "칸");
                Play(school, 1);
            }

            Assert.Throws<InvalidOperationException>(() => school.ReserveDropout());
        }

        [Test]
        public void ReservationCanBeCancelledAndIsUsedOnce()
        {
            SchoolLifeSession school = New();
            school.ReserveDropout();
            Assert.That(school.CanReserveDropout, Is.False);
            school.CancelDropout();
            Assert.That((school.DropoutReserved, school.CanReserveDropout), Is.EqualTo((false, true)));
            school.ReserveDropout();
            Play(school, PerYear);
            school.ApplyDropout();
            Assert.That((school.DropoutReserved, school.CanReserveDropout), Is.EqualTo((false, false)));
        }

        [Test]
        public void AppliesAtYearEnd()
        {
            SchoolLifeSession school = New();
            Play(school, 1);
            SlotStart slot = school.BeginSlot();
            school.ReserveDropout(); // 칸 도중에도 예약해요
            school.Choose(slot.Affordable[0]);
            Play(school, 1);
            Assert.That(school.DropoutDue, Is.False);
            Assert.Throws<InvalidOperationException>(() => school.ApplyDropout());
            Play(school, 1);
            Assert.That(school.DropoutDue, Is.True);
            school.ApplyDropout();
            Assert.That((school.DroppedOut, school.TownStage, school.Stage), Is.EqualTo((true, "dropout", "high")));
            Assert.Throws<InvalidOperationException>(() => school.ApplyDropout());
        }

        [Test]
        public void NotDueWhileSlotRuns()
        {
            SchoolLifeSession school = New();
            school.ReserveDropout();
            Play(school, PerYear);
            Assert.That(school.DropoutDue, Is.True);
            school.BeginSlot(); // 새 해 첫 칸이 진행 중이어도 끝낸 칸 수는 4예요
            Assert.That((school.SlotsDone, school.DropoutDue), Is.EqualTo((PerYear, false)));

            SchoolLifeSession dropped = Dropped();
            Play(dropped, PerYear);
            Assert.That(dropped.GedDue, Is.True);
            dropped.BeginSlot();
            Assert.That(dropped.GedDue, Is.False);
        }

        [Test]
        public void GedOncePerYear()
        {
            SchoolLifeSession school = Dropped();
            Assert.That(school.GedDue, Is.False, "자퇴한 해 끝에는 안 봐요");
            Play(school, PerYear);
            Assert.That(school.GedDue, Is.True);
            Assert.That(TakeGed(school, 40, 39), Is.False);
            Assert.That((school.GedScore, school.GedPassed, school.GedDue), Is.EqualTo((39, false, false)));
            Assert.Throws<InvalidOperationException>(() => school.TakeGed());
            Play(school, PerYear);
            Assert.That(TakeGed(school, 40, 40), Is.True);
            Assert.That((school.GedScore, school.GedPassed, school.GedDue), Is.EqualTo((40, true, false)));
            school.AddRetakeYear();
            Play(school, PerYear);
            Assert.That((school.GedDue, school.TownStage), Is.EqualTo((false, "retake")), "합격 뒤에는 다시 안 봐요");
        }

        [Test] // 12칸에 불합격해 한 해 더 보내면 16칸에 다시 봐요 (결정 720)
        public void GedAgainAfterExtraYear()
        {
            SchoolLifeSession school = Dropped();
            for (int year = 0; year < 2; year++)
            {
                Play(school, PerYear);
                Assert.That(TakeGed(school, 40, 39), Is.False);
            }

            Assert.That((school.SlotsDone, school.IsSchoolLifeComplete), Is.EqualTo((3 * PerYear, true)));
            school.AddRetakeYear();
            Assert.That(school.GedDue, Is.False);
            Play(school, PerYear);
            Assert.That((school.SlotsDone, school.GedDue), Is.EqualTo((4 * PerYear, true)));
            Assert.That(TakeGed(school, 40, 40), Is.True);
        }

        [Test] // 결정 724: 합격한 자퇴생의 진짜 재수 해는 일반 재수처럼이고, 저장해도 그대로예요
        public void RealRetakeAfterPassLooksLikeRetake()
        {
            SchoolLifeSession school = Dropped();
            Play(school, PerYear);
            TakeGed(school, 40, 40);
            Play(school, PerYear);
            Assert.That(school.TownStage, Is.EqualTo("dropout"), "고교 나이의 남은 해는 자퇴예요");
            school.AddRetakeYear();
            for (int i = 0; i < PerYear; i++)
            {
                AssertRetake(school);
                AssertRetake(Revive(school));
                Rest(school);
                SlotStart slot = school.BeginSlot();
                Assert.That(slot.Options.Select(c => c.id), Has.No.Member(DropoutRules.PartTimeId));
                school.Choose(slot.Affordable[0]);
            }

            AssertRetake(school);
            AssertRetake(Revive(school));
        }

        [Test] // 결정 724: 불합격해 [한 해 더] 보낸 해는 합격한 뒤에도 자퇴이고, 그 뒤에 더한 해만 재수예요
        public void ExtraYearStaysDropoutUntilRealRetake()
        {
            SchoolLifeSession school = Dropped();
            for (int year = 0; year < 2; year++)
            {
                Play(school, PerYear);
                TakeGed(school, 40, 39);
            }

            school.AddRetakeYear();
            Play(school, PerYear);
            Assert.That((school.TownStage, PartTime(school)?.title), Is.EqualTo(("dropout", "알바")));
            TakeGed(school, 40, 40);
            Assert.That((school.TownStage, Revive(school).TownStage), Is.EqualTo(("dropout", "dropout")));
            Assert.That(PartTime(Revive(school)), Is.Not.Null);
            school.AddRetakeYear();
            AssertRetake(school);
            AssertRetake(Revive(school));
        }

        [Test] // 결정 718: 자퇴한 판의 [밖 놀기] 보기 셋에는 알바가 한 번씩 늘 있어요. 더 보낸 해에도요
        public void PartTimeAlwaysOffered()
        {
            List<List<string>> plans = PlaygroundPlans(Dropped());
            Assert.That(plans.Count, Is.EqualTo(4 * (PerYear - 1)), "2~5년차의 해 첫 칸(카드 칸)을 뺀 칸");
            foreach (List<string> ids in plans)
            {
                Assert.That(ids.Distinct().Count(), Is.EqualTo(3));
                Assert.That(ids, Does.Contain(DropoutRules.PartTimeId));
            }
        }

        [Test] // 자퇴하지 않은 판의 할 일 보기는 그대로예요
        public void NoPartTimeInUsualPlans()
        {
            SchoolLifeSession school = New();
            Play(school, PerYear);
            Assert.That(PlaygroundPlans(school).SelectMany(ids => ids), Has.No.Member(DropoutRules.PartTimeId));
        }

        [Test]
        public void PartTimeOnlyForDropout()
        {
            SchoolLifeSession school = New();
            school.ReserveDropout();
            Play(school, PerYear - 1);
            Assert.That(PartTime(school), Is.Null);
            Play(school, 1);
            school.ApplyDropout();
            ChoiceData job = PartTime(school);
            Assert.That((job.title, job.category, job.stage, job.tendency), Is.EqualTo(("알바", "play", "high", "free")));
            Assert.That((job.earn_money, job.effects.stamina, job.cost.money), Is.EqualTo((412800, -6, 0)));
        }

        [Test] // 칸 날수에 비례해 벌고 체력이 줄어요. 용돈은 그대로 받아요 (결정 712·714)
        public void PartTimeYearPaysThreeSharesOnTopOfAllowance()
        {
            SchoolLifeSession school = Dropped();
            long before = school.Money;
            long allowance = 0;
            for (int i = 0; i < PerYear; i++)
            {
                Rest(school);
                school.BeginSlot();
                allowance += school.SlotAllowance;
                long money = school.Money;
                int stamina = school.Gauges.Get(GaugeType.Stamina);
                school.ChooseAtPlace(Place.Playground, PartTime(school));
                Assert.That(school.Gauges.Get(GaugeType.Stamina), Is.LessThan(stamina));
                Assert.That(school.Money - money, Is.EqualTo(SlotWeight.PreviewMoney(412800, i)).Within(100));
            }

            Assert.That(allowance, Is.GreaterThan(0));
            Assert.That(school.Money - before - allowance, Is.EqualTo(3L * 412800));
        }

        [Test] // 고1의 상승률 0.48(정수 0)뿐이에요. 계속 다니면 2가 더 붙어요 (SessionRuleTests)
        public void DropoutStopsSchoolGrowth()
        {
            SchoolLifeSession school = Dropped(Science, TestTables.Uniform(0, new GaugeValues { math_science = 8 }));
            Play(school, 2 * PerYear);
            Assert.That(school.Gauges.Get(GaugeType.MathScience), Is.EqualTo(10 + 72));
        }

        [Test] // 다니는 과학고의 해 첫 카드에는 늘 수리 공부가 있어요 (SchoolCardTests)
        public void DropoutCardsAreNotNarrowedToSchoolSubject()
        {
            Assert.That(Enumerable.Range(0, 40).Any(seed => !HasMathCardAfterDropout(seed)), Is.True);
        }

        [Test]
        public void DropoutGetsNoCollegeBonus()
        {
            SchoolLifeSession school = Dropped(Science);
            Play(school, 2 * PerYear);
            AdmissionSession admission = Admission(school);
            admission.ChooseTrack("science");
            admission.ContinueToPath();
            Assert.That(admission.MajorOptions().Select(option => option.Bonus), Is.All.Zero);
        }

        [Test]
        public void DropoutCanGoStraightToWorkAfterThirdYear()
        {
            SchoolLifeSession school = Dropped();
            Assert.That(Admission(school).CanGoStraightToWork, Is.False);
            Play(school, 2 * PerYear);
            Assert.That(Admission(school).CanGoStraightToWork, Is.True);
        }

        [Test]
        public void VocationalDropoutHasNoHiringPreference()
        {
            SchoolLifeSession school = Dropped(AdmissionSession.VocationalSchoolId);
            Play(school, 2 * PerYear - 1);
            school.Gauges.Set(GaugeType.Technical, 90);
            Play(school, 1);
            Assert.That(school.TechnicalAtGraduation, Is.GreaterThanOrEqualTo(HiringRules.VocationalTechnicalMin));
            AdmissionSession admission = Admission(school);
            admission.GoStraightToWork();
            var university = new UniversitySession(school, admission, TestData.Universities(), new FakeRandom());
            var job = new JobSearchSession(school, admission, university, TestData.Bank(), new FakeRandom());
            job.Begin();
            Assert.That(job.Profile().VocationalPreferred, Is.False);
        }

        [Test]
        public void LibraryOpenInVacation()
        {
            const int Summer = PerYear + GameCalendar.SummerSlot;
            const int Winter = PerYear + GameCalendar.WinterSlot;
            SchoolLifeSession school = New();
            Assert.That((school.SchoolClosedIn(Summer), school.SchoolClosedIn(Winter)), Is.EqualTo((true, true)));
            school = Dropped();
            Assert.That((school.SchoolClosedIn(Summer), school.SchoolClosedIn(Winter)), Is.EqualTo((false, false)));
        }

        [Test] // 외고의 동아리는 학교 id로 켜지므로, 되살린 자퇴 판에서도 꺼져 있어야 해요
        public void SaveRoundTripKeepsDropout()
        {
            SchoolLifeSession school = New(Foreign);
            school.ReserveDropout();
            Assert.That(Revive(school).DropoutReserved, Is.True);
            Assert.That(HasClubAtSchool(school), Is.True);
            Play(school, PerYear);
            school.ApplyDropout();
            Play(school, PerYear);
            TakeGed(school, 40, 39);
            SchoolLifeSession revived = Revive(school);
            Assert.That((revived.DroppedOut, revived.GedPassed, revived.GedDue), Is.EqualTo((true, false, false)));
            Assert.That((HasClubAtSchool(school), HasClubAtSchool(revived)), Is.EqualTo((false, false)));
            Assert.That(PartTime(revived), Is.Not.Null);
            LifeSaveAssert.AreSame(school.ToSave(), revived.ToSave());
            Play(revived, PerYear);
            TakeGed(revived, 40, 40);
            Assert.That(Revive(revived).GedPassed, Is.True);
        }

        [Test]
        public void PartTimeSlotSurvivesSave()
        {
            SchoolLifeSession school = Dropped();
            school.BeginSlot();
            school.BeginAccrualAt(Place.Playground, PartTime(school));
            school.AccrueDay(0, school.DaysInCurrentSlot);
            SchoolLifeSession revived = Revive(school);
            revived.RestoreSlot(school.ToSlotSave());
            school.CompleteAccrual();
            revived.CompleteAccrual();
            LifeSaveAssert.AreSame(school.ToSave(), revived.ToSave());
        }

        [Test] // 자퇴 칸이 없는 옛 세이브는 기본값(0·거짓)이에요
        public void OldSaveNotDroppedOut()
        {
            SchoolSaveData old = New().ToSave();
            Assert.That((old.dropout_reserved, old.dropout_slot, old.ged_passed, old.ged_slot),
                Is.EqualTo((false, 0, false, 0)));
            var revived = new SchoolLifeSession(
                TestData.Choices(), TestData.Schools(), TestData.Rules(), new FakeRandom());
            revived.Restore(old);
            Assert.That((revived.DroppedOut, revived.DropoutReserved, revived.GedPassed),
                Is.EqualTo((false, false, false)));
            Assert.That(PartTime(revived), Is.Null);
        }

        [Test]
        public void NewLifeForgetsDropout()
        {
            SchoolLifeSession school = Dropped();
            Play(school, PerYear);
            TakeGed(school, 40, 40);
            school.Start(4, "female", TestData.GeneralHigh);
            Assert.That((school.DroppedOut, school.GedPassed, school.ToSave().ged_slot), Is.EqualTo((false, false, 0)));
            Assert.That(PartTime(school), Is.Null);
        }

        // 5년차 끝까지 마을을 돌리며 장소 칸마다 [밖 놀기]의 할 일 보기를 모아요. 고교 3년 뒤에는 해를 더해요.
        private static List<List<string>> PlaygroundPlans(SchoolLifeSession school)
        {
            var loop = new TownLoop(school, TestData.Rules());
            var plans = new List<List<string>>();
            while (school.SlotsDone < 5 * PerYear)
            {
                if (school.IsSchoolLifeComplete)
                {
                    school.AddRetakeYear();
                }

                Rest(school);
                if (school.SlotsDone % PerYear != 0) // 진행 중에 누르면 다음 칸이라, 칸 사이에 눌러요. 해 첫 칸은 카드예요
                {
                    loop.Tap(Place.Playground);
                    plans.Add(loop.PlanOptions(Place.Playground).ConvertAll(choice => choice.id));
                }

                RunSlot(school, loop);
            }

            return plans;
        }

        // 다음 칸 하나를 끝까지 보내요. 고르는 칸은 첫 보기예요.
        private static void RunSlot(SchoolLifeSession school, TownLoop loop)
        {
            if (loop.Begin() == SlotKind.Choice)
            {
                school.Choose(loop.Slot.Affordable[0]);
                loop.Finish(Place.Home);
                return;
            }

            loop.Arrive();
            while (!loop.Tick(TownLoop.MaxStep))
            {
            }
        }

        private static SchoolLifeSession New(string schoolId = TestData.GeneralHigh, ChoiceTable table = null)
        {
            var school = new SchoolLifeSession(
                table ?? TestData.Choices(), TestData.Schools(), TestData.Rules(), new FakeRandom());
            school.Start(4, "female", schoolId);
            return school;
        }

        // 고1 첫 칸에 예약해 고1 끝에 자퇴한 판이에요.
        private static SchoolLifeSession Dropped(string schoolId = TestData.GeneralHigh, ChoiceTable table = null)
        {
            SchoolLifeSession school = New(schoolId, table);
            school.ReserveDropout();
            Play(school, PerYear);
            school.ApplyDropout();
            return school;
        }

        // 생존 게이지를 채우고(입원·조기 종료가 없게) 칸마다 예체능(성향 배율이 안 붙어요)을 골라요.
        private static void Play(SchoolLifeSession school, int slots)
        {
            for (int i = 0; i < slots; i++)
            {
                Rest(school);
                SlotStart slot = school.BeginSlot();
                school.Choose(slot.Affordable.FirstOrDefault(c => c.category == "arts") ?? slot.Affordable[0]);
            }
        }

        private static void Rest(SchoolLifeSession school)
        {
            foreach (GaugeType type in GaugeTypes.Survival)
            {
                school.Gauges.Set(type, 80);
            }
        }

        private static bool TakeGed(SchoolLifeSession school, int language, int mathScience)
        {
            school.Gauges.Set(GaugeType.Language, language);
            school.Gauges.Set(GaugeType.MathScience, mathScience);
            return school.TakeGed();
        }

        private static void AssertRetake(SchoolLifeSession school)
        {
            Assert.That((school.TownStage, PartTime(school)), Is.EqualTo(("retake", (ChoiceData)null)));
            int summer = school.SlotsDone / PerYear * PerYear + GameCalendar.SummerSlot;
            Assert.That(school.SchoolClosedIn(summer), Is.True, "재수 학원은 방학에 쉬어요");
        }

        private static ChoiceData PartTime(SchoolLifeSession school) =>
            school.OptionsAt(Place.Playground, school.SlotsDone).Find(c => c.id == DropoutRules.PartTimeId);

        private static bool HasClubAtSchool(SchoolLifeSession school) =>
            school.OptionsAt(Place.School, school.SlotsDone).Any(c => c.id.EndsWith("_club"));

        private static bool HasMathCardAfterDropout(int seed)
        {
            var school = new SchoolLifeSession(
                TestData.Choices(), TestData.Schools(), TestData.Rules(), new SystemRandom(seed));
            school.Start(4, "female", Science);
            school.ReserveDropout();
            Play(school, PerYear);
            school.ApplyDropout();
            return school.BeginSlot().Options.Any(c => c.category == "study" && c.effects.math_science > 0);
        }

        private static AdmissionSession Admission(SchoolLifeSession school) => new AdmissionSession(
            school, TestData.Schools(), TestData.Universities(), new FakeRandom(), new PlayRandom());

        private static SchoolLifeSession Revive(SchoolLifeSession school)
        {
            var revived = new SchoolLifeSession(
                TestData.Choices(), TestData.Schools(), TestData.Rules(), new FakeRandom());
            revived.Restore(school.ToSave());
            return revived;
        }
    }
}
