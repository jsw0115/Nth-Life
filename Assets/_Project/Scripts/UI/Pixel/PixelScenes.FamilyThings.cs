using System.Collections.Generic;
using UnityEngine;

namespace NthLife.UI
{
    // 아이가 있는 집의 물건이에요 (게시판 3-3-6): 0살 아기 침대와 모빌, 1살 기어 다니는 아기, 2~7살 장난감.
    // 장면 그림은 그대로 두고 투명한 층으로 겹쳐요. 층의 발끝 높이(Seat)로 사람과 앞뒤를 정해요.
    public static partial class PixelScenes
    {
        private static readonly Dictionary<string, Desk> s_things = new Dictionary<string, Desk>();

        /// <summary>그 집의 아기 침대(crib)·기는 아기(crawl)·장난감(toys)이에요. seat는 발끝, front는 겹치는 그림이에요.</summary>
        public static List<Desk> FamilyThings(
            string scene, bool crib, bool crawl, bool toys, bool couple = false)
        {
            var things = new List<Desk>();
            if (couple)
            {
                things.Add(CoupleThing(scene));
            }

            AddBabyThings(things, scene, crib, crawl, toys);
            return things;
        }

        private static void AddBabyThings(List<Desk> things, string scene, bool crib, bool crawl, bool toys)
        {
            Vector2[] at = ThingCells(scene);
            if (crib)
            {
                things.Add(Thing("crib", at[0], Crib));
            }

            if (crawl)
            {
                things.Add(Thing("crawl", at[1], Crawler));
            }

            if (toys)
            {
                things.Add(Thing("toys", at[2], Toys));
            }
        }

        // 침대, 기는 아기, 장난감 자리(칸)예요.
        private static Vector2[] ThingCells(string scene)
        {
            if (scene.StartsWith("home_oneroom", System.StringComparison.Ordinal))
            {
                return new[] { new Vector2(4.8f, 5f), new Vector2(5.6f, 3.8f), new Vector2(2.6f, 5.2f) };
            }

            if (scene.StartsWith("home_rental", System.StringComparison.Ordinal))
            {
                return new[] { new Vector2(6f, 6.4f), new Vector2(7.2f, 5.4f), new Vector2(2.8f, 5.6f) };
            }

            return scene.StartsWith("home_owned", System.StringComparison.Ordinal)
                ? new[] { new Vector2(4.2f, 5.4f), new Vector2(5.4f, 4.4f), new Vector2(3.6f, 7.2f) }
                : new[] { new Vector2(6.2f, 6.4f), new Vector2(7.6f, 5.4f), new Vector2(3.4f, 6.8f) };
        }

        // 둘째 베개와 컵 둘이 놓인 탁자예요 (게시판 3-3-4). 뒤쪽이라 사람들 뒤에 그려요.
        private static Desk CoupleThing(string scene)
        {
            (Vector2 table, Rect pillow, float top) = CoupleSpots(scene);
            return Thing($"couple{scene}", table, (c, gx, gy) =>
            {
                Atop(c, top, pillow, 2f, Rgb(0xF2B5C4));
                Box(c, gx, gy, 0.7f, 0.6f, 6f, Rgb(0xC99767));
                Atop(c, 6f, new Rect(gx + 0.08f, gy + 0.2f, 0.2f, 0.2f), 4f, Rgb(0xE4572E));
                Atop(c, 6f, new Rect(gx + 0.42f, gy + 0.25f, 0.2f, 0.2f), 4f, Rgb(0x4F8CC9));
            });
        }

        // 집마다 탁자 자리(칸), 둘째 베개(칸), 침대 윗면 높이예요.
        private static (Vector2 table, Rect pillow, float top) CoupleSpots(string scene)
        {
            if (scene.StartsWith("home_oneroom", System.StringComparison.Ordinal))
            {
                return (new Vector2(0.4f, 6f), new Rect(1.1f, 2.75f, 0.7f, 0.6f), 5f);
            }

            if (scene.StartsWith("home_rental", System.StringComparison.Ordinal))
            {
                return (new Vector2(7.3f, 3.3f), new Rect(4.8f, 1.6f, 0.8f, 0.9f), 9f);
            }

            return scene.StartsWith("home_owned", System.StringComparison.Ordinal)
                ? (new Vector2(3.5f, 0.3f), new Rect(0.5f, 1.7f, 0.8f, 0.9f), 10f)
                : (new Vector2(3.1f, 0.3f), new Rect(1.7f, 0.75f, 0.75f, 0.8f), 10f);
        }

