using System;
using System.IO;
using NthLife.DataModels;
using NthLife.Life;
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
        /// <summary>시작 보너스가 없는 학교 (일반고).</summary>
        public const string GeneralHigh = "school_general_high";

        /// <summary>선택지.</summary>
        public static ChoiceTable Choices() => Load<ChoiceTable>("choices.json");

        /// <summary>학교.</summary>
        public static SchoolTable Schools() => Load<SchoolTable>("schools.json");

        /// <summary>대학과 전공 (Assets/_Project/Data/Prototype/universities.json, 수능·대학 입학 설계).</summary>
        public static UniversityTable Universities() => Parse<UniversityTable>(File.ReadAllText(UniversitiesPath()));

        /// <summary>규칙.</summary>
        public static PrototypeRulesData Rules() => Load<PrototypeRulesData>("prototype_rules.json");

        /// <summary>시작 돈을 0원으로 맞춘 규칙. 돈 계산을 단순하게 보려는 테스트가 써요.</summary>
        public static PrototypeRulesData RulesWithoutStartMoney()
        {
            PrototypeRulesData rules = Rules();
            rules.start_money_by_tier = new int[rules.start_money_by_tier.Length];
            return rules;
        }

        /// <summary>착장 (Assets/_Project/Data/Outfits/outfits.json, 결정 297~300).</summary>
        public static OutfitTable Outfits() => Parse<OutfitTable>(File.ReadAllText(OutfitsPath()));

        /// <summary>문제 은행 한 묶음 (Assets/_Project/Data/QuizBank/v1/, 구현 계획 R13).</summary>
        public static QuizBankData QuizBank(string name)
        {
            string path = ProjectDataPath(Path.Combine("QuizBank", "v1"), name + ".json");
            return Parse<QuizBankData>(File.ReadAllText(path));
        }

        /// <summary>수능 자료 한 묶음 (korean, math, english, inquiry).</summary>
        public static SuneungBankData Suneung(string area)
        {
            string path = ProjectDataPath(Path.Combine("QuizBank", "v1"), "suneung_" + area + ".json");
            return Parse<SuneungBankData>(File.ReadAllText(path));
        }

        /// <summary>모든 묶음을 읽어 만든 문제 은행.</summary>
        public static QuizBank Bank()
        {
            var bank = new QuizBank(
                QuizBank("exam_developer"), QuizBank("job_developer"), QuizBank("job_office"),
                QuizBank("company_interview"), QuizBank("style_interview"),
                QuizBank("exam_office"));
            bank.Add(Career.Researcher, QuizBank("exam_researcher"), QuizBank("job_researcher"));
            bank.Add(Career.Civil, QuizBank("exam_civil"), QuizBank("job_civil"));
            bank.AddMajor("major_engineering", QuizBank("major_engineering"));
            bank.AddMajor("major_natural_science", QuizBank("major_science"));
            bank.AddMajor("major_humanities", QuizBank("major_humanities"));
            bank.AddMajor("major_arts", QuizBank("major_arts"));
            return bank;
        }

        /// <summary>저장소(Unity 프로젝트) 루트. 원본 data/ 폴더를 찾을 때 써요.</summary>
        public static string RepositoryRoot()
        {
#if UNITY_5_3_OR_NEWER
            return Path.GetDirectoryName(Application.dataPath);
#else
            var directory = new DirectoryInfo(AppContext.BaseDirectory);
            while (directory != null && !Directory.Exists(Path.Combine(directory.FullName, "data", "quiz_bank")))
            {
                directory = directory.Parent;
            }

            return directory == null ? null : directory.FullName;
#endif
        }

        private static T Load<T>(string fileName)
        {
            return Parse<T>(File.ReadAllText(Path.Combine(DataFolder(), fileName)));
        }

        private static string OutfitsPath() => ProjectDataPath("Outfits", "outfits.json");

        private static string UniversitiesPath() => ProjectDataPath("Prototype", "universities.json");

        private static string ProjectDataPath(string folder, string fileName)
        {
#if UNITY_5_3_OR_NEWER
            return Path.Combine(Application.dataPath, "_Project", "Data", folder, fileName);
#else
            var directory = new DirectoryInfo(AppContext.BaseDirectory);
            string relative = Path.Combine("Assets", "_Project", "Data", folder, fileName);
            while (directory != null && !File.Exists(Path.Combine(directory.FullName, relative)))
            {
                directory = directory.Parent;
            }

            return directory == null ? relative : Path.Combine(directory.FullName, relative);
#endif
        }

        private static T Parse<T>(string text)
        {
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
