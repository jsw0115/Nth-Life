using System.Collections.Generic;
using UnityEngine;

namespace NthLife.UI
{
    /// <summary>카드에 넣는 사람들 그림이에요 (결혼식·출산·송별회·취미·학교 사건, 게시판 3-1·3-3-4·70·76).</summary>
    public static class CardPictures
    {
        public const int Height = 52;
        private const int Step = 26;
        private const int PropWidth = 18;
        private const int DeskTop = 36; // 학생 책상 윗면. 고교·대학 몸에서 손 바로 아래, 조는 머리 아래예요 (초안)

        /// <summary>
        /// looks를 왼쪽부터 세워요. null은 건너뛰어요. prop(baby·flowers·guitar·book·suitcase)이 있으면 오른쪽에 그려요.
        /// </summary>
        public static Texture2D Group(string name, IEnumerable<PixelLook> looks, string prop = null)
        {
            var people = new List<PixelLook>(looks);
            people.RemoveAll(look => look == null);
            int width = Step * people.Count + 10 + (prop != null ? PropWidth : 0);
            var canvas = new PixelCanvas(width, Height);
            canvas.Rect(0, 0, width, Height, PixelCanvas.Rgb(0xF7EBD7));
            canvas.Rect(0, Height - 10, width, 10, PixelCanvas.Rgb(0xE9D3B0));
            for (int i = 0; i < people.Count; i++)
            {
                Blit(canvas, PixelFigure.Draw(people[i], new PixelPose(CharacterPose.Still)), 2 + i * Step);
            }

            if (prop != null)
            {
                Prop(canvas, prop, width - PropWidth + 6, Height - 14);
            }

            return canvas.ToTexture(name);
        }

        /// <summary>학기 끝 시험 전날 밤 책상이에요 (게시판 3-1-1, 그림 배치는 초안). 겉모습이 없으면 null이에요.</summary>
        public static Texture2D NightDesk(PixelLook look)
        {
            if (look == null)
            {
                return null;
            }

            var c = new PixelCanvas(76, Height);
            c.Rect(0, 0, c.Width, Height, PixelCanvas.Rgb(0x2B3566));
            c.Rect(0, Height - 10, c.Width, 10, PixelCanvas.Rgb(0x1F2748));
            c.Rect(46, 5, 24, 18, PixelCanvas.Rgb(0x5A4038));
            c.Rect(48, 7, 20, 14, PixelCanvas.Rgb(0x141B38));
            c.Ellipse(61, 12, 3f, 3f, PixelCanvas.Rgb(0xF6F1E7)); // 달
            LampLight(c);
            Student(c, look, "write", 8);
            Desk(c, 6, 50);
            Lamp(c);
            c.Rect(14, DeskTop - 1, 11, 1, PixelCanvas.Rgb(0xF6F1E7)); // 펼친 공책
            return c.ToTexture("밤 책상");
        }

        /// <summary>
        /// 수업 중 두 모습이에요: 왼쪽은 손들기, 오른쪽은 졸기 (게시판 3-1-2). 카드가 뜰 때 둘을 함께 보여 줘요 (초안).
        /// 겉모습이 없으면 null이에요.
        /// </summary>
        public static Texture2D ClassSeats(PixelLook look)
        {
            if (look == null)
            {
                return null;
            }

            var c = new PixelCanvas(84, Height);
            c.Rect(0, 0, c.Width, Height, PixelCanvas.Rgb(0xF7EBD7));
            c.Rect(0, Height - 10, c.Width, 10, PixelCanvas.Rgb(0xE9D3B0));
            Student(c, look, "raise", 5);
            Desk(c, 7, 28);
            Student(c, look, "doze", 47);
            Desk(c, 49, 28);
            c.Rect(41, 2, 2, Height - 4, PixelCanvas.Rgb(0xD5BC93)); // 두 모습을 나누는 금
            Zed(c, 73, 14, 5);
            Zed(c, 78, 7, 4);
            return c.ToTexture("수업 중");
        }

        // 불빛은 학생 뒤에, 등은 책상 위에 그려요.
        private static void LampLight(PixelCanvas c)
        {
            for (int row = 0; row < 8; row++)
            {
                c.Rect(40 - row, DeskTop - 8 + row, 8 + row * 2, 1, PixelCanvas.Rgb(0x55567A));
            }
        }

        private static void Lamp(PixelCanvas c)
        {
            c.Rect(43, DeskTop - 8, 2, 8, PixelCanvas.Rgb(0x6C7A93));
            c.Rect(40, DeskTop - 11, 8, 3, PixelCanvas.Rgb(0xF2C14E));
        }

