using System.Linq;

namespace NthLife.UI.Tests
{
    /// <summary>
    /// 상태 줄 기대 글자를 만들어요. 마디마다 줄바꿈 금지(TMP nobr)를 씌우고, 점은 다음 마디 안에 넣어요 (게시판 41).
    /// 운영 코드(UiText.NoBreak)와 따로 같은 규칙을 적어 둬서 규칙이 바뀌면 시험이 알려 줘요.
    /// </summary>
    internal static class StatusLineExpect
    {
        public static string Of(params string[] segments) =>
            string.Join(" ", segments.Select((s, i) => i == 0 ? $"<nobr>{s}</nobr>" : $"<nobr>· {s}</nobr>"));
    }
}
