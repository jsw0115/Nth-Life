using System;
using System.Linq;
using NthLife.Core;
using NthLife.Gauges;
using NthLife.Life;
using NthLife.Tests;
using NUnit.Framework;
using TMPro;

namespace NthLife.UI.Tests
{
    /// <summary>
    /// 고교 자퇴의 버튼·카드·마을 글자가 게임 흐름에 이어졌는지 봐요 (구현계획_고교자퇴 Task 2, 결정 710~722).
    /// </summary>
    public sealed class DropoutFlowTests
    {
        private const string ReserveLabel = "자퇴하기";
        private const string CancelLabel = "자퇴 취소";
        private const string DroppedTitle = "학교를 그만뒀어요";
        private const string PassTitle = "검정고시 합격";
        private const string FailTitle = "검정고시 불합격";
        private const string FailedTitle = "어떻게 할까요?";
        private const string Science = "school_science_high";
        private const int PerYear = GameCalendar.SlotsPerYear;

        [Test]
        public void MenuShowsDropoutOnlyGradeOneTwo()
        {
            using (TownRig rig = New())
            {
                for (int slot = 0; slot < 3 * PerYear; slot++)
                {
                    rig.Call("OpenMenu");
                    Assert.That(Buttons(rig).Contains(ReserveLabel), Is.EqualTo(slot < 2 * PerYear), slot + "칸");
                    Click(rig, "닫기");
                    Play(rig);
                }
            }
        }

        [Test]
        public void ReserveThenCancel()
        {
            using (TownRig rig = New())
            {
                rig.Call("OpenMenu");
                Click(rig, ReserveLabel);
                Assert.That(EndingFlowTests.Title(rig), Is.EqualTo("자퇴"));
                Assert.That(EndingFlowTests.Message(rig), Is.EqualTo("해가 끝나면 학교를 그만둬요. 고3 나이가 끝날 때까지 "
                    + "학교 없이 지내며 검정고시를 봐요. 해가 끝나기 전에는 취소할 수 있어요."));
                Assert.That(Buttons(rig), Is.EqualTo(new[] { "자퇴 예약", "취소" }));
                Click(rig, "취소");
                Assert.That((EndingFlowTests.Title(rig), rig.Session.DropoutReserved), Is.EqualTo(("메뉴", false)));
                Click(rig, ReserveLabel);
                Click(rig, "자퇴 예약");
                Assert.That(CardOpen(rig), Is.False);
                Assert.That(rig.Reload().Data.life.school.dropout_reserved, Is.True);
                rig.Call("OpenMenu");
                Assert.That(Buttons(rig), Does.Contain(CancelLabel).And.No.Member(ReserveLabel));
                Click(rig, CancelLabel);
                Assert.That((EndingFlowTests.Title(rig), rig.Session.DropoutReserved), Is.EqualTo(("메뉴", false)));
                Assert.That(rig.Reload().Data.life.school.dropout_reserved, Is.False);
            }
        }

        // 해와 해 사이(쉬는 시간)에 메뉴는 열리지만 예약하면 취소할 틈이 없어서 버튼이 없어요 (Ruling 7).
        [Test]
        public void NoReserveBetweenYears()
        {
            using (TownRig rig = New())
            {
                RestAfterFirstYear(rig);
                rig.Call("OnMenuPressed");
                Assert.That(EndingFlowTests.Title(rig), Is.EqualTo("메뉴"));
                Assert.That(Buttons(rig), Has.No.Member(ReserveLabel));
            }
        }

        // 칸 중에 연 확인 카드를 해가 끝난 뒤에 눌러도 예약하지 않아요.
        [Test]
        public void StaleConfirmDoesNotReserveBetweenYears()
        {
            using (TownRig rig = New())
            {
                for (int i = 0; i < PerYear - 1; i++)
                {
                    Play(rig);
                }

                rig.Call("OpenMenu");
                Click(rig, ReserveLabel);
                EndSlot(rig);
                Click(rig, "자퇴 예약");
                Assert.That(rig.Session.DropoutReserved, Is.False);
                Assert.That(CardOpen(rig), Is.False);
            }
        }

