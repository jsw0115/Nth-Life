using System.Collections.Generic;
using UnityEngine;

namespace NthLife.UI
{
    /// <summary>
    /// 마을 장면을 쿼터뷰 도트 그림으로 그려 줘요 (결정 305). 160×160 점 그림 한 장이 한 장면이고,
    /// 방(집·학교·학원·회사)은 칸 8×8의 등각 방, 놀이터는 울타리 둘린 잔디밭, 거리는 대각선 길이에요.
    /// 그림은 처음 필요할 때 한 번 그려서 기억해 두어요 (파일이 아니라 코드로 만들어서 따로 저장하는 에셋이 없어요).
    /// 위치는 장면 그림 안의 비율(0~1, y는 아래가 0)이고 발끝 기준이에요.
    /// </summary>
    public static partial class PixelScenes
    {
        /// <summary>장면 그림 한 변의 점 수.</summary>
        public const int Size = 160;

        private const int Cells = 8;
        private const float WallHeight = 40f;
        private static readonly Vector2 s_room = new Vector2(80f, 62f);
        private static readonly Dictionary<string, Scene> s_scenes = new Dictionary<string, Scene>();

        /// <summary>장면 속 지나가는 사람. speed가 0이 아니면 거리 위를 걸어요(spot.y는 길 위 줄 어긋남).</summary>
        public sealed class Person
        {
            public string who;
            public Vector2 spot;
            public float speed;
        }

        /// <summary>한 장면의 그림과 서는 자리.</summary>
        public sealed class Scene
        {
            public string name;
            public Sprite back;
            public Vector2 spot;
            public Person[] people;
        }

        /// <summary>그 이름의 장면(street, home, school, playground, academy, company, amusement, arcade, cinema, cafe). 모르는 이름이면 null이에요.</summary>
        public static Scene Find(string name)
        {
            if (name == null)
            {
                return null;
            }

            if (s_scenes.TryGetValue(name, out Scene hit) && hit.back != null)
            {
                return hit;
            }

            Scene made = Make(name);
            if (made != null)
            {
                s_scenes[name] = made;
            }

            return made;
        }

        private static Scene Make(string name)
        {
            switch (name)
            {
                case "street": return Street();
                case "home": return Home();
                case "school": return School();
                case "playground": return Playground();
                case "academy": return Academy();
                case "company": return Company();
                case "amusement": return Amusement();
                case "arcade": return Arcade();
                case "cinema": return Cinema();
                case "cafe": return Cafe();
                default: return null;
            }
        }

        // ---- 공통 ----------------------------------------------------------------------------

        private static Color32 Rgb(int rgb) => PixelCanvas.Rgb(rgb);

        private static Vector2 Norm(Vector2 px) => new Vector2(px.x / Size, 1f - px.y / Size);

        private static Vector2 Cell(float gx, float gy) => Norm(PixelIso.P(s_room, gx, gy));

        private static Person Folk(string who, float gx, float gy) => new Person { who = who, spot = Cell(gx, gy) };

        private static Scene Finish(string name, PixelCanvas canvas, Vector2 spot, params Person[] people)
        {
            Texture2D texture = canvas.ToTexture(name);
            var sprite = Sprite.Create(texture, new Rect(0f, 0f, Size, Size), new Vector2(0.5f, 0.5f), 100f);
            sprite.name = name;
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return new Scene { name = name, back = sprite, spot = spot, people = people };
        }

        private static void Box(PixelCanvas c, float gx, float gy, float w, float d, float h, Color32 top)
        {
            PixelIso.Box(c, s_room, new Rect(gx, gy, w, d), h, top);
        }

        // 다른 물건 위에 올리는 상자: 원점을 lift만큼 위로 옮겨 그려요.
        private static void Atop(PixelCanvas c, float lift, Rect cells, float h, Color32 top)
        {
            PixelIso.Box(c, s_room + Vector2.down * lift, cells, h, top);
        }

        private static void Rug(PixelCanvas c, Rect cells, Color32 edge, Color32 fill)
        {
            PixelIso.Floor(c, s_room, cells, edge);
            var inner = new Rect(cells.x + 0.25f, cells.y + 0.25f, cells.width - 0.5f, cells.height - 0.5f);
            PixelIso.Floor(c, s_room, inner, fill);
        }

        private static void OnWall(PixelCanvas c, bool left, Vector2 g, Vector2 z, Color32 color)
        {
            if (left)
            {
                PixelIso.WallLeft(c, s_room, g, z, color);
            }
            else
            {
                PixelIso.WallRight(c, s_room, g, z, color);
            }
        }

