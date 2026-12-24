using System.Collections.Generic;
using NthLife.Life;
using UnityEngine;

namespace NthLife.UI
{
    /// <summary>머리 위 상태 아이콘이에요 (게시판 3-4-1~6). 값의 차례가 우선순위예요 (설계 9장).</summary>
    public enum StatusMark
    {
        None,
        Deadline,
        Burnout,
        Grit,
        Celebrate,
        Heartbreak,
        Love,
    }

    public static partial class PixelIcons
    {
        private const int MarkSize = 16;
        private static readonly Color32 s_red = PixelCanvas.Rgb(0xE4572E);
        private static readonly Color32 s_pink = PixelCanvas.Rgb(0xF06C7C);
        private static readonly Color32 s_yellow = PixelCanvas.Rgb(0xFFC83D);
        private static readonly Color32 s_blue = PixelCanvas.Rgb(0x5BA8E8);
        private static readonly Color32 s_cloud = PixelCanvas.Rgb(0x6E6A78);
        private static readonly Dictionary<string, Sprite> s_marks = new Dictionary<string, Sprite>();

        /// <summary>그 상태의 아이콘이에요. 움직이는 그림은 frame(0, 1, ...)으로 바꿔요. None이면 null이에요.</summary>
        public static Sprite Mark(StatusMark mark, int frame = 0)
        {
            if (mark == StatusMark.None)
            {
                return null;
            }

            int step = frame % (mark == StatusMark.Deadline ? 4 : 2);
            return Cached($"mark {mark} {step}", MarkSize, c => DrawMark(c, mark, step));
        }

        /// <summary>직장 사건 말풍선이에요. 서버·야근·마감·주식은 그림이 다르고 그 밖은 음표예요 (게시판 47·3-4-6).</summary>
        public static Sprite WorkBubble(WorkEventKind kind)
        {
            switch (kind)
            {
                case WorkEventKind.ServerOutage: return Cached("bubble server", BubbleSize, c => Inside(c, Server));
                case WorkEventKind.ForcedOvertime: return Cached("bubble night", BubbleSize, c => Inside(c, Night));
                case WorkEventKind.DeadlineOvertime: return Cached("bubble due", BubbleSize, c => Inside(c, Due));
                case WorkEventKind.StockRumor: return Cached("bubble stock", BubbleSize, c => Inside(c, Stock));
                default: return NoteBubble();
            }
        }

        /// <summary>아기 울음 말풍선이에요: 눈물 흘리는 아기 얼굴 (게시판 3-3-6).</summary>
        public static Sprite CryBubble() => Cached("bubble cry", BubbleSize, c => Inside(c, Crying));

        private static Sprite Cached(string name, int size, System.Action<PixelCanvas> draw)
        {
            if (!s_marks.TryGetValue(name, out Sprite sprite) || sprite == null)
            {
                var c = new PixelCanvas(size, size);
                draw(c);
                s_marks[name] = sprite = ToSprite(c, name);
            }

            return sprite;
        }

        private static void DrawMark(PixelCanvas c, StatusMark mark, int step)
        {
            switch (mark)
            {
                case StatusMark.Deadline: ShrinkingClock(c, step); break;
                case StatusMark.Burnout: Cloud(c, step); break;
                case StatusMark.Grit: Fire(c, step); break;
                case StatusMark.Celebrate: Confetti(c, step); break;
                case StatusMark.Heartbreak: BrokenHeart(c, step); break;
                default: Heart(c, 8f, 8f - step, s_pink); break;
            }
        }

        // 남은 시간이 줄어드는 시계와 옆의 땀방울.
        private static void ShrinkingClock(PixelCanvas c, int step)
        {
            c.Ellipse(7f, 9f, 6.5f, 6.5f, s_line);
            c.Ellipse(7f, 9f, 5.5f, 5.5f, s_white);
            int left = 4 - step; // 남은 조각 수
            Vector2[][] quarters =
            {
                new[] { new Vector2(7, 9), new Vector2(7, 4), new Vector2(11, 5), new Vector2(12, 9) },
                new[] { new Vector2(7, 9), new Vector2(12, 9), new Vector2(11, 13), new Vector2(7, 14) },
                new[] { new Vector2(7, 9), new Vector2(7, 14), new Vector2(3, 13), new Vector2(2, 9) },
                new[] { new Vector2(7, 9), new Vector2(2, 9), new Vector2(3, 5), new Vector2(7, 4) },
            };
            for (int i = 4 - left; i < 4; i++)
            {
                c.Poly(quarters[i], s_red);
            }

            c.Rect(13, 1 + step, 2, 3, s_blue);
            c.Set(13, step, s_blue);
        }

        // 먹구름. 빗줄기 하나가 번갈아 내려요.
        private static void Cloud(PixelCanvas c, int step)
        {
            CloudShape(c, 0);
            c.Rect(5 + step * 4, 12, 1, 3, s_cloud);
        }

        private static void CloudShape(PixelCanvas c, int up)
        {
            c.Ellipse(5f, 7f - up, 4f, 3.5f, s_cloud);
            c.Ellipse(9f, 5f - up, 4f, 4f, s_cloud);
            c.Ellipse(12f, 7.5f - up, 3.5f, 3f, s_cloud);
            c.Rect(5, 8 - up, 8, 3, s_cloud);
        }

