using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using NthLife.DataModels;
using NthLife.Save;

namespace NthLife.Tests
{
    /// <summary>클라우드 백업·충돌 규칙 테스트 (저장 설계 8장, 결정 163·749).</summary>
    public sealed class CloudBackupTests
    {
        private static readonly SaveKeys Keys = SaveKeys.FromSecret(Encoding.UTF8.GetBytes("test-secret"));
        private static readonly TestSaveSerializer Json = new TestSaveSerializer();

        private MemorySaveStore _files;
        private GameSaveStore _saves;
        private FakeCloudBackup _cloud;
        private CloudBackup _backup;
        private string _main;
        private string _bak;

        [SetUp]
        public void SetUp()
        {
            _files = new MemorySaveStore();
            _saves = new GameSaveStore(new SaveSystem(_files, Json, Keys));
            _saves.Load();
            _saves.Data.life.age = 17;
            _saves.Data.header.settled_until = 1_780_000_005_000L;
            _saves.Commit();
            _saves.Commit(); // save.json과 save.bak이 둘 다 있게
            _main = _files.Read(SaveSystem.MainFile);
            _bak = _files.Read(SaveSystem.BackupFile);
            _cloud = new FakeCloudBackup();
            _backup = Make(_saves);
        }

        [Test]
        public void NoBackupAllowsUpload()
        {
            Assert.That(Check().Status, Is.EqualTo(CloudCheckStatus.NoBackup));
            Assert.That(Upload(), Is.True);
            Assert.That(_cloud.Copy.Json, Is.EqualTo(Json.ToJson(_saves.Data)), "세이브 전체를 암호화 전 JSON으로 올려요");
            AssertDeviceUntouched();
        }

        [Test]
        public void UploadedBackupIsSameAfterRestart()
        {
            Check();
            Upload();
            _backup = Make(_saves);
            Assert.That(Check().Status, Is.EqualTo(CloudCheckStatus.Same));
            Assert.That(Upload(), Is.True);
            AssertDeviceUntouched();
        }

        [Test]
        public void UploadBeforeCheckIsRefused()
        {
            Assert.That(Upload(), Is.False);
            Assert.That(_cloud.Copy, Is.Null);
        }

        // 저장 횟수가 더 크거나 작거나 같아도 내용이 다르면 고르지 않고 이용자에게 넘겨요.
        [TestCase(5)]
        [TestCase(-1)]
        [TestCase(0)]
        public void DifferentBackupIsLeftToTheUser(int countGap)
        {
            SaveData other = Copy(_saves.Data);
            other.life.age = 40;
            other.header.saved_count += countGap;
            other.header.settled_until += 60_000;
            PutInCloud(other, 1_790_000_000_000L);
            CloudCopy before = _cloud.Copy;

            CloudCheck check = Check();
            Assert.That(check.Status, Is.EqualTo(CloudCheckStatus.Different));
            Assert.That(check.DeviceSavedCount, Is.EqualTo(2));
            Assert.That(check.DeviceSavedAt, Is.EqualTo(1_780_000_005_000L));
            Assert.That(check.CloudSavedCount, Is.EqualTo(2 + countGap));
            Assert.That(check.CloudSavedAt, Is.EqualTo(1_780_000_065_000L));
            Assert.That(check.CloudStoredAt, Is.EqualTo(1_790_000_000_000L));
            Assert.That(check.CloudData.life.age, Is.EqualTo(40));
            Assert.That(_saves.Data.life.age, Is.EqualTo(17));
            Assert.That(Upload(), Is.False, "고르기 전에는 백업을 덮어쓰지 않아요");
            Assert.That(_cloud.Copy, Is.SameAs(before));
            AssertDeviceUntouched();
        }

        [Test]
        public void UploadIsAllowedOnceTheUserChose()
        {
            SaveData other = Copy(_saves.Data);
            other.life.age = 40;
            PutInCloud(other);
            Check();
            _backup.Chose();
            Assert.That(Upload(), Is.True);
            Assert.That(_cloud.Copy.Json, Is.EqualTo(Json.ToJson(_saves.Data)));
        }

