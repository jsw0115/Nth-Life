using System;
using TMPro;
using UnityEngine;

namespace NthLife.UI
{
    /// <summary>
    /// SCR-15 코딩 테스트와 SCR-14 면접이 함께 쓰는 문항 화면: 몇 번째 문항인지, 문항, 코드 블록, 보기, 정정당당 문구.
    /// 시간 제한은 없어요 (구현 계획 질문 10). 코드 블록은 고정폭 간격(TMP mspace)으로 줄을 맞춰 보여 줘요.
    /// </summary>
    public sealed class QuizView : ScreenView
    {
        private const string CodeSpacing = "0.6em";

        [SerializeField] private HudBar _hud;
        [SerializeField] private TextMeshProUGUI _header;
        [SerializeField] private RectTransform _body;
        [SerializeField] private RectTransform _options;
        [SerializeField] private TextMeshProUGUI _notice;

        /// <summary>값을 보여 줘요. 보기를 누르면 데이터의 Answer가 그 번호로 불려요.</summary>
        public void Bind(QuizScreenData data)
        {
            _hud.Show(data.Hud);
            _header.text = data.Header;
            _notice.text = data.Notice;
            Clear(_body);
            Ui.Text(_body, Plain(data.Question), TextStyle.Heading(17));
            if (!string.IsNullOrEmpty(data.Code))
            {
                CodeBlock(data.Code);
            }

            Clear(_options);
            for (int i = 0; i < data.Options.Count; i++)
            {
                Option(i, data.Options[i], data.Answer);
            }
        }

        /// <summary>코드 글자를 고정폭 간격으로 감싸요. 코드 안의 &lt;는 서식으로 읽지 않아요.</summary>
        public static string CodeText(string code) => $"<mspace={CodeSpacing}>{Plain(code)}</mspace>";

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

        private void CodeBlock(string code)
        {
            ClayBox box = Ui.Box(_body, "Code", BoxStyle.Outline(UiTheme.Background, UiTheme.Line, 10));
            Ui.Column(box, 0, 8, 10);
            Ui.Text(box.Rect, CodeText(code), TextStyle.Body(12, UiTheme.Ink));
        }

        private void Option(int index, string text, Action<int> answer)
        {
            ClayBox card = Ui.Box(_options, "Option " + (index + 1), BoxStyle.Card(UiTheme.Surface));
            Ui.Row(card, 8, 9, 12);
            TextMeshProUGUI label = Ui.Text(card.Rect, Plain(text), TextStyle.Strong(13, UiTheme.Ink));
            UiFactory.Flex(label, 1f, 0f);
            Ui.Pressable(card).onClick.AddListener(() => answer(index));
        }
    }
}
