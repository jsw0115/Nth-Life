using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using NthLife.DataModels;
using NthLife.Gauges;
using NthLife.Life;
using NthLife.Save;

namespace NthLife.Tests
{
    /// <summary>
    /// 학교 세션의 칸 사이·칸 중간 저장·되살리기 왕복이에요 (구현계획_저장 Task 2a, S2·S3·S11·S14, 결정 383·387).
    /// 값을 바꾼 세션을 저장해 새 세션에 되살리면 끊지 않은 세션과 같아야 해요.
    /// </summary>
    public sealed class LifeRoundTripTests
    {
        private PrototypeRulesData _rules;

        [SetUp]
        public void SetUp()
        {
            _rules = TestData.Rules();
        }

        private SchoolLifeSession NewSession(string schoolId = TestData.GeneralHigh)
        {
            var session = new SchoolLifeSession(TestData.Choices(), TestData.Schools(), _rules, new FakeRandom());
            session.Start(2, "male", schoolId);
            return session;
        }

        private SchoolLifeSession Blank() =>
            new SchoolLifeSession(TestData.Choices(), TestData.Schools(), _rules, new FakeRandom());

        // 칸 사이 값만 새 세션에 되살려요.
        private SchoolLifeSession Revive(SchoolLifeSession source)
        {
            SchoolLifeSession revived = Blank();
            revived.Restore(source.ToSave());
            return revived;
        }

        // 칸 사이 값과 칸 중간 값을 되살려요 (S14 차례).
        private SchoolLifeSession ReviveMid(SchoolLifeSession source)
        {
            SchoolLifeSession revived = Revive(source);
            revived.RestoreSlot(source.ToSlotSave());
            return revived;
        }

        private static void PlayFirst(SchoolLifeSession session, int slots)
        {
            for (int i = 0; i < slots; i++)
            {
                SlotStart slot = session.BeginSlot();
                if (slot.IsHospital)
                {
                    session.ConfirmHospital();
                }
                else
                {
                    session.Choose(slot.Affordable[0]);
                }
            }
        }

        // 두 저장 값이 모든 공개 칸에서 같은지 훑어요 (배열·목록·중첩 칸 포함).
        private static void AssertSameSave(object expected, object actual) => LifeSaveAssert.AreSame(expected, actual);

        [Test]
        public void BetweenSlotsRoundTrip()
        {
            SchoolLifeSession session = NewSession();
            PlayFirst(session, 5);
            session.AddGauge(GaugeType.Coding, 7);
            session.RaiseMax(GaugeType.Stamina, 10);
            session.Tendency.Move("diligent");
            session.Tendency.AddTalent();
            session.AddMoney(3000000000L - session.Money);
            SchoolLifeSession revived = Revive(session);
            AssertSameSave(session.ToSave(), revived.ToSave());
            Assert.That(revived.Money, Is.EqualTo(3000000000L));
            Assert.That(revived.SlotsDone, Is.EqualTo(5));
            Assert.That(revived.MaxOf(GaugeType.Stamina), Is.EqualTo(_rules.gauge_max + 10));
            Assert.That(revived.Stage, Is.EqualTo(session.Stage));
            Assert.That(revived.SlotAllowance, Is.EqualTo(session.SlotAllowance));
            Assert.That(revived.Tendency.Score, Is.EqualTo(session.Tendency.Score));
            Assert.That(revived.Tendency.TalentCount, Is.EqualTo(session.Tendency.TalentCount));
            Assert.That(revived.Gender, Is.EqualTo("male"));
        }

        [Test]
        public void EveryFieldRoundTrips()
        {
            SchoolSaveData data = HandMade();
            SchoolLifeSession revived = Blank();
            revived.Restore(data);
            AssertSameSave(data, revived.ToSave());
            Assert.That(revived.IsWorkPhase, Is.True);
            Assert.That(revived.WorkStartSlot, Is.EqualTo(24));
            Assert.That(revived.JobPrepYears, Is.EqualTo(1));
            Assert.That(revived.UniversityYears, Is.EqualTo(4));
            Assert.That(revived.LeaveYears, Is.EqualTo(2));
            Assert.That(revived.HospitalPending, Is.True);
            Assert.That(revived.IsSpanRunning, Is.True);
        }

        private static SchoolSaveData HandMade()
        {
            var data = new SchoolSaveData
            {
                gender = "female", wealth_tier = 3, school_id = TestData.GeneralHigh, slots_done = 30,
                money = 4000000000L, early_ended = true, retake_years = 1, university_years = 4, leave_years = 2,
                job_prep_years = 1, prep_years_at_resign = 1, working = true, work_start_slot = 24, work_slots = 8,
                technical_at_graduation = 77, hospital_pending = true, spanning = true, slot_allowance = 9,
                zero_count = 1, tendency_score = -3, talent_count = 4,
            };
            data.history.Add(new SlotRecordSaveData { slot_index = 0, label = "공부" });
            data.history.Add(new SlotRecordSaveData { slot_index = 1, label = "입원" });
            FillArrays(data);
            return data;
        }

        private static void FillArrays(SchoolSaveData data)
        {
            for (int i = 0; i < LifeSaveSizes.Gauges; i++)
            {
                data.gauges[i] = 10 + i;
                data.caps[i] = i % 2 == 0 ? 0 : 120 + i;
                data.slot_decay[i] = i - 4;
                data.growth_carry[i] = i / 10.0;
            }

            for (int i = 0; i < LifeSaveSizes.Carry; i++)
            {
                data.carry[i] = 100 - i;
            }
        }

        [Test]
        public void ZeroCountKept()
        {
            SchoolLifeSession control = NewSession();
            SchoolLifeSession session = NewSession();
            for (int i = 0; i < _rules.zero_limit - 1; i++)
            {
                HitZero(control);
                HitZero(session);
            }

            Assert.That(control.IsEarlyEnded, Is.False);
            SchoolLifeSession revived = Revive(session);
            HitZero(control);
            HitZero(revived);
            Assert.That(control.IsEarlyEnded, Is.True, "한계 횟수째 0이면 조기 종료예요 (zero_limit 데이터 값 그대로)");
            Assert.That(revived.IsEarlyEnded, Is.EqualTo(control.IsEarlyEnded));
            Assert.That(revived.HospitalPending, Is.EqualTo(control.HospitalPending));
        }