        private static Desk Thing(string kind, Vector2 cell, System.Action<PixelCanvas, float, float> draw)
        {
            string key = $"{kind}:{cell.x}:{cell.y}";
            if (!s_things.TryGetValue(key, out Desk thing) || thing.front == null)
            {
                var canvas = new PixelCanvas(Size, Size);
                draw(canvas, cell.x, cell.y);
                thing = new Desk { seat = Cell(cell.x + 0.5f, cell.y + 0.5f), front = Picture(canvas, key) };
                s_things[key] = thing;
            }

            return thing;
        }

        // 난간이 있는 아기 침대와 위에 매단 모빌.
        private static void Crib(PixelCanvas c, float gx, float gy)
        {
            Color32 wood = Rgb(0xC99767);
            Box(c, gx - 0.8f, gy - 0.5f, 1.6f, 1f, 4f, wood);
            Atop(c, 4f, new Rect(gx - 0.7f, gy - 0.4f, 1.4f, 0.8f), 2f, Rgb(0xFFF6E8));
            Vector2 head = PixelIso.P(s_room, gx - 0.4f, gy, 8f);
            c.Ellipse(head.x, head.y, 3f, 3f, Rgb(0xF1CBAF));
            Atop(c, 6f, new Rect(gx - 0.1f, gy - 0.4f, 0.8f, 0.8f), 1f, Rgb(0xF2B5C4));
            for (float x = gx - 0.8f; x <= gx + 0.8f; x += 0.4f)
            {
                Atop(c, 4f, new Rect(x, gy + 0.45f, 0.08f, 0.08f), 6f, wood);
            }

            Atop(c, 10f, new Rect(gx - 0.8f, gy + 0.42f, 1.68f, 0.1f), 1f, wood);
            Mobile(c, gx - 0.8f, gy - 0.5f);
        }

        // 침대 머리맡 기둥에서 앞으로 뻗은 팔에 장난감 셋이 매달려요.
        private static void Mobile(PixelCanvas c, float gx, float gy)
        {
            Color32 rod = Rgb(0xC99767);
            Box(c, gx, gy, 0.08f, 0.08f, 18f, rod);
            Vector2 top = PixelIso.P(s_room, gx, gy, 18f);
            int x = Mathf.RoundToInt(top.x);
            int y = Mathf.RoundToInt(top.y);
            c.Rect(x, y, 9, 1, rod);
            Color32[] toys = { Rgb(0xFFD25E), Rgb(0x7FB6D9), Rgb(0xEE9A8A) };
            for (int i = 0; i < toys.Length; i++)
            {
                c.Rect(x + 2 + i * 3, y + 1, 1, 2, rod);
                c.Ellipse(x + 2.5f + i * 3, y + 4f, 1.5f, 1.5f, toys[i]);
            }
        }

        // 바닥을 기는 아기: 몸을 낮게 깔고 머리를 들었어요.
        private static void Crawler(PixelCanvas c, float gx, float gy)
        {
            Vector2 at = PixelIso.P(s_room, gx, gy, 0f);
            int x = Mathf.RoundToInt(at.x);
            int y = Mathf.RoundToInt(at.y);
            c.Ellipse(x - 2, y - 4, 5f, 3f, Rgb(0x7CC867));
            c.Rect(x - 6, y - 3, 2, 3, Rgb(0xF1CBAF));
            c.Rect(x + 1, y - 3, 2, 3, Rgb(0xF1CBAF));
            c.Ellipse(x + 4, y - 8, 4f, 4f, Rgb(0xF1CBAF));
            c.Ellipse(x + 4, y - 11, 3f, 1.5f, Rgb(0x4A3028));
            c.Set(x + 3, y - 8, Rgb(0x2B1F1D));
            c.Set(x + 6, y - 8, Rgb(0x2B1F1D));
        }

        // 쌓기 블록과 공.
        private static void Toys(PixelCanvas c, float gx, float gy)
        {
            Box(c, gx, gy, 0.45f, 0.45f, 4f, Rgb(0xE4572E));
            Box(c, gx + 0.55f, gy + 0.1f, 0.45f, 0.45f, 4f, Rgb(0x4F8CC9));
            Atop(c, 4f, new Rect(gx + 0.28f, gy + 0.05f, 0.45f, 0.45f), 4f, Rgb(0xF2C14E));
            Vector2 ball = PixelIso.P(s_room, gx + 0.1f, gy + 1f, 4f);
            c.Ellipse(ball.x, ball.y, 4f, 4f, Rgb(0x66B866));
            c.Ellipse(ball.x - 1f, ball.y - 1f, 1.5f, 1.5f, Rgb(0xD8F5C8));
        }
    }
}
