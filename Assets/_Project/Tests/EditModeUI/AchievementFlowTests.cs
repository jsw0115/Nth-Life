using System.Linq;
using NthLife.Characters;
using NthLife.Core;
using NthLife.DataModels;
using NthLife.Life;
using NthLife.Save;
using NthLife.Tests;
using NUnit.Framework;
using UnityEngine.UI;

namespace NthLife.UI.Tests
{
    /// <summary>
    /// 출석 도장·업적·칭호가 컨트롤러에 이어졌는지 봐요 (결정 6·32·358·381·427). 날짜는 모두 가짜 시계고,
    /// 세이브는 메모리 저장소라서 실제 날짜와 persistentDataPath에 기대지 않아요.
    /// </summary>
    public sealed class AchievementFlowTests
    {
        private const string Worn = "칼퇴의 신";
        private static readonly System.DateTime Day1 = new System.DateTime(2026, 12, 1);

        private static FakeClock Clock(System.DateTime day) => new FakeClock { Today = day, UtcNow = day };

        // 칭호를 하나 가진 계정을 미리 저장해 둔 저장소예요 (wear가 true면 달고 있어요).
        private static MemorySaveStore WithTitle(bool wear)
        {
            var files = new MemorySaveStore();
            GameSaveStore seed = TownRig.NewSaves(files, true);
            seed.Data.account.titles.Add(Worn);
            seed.Data.account.equipped_title = wear ? Worn : "";
            Assert.That(seed.Commit(), Is.True);
            return files;
        }

        private static void TapChip(TownRig rig, string title)
        {
            rig.Set("_locked", false);
            rig.Get<AchievementView>("_achievements").GetComponentsInChildren<Button>(true)
                .First(b => b.name == title).onClick.Invoke();
        }

        [Test]
        public void FirstLaunchStampsAttendanceAndSavesIt()
        {
            using (TownRig rig = TownRig.Build(null, Clock(Day1)))
            {
                AccountData account = rig.Saves.Data.account;
                Assert.That(account.rebirth_stones, Is.EqualTo(1));
                Assert.That(account.attendance.streak, Is.EqualTo(1));
                Assert.That(rig.Get<string>("_attendanceNews"), Is.EqualTo("등교 도장 · 환생석 +1 (1일째)"));
                Assert.That(rig.Reload().Data.account.rebirth_stones, Is.EqualTo(1), "도장을 찍자마자 저장해요");
            }
        }

        [Test]
        public void SameDayRelaunchAndResumeDoNotStampAgain()
        {
            using (TownRig rig = TownRig.Build(null, Clock(Day1)))
            {
                rig.Call("OnApplicationPause", false);
                Assert.That(rig.Saves.Data.account.rebirth_stones, Is.EqualTo(1), "같은 날 돌아와도 한 번만이에요");
                using (TownRig again = TownRig.Build(rig.Files, Clock(Day1)))
                {
                    Assert.That(again.Saves.Data.account.rebirth_stones, Is.EqualTo(1), "다시 켜도 한 번만이에요");
                    again.Get<FakeClock>("_clock").Today = Day1.AddDays(1);
                    again.Call("OnApplicationPause", false);
                    Assert.That(again.Saves.Data.account.attendance.streak, Is.EqualTo(2));
                    Assert.That(again.Saves.Data.account.rebirth_stones, Is.EqualTo(2));
                }
            }
        }

        [Test]
        public void ThirtiethDayGrantsPerfectAttendance()
        {
            var files = new MemorySaveStore();
            GameSaveStore seed = TownRig.NewSaves(files, true);
            seed.Data.account.attendance.streak = 29;
            seed.Data.account.attendance.last_date = "2026-11-30";
            Assert.That(seed.Commit(), Is.True);
            using (TownRig rig = TownRig.Build(files, Clock(Day1)))
            {
                AccountData account = rig.Reload().Data.account;
                Assert.That(account.achievements, Is.EqualTo(new[] { AchievementTable.PerfectAttendance }));
                Assert.That(account.rebirth_stones, Is.EqualTo(Attendance.DailyStones + 3), "도장 1 + 개근상 3");
                Assert.That(account.titles, Is.Empty, "개근상은 칭호가 없어요");
            }
        }

        [Test]
        public void StampNewsFloatsOnceWhenTheTownShows()
        {
            using (TownRig rig = TownRig.AtAcademy(null, Clock(Day1)))
            {
                Assert.That(rig.Get<string>("_attendanceNews"), Is.Not.Empty, "마을이 보여도 아직 뜨기 전이에요");
                rig.Frame(0.1f);
                Assert.That(rig.Map.FloatText, Is.EqualTo("등교 도장 · 환생석 +1 (1일째)"));
                Assert.That(rig.Get<string>("_attendanceNews"), Is.Empty, "한 번 띄우면 비워요");
            }
        }