        // 칸을 시작한 뒤 멘탈을 0 아래로 내려 칸 끝의 0 판정에 걸리게 해요.
        private static void HitZero(SchoolLifeSession session)
        {
            SlotStart slot = session.BeginSlot();
            session.AddGauge(GaugeType.Mental, -1000);
            if (slot.IsHospital)
            {
                session.ConfirmHospital();
            }
            else
            {
                session.Choose(slot.Affordable[0]);
            }
        }

        [Test]
        public void ZeroHitAfterRevivalMatchesAnUnbrokenRun()
        {
            SchoolLifeSession control = NewSession();
            HitZero(control);
            SchoolLifeSession revived = Revive(control);
            Assert.That(revived.ToSave().zero_count, Is.EqualTo(1));
            Assert.That(revived.HospitalPending, Is.EqualTo(control.HospitalPending));
            Assert.That(revived.IsEarlyEnded, Is.EqualTo(control.IsEarlyEnded));
        }

        [Test]
        public void GrowthCarryKept()
        {
            SchoolLifeSession session = NewSession(TestData.GeneralHigh);
            PlayFirst(session, 2);
            Assert.That(Array.Exists(session.ToSave().growth_carry, value => value > 0.0 && value < 1.0), Is.True,
                "성장 소수 이월이 남아 있어야 이 확인이 뜻이 있어요");
            SchoolLifeSession revived = Revive(session);
            PlayFirst(session, 2);
            PlayFirst(revived, 2);
            AssertSameSave(session.ToSave(), revived.ToSave());
        }

        [Test]
        public void MidSlotSessionSame()
        {
            SchoolLifeSession control = NewSession();
            SchoolLifeSession session = NewSession();
            int days = StartAccrual(control);
            StartAccrual(session);
            AccrueDays(session, 0, days / 2, days);
            SchoolLifeSession revived = ReviveMid(session);
            Assert.That(revived.IsAccruing, Is.True);
            AccrueDays(revived, days / 2, days, days);
            revived.CompleteAccrual();
            AccrueDays(control, 0, days, days);
            control.CompleteAccrual();
            AssertSameSave(control.ToSave(), revived.ToSave());
            Assert.That(revived.History, Has.Count.EqualTo(1));
        }

        private static int StartAccrual(SchoolLifeSession session)
        {
            session.BeginAccrual(session.BeginSlot().Affordable[0]);
            return session.DaysInCurrentSlot;
        }

        private static void AccrueDays(SchoolLifeSession session, int from, int to, int days)
        {
            for (int day = from; day < to; day++)
            {
                session.AccrueDay(day, days);
            }
        }

        [Test]
        public void MidSlotSavesKeepPlanAndPlanChoice()
        {
            SchoolLifeSession session = NewSession();
            int days = StartAccrual(session);
            AccrueDays(session, 0, 3, days);
            SchoolSlotSaveData saved = session.ToSlotSave();
            Assert.That(saved.has_plan && saved.has_slot, Is.True);
            Assert.That(saved.accrued_day, Is.EqualTo(2));
            Assert.That(saved.accrual_days, Is.EqualTo(days));
            Assert.That(saved.plan_choice_id, Is.Not.Empty);
            AssertSameSave(saved, ReviveMid(session).ToSlotSave());
        }

        [Test]
        public void SpanPlanSurvivesWithoutASlot()
        {
            SchoolLifeSession session = NewSession();
            PlayFirst(session, 12);
            session.BeginSpanAccrual(EffectPlan.Of(GaugeType.Language, 30, -500));
            session.AccrueSpanDay(100, 365);
            SchoolLifeSession revived = ReviveMid(session);
            Assert.That(revived.IsSpanRunning, Is.True);
            Assert.That(revived.ToSlotSave().has_slot, Is.False);
            revived.AccrueSpanDay(364, 365);
            session.AccrueSpanDay(364, 365);
            revived.CompleteSpan();
            session.CompleteSpan();
            AssertSameSave(session.ToSave(), revived.ToSave());
        }

        [Test]
        public void SlotStartKept()
        {
            SchoolLifeSession session = NewSession();
            session.AddGauge(GaugeType.Stamina, -100);
            SlotStart slot = session.BeginSlot();
            Assert.That(slot.ForcedRestAvailable, Is.True, "낮은 체력이라 강제 휴식이 나와야 해요");
            SchoolLifeSession revived = ReviveMid(session);
            AssertSameSave(session.ToSlotSave(), revived.ToSlotSave());
            Assert.That(revived.ToSlotSave().option_ids, Is.EqualTo(slot.Options.ConvertAll(c => c.id)));
            Assert.DoesNotThrow(() => revived.BeginForcedRestAccrual());
        }

        [Test]
        public void HospitalSlotKept()
        {
            SchoolLifeSession session = NewSession();
            session.ScheduleLeave();
            Assert.That(session.BeginSlot().IsHospital, Is.True);
            SchoolLifeSession revived = ReviveMid(session);
            Assert.That(revived.ToSlotSave().is_hospital, Is.True);
            Assert.DoesNotThrow(() => revived.ConfirmHospital());
        }

        [Test]
        public void RestoredSlotAcceptsTheSameChoiceObjects()
        {
            SchoolLifeSession session = NewSession();
            session.BeginSlot();
            SchoolLifeSession revived = ReviveMid(session);
            foreach (string id in revived.ToSlotSave().affordable_ids)
            {
                ChoiceData choice = revived.FindChoice(id);
                Assert.DoesNotThrow(() => revived.BeginAccrual(choice), id);
                revived = ReviveMid(session);
            }
        }

