using System.Collections.Generic;
using NthLife.Life;
using UnityEngine;

namespace NthLife.UI
{
    // 놀러가기 장소 (결정 310): 거리의 놀이동산 입구, 그리고 가는 곳 네 군데(놀이공원·오락실·영화관·카페).
    // 거리 건물 그림 한 장을 잘라 아래 버튼 그림으로도 써요.
    public static partial class PixelScenes
    {
        private const int IconWidth = 30;
        private const int IconHeight = 48;
        private const int TowerIconHeight = 62; // 회사 건물은 높아서 지붕까지 담아요 (게시판 8)
        private static readonly Dictionary<string, Sprite> s_icons = new Dictionary<string, Sprite>();

        /// <summary>
        /// 거리(street, street_work) 건물(0~4)을 잘라 만든 아래 버튼 그림. 거리가 안 그려졌으면 null.
        /// </summary>
        public static Sprite StopIcon(int stop, string name = "street")
        {
            string key = name + stop;
            if (s_icons.TryGetValue(key, out Sprite hit) && hit != null)
            {
                return hit;
            }

            Scene street = Find(name);
            if (street == null)
            {
                return null;
            }

            Rect rect = IconRect(stop, name);
            Sprite icon = Sprite.Create(street.back.texture, rect, new Vector2(0.5f, 0.5f), 100f);
            icon.name = "거리 건물 " + stop;
            icon.hideFlags = HideFlags.HideAndDontSave;
            s_icons[key] = icon;
            return icon;
        }

        // 버튼 그림으로 자를 자리예요. 탑은 높아서 지붕까지 담아요.
        private static Rect IconRect(int stop, string name)
        {
            float x = s_stops[stop] - IconWidth / 2f;
            bool tower = name == "street_work" && stop == 1;
            int height = tower ? TowerIconHeight : IconHeight;
            float top = Mathf.Clamp(Lane(s_stops[stop]) - 45f - IconHeight / 2f, 0f, Size - height);
            top = tower ? 2f : top;
            return new Rect(Mathf.Clamp(x, 0f, Size - IconWidth), Size - top - height, IconWidth, height);
        }

        // ---- 거리의 놀이동산 입구 ------------------------------------------------------------

        private static void Funhouse(PixelCanvas c, int place)
        {
            Vector2 o = Origin(place, 1.8f);
            PixelIso.Box(c, o, new Rect(0f, 0f, 1.8f, 1.8f), 24f, Rgb(0xE87BA6), Rgb(0xF9C6D9), Rgb(0xC9708F));
            Door(c, o, 1.8f, 0.6f, Rgb(0x8A3F62));
            for (int k = 0; k < 6; k++)
            {
                var span = new Vector2(0.1f + k * 0.27f, 0.1f + (k + 1) * 0.27f);
                PixelIso.FaceLeft(c, o, 1.8f, span, new Vector2(15f, 20f), k % 2 == 0 ? Rgb(0xE4572E) : Rgb(0xFFFFFF));
            }

            Vector2 hub = PixelIso.P(o, 0.9f, 0.9f, 24f) + Vector2.down * 15f;
            Wheel(c, hub, 13f, Rgb(0xF2C14E));
            Balloons(c, PixelIso.P(o, 1.8f, 1.5f) + Vector2.right * 9f);
        }

        // 관람차: 테두리, 바퀴살, 곤돌라, 다리. 중심 hub 반지름 r.
        private static void Wheel(PixelCanvas c, Vector2 hub, float r, Color32 rim)
        {
            const int n = 12;
            Color32[] cars = { Rgb(0xE4572E), Rgb(0x3F86C9), Rgb(0x81B29A), Rgb(0xF2CC8F) };
            for (int i = 0; i < n; i++)
            {
                Vector2 a = Spoke(hub, r, i, n);
                Vector2 b = Spoke(hub, r, i + 1, n);
                PixelIso.Edge(c, a, b, rim);
                PixelIso.Edge(c, a + Vector2.up, b + Vector2.up, rim);
                if (i < n / 2)
                {
                    PixelIso.Edge(c, a, Spoke(hub, r, i + n / 2, n), PixelCanvas.Shade(rim, 0.8f));
                }
            }

            for (int i = 0; i < n; i += 2)
            {
                Vector2 p = Spoke(hub, r, i, n);
                c.Ellipse(p.x, p.y + 2f, 2f, 2f, cars[(i / 2) % cars.Length]);
            }

            PixelIso.Edge(c, hub, hub + new Vector2(-r * 0.4f, r + 4f), Rgb(0x8C6A4A));
            PixelIso.Edge(c, hub, hub + new Vector2(r * 0.4f, r + 4f), Rgb(0x8C6A4A));
            c.Ellipse(hub.x, hub.y, 2f, 2f, Rgb(0xFFFFFF));
        }

