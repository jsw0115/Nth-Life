using System;
using System.IO;
using System.Text;
using NUnit.Framework;
using NthLife.DataModels;
using NthLife.Save;

namespace NthLife.Tests
{
    /// <summary>
    /// 계정 저장 연결 테스트 (결정 299): 껐다 켜도 코인·옷·설정이 남고, 앱보다 새로운 세이브는 덮어쓰지 않아요.
    /// </summary>
    public sealed class GameSaveStoreTests
    {
        private static readonly SaveKeys Keys = SaveKeys.FromSecret(Encoding.UTF8.GetBytes("test-secret"));

        private static GameSaveStore Make(ISaveStore store, SaveMigrator migrator = null) =>
            new GameSaveStore(new SaveSystem(store, new TestSaveSerializer(), Keys, migrator));

        private static GameSaveStore Loaded(ISaveStore store)
        {
            GameSaveStore result = Make(store);
            result.Load();
            return result;
        }

        [Test]
        public void LoadFirstRunEmpty()
        {
            GameSaveStore store = Make(new MemorySaveStore());
            Assert.That(store.Data, Is.Null);
            store.Load();
            Assert.That(store.Status, Is.EqualTo(SaveLoadStatus.FirstRun));
            Assert.That(store.Data.account.closet.coins, Is.EqualTo(0));
            Assert.That(store.CanWrite, Is.True);
        }

        // 계정 삭제 (결정 222): 백업과 깨진 파일까지 모두 지우고 빈 세이브로 시작해요.
        [Test]
        public void EraseDeletesEveryFileAndStartsEmpty()
        {
            var memory = new MemorySaveStore();
            GameSaveStore store = Loaded(memory);
            store.Data.account.rebirth_stones = 9;
            store.Data.account.ad_removed = true;
            store.Data.life.in_progress = true;
            store.Commit();
            store.Commit();
            memory.Write(SaveSystem.TempFile, "x");
            memory.Write(SaveSystem.MainFile + SaveSystem.BadSuffix, "x");
            memory.Write(SaveSystem.BackupFile + SaveSystem.BadSuffix, "x");

            Assert.That(store.Erase(), Is.True);

            foreach (string name in new[] { SaveSystem.MainFile, SaveSystem.BackupFile, SaveSystem.TempFile,
                SaveSystem.MainFile + SaveSystem.BadSuffix, SaveSystem.BackupFile + SaveSystem.BadSuffix })
            {
                Assert.That(memory.Exists(name), Is.False, name);
            }

            Assert.That((store.Status, store.CanWrite), Is.EqualTo((SaveLoadStatus.FirstRun, true)));
            Assert.That((store.Data.account.rebirth_stones, store.Data.account.ad_removed, store.Data.life.in_progress),
                Is.EqualTo((0, false, false)));
            Assert.That(store.Commit(), Is.True, "지운 뒤에도 새로 저장할 수 있어요");
        }

        [Test] // 지우다 실패하면 지금 세이브는 그대로예요: save.json을 맨 끝에 지워요
        public void EraseFailureKeepsTheSave()
        {
            var memory = new MemorySaveStore();
            GameSaveStore store = Loaded(memory);
            store.Data.account.rebirth_stones = 9;
            store.Commit();
            memory.DeleteFailure = new IOException("잠김");
            Assert.That(store.Erase(), Is.False);
            Assert.That(store.Data.account.rebirth_stones, Is.EqualTo(9));
            Assert.That(Loaded(memory).Data.account.rebirth_stones, Is.EqualTo(9));
        }

        [Test]
        public void EraseWithoutAStoreDoesNothing()
        {
            Assert.That(GameSaveStore.Unavailable().Erase(), Is.False);
        }

        [Test] // 광고 횟수와 광고 제거도 껐다 켜도 남아요 (결정 735)
        public void CommitKeepsAdFields()
        {
            var memory = new MemorySaveStore();
            GameSaveStore first = Loaded(memory);
            first.Data.account.ads_today.date = "2026-12-27";
            first.Data.account.ads_today.count = 3;
            first.Data.account.ad_removed = true;
            first.Data.account.buyer_checked = true;
            first.Commit();
            AccountData again = Loaded(memory).Data.account;
            Assert.That((again.ads_today.date, again.ads_today.count, again.ad_removed, again.buyer_checked),
                Is.EqualTo(("2026-12-27", 3, true, true)));
        }