        [Test]
        public void ChoiceLookupCoversAll()
        {
            SchoolLifeSession session = NewSession();
            string tableId = TestData.Choices().choices[0].id;
            string outingId = Outings.Drafts("high")[0].id;
            session.AddChoice(new ChoiceData { id = "added_for_test", title = "더한 보기" });
            Assert.That(session.FindChoice(tableId).id, Is.EqualTo(tableId));
            Assert.That(session.FindChoice(outingId).id, Is.EqualTo(outingId));
            Assert.That(session.FindChoice("added_for_test").title, Is.EqualTo("더한 보기"));
            Assert.That(session.FindChoice(Places.FallbackId).id, Is.EqualTo(Places.FallbackId));
            Assert.Throws<KeyNotFoundException>(() => session.FindChoice("없는_보기"));
            Assert.Throws<KeyNotFoundException>(() => session.FindChoice(null));
        }

        [Test]
        public void RestoreTwiceThrows()
        {
            SchoolLifeSession session = NewSession();
            PlayFirst(session, 1);
            Assert.Throws<InvalidOperationException>(() => session.Restore(session.ToSave()));
            SchoolLifeSession revived = Revive(session);
            Assert.Throws<InvalidOperationException>(() => revived.Restore(session.ToSave()));
            session.BeginSlot();
            Assert.Throws<InvalidOperationException>(() => session.RestoreSlot(new SchoolSlotSaveData()));
        }

        [Test]
        public void BadDataIsReportedAsKnownExceptions()
        {
            SchoolSaveData unknownSchool = NewSession().ToSave();
            unknownSchool.school_id = "school_nothing";
            Assert.Throws<ArgumentException>(() => Blank().Restore(unknownSchool));
            SchoolSaveData shortArray = NewSession().ToSave();
            shortArray.carry = new int[3];
            Assert.Throws<ArgumentException>(() => Blank().Restore(shortArray));
            SchoolSaveData badGrowth = NewSession().ToSave();
            badGrowth.growth_carry = new double[2];
            Assert.Throws<ArgumentException>(() => Blank().Restore(badGrowth));
            SchoolSaveData badZero = NewSession().ToSave();
            badZero.zero_count = -1;
            Assert.Throws(Is.InstanceOf<ArgumentException>(), () => Blank().Restore(badZero));
        }

        [Test]
        public void BadSlotDataIsReportedAsKnownExceptions()
        {
            SchoolLifeSession session = NewSession();
            session.BeginAccrual(session.BeginSlot().Affordable[0]);
            SchoolSlotSaveData unknownChoice = session.ToSlotSave();
            unknownChoice.option_ids[0] = "없는_보기";
            Assert.Throws<KeyNotFoundException>(() => Revive(session).RestoreSlot(unknownChoice));
            SchoolSlotSaveData badPlan = session.ToSlotSave();
            badPlan.plan_gauges = new int[2];
            Assert.Throws<ArgumentException>(() => Revive(session).RestoreSlot(badPlan));
            SchoolSlotSaveData badChoice = session.ToSlotSave();
            badChoice.plan_choice_id = "없는_보기";
            Assert.Throws<KeyNotFoundException>(() => Revive(session).RestoreSlot(badChoice));
        }

        [Test]
        public void SectionsRoundTripThroughLifeData()
        {
            SchoolLifeSession session = NewSession();
            PlayFirst(session, 3);
            StartAccrual(session);
            var life = new LifeData();
            SectionsFor(session).CaptureAll(life);
            Assert.That(life.in_progress, Is.True);
            SchoolLifeSession revived = Blank();
            Assert.That(SectionsFor(revived).RestoreAll(life), Is.Null);
            AssertSameSave(session.ToSave(), revived.ToSave());
            AssertSameSave(session.ToSlotSave(), revived.ToSlotSave());
        }

        [Test]
        public void SectionRestoreFailureNamesTheSection()
        {
            SchoolLifeSession session = NewSession();
            var life = new LifeData();
            SectionsFor(session).CaptureAll(life);
            life.school.school_id = "school_nothing";
            Assert.That(SectionsFor(Blank()).RestoreAll(life), Is.EqualTo("학교"));
            life.school.school_id = TestData.GeneralHigh;
            life.school_slot.has_slot = true;
            life.school_slot.option_ids.Add("없는_보기");
            Assert.That(SectionsFor(Blank()).RestoreAll(life), Is.EqualTo("학교 칸 중간"));
        }

        private static LifeSections SectionsFor(SchoolLifeSession session)
        {
            var sections = new LifeSections();
            sections.Add(new SchoolSection(session));
            sections.Add(new SlotSection(session));
            return sections;
        }

        // ---- 마을·말풍선·기간 (구현계획_저장 Task 2b, S7·S11, 결정 383·405) ----

        private sealed class Rig
        {
            public Rig(SchoolLifeSession session, TownLoop loop)
            {
                Session = session;
                Loop = loop;
            }

            public SchoolLifeSession Session { get; }

            public TownLoop Loop { get; }
        }

        private Rig NewRig(string scenario, bool withRandom = false)
        {
            SchoolLifeSession session = NewSession();
            var loop = new TownLoop(session, _rules, withRandom ? new FakeRandom() : null);
            StartScenario(session, loop, scenario);
            return new Rig(session, loop);
        }

        // choice: 첫 선택 칸을 골라 흐르는 중, outing: 여름 칸의 외출, place: 2학기 학교 칸 (도착한 뒤).
        private static void StartScenario(SchoolLifeSession session, TownLoop loop, string scenario)
        {
            loop.Begin();
            if (scenario == "choice")
            {
                loop.StartChosen(loop.Slot.Affordable[0]);
                loop.Arrive();
                return;
            }

            session.Choose(loop.Slot.Affordable[0]);
            loop.Finish(Place.Playground);
            if (scenario == "place")
            {
                loop.Begin();
                loop.Arrive();
                FinishSlot(loop);
            }

            loop.Tap(scenario == "place" ? Place.School : Place.Outing);
            loop.Begin();
            loop.Arrive();
        }

        private static void FinishSlot(TownLoop loop)
        {
            int bound = loop.DaysInSlot + 2;
            for (int i = 0; i < bound && loop.Slot != null; i++)
            {
                loop.TickDay();
            }

            Assert.That(loop.Slot, Is.Null, "칸이 끝나야 해요");
        }