        private static Vector2 Spoke(Vector2 hub, float r, int i, int n)
        {
            float a = Mathf.PI * 2f * i / n;
            return hub + new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r);
        }

        // 풍선 한 묶음 (at이 묶은 곳).
        private static void Balloons(PixelCanvas c, Vector2 at)
        {
            Color32[] colors = { Rgb(0xE4572E), Rgb(0x3F86C9), Rgb(0xF2C14E) };
            for (int i = 0; i < colors.Length; i++)
            {
                var top = new Vector2(at.x + (i - 1) * 4f, at.y - 16f - (i % 2) * 3f);
                PixelIso.Edge(c, at, top, Rgb(0xFFFFFF));
                c.Ellipse(top.x, top.y - 2f, 3.2f, 4f, colors[i]);
                c.Set(Mathf.RoundToInt(top.x) - 1, Mathf.RoundToInt(top.y) - 4, Rgb(0xFFFFFF));
            }
        }

        // ---- 놀이공원 ------------------------------------------------------------------------

        private static Scene Amusement()
        {
            var c = new PixelCanvas(Size, Size);
            c.Rect(0, 0, Size, Size, Rgb(0xC4E9F6));
            Clouds(c);
            Wheel(c, new Vector2(80f, 34f), 24f, Rgb(0xF2C14E));
            PixelIso.Checker(c, s_room, Cells, Cells, Lawn(), LawnDark());
            Slab(c, Lawn());
            Fence(c);
            Rug(c, new Rect(2.4f, 2.6f, 3f, 3f), Rgb(0xE6CC85), Rgb(0xF3E2AC));
            Box(c, 0.8f, 6f, 1.6f, 1.1f, 16f, Rgb(0xF6F0D8));
            Stripes(c, 7.1f, new Vector2(0.8f, 2.4f), new Vector2(10f, 16f));
            Carousel(c);
            Balloons(c, PixelIso.P(s_room, 1.6f, 4.2f));
            return Finish("amusement", c, Cell(3.4f, 3.8f), Folk("peer", 7f, 5f), Folk("peer2", 3f, 6.4f));
        }

        // 빨강·흰 줄무늬 앞면 (왼쪽 면).
        private static void Stripes(PixelCanvas c, float gyPlane, Vector2 gx, Vector2 z)
        {
            int n = 6;
            float step = (gx.y - gx.x) / n;
            for (int k = 0; k < n; k++)
            {
                var span = new Vector2(gx.x + k * step, gx.x + (k + 1) * step);
                PixelIso.FaceLeft(c, s_room, gyPlane, span, z, k % 2 == 0 ? Rgb(0xE4572E) : Rgb(0xFFFFFF));
            }
        }

        private static void Carousel(PixelCanvas c)
        {
            Box(c, 5f, 1.6f, 2.2f, 2.2f, 4f, Rgb(0xE6CC85));
            Box(c, 5.95f, 2.55f, 0.3f, 0.3f, 30f, Rgb(0xF2C14E));
            Box(c, 5.2f, 2.9f, 0.5f, 0.45f, 10f, Rgb(0xFFFFFF));
            Box(c, 6.5f, 2.7f, 0.5f, 0.45f, 10f, Rgb(0xF9C6D9));
            Box(c, 5.7f, 3.35f, 0.5f, 0.45f, 10f, Rgb(0xBFE3F0));
            Vector2 p = PixelIso.P(s_room, 6.1f, 2.7f, 34f);
            c.Ellipse(p.x, p.y, 22f, 6f, Rgb(0xE4572E));
            c.Poly(new[] { new Vector2(p.x - 20f, p.y), new Vector2(p.x + 20f, p.y), new Vector2(p.x, p.y - 14f) },
                Rgb(0xE4572E));
            c.Poly(new[] { new Vector2(p.x - 7f, p.y), new Vector2(p.x + 7f, p.y), new Vector2(p.x, p.y - 14f) },
                Rgb(0xFFFFFF));
            c.Ellipse(p.x, p.y - 15f, 2f, 2f, Rgb(0xF2C14E));
        }

        // ---- 오락실 --------------------------------------------------------------------------