        [Test]
        public void NewDeviceWithABackupIsNotRestoredByItself()
        {
            PutInCloud(_saves.Data);
            var saves = new GameSaveStore(new SaveSystem(new MemorySaveStore(), Json, Keys));
            saves.Load();
            _backup = Make(saves);
            Assert.That(Check().Status, Is.EqualTo(CloudCheckStatus.Different));
            Assert.That(saves.Data.life.age, Is.EqualTo(0));
            Assert.That(Upload(), Is.False);
        }

        [TestCase("{not json", true)]
        [TestCase("", true)]
        [TestCase("{\"header\":{\"save_version\":0}}", true)]
        [TestCase("{\"header\":{\"save_version\":1}}", false)]
        public void BrokenBackupIsReported(string json, bool goodChecksum)
        {
            string checksum = goodChecksum ? Sum(json) : Sum("x");
            _cloud.Copy = new CloudCopy(json, checksum, 1L);
            CloudCheck check = Check();
            Assert.That(check.Status, Is.EqualTo(CloudCheckStatus.Broken));
            Assert.That(check.CloudData, Is.Null);
            AssertDeviceUntouched();
            Assert.That(Upload(), Is.False, "깨진 백업도 고르기 전에는 덮어쓰지 않아요");
            _backup.Chose();
            Assert.That(Upload(), Is.True);
        }

        // 비교한 뒤에 계정을 잇거나 다른 기기가 올려서 서버 백업이 바뀌면 덮어쓰지 않아요.
        [TestCase(false)]
        [TestCase(true)]
        public void BackupChangedAfterTheCheckIsNotOverwritten(bool hadBackup)
        {
            if (hadBackup)
            {
                PutInCloud(_saves.Data);
            }

            Check();
            SaveData other = Copy(_saves.Data);
            other.life.age = 40;
            PutInCloud(other);
            CloudCopy before = _cloud.Copy;
            Assert.That(Upload(), Is.False);
            Assert.That(Upload(), Is.False, "다시 비교하기 전에는 올리지 않아요");
            Assert.That(_cloud.Copy, Is.SameAs(before));
        }

        [Test]
        public void UploadsKeepWorkingAsTheDeviceMovesOn()
        {
            Check();
            Assert.That(Upload(), Is.True);
            _saves.Data.life.age = 18;
            Assert.That(Upload(), Is.True);
            Assert.That(_cloud.Copy.Json, Is.EqualTo(Json.ToJson(_saves.Data)));
        }

        [Test]
        public void DownloadFailureBlocksUpload()
        {
            PutInCloud(_saves.Data);
            CloudCopy before = _cloud.Copy;
            _cloud.Fails = true;
            Assert.That(Check().Status, Is.EqualTo(CloudCheckStatus.Failed));
            _backup.Chose(); // 고를 것이 없으면 아무 일도 없어요
            _cloud.Fails = false;
            Assert.That(Upload(), Is.False, "백업이 있는지 모르면 덮어쓰지 않아요");
            Assert.That(_cloud.Copy, Is.SameAs(before));
            AssertDeviceUntouched();
        }

        [Test]
        public void UploadFailureKeepsTheDeviceSave()
        {
            Check();
            _cloud.UploadFails = true;
            Assert.That(Upload(), Is.False);
            Assert.That(_cloud.Copy, Is.Null);
            AssertDeviceUntouched();
            _cloud.UploadFails = false;
            Assert.That(Upload(), Is.True, "다음 때에 다시 올려요");
        }

        [Test]
        public void NewerBackupIsNotOverwritten()
        {
            SaveData newer = Copy(_saves.Data);
            newer.header.save_version = 2;
            PutInCloud(newer);
            CloudCopy before = _cloud.Copy;
            Assert.That(Check().Status, Is.EqualTo(CloudCheckStatus.NewerVersion));
            _backup.Chose();
            Assert.That(Upload(), Is.False);
            Assert.That(_cloud.Copy, Is.SameAs(before));
            AssertDeviceUntouched(); // 기기 저장은 잠기지 않아요
        }

        [Test]
        public void OlderBackupIsMigratedBeforeComparing()
        {
            SaveData old = Copy(_saves.Data);
            old.life.age = 7;
            PutInCloud(old);
            _saves.Data.header.save_version = 2;
            _backup = new CloudBackup(_cloud, _saves, Json, Keys, new SaveMigrator(
                new System.Action<SaveData>[] { d => d.life.age += 10 }));
            Assert.That(Check().Status, Is.EqualTo(CloudCheckStatus.Same));
        }