        private static void TickDays(TownLoop loop, int days)
        {
            for (int i = 0; i < days; i++)
            {
                loop.TickDay();
            }
        }

        // 세션(칸 사이 + 칸 중간)과 마을을 S14 차례로 되살려요. 마을은 만들자마자 beforeRestore로 손볼 수 있어요.
        private Rig ReviveRig(Rig source, bool withRandom = false, Action<TownLoop> beforeRestore = null)
        {
            SchoolLifeSession session = ReviveMid(source.Session);
            var loop = new TownLoop(session, _rules, withRandom ? new FakeRandom() : null);
            beforeRestore?.Invoke(loop);
            loop.Restore(source.Loop.ToSave());
            return new Rig(session, loop);
        }

        private static SlotStart CurrentSlotOf(SchoolLifeSession session)
        {
            PropertyInfo property = typeof(SchoolLifeSession)
                .GetProperty("CurrentSlot", BindingFlags.NonPublic | BindingFlags.Instance);
            return (SlotStart)property.GetValue(session);
        }

        [TestCase("place")]
        [TestCase("choice")]
        [TestCase("outing")]
        public void MidSlotSameAsUninterrupted(string scenario)
        {
            Rig control = NewRig(scenario);
            Rig cut = NewRig(scenario);
            TickDays(cut.Loop, cut.Loop.DaysInSlot / 2);
            TownSaveData saved = cut.Loop.ToSave();
            Assert.That(saved.pick_id, Is.Not.Empty, "보기를 쌓는 중이어야 이 확인이 뜻이 있어요");
            Rig revived = ReviveRig(cut);
            AssertSameSave(saved, revived.Loop.ToSave());
            FinishSlot(control.Loop);
            FinishSlot(revived.Loop);
            AssertSameSave(control.Session.ToSave(), revived.Session.ToSave());
            AssertSameSave(control.Loop.ToSave(), revived.Loop.ToSave());
        }

        [Test]
        public void OutingPickKept()
        {
            Rig cut = NewRig("outing");
            string id = cut.Loop.Pick.id;
            Assert.That(Outings.Drafts("high").Exists(choice => choice.id == id), Is.True, "외출 보기를 뽑았어야 해요");
            Rig revived = ReviveRig(cut);
            Assert.That(revived.Loop.Pick.id, Is.EqualTo(id));
            Assert.That(revived.Loop.Place, Is.EqualTo(Place.Outing));
        }

        [Test]
        public void SlotIsSameObject()
        {
            Rig cut = NewRig("place");
            Rig revived = ReviveRig(cut);
            Assert.That(revived.Loop.Slot, Is.Not.Null);
            Assert.That(revived.Loop.Slot, Is.SameAs(CurrentSlotOf(revived.Session)));
            Assert.That(revived.Loop.Slot, Is.Not.SameAs(cut.Loop.Slot));
        }

        [Test]
        public void ChoiceOptionsKept()
        {
            SchoolLifeSession session = NewSession();
            var loop = new TownLoop(session, _rules);
            Assert.That(loop.Begin(), Is.EqualTo(SlotKind.Choice));
            loop.Arrive();
            List<string> ids = loop.Slot.Options.ConvertAll(choice => choice.id);
            Assert.That(ids, Has.Count.EqualTo(3));
            Rig revived = ReviveRig(new Rig(session, loop));
            Assert.That(revived.Loop.Kind, Is.EqualTo(SlotKind.Choice));
            Assert.That(revived.Loop.Slot.Options.ConvertAll(choice => choice.id), Is.EqualTo(ids));
            Assert.That(revived.Loop.Arrived, Is.True);
            Assert.That(revived.Loop.Paused, Is.EqualTo(loop.Paused));
        }

        [Test]
        public void PausedKept()
        {
            SchoolLifeSession session = NewSession();
            var loop = new TownLoop(session, _rules);
            loop.Begin();
            session.Choose(loop.Slot.Affordable[0]);
            loop.Finish(Place.Playground);
            session.AddGauge(GaugeType.Stamina, -100);
            loop.Begin();
            Assert.That(loop.Paused, Is.True, "낮은 체력으로 놀이터에 가면 멈춰야 해요");
            Rig revived = ReviveRig(new Rig(session, loop));
            Assert.That(revived.Loop.Paused, Is.True);
            Assert.That(revived.Loop.Pick, Is.Null);
        }

        [Test]
        public void QueuedPlaceKept()
        {
            Rig cut = NewRig("place");
            TickDays(cut.Loop, 2);
            Assert.That(cut.Loop.Tap(Place.Home), Is.True);
            Assert.That(cut.Loop.Queued, Is.EqualTo(Place.Home));
            Rig revived = ReviveRig(cut);
            Assert.That(revived.Loop.Queued, Is.EqualTo(Place.Home));
            Assert.That(ReviveRig(NewRig("place")).Loop.Queued, Is.Null);
        }

        // 대학 겨울방학 칸(15번) 앞의 세션이에요: 캠퍼스에서 할 수 있는 계절학기 보기 하나를 더해 둬요 (UniversitySession 몫).
        private SchoolLifeSession UniversityBeforeWinter()
        {
            SchoolLifeSession session = NewSession();
            PlayFirst(session, 12);
            session.BeginUniversity(4);
            PlayFirst(session, 3);
            AddSeasonalTerm(session);
            return session;
        }

        private static void AddSeasonalTerm(SchoolLifeSession session)
        {
            var term = new ChoiceData
            {
                id = UniversityRules.SeasonalTermId, category = "study", stage = "university", slot = "any",
                title = UniversityRules.SeasonalTitle,
            };
            term.conditions.min_age = 19;
            term.conditions.max_age = 22;
            session.AddChoice(term);
        }