        private static void Fire(PixelCanvas c, int step)
        {
            c.Ellipse(8f, 11f, 5.5f, 4.5f, s_red);
            c.Poly(new[] { new Vector2(2.6f, 10f), new Vector2(4f + step, 2f), new Vector2(7f, 9f) }, s_red);
            c.Poly(new[] { new Vector2(5f, 9f), new Vector2(9f - step, 0f), new Vector2(12f, 9f) }, s_red);
            c.Poly(new[] { new Vector2(9f, 9f), new Vector2(13f - step, 3f), new Vector2(13.4f, 11f) }, s_red);
            c.Ellipse(8f, 12f, 3f, 3f, s_yellow);
        }

        // 반짝이와 꽃가루.
        private static void Confetti(PixelCanvas c, int step)
        {
            Sparkle(c, 8, 7, 5 - step);
            Sparkle(c, 3, 3, 2 + step);
            Color32[] bits = { s_pink, s_blue, s_yellow, s_red, s_blue, s_pink };
            int[] x = { 1, 4, 12, 14, 10, 6 };
            int[] y = { 9, 13, 2, 8, 13, 1 };
            for (int i = 0; i < bits.Length; i++)
            {
                c.Rect(x[i], (y[i] + step * 2) % 15, 2, 2, bits[i]);
            }
        }

        private static void Sparkle(PixelCanvas c, int x, int y, int arm)
        {
            c.Rect(x, y - arm, 1, arm * 2 + 1, s_yellow);
            c.Rect(x - arm, y, arm * 2 + 1, 1, s_yellow);
            c.Rect(x - 1, y - 1, 3, 3, s_yellow);
        }

        private static void Heart(PixelCanvas c, float x, float y, Color32 color)
        {
            c.Ellipse(x - 3f, y - 2f, 3.6f, 3.4f, color);
            c.Ellipse(x + 3f, y - 2f, 3.6f, 3.4f, color);
            c.Poly(new[] { new Vector2(x - 6.4f, y - 1f), new Vector2(x + 6.4f, y - 1f), new Vector2(x, y + 6f) },
                color);
        }

        // 가운데가 갈라진 하트와 빗방울.
        private static void BrokenHeart(PixelCanvas c, int step)
        {
            Heart(c, 8f, 7f, s_pink);
            int[] crack = { 8, 7, 9, 7, 8, 9, 7, 8 };
            for (int i = 0; i < crack.Length; i++)
            {
                c.Rect(crack[i], 2 + i, 1, 1, default);
            }

            c.Rect(1, 11 + step * 2, 1, 3, s_blue);
            c.Rect(14, 13 - step * 2, 1, 3, s_blue);
        }

        // ---- 말풍선 안 그림 ------------------------------------------------------------------

        private static void Inside(PixelCanvas c, System.Action<PixelCanvas> draw)
        {
            Balloon(c);
            draw(c);
        }

        private static void Crying(PixelCanvas c)
        {
            c.Ellipse(11f, 9.5f, 6f, 5.5f, PixelCanvas.Rgb(0xF1CBAF));
            c.Rect(8, 8, 2, 1, s_line);
            c.Rect(13, 8, 2, 1, s_line);
            c.Ellipse(11.5f, 12f, 2f, 1.5f, s_line);
            c.Rect(7, 10, 1, 3, s_blue);
            c.Rect(15, 10, 1, 3, s_blue);
        }

        // 서버 두 칸과 빨간 가새.
        private static void Server(PixelCanvas c)
        {
            for (int y = 4; y <= 10; y += 6)
            {
                c.Rect(6, y, 10, 5, s_line);
                c.Rect(7, y + 1, 8, 3, s_shade);
                c.Set(8, y + 2, s_line);
            }

            for (int i = 0; i < 6; i++)
            {
                c.Rect(10 + i, 8 + i, 2, 1, s_red);
                c.Rect(15 - i, 8 + i, 2, 1, s_red);
            }
        }

        // 초승달과 별: 밤까지 남는 야근.
        private static void Night(PixelCanvas c)
        {
            c.Ellipse(10f, 9f, 5.5f, 5.5f, s_cloud);
            c.Ellipse(12.5f, 7.5f, 4.5f, 4.5f, s_white);
            Sparkle(c, 15, 12, 2);
        }

        private static void Due(PixelCanvas c)
        {
            c.Ellipse(11f, 9f, 6f, 6f, s_line);
            c.Ellipse(11f, 9f, 5f, 5f, s_white);
            c.Rect(11, 5, 1, 5, s_red);
            c.Rect(11, 9, 4, 1, s_red);
        }

        // 오르는 막대와 화살표.
        private static void Stock(PixelCanvas c)
        {
            c.Rect(5, 11, 3, 3, s_blue);
            c.Rect(9, 9, 3, 5, s_blue);
            c.Rect(13, 6, 3, 8, s_blue);
            for (int i = 0; i < 8; i++)
            {
                c.Rect(5 + i, 10 - i, 2, 1, s_red);
            }

            c.Rect(11, 3, 4, 1, s_red);
            c.Rect(14, 3, 1, 4, s_red);
        }
    }
}
