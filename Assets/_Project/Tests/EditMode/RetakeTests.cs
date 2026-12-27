using System;
using System.Linq;
using NUnit.Framework;
using NthLife.DataModels;
using NthLife.Gauges;
using NthLife.Life;

namespace NthLife.Tests
{
    /// <summary>
    /// 재수 횟수 한도와 재수 학원비예요 (결정 728·729, 인생 초안 2-2). 최대 2번이고, 재수 해의 공부 보기는 원래 비용 대신
    /// 학원비 100만 원을 칸 날수에 비례해 내요. 돈이 모자라면 독학이라 돈은 안 들고 효과는 절반이에요.
    /// </summary>
    public sealed class RetakeTests
    {
        private const int Rich = 100_000_000;
        private const int OldCost = 20_000;
        private const string StudyId = "test_high_study";
        private const string PlayId = "test_high_play";
        private const string ArtsId = "test_high_arts";
        private static readonly int PerYear = GameCalendar.SlotsPerYear;

        // 고교 3년을 돈이 안 들고 성향이 안 바뀌는 예체능으로 끝낸 판이에요.
        private static SchoolLifeSession Finished(GaugeValues effects)
        {
            var school = new SchoolLifeSession(Table(effects), TestData.Schools(), TestData.Rules(), new FakeRandom());
            school.Start(2, "male", TestData.GeneralHigh);
            Play(school, 3 * PerYear, ArtsId);
            return school;
        }

        private static ChoiceTable Table(GaugeValues effects)
        {
            ChoiceTable table = TestTables.Uniform(0, effects);
            table.choices.First(c => c.id == StudyId).cost.money = OldCost;
            return table;
        }

        private static GaugeValues Study() => new GaugeValues { math_science = 9, mental = -6 };

        private static void Play(SchoolLifeSession school, int slots, string id)
        {
            for (int i = 0; i < slots; i++)
            {
                school.Choose(Begin(school, id));
            }
        }

        // 생존 게이지를 채우고 칸을 시작해 그 보기를 돌려줘요.
        private static ChoiceData Begin(SchoolLifeSession school, string id)
        {
            foreach (GaugeType type in GaugeTypes.Survival)
            {
                school.Gauges.Set(type, 60);
            }

            SlotStart slot = school.BeginSlot();
            Assert.That(slot.Affordable.Select(c => c.id), Does.Contain(id));
            return slot.Affordable.First(c => c.id == id);
        }

        private static AdmissionSession Admission(SchoolLifeSession school) => new AdmissionSession(
            school, TestData.Schools(), TestData.Universities(), new FakeRandom(), new PlayRandom());

        private static void Retake(SchoolLifeSession school, AdmissionSession admission)
        {
            admission.ChooseTrack("science");
            admission.ContinueToPath();
            admission.StartRetake();
            Play(school, PerYear, PlayId);
            admission.FinishRetake();
        }

        private static void SetMoney(SchoolLifeSession school, long money) => school.AddMoney(money - school.Money);

        [Test]
        public void RetakeIsAllowedTwice()
        {
            SchoolLifeSession school = Finished(new GaugeValues { stamina = 5 });
            AdmissionSession admission = Admission(school);
            Retake(school, admission);
            Retake(school, admission);
            admission.ChooseTrack("science");
            Assert.That(admission.CanRetake, Is.False, "대학 고르기에서만 재수해요");
            admission.ContinueToPath();
            Assert.That((admission.RetakeCount, admission.RetakesLeft, admission.CanRetake), Is.EqualTo((2, 0, false)));
            Assert.Throws<InvalidOperationException>(() => admission.StartRetake());
            Assert.That((school.RetakeYears, admission.Phase), Is.EqualTo((2, AdmissionPhase.PickPath)), "바뀌지 않아요");
        }

        [Test]
        public void FirstTimeCanRetake()
        {
            AdmissionSession admission = Admission(Finished(new GaugeValues { stamina = 5 }));
            admission.ChooseTrack("science");
            admission.ContinueToPath();
            Assert.That((admission.RetakesLeft, admission.CanRetake), Is.EqualTo((AdmissionSession.MaxRetakes, true)));
        }

        // 한도가 없던 때의 세이브는 재수를 3번 넘게 했어도 그대로 이어 하고, 더는 재수하지 못해요.
        [Test]
        public void OldSaveBeyondTheLimitStillLoads()
        {
            SchoolLifeSession school = Finished(new GaugeValues { stamina = 5 });
            AdmissionSession admission = Admission(school);
            admission.ChooseTrack("science");
            admission.ContinueToPath();
            AdmissionSaveData data = admission.ToSave();
            data.retake_count = 3;
            AdmissionSession revived = Admission(school);
            revived.Restore(data);
            Assert.That((revived.RetakeCount, revived.RetakesLeft, revived.CanRetake), Is.EqualTo((3, 0, false)));
        }

        [Test]
        public void StudyingAllYearCostsThreeTuitions()
        {
            SchoolLifeSession school = Finished(Study());
            school.AddRetakeYear();
            SetMoney(school, Rich);
            const int before = 20;
            school.Gauges.Set(GaugeType.MathScience, before);
            long allowance = 0;
            for (int i = 0; i < PerYear; i++)
            {
                ChoiceData study = Begin(school, StudyId);
                allowance += school.SlotAllowance;
                school.Choose(study);
            }

            // 원래 비용 2만 원 대신 한 해 100만 원 × 3이에요. 용돈과 학원비가 100원 미만 나머지를 칸마다 같이 써서 조금 달라요.
            Assert.That(Rich + allowance - school.Money, Is.EqualTo(SchoolLifeSession.RetakeYearTuition).Within(500));
            Assert.That(school.Gauges.Get(GaugeType.MathScience) - before, Is.EqualTo(27).Within(1), "효과는 그대로예요");
        }