        [Test]
        public void PickedForSlotKept()
        {
            SchoolLifeSession session = UniversityBeforeWinter();
            var loop = new TownLoop(session, _rules);
            loop.Restore(new TownSaveData { choice_year = 3, place = (int)Place.School });
            Assert.That(loop.Tap(Place.School), Is.True);
            Assert.That(loop.ToSave().picked_for_slot, Is.EqualTo(session.SlotsDone));
            Rig revived = ReviveRig(new Rig(session, loop));
            AddSeasonalTerm(revived.Session);
            Assert.That(revived.Loop.Begin(), Is.EqualTo(SlotKind.Place));
            Assert.That(revived.Loop.Place, Is.EqualTo(Place.School), "직접 누른 캠퍼스는 겨울 칸에도 남아요 (결정 405)");
        }

        [Test]
        public void UnpickedSeasonalCampusFallsHome()
        {
            SchoolLifeSession session = UniversityBeforeWinter();
            var loop = new TownLoop(session, _rules);
            loop.Restore(new TownSaveData { choice_year = 3, place = (int)Place.School });
            Rig revived = ReviveRig(new Rig(session, loop));
            AddSeasonalTerm(revived.Session);
            Assert.That(revived.Loop.Begin(), Is.EqualTo(SlotKind.Place));
            Assert.That(revived.Loop.Place, Is.EqualTo(Place.Home), "누르지 않았으면 겨울 칸은 집이에요");
        }

        [Test]
        public void BubbleKept()
        {
            Rig cut = NewRig("place", true);
            for (int i = 0; i < 40 && cut.Loop.Bubble == null; i++)
            {
                cut.Loop.TickDay();
            }

            cut.Loop.TickDay();
            Assert.That(cut.Loop.Bubble, Is.Not.Null);
            Assert.That(cut.Loop.Bubble.Remaining, Is.LessThan(BubbleDirector.LifeSeconds));
            Rig revived = ReviveRig(cut, true);
            Assert.That(revived.Loop.Bubble.Gauge, Is.EqualTo(cut.Loop.Bubble.Gauge));
            Assert.That(revived.Loop.Bubble.Remaining, Is.EqualTo(cut.Loop.Bubble.Remaining));
            Assert.That(revived.Loop.BubbleCooldown, Is.EqualTo(cut.Loop.BubbleCooldown));
        }

        [Test]
        public void BubbleCooldownKept()
        {
            Rig cut = NewRig("place", true);
            while (cut.Loop.Bubble == null)
            {
                cut.Loop.TickDay();
            }

            Assert.That(cut.Loop.ClaimBubble(), Is.True);
            cut.Loop.TickDay();
            Assert.That(cut.Loop.BubbleCooldown, Is.InRange(0.01f, BubbleDirector.CooldownSeconds - 0.01f));
            Rig revived = ReviveRig(cut, true);
            Assert.That(revived.Loop.Bubble, Is.Null);
            Assert.That(revived.Loop.BubbleCooldown, Is.EqualTo(cut.Loop.BubbleCooldown));
        }

        private static SpanLoop NewSpan(SchoolLifeSession session, Action onComplete) =>
            new SpanLoop(session, EffectPlan.Of(GaugeType.Language, 30, -500), onComplete);

        private static void FinishSpan(SpanLoop span)
        {
            for (int i = 0; i < SpanLoop.DaysInSpan + 2 && !span.Done; i++)
            {
                span.TickDay();
            }

            Assert.That(span.Done, Is.True, "기간이 끝나야 해요");
        }

        // 고교 12칸을 마친 세션을 만들어요 (기간은 칸 사이에서 시작해요).
        private SchoolLifeSession SessionBeforeSpan()
        {
            SchoolLifeSession session = NewSession();
            PlayFirst(session, 12);
            return session;
        }

        [Test]
        public void MidSpanSame()
        {
            SchoolLifeSession control = SessionBeforeSpan();
            SchoolLifeSession cut = SessionBeforeSpan();
            int controlEnds = 0;
            int revivedEnds = 0;
            SpanLoop whole = NewSpan(control, () => controlEnds++);
            SpanLoop part = NewSpan(cut, null);
            RunDays(part, 100);
            SpanSaveData saved = part.ToSave();
            Assert.That(saved.has_span && saved.day_index == 100 && !saved.done, Is.True);
            SchoolLifeSession revivedSession = ReviveMid(cut);
            SpanLoop revived = SpanLoop.Resume(revivedSession, saved, () => revivedEnds++);
            AssertSameSave(saved, revived.ToSave());
            FinishSpan(whole);
            FinishSpan(revived);
            AssertSameSave(control.ToSave(), revivedSession.ToSave());
            AssertSameSave(whole.ToSave(), revived.ToSave());
            Assert.That(new[] { controlEnds, revivedEnds }, Is.EqualTo(new[] { 1, 1 }), "끝 동작은 한 번씩이에요");
        }

        private static void RunDays(SpanLoop span, int days)
        {
            for (int day = 0; day < days; day++)
            {
                span.TickDay();
            }
        }

        [Test]
        public void ResumeDoesNotRestartTheSpan()
        {
            SchoolLifeSession cut = NewSession();
            PlayFirst(cut, 12);
            SpanLoop part = NewSpan(cut, null);
            for (int day = 0; day < 10; day++)
            {
                part.TickDay();
            }

            SchoolLifeSession revivedSession = ReviveMid(cut);
            Assert.That(revivedSession.IsSpanRunning, Is.True);
            SpanLoop revived = SpanLoop.Resume(revivedSession, part.ToSave(), null);
            Assert.That(revived.DayIndex, Is.EqualTo(10));
            Assert.That(revived.Elapsed, Is.EqualTo(part.Elapsed));
            Assert.That(revivedSession.ToSlotSave().accrued_day, Is.EqualTo(cut.ToSlotSave().accrued_day));
        }

        [Test]
        public void DoneSpanResumes()
        {
            SchoolLifeSession cut = NewSession();
            PlayFirst(cut, 12);
            SpanLoop span = NewSpan(cut, null);
            FinishSpan(span);
            SpanLoop revived = SpanLoop.Resume(ReviveMid(cut), span.ToSave(), null);
            Assert.That(revived.Done, Is.True);
            Assert.That(revived.Asleep, Is.True, "마지막 날(2월 28일)은 밤이에요");
            Assert.That(revived.ClockMinutes, Is.EqualTo(GameCalendar.WakeMinutes));
            Assert.That(revived.TickDay(), Is.False);
        }

