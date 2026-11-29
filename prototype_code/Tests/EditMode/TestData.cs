using System;
using System.IO;
using NthLife.DataModels;
#if UNITY_5_3_OR_NEWER
using UnityEngine;
#else
using System.Text.Json;
#endif

namespace NthLife.Tests
{
    /// <summary>
    /// 프로토타입 JSON 3개를 읽어요. Unity에서는 JsonUtility(결정 85), 저장소의 .NET 확인용 빌드에서는
    /// System.Text.Json으로 읽어요. 두 방식 모두 JSON에 없는 필드를 기본값으로 둬요.
    /// </summary>
    public static class TestData
    {
        /// <summary>선택지.</summary>
        public static ChoiceTable Choices() => Load<ChoiceTable>("choices.json");

        /// <summary>학교.</summary>
        public static SchoolTable Schools() => Load<SchoolTable>("schools.json");

        /// <summary>규칙.</summary>
        public static PrototypeRulesData Rules() => Load<PrototypeRulesData>("prototype_rules.json");

        private static T Load<T>(string fileName)
        {
            string text = File.ReadAllText(Path.Combine(DataFolder(), fileName));
#if UNITY_5_3_OR_NEWER
            return JsonUtility.FromJson<T>(text);
#else
            var options = new JsonSerializerOptions { IncludeFields = true };
            return JsonSerializer.Deserialize<T>(text, options);
#endif
        }

        private static string DataFolder()
        {
#if UNITY_5_3_OR_NEWER
            return Path.Combine(Application.dataPath, "_Project", "Data", "Prototype");
#else
            var directory = new DirectoryInfo(AppContext.BaseDirectory);
            while (directory != null && !Directory.Exists(Path.Combine(directory.FullName, "data", "prototype")))
            {
                directory = directory.Parent;
            }

            if (directory == null)
            {
                throw new DirectoryNotFoundException("저장소의 data/prototype 폴더를 찾지 못했어요.");
            }

            return Path.Combine(directory.FullName, "data", "prototype");
#endif
        }
    }
}
