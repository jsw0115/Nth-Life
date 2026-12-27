using System;
using NthLife.DataModels;

namespace NthLife.Save
{
    /// <summary>서버에 둔 백업 한 개예요 (저장 설계 8장).</summary>
    public sealed class CloudCopy
    {
        /// <summary>암호화 전 JSON, 그 체크섬, 서버가 적은 저장 시간을 받아 만들어요.</summary>
        public CloudCopy(string json, string checksum, long storedAtUtcMs)
        {
            Json = json;
            Checksum = checksum;
            StoredAtUtcMs = storedAtUtcMs;
        }

        /// <summary>세이브 전체 (암호화 전 JSON).</summary>
        public string Json { get; }

        /// <summary>JSON의 체크섬.</summary>
        public string Checksum { get; }

        /// <summary>서버가 받은 시간 (UTC 밀리초).</summary>
        public long StoredAtUtcMs { get; }
    }

    /// <summary>
    /// 백업 서버 창구예요. 지금은 에디터·시험의 가짜(<c>FakeCloudBackup</c>)뿐이고, Firebase를 붙일 때 이 창구를 만들어
    /// 넣어요 (결정 749). 결과는 나중에 와도 되고, done은 한 번만 불러요.
    /// </summary>
    public interface ICloudBackup
    {
        /// <summary>
        /// 백업을 올려요(덮어써요). 실패면 false예요. 부르는 쪽은 바로 앞에 서버 백업이 그대로인지 받아서 확인하지만, 그 사이에
        /// 다른 기기가 올릴 수 있어요. Firebase를 붙일 때 트랜잭션이나 조건부 쓰기로 막아요.
        /// </summary>
        void Upload(string json, string checksum, Action<bool> done);

        /// <summary>
        /// 백업을 받아요. 받지 못했으면 (false, null), 서버에 백업이 없으면 (true, null)이에요. 둘을 섞으면 안 돼요:
        /// 받기 실패를 "없음"으로 알리면 다음 올리기가 멀쩡한 백업을 덮어써요.
        /// </summary>
        void Download(Action<bool, CloudCopy> done);
    }

    /// <summary>기기 세이브와 백업을 비교한 결과예요.</summary>
    public enum CloudCheckStatus
    {
        /// <summary>서버에 백업이 없어요.</summary>
        NoBackup,

        /// <summary>내용이 같아요.</summary>
        Same,

        /// <summary>내용이 달라요. 이용자가 골라야 해요 (결정 163).</summary>
        Different,

        /// <summary>백업이 깨져서 읽지 못해요. 덮어쓰려면 이용자가 골라야 해요.</summary>
        Broken,

        /// <summary>앱보다 새로운 백업이에요. 덮어쓰지 않고 앱 업데이트를 안내해야 해요.</summary>
        NewerVersion,

        /// <summary>백업을 받지 못했거나 기기 세이브를 쓸 수 없어서 비교하지 못했어요.</summary>
        Failed
    }

    /// <summary>
    /// 비교 결과예요. 저장 횟수와 시각은 <see cref="CloudCheckStatus.Different"/>일 때만 채워요. 어느 쪽이 새것인지는
    /// 판단하지 않아요.
    /// </summary>
    public sealed class CloudCheck
    {
        internal CloudCheck(CloudCheckStatus status)
        {
            Status = status;
        }

        // 저장 시각은 새 저장 칸 없이 settled_until을 써요 (초안). 기기 시계이고, 판을 담아 저장할 때만 바뀌어요.
        internal CloudCheck(SaveData device, SaveData cloud, long storedAtUtcMs)
            : this(CloudCheckStatus.Different)
        {
            DeviceSavedCount = device.header.saved_count;
            DeviceSavedAt = device.header.settled_until;
            CloudSavedCount = cloud.header.saved_count;
            CloudSavedAt = cloud.header.settled_until;
            CloudStoredAt = storedAtUtcMs;
            CloudData = cloud;
        }

        /// <summary>결과.</summary>
        public CloudCheckStatus Status { get; }

        /// <summary>기기 세이브의 saved_count.</summary>
        public long DeviceSavedCount { get; }

        /// <summary>기기 세이브의 저장 시각 (UTC 밀리초, 초안: settled_until).</summary>
        public long DeviceSavedAt { get; }

        /// <summary>백업의 saved_count.</summary>
        public long CloudSavedCount { get; }

        /// <summary>백업 안의 저장 시각 (UTC 밀리초, 초안: settled_until).</summary>
        public long CloudSavedAt { get; }

        /// <summary>서버가 백업을 받은 시간 (UTC 밀리초).</summary>
        public long CloudStoredAt { get; }

        /// <summary>백업 세이브 (지금 형식). 이용자가 백업을 고르면 이것을 기기에 적용해요.</summary>
        public SaveData CloudData { get; }
    }

    /// <summary>
    /// 백업 올리기와 충돌 규칙이에요 (저장 설계 8장, 결정 163). 기기 저장은 읽기만 해요. 서버 백업은
    /// <see cref="Check"/>로 덮어써도 되는지 안 뒤에만 올려요.
    /// </summary>
    public sealed class CloudBackup
    {
        private readonly ICloudBackup _cloud;
        private readonly GameSaveStore _saves;
        private readonly ISaveSerializer _serializer;
        private readonly byte[] _macKey;
        private readonly SaveMigrator _migrator;
        private bool _mayUpload;
        private bool _choicePending;
        private bool _uploading;
        private string _known; // 마지막으로 비교했거나 올린 서버 백업의 JSON. 없었으면 null이에요.