        [Test]
        public void SpanOwnerAndKindKept()
        {
            SchoolLifeSession cut = NewSession();
            PlayFirst(cut, 12);
            SpanLoop part = NewSpan(cut, null);
            SpanSaveData saved = part.ToSave();
            saved.owner = (int)SpanOwner.JobMilitary;
            saved.leave_kind = (int)LeaveKind.StudyAbroad;
            SpanLoop revived = SpanLoop.Resume(ReviveMid(cut), saved, null);
            Assert.That(revived.Owner, Is.EqualTo(SpanOwner.JobMilitary));
            Assert.That(revived.LeaveKind, Is.EqualTo(LeaveKind.StudyAbroad));
            AssertSameSave(saved, revived.ToSave());
            Assert.That(part.Owner, Is.EqualTo(SpanOwner.None));
        }

        [Test]
        public void AsleepFromDate()
        {
            Rig cut = NewRig("choice");
            Assert.That(cut.Loop.Asleep, Is.False);
            for (int i = 0; i < 40 && !cut.Loop.Asleep; i++)
            {
                cut.Loop.TickDay();
            }

            Assert.That(cut.Loop.Asleep, Is.True, "3월 24일부터 밤이에요");
            int events = 0;
            Rig revived = ReviveRig(cut, false, loop => loop.SleepChanged += asleep => events++);
            Assert.That(revived.Loop.Asleep, Is.True);
            Assert.That(events, Is.EqualTo(0), "되살릴 때는 SleepChanged를 부르지 않아요 (컨트롤러가 GoToBed, S11)");
            Assert.That(ReviveRig(NewRig("choice")).Loop.Asleep, Is.False, "낮 날은 깨어 있어요");
        }

        [Test]
        public void AsleepBetweenSlotsFromTheLastDay()
        {
            Rig cut = NewRig("place");
            FinishSlot(cut.Loop);
            Assert.That(cut.Loop.Asleep, Is.True, "칸 끝(달의 마지막 날)은 밤이라 다음 칸까지 자요");
            Assert.That(ReviveRig(cut).Loop.Asleep, Is.True);
            var fresh = new TownLoop(NewSession(), _rules);
            fresh.Restore(new TownSaveData());
            Assert.That(fresh.Asleep, Is.False);
        }

        [Test]
        public void SpanAsleepFromDate()
        {
            SchoolLifeSession cut = NewSession();
            PlayFirst(cut, 12);
            SpanLoop part = NewSpan(cut, null);
            for (int i = 0; i < 40 && !part.Asleep; i++)
            {
                part.TickDay();
            }

            Assert.That(part.Asleep, Is.True);
            Assert.That(SpanLoop.Resume(ReviveMid(cut), part.ToSave(), null).Asleep, Is.True);
            SchoolLifeSession early = NewSession();
            PlayFirst(early, 12);
            SpanLoop start = NewSpan(early, null);
            Assert.That(SpanLoop.Resume(ReviveMid(early), start.ToSave(), null).Asleep, Is.False, "첫날은 낮이에요");
        }

        [Test]
        public void DateFromState()
        {
            Rig cut = NewRig("place");
            TickDays(cut.Loop, 30);
            cut.Loop.Tick(0.1f);
            Rig revived = ReviveRig(cut);
            Assert.That(revived.Loop.DateText, Is.EqualTo(cut.Loop.DateText));
            Assert.That(revived.Loop.ClockMinutes, Is.EqualTo(cut.Loop.ClockMinutes));
            Assert.That(revived.Loop.Elapsed, Is.EqualTo(cut.Loop.Elapsed));
            Assert.That(revived.Loop.DayIndex, Is.EqualTo(cut.Loop.DayIndex));
        }

        [Test]
        public void SpanDateFromState()
        {
            SchoolLifeSession cut = NewSession();
            PlayFirst(cut, 12);
            SpanLoop part = NewSpan(cut, null);
            for (int day = 0; day < 40; day++)
            {
                part.TickDay();
            }

            part.Tick(0.1f);
            SpanLoop revived = SpanLoop.Resume(ReviveMid(cut), part.ToSave(), null);
            Assert.That(revived.DateText, Is.EqualTo(part.DateText));
            Assert.That(revived.ClockMinutes, Is.EqualTo(part.ClockMinutes));
        }

        private TestDelegate TownRestoreOf(Rig cut, Action<TownSaveData> spoil)
        {
            return () =>
            {
                SchoolLifeSession session = ReviveMid(cut.Session);
                TownSaveData data = cut.Loop.ToSave();
                spoil(data);
                new TownLoop(session, _rules).Restore(data);
            };
        }

        [Test]
        public void BadTownDataIsReportedAsArgumentExceptions()
        {
            Rig cut = NewRig("place");
            TickDays(cut.Loop, 3);
            Assert.DoesNotThrow(TownRestoreOf(cut, data => { }));
            Assert.Throws<ArgumentException>(TownRestoreOf(cut, data => data.place = 99));
            Assert.Throws<ArgumentException>(TownRestoreOf(cut, data => data.kind = 99));
            Assert.Throws<ArgumentException>(TownRestoreOf(cut, data => data.queued = 99));
            Assert.Throws<ArgumentException>(TownRestoreOf(cut, data => data.day_index = 9999));
            Assert.Throws<ArgumentException>(TownRestoreOf(cut, data => data.elapsed = float.NaN));
            Assert.Throws<ArgumentException>(TownRestoreOf(cut, data => data.has_slot = false));
            Assert.Throws<ArgumentException>(TownRestoreOf(cut, data => data.bubble = null));
            Assert.Throws<ArgumentException>(TownRestoreOf(cut, data =>
            {
                data.bubble.has_bubble = true;
                data.bubble.gauge = 99;
                data.bubble.remaining = 1f;
            }));
        }