        // 예약한 판의 [자퇴 취소]는 해와 해 사이에도 남아요.
        [Test]
        public void CancelStaysBetweenYears()
        {
            using (TownRig rig = New())
            {
                Reserve(rig);
                RestAfterFirstYear(rig);
                rig.Call("OnMenuPressed");
                Click(rig, CancelLabel);
                Click(rig, "닫기");
                Next(rig);
                Assert.That((CardOpen(rig), rig.Session.DroppedOut), Is.EqualTo((false, false)));
            }
        }

        [Test]
        public void YearEndAppliesDropout()
        {
            using (TownRig rig = New())
            {
                Reserve(rig);
                PlayUntil(rig, () => CardIs(rig, DroppedTitle));
                Assert.That((rig.Session.SlotsDone, rig.Session.DroppedOut), Is.EqualTo((PerYear, false)));
                Assert.That(EndingFlowTests.Message(rig),
                    Is.EqualTo("학원·문제집·알바를 할 수 있어요. 해가 끝날 때마다 검정고시를 봐요."));
                Assert.That(Buttons(rig), Is.EqualTo(new[] { "확인" }));
                Click(rig, "확인");
                Assert.That((rig.Session.TownStage, rig.Loop.Slot != null), Is.EqualTo(("dropout", true)));
                Assert.That(rig.Reload().Data.life.school.dropout_slot, Is.EqualTo(PerYear));
                AssertDropoutTown(rig);
            }
        }

        [TestCase(100, true)]
        [TestCase(0, false)]
        public void GedCardNextYearEnd(int ability, bool passed)
        {
            using (TownRig rig = New())
            {
                Dropped(rig);
                PlayUntil(rig, () => CardIs(rig, passed ? PassTitle : FailTitle), ability);
                int score = rig.Session.GedScore;
                Assert.That((rig.Session.SlotsDone, rig.Session.GedPassed), Is.EqualTo((2 * PerYear, false)));
                Assert.That(EndingFlowTests.Message(rig), Is.EqualTo(passed
                    ? $"평균 {score}점이에요 (40점 이상 합격). 고3 나이가 끝나면 수능을 볼 수 있어요."
                    : $"평균 {score}점이에요. 40점이 필요해요."));
                Click(rig, "확인");
                Assert.That(rig.Session.GedPassed, Is.EqualTo(passed));
                Assert.That((CardOpen(rig), rig.Loop.Slot != null), Is.EqualTo((false, true)));
                Assert.That(rig.Reload().Data.life.school.ged_slot, Is.EqualTo(2 * PerYear));
            }
        }

        [Test]
        public void FailedAtGradeThreeExtraYear()
        {
            using (TownRig rig = FailedAtGraduation())
            {
                Assert.That(EndingFlowTests.Message(rig), Is.EqualTo("검정고시에 붙지 못한 채 고교 나이가 끝났어요."));
                Assert.That(Buttons(rig), Is.EqualTo(new[] { "한 해 더", "취업 준비" }));
                Assert.That(Active<TrackPickView>(rig, "_trackPick"), Is.False);
                Assert.That(rig.Call("StepName"), Is.EqualTo("검정고시"));
                Click(rig, "한 해 더");
                Assert.That((rig.Session.RetakeYears, rig.Session.TownStage), Is.EqualTo((1, "dropout")));
                Assert.That((CardOpen(rig), rig.Loop.Slot != null), Is.EqualTo((false, true)));
            }
        }