        [Test]
        public void CommitThenLoadKeepsAccount()
        {
            var memory = new MemorySaveStore();
            GameSaveStore first = Loaded(memory);
            AccountData account = first.Data.account;
            account.closet.coins = 30;
            account.closet.owned.Add("x");
            account.closet.equipped = "x";
            account.settings.sound_on = false;
            account.settings.missed_overtime_accept = true;
            Assert.That(first.Commit(), Is.True);

            GameSaveStore second = Loaded(memory);
            Assert.That(second.Status, Is.EqualTo(SaveLoadStatus.Loaded));
            AccountData loaded = second.Data.account;
            Assert.That(loaded.closet.coins, Is.EqualTo(30));
            Assert.That(loaded.closet.owned, Is.EqualTo(new[] { "x" }));
            Assert.That(loaded.closet.equipped, Is.EqualTo("x"));
            Assert.That(loaded.settings.sound_on, Is.False);
            Assert.That(loaded.settings.missed_overtime_accept, Is.True);
        }

        [Test]
        public void NewerVersionBlocksCommit()
        {
            var memory = new MemorySaveStore();
            var newer = new SaveSystem(memory, new TestSaveSerializer(), Keys,
                new SaveMigrator(new Action<SaveData>[] { d => { } }));
            newer.Save(new SaveData());
            string before = memory.Read(SaveSystem.MainFile);

            GameSaveStore store = Loaded(memory);
            Assert.That(store.Status, Is.EqualTo(SaveLoadStatus.NewerVersion));
            Assert.That(store.Data, Is.Not.Null, "화면이 null을 만나지 않게 빈 세이브를 쥐어요");
            Assert.That(store.CanWrite, Is.False);
            Assert.That(store.Commit(), Is.False);
            Assert.That(memory.Read(SaveSystem.MainFile), Is.EqualTo(before));
        }

        [Test]
        public void CommitIoFailureReturnsFalse()
        {
            var memory = new MemorySaveStore();
            GameSaveStore store = Loaded(memory);
            store.Data.account.closet.coins = 10;
            Assert.That(store.Commit(), Is.True);
            string before = memory.Read(SaveSystem.MainFile);

            memory.WriteFilter = (name, text) => throw new IOException("디스크가 가득 찼어요.");
            store.Data.account.closet.coins = 99;
            Assert.That(store.Commit(), Is.False);
            Assert.That(memory.Read(SaveSystem.MainFile), Is.EqualTo(before));
        }

        [Test]
        public void CommitOtherExceptionReturnsFalseAndKeepsThePreviousSave()
        {
            var memory = new MemorySaveStore();
            GameSaveStore store = Loaded(memory);
            Assert.That(store.Commit(), Is.True);
            string before = memory.Read(SaveSystem.MainFile);

            memory.WriteFilter = (name, text) => throw new UnauthorizedAccessException("쓰기 권한이 없어요.");
            Assert.That(store.Commit(), Is.False, "IO가 아닌 예외도 밖으로 던지지 않아요 (결정 425)");
            Assert.That(memory.Read(SaveSystem.MainFile), Is.EqualTo(before));
        }

        [TestCase(typeof(IOException))]
        [TestCase(typeof(UnauthorizedAccessException))]
        public void UnreadableSaveBlocksCommitAndLeavesFilesAlone(Type failure)
        {
            var memory = new MemorySaveStore();
            Assert.That(Loaded(memory).Commit(), Is.True);
            string before = memory.Read(SaveSystem.MainFile);

            memory.ReadFailure = (Exception)Activator.CreateInstance(failure);
            GameSaveStore store = Loaded(memory);
            Assert.That(store.Status, Is.EqualTo(SaveLoadStatus.Unreadable));
            Assert.That(store.Data, Is.Not.Null);
            Assert.That(store.CanWrite, Is.False);
            Assert.That(store.Commit(), Is.False);

            memory.ReadFailure = null;
            Assert.That(memory.Read(SaveSystem.MainFile), Is.EqualTo(before), "덮어쓰지 않아요");
            Assert.That(memory.Exists(SaveSystem.MainFile + SaveSystem.BadSuffix), Is.False, "치우지 않아요");
            Assert.That(Loaded(memory).Status, Is.EqualTo(SaveLoadStatus.Loaded), "다음에 켜면 다시 읽어요");
        }

        [Test]
        public void UnavailableStoreNeverWrites()
        {
            GameSaveStore store = GameSaveStore.Unavailable();
            Assert.That(store.Status, Is.EqualTo(SaveLoadStatus.Unreadable));
            Assert.That(store.Data, Is.Not.Null);
            Assert.That(store.CanWrite, Is.False);
            Assert.That(store.Commit(), Is.False);
            store.Load();
            Assert.That(store.Status, Is.EqualTo(SaveLoadStatus.Unreadable), "다시 불러와도 쓰지 않아요");
        }
    }
}
