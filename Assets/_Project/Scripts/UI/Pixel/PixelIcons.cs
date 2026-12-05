using UnityEngine;

namespace NthLife.UI
{
    /// <summary>
    /// 화면 위에 올리는 작은 도트 아이콘이에요 (결정 305의 도트 톤). 폰트에 ♪·▶ 같은 글리프가 없을 수 있어서
    /// <see cref="PixelCanvas"/>로 직접 그려요. 처음 쓸 때 한 번 그리고 기억해 둬요 (씬에 저장되지 않아 실행할 때 끼워요).
    /// </summary>
    public static class PixelIcons
    {
        /// <summary>말풍선 그림 한 변의 점 수.</summary>
        public const int BubbleSize = 22;

        private static readonly Color32 s_line = PixelCanvas.Rgb(0x5A4038);
        private static readonly Color32 s_white = PixelCanvas.Rgb(0xFFFFFF);
        private static readonly Color32 s_shade = PixelCanvas.Rgb(0xEFE3CC);
        private static readonly Color32 s_note = PixelCanvas.Rgb(0xD4553A);
        private static Sprite s_bubble;
        private static Sprite s_fast;

        /// <summary>흰 둥근 말풍선(꼬리가 아래로) 안에 붉은 8분음표가 있는 그림 (하루 흐름 ★3, 수업 중 말풍선).</summary>
        public static Sprite NoteBubble()
        {
            if (s_bubble == null)
            {
                s_bubble = ToSprite(DrawNoteBubble(), "음표 말풍선");
            }

            return s_bubble;
        }

        /// <summary>배속 버튼의 "▶▶" 그림 (진한 갈색).</summary>
        public static Sprite FastForward()
        {
            if (s_fast == null)
            {
                s_fast = ToSprite(DrawFastForward(), "배속");
            }

            return s_fast;
        }

        private static PixelCanvas DrawNoteBubble()
        {
            var c = new PixelCanvas(BubbleSize, BubbleSize);
            Balloon(c);
            Note(c);
            return c;
        }

        // 몸은 둥근 타원, 꼬리는 아래 가운데로 짧게 나와요. 갈색 외곽선 → 아래쪽 옅은 그림자 → 흰 바탕 순서로 칠해요.
        private static void Balloon(PixelCanvas c)
        {
            c.Ellipse(11f, 9.5f, 11f, 9.5f, s_line);
            c.Poly(new[] { new Vector2(8f, 16f), new Vector2(14f, 16f), new Vector2(12f, 22f), new Vector2(10f, 22f) },
                s_line);
            c.Ellipse(11f, 9.5f, 10f, 8.5f, s_shade);
            c.Poly(new[] { new Vector2(9f, 16f), new Vector2(13f, 16f), new Vector2(11.5f, 21f),
                new Vector2(10.5f, 21f) }, s_shade);
            c.Ellipse(11f, 9f, 10f, 8f, s_white);
        }

        // 8분음표: 둥근 머리, 기둥, 오른쪽 아래로 휘는 깃발. 머리에 작은 빛 한 점.
        private static void Note(PixelCanvas c)
        {
            c.Ellipse(9.5f, 12.5f, 2.6f, 2.1f, s_note);
            c.Rect(11, 4, 1, 9, s_note);
            c.Rect(12, 4, 2, 1, s_note);
            c.Rect(13, 5, 2, 1, s_note);
            c.Rect(14, 6, 1, 2, s_note);
            c.Set(8, 12, PixelCanvas.Shade(s_note, 1.35f));
        }

        // 오른쪽을 보는 삼각형 두 개 (9×7점).
        private static PixelCanvas DrawFastForward()
        {
            var c = new PixelCanvas(9, 7);
            for (int i = 0; i < 4; i++)
            {
                c.Rect(i, i, 1, 7 - i * 2, s_line);
                c.Rect(5 + i, i, 1, 7 - i * 2, s_line);
            }

            return c;
        }

        private static Sprite ToSprite(PixelCanvas canvas, string name)
        {
            Texture2D texture = canvas.ToTexture(name);
            var rect = new Rect(0f, 0f, canvas.Width, canvas.Height);
            Sprite sprite = Sprite.Create(texture, rect, new Vector2(0.5f, 0.5f), 100f);
            sprite.name = name;
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }
    }
}