        // [취업 준비]는 진학 안 함 → 취업 준비예요. 입학 결과에서 꺼도 불합격 카드가 다시 뜨지 않아요.
        [Test]
        public void FailedAtGradeThreeJobPrep()
        {
            using (TownRig rig = FailedAtGraduation())
            {
                Click(rig, "취업 준비");
                Assert.That(Active<EnrollResultView>(rig, "_enrollResult"), Is.True);
                Assert.That(Admission(rig).SkippedCollege, Is.True);
                var lines = rig.Get<AdmissionPresenter>("_admissionPresenter").EnrollResult().Lines;
                Assert.That(lines, Has.None.Contains("졸업").And.None.Contains("고졸"), "검정고시에 안 붙었어요");
                using (TownRig resumed = TownRig.Resumed(rig.Files))
                {
                    Assert.That(Active<EnrollResultView>(resumed, "_enrollResult"), Is.True);
                    Assert.That(CardOpen(resumed), Is.False);
                    resumed.Call("OnEnrollNext");
                    resumed.Set("_locked", false);
                    resumed.Call("OnCareerPicked", Career.Developer);
                    AssertJobPrepLooksUsual(resumed);
                }
            }
        }

        [Test]
        public void PassedDropoutSeesTrackPickWithWork()
        {
            using (TownRig rig = New())
            {
                PassedToTrackPick(rig);
                string[] texts = Texts<TrackPickView>(rig, "_trackPick");
                Assert.That(texts, Does.Contain("바로 취업").And.Member("수능 없이 취업 준비로 가요"));
                Assert.That(texts, Has.None.Contains("합격률"));
            }
        }

        // 대학에 간 자퇴생의 옷·폰 단계·상단 줄은 일반 판과 같아요 (DroppedOut은 영원하지만 고교 나이만 달라요).
        [Test]
        public void UniversityAfterDropoutLooksUsual()
        {
            using (TownRig rig = TownRig.Build())
            {
                rig.Set("_random", new FakeRandom()); // 전문대에 꼭 붙어요
                rig.Call("BeginLife", 0, "female", TestData.GeneralHigh);
                PassedToTrackPick(rig);
                EnterJuniorCollege(rig);
                GradeScreenData town = rig.Get<PrototypePresenter>("_presenter").Grade(false);
                Assert.That((town.TownStage, town.Stage), Is.EqualTo(("university", "university")));
                Assert.That(town.Track, Is.Not.EqualTo(Characters.LookStage.Casual), "전공 옷이에요");
                Assert.That(town.Hud.Time, Does.Contain("대학 1학년 · 1학기"));
                Assert.That(rig.Map.DateText, Does.Contain("1학기"));
                Assert.That(rig.Call("get_CurrentPhoneStage"), Is.EqualTo(PhoneStage.University));
            }
        }

        [Test]
        public void NoRivalMockAfterDropout()
        {
            using (TownRig rig = TownRig.Build())
            {
                rig.Set("_rivalNames", ChildNames.All);
                rig.Call("BeginLife", 0, "female", TestData.GeneralHigh);
                rig.Set("_locked", false);
                rig.Call("OnPopupConfirmed"); // 소꿉친구 소개
                Dropped(rig);
                PlayUntil(rig, () => CardIs(rig, PassTitle), 100);
                Click(rig, "확인");
                while (!Active<TrackPickView>(rig, "_trackPick"))
                {
                    Play(rig);
                    Assert.That(CardOpen(rig), Is.False, rig.Session.SlotsDone + "칸");
                }

                Assert.That(rig.Get<Rival>("_rival").Seen, Is.EqualTo(1));
            }
        }

        // 연락처만 Free예요. 학생 화면(모의 투자)은 그대로라서 시세도 흘러야 해요.
        [Test]
        public void MockMarketMovesAfterDropout()
        {
            using (TownRig rig = New())
            {
                Dropped(rig);
                Assert.That(rig.Call("get_CurrentPhoneStage"), Is.EqualTo(PhoneStage.Free));
                var phone = rig.Get<Phone>("_phone");
                int months = phone.Months;
                for (int day = 0; day < Phone.MarketMonthDays; day++)
                {
                    rig.Call("OnPhoneDay", 1);
                }

                Assert.That(phone.Months, Is.EqualTo(months + 1));
            }
        }

