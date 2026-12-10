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
            Make(memory, new SaveMigrator(new Action<SaveData>[] { d => { }, d => { } })).Load();
            var newer = new SaveSystem(memory, new TestSaveSerializer(), Keys,
                new SaveMigrator(new Action<SaveData>[] { d => { } }));
            newer.Save(new SaveData());
            string before = memory.Read(SaveSystem.MainFile);

            GameSaveStore store = Loaded(memory);
            Assert.That(store.Status, Is.EqualTo(SaveLoadStatus.NewerVersion));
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
    }
}
