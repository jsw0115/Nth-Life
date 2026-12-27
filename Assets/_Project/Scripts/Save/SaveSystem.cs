using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using NthLife.DataModels;

namespace NthLife.Save
{
    /// <summary>
    /// 세이브를 글자로 바꾸고 되돌려요. NthLife.Core는 UnityEngine을 참조하지 않아서 밖에서 받아요
    /// (Unity는 JsonUtility, 결정 85).
    /// </summary>
    public interface ISaveSerializer
    {
        /// <summary>JSON으로 바꿔요.</summary>
        string ToJson(SaveData data);

        /// <summary>JSON을 읽어요. 읽지 못하면 <see cref="ArgumentException"/>을 던지거나 null을 돌려줘요.</summary>
        SaveData FromJson(string json);
    }

    /// <summary>불러온 결과예요.</summary>
    public enum SaveLoadStatus
    {
        /// <summary>파일이 없어서 새로 시작해요.</summary>
        FirstRun,

        /// <summary>save.json을 읽었어요.</summary>
        Loaded,

        /// <summary>save.json이 깨져서 save.bak을 읽었어요.</summary>
        RecoveredFromBackup,

        /// <summary>둘 다 깨져서 새로 시작해요. 깨진 파일은 .bad로 남아 있어요.</summary>
        Corrupt,

        /// <summary>앱보다 새로운 세이브예요. 덮어쓰지 않고 앱 업데이트를 안내해야 해요.</summary>
        NewerVersion,

        /// <summary>
        /// 파일을 읽는 일 자체가 실패했어요(잠김·권한 등). 깨진 것이 아니라서 파일을 치우지 않고, 이번 실행에서는
        /// 저장하지 않아요. 다음에 켜면 다시 읽어요 (결정 425).
        /// </summary>
        Unreadable
    }

    /// <summary>불러온 결과와 세이브예요. NewerVersion이면 세이브가 null이에요.</summary>
    public sealed class SaveLoadResult
    {
        /// <summary>결과와 세이브를 받아 만들어요.</summary>
        public SaveLoadResult(SaveLoadStatus status, SaveData data)
        {
            Status = status;
            Data = data;
        }

        /// <summary>결과.</summary>
        public SaveLoadStatus Status { get; }

        /// <summary>세이브.</summary>
        public SaveData Data { get; }
    }

    /// <summary>
    /// 세이브를 암호화·체크섬을 붙여 파일 세 개로 읽고 써요 (저장 설계 3·5·7장, 결정 296).
    /// 파일 한 줄은 <c>NL1:암호문(Base64):체크섬(Base64)</c>이고, 체크섬은 앞 두 칸에 대한 HMAC이에요.
    /// </summary>
    public sealed class SaveSystem
    {
        /// <summary>현재 세이브 파일.</summary>
        public const string MainFile = "save.json";

        /// <summary>바로 앞에 성공한 세이브 파일.</summary>
        public const string BackupFile = "save.bak";

        /// <summary>쓰는 중인 임시 파일.</summary>
        public const string TempFile = "save.tmp";

        /// <summary>깨진 파일 이름 끝에 붙여 따로 남겨요.</summary>
        public const string BadSuffix = ".bad";

        private const string Prefix = "NL1";
        private static readonly Encoding Utf8 = new UTF8Encoding(false);

        private readonly ISaveStore _store;
        private readonly ISaveSerializer _serializer;
        private readonly AesSaveCipher _cipher;
        private readonly byte[] _macKey;
        private readonly SaveMigrator _migrator;
        private bool _locked;

        /// <summary>저장소, 직렬화, 키, 마이그레이션을 받아 만들어요.</summary>
        public SaveSystem(ISaveStore store, ISaveSerializer serializer, SaveKeys keys, SaveMigrator migrator = null)
        {
            _store = store;
            _serializer = serializer;
            _cipher = new AesSaveCipher(keys.EncryptionKey);
            _macKey = keys.MacKey;
            _migrator = migrator ?? new SaveMigrator();
        }

        /// <summary>
        /// 세이브를 불러와요. save.json이 깨지면 save.bak, 둘 다 깨지면 새 세이브를 돌려줘요 (저장 설계 7장).
        /// 깨진 파일은 지우지 않고 .bad로 옮겨 둬요. 파일을 읽는 일이 실패하면 깨진 것으로 보지 않고
        /// <see cref="SaveLoadStatus.Unreadable"/>을 돌려줘요 (파일은 그대로, 저장은 막혀요, 결정 425).
        /// </summary>
        public SaveLoadResult Load()
        {
            bool sawBad = false;
            SaveLoadResult result = TryLoad(MainFile, SaveLoadStatus.Loaded, ref sawBad)
                ?? TryLoad(BackupFile, SaveLoadStatus.RecoveredFromBackup, ref sawBad);
            if (result != null)
            {
                return result;
            }

            return new SaveLoadResult(sawBad ? SaveLoadStatus.Corrupt : SaveLoadStatus.FirstRun, NewData());
        }