        [Test]
        public void OfflineStopsAtDropoutCards()
        {
            using (TownRig rig = New())
            {
                Reserve(rig);
                Play(rig);
                Action show = RunOffline(rig, "자퇴");
                Assert.That((rig.Session.SlotsDone, rig.Session.DroppedOut), Is.EqualTo((PerYear, false)));
                show();
                Assert.That(EndingFlowTests.Title(rig), Is.EqualTo(DroppedTitle));
                Click(rig, "확인");
                Play(rig);
                show = RunOffline(rig, "검정고시");
                Assert.That((rig.Session.SlotsDone, rig.Session.GedPassed), Is.EqualTo((2 * PerYear, false)));
                Assert.That(rig.Reload().Data.life.school.ged_slot, Is.Zero, "[확인] 전에는 안 본 거예요");
                show();
                Assert.That(EndingFlowTests.Title(rig), Does.StartWith("검정고시"));
            }
        }

        [Test]
        public void CardShownAgainOnResume()
        {
            using (TownRig rig = New())
            {
                Reserve(rig);
                PlayUntil(rig, () => CardIs(rig, DroppedTitle));
                using (TownRig resumed = TownRig.Resumed(rig.Files))
                {
                    Assert.That(EndingFlowTests.Title(resumed), Is.EqualTo(DroppedTitle));
                    Assert.That(resumed.Session.DroppedOut, Is.False);
                    Click(resumed, "확인");
                    PlayUntil(resumed, () => CardIs(resumed, PassTitle), 100);
                    AssertGedCardComesBack(resumed, rig.Files);
                }
            }
        }

        // 검정고시에 붙지 않은 판은 이어 해도 수능으로 새지 않아요.
        [Test]
        public void FailedCardShownAgainOnResume()
        {
            using (TownRig rig = FailedAtGraduation())
            using (TownRig resumed = TownRig.Resumed(rig.Files))
            {
                Assert.That(EndingFlowTests.Title(resumed), Is.EqualTo(FailedTitle));
                Assert.That(Active<TrackPickView>(resumed, "_trackPick"), Is.False);

                // 카드가 덮여 시간이 안 흘러도 날짜 칩은 초기 글자("1학기")가 아니라 그 판의 것이에요.
                Assert.That(resumed.Map.DateText, Does.Contain("· 겨울"));
                Assert.That(resumed.Map.Sky, Is.EqualTo(SkyPhase.Night)); // 칩이 "밤"이면 장면도 밤이에요
            }
        }

        [TestCase(false, "자퇴")]
        [TestCase(true, "자퇴 · 검정고시 합격")]
        public void FinalScreenSaysDropout(bool passed, string tail)
        {
            using (TownRig rig = New(4, Science))
            {
                Dropped(rig);
                if (passed)
                {
                    PlayUntil(rig, () => CardIs(rig, PassTitle), 100);
                    Click(rig, "확인");
                }

                FinalScreenData data = rig.Get<PrototypePresenter>("_presenter").Final(0f);
                string school = TestData.Schools().schools.First(s => s.id == Science).name;
                Assert.That((data.Headline, data.Title), Is.EqualTo(("고교 시절 끝!", $"{school} {tail}")));
                Assert.That((data.Bonus, data.Preferred, data.CanTour),
                    Is.EqualTo(($"{school} {tail}", string.Empty, false)));
            }
        }

        // [여기서 끝내기]는 제목을 엔딩 이름으로 바꿔요. 자퇴 줄은 그 아래에 한 번만 남아요 (결정 721).
        [Test]
        public void StopHereKeepsDropoutLine()
        {
            using (TownRig rig = New(4, Science))
            {
                Dropped(rig);
                rig.Call("OnStopHere", new[] { EndingKind.Fire });
                string school = TestData.Schools().schools.First(s => s.id == Science).name;
                string[] lines = EndingFlowTests.FinalTexts(rig).Split('\n');
                Assert.That(lines, Does.Contain("인생 마무리"));
                Assert.That(lines.Count(line => line == $"{school} 자퇴"), Is.EqualTo(1));
            }
        }

