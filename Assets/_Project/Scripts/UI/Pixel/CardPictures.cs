using System.Collections.Generic;
using UnityEngine;

namespace NthLife.UI
{
    /// <summary>카드에 넣는 사람들 그림이에요 (결혼식·출산·송별회·취미, 게시판 3-3-4·70·76).</summary>
    public static class CardPictures
    {
        public const int Height = 52;
        private const int Step = 26;
        private const int PropWidth = 18;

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
