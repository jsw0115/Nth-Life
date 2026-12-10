using System;
using NthLife.DataModels;
using NthLife.Save;
using UnityEngine;

namespace NthLife.UI
{
    /// <summary>
    /// 세이브를 <see cref="JsonUtility"/>로 바꿔요 (결정 85). NthLife.Core는 UnityEngine을 참조하지 않아서
    /// 이 어셈블리에 둬요. JSON에 없는 필드는 기본값이에요 (결정 299).
    /// </summary>
    public sealed class UnitySaveSerializer : ISaveSerializer
    {
        /// <inheritdoc />
        public string ToJson(SaveData data) => JsonUtility.ToJson(data);

        /// <inheritdoc />
        public SaveData FromJson(string json)
        {
            try
            {
                return JsonUtility.FromJson<SaveData>(json);
            }
            catch (ArgumentException)
            {
                return null;
            }
        }
    }
}
