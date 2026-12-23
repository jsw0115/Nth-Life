using System.Collections.Generic;
using UnityEngine;

namespace NthLife.UI
{
    /// <summary>
    /// 화면 위에 올리는 작은 도트 아이콘이에요 (결정 305의 도트 톤). 폰트에 ♪·▶ 같은 글리프가 없을 수 있어서
    /// <see cref="PixelCanvas"/>로 직접 그려요. 처음 쓸 때 한 번 그리고 기억해 둬요 (씬에 저장되지 않아 실행할 때 끼워요).
    /// </summary>
    public static partial class PixelIcons
    {
        /// <summary>말풍선 그림 한 변의 점 수.</summary>
        public const int BubbleSize = 22;

        private static readonly Color32 s_line = PixelCanvas.Rgb(0x5A4038);
        private static readonly Color32 s_white = PixelCanvas.Rgb(0xFFFFFF);
        private static readonly Color32 s_shade = PixelCanvas.Rgb(0xEFE3CC);
        private static readonly Color32 s_note = PixelCanvas.Rgb(0xD4553A);
        private const int CategorySize = 16;
        private static readonly Dictionary<string, Sprite> s_categories = new Dictionary<string, Sprite>();
        private static Sprite s_bubble;
        private static Sprite s_fast;

        /// <summary>보기 분류의 도트 그림이에요: 책, 공, 팔레트, 병원 십자, 그 밖(쉼·휴학)은 달 (게시판 42).</summary>
        public static Sprite Category(string key)
        {
            bool known = key == "study" || key == "play" || key == "arts" || key == "hospital" || key == UiText.PaidKey;
            string name = known ? key : "rest";
            if (!s_categories.TryGetValue(name, out Sprite sprite) || sprite == null)
            {
                var c = new PixelCanvas(CategorySize, CategorySize);
                DrawCategory(c, name);
                s_categories[name] = sprite = ToSprite(c, "분류 " + name);
            }

            return sprite;
        }

        private static void DrawCategory(PixelCanvas c, string name)
        {
            switch (name)
            {
                case "study": Book(c); break;
                case "play": Ball(c); break;
                case "arts": Palette(c); break;
                case UiText.PaidKey: Briefcase(c); break;
                case "hospital": Cross(c); break;
                default: Moon(c); break;
            }
        }

        private static void Book(PixelCanvas c)
        {
            c.Rect(1, 3, 14, 11, s_line);
            c.Rect(2, 4, 12, 9, s_note);
            c.Rect(3, 3, 5, 9, s_white);
            c.Rect(9, 3, 4, 9, s_white);
            for (int y = 5; y < 11; y += 2)
            {
                c.Rect(4, y, 3, 1, s_shade);
                c.Rect(9, y, 3, 1, s_shade);
            }
        }

        private static void Ball(PixelCanvas c)
        {
            c.Ellipse(8f, 8f, 7f, 7f, s_line);
            c.Ellipse(8f, 8f, 6f, 6f, s_white);
            c.Rect(2, 7, 12, 2, s_note);
            c.Rect(7, 2, 2, 12, s_note);
        }

        private static void Palette(PixelCanvas c)
        {
            c.Ellipse(8f, 8f, 7.5f, 6.5f, s_line);
            c.Ellipse(8f, 8f, 6.5f, 5.5f, s_shade);
            c.Ellipse(5f, 6f, 1.5f, 1.5f, s_note);
            c.Ellipse(9f, 5f, 1.5f, 1.5f, PixelCanvas.Rgb(0x3E7BD6));
            c.Ellipse(11.5f, 8f, 1.5f, 1.5f, PixelCanvas.Rgb(0x58A85C));
            c.Ellipse(6f, 10.5f, 1.8f, 1.8f, s_line);
        }

        // 서류 가방: 위 손잡이, 가운데 띠와 잠금쇠예요 (돈을 버는 일, 게시판 20).
        private static void Briefcase(PixelCanvas c)
        {
            c.Rect(5, 2, 6, 3, s_line);
            c.Rect(6, 3, 4, 2, default);
            c.Rect(1, 5, 14, 10, s_line);
            c.Rect(2, 6, 12, 8, s_shade);
            c.Rect(2, 9, 12, 1, s_line);
            c.Rect(7, 8, 2, 3, s_white);
        }

        private static void Cross(PixelCanvas c)
        {
            c.Rect(2, 2, 12, 12, s_line);
            c.Rect(3, 3, 10, 10, s_white);
            c.Rect(7, 4, 2, 8, s_note);
            c.Rect(4, 7, 8, 2, s_note);
        }

        // 초승달: 노란 동그라미에서 오른쪽 위를 비워요.
        private static void Moon(PixelCanvas c)
        {
            c.Ellipse(8f, 8f, 7f, 7f, s_line);
            c.Ellipse(8f, 8f, 6f, 6f, PixelCanvas.Rgb(0xF6C945));
            c.Ellipse(11f, 6f, 4.5f, 4.5f, s_line);
            c.Ellipse(11.5f, 5.5f, 4f, 4f, default);
        }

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