        private static void Student(PixelCanvas c, PixelLook look, string action, int left) =>
            Blit(c, PixelFigure.Draw(look, new PixelPose(CharacterPose.For(action, 0f))), left);

        // 그림 위에 그려서 앉은 다리를 가려요.
        private static void Desk(PixelCanvas c, int x, int width)
        {
            c.Rect(x, DeskTop, width, 3, PixelCanvas.Rgb(0xC98A4B));
            c.Rect(x + 1, DeskTop + 3, width - 2, 4, PixelCanvas.Rgb(0x8A6038));
            c.Rect(x + 2, DeskTop + 7, 2, Height - DeskTop - 9, PixelCanvas.Rgb(0x6B4A33));
            c.Rect(x + width - 4, DeskTop + 7, 2, Height - DeskTop - 9, PixelCanvas.Rgb(0x6B4A33));
        }

        private static void Zed(PixelCanvas c, int x, int y, int size)
        {
            Color32 ink = PixelCanvas.Rgb(0x5B8DB8);
            c.Rect(x, y, size, 1, ink);
            c.Rect(x, y + size - 1, size, 1, ink);
            for (int k = 1; k < size - 1; k++)
            {
                c.Set(x + size - 1 - k, y + k, ink);
            }
        }

        private static void Prop(PixelCanvas c, string prop, int x, int y)
        {
            switch (prop)
            {
                case "baby": Baby(c, x, y); break;
                case "flowers": Flowers(c, x, y); break;
                case "guitar": Guitar(c, x, y); break;
                case "book": Book(c, x, y); break;
                case "suitcase": Suitcase(c, x, y); break;
            }
        }

        private static void Flowers(PixelCanvas c, int x, int y)
        {
            c.Rect(x - 1, y, 3, 9, PixelCanvas.Rgb(0x6F9A5A));
            c.Ellipse(x - 3, y - 2, 3f, 3f, PixelCanvas.Rgb(0xEE9A8A));
            c.Ellipse(x + 3, y - 2, 3f, 3f, PixelCanvas.Rgb(0xF2C14E));
            c.Ellipse(x, y - 5, 3f, 3f, PixelCanvas.Rgb(0xF6F1E7));
        }

        private static void Guitar(PixelCanvas c, int x, int y)
        {
            c.Rect(x - 1, y - 16, 2, 14, PixelCanvas.Rgb(0x6B4A33));
            c.Ellipse(x, y, 4f, 4f, PixelCanvas.Rgb(0xC98A4B));
            c.Ellipse(x, y + 6, 6f, 5f, PixelCanvas.Rgb(0xC98A4B));
            c.Ellipse(x, y + 4, 2f, 2f, PixelCanvas.Rgb(0x5A4038));
        }

        private static void Book(PixelCanvas c, int x, int y)
        {
            c.Rect(x - 7, y, 15, 10, PixelCanvas.Rgb(0x8E4A43));
            c.Rect(x - 6, y + 1, 6, 7, PixelCanvas.Rgb(0xF6F1E7));
            c.Rect(x + 1, y + 1, 6, 7, PixelCanvas.Rgb(0xF6F1E7));
        }

        private static void Suitcase(PixelCanvas c, int x, int y)
        {
            c.Rect(x - 3, y - 6, 7, 4, PixelCanvas.Rgb(0x5A4038));
            c.Rect(x - 1, y - 4, 3, 2, PixelCanvas.Rgb(0xF7EBD7));
            c.Rect(x - 7, y - 2, 15, 12, PixelCanvas.Rgb(0x5B8DB8));
            c.Rect(x - 7, y + 3, 15, 2, PixelCanvas.Rgb(0xF2C14E));
        }

        private static void Blit(PixelCanvas to, PixelCanvas figure, int left)
        {
            int top = Height - figure.Height - 2;
            for (int y = 0; y < figure.Height; y++)
            {
                for (int x = 0; x < figure.Width; x++)
                {
                    Color32 c = figure.Get(x, y);
                    if (c.a == 255)
                    {
                        to.Set(left + x, top + y, c);
                    }
                }
            }
        }

        private static void Baby(PixelCanvas c, int x, int y)
        {
            c.Ellipse(x, y + 3, 6f, 4f, PixelCanvas.Rgb(0xEE9A8A));
            c.Ellipse(x, y - 3, 4f, 4f, PixelCanvas.Rgb(0xF1CBAF));
            c.Rect(x - 2, y - 3, 1, 1, PixelCanvas.Rgb(0x5A4038));
            c.Rect(x + 1, y - 3, 1, 1, PixelCanvas.Rgb(0x5A4038));
        }
    }
}
