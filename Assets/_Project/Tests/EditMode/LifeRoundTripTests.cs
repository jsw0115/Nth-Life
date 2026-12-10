using System;
using System.Collections;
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
        private static void AssertSameSave(object expected, object actual, string path = "")
        {
            foreach (FieldInfo field in expected.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance))
            {
                object left = field.GetValue(expected);
                object right = field.GetValue(actual);
                string name = path + field.Name;
                if (left is IEnumerable sequence && !(left is string))
                {
                    AssertSameSequence(sequence, (IEnumerable)right, name);
                }
                else if (field.FieldType.IsClass && field.FieldType != typeof(string))
                {
                    AssertSameSave(left, right, name + ".");
                }
                else
                {
                    Assert.That(right, Is.EqualTo(left), name);
                }
            }
        }

        private static void AssertSameSequence(IEnumerable expected, IEnumerable actual, string name)
        {
            List<object> left = ToList(expected);
            List<object> right = ToList(actual);
            Assert.That(right.Count, Is.EqualTo(left.Count), name);
            for (int i = 0; i < left.Count; i++)
            {
                bool nested = left[i] != null && left[i].GetType().IsClass && !(left[i] is string);
                if (nested)
                {
                    AssertSameSave(left[i], right[i], name + "[" + i + "].");
                }
                else
                {
                    Assert.That(right[i], Is.EqualTo(left[i]), name + "[" + i + "]");
                }
            }
        }

        private static List<object> ToList(IEnumerable sequence)
        {
            var items = new List<object>();
            foreach (object item in sequence)
            {
                items.Add(item);
            }

            return items;
        }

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
                job_prep_years = 1, working = true, work_start_slot = 24, work_slots = 8,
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
    }
}