        [Test]
        public void NoRetakeWordsForDropout()
        {
            using (TownRig rig = FailedAtGraduation())
            {
                Click(rig, "한 해 더");
                rig.Frame(0.01f);
                Assert.That(rig.Grade.Hud.TimeText, Is.EqualTo("20세 · 자퇴 · 상반기"));
                Assert.That(rig.Map.DateText, Does.Contain("· 상반기"));
                PlayUntil(rig, () => CardIs(rig, PassTitle), 100);
                Click(rig, "확인");
                Assert.That(rig.Session.SlotsDone, Is.EqualTo(4 * PerYear));
                Assert.That(Texts<TrackPickView>(rig, "_trackPick"), Has.None.Contains("재수"));
                Assert.That(rig.Get<Phone>("_phone").Photos.Select(p => p.Kind), Has.No.Member(PhotoKind.Graduation));
                AssertEnrollLines(rig);
            }
        }

        // [한 해 더]는 세지 않고, 검정고시 뒤의 진짜 재수만 "재수 N년 끝"이에요.
        [Test]
        public void RealRetakeAfterExtraYearCountsOnce()
        {
            using (TownRig rig = FailedAtGraduation())
            {
                Click(rig, "한 해 더");
                PlayUntil(rig, () => CardIs(rig, PassTitle), 100);
                Click(rig, "확인");
                AdmissionSession admission = Admission(rig);
                admission.ChooseTrack(SuneungRules.Science);
                admission.ContinueToPath();
                rig.Set("_locked", false);
                rig.Call("OnRetake");
                PlayUntil(rig, () => Active<TrackPickView>(rig, "_trackPick"));
                Assert.That((rig.Session.RetakeYears, admission.RetakeCount), Is.EqualTo((2, 1)));
                Assert.That(Texts<TrackPickView>(rig, "_trackPick"), Does.Contain("재수 1년 끝!"));
            }
        }

        // 결정 724: 진짜 재수 해는 이름·옷·폰·날짜가 일반 재수와 같고 알바가 없어요. 이어 해도요.
        [Test]
        public void RealRetakeLooksLikeUsualRetake()
        {
            using (TownRig rig = New())
            {
                PassedToTrackPick(rig);
                StartRealRetake(rig);
                // 첫 칸 전에 끝난 해를 보여 줘도 교복이 아니에요
                Assert.That(rig.Get<PrototypePresenter>("_presenter").Grade(true).Track,
                    Is.EqualTo(Characters.LookStage.Casual));
                AssertRetakeTown(rig, "1학기", "1학기");
                EndSlot(rig); // 해 첫 칸(카드)을 마치고 쉬는 시간이에요
                rig.Call("TapPlace", Place.Playground);
                Assert.That(rig.Loop.PlanOptions(Place.Playground).Select(c => c.id),
                    Has.No.Member(DropoutRules.PartTimeId));
                Next(rig);
                rig.Call("OnApplicationPause", true);
                using (TownRig resumed = TownRig.Resumed(rig.Files))
                {
                    AssertRetakeTown(resumed, "여름방학", "방학");
                }
            }
        }

        // 알바를 하던 칸에서 꺼도 판을 버리지 않고, 이어서 벌어요.
        [Test]
        public void PartTimeSlotSurvivesResume()
        {
            using (TownRig rig = New())
            {
                Dropped(rig);
                EndSlot(rig); // 해 첫 칸(카드)을 마치고 쉬는 시간이에요
                rig.Call("TapPlace", Place.Playground);
                rig.Loop.Reserve(rig.Loop.PlanOptions(Place.Playground).Single(c => c.id == DropoutRules.PartTimeId));
                Next(rig);
                rig.StepMap();
                rig.PassDay();
                rig.Call("OnApplicationPause", true);
                using (TownRig resumed = TownRig.Resumed(rig.Files))
                {
                    Assert.That(resumed.Loop.Pick?.id, Is.EqualTo(DropoutRules.PartTimeId));
                    (long money, int done) = (resumed.Session.Money, resumed.Session.SlotsDone);
                    resumed.StepMap();
                    resumed.PassDaysUntil(() => resumed.Session.SlotsDone > done);
                    Assert.That(resumed.Session.Money, Is.GreaterThan(money));
                    Assert.That(resumed.Session.History.Last().Label, Is.EqualTo("알바"));
                }
            }
        }