        // 두 벽과 바둑판 바닥, 바닥 두께, 벽 윗선을 그려요.
        private static void Shell(PixelCanvas c, Color32 bg, Color32 wallL, Color32 wallR, Color32 floorA,
            Color32 floorB)
        {
            c.Rect(0, 0, Size, Size, bg);
            var all = new Vector2(0f, Cells);
            OnWall(c, true, all, new Vector2(0f, WallHeight), wallL);
            OnWall(c, false, all, new Vector2(0f, WallHeight), wallR);
            OnWall(c, true, all, new Vector2(0f, 4f), PixelCanvas.Shade(wallL, 0.86f));
            OnWall(c, false, all, new Vector2(0f, 4f), PixelCanvas.Shade(wallR, 0.86f));
            PixelIso.Checker(c, s_room, Cells, Cells, floorA, floorB);
            Slab(c, floorA);
            Outline(c, PixelCanvas.Shade(wallL, 0.62f));
        }

        private static void Slab(PixelCanvas c, Color32 floor)
        {
            Vector2 o = s_room;
            float n = Cells;
            var left = new[] { PixelIso.P(o, 0f, n), PixelIso.P(o, n, n), PixelIso.P(o, n, n, -6f),
                PixelIso.P(o, 0f, n, -6f) };
            var right = new[] { PixelIso.P(o, n, 0f), PixelIso.P(o, n, n), PixelIso.P(o, n, n, -6f),
                PixelIso.P(o, n, 0f, -6f) };
            c.Poly(left, PixelCanvas.Shade(floor, 0.62f));
            c.Poly(right, PixelCanvas.Shade(floor, 0.46f));
        }

        private static void Outline(PixelCanvas c, Color32 line)
        {
            Vector2 o = s_room;
            float n = Cells;
            Vector2 top = PixelIso.P(o, 0f, 0f, WallHeight);
            PixelIso.Edge(c, top, PixelIso.P(o, 0f, n, WallHeight), line);
            PixelIso.Edge(c, top, PixelIso.P(o, n, 0f, WallHeight), line);
            PixelIso.Edge(c, top, PixelIso.P(o, 0f, 0f), line);
            PixelIso.Edge(c, PixelIso.P(o, 0f, n, WallHeight), PixelIso.P(o, 0f, n), line);
            PixelIso.Edge(c, PixelIso.P(o, n, 0f, WallHeight), PixelIso.P(o, n, 0f), line);
        }

        // ---- 벽에 거는 것 --------------------------------------------------------------------

        private static void Window(PixelCanvas c, bool left, Vector2 g, Vector2 z, Color32 pane)
        {
            Color32 frame = Rgb(0xFFF8EC);
            OnWall(c, left, g, z, frame);
            var gi = new Vector2(g.x + 0.2f, g.y - 0.2f);
            var zi = new Vector2(z.x + 3f, z.y - 3f);
            OnWall(c, left, gi, zi, pane);
            float mg = (g.x + g.y) * 0.5f;
            float mz = (z.x + z.y) * 0.5f;
            OnWall(c, left, new Vector2(mg - 0.07f, mg + 0.07f), zi, frame);
            OnWall(c, left, gi, new Vector2(mz - 1f, mz + 1f), frame);
            OnWall(c, left, new Vector2(gi.x + 0.15f, gi.x + 0.45f), new Vector2(zi.y - 6f, zi.y - 2f), Rgb(0xFFFFFF));
        }

        private static void Picture(PixelCanvas c, bool left, Vector2 g, Vector2 z, Color32 frame, Color32 fill)
        {
            OnWall(c, left, g, z, frame);
            OnWall(c, left, new Vector2(g.x + 0.15f, g.y - 0.15f), new Vector2(z.x + 2f, z.y - 2f), fill);
        }

        // ---- 작은 장식 -----------------------------------------------------------------------

        private static void Plant(PixelCanvas c, float gx, float gy)
        {
            Box(c, gx, gy, 0.7f, 0.7f, 6f, Rgb(0xC8744B));
            Vector2 p = PixelIso.P(s_room, gx + 0.35f, gy + 0.35f, 12f);
            c.Ellipse(p.x, p.y, 5.5f, 6.5f, Rgb(0x4C9A52));
            c.Ellipse(p.x - 4f, p.y + 3f, 3.5f, 4f, Rgb(0x66B866));
            c.Ellipse(p.x + 4f, p.y + 2f, 3.5f, 4.5f, Rgb(0x3E8548));
        }

        // 책장 앞면(왼쪽 면)에 책을 한 줄 꽂아요.
        private static void Books(PixelCanvas c, Rect shelf, float z, int seed)
        {
            Color32[] colors = { Rgb(0xE07A5F), Rgb(0x81B29A), Rgb(0xF2CC8F), Rgb(0x5B8DB8), Rgb(0xB07CC6) };
            Vector2 from = PixelIso.P(s_room, shelf.x + 0.1f, shelf.yMax, z);
            Vector2 to = PixelIso.P(s_room, shelf.xMax - 0.1f, shelf.yMax, z);
            for (int x = Mathf.RoundToInt(from.x); x < Mathf.RoundToInt(to.x); x++)
            {
                float y = from.y + (x - from.x) * 0.5f;
                Color32 color = colors[(x / 2 + seed) % colors.Length];
                c.Rect(x, Mathf.RoundToInt(y) - 6, 1, 6, color);
            }
        }
    }
}