        /// <summary>백업 창구, 기기 세이브, 직렬화, 키, 마이그레이션을 받아 만들어요.</summary>
        public CloudBackup(ICloudBackup cloud, GameSaveStore saves, ISaveSerializer serializer, SaveKeys keys,
            SaveMigrator migrator = null)
        {
            _cloud = cloud;
            _saves = saves;
            _serializer = serializer;
            _macKey = keys.MacKey;
            _migrator = migrator ?? new SaveMigrator();
        }

        /// <summary>
        /// 백업을 받아 기기 세이브와 비교해요. 결과가 올 때의 기기 세이브를 봐요. 어느 쪽도 바꾸지 않아요.
        /// </summary>
        public void Check(Action<CloudCheck> done)
        {
            _mayUpload = false;
            _choicePending = false;
            _cloud.Download((received, copy) =>
            {
                CloudCheck check = Compare(received, copy);
                _known = copy?.Json;
                _mayUpload = check.Status == CloudCheckStatus.NoBackup || check.Status == CloudCheckStatus.Same;
                // 깨진 백업도 저절로 덮어쓰지 않아요: 키가 달라 깨진 것처럼 보일 수도 있어요 (초안)
                _choicePending = check.Status == CloudCheckStatus.Different || check.Status == CloudCheckStatus.Broken;
                done(check);
            });
        }

        /// <summary>
        /// <see cref="CloudCheckStatus.Different"/>나 <see cref="CloudCheckStatus.Broken"/>에서 이용자가 고른 뒤 불러요.
        /// 백업을 골랐으면 기기에 적용한 다음에 불러요. 이때부터 기기 세이브가 백업을 덮어써요.
        /// </summary>
        public void Chose()
        {
            _mayUpload |= _choicePending;
            _choicePending = false;
        }

        /// <summary>
        /// 지금 기기 세이브를 올려요 ("다음 해로"와 결제 완료 때, 결정 163). <see cref="Check"/>로 덮어써도 된다고 알기
        /// 전이거나 기기 세이브를 쓸 수 없으면 올리지 않고 false예요. 그 뒤에 서버 백업이 바뀌었으면(계정 연결, 다른 기기)
        /// 올리지 않고 false이고, 다시 <see cref="Check"/>해야 해요.
        /// </summary>
        public void Upload(Action<bool> done)
        {
            // shortcut: 올리는 중의 요청은 거절해요. 그 진행은 다음 올리기에 함께 올라가요. 놓치면 안 되면 대기열을 둬요.
            if (_uploading || !_mayUpload || !DeviceReady)
            {
                done(false);
                return;
            }

            _uploading = true;
            _cloud.Download((received, copy) => OnReadBeforeUpload(received, copy, done));
        }

        // 기다리는 사이의 Check가 "다름"이라고 했을 수 있어서, 지금도 올려도 되는지 다시 봐요.
        private void OnReadBeforeUpload(bool received, CloudCopy copy, Action<bool> done)
        {
            if (_mayUpload && received && copy?.Json == _known)
            {
                Send(done);
                return;
            }

            _uploading = false;
            _mayUpload &= !received;
            done(false);
        }

        private void Send(Action<bool> done)
        {
            string json = _serializer.ToJson(_saves.Data);
            _cloud.Upload(json, SaveChecksum.Compute(_macKey, json), ok =>
            {
                _uploading = false;
                _known = ok ? json : _known;
                done(ok);
            });
        }

        // 쓸 수 없는 세이브의 Data는 빈 자리예요 (GameSaveStore.Load).
        private bool DeviceReady => _saves.CanWrite && _saves.Data != null;

        private CloudCheck Compare(bool received, CloudCopy copy)
        {
            if (!received || !DeviceReady)
            {
                return new CloudCheck(CloudCheckStatus.Failed);
            }

            if (copy == null)
            {
                return new CloudCheck(CloudCheckStatus.NoBackup);
            }

            SaveData cloud = Read(copy);
            if (cloud == null)
            {
                return new CloudCheck(CloudCheckStatus.Broken);
            }

            return cloud.header.save_version > _migrator.CurrentVersion
                ? new CloudCheck(CloudCheckStatus.NewerVersion)
                : CompareContent(cloud, copy.StoredAtUtcMs);
        }

        // 백업을 지금 형식으로 바꾼 뒤 내용 전체를 비교해요. saved_count만으로는 두 기기를 구별하지 못해요.
        private CloudCheck CompareContent(SaveData cloud, long storedAtUtcMs)
        {
            _migrator.Migrate(cloud);
            return _serializer.ToJson(cloud) == _serializer.ToJson(_saves.Data)
                ? new CloudCheck(CloudCheckStatus.Same)
                : new CloudCheck(_saves.Data, cloud, storedAtUtcMs);
        }

        // 체크섬이 맞고 읽히는 세이브만 돌려주고, 아니면 null이에요.
        // shortcut: 앱 안 키의 체크섬이에요. 키를 기기 보관소로 옮기면(결정 296) 다른 기기에서 깨짐으로 보이니 그때 바꿔요.
        private SaveData Read(CloudCopy copy)
        {
            if (string.IsNullOrEmpty(copy.Json) || !SaveChecksum.Verify(_macKey, copy.Json, copy.Checksum))
            {
                return null;
            }

            try
            {
                SaveData data = _serializer.FromJson(copy.Json);
                return data?.header?.save_version >= 1 ? data : null;
            }
            catch (ArgumentException)
            {
                return null;
            }
        }
    }
}