        /// <summary>
        /// 저장해요 (저장 설계 3장): save.tmp에 쓰고 다시 읽어 확인한 뒤, 지금 save.json을 save.bak으로 두고
        /// save.tmp를 save.json으로 바꿔요. 실패하면 예외를 던지고 앞 세이브는 그대로예요.
        /// </summary>
        public void Save(SaveData data)
        {
            if (_locked)
            {
                throw new InvalidOperationException("앱보다 새로운 세이브가 있어서 덮어쓰지 않아요.");
            }

            data.header.save_version = _migrator.CurrentVersion;
            data.header.saved_count++;
            WriteTemp(Encode(data));
            if (_store.Exists(MainFile) && Decode(ReadOrNull(MainFile)) != null)
            {
                _store.Copy(MainFile, BackupFile);
            }

            _store.Move(TempFile, MainFile);
        }

        /// <summary>
        /// 세이브 파일을 백업과 깨진 파일까지 모두 지워요 (계정 삭제, 결정 222). save.json을 맨 끝에 지워서 도중에 실패하면
        /// 예외를 던지고 지금 세이브는 그대로예요.
        /// </summary>
        public void Erase()
        {
            foreach (string name in new[]
                { TempFile, MainFile + BadSuffix, BackupFile + BadSuffix, BackupFile, MainFile })
            {
                _store.Delete(name);
            }
        }

        private void WriteTemp(string text)
        {
            _store.Write(TempFile, text);
            if (Decode(ReadOrNull(TempFile)) == null)
            {
                _store.Delete(TempFile);
                throw new IOException("저장한 파일을 다시 읽을 수 없어요.");
            }
        }

        private SaveLoadResult TryLoad(string name, SaveLoadStatus status, ref bool sawBad)
        {
            if (!TryReadText(name, out string text, out bool missing))
            {
                return Block(SaveLoadStatus.Unreadable, NewData()); // 읽지 못한 세이브 위에 쓰지 않아요 (결정 425)
            }

            if (missing)
            {
                return null;
            }

            SaveData data = Decode(text);
            if (data == null || data.header.save_version < 1)
            {
                Quarantine(name);
                sawBad = true;
                return null;
            }

            return Accept(data, status);
        }

        // 앱보다 새로운 세이브면 막고, 아니면 마이그레이션해서 돌려줘요.
        private SaveLoadResult Accept(SaveData data, SaveLoadStatus status)
        {
            if (data.header.save_version > _migrator.CurrentVersion)
            {
                return Block(SaveLoadStatus.NewerVersion, null);
            }

            _migrator.Migrate(data);
            return new SaveLoadResult(status, data);
        }

        // 이 세이브 위에는 더 쓰지 않도록 잠그고 결과를 돌려줘요 (새 버전·읽기 실패).
        private SaveLoadResult Block(SaveLoadStatus status, SaveData data)
        {
            _locked = true;
            return new SaveLoadResult(status, data);
        }

        // 파일 내용을 읽어요. 읽는 일이 어떤 예외로든 실패하면 false예요 (결정 425). 파일이 없으면 true이고 missing이 true예요.
        private bool TryReadText(string name, out string text, out bool missing)
        {
            text = null;
            missing = false;
            try
            {
                missing = !_store.Exists(name);
                text = missing ? null : _store.Read(name);
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        // 깨진 파일을 .bad로 치워요. 치우지 못해도 그냥 넘어가요 (다음 저장이 덮어써요).
        private void Quarantine(string name)
        {
            try
            {
                _store.Move(name, name + BadSuffix);
            }
            catch (Exception)
            {
                // 최선만 다해요. 앱이 멈추지 않는 것이 먼저예요 (결정 425)
            }
        }

        private SaveData NewData()
        {
            var data = new SaveData();
            data.header.save_version = _migrator.CurrentVersion;
            return data;
        }

        private string Encode(SaveData data)
        {
            byte[] plain = Utf8.GetBytes(_serializer.ToJson(data));
            string body = Prefix + ":" + Convert.ToBase64String(_cipher.Encrypt(plain));
            return body + ":" + SaveChecksum.Compute(_macKey, body);
        }

        private SaveData Decode(string text)
        {
            string[] parts = text?.Split(':');
            if (parts == null || parts.Length != 3 || parts[0] != Prefix)
            {
                return null;
            }

            return SaveChecksum.Verify(_macKey, parts[0] + ":" + parts[1], parts[2]) ? Open(parts[1]) : null;
        }

        private SaveData Open(string base64)
        {
            try
            {
                byte[] plain = _cipher.Decrypt(Convert.FromBase64String(base64));
                return _serializer.FromJson(Utf8.GetString(plain));
            }
            catch (Exception e) when (e is FormatException || e is CryptographicException || e is ArgumentException)
            {
                return null;
            }
        }

        private string ReadOrNull(string name)
        {
            try
            {
                return _store.Read(name);
            }
            catch (IOException)
            {
                return null;
            }
        }
    }
}
