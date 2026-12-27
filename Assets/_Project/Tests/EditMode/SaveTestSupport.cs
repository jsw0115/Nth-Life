using System;
using System.Collections.Generic;
using System.IO;
using NthLife.DataModels;
using NthLife.Save;
#if UNITY_5_3_OR_NEWER
using UnityEngine;
#else
using System.Text.Json;
#endif

namespace NthLife.Tests
{
    /// <summary>
    /// 세이브 테스트용 직렬화예요. Unity에서는 JsonUtility(결정 85), 저장소의 .NET 확인용 빌드에서는
    /// System.Text.Json을 써요 (TestData와 같은 방식).
    /// </summary>
    public sealed class TestSaveSerializer : ISaveSerializer
    {
#if !UNITY_5_3_OR_NEWER
        private static readonly JsonSerializerOptions Options = new JsonSerializerOptions { IncludeFields = true };
#endif

        /// <inheritdoc />
        public string ToJson(SaveData data)
        {
#if UNITY_5_3_OR_NEWER
            return JsonUtility.ToJson(data);
#else
            return JsonSerializer.Serialize(data, Options);
#endif
        }

        /// <inheritdoc />
        public SaveData FromJson(string json)
        {
#if UNITY_5_3_OR_NEWER
            return JsonUtility.FromJson<SaveData>(json);
#else
            try
            {
                return JsonSerializer.Deserialize<SaveData>(json, Options);
            }
            catch (JsonException e)
            {
                throw new ArgumentException("JSON을 읽지 못했어요.", e);
            }
#endif
        }
    }

    /// <summary>파일 없이 메모리에 쓰는 저장소예요. 일부러 깨뜨리거나 쓰기를 망가뜨릴 수 있어요.</summary>
    public sealed class MemorySaveStore : ISaveStore
    {
        private readonly Dictionary<string, string> _files = new Dictionary<string, string>();

        /// <summary>쓸 때 내용을 바꿔요 (이름, 내용 → 실제로 쓸 내용). null이면 그대로 써요.</summary>
        public Func<string, string, string> WriteFilter { get; set; }

        /// <summary>읽을 때 던질 예외 (잠김·권한 같은 읽기 실패를 흉내 내요). null이면 평소처럼 읽어요.</summary>
        public Exception ReadFailure { get; set; }

        /// <summary>지울 때 던질 예외. null이면 평소처럼 지워요.</summary>
        public Exception DeleteFailure { get; set; }

        /// <inheritdoc />
        public bool Exists(string name) => _files.ContainsKey(name);

        /// <inheritdoc />
        public string Read(string name)
        {
            if (ReadFailure != null)
            {
                throw ReadFailure;
            }

            return _files.TryGetValue(name, out string text) ? text : throw new FileNotFoundException(name);
        }

        /// <inheritdoc />
        public void Write(string name, string text) => _files[name] = WriteFilter?.Invoke(name, text) ?? text;

        /// <inheritdoc />
        public void Copy(string from, string to) => _files[to] = Read(from);

        /// <inheritdoc />
        public void Move(string from, string to)
        {
            _files[to] = Read(from);
            _files.Remove(from);
        }

        /// <inheritdoc />
        public void Delete(string name)
        {
            if (DeleteFailure != null)
            {
                throw DeleteFailure;
            }

            _files.Remove(name);
        }

        /// <summary>파일 가운데 글자 하나를 바꿔요 (체크섬이 맞지 않게).</summary>
        public void Corrupt(string name)
        {
            char[] chars = Read(name).ToCharArray();
            int index = chars.Length / 2;
            chars[index] = chars[index] == 'A' ? 'B' : 'A';
            _files[name] = new string(chars);
        }
    }
}
