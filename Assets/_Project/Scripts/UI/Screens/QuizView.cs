using System;
using System.Linq;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NthLife.UI
{
    /// <summary>
    /// SCR-15 코딩 테스트와 SCR-14 면접이 함께 쓰는 문항 화면: 몇 번째 문항인지, 면접관(면접만), 문항, 코드 블록, 보기, 정정당당 문구.
    /// 답하면 정답과 해설을 보여 주고 [다음]을 기다려요 (게시판 9). [보기 지우기]·정답·[다음]은 보기 칸에 그때그때 만들어요.
    /// 시간 제한은 없어요 (구현 계획 질문 10). 코드 블록은 고정폭 간격(TMP mspace)으로 줄을 맞춰 보여 줘요.
    /// </summary>
    public sealed class QuizView : ScreenView
    {
        private const string CodeSpacing = "0.6em";
        private const string WideSpacing = "1.2em"; // 한글은 두 칸 폭이라 줄이 맞아요
        private const string InlineCodeColor = "#2F5D8A"; // 문장 속 코드 글자색 (초안, 게시판 9)
        private const string SuitOutfit = "shop_suit"; // 면접 때 입는 정장 (게시판 11). 옷장에 생기는 것은 아니에요.

        [SerializeField] private HudBar _hud;
        [SerializeField] private TextMeshProUGUI _header;
        [SerializeField] private RectTransform _body;
        [SerializeField] private RectTransform _options;
        [SerializeField] private TextMeshProUGUI _notice;

        /// <summary>값을 보여 줘요. 보기를 누르면 데이터의 Answer가 그 번호로 불려요.</summary>
        public void Bind(QuizScreenData data)
        {
            LockInput(); // 두 번 누른 손가락이 [다음]이나 다음 문항의 보기를 누르지 않게요 (게시판 9)
            _hud.Show(data.Hud);
            _header.text = data.Header;
            _notice.text = data.Notice;
            Clear(_body);
            _body.anchoredPosition = Vector2.zero; // 새 문항은 맨 위부터
            ShowSuit(data);
            Question(data);
            if (!string.IsNullOrEmpty(data.Code))
            {
                CodeBlock(data.Code);
            }

            Clear(_options);
            foreach (int i in Enumerable.Range(0, data.Options.Count).Except(data.Removed))
            {
                Option(i, data);
            }

            UnderOptions(data);
        }

        // 면접에는 산 정장을 입은 모습이 문제 위에 있어요 (게시판 11).
        private void ShowSuit(QuizScreenData data)
        {
            if (data.SuitLook != null)
            {
                SceneArt.Figure(Ui, _body, 64f).Dress(data.SuitLook, Ui.Parts?.Wardrobe?.Find(SuitOutfit),
                    data.SuitGender, "university");
            }
        }

        /// <summary>
        /// 코드 글자를 고정폭 간격으로 감싸요. 한글 조각은 두 칸(1.2em), 나머지는 한 칸(0.6em) 간격이라 한글이 겹치지
        /// 않고 줄이 맞아요. 조각마다 noparse라서 코드 안의 &lt;는 서식으로 읽지 않아요.
        /// </summary>
        public static string CodeText(string code)
        {
            var text = new StringBuilder();
            int start = 0;
            for (int i = 1; i <= code.Length; i++)
            {
                if (i == code.Length || IsWide(code[i]) != IsWide(code[start]))
                {
                    string spacing = IsWide(code[start]) ? WideSpacing : CodeSpacing;
                    text.Append($"<mspace={spacing}>{Plain(code.Substring(start, i - start))}</mspace>");
                    start = i;
                }
            }

            return text.ToString();
        }

        // 한글 음절·자모.
        private static bool IsWide(char c) =>
            (c >= '\uAC00' && c <= '\uD7A3') || (c >= '\u1100' && c <= '\u11FF') || (c >= '\u3130' && c <= '\u318F');

        /// <summary>
        /// 백틱으로 감싼 부분만 코드 모양으로 바꾸고, 나머지는 서식 없이 보여 줘요 (게시판 9). 백틱이 짝이 안 맞으면 그대로 둬요.
        /// </summary>
        public static string Styled(string text)
        {
            string[] parts = text.Split('`');
            if (parts.Length % 2 == 0)
            {
                return Plain(text);
            }

            return string.Concat(parts.Select((part, i) => part.Length == 0 ? string.Empty
                : i % 2 == 0 ? Plain(part) : $"<color={InlineCodeColor}>{CodeText(part)}</color>"));
        }

        /// <summary>글자를 서식 없이 그대로 보여 주게 감싸요.</summary>
        public static string Plain(string text) => "<noparse>" + text + "</noparse>";

        /// <inheritdoc />
        protected override void Build(UiFactory ui)
        {
            RectTransform column = ScreenColumn(ui);
            _hud = HudBar.Create(ui, column);
            _header = ui.Text(column, string.Empty, TextStyle.Strong(14, UiTheme.Primary));
            _body = ScreenParts.ScrollList(ui, column);
            _options = ui.ColumnNode(column, "Options", 6);
            _notice = ui.Text(column, string.Empty, TextStyle.Body(10, UiTheme.Muted));
        }

        /// <inheritdoc />
        protected override void Wire()
        {
        }

        // 면접이면 면접실의 면접관이 말풍선으로 묻고, 아니면 질문만 보여 줘요 (게시판 10).
        private void Question(QuizScreenData data)
        {
            InterviewerData interviewer = data.Interviewer;
            Transform parent = _body;
            if (interviewer != null)
            {
                RectTransform row = Ui.RowNode(_body, "면접", 8);
                InterviewRoom.Build(Ui, row, interviewer.Company);
                ClayBox bubble = Ui.Box(row, "말풍선", BoxStyle.Card(UiTheme.Surface));
                Ui.Column(bubble, 4, 9, 10);
                UiFactory.EqualWidth(bubble); // 면접실을 뺀 나머지 폭
                Tail(bubble);
                Ui.Text(bubble.Rect, interviewer.Line, TextStyle.Body(12, UiTheme.SubInk));
                parent = bubble.Rect;
            }

            Ui.Text(parent, Styled(data.Question), TextStyle.Heading(interviewer == null ? 17 : 15));
        }

        // 말풍선 왼쪽 가운데에서 면접관을 가리키는 꼬리예요. 배치에서 빠져서 말풍선 크기를 바꾸지 않아요.
        private void Tail(ClayBox bubble)
        {
            RectTransform tail = Ui.Box(bubble.Rect, "꼬리", BoxStyle.Flat(UiTheme.Outline, 0)).Rect;
            tail.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            tail.anchorMin = tail.anchorMax = new Vector2(0f, 0.5f);
            tail.sizeDelta = Vector2.one * UiFactory.Px(9f);
            tail.localRotation = Quaternion.Euler(0f, 0f, 45f);
            tail.SetAsFirstSibling(); // 말풍선 바탕 뒤라 바깥쪽 반만 보여요
        }

        private void CodeBlock(string code)
        {
            ClayBox box = Ui.Box(_body, "Code", BoxStyle.Outline(UiTheme.Background, UiTheme.Line, 10));
            Ui.Column(box, 0, 8, 10);
            Ui.Text(box.Rect, CodeText(code), TextStyle.Body(12, UiTheme.Ink));
        }

        // 정답을 보여 줄 때는 색과 글자로 정답·내 답을 알려 주고, 누를 수 없어요.
        private void Option(int index, QuizScreenData data)
        {
            bool right = data.Revealed && index == data.CorrectOption;
            bool wrong = data.Revealed && index == data.Picked && !right;
            Color fill = right ? UiTheme.GoodSoft : wrong ? UiTheme.DangerSoft : UiTheme.Surface;
            ClayBox card = Ui.Box(_options, "Option " + (index + 1), BoxStyle.Card(fill));
            Ui.Row(card, 8, 9, 12);
            string mark = right ? "정답 · " : wrong ? "내 답 · " : string.Empty;
            Color ink = right ? UiTheme.Good : wrong ? UiTheme.DangerInk : UiTheme.Ink;
            TextMeshProUGUI label =
                Ui.Text(card.Rect, mark + Styled(data.Options[index]), TextStyle.Strong(13, ink));
            UiFactory.Flex(label, 1f, 0f);
            if (!data.Revealed)
            {
                Action tap = Unlocked(() => data.Answer(index));
                Ui.Pressable(card).onClick.AddListener(() => tap());
            }
        }

        // 보기 아래: 정답을 보여 주는 중이면 결과와 [다음], 아니면 남은 도움이 있을 때 [보기 지우기]예요.
        private void UnderOptions(QuizScreenData data)
        {
            if (data.Revealed)
            {
                Reveal(data);
            }
            else if (!string.IsNullOrEmpty(data.HelpLabel))
            {
                ClayButton help = Ui.ActionButton(_options, data.HelpLabel, ButtonKind.Secondary);
                UiFactory.Size(help, -1f, 40f);
                help.OnClick(Unlocked(data.Help));
            }
        }

        private void Reveal(QuizScreenData data)
        {
            bool right = data.Picked == data.CorrectOption;
            Ui.Text(_options, right ? "맞았어요!" : "틀렸어요",
                TextStyle.Strong(15, right ? UiTheme.Good : UiTheme.DangerInk));
            if (!string.IsNullOrEmpty(data.Explanation))
            {
                Ui.Text(_options, Styled(data.Explanation), TextStyle.Body(13, UiTheme.SubInk));
            }

            Ui.ActionButton(_options, "다음", ButtonKind.Primary).OnClick(Unlocked(data.Next));
        }
    }
}
