using System;
using System.IO;
using System.Text;
using NUnit.Framework;
using NthLife.DataModels;
using NthLife.Save;

namespace NthLife.Tests
{
    /// <summary>
    /// 로드맵 2단계 테스트 (기술 설계 2단계 7장): 저장·읽기, 체크섬, 백업, 마이그레이션.
    /// </summary>
    public sealed class SaveTests
    {
        private static readonly SaveKeys Keys = SaveKeys.FromSecret(Encoding.UTF8.GetBytes("test-secret"));

        private static SaveSystem Make(ISaveStore store, SaveMigrator migrator = null, SaveKeys keys = null) =>
            new SaveSystem(store, new TestSaveSerializer(), keys ?? Keys, migrator);

        private static SaveMigrator Steps(params Action<SaveData>[] steps) => new SaveMigrator(steps);

        private static SaveData Sample()
        {
            var data = new SaveData();
            data.header.app_version = "0.2.0";
            data.header.last_server_time = 1_780_000_000_123L;
            data.header.settled_until = 1_780_000_005_000L;
            data.header.offline_pending = true;
            data.life.age = 17;
            data.life.year_progress_ms = 42_000;
            data.life.survival.stamina = 70;
            data.life.wallet.money_earned = 9_000_000_000L;
            data.life.career.performance = 123;
            data.account.settings.sound_on = false;
            return data;
        }

        private static MemorySaveStore TwoSaves(SaveData data)
        {
            var store = new MemorySaveStore();
            SaveSystem system = Make(store);
            system.Save(data);
            data.life.age = 18;
            system.Save(data);
            return store;
        }

        [Test]
        public void NoFilesIsFirstRun()
        {
            var store = new MemorySaveStore();
            SaveLoadResult result = Make(store).Load();
            Assert.That(result.Status, Is.EqualTo(SaveLoadStatus.FirstRun));
            Assert.That(result.Data.header.save_version, Is.EqualTo(1));
            Assert.That(store.Exists(SaveSystem.MainFile), Is.False);
        }

        [Test]
        public void SaveThenLoadKeepsEveryField()
        {
            var store = new MemorySaveStore();
            SaveData saved = Sample();
            Make(store).Save(saved);
            SaveLoadResult result = Make(store).Load();
            Assert.That(result.Status, Is.EqualTo(SaveLoadStatus.Loaded));
            var serializer = new TestSaveSerializer();
            Assert.That(serializer.ToJson(result.Data), Is.EqualTo(serializer.ToJson(saved)));
            Assert.That(result.Data.life.wallet.money_earned, Is.EqualTo(9_000_000_000L));
            Assert.That(result.Data.header.saved_count, Is.EqualTo(1));
        }

        [Test]
        public void SavedFileIsEncrypted()
        {
            var store = new MemorySaveStore();
            Make(store).Save(Sample());
            string text = store.Read(SaveSystem.MainFile);
            Assert.That(text, Does.StartWith("NL1:"));
            Assert.That(text, Does.Not.Contain("money_earned"));
            Assert.That(text, Does.Not.Contain("9000000000"));
        }

        [Test]
        public void BrokenMainFallsBackToBackupAndKeepsBadFile()
        {
            MemorySaveStore store = TwoSaves(Sample());
            store.Corrupt(SaveSystem.MainFile);
            SaveLoadResult result = Make(store).Load();
            Assert.That(result.Status, Is.EqualTo(SaveLoadStatus.RecoveredFromBackup));
            Assert.That(result.Data.life.age, Is.EqualTo(17));
            Assert.That(result.Data.header.saved_count, Is.EqualTo(1));
            Assert.That(store.Exists(SaveSystem.MainFile + SaveSystem.BadSuffix), Is.True);
            Assert.That(store.Exists(SaveSystem.MainFile), Is.False);
        }

        [Test]
        public void BothBrokenStartsNewAndKeepsBadFiles()
        {
            MemorySaveStore store = TwoSaves(Sample());
            store.Corrupt(SaveSystem.MainFile);
            store.Corrupt(SaveSystem.BackupFile);
            SaveLoadResult result = Make(store).Load();
            Assert.That(result.Status, Is.EqualTo(SaveLoadStatus.Corrupt));
            Assert.That(result.Data.life.age, Is.EqualTo(0));
            Assert.That(store.Exists(SaveSystem.MainFile + SaveSystem.BadSuffix), Is.True);
            Assert.That(store.Exists(SaveSystem.BackupFile + SaveSystem.BadSuffix), Is.True);
        }

        [Test]
        public void WrongKeyIsTreatedAsBroken()
        {
            var store = new MemorySaveStore();
            Make(store).Save(Sample());
            SaveKeys other = SaveKeys.FromSecret(Encoding.UTF8.GetBytes("other-secret"));
            Assert.That(Make(store, null, other).Load().Status, Is.EqualTo(SaveLoadStatus.Corrupt));
        }

        [TestCase(typeof(IOException))]
        [TestCase(typeof(UnauthorizedAccessException))]
        public void ReadFailureIsUnreadableNotCorrupt(Type failure)
        {
            var store = new MemorySaveStore();
            SaveSystem system = Make(store);
            system.Save(Sample());
            system.Save(Sample());
            string main = store.Read(SaveSystem.MainFile);
            string backup = store.Read(SaveSystem.BackupFile);

            store.ReadFailure = (Exception)Activator.CreateInstance(failure);
            SaveSystem reopened = Make(store);
            SaveLoadResult result = reopened.Load();
            Assert.That(result.Status, Is.EqualTo(SaveLoadStatus.Unreadable), "읽지 못한 것은 깨진 것이 아니에요 (결정 425)");
            Assert.That(result.Data, Is.Not.Null);
            Assert.Throws<InvalidOperationException>(() => reopened.Save(Sample()), "덮어쓰지 않아요");

            store.ReadFailure = null;
            Assert.That(store.Read(SaveSystem.MainFile), Is.EqualTo(main));
            Assert.That(store.Read(SaveSystem.BackupFile), Is.EqualTo(backup));
            Assert.That(store.Exists(SaveSystem.MainFile + SaveSystem.BadSuffix), Is.False);
            Assert.That(store.Exists(SaveSystem.BackupFile + SaveSystem.BadSuffix), Is.False);
            Assert.That(Make(store).Load().Status, Is.EqualTo(SaveLoadStatus.Loaded), "다음에 켜면 다시 읽어요");
        }