        private static Scene Arcade()
        {
            var c = new PixelCanvas(Size, Size);
            Shell(c, Rgb(0x2E2A4F), Rgb(0x3B3566), Rgb(0x2F2A58), Rgb(0x4B4478), Rgb(0x403A6B));
            var all = new Vector2(0f, Cells);
            OnWall(c, true, all, new Vector2(34f, 36f), Rgb(0x4DE1E8));
            OnWall(c, false, all, new Vector2(34f, 36f), Rgb(0xFF5CA8));
            Picture(c, true, new Vector2(1.6f, 3.4f), new Vector2(14f, 30f), Rgb(0xFFD166), Rgb(0x7B4BC4));
            Picture(c, true, new Vector2(4.4f, 6.2f), new Vector2(14f, 30f), Rgb(0x4DE1E8), Rgb(0xE4572E));
            Rug(c, new Rect(3.2f, 3.2f, 3.2f, 3f), Rgb(0xFF5CA8), Rgb(0x6B3FA0));
            int[] bodies = { 0xE4572E, 0x3F86C9, 0x7B4BC4, 0xF2C14E };
            for (int i = 0; i < bodies.Length; i++)
            {
                Cabinet(c, 1f + i * 1.5f, 0.3f, Rgb(bodies[i]));
            }

            Claw(c, 0.3f, 3.6f);
            return Finish("arcade", c, Cell(4.8f, 4.4f), Folk("peer", 2.4f, 5.2f), Folk("peer2", 7f, 3.2f));
        }

        // 오락기: 몸통, 까만 화면과 연두 불빛, 버튼.
        private static void Cabinet(PixelCanvas c, float gx, float gy, Color32 body)
        {
            Box(c, gx, gy, 1f, 0.9f, 26f, body);
            float plane = gy + 0.9f;
            PixelIso.FaceLeft(c, s_room, plane, new Vector2(gx + 0.12f, gx + 0.88f), new Vector2(14f, 23f), Rgb(0x0E0E22));
            PixelIso.FaceLeft(c, s_room, plane, new Vector2(gx + 0.2f, gx + 0.8f), new Vector2(15f, 22f), Rgb(0x6BFFB8));
            PixelIso.FaceLeft(c, s_room, plane, new Vector2(gx + 0.2f, gx + 0.8f), new Vector2(9f, 11f), Rgb(0xFFD166));
        }

        // 인형 뽑기 기계.
        private static void Claw(PixelCanvas c, float gx, float gy)
        {
            Box(c, gx, gy, 1.4f, 1.4f, 34f, Rgb(0xE07A5F));
            float plane = gx + 1.4f;
            PixelIso.FaceRight(c, s_room, plane, new Vector2(gy + 0.12f, gy + 1.28f), new Vector2(12f, 30f), Rgb(0xBFE3F0));
            PixelIso.FaceRight(c, s_room, plane, new Vector2(gy + 0.2f, gy + 0.5f), new Vector2(12f, 17f), Rgb(0xF9C6D9));
            PixelIso.FaceRight(c, s_room, plane, new Vector2(gy + 0.6f, gy + 0.9f), new Vector2(12f, 16f), Rgb(0xF2C14E));
            PixelIso.FaceRight(c, s_room, plane, new Vector2(gy + 0.64f, gy + 0.68f), new Vector2(20f, 30f), Rgb(0x8C6A4A));
        }

        // ---- 영화관 --------------------------------------------------------------------------

        private static Scene Cinema()
        {
            var c = new PixelCanvas(Size, Size);
            Shell(c, Rgb(0x3A1F2B), Rgb(0x5A2434), Rgb(0x4A1D2A), Rgb(0x7A3140), Rgb(0x6C2A38));
            OnWall(c, true, new Vector2(1f, 7f), new Vector2(8f, 35f), Rgb(0xCFA84A));
            OnWall(c, true, new Vector2(1.3f, 6.7f), new Vector2(10f, 33f), Rgb(0xEAF4FF));
            OnWall(c, true, new Vector2(2.2f, 4.2f), new Vector2(16f, 27f), Rgb(0x7FB6D9));
            OnWall(c, true, new Vector2(4.6f, 5.6f), new Vector2(23f, 30f), Rgb(0xFFD166));
            OnWall(c, true, new Vector2(0.4f, 0.9f), new Vector2(4f, 36f), Rgb(0xB02A3A));
            OnWall(c, true, new Vector2(7.1f, 7.6f), new Vector2(4f, 36f), Rgb(0xB02A3A));
            Picture(c, false, new Vector2(2f, 3.2f), new Vector2(16f, 32f), Rgb(0xFFD166), Rgb(0x5B8DB8));
            Picture(c, false, new Vector2(3.8f, 5f), new Vector2(16f, 32f), Rgb(0xFFD166), Rgb(0xE07A5F));
            Popcorn(c, 6f, 0.3f);
            Seats(c);
            return Finish("cinema", c, Cell(3.6f, 4.2f), Folk("peer", 5.6f, 2.4f), Folk("female_worker", 2.4f, 6f));
        }