        [Test]
        public void WithoutMoneyStudyAloneForHalf()
        {
            SchoolLifeSession school = Finished(Study());
            school.AddRetakeYear();
            const int before = 20;
            school.Gauges.Set(GaugeType.MathScience, before);
            for (int i = 0; i < PerYear; i++)
            {
                SetMoney(school, 0);
                ChoiceData study = Begin(school, StudyId);
                Assert.That((school.IsSelfStudy(study), school.CostOf(study)), Is.EqualTo((true, 0)));
                Assert.That(school.EffectsOf(study).mental, Is.EqualTo(-3), "줄어드는 값도 절반이에요");
                school.Choose(study);
                Assert.That(school.Money, Is.GreaterThanOrEqualTo(0));
            }

            Assert.That(school.Gauges.Get(GaugeType.MathScience) - before, Is.EqualTo(12).Within(1), "9의 절반(버림) 4 × 3");
        }

        [Test]
        public void OnlyRetakeStudyPaysTuition()
        {
            SchoolLifeSession school = Finished(Study());
            ChoiceData study = school.FindChoice(StudyId);
            Assert.That(school.CostOf(study), Is.EqualTo(OldCost), "재수를 시작하기 전이에요");
            school.AddRetakeYear();
            SetMoney(school, Rich);
            Assert.That(school.CostOf(study), Is.EqualTo(SchoolLifeSession.RetakeTuition));
            Assert.That(school.CostOf(school.FindChoice(PlayId)), Is.Zero, "놀기에는 학원비가 없어요");
            Assert.That(study.cost.money, Is.EqualTo(OldCost), "읽어 온 표는 그대로예요");
            Play(school, PerYear, PlayId);
            Assert.That(school.CostOf(study), Is.EqualTo(OldCost), "재수 해가 끝났어요");
        }

        // 마을 장소도 카드와 같은 값을 써요. 돈이 모자라도 독학으로 할 수 있어요.
        [Test]
        public void TownPlacesUseTuition()
        {
            SchoolLifeSession school = Finished(Study());
            school.AddRetakeYear();
            Place place = Places.Of(school.FindChoice(StudyId));
            SetMoney(school, Rich);
            int price = SlotWeight.PreviewMoney(SchoolLifeSession.RetakeTuition, 0);
            Assert.That(school.PriceAt(place, school.SlotsDone), Is.EqualTo((price, price)));
            SetMoney(school, 0);
            Assert.That(school.PriceAt(place, school.SlotsDone), Is.Null);
            Assert.That(school.CanDoAt(place), Is.True);
            Assert.That(school.OptionsAt(place, school.SlotsDone).Select(c => c.id), Does.Contain(StudyId));
            Begin(school, StudyId);
            SetMoney(school, 0);
            ChoiceData pick = school.PickForPlace(place);
            Assert.That(pick.id, Is.EqualTo(StudyId));
            school.BeginAccrualAt(place, pick);
            Assert.That(school.StudyingAlone, Is.True);
            school.AccrueDay(0, school.DaysInCurrentSlot);
            school.CompleteAccrual();
            Assert.That((school.Money, school.StudyingAlone), Is.EqualTo((0L, false)));
        }

        // 학원비를 내는 칸은 돈이 줄어도 도중에 독학으로 바뀌지 않고, 저장한 뒤에도 같아요.
        [Test]
        public void TuitionSlotStaysPaidAfterSaving()
        {
            SchoolLifeSession school = Finished(Study());
            school.AddRetakeYear();
            SetMoney(school, SlotWeight.CeilingMoney(SchoolLifeSession.RetakeTuition, 0));
            school.BeginAccrual(Begin(school, StudyId));
            school.AccrueDay(school.DaysInCurrentSlot / 2, school.DaysInCurrentSlot);
            Assert.That(school.StudyingAlone, Is.False);
            var revived = new SchoolLifeSession(Table(Study()), TestData.Schools(), TestData.Rules(), new FakeRandom());
            revived.Restore(school.ToSave());
            revived.RestoreSlot(school.ToSlotSave());
            Assert.That(revived.StudyingAlone, Is.False);
            school.CompleteAccrual();
            revived.CompleteAccrual();
            Assert.That(revived.Money, Is.EqualTo(school.Money));
        }

        // 자퇴생의 [한 해 더]는 재수가 아니라 학원비가 없어요 (결정 720·724).
        [Test]
        public void ExtraYearHasNoTuition()
        {
            var school = new SchoolLifeSession(Table(Study()), TestData.Schools(), TestData.Rules(), new FakeRandom());
            school.Start(2, "male", TestData.GeneralHigh);
            school.ReserveDropout();
            Play(school, PerYear, PlayId);
            school.ApplyDropout();
            Play(school, 2 * PerYear, ArtsId); // 놀기 카드에는 자퇴생 알바가 나와요
            school.Gauges.Set(GaugeType.Language, 0);
            school.Gauges.Set(GaugeType.MathScience, 0);
            Assert.That(school.TakeGed(), Is.False);
            school.AddRetakeYear();
            SetMoney(school, Rich);
            Assert.That(school.CostOf(school.FindChoice(StudyId)), Is.EqualTo(OldCost));
        }
    }
}