        // [한 해 더]는 몇 번이든 되고, 저장한 판을 버리지 않아요 (결정 720).
        [Test]
        public void SaveRoundTripAfterExtraYear()
        {
            using (TownRig rig = FailedAtGraduation())
            {
                for (int year = 1; year <= 3; year++)
                {
                    Click(rig, "한 해 더");
                    using (TownRig resumed = TownRig.Resumed(rig.Files))
                    {
                        Assert.That((resumed.Session.RetakeYears, Admission(resumed).RetakeCount),
                            Is.EqualTo((year, 0)));
                        Assert.That((resumed.Session.DroppedOut, resumed.Loop.Slot != null), Is.EqualTo((true, true)));
                    }

                    PlayUntil(rig, () => CardIs(rig, FailTitle), 0);
                    Click(rig, "확인");
                    Assert.That(EndingFlowTests.Title(rig), Is.EqualTo(FailedTitle));
                }
            }
        }

        private static TownRig New(int tier = 0, string schoolId = TestData.GeneralHigh)
        {
            TownRig rig = TownRig.Build();
            rig.Call("BeginLife", tier, "female", schoolId);
            return rig;
        }

        private static void Reserve(TownRig rig)
        {
            rig.Call("OpenMenu");
            Click(rig, ReserveLabel);
            Click(rig, "자퇴 예약");
        }

        // 고1 끝에 자퇴한 판이에요.
        private static void Dropped(TownRig rig)
        {
            Reserve(rig);
            PlayUntil(rig, () => CardIs(rig, DroppedTitle));
            Click(rig, "확인");
        }

        [Test] // 검정고시에 못 붙고 바로 취업해도 학생 생활이 끝날 때 성적표를 봐요 (게시판 3-5-3)
        public void PhoneReportShowsAfterFailedGed()
        {
            using (TownRig rig = FailedAtGraduation())
            {
                Assert.That(rig.Get<Phone>("_phone").Buy(0), Is.True);
                Click(rig, "취업 준비");
                rig.Set("_locked", false);
                rig.Call("OnEnrollNext");
                Assert.That(EndingFlowTests.Title(rig), Is.EqualTo("모의 투자 성적표"));
            }
        }

        private static TownRig FailedAtGraduation()
        {
            TownRig rig = New();
            Dropped(rig);
            for (int year = 2; year <= 3; year++)
            {
                PlayUntil(rig, () => CardIs(rig, FailTitle), 0);
                Click(rig, "확인");
            }

            Assert.That(EndingFlowTests.Title(rig), Is.EqualTo(FailedTitle));
            return rig;
        }

        private static void PassedToTrackPick(TownRig rig)
        {
            Dropped(rig);
            PlayUntil(rig, () => CardIs(rig, PassTitle), 100);
            Click(rig, "확인");
            PlayUntil(rig, () => Active<TrackPickView>(rig, "_trackPick"));
        }

        // 전문대에 가서 첫 칸의 하루를 지나요 (선택 화면은 앞 해 밤의 날짜라서요).
        private static void EnterJuniorCollege(TownRig rig)
        {
            AdmissionSession admission = Admission(rig);
            admission.ChooseTrack(SuneungRules.Science);
            admission.ContinueToPath();
            Assert.That(admission.ApplyJuniorCollege().Admitted, Is.True);
            rig.Set("_locked", false);
            rig.Call("OnEnrollNext");
            rig.Call("OnTermSettled", true, true); // 첫 학기 등록금 화면이에요
            rig.Set("_locked", false);
            rig.Call("OnChoicePicked", rig.Loop.Slot.Affordable[0]);
            rig.StepMap();
            rig.PassDay();
        }