        // 팝콘 가게 (줄무늬 앞면과 팝콘통).
        private static void Popcorn(PixelCanvas c, float gx, float gy)
        {
            Box(c, gx, gy, 1.5f, 1f, 16f, Rgb(0xF2C14E));
            Stripes(c, gy + 1f, new Vector2(gx, gx + 1.5f), new Vector2(0f, 16f));
            Atop(c, 16f, new Rect(gx + 0.4f, gy + 0.3f, 0.5f, 0.5f), 7f, Rgb(0xFFFFFF));
            Atop(c, 23f, new Rect(gx + 0.4f, gy + 0.3f, 0.5f, 0.5f), 2f, Rgb(0xFFF1B8));
        }

        // 좌석: 앞(화면 쪽)에서 먼 줄부터 그려요. 두 줄, 가운데에 통로.
        private static void Seats(PixelCanvas c)
        {
            var spots = new System.Collections.Generic.List<Vector2>();
            foreach (float gx in new[] { 2.4f, 4.6f })
            {
                foreach (float gy in new[] { 1.4f, 2.6f, 5f, 6.2f })
                {
                    spots.Add(new Vector2(gx, gy));
                }
            }

            spots.Sort((a, b) => (a.x + a.y).CompareTo(b.x + b.y));
            foreach (Vector2 s in spots)
            {
                Box(c, s.x, s.y, 0.9f, 0.9f, 6f, Rgb(0xC8323F));
                Box(c, s.x + 0.65f, s.y, 0.25f, 0.9f, 14f, Rgb(0x9C2430));
            }
        }

        // ---- 카페 ----------------------------------------------------------------------------

        private static Scene Cafe()
        {
            var c = new PixelCanvas(Size, Size);
            Shell(c, Rgb(0xFBEFE0), Rgb(0xF7DCC8), Rgb(0xF0C9B0), Rgb(0xC98F62), Rgb(0xBD8357));
            Window(c, true, new Vector2(2.4f, 5.2f), new Vector2(14f, 33f), WindowSky());
            Menu(c);
            Counter(c);
            Rug(c, new Rect(2.2f, 3f, 3.6f, 3.2f), Rgb(0xE6B8A2), Rgb(0xF3D3C1));
            Table(c, 3f, 3.4f);
            Table(c, 5.2f, 5.2f);
            Plant(c, 0.5f, 6.8f);
            return Finish("cafe", c, Cell(2f, 5.2f), Folk("female_worker", 4.6f, 2.6f), Folk("peer", 6.2f, 6.8f));
        }

        // 오른쪽 벽의 메뉴 칠판과 컵 선반.
        private static void Menu(PixelCanvas c)
        {
            OnWall(c, false, new Vector2(2.2f, 5f), new Vector2(20f, 34f), Rgb(0x6B4A35));
            OnWall(c, false, new Vector2(2.35f, 4.85f), new Vector2(22f, 32f), Rgb(0x2F3B36));
            OnWall(c, false, new Vector2(2.7f, 4.2f), new Vector2(28f, 29f), Rgb(0xE8F1E4));
            OnWall(c, false, new Vector2(2.7f, 3.6f), new Vector2(25f, 26f), Rgb(0xE8F1E4));
            OnWall(c, false, new Vector2(5.4f, 7.6f), new Vector2(22f, 23f), Rgb(0xB77746));
            int[] cups = { 0xE07A5F, 0x81B29A, 0xF2CC8F, 0x5B8DB8 };
            for (int i = 0; i < cups.Length; i++)
            {
                OnWall(c, false, new Vector2(5.6f + i * 0.5f, 5.9f + i * 0.5f), new Vector2(23f, 27f), Rgb(cups[i]));
            }
        }

        // 카운터: 나무 판, 커피 머신, 컵, 케이크.
        private static void Counter(PixelCanvas c)
        {
            Box(c, 0.9f, 0.2f, 4f, 1.2f, 14f, Rgb(0xD9A06B));
            Atop(c, 14f, new Rect(1.2f, 0.4f, 0.9f, 0.7f), 8f, Rgb(0xAEB5BD));
            Atop(c, 14f, new Rect(2.6f, 0.5f, 0.4f, 0.4f), 3f, Rgb(0xFFFFFF));
            Atop(c, 14f, new Rect(3.5f, 0.4f, 0.9f, 0.7f), 6f, Rgb(0xF9C6D9));
        }

        // 둥근 느낌의 작은 탁자와 의자 둘.
        private static void Table(PixelCanvas c, float gx, float gy)
        {
            Box(c, gx - 0.8f, gy + 0.2f, 0.6f, 0.6f, 5f, Rgb(0xE07A5F));
            Box(c, gx, gy, 1.1f, 1.1f, 8f, Rgb(0xF5E6D3));
            Box(c, gx + 0.25f, gy + 1.4f, 0.6f, 0.6f, 5f, Rgb(0xE07A5F));
            Atop(c, 8f, new Rect(gx + 0.4f, gy + 0.4f, 0.3f, 0.3f), 3f, Rgb(0xFFFFFF));
        }
    }
}
