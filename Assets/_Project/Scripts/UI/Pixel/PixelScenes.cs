using System.Collections.Generic;
using NthLife.Life;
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

        /// <summary>모든 장면 이름이에요 (테스트와 미리보기가 하나씩 돌아요).</summary>
        public static readonly string[] Names =
        {
            "street", "street_work", "home", "home_oneroom", "home_rental", "home_owned", "home_boxes",
            "home_oneroom_boxes", "home_rental_boxes", "home_owned_boxes", "school", "playground", "academy", "company",
            "amusement", "arcade", "cinema", "cafe", "academy_class", "library", "cafe_abroad",
            "dorm", "barracks", "drill", "company_ceo", "lab", "gov_office", "festival", "shop",
        };

        private const string BoxesSuffix = "_boxes";

        private const int Cells = 8;
        private const float WallHeight = 40f;
        private static readonly Vector2 s_room = new Vector2(80f, 62f);
        private static readonly Dictionary<string, Scene> s_scenes = new Dictionary<string, Scene>();
        private static readonly HashSet<string> s_hasSky = new HashSet<string>();
        private static SkyPhase s_drawing = SkyPhase.Day; // 지금 그리는 그림의 시간대
        private static bool s_usedSky; // 지금 그리는 그림이 창밖 하늘을 썼는지
        private static readonly HashSet<string> s_hasSeason = new HashSet<string>();
        private static Season s_season = Season.Spring; // 지금 그리는 그림의 계절
        private static bool s_usedSeason; // 지금 그리는 그림이 잔디·잎 색을 썼는지

        /// <summary>장면 속 지나가는 사람. speed가 0이 아니면 거리 위를 걸어요(spot.y는 길 위 줄 어긋남).</summary>
        public sealed class Person
        {
            public string who;
            public Vector2 spot;
            public float speed;
            public string name; // 얼굴을 정하는 이름 (없으면 장면과 자리 번호)
            public PixelLook look; // 이미 정해진 모습 (카드에 얼굴이 나오는 상사). 없으면 이름으로 정해요
            public string action; // 서 있지 않고 하는 동작 (앉은 학생의 "write"), 없으면 idle
        }

        /// <summary>앉는 책상 앞면 한 벌이에요. seat에 앉은 사람 위에 덮어요 (게시판 3).</summary>
        public sealed class Desk
        {
            public Vector2 seat;
            public Sprite front;
        }

        /// <summary>한 장면의 그림과 서는 자리.</summary>
        public sealed class Scene
        {
            public string name;
            public Sprite back;
            public Vector2 spot;
            public Person[] people;
            public Vector2? seat; // 내가 앉는 자리
            public Desk[] desks;
        }

        /// <summary>
        /// 그 이름의 장면(street, home, school, playground, academy, company, amusement, arcade, cinema, cafe)의 낮 그림이에요.
        /// 모르는 이름이면 null이에요.
        /// </summary>
        public static Scene Find(string name) => Find(name, SkyPhase.Day);

        /// <summary>
        /// 그 시간대의 장면이에요 (달력 개편 1-4). 창밖 하늘이 있는 장면(집·학교·회사·카페)만 하늘색을 바꾼 그림을 따로
        /// 그리고, 거리처럼 창밖 하늘이 없는 장면은 낮 그림을 그대로 돌려줘요. 잔디와 나무가 있는 장면은 계절마다 색이 달라요
        /// (게시판 31). 그림은 장면 이름 + 시간대 + 계절로 기억해요.
        /// </summary>
        public static Scene Find(string name, SkyPhase phase, Season season = Season.Spring)
        {
            Scene plain = Cached(name, SkyPhase.Day, Season.Spring);
            if (plain == null)
            {
                return null;
            }

            return Cached(name, s_hasSky.Contains(name) ? phase : SkyPhase.Day,
                s_hasSeason.Contains(name) ? season : Season.Spring);
        }

        private static Scene Cached(string name, SkyPhase phase, Season season)
        {
            if (name == null)
            {
                return null;
            }

            string key = name + "/" + phase + "/" + season;
            if (s_scenes.TryGetValue(key, out Scene hit) && hit.back != null)
            {
                return hit;
            }

            Scene made = Make(name, phase, season);
            if (made != null)
            {
                s_scenes[key] = made;
            }

            return made;
        }

        // 그 시간대의 하늘색, 그 계절의 잔디색으로 그려요. 하늘과 잔디를 쓴 장면을 적어 두어 다른 그림을 만들지 정해요.
        private static Scene Make(string name, SkyPhase phase, Season season)
        {
            s_drawing = phase;
            s_season = season;
            s_usedSky = s_usedSeason = false;
            try
            {
                Scene made = Make(name);
                Note(s_hasSky, name, s_usedSky);
                Note(s_hasSeason, name, s_usedSeason);
                return made;
            }
            finally
            {
                s_drawing = SkyPhase.Day;
                s_season = Season.Spring;
            }
        }

        private static void Note(HashSet<string> names, string name, bool used)
        {
            if (used)
            {
                names.Add(name);
            }
        }

        private static Scene Make(string name)
        {
            switch (name)
            {
                case "street": return Street(false);
                case "street_work": return Street(true);
                case "school": return School();
                case "playground": return Playground();
                case "academy": return Academy();
                case "academy_class": return AcademyClass();
                case "library": return Library();
                case "cafe_abroad": return CafeAbroad();
                case "dorm": return Dorm();
                case "barracks": return Barracks();
                case "drill": return Drill();
                case "company": return Company();
                case "company_ceo": return CompanyCeo();
                case "lab": return Lab();
                case "gov_office": return GovOffice();
                case "festival": return Festival();
                case "shop": return Shop();
                default: return IsHome(name) ? HomeRoom(name) : Outing(name);
            }
        }

        private static Scene Outing(string name)
        {
            switch (name)
            {
                case "amusement": return Amusement();
                case "arcade": return Arcade();
                case "cinema": return Cinema();
                case "cafe": return Cafe();
                default: return null;
            }
        }

        // ---- 공통 ----------------------------------------------------------------------------

        private static Color32 Rgb(int rgb) => PixelCanvas.Rgb(rgb);

        // 창밖 하늘색. 낮은 그림 그대로, 저녁·밤·새벽은 제안값이에요 (달력 개편 1-4).
        private static Color32 WindowSky() => Sky(0xBFE3F0);

        // 회사 창밖(빌딩 뒤) 하늘색.
        private static Color32 OfficeSky() => Sky(0xA9D4F5);

        private static Color32 Sky(int day)
        {
            s_usedSky = true;
            switch (s_drawing)
            {
                case SkyPhase.Evening: return Rgb(0xF6B98A);
                case SkyPhase.Night: return Rgb(0x2B3566);
                case SkyPhase.Dawn: return Rgb(0xF3B7C3);
                default: return Rgb(day);
            }
        }

        // 계절마다 다른 색 (봄은 원래 그림 색, 나머지는 초안, 게시판 31).
        private static Color32 Seasonal(int spring, int summer, int autumn, int winter)
        {
            s_usedSeason = true;
            switch (s_season)
            {
                case Season.Summer: return Rgb(summer);
                case Season.Autumn: return Rgb(autumn);
                case Season.Winter: return Rgb(winter);
                default: return Rgb(spring);
            }
        }

        private static Color32 Lawn() => Seasonal(0x9ED985, 0x7CC867, 0xD9C27A, 0xEEF4F7);

        private static Color32 LawnDark() => Seasonal(0x92CF7B, 0x70BC5C, 0xCFB66C, 0xE1EAF0);

        private static Color32 Leaf() => Seasonal(0x4F9E44, 0x3A8A38, 0xD9822B, 0xC4D3DC);

        private static Color32 LeafLight() => Seasonal(0x66B856, 0x4FA548, 0xEDA23E, 0xF4F9FB);

        private static Color32 LeafDark() => Seasonal(0x3F8338, 0x2E702E, 0xB8621F, 0xA5B8C4);

        private static Vector2 Norm(Vector2 px) => new Vector2(px.x / Size, 1f - px.y / Size);

        private static Vector2 Cell(float gx, float gy) => Norm(PixelIso.P(s_room, gx, gy));

        private static Person Folk(string who, float gx, float gy) => new Person { who = who, spot = Cell(gx, gy) };

        private static Scene Finish(string name, PixelCanvas canvas, Vector2 spot, params Person[] people)
        {
            return new Scene { name = name, back = Picture(canvas, name), spot = spot, people = people };
        }

        private static Sprite Picture(PixelCanvas canvas, string name)
        {
            Texture2D texture = canvas.ToTexture(name);
            var sprite = Sprite.Create(texture, new Rect(0f, 0f, Size, Size), new Vector2(0.5f, 0.5f), 100f);
            sprite.name = name;
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }

        // 내가 앉는 책상이 있는 장면: (gx, gy)는 앉았을 때의 발끝 칸이에요. 책상 앞면(desks)은 사람 위에 덮어요 (게시판 3).
        private static Scene Seated(Scene scene, List<Desk> desks, float gx, float gy)
        {
            scene.seat = Cell(gx, gy);
            scene.desks = desks.ToArray();
            return scene;
        }

        private static Person Pupil(string who, float gx, float gy) =>
            new Person { who = who, spot = Cell(gx, gy), action = "write" };

        // 책상과 의자 한 벌. 사람은 (gx, gy)에 앉고 책상은 그 앞, 의자는 뒤예요. desks가 있으면 책상 앞면을 따로 만들어요.
        private static void SeatDesk(PixelCanvas c, List<Desk> desks, float gx, float gy, bool laptop = false)
        {
            Box(c, gx - 0.4f, gy - 0.75f, 0.8f, 0.2f, 14f, Rgb(0x7A5A40));
            Box(c, gx - 0.4f, gy - 0.55f, 0.8f, 0.6f, 5f, Rgb(0x8C6A4A));
            DeskTop(c, gx, gy, laptop);
            if (desks != null)
            {
                var front = new PixelCanvas(Size, Size);
                DeskTop(front, gx, gy, laptop);
                desks.Add(new Desk { seat = Cell(gx, gy), front = Picture(front, "desk") });
            }
        }

        private static void DeskTop(PixelCanvas c, float gx, float gy, bool laptop)
        {
            Box(c, gx - 0.65f, gy + 0.35f, 1.3f, 0.8f, 9f, Rgb(0xD7B07E));
            if (!laptop)
            {
                Atop(c, 9f, new Rect(gx - 0.2f, gy + 0.55f, 0.5f, 0.4f), 1f, Rgb(0xF4F5F7));
                return;
            }

            Atop(c, 9f, new Rect(gx - 0.3f, gy + 0.5f, 0.6f, 0.4f), 1f, Rgb(0xAEB5BD));
            Atop(c, 10f, new Rect(gx - 0.3f, gy + 0.86f, 0.6f, 0.08f), 3f, Rgb(0x59636B));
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

        // 두 벽과 바둑판 바닥, 바닥 두께, 벽 윗선을 그려요. 원룸은 n칸이 더 작아요.
        private static void Shell(PixelCanvas c, Color32 bg, Color32 wallL, Color32 wallR, Color32 floorA,
            Color32 floorB, int n = Cells)
        {
            c.Rect(0, 0, Size, Size, bg);
            var all = new Vector2(0f, n);
            OnWall(c, true, all, new Vector2(0f, WallHeight), wallL);
            OnWall(c, false, all, new Vector2(0f, WallHeight), wallR);
            OnWall(c, true, all, new Vector2(0f, 4f), PixelCanvas.Shade(wallL, 0.86f));
            OnWall(c, false, all, new Vector2(0f, 4f), PixelCanvas.Shade(wallR, 0.86f));
            PixelIso.Checker(c, s_room, n, n, floorA, floorB);
            Slab(c, floorA, n);
            Outline(c, PixelCanvas.Shade(wallL, 0.62f), n);
        }

        private static void Slab(PixelCanvas c, Color32 floor, float n = Cells)
        {
            Vector2 o = s_room;
            var left = new[] { PixelIso.P(o, 0f, n), PixelIso.P(o, n, n), PixelIso.P(o, n, n, -6f),
                PixelIso.P(o, 0f, n, -6f) };
            var right = new[] { PixelIso.P(o, n, 0f), PixelIso.P(o, n, n), PixelIso.P(o, n, n, -6f),
                PixelIso.P(o, n, 0f, -6f) };
            c.Poly(left, PixelCanvas.Shade(floor, 0.62f));
            c.Poly(right, PixelCanvas.Shade(floor, 0.46f));
        }

        private static void Outline(PixelCanvas c, Color32 line, float n)
        {
            Vector2 o = s_room;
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