        [Test]
        public void StampAtWorkSaysCommute()
        {
            using (TownRig rig = TownRig.AtWork(WorkPlay.Begin(), new MemorySaveStore()))
            {
                rig.Get<FakeClock>("_clock").Today = TownRig.DefaultDay.AddDays(1);
                rig.Call("OnApplicationPause", false);
                Assert.That(rig.Get<string>("_attendanceNews"), Is.EqualTo("출근 도장 · 환생석 +1 (2일째)"));
            }
        }

        [Test]
        public void FirstPaydayGrantsFirstPayOnceAndSaves()
        {
            WorkPlay play = WorkPlay.Begin();
            play.Work.Events.Clear();
            using (TownRig rig = TownRig.AtWork(play, new MemorySaveStore()))
            {
                rig.PassDaysUntil(() => play.Work.PayCount >= 1);
                AccountData saved = rig.Reload().Data.account;
                Assert.That(saved.achievements, Is.EqualTo(new[] { AchievementTable.FirstPay }));
                Assert.That(saved.rebirth_stones, Is.EqualTo(2), "도장 1 + 첫 월급 1");
                rig.Call("CheckWorkAchievements");
                Assert.That(rig.Saves.Data.account.rebirth_stones, Is.EqualTo(2), "같은 업적은 한 번만이에요");
            }
        }

        // 돈 세션을 붙인 직장 판이에요. money만큼 더 갖고 시작해요.
        private static (TownRig rig, FinanceSession finance) AtWorkWithMoney(long money)
        {
            WorkPlay play = WorkPlay.Begin();
            play.Work.Events.Clear();
            play.School.AddMoney(money);
            var finance = new FinanceSession(play.School, new FakeRandom(Enumerable.Repeat(0.5, 21).ToArray()));
            TownRig rig = TownRig.AtWork(play);
            rig.Call("AttachFinance", finance);
            return (rig, finance);
        }

        [Test]
        public void BuyingStockInTheMoneyMenuGrantsFirstStockAndSaves()
        {
            var (rig, _) = AtWorkWithMoney(1_000_000);
            using (rig)
            {
                rig.Call("OpenMoneyMenu", MoneyTab.Stock);
                rig.Call("OnMoneyBuy", 100_000L);
                Assert.That(rig.Reload().Data.account.achievements, Is.EqualTo(new[] { AchievementTable.FirstStock }));
            }
        }

        [Test]
        public void BuyingAHouseGrantsOwnHomeAndSaves()
        {
            var (rig, finance) = AtWorkWithMoney(300_000_000);
            using (rig)
            {
                rig.Call("OpenMoneyMenu", MoneyTab.House);
                rig.Call("OnHouseBuy");
                rig.Call("OnHouseBought");
                Assert.That(finance.Housing.Stage, Is.EqualTo(HomeStage.Owned));
                Assert.That(rig.Reload().Data.account.achievements, Is.EqualTo(new[] { AchievementTable.OwnHome }));
            }
        }

        // 업적을 켜기 전에 산 주식·집(예전 세이브)은 다음 직장 업적 확인에서 받아요.
        [Test]
        public void StockAndHomeAlreadyHeldAreGrantedAtTheNextCheck()
        {
            var (rig, finance) = AtWorkWithMoney(300_000_000);
            using (rig)
            {
                Assert.That(finance.BuyHouse(), Is.True);
                rig.Get<SchoolLifeSession>("_session").AddMoney(1_000_000);
                Assert.That(finance.BuyStock(0, 500_000), Is.GreaterThan(0));
                rig.Call("CheckWorkAchievements");
                Assert.That(rig.Reload().Data.account.achievements,
                    Is.EquivalentTo(new[] { AchievementTable.FirstStock, AchievementTable.OwnHome }));
            }
        }

        [Test]
        public void TappingATitleChipWearsSavesAndShowsTheTownLine()
        {
            using (TownRig rig = TownRig.Build(WithTitle(false)))
            {
                rig.Call("OpenAchievements");
                TapChip(rig, Worn);
                Assert.That(rig.Reload().Data.account.equipped_title, Is.EqualTo(Worn), "달면 저장해요");
                Assert.That(rig.Grade.Hud.TitleLineText, Is.EqualTo("★ " + Worn));
                TapChip(rig, Worn);
                Assert.That(rig.Reload().Data.account.equipped_title, Is.EqualTo(""), "다시 누르면 떼요");
                Assert.That(rig.Grade.Hud.TitleLineText, Is.EqualTo(""));
            }
        }

        [Test]
        public void WornTitleIsRestoredAtStartAndStaysInTheNextLife()
        {
            using (TownRig rig = TownRig.Build(WithTitle(true)))
            {
                Assert.That(rig.Grade.Hud.TitleLineText, Is.EqualTo("★ " + Worn));
                rig.Call("BeginLife", 0, "male", TestData.GeneralHigh);
                Assert.That(rig.Grade.Hud.TitleLineText, Is.EqualTo("★ " + Worn), "새 인생에도 남아요");
            }
        }
    }
}