        // 진행 중인 칸 하나를 끝까지 보내요. 고르는 칸은 첫 보기, 결과 화면은 확인이에요. 칸 사이 쉬는 시간에 멈춰요.
        private static void EndSlot(TownRig rig)
        {
            int done = rig.Session.SlotsDone;
            rig.Refill();
            if (Active<ChoiceView>(rig, "_choice"))
            {
                rig.Set("_locked", false);
                rig.Call("OnChoicePicked", rig.Loop.Slot.Affordable[0]);
            }

            rig.StepMap();
            rig.PassDaysUntil(() => rig.Session.SlotsDone > done);
            if (Active<ResultView>(rig, "_result"))
            {
                rig.Set("_locked", false);
                rig.Call("OnResultConfirmed");
            }
        }

        // 쉬는 시간을 흘려 다음 칸이나 카드·화면이 뜰 때까지예요.
        private static void Next(TownRig rig)
        {
            bool Stopped() => rig.Loop.Slot != null || CardOpen(rig) || Active<TrackPickView>(rig, "_trackPick");
            for (int i = 0; i < 400 && !Stopped(); i++)
            {
                rig.Frame(TownLoop.MaxStep);
            }

            Assert.That(Stopped(), Is.True);
        }

        private static void Play(TownRig rig)
        {
            EndSlot(rig);
            Next(rig);
        }

        // ability를 주면 칸마다 언어·수리·과학을 그 값으로 놓고 보내요 (검정고시 결과를 정해요).
        private static void PlayUntil(TownRig rig, Func<bool> done, int? ability = null)
        {
            for (int i = 0; i < 3 * PerYear && !done(); i++)
            {
                if (ability is int value)
                {
                    rig.Session.Gauges.Set(GaugeType.Language, value);
                    rig.Session.Gauges.Set(GaugeType.MathScience, value);
                }

                Play(rig);
            }

            Assert.That(done(), Is.True);
        }

        private static void RestAfterFirstYear(TownRig rig)
        {
            for (int i = 0; i < PerYear - 1; i++)
            {
                Play(rig);
            }

            EndSlot(rig);
            Assert.That((rig.Loop.Slot, rig.Session.SlotsDone), Is.EqualTo(((SlotStart)null, PerYear)));
        }

        // 꺼 둔 진행을 돌려 그 이름에서 멈췄는지 보고, 멈춘 화면을 띄울 동작을 돌려줘요.
        private static Action RunOffline(TownRig rig, string stopName)
        {
            rig.Refill();
            var run = ((OfflineReport, Action))rig.Call("RunOffline", 3_600_000L);
            Assert.That((run.Item1.Stop, run.Item1.StopName), Is.EqualTo((OfflineStop.StageStep, stopName)));
            return run.Item2;
        }

        private static void AssertDropoutTown(TownRig rig)
        {
            rig.Frame(0.01f);
            string[] names = rig.Map.GetComponentsInChildren<TMP_Text>(true).Select(t => t.text).ToArray();
            Assert.That(names, Does.Contain("도서관").And.Member("학원").And.No.Member("학교"));
            Assert.That(rig.Grade.Hud.TimeText, Is.EqualTo("18세 · 자퇴 · 상반기"));
            Assert.That(rig.Map.DateText, Does.Contain("· 상반기"));
            Assert.That(rig.Call("TargetTerm"), Is.EqualTo("상반기"));
            Assert.That(rig.Call("get_CurrentPhoneStage"), Is.EqualTo(PhoneStage.Free));
            Assert.That(rig.Get<PrototypePresenter>("_presenter").Grade(false).Track,
                Is.EqualTo(Characters.LookStage.Casual), "사복이에요");
            rig.Map.Teleport(Place.School);
            Assert.That(rig.Map.CurrentScene, Is.EqualTo("library"));
            rig.Map.SetAction("write");
            Assert.That(rig.Map.CurrentScene, Is.EqualTo("library"), "책상 공부를 해도 도서관이에요");
        }

