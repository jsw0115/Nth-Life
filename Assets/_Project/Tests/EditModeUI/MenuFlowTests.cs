using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NthLife.Characters;
using NthLife.Core;
using NthLife.DataModels;
using NthLife.Gauges;
using NthLife.Life;
using NthLife.Save;
using NthLife.Tests;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NthLife.UI.Tests
{
    /// <summary>
    /// 어른 마을 메뉴·상점·설정과 계정 저장이 컨트롤러에 이어졌는지 봐요 (결정 299·352·377·378).
    /// 세이브는 모두 메모리 저장소라서 실제 persistentDataPath는 건드리지 않아요.
    /// </summary>
    public sealed partial class MenuFlowTests
    {
        private static float s_now = 1e6f; // 카드마다 앞으로만 가는 시계 (입력 잠금 0.4초를 풀어요)

        private static string[] Texts(TownRig rig) =>
            rig.Get<WorkCardPopup>("_workCard").GetComponentsInChildren<TMP_Text>().Select(t => t.text).ToArray();

        private static string CardTitle(TownRig rig)
        {
            var popup = rig.Get<WorkCardPopup>("_workCard");
            return popup.gameObject.activeSelf ? popup.GetComponentsInChildren<TMP_Text>()[0].text : null;
        }

        // 보이는 버튼 중 그 글자의 버튼을 눌러요. 입력 잠금은 시계를 앞으로 돌려 풀어요.
        private static void Click(TownRig rig, string label)
        {
            var popup = rig.Get<WorkCardPopup>("_workCard");
            popup.Clock = () => s_now += 10f;
            rig.Set("_locked", false);
            popup.GetComponentsInChildren<ClayButton>()
                .First(b => b.GetComponentInChildren<TMP_Text>().text == label)
                .GetComponentInChildren<Button>().onClick.Invoke();
        }

        // 앱(형식 번호 1)보다 한 칸 새로운 세이브(형식 번호 2)를 가진 저장소예요.
        private static MemorySaveStore NewerThanApp()
        {
            var files = new MemorySaveStore();
            var newer = new SaveSystem(files, new TestSaveSerializer(), SaveKeys.App,
                new SaveMigrator(new Action<SaveData>[] { d => { } }));
            newer.Save(new SaveData());
            return files;
        }

        [Test]
        public void MenuPillOpensTheMenuAndStopsTime()
        {
            using (TownRig rig = TownRig.AtAcademy())
            {
                Assert.That((bool)rig.Call("TimeRuns"), Is.True);
                rig.Set("_locked", false);
                typeof(GradeView).GetMethod("Wire", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(rig.Grade, null); // 편집 모드에서는 버튼을 직접 이어야 해요
                rig.Grade.GetComponentsInChildren<Button>(true).First(b => b.name == GradeView.MenuName)
                    .onClick.Invoke();
                Assert.That(CardTitle(rig), Is.EqualTo("메뉴"));
                Assert.That((bool)rig.Call("PopupOpen"), Is.True);
                Assert.That((bool)rig.Call("TimeRuns"), Is.False, "메뉴가 떠 있으면 시간이 멈춰요");
                Click(rig, "닫기");
                Assert.That(CardTitle(rig), Is.Null);
                Assert.That((bool)rig.Call("PopupOpen"), Is.False);
            }
        }

        // [업적]을 누르면 카드가 닫히고 업적 화면이 덮어요. 떠 있는 동안 시간이 멈추고 [닫기]로 메뉴에 돌아와요 (결정 377, 게시판 36).
        [Test]
        public void MenuAchievementsOpensTheScreenAndStopsTime()
        {
            using (TownRig rig = TownRig.AtAcademy())
            {
                var screen = rig.Get<AchievementView>("_achievements");
                typeof(AchievementView).GetMethod("Wire", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(screen, null); // 편집 모드에서는 버튼을 직접 이어야 해요
                rig.Call("OpenMenu");
                Click(rig, "업적");
                Assert.That(CardTitle(rig), Is.Null, "카드는 닫혀요");
                Assert.That(screen.gameObject.activeSelf, Is.True);
                Assert.That((bool)rig.Call("TimeRuns"), Is.False, "업적 화면이 떠 있으면 시간이 멈춰요");
                rig.Set("_locked", false);
                screen.GetComponentsInChildren<Button>(true).First(b => b.name == AchievementView.CloseName)
                    .onClick.Invoke();
                Assert.That(screen.gameObject.activeSelf, Is.False);
                Assert.That(CardTitle(rig), Is.EqualTo("메뉴"), "연 곳으로 돌아가요");
                Click(rig, "닫기");
                Assert.That((bool)rig.Call("PopupOpen"), Is.False);
            }
        }

        [Test]
        public void MenuShopAndSettingsCardsLinkToEachOther()
        {
            using (TownRig rig = TownRig.AtAcademy())
            {
                rig.Call("OpenMenu");
                Assert.That(Texts(rig), Does.Contain("업적"), "메뉴에 [업적]이 있어요 (결정 377)");
                Click(rig, "상점");
                Assert.That(CardTitle(rig), Is.EqualTo("상점"));
                Click(rig, "옷장 열기");
                Assert.That(CardTitle(rig), Is.Null, "옷장을 열면 카드는 닫혀요");
                Assert.That(rig.Get<ClosetView>("_closetView").gameObject.activeSelf, Is.True);
                rig.Call("OpenSettings");
                Assert.That(CardTitle(rig), Is.EqualTo("설정"));
                Click(rig, "닫기");
                Assert.That(CardTitle(rig), Is.EqualTo("메뉴"), "설정을 닫으면 메뉴예요 (게시판 36)");
                Click(rig, "상점");
                Click(rig, "닫기");
                Assert.That(CardTitle(rig), Is.EqualTo("메뉴"), "상점을 닫아도 메뉴예요");
                Click(rig, "닫기");
                Assert.That(CardTitle(rig), Is.Null);
            }
        }

        // [글자 크기: 크게]는 있던 글자와 뒤에 만드는 글자를 바로 10% 키우고, 다시 누르면 돌아와요 (결정 650).
        [Test]
        public void TextSizeSettingResizesTextAtOnce()
        {
            using (TownRig rig = TownRig.AtAcademy())
            {
                rig.Call("OpenSettings");
                TMP_Text title = rig.Get<WorkCardPopup>("_workCard").GetComponentsInChildren<TMP_Text>()[0];
                float normal = title.fontSize;
                var card = rig.Get<WorkCardPopup>("_workCard").GetComponentInChildren<VerticalLayoutGroup>();
                float gap = card.spacing;
                rig.Call("OnSettingToggled", SettingKey.TextSize);
                Assert.That(title.fontSize, Is.EqualTo(normal * 1.1f).Within(0.01f));
                Assert.That(card.spacing, Is.EqualTo(gap * UiTheme.LargeTextGapScale).Within(0.01f), "사이는 좁혀요");
                Assert.That(NewLine(rig).fontSize, Is.EqualTo(15f * UiTheme.Unit * 1.1f).Within(0.01f));
                rig.Call("OnSettingToggled", SettingKey.TextSize);
                Assert.That(title.fontSize, Is.EqualTo(normal).Within(0.01f));
                Assert.That(card.spacing, Is.EqualTo(gap).Within(0.01f));
                Assert.That(NewLine(rig).fontSize, Is.EqualTo(15f * UiTheme.Unit).Within(0.01f));
            }
        }

        // 화면을 보여 준 뒤 글자 크기를 바꿔도 "경고" 꼬리표 폭이 새 글자에 맞아요 (결정 704).
        [Test]
        public void TextSizeSettingRefitsTheWarnTag()
        {
            using (TownRig rig = TownRig.AtAcademy())
            {
                rig.Session.Gauges.Set(GaugeType.Stamina, 10);
                rig.Call("RefreshTown");
                rig.Call("OnSettingToggled", SettingKey.TextSize);

                TMP_Text tag = rig.Get<GradeView>("_grade").GetComponentsInChildren<TMP_Text>(true)
                    .First(t => t.text == "경고" && t.transform.parent.gameObject.activeSelf);
                Component box = tag.transform.parent;
                float need = tag.preferredWidth + box.GetComponent<LayoutGroup>().padding.horizontal;
                Assert.That(box.GetComponent<LayoutElement>().minWidth, Is.EqualTo(need).Within(1f));
            }
        }

        // 지원 결과 화면은 보여 줄 때마다 글자를 새로 만들어요.
        private static TMP_Text NewLine(TownRig rig)
        {
            var view = rig.Get<ApplyResultView>("_applyResult");
            view.Bind(new ApplyResultScreenData
            {
                Hud = new HudData { Time = "1월", Tier = 1 }, Headline = "결과", Title = "회사",
                Lines = new List<string> { "새 줄" }, PrimaryLabel = "다음", Primary = () => { },
            });
            return view.GetComponentsInChildren<TMP_Text>(true).Last(t => t.text == "새 줄");
        }

        // 옷장을 닫으면 연 곳(메뉴)으로 돌아가요 (게시판 36).
        [Test]
        public void ClosingTheClosetReturnsToTheMenu()
        {
            using (TownRig rig = TownRig.AtAcademy())
            {
                var closet = rig.Get<ClosetView>("_closetView");
                typeof(ClosetView).GetMethod("Wire", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(closet, null);
                rig.Call("OpenMenu");
                Click(rig, "옷장");
                rig.Set("_locked", false);
                closet.GetComponentsInChildren<Button>(true).First(b => b.name == "닫기").onClick.Invoke();
                Assert.That(closet.gameObject.activeSelf, Is.False);
                Assert.That(CardTitle(rig), Is.EqualTo("메뉴"));
            }
        }

        [Test]
        public void SettingsToggleRedrawsTheCardAndCommits()
        {
            using (TownRig rig = TownRig.AtWork(WorkPlay.Begin(), new MemorySaveStore()))
            {
                rig.Call("OpenMenu");
                Click(rig, "설정");
                Click(rig, "소리: 켜짐");
                Assert.That(CardTitle(rig), Is.EqualTo("설정"), "토글 뒤 카드를 다시 그려요");
                Assert.That(Texts(rig), Does.Contain("소리: 꺼짐"));
                Assert.That(rig.Reload().Data.account.settings.sound_on, Is.False, "껐다 켜도 남아요");
            }
        }

        [Test]
        public void ClosetChangeAndPauseCommitTheAccount()
        {
            using (TownRig rig = TownRig.AtAcademy())
            {
                var closet = rig.Get<Closet>("_closet");
                closet.Earn(70);
                rig.Call("OnOutfitChanged");
                Assert.That(rig.Reload().Data.account.closet.coins, Is.EqualTo(70), "옷장을 바꾸면 저장해요");
                closet.Earn(5);
                rig.Call("OnApplicationPause", false);
                Assert.That(rig.Reload().Data.account.closet.coins, Is.EqualTo(70), "돌아올 때는 쓰지 않아요");
                rig.Call("OnApplicationPause", true);
                Assert.That(rig.Reload().Data.account.closet.coins, Is.EqualTo(75), "백그라운드로 가면 저장해요");
            }
        }

        [Test]
        public void StartLoadsTheSavedAccount()
        {
            var files = new MemorySaveStore();
            GameSaveStore first = TownRig.NewSaves(files, true);
            first.Data.account.closet.coins = 450;
            first.Data.account.settings.sound_on = false;
            Assert.That(first.Commit(), Is.True);
            using (TownRig rig = TownRig.Build(files))
            {
                Assert.That(rig.Get<Closet>("_closet").Coins, Is.EqualTo(450));
                Assert.That(rig.Grade.CoinsText, Is.EqualTo("메뉴 · 450코인"));
                Assert.That(rig.Saves.Data.account.settings.sound_on, Is.False, "설정도 불러와요");
            }
        }

        private const string NoticeTitle = "저장 안내";

        // 앱을 켜고 첫 인생을 한 번만 시작해요 (TownRig.AtAcademy는 학원 보기를 찾느라 인생을 여러 번 시작해요).
        private static TownRig FirstLife(MemorySaveStore files = null)
        {
            TownRig rig = TownRig.Build(files);
            var rules = rig.Get<PrototypeRulesData>("_rules");
            rig.Call("BeginLife", rules.allowance_per_slot.Length - 1, "female", TestData.GeneralHigh);
            return rig;
        }

        // 앱을 켜고 첫 인생이 시작될 때 저장 안내 카드가 한 번 떠요 (결정 426).
        [Test]
        public void NewerSaveShowsTheNoticeCardOnceAndNeverCommits()
        {
            MemorySaveStore newer = NewerThanApp();
            string before = newer.Read(SaveSystem.MainFile);
            using (TownRig rig = FirstLife(newer))
            {
                Assert.That(rig.Saves.Status, Is.EqualTo(SaveLoadStatus.NewerVersion));
                Assert.That(CardTitle(rig), Is.EqualTo(NoticeTitle));
                Assert.That(Texts(rig), Does.Contain("저장되지 않아요 · 앱을 업데이트해 주세요"));
                Assert.That((bool)rig.Call("PopupOpen"), Is.True, "카드가 떠 있으면 시간이 멈춰요");
                Assert.That(rig.Grade.StatusText, Does.Not.Contain("저장되지 않아요"), "상태 줄에는 붙이지 않아요");
                Click(rig, "확인");
                Assert.That(CardTitle(rig), Is.Null);
                rig.Call("BeginLife", 0, "female", TestData.GeneralHigh);
                Assert.That(CardTitle(rig), Is.Null, "두 번째 인생에는 다시 뜨지 않아요");
                rig.Get<Closet>("_closet").Earn(40);
                rig.Call("OnOutfitChanged");
                rig.Call("OnApplicationPause", true);
                Assert.That(newer.Read(SaveSystem.MainFile), Is.EqualTo(before), "새 세이브를 덮어쓰지 않아요");
            }
        }

        [Test]
        public void UnreadableSaveShowsTheRestartCardAndNeverWrites()
        {
            var files = new MemorySaveStore();
            Assert.That(TownRig.NewSaves(files, true).Commit(), Is.True);
            string before = files.Read(SaveSystem.MainFile);
            files.ReadFailure = new System.IO.IOException("잠겼어요");
            using (TownRig rig = FirstLife(files))
            {
                Assert.That(rig.Saves.Status, Is.EqualTo(SaveLoadStatus.Unreadable));
                Assert.That(CardTitle(rig), Is.EqualTo(NoticeTitle));
                Assert.That(Texts(rig), Does.Contain("저장되지 않아요 · 다시 켜 주세요"));
                Click(rig, "확인");
                rig.Get<Closet>("_closet").Earn(40);
                rig.Call("OnOutfitChanged");
                files.ReadFailure = null;
                Assert.That(files.Read(SaveSystem.MainFile), Is.EqualTo(before));
            }
        }

        [Test]
        public void CorruptSaveShowsTheNoticeCard()
        {
            var files = new MemorySaveStore();
            files.Write(SaveSystem.MainFile, "깨진 파일");
            using (TownRig rig = FirstLife(files))
            {
                Assert.That(rig.Saves.Status, Is.EqualTo(SaveLoadStatus.Corrupt));
                Assert.That(CardTitle(rig), Is.EqualTo(NoticeTitle));
                Assert.That(Texts(rig), Does.Contain("저장 파일이 깨져서 새로 시작해요"));
                Assert.That(rig.Grade.StatusText, Does.Not.Contain("저장 파일"));
            }
        }

        [Test]
        public void RecoveredSaveShowsTheNoticeCard()
        {
            var files = new MemorySaveStore();
            GameSaveStore first = TownRig.NewSaves(files, true);
            Assert.That(first.Commit(), Is.True);
            Assert.That(first.Commit(), Is.True); // 두 번째 저장이 첫 저장을 save.bak으로 남겨요
            files.Corrupt(SaveSystem.MainFile);
            using (TownRig rig = FirstLife(files))
            {
                Assert.That(rig.Saves.Status, Is.EqualTo(SaveLoadStatus.RecoveredFromBackup));
                Assert.That(CardTitle(rig), Is.EqualTo(NoticeTitle));
                Assert.That(Texts(rig), Does.Contain("저장 파일을 백업에서 불러왔어요"));
            }
        }

        [Test]
        public void NormalSaveShowsNoNoticeCard()
        {
            using (TownRig rig = FirstLife())
            {
                Assert.That(rig.Saves.Status, Is.EqualTo(SaveLoadStatus.FirstRun));
                Assert.That(CardTitle(rig), Is.Null);
            }

            var files = new MemorySaveStore();
            Assert.That(TownRig.NewSaves(files, true).Commit(), Is.True);
            using (TownRig rig = FirstLife(files))
            {
                Assert.That(rig.Saves.Status, Is.EqualTo(SaveLoadStatus.Loaded));
                Assert.That(CardTitle(rig), Is.Null);
            }
        }

        [Test]
        public void UnreadableSaveStillStartsShowsTheNoticeAndNeverWrites()
        {
            var files = new MemorySaveStore();
            Assert.That(TownRig.NewSaves(files, true).Commit(), Is.True);
            string before = files.Read(SaveSystem.MainFile);
            files.ReadFailure = new UnauthorizedAccessException("잠겼어요");
            using (TownRig rig = TownRig.Build(files))
            {
                Assert.That(rig.Get<StartView>("_start").gameObject.activeSelf, Is.True, "시작 화면이 떠요 (결정 425)");
                Assert.That(rig.Saves.Status, Is.EqualTo(SaveLoadStatus.Unreadable));
                rig.Get<Closet>("_closet").Earn(40);
                rig.Call("OnOutfitChanged");
                rig.Call("OnApplicationPause", true);
                files.ReadFailure = null;
                Assert.That(files.Read(SaveSystem.MainFile), Is.EqualTo(before), "읽지 못한 세이브를 덮어쓰지 않아요");
                Assert.That(files.Exists(SaveSystem.MainFile + SaveSystem.BadSuffix), Is.False);
            }
        }

        private const string AbandonLabel = "이 판 포기하기";

        // 판이 진행 중이면 메뉴의 [이 판 포기하기]가 확인 카드를 띄우고, 확인하면 판만 버려요. 코인은 남기고 시작 화면이에요
        // (결정 433).
        [Test]
        public void AbandonLifeDropsTheLifeAndKeepsTheCoins()
        {
            using (TownRig rig = FirstLife())
            {
                Assert.That(rig.Reload().Data.life.in_progress, Is.True, "첫 칸을 시작하며 판을 저장했어요");
                rig.Get<Closet>("_closet").Earn(30);
                rig.Set("_rival", Rival.From(new RivalSaveData { name = "바다", score = 41 }));
                rig.Call("OpenMenu");
                Click(rig, AbandonLabel);
                Assert.That(CardTitle(rig), Is.EqualTo(AbandonLabel), "확인 카드가 먼저 떠요");
                Assert.That(string.Concat(Texts(rig)), Does.Contain("코인과 업적은 남아요"));
                Click(rig, "포기하기");
                GameSaveStore reloaded = rig.Reload();
                Assert.That(reloaded.Data.life.in_progress, Is.False, "판을 버리고 저장했어요");
                Assert.That(reloaded.Data.account.closet.coins, Is.EqualTo(30), "코인은 남아요");
                Assert.That(rig.Get<StartView>("_start").gameObject.activeSelf, Is.True, "시작 화면이에요");
                Assert.That(rig.Get<bool>("_lifeActive"), Is.False);
                Assert.That(rig.Get<Rival>("_rival").Known, Is.False, "라이벌도 비워요");
                Assert.That(CardTitle(rig), Is.Null);
            }
        }

        // 확인 카드에서 [취소]를 누르면 메뉴로 돌아가고 판은 그대로예요 (결정 433).
        [Test]
        public void AbandonCancelGoesBackToTheMenuAndKeepsTheLife()
        {
            using (TownRig rig = FirstLife())
            {
                rig.Call("OpenMenu");
                Click(rig, AbandonLabel);
                Click(rig, "취소");
                Assert.That(CardTitle(rig), Is.EqualTo("메뉴"), "메뉴로 돌아가요");
                Assert.That(rig.Get<bool>("_lifeActive"), Is.True);
                Assert.That(rig.Get<StartView>("_start").gameObject.activeSelf, Is.False, "시작 화면으로 가지 않아요");
                Assert.That(rig.Reload().Data.life.in_progress, Is.True, "판은 그대로예요");
            }
        }

        // [이 판 포기하기]는 판이 진행 중일 때만 보여요 (결정 433).
        [Test]
        public void AbandonShowsOnlyWhileALifeIsActive()
        {
            using (TownRig rig = TownRig.Build())
            {
                rig.Call("OpenMenu");
                Assert.That(CardTitle(rig), Is.EqualTo("메뉴"));
                Assert.That(Texts(rig), Does.Not.Contain(AbandonLabel), "판이 없으면 없어요");
            }

            using (TownRig rig = FirstLife())
            {
                rig.Call("OpenMenu");
                Assert.That(Texts(rig), Does.Contain(AbandonLabel), "판이 진행 중이면 있어요");
            }
        }

        [Test]
        public void EndingCoinsAreSavedWhenTheLifeEnds()
        {
            using (TownRig rig = TownRig.Build(new MemorySaveStore()))
            {
                PrototypeRulesData rules = TestData.Rules();
                var session = new SchoolLifeSession(
                    TestTables.Uniform(0, new GaugeValues()), TestData.Schools(), rules, new FakeRandom());
                session.Start(2, "male", TestData.GeneralHigh);
                session.Gauges.Set(GaugeType.Stamina, 3); // 한 칸에 둘이 0이 되면 조기 종료예요
                session.Gauges.Set(GaugeType.Mental, 2);
                session.Choose(session.BeginSlot().Affordable[0]);
                Assert.That(session.IsEarlyEnded, Is.True);
                rig.Set("_session", session);
                rig.Set("_presenter", new PrototypePresenter(session, rules, TestData.Schools()));
                Assert.That(rig.Reload().Data.account.closet.coins, Is.EqualTo(0), "코인은 아직 저장하지 않았어요");
                rig.Call("ShowFinal");
                int coins = rig.Get<Closet>("_closet").Coins;
                Assert.That(coins, Is.EqualTo(LifeCoins.EndingBonus), "엔딩 코인을 받았어요");
                Assert.That(rig.Reload().Data.account.closet.coins, Is.EqualTo(coins), "엔딩에서 저장해요 (결정 300)");
            }
        }

        [Test]
        public void YearCoinsAreSavedWhenTheYearEnds()
        {
            var files = new MemorySaveStore();
            using (TownRig rig = TownRig.AtWork(WorkPlay.Begin(), files))
            {
                Assert.That(rig.Reload().Data.account.closet.coins, Is.EqualTo(0), "코인은 아직 저장하지 않았어요");
                for (int slot = 0; slot < GameCalendar.SlotsPerYear; slot++)
                {
                    rig.Refill();
                    rig.PassDaysUntil(() => rig.Loop.Slot == null);
                    if (slot < GameCalendar.SlotsPerYear - 1)
                    {
                        rig.WaitForNextSlot();
                    }
                }

                Assert.That(rig.Session.IsYearComplete, Is.True, "한 해가 끝났어요");
                int coins = rig.Get<Closet>("_closet").Coins;
                Assert.That(coins, Is.GreaterThan(0));
                Assert.That(rig.Reload().Data.account.closet.coins, Is.EqualTo(coins), "해마다 코인을 받은 뒤 저장해요");
            }
        }
    }
}
