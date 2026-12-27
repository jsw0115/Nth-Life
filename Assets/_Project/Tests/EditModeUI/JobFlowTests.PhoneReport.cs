using System.Linq;
using NthLife.Core;
using NthLife.Life;
using NthLife.Tests;
using NUnit.Framework;
using UnityEngine.UI;

namespace NthLife.UI.Tests
{
    // 학생 생활이 끝날 때의 모의 투자 성적표와 마무리 화면의 사진이에요 (게시판 3-5-3·3-5-5).
    public sealed partial class JobFlowTests
    {
        private const string ReportTitle = "모의 투자 성적표";

        private static readonly (PhotoKind, int)[] s_taken =
        {
            (PhotoKind.Entrance, 17), (PhotoKind.Festival, 17), (PhotoKind.Graduation, 19), (PhotoKind.FirstWork, 24),
        };

        [Test] // 확인하기 전에는 이어 해도 다시 뜨고, 확인한 뒤에는 안 떠요
        public void PhoneReportShowsOnceWhenCollegeIsSkipped()
        {
            using (TownRig rig = SkippedCollege(true))
            {
                Assert.That(EndingFlowTests.Title(rig), Is.EqualTo(ReportTitle));
                Assert.That(EndingFlowTests.Message(rig), Does.Contain(UiText.Won(Phone.MockStart))
                    .And.Contain("(+0%)").And.Contain("실제 투자 조언이 아니에요"));
                using (TownRig resumed = TownRig.Resumed(rig.Files))
                {
                    Assert.That(EndingFlowTests.Title(resumed), Is.EqualTo(ReportTitle), "못 본 카드는 다시 떠요");
                    EndingFlowTests.Click(resumed, "확인");
                    AssertCareerPickWithoutCard(resumed);
                    using (TownRig again = TownRig.Resumed(rig.Files))
                    {
                        AssertCareerPickWithoutCard(again);
                    }
                }
            }
        }

        [Test]
        public void PhoneReportIsSkippedWithoutTrading()
        {
            using (TownRig rig = SkippedCollege(false))
            {
                AssertCareerPickWithoutCard(rig);
            }
        }

        [Test]
        public void PhoneReportShowsAtUniversityGraduation()
        {
            using (TownRig rig = TownRig.Build())
            {
                EnterUniversity(rig, "female");
                while (!rig.Session.IsSchoolLifeComplete)
                {
                    rig.Session.PassRetiredSlot();
                }

                rig.Get<Phone>("_phone").Buy(0);
                rig.Call("StartJobSearch"); // 졸업 화면의 [졸업하기]
                Assert.That(EndingFlowTests.Title(rig), Is.EqualTo(ReportTitle));
            }
        }

        // 이미 학생 때를 지난 옛 저장에는 칸이 없어서 성적표가 뒤늦게 뜨지 않아요.
        [Test]
        public void PhoneReportDoesNotAppearForOldSaves()
        {
            using (TownRig rig = SkippedCollege(true))
            using (TownRig old = TownRig.Resumed(OldFiles(rig.Saves.Data, "phone_report_due")))
            {
                Assert.That(old.Get<Phone>("_phone").Traded, Is.True);
                AssertCareerPickWithoutCard(old);
            }
        }

        // 취업을 시작하면 학생이 아니에요. 진로를 고르기 전의 병역 한 해에 시세가 흘러 성적표와 달라지지 않아요.
        [Test]
        public void PhoneReportValueStopsAtStudentEnd()
        {
            using (TownRig rig = SkippedCollege(true))
            {
                EndingFlowTests.Click(rig, "확인");
                var phone = rig.Get<Phone>("_phone");
                rig.Call("OnJobMilitary");
                for (int day = 0; day < Phone.MarketMonthDays * 2; day++)
                {
                    rig.Call("OnPhoneDay", 1);
                }

                Assert.That(phone.Months, Is.Zero);
            }
        }

        [Test] // 앱을 끄지 않고 내렸다가 돌아와도 못 본 카드는 그대로예요
        public void PhoneReportStaysAfterBackground()
        {
            using (TownRig rig = SkippedCollege(true))
            {
                rig.Call("OnApplicationPause", true);
                rig.Get<FakeClock>("_clock").UtcNow = TownRig.DefaultDay.AddHours(3);
                rig.Call("OnApplicationPause", false);
                Assert.That(EndingFlowTests.Title(rig), Is.EqualTo(ReportTitle));
                Assert.That(rig.Get<Phone>("_phone").ReportDue, Is.True);
            }
        }

        [Test] // 지금 값과 수익률은 시작 금액과 따로 적어요
        public void PhoneReportTellsValueAndRate()
        {
            Assert.That(PhonePresenter.Report(1_230_000, () => { }).Message,
                Does.Contain(UiText.Won(1_230_000)).And.Contain("(+23%)"));
        }

        [TestCase(0, "")]
        [TestCase(1, "입학 17살")]
        [TestCase(4, "축제 17살,졸업 19살,첫 출근 24살")]
        public void FinalScreenShowsLastThreePhotos(int count, string expected)
        {
            using (TownRig rig = TownRig.AtAcademy())
            {
                var phone = new Phone(new FakeRandom());
                rig.Set("_phone", phone);
                rig.Call("SkipPastPhotos"); // 저장할 때 입학 사진이 저절로 남지 않게 해요
                foreach ((PhotoKind kind, int age) in s_taken.Take(count))
                {
                    phone.AddPhoto(kind, age);
                }

                rig.Call("ShowFinal");
                Image[] pictures = rig.Get<FinalView>("_final").GetComponentsInChildren<Image>()
                    .Where(image => image.name.EndsWith("살")).ToArray();
                Assert.That(string.Join(",", pictures.Select(image => image.name)), Is.EqualTo(expected));
                Assert.That(pictures.All(image => image.sprite != null), Is.True);
            }
        }

        // 고교를 마치고 진학하지 않아 취업을 시작한 직후예요.
        private static TownRig SkippedCollege(bool trade)
        {
            TownRig rig = TownRig.Build();
            EnterAfterHighSchool(rig, "male");
            var admission = rig.Get<AdmissionSession>("_admissionSession");
            admission.ChooseTrack("science");
            admission.ContinueToPath();
            admission.SkipCollege();
            if (trade)
            {
                Assert.That(rig.Get<Phone>("_phone").Buy(0), Is.True);
            }

            rig.Set("_locked", false);
            rig.Call("OnEnrollNext");
            return rig;
        }

        private static void AssertCareerPickWithoutCard(TownRig rig)
        {
            Assert.That(rig.Get<WorkCardPopup>("_workCard").gameObject.activeSelf, Is.False);
            Assert.That(rig.Get<CareerPickView>("_careerPick").gameObject.activeSelf, Is.True);
        }
    }
}