        [Test]
        public void UnwritableDeviceSaveIsNeitherComparedNorUploaded()
        {
            PutInCloud(_saves.Data);
            CloudCopy before = _cloud.Copy;
            _backup = Make(GameSaveStore.Unavailable());
            Assert.That(Check().Status, Is.EqualTo(CloudCheckStatus.Failed), "빈 자리 세이브를 기기 세이브로 보여 주지 않아요");
            Assert.That(Upload(), Is.False);
            _cloud.Copy = null;
            Check();
            Assert.That(Upload(), Is.False);
        }

        [Test]
        public void ComparesTheDeviceSaveAtTheTimeTheDownloadArrives()
        {
            PutInCloud(_saves.Data);
            _cloud.Delayed = true;
            CloudCheck check = null;
            _backup.Check(c => check = c);
            Assert.That(check, Is.Null);
            _saves.Data.life.age = 18;
            _cloud.Arrive();
            Assert.That(check.Status, Is.EqualTo(CloudCheckStatus.Different));
        }

        // 올리기의 받기가 오기 전에 비교가 먼저 끝나 "다름"이면, 늦게 온 올리기는 덮어쓰지 않아요.
        [Test]
        public void LateUploadDoesNotSkipTheUsersChoice()
        {
            Check();
            SaveData other = Copy(_saves.Data);
            other.life.age = 40;
            PutInCloud(other, 1_790_000_000_000L);
            CloudCopy theirs = _cloud.Copy;
            bool? uploaded = null;
            _cloud.Delayed = true;
            _backup.Upload(ok => uploaded = ok);
            _cloud.Delayed = false;
            Assert.That(Check().Status, Is.EqualTo(CloudCheckStatus.Different));

            _cloud.Arrive();

            Assert.That(uploaded, Is.False);
            Assert.That(_cloud.Copy, Is.SameAs(theirs));
        }

        // 올리는 중에 또 부르면(다음 해로 직후의 결제) 뒤의 것만 거절하고, 그 뒤의 올리기는 막히지 않아요.
        [Test]
        public void OverlappingUploadDoesNotBlockLaterOnes()
        {
            Check();
            bool? first = null;
            bool? second = null;
            _cloud.Delayed = true;
            _backup.Upload(ok => first = ok);
            _backup.Upload(ok => second = ok);
            _cloud.Delayed = false;
            Assert.That(second, Is.False);

            _cloud.Arrive();

            Assert.That(first, Is.True);
            Assert.That(Upload(), Is.True);
        }

        [Test]
        public void FakeIsCompiledOnlyInTheEditor()
        {
            string[] lines = File.ReadAllLines("Assets/_Project/Scripts/Save/FakeCloudBackup.cs")
                .Where(line => line.Trim().Length > 0).ToArray();
            Assert.That((lines.First(), lines.Last()), Is.EqualTo(("#if UNITY_EDITOR", "#endif")));
            Assert.That(lines.Count(line => line.TrimStart().StartsWith("#")), Is.EqualTo(2), "다른 갈래가 없어요");
        }

        private CloudBackup Make(GameSaveStore saves) => new CloudBackup(_cloud, saves, Json, Keys);

        private static SaveData Copy(SaveData data) => Json.FromJson(Json.ToJson(data));

        private static string Sum(string json) => SaveChecksum.Compute(Keys.MacKey, json);

        private void PutInCloud(SaveData data, long storedAt = 1L)
        {
            string json = Json.ToJson(data);
            _cloud.Copy = new CloudCopy(json, Sum(json), storedAt);
        }

        private CloudCheck Check()
        {
            CloudCheck result = null;
            _backup.Check(check => result = check);
            return result;
        }

        private bool Upload()
        {
            bool? result = null;
            _backup.Upload(ok => result = ok);
            return result.Value;
        }

        private void AssertDeviceUntouched()
        {
            Assert.That(_files.Read(SaveSystem.MainFile), Is.EqualTo(_main));
            Assert.That(_files.Read(SaveSystem.BackupFile), Is.EqualTo(_bak));
            Assert.That(_files.Exists(SaveSystem.MainFile + SaveSystem.BadSuffix), Is.False);
            Assert.That(_saves.Commit(), Is.True);
        }
    }
}
