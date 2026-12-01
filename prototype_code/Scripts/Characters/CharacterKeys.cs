namespace NthLife.Characters
{
    /// <summary>
    /// 캐릭터 그림 이름이에요. 게임용 PNG 파일 이름과 같아요 (아트 가이드 4장).
    /// </summary>
    public static class CharacterKeys
    {
        /// <summary>"female_middle" 형태. 성별이나 단계를 모르면 null이에요.</summary>
        public static string For(string gender, string stage)
        {
            bool known = gender == "male" || gender == "female";
            return known && !string.IsNullOrEmpty(stage) ? gender + "_" + stage : null;
        }

        /// <summary>
        /// 동작 그림 이름의 앞부분을 찾는 순서예요: 계열 → 단계. 파일은 뒤에 "_1", "_2"가 붙어요.
        /// </summary>
        public static string[] ActionBases(string gender, string stage, string track, string action)
        {
            string key = For(gender, stage);
            if (key == null)
            {
                return new string[0];
            }

            string plain = key + "_" + action;
            return string.IsNullOrEmpty(track) ? new[] { plain } : new[] { key + "_" + track + "_" + action, plain };
        }
    }
}