        // 칸 안에서 시간은 오늘이 끝나기 전이에요 (Tick이 넘어간 날을 곧바로 지나서요). 하루 길이는 코드에서 가져와요.
        [Test]
        public void TownElapsedPastTheDayIsRejected()
        {
            Rig cut = NewRig("place");
            TickDays(cut.Loop, 3);
            Assert.DoesNotThrow(TownRestoreOf(cut, data => ElapsedAt(data, 1f, -0.01f)));
            Assert.Throws<ArgumentException>(TownRestoreOf(cut, data => ElapsedAt(data, 1f, 0.01f)));
            Assert.Throws<ArgumentException>(TownRestoreOf(cut, data => ElapsedAt(data, 5f, 0f)));
        }

        private static void ElapsedAt(TownSaveData data, float days, float offset) =>
            data.elapsed = (data.day_index + days) * GameCalendar.DaySeconds + offset;

        // 옛 속도(한 해 240초)로 칸 중간에 저장한 판은 시간이 오늘보다 앞이라, 되살릴 때 오늘의 시작으로 올려요 (결정 722).
        private const float OldDaySeconds = 240f / GameCalendar.DaysInYear;

        [Test]
        public void TownSavedAtOldSpeedStartsAtToday()
        {
            Rig cut = NewRig("place");
            TickDays(cut.Loop, 40);
            TownSaveData data = cut.Loop.ToSave();
            int today = data.day_index;
            data.elapsed = today * OldDaySeconds + 0.01f;
            var loop = new TownLoop(ReviveMid(cut.Session), _rules);
            loop.Restore(data);
            Assert.That(loop.Elapsed, Is.GreaterThanOrEqualTo(today * GameCalendar.DaySeconds));
            int dayOfYear = GameCalendar.DayOfYear(2, today); // place는 2학기 칸이에요
            Assert.That(loop.ClockMinutes, Is.EqualTo(GameCalendar.ClockMinutes(dayOfYear, 0f)));
            for (int i = 0; i < 4; i++)
            {
                loop.Tick(GameCalendar.DaySeconds / 4f);
            }

            loop.Tick(0.01f); // float 오차 몫
            Assert.That(loop.DayIndex, Is.EqualTo(today + 1));
        }

        [Test]
        public void SpanSavedAtOldSpeedStartsAtToday()
        {
            SchoolLifeSession session = SessionBeforeSpan();
            SpanLoop part = NewSpan(session, null);
            RunDays(part, 100);
            SpanSaveData data = part.ToSave();
            data.elapsed = data.day_index * OldDaySeconds + 0.01f;
            SpanLoop revived = SpanLoop.Resume(ReviveMid(session), data, null);
            Assert.That(revived.Elapsed, Is.GreaterThanOrEqualTo(100 * GameCalendar.DaySeconds));
            Assert.That(revived.ClockMinutes, Is.EqualTo(GameCalendar.ClockMinutes(100, 0f)));
            for (int i = 0; i < 4; i++)
            {
                revived.Tick(GameCalendar.DaySeconds / 4f);
            }

            revived.Tick(0.01f); // float 오차 몫
            Assert.That(revived.DayIndex, Is.EqualTo(101));
        }

        [Test]
        public void BadTownDataIsReportedAsKnownExceptions()
        {
            Rig cut = NewRig("place");
            TickDays(cut.Loop, 3);
            Assert.Throws<KeyNotFoundException>(TownRestoreOf(cut, data => data.pick_id = "없는_보기"));
            Assert.Throws<InvalidOperationException>(() => cut.Loop.Restore(cut.Loop.ToSave()));
            var fresh = new TownLoop(NewSession(), _rules);
            Assert.Throws<ArgumentNullException>(() => fresh.Restore(null));
            Assert.Throws<ArgumentException>(() => fresh.Restore(new TownSaveData { has_slot = true }));
            Assert.Throws<ArgumentException>(() => fresh.Restore(new TownSaveData { accruing = true }));
        }

        [Test]
        public void BadBubbleDataIsReportedAsKnownExceptions()
        {
            var bubbles = new BubbleDirector();
            var notAbility = new BubbleSaveData { has_bubble = true, gauge = (int)GaugeType.Mental, remaining = 1f };
            Assert.Throws<ArgumentException>(() => bubbles.Restore(notAbility));
            Assert.Throws<ArgumentException>(() => bubbles.Restore(new BubbleSaveData { has_bubble = true }));
            Assert.Throws<ArgumentException>(() => bubbles.Restore(new BubbleSaveData { cooldown_left = -1f }));
            Assert.Throws<ArgumentException>(() => bubbles.Restore(new BubbleSaveData { cooldown_left = float.NaN }));
            Assert.Throws<ArgumentNullException>(() => bubbles.Restore(null));
            bubbles.Restore(new BubbleSaveData { cooldown_left = 3f });
            Assert.That(bubbles.CooldownLeft, Is.EqualTo(3f));
            Assert.Throws<InvalidOperationException>(() => bubbles.Restore(new BubbleSaveData()));
        }

        private static TestDelegate SpanResumeOf(SpanSaveData data, bool running = true)
        {
            return () =>
            {
                SchoolLifeSession session = new SchoolLifeSession(
                    TestData.Choices(), TestData.Schools(), TestData.Rules(), new FakeRandom());
                session.Start(2, "male", TestData.GeneralHigh);
                PlayFirst(session, 12);
                if (running)
                {
                    session.BeginSpanAccrual(EffectPlan.Of(GaugeType.Language, 30, -500));
                }

                SpanLoop.Resume(session, data, null);
            };
        }

        private static SpanSaveData Mid(Action<SpanSaveData> spoil = null)
        {
            var data = new SpanSaveData { has_span = true, day_index = 5, elapsed = 3f };
            spoil?.Invoke(data);
            return data;
        }

