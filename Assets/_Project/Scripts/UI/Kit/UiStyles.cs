using TMPro;
using UnityEngine;

namespace NthLife.UI
{
    /// <summary>
    /// 상자 모양이에요. 크기는 모두 시안 단위(360×640 기준)예요.
    /// </summary>
    public readonly struct BoxStyle
    {
        /// <summary>
        /// 바탕, 테두리, 모서리 반지름, 테두리 두께, 그림자 길이로 만들어요.
        /// </summary>
        public BoxStyle(Color fill, Color line, float radius, float lineWidth, float shadow)
        {
            Fill = fill;
            Line = line;
            Radius = radius;
            LineWidth = lineWidth;
            Shadow = shadow;
        }

        /// <summary>바탕색.</summary>
        public Color Fill { get; }
        /// <summary>테두리 색.</summary>
        public Color Line { get; }
        /// <summary>모서리 반지름.</summary>
        public float Radius { get; }
        /// <summary>테두리 두께 (0이면 테두리 없음).</summary>
        public float LineWidth { get; }
        /// <summary>아래로 떨어지는 딱딱한 그림자 길이 (0이면 없음).</summary>
        public float Shadow { get; }

        /// <summary>흰 카드 (테두리 2, 그림자 3).</summary>
        public static BoxStyle Card(Color fill) => new BoxStyle(fill, UiTheme.Ink, 16, 2, 3);
        /// <summary>둥근 칩 (반지름은 칩 높이 26의 절반).</summary>
        public static BoxStyle Pill(Color fill) => new BoxStyle(fill, UiTheme.Ink, 13, 2, 0);
        /// <summary>테두리 없는 둥근 바탕.</summary>
        public static BoxStyle Flat(Color fill, float radius) => new BoxStyle(fill, fill, radius, 0, 0);
        /// <summary>얇은 테두리 상자.</summary>
        public static BoxStyle Outline(Color fill, Color line, float radius)
            => new BoxStyle(fill, line, radius, 1.5f, 0);
    }

    /// <summary>
    /// 글자 모양이에요.
    /// </summary>
    public readonly struct TextStyle
    {
        /// <summary>
        /// 크기, 색, 제목 글꼴 여부, 굵기, 정렬로 만들어요.
        /// </summary>
        public TextStyle(float size, Color color, bool title, bool bold, TextAlignmentOptions align)
        {
            Size = size;
            Color = color;
            Title = title;
            Bold = bold;
            Align = align;
        }

        /// <summary>시안 단위 글자 크기.</summary>
        public float Size { get; }
        /// <summary>색.</summary>
        public Color Color { get; }
        /// <summary>제목 글꼴(Jua)인지.</summary>
        public bool Title { get; }
        /// <summary>굵게.</summary>
        public bool Bold { get; }
        /// <summary>정렬.</summary>
        public TextAlignmentOptions Align { get; }

        /// <summary>제목 글꼴.</summary>
        public static TextStyle Heading(float size)
            => new TextStyle(size, UiTheme.Ink, true, false, TextAlignmentOptions.Left);
        /// <summary>본문 글꼴.</summary>
        public static TextStyle Body(float size, Color color)
            => new TextStyle(size, color, false, false, TextAlignmentOptions.Left);
        /// <summary>굵은 본문 글꼴.</summary>
        public static TextStyle Strong(float size, Color color)
            => new TextStyle(size, color, false, true, TextAlignmentOptions.Left);

        /// <summary>같은 모양에 정렬만 바꿔요.</summary>
        public TextStyle Aligned(TextAlignmentOptions align) => new TextStyle(Size, Color, Title, Bold, align);
        /// <summary>같은 모양에 색만 바꿔요.</summary>
        public TextStyle Colored(Color color) => new TextStyle(Size, color, Title, Bold, Align);
    }
}