        private static void StartRealRetake(TownRig rig)
        {
            AdmissionSession admission = Admission(rig);
            admission.ChooseTrack(SuneungRules.Science);
            admission.ContinueToPath();
            rig.Set("_locked", false);
            rig.Call("OnRetake");
        }

        private static void AssertRetakeTown(TownRig rig, string term, string date)
        {
            rig.Frame(0.01f);
            string[] names = rig.Map.GetComponentsInChildren<TMP_Text>(true).Select(t => t.text).ToArray();
            Assert.That(names, Does.Contain("재수 학원").And.Member("학원").And.No.Member("도서관"));
            Assert.That(rig.Grade.Hud.TimeText, Is.EqualTo($"20세 · 재수 · {term}"));
            Assert.That(rig.Map.DateText, Does.Contain(date));
            Assert.That(rig.Call("TargetTerm"), Is.EqualTo(UiText.TermName(rig.Loop.TargetSlotInYear)));
            Assert.That(rig.Call("get_CurrentPhoneStage"), Is.EqualTo(PhoneStage.High));
            Assert.That(rig.Get<PrototypePresenter>("_presenter").Grade(false).Track,
                Is.EqualTo(Characters.LookStage.Casual));
            Assert.That(rig.Session.OptionsAt(Place.Playground, rig.Session.SlotsDone).Select(c => c.id),
                Has.No.Member(DropoutRules.PartTimeId));
            rig.Map.Teleport(Place.School);
            Assert.That(rig.Map.CurrentScene, Is.Not.EqualTo("library"));
        }

        private static void AssertJobPrepLooksUsual(TownRig rig)
        {
            rig.Frame(0.01f);
            Assert.That(rig.Session.TownStage, Is.EqualTo("jobprep"));
            Assert.That(rig.Grade.Hud.TimeText, Does.Contain("취업 준비 1년차 · 1학기"));
            Assert.That(rig.Map.DateText, Does.Contain("1학기"));
            Assert.That(rig.Call("get_CurrentPhoneStage"), Is.EqualTo(PhoneStage.Free));
        }

        private static void AssertGedCardComesBack(TownRig rig, MemorySaveStore files)
        {
            string message = EndingFlowTests.Message(rig);
            using (TownRig resumed = TownRig.Resumed(files))
            {
                Assert.That((EndingFlowTests.Title(resumed), EndingFlowTests.Message(resumed)),
                    Is.EqualTo((PassTitle, message)));
                Assert.That(resumed.Session.GedPassed, Is.False);
            }
        }

        private static void AssertEnrollLines(TownRig rig)
        {
            AdmissionSession admission = Admission(rig);
            admission.ChooseTrack(SuneungRules.Science);
            admission.ContinueToPath();
            admission.SkipCollege();
            var lines = rig.Get<AdmissionPresenter>("_admissionPresenter").EnrollResult().Lines;
            Assert.That(lines, Does.Contain("검정고시로 고졸이 됐어요").And.No.Member("고등학교를 졸업했어요"));
            Assert.That(lines, Has.None.Contains("재수"));
        }

        private static AdmissionSession Admission(TownRig rig) => rig.Get<AdmissionSession>("_admissionSession");

        private static bool Active<T>(TownRig rig, string field) where T : ScreenView =>
            rig.Get<T>(field).gameObject.activeSelf;

        private static string[] Texts<T>(TownRig rig, string field) where T : ScreenView
        {
            Assert.That(Active<T>(rig, field), Is.True, field);
            return rig.Get<T>(field).GetComponentsInChildren<TMP_Text>().Select(t => t.text).ToArray();
        }

        private static bool CardOpen(TownRig rig) => Active<WorkCardPopup>(rig, "_workCard")
            || Active<FamilyEventPopup>(rig, "_familyEvent");

        private static bool CardIs(TownRig rig, string title) =>
            Active<WorkCardPopup>(rig, "_workCard") && EndingFlowTests.Title(rig) == title;

        private static string[] Buttons(TownRig rig) => EndingFlowTests.Buttons(rig);

        private static void Click(TownRig rig, string label) => EndingFlowTests.Click(rig, label);
    }
}