        [Test]
        public void BadSpanDataIsReportedAsKnownExceptions()
        {
            Assert.DoesNotThrow(SpanResumeOf(Mid()));
            Assert.Throws<ArgumentException>(SpanResumeOf(new SpanSaveData()));
            Assert.Throws<ArgumentException>(SpanResumeOf(Mid(data => data.owner = 99)));
            Assert.Throws<ArgumentException>(SpanResumeOf(Mid(data => data.leave_kind = 99)));
            Assert.Throws<ArgumentException>(SpanResumeOf(Mid(data => data.day_index = -1)));
            Assert.Throws<ArgumentException>(SpanResumeOf(Mid(data => data.day_index = SpanLoop.DaysInSpan + 1)));
            Assert.Throws<ArgumentException>(SpanResumeOf(Mid(data => data.elapsed = -1f)));
            Assert.Throws<ArgumentException>(SpanResumeOf(Mid(data => data.done = true)));
            Assert.Throws<ArgumentException>(SpanResumeOf(Mid(data => data.day_index = SpanLoop.DaysInSpan)));
        }

        [Test]
        public void SpanElapsedPastTheDayIsRejected()
        {
            float day = GameCalendar.DaySeconds;
            Assert.DoesNotThrow(SpanResumeOf(Mid(data => data.elapsed = (data.day_index + 1) * day - 0.01f)));
            SpanSaveData over = Mid(data => data.elapsed = (data.day_index + 1) * day + 0.01f);
            Assert.Throws<ArgumentException>(SpanResumeOf(over));
            Assert.Throws<ArgumentException>(SpanResumeOf(Mid(data => data.elapsed = (data.day_index + 5) * day)));
        }

        [Test]
        public void DoneSpanWithAnOvershotLastTickRoundTrips()
        {
            SchoolLifeSession session = new SchoolLifeSession(
                TestData.Choices(), TestData.Schools(), TestData.Rules(), new FakeRandom());
            session.Start(2, "male", TestData.GeneralHigh);
            PlayFirst(session, 12);
            var span = new SpanLoop(session, EffectPlan.Of(GaugeType.Language, 30, -500));
            while (span.DayIndex < SpanLoop.DaysInSpan - 1)
            {
                span.TickDay();
            }

            span.Speed = DayClock.HighSpeed; // 마지막 Tick 하나가 하루가 넘게 흘러요 (Finish가 시간을 안 비워요)
            Assert.That(span.Tick(TownLoop.MaxStep), Is.True);
            SpanSaveData saved = span.ToSave();
            Assert.That(saved.elapsed, Is.GreaterThan((SpanLoop.DaysInSpan + 1) * GameCalendar.DaySeconds));
            SpanLoop revived = SpanLoop.Resume(session, saved, null);
            Assert.That(revived.Done, Is.True);
            LifeSaveAssert.AreSame(saved, revived.ToSave());
        }

        [Test]
        public void SpanResumeNeedsAMatchingSession()
        {
            Assert.Throws<InvalidOperationException>(SpanResumeOf(Mid(), false));
            SpanSaveData finished = Mid(data => { data.done = true; data.day_index = SpanLoop.DaysInSpan; });
            Assert.Throws<InvalidOperationException>(SpanResumeOf(finished));
            Assert.DoesNotThrow(SpanResumeOf(finished, false));
            Assert.Throws<ArgumentNullException>(SpanResumeOf(null));
            Assert.Throws<ArgumentNullException>(() => SpanLoop.Resume(null, Mid(), null));
        }

        [Test]
        public void SpanningSaveWithoutPlanIsRejected()
        {
            SchoolSaveData data = NewSession().ToSave();
            data.spanning = true;
            SchoolLifeSession revived = Blank();
            revived.Restore(data);
            Assert.Throws<ArgumentException>(() => revived.RestoreSlot(new SchoolSlotSaveData()));
            Assert.That(revived.IsSpanRunning, Is.True);
        }

        [Test]
        public void WealthTierOutOfRangeIsRejected()
        {
            foreach (int tier in new[] { -1, _rules.allowance_per_slot.Length })
            {
                SchoolSaveData data = NewSession().ToSave();
                data.wealth_tier = tier;
                Assert.Throws<ArgumentException>(() => Blank().Restore(data), "형편 등급 " + tier);
            }
        }

        private LifeSections TownSectionsFor(SchoolLifeSession session, TownLoop loop)
        {
            LifeSections sections = SectionsFor(session);
            sections.Add(new TownSection(loop));
            return sections;
        }

        [Test]
        public void TownSectionRoundTripsThroughLifeData()
        {
            Rig cut = NewRig("outing");
            TickDays(cut.Loop, 5);
            var life = new LifeData();
            TownSectionsFor(cut.Session, cut.Loop).CaptureAll(life);
            Assert.That(life.town.has_slot, Is.True);
            SchoolLifeSession session = Blank();
            var loop = new TownLoop(session, _rules);
            Assert.That(TownSectionsFor(session, loop).RestoreAll(life), Is.Null);
            AssertSameSave(cut.Loop.ToSave(), loop.ToSave());
            life.town.place = 99;
            SchoolLifeSession other = Blank();
            Assert.That(TownSectionsFor(other, new TownLoop(other, _rules)).RestoreAll(life), Is.EqualTo("마을"));
        }

        [Test]
        public void SpanSectionRoundTripsThroughLifeData()
        {
            SchoolLifeSession cut = NewSession();
            PlayFirst(cut, 12);
            SpanLoop part = NewSpan(cut, null);
            part.TickDay();
            var life = new LifeData();
            SectionsFor(cut).CaptureAll(life);
            new SpanSection(() => part, data => { }).Capture(life);
            Assert.That(life.span.has_span, Is.True);
            SchoolLifeSession session = Blank();
            SpanLoop resumed = null;
            LifeSections sections = SectionsFor(session);
            sections.Add(new SpanSection(() => resumed, data => resumed = SpanLoop.Resume(session, data, null)));
            Assert.That(sections.RestoreAll(life), Is.Null);
            AssertSameSave(part.ToSave(), resumed.ToSave());
        }

        [Test]
        public void SpanSectionWithoutASpanIsFresh()
        {
            var life = new LifeData();
            bool resumed = false;
            var section = new SpanSection(() => null, data => resumed = true);
            section.Capture(life);
            LifeSaveAssert.IsFresh(life.span);
            section.Restore(life);
            Assert.That(resumed, Is.False);
            Assert.That(section.Name, Is.EqualTo("기간"));
        }
    }
}