        [Test]
        public void FailedWriteKeepsThePreviousSave()
        {
            var store = new MemorySaveStore();
            SaveSystem system = Make(store);
            SaveData data = Sample();
            system.Save(data);
            store.WriteFilter = (name, text) => name == SaveSystem.TempFile ? text.Substring(0, text.Length - 8) : null;
            Assert.Throws<IOException>(() => system.Save(data));
            Assert.That(store.Exists(SaveSystem.TempFile), Is.False);
            store.WriteFilter = null;
            SaveLoadResult result = Make(store).Load();
            Assert.That(result.Status, Is.EqualTo(SaveLoadStatus.Loaded));
            Assert.That(result.Data.header.saved_count, Is.EqualTo(1));
        }

        [Test]
        public void LeftoverTempFileIsIgnored()
        {
            var store = new MemorySaveStore();
            store.Write(SaveSystem.TempFile, "garbage");
            Assert.That(Make(store).Load().Status, Is.EqualTo(SaveLoadStatus.FirstRun));
            Make(store).Save(Sample());
            Assert.That(Make(store).Load().Status, Is.EqualTo(SaveLoadStatus.Loaded));
        }

        [Test]
        public void MigrationRunsOneStepAtATimeInOrder()
        {
            var store = new MemorySaveStore();
            Make(store).Save(Sample());
            SaveMigrator migrator = Steps(d => d.life.age += 10, d => d.life.age *= 2);
            SaveLoadResult result = Make(store, migrator).Load();
            Assert.That(result.Status, Is.EqualTo(SaveLoadStatus.Loaded));
            Assert.That(result.Data.header.save_version, Is.EqualTo(3));
            Assert.That(result.Data.life.age, Is.EqualTo((17 + 10) * 2));
            Make(store, migrator).Save(result.Data);
            Assert.That(Make(store, migrator).Load().Data.header.save_version, Is.EqualTo(3));
        }

        [Test]
        public void NewerSaveIsNotOverwritten()
        {
            var store = new MemorySaveStore();
            Make(store, Steps(d => { }, d => { })).Save(Sample());
            string before = store.Read(SaveSystem.MainFile);
            SaveSystem older = Make(store);
            SaveLoadResult result = older.Load();
            Assert.That(result.Status, Is.EqualTo(SaveLoadStatus.NewerVersion));
            Assert.That(result.Data, Is.Null);
            Assert.Throws<InvalidOperationException>(() => older.Save(Sample()));
            Assert.That(store.Read(SaveSystem.MainFile), Is.EqualTo(before));
        }

        [Test]
        public void MissingJsonKeysUseDefaults()
        {
            SaveData data = new TestSaveSerializer().FromJson("{\"header\":{\"save_version\":1}}");
            Assert.That(data.account.settings.sound_on, Is.True);
            Assert.That(data.life.survival.stamina, Is.EqualTo(0));
        }

        [Test]
        public void RealFilesRoundTripWithBackup()
        {
            string folder = Path.Combine(Path.GetTempPath(), "nthlife-save-test-" + Guid.NewGuid());
            try
            {
                SaveSystem system = Make(new FileSaveStore(folder));
                SaveData data = Sample();
                system.Save(data);
                system.Save(data);
                Assert.That(Make(new FileSaveStore(folder)).Load().Data.header.saved_count, Is.EqualTo(2));
                Assert.That(File.Exists(Path.Combine(folder, SaveSystem.BackupFile)), Is.True);
                Assert.That(File.Exists(Path.Combine(folder, SaveSystem.TempFile)), Is.False);
            }
            finally
            {
                Directory.Delete(folder, true);
            }
        }

        [Test]
        public void AppKeyRoundTrips()
        {
            var store = new MemorySaveStore();
            Make(store, null, SaveKeys.App).Save(Sample());
            Assert.That(Make(store, null, SaveKeys.App).Load().Status, Is.EqualTo(SaveLoadStatus.Loaded));
            Assert.That(Make(store).Load().Status, Is.EqualTo(SaveLoadStatus.Corrupt));
        }

        [Test]
        public void ChecksumRejectsChangedOrMissingValues()
        {
            byte[] key = Keys.MacKey;
            string sum = SaveChecksum.Compute(key, "abc");
            Assert.That(SaveChecksum.Verify(key, "abc", sum), Is.True);
            Assert.That(SaveChecksum.Verify(key, "abd", sum), Is.False);
            Assert.That(SaveChecksum.Verify(key, "abc", null), Is.False);
            Assert.That(SaveChecksum.Verify(key, "abc", "x"), Is.False);
        }

        [Test]
        public void CipherRoundTripsAndUsesNewIvEachTime()
        {
            var cipher = new AesSaveCipher(Keys.EncryptionKey);
            byte[] plain = Encoding.UTF8.GetBytes("안녕 N회차");
            byte[] first = cipher.Encrypt(plain);
            Assert.That(cipher.Decrypt(first), Is.EqualTo(plain));
            Assert.That(cipher.Encrypt(plain), Is.Not.EqualTo(first));
        }
    }
}
