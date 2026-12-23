using System.Collections.Generic;
using UnityEngine;

namespace NthLife.UI
{
    // 방 네 개: 학교, 놀이터, 학원·체육관, 회사 (결정 305). 집은 PixelScenes.Homes.cs예요. 가구는 먼 것(gx+gy가 작은 것)부터 그려요.
    public static partial class PixelScenes
    {
        // ---- 학교 ----------------------------------------------------------------------------

        private static Scene School()
        {
            var c = new PixelCanvas(Size, Size);
            Shell(c, Rgb(0xEAF3E2), Rgb(0xE3EFE0), Rgb(0xD2E3D0), Rgb(0xEAD7AC), Rgb(0xDFC999));
            Blackboard(c);
            Window(c, false, new Vector2(1.6f, 3.6f), new Vector2(14f, 33f), WindowSky());
            Window(c, false, new Vector2(4.4f, 6.4f), new Vector2(14f, 33f), WindowSky());
            Picture(c, false, new Vector2(7f, 7.8f), new Vector2(22f, 32f), Rgb(0xE07A5F), Rgb(0xFFFFFF));
            return Classroom("school", c, "female_worker");
        }

        // 교실 자리: 선생님은 칠판 앞에 서고, 나와 다른 학생은 책상 뒤에 앉아요 (게시판 3).
        private static Scene Classroom(string name, PixelCanvas c, string teacher)
        {
            var desks = new List<Desk>();
            SeatDesk(c, null, 3.4f, 1.2f);
            SeatDesk(c, desks, 5.6f, 3f);
            SeatDesk(c, null, 6.8f, 1.2f);
            SeatDesk(c, desks, 4.2f, 5f);
            Plant(c, 7f, 6.9f);
            Scene room = Finish(name, c, Cell(4.4f, 4.4f), Pupil("peer", 5.6f, 3f), Folk(teacher, 1.2f, 4.6f));
            return Seated(room, desks, 4.2f, 5f);
        }

        // ---- 학원 교실·도서관 ----------------------------------------------------------------

        private static Scene AcademyClass()
        {
            var c = new PixelCanvas(Size, Size);
            Shell(c, Rgb(0xFBEFD9), Rgb(0xF7E6CC), Rgb(0xEBD3B0), Rgb(0xC9D5E5), Rgb(0xBCC9DC));
            OnWall(c, true, new Vector2(1.2f, 6.2f), new Vector2(11f, 34f), Rgb(0x8E99A8));
            OnWall(c, true, new Vector2(1.4f, 6f), new Vector2(13f, 32f), Rgb(0xFBFDFF));
            OnWall(c, true, new Vector2(1.9f, 4.4f), new Vector2(26f, 27f), Rgb(0x3F6EA5));
            OnWall(c, true, new Vector2(1.9f, 3.4f), new Vector2(21f, 22f), Rgb(0xD9604C));
            Window(c, false, new Vector2(2f, 4.4f), new Vector2(14f, 33f), WindowSky());
            Picture(c, false, new Vector2(5.4f, 7f), new Vector2(16f, 32f), Rgb(0x5B8DB8), Rgb(0xFFF3C4));
            return Classroom("academy_class", c, "male_worker");
        }

        private static Scene Library()
        {
            var c = new PixelCanvas(Size, Size);
            var desks = new List<Desk>();
            Shell(c, Rgb(0xEFE6D8), Rgb(0xE6DAC6), Rgb(0xD6C7AE), Rgb(0xA97B55), Rgb(0x9F724D));
            Window(c, true, new Vector2(3f, 5f), new Vector2(18f, 34f), WindowSky());
            Shelf(c, new Rect(0.2f, 0.4f, 0.8f, 2.2f));
            Shelf(c, new Rect(1.4f, 0.2f, 2.2f, 0.8f));
            Shelf(c, new Rect(4f, 0.2f, 2.2f, 0.8f));
            Shelf(c, new Rect(0.2f, 5.4f, 0.8f, 2.2f));
            SeatDesk(c, desks, 5.6f, 3f);
            SeatDesk(c, desks, 4.2f, 5f, true);
            Scene room = Finish("library", c, Cell(2.4f, 6.4f), Pupil("peer2", 5.6f, 3f));
            return Seated(room, desks, 4.2f, 5f);
        }

        private static void Shelf(PixelCanvas c, Rect at)
        {
            Box(c, at.x, at.y, at.width, at.height, 30f, Rgb(0x8A5A3B));
            Books(c, at, 20f, 1);
            Books(c, at, 10f, 3);
        }

        private static void Blackboard(PixelCanvas c)
        {
            OnWall(c, true, new Vector2(1.2f, 6.8f), new Vector2(11f, 34f), Rgb(0x9B6B43));
            OnWall(c, true, new Vector2(1.4f, 6.6f), new Vector2(13f, 32f), Rgb(0x3F7D5B));
            OnWall(c, true, new Vector2(1.9f, 4.4f), new Vector2(26f, 27f), Rgb(0xE8F1E4));
            OnWall(c, true, new Vector2(1.9f, 3.4f), new Vector2(21f, 22f), Rgb(0xE8F1E4));
            OnWall(c, true, new Vector2(5f, 5.8f), new Vector2(15f, 17f), Rgb(0xF2CC8F));
        }

        // ---- 놀이터 --------------------------------------------------------------------------

        private static Scene Playground()
        {
            var c = new PixelCanvas(Size, Size);
            c.Rect(0, 0, Size, Size, Rgb(0xC4E9F6));
            Clouds(c);
            PixelIso.Checker(c, s_room, Cells, Cells, Lawn(), LawnDark());
            Slab(c, Lawn());
            Fence(c);
            Rug(c, new Rect(4.4f, 4.4f, 3.2f, 3.2f), Rgb(0xE6CC85), Rgb(0xF3E2AC));
            Slide(c);
            Tree(c, 6.2f, 1.2f);
            Box(c, 0.8f, 6.3f, 2f, 0.7f, 5f, Rgb(0xC98B55));
            Ball(c, 3.6f, 4.9f);
            return Finish("playground", c, Cell(3.5f, 3.2f), Folk("peer", 6.4f, 3.6f), Folk("peer2", 2.2f, 5.2f));
        }

        private static void Clouds(PixelCanvas c)
        {
            var white = Rgb(0xFFFFFF);
            c.Ellipse(28f, 18f, 12f, 5f, white);
            c.Ellipse(36f, 14f, 8f, 5f, white);
            c.Ellipse(124f, 12f, 13f, 5f, white);
            c.Ellipse(116f, 9f, 7f, 4f, white);
        }

        private static void Fence(PixelCanvas c)
        {
            var all = new Vector2(0f, Cells);
            Color32 wood = Rgb(0xC98B55);
            OnWall(c, true, all, new Vector2(7f, 9f), wood);
            OnWall(c, false, all, new Vector2(7f, 9f), PixelCanvas.Shade(wood, 0.8f));
            for (int k = 0; k <= Cells; k++)
            {
                OnWall(c, true, new Vector2(k - 0.12f, k + 0.12f), new Vector2(0f, 12f), Rgb(0xA9693F));
                OnWall(c, false, new Vector2(k - 0.12f, k + 0.12f), new Vector2(0f, 12f), Rgb(0x8C5632));
            }
        }

        private static void Slide(PixelCanvas c)
        {
            Vector2 o = s_room;
            c.Poly(new[] { PixelIso.P(o, 1f, 2f, 22f), PixelIso.P(o, 1.8f, 2f, 22f), PixelIso.P(o, 1.8f, 4.6f, 2f),
                PixelIso.P(o, 1f, 4.6f, 2f) }, Rgb(0xFFD166));
            c.Poly(new[] { PixelIso.P(o, 1f, 2f, 22f), PixelIso.P(o, 1f, 4.6f, 2f), PixelIso.P(o, 1f, 4.6f, 0f),
                PixelIso.P(o, 1f, 2f, 0f) }, Rgb(0xD9A93A));
            Box(c, 1f, 1.2f, 0.8f, 0.8f, 22f, Rgb(0xE4572E));
        }

        private static void Tree(PixelCanvas c, float gx, float gy)
        {
            Box(c, gx + 0.1f, gy + 0.1f, 0.4f, 0.4f, 18f, Rgb(0x8A5A3B));
            Vector2 p = PixelIso.P(s_room, gx + 0.3f, gy + 0.3f, 30f);
            c.Ellipse(p.x, p.y, 15f, 13f, Leaf());
            c.Ellipse(p.x - 3f, p.y - 3f, 10f, 8f, LeafLight());
            c.Ellipse(p.x + 7f, p.y + 4f, 6f, 5f, LeafDark());
        }

        private static void Ball(PixelCanvas c, float gx, float gy)
        {
            Vector2 p = PixelIso.P(s_room, gx, gy, 3f);
            c.Ellipse(p.x, p.y, 3.5f, 3.5f, Rgb(0xE4572E));
            c.Ellipse(p.x + 1f, p.y + 1f, 2f, 2f, Rgb(0xC03F1C));
            c.Set(Mathf.RoundToInt(p.x) - 2, Mathf.RoundToInt(p.y) - 2, Rgb(0xFFB59E));
        }

        // ---- 학교 축제 (게시판 3-1-4) ----------------------------------------------------------

        // 내 가게예요 (게시판 13): 메뉴판, 선반의 병, 계산대, 손님 탁자와 손님 하나. 종류 셋이 같은 가게예요.
        private static Scene Shop()
        {
            var c = new PixelCanvas(Size, Size);
            Shell(c, Rgb(0xF3E1C7), Rgb(0xF8E9D2), Rgb(0xE9D2B0), Rgb(0xC9A377), Rgb(0xBD976B));
            OnWall(c, true, new Vector2(1.2f, 4.4f), new Vector2(13f, 34f), Rgb(0x8A5A3B));
            OnWall(c, true, new Vector2(1.4f, 4.2f), new Vector2(15f, 32f), Rgb(0x2F5D50));
            OnWall(c, true, new Vector2(1.9f, 3.8f), new Vector2(26f, 27f), Rgb(0xF4F0E6));
            OnWall(c, true, new Vector2(1.9f, 3.2f), new Vector2(21f, 22f), Rgb(0xF4F0E6));
            OnWall(c, true, new Vector2(4.9f, 7.2f), new Vector2(17f, 19f), Rgb(0x8A5A3B));
            Picture(c, true, new Vector2(5.1f, 5.6f), new Vector2(19f, 25f), Rgb(0xF2F4F8), Rgb(0xF2C14E));
            Picture(c, true, new Vector2(5.9f, 6.4f), new Vector2(19f, 27f), Rgb(0xF2F4F8), Rgb(0xD9604C));
            Picture(c, true, new Vector2(6.6f, 7.1f), new Vector2(19f, 24f), Rgb(0xF2F4F8), Rgb(0x4FB6A5));
            Window(c, false, new Vector2(1.6f, 3.6f), new Vector2(14f, 33f), OfficeSky());
            Box(c, 0.3f, 1.4f, 1.1f, 3.2f, 11f, Rgb(0xB5503C)); // 계산대
            Atop(c, 11f, new Rect(0.5f, 1.8f, 0.6f, 0.6f), 6f, Rgb(0x8E99A8));
            Atop(c, 11f, new Rect(0.6f, 3.4f, 0.5f, 0.5f), 4f, Rgb(0xF6D5CC));
            Box(c, 5.4f, 1.2f, 1.2f, 1.2f, 8f, Rgb(0xDDB68A)); // 손님 탁자
            Box(c, 5.6f, 5.6f, 1.2f, 1.2f, 8f, Rgb(0xDDB68A));
            Plant(c, 7.1f, 0.2f);
            return Finish("shop", c, Cell(3.4f, 4.4f), Folk("peer", 6.4f, 3.2f));
        }

        private static Scene Festival()
        {
            var c = new PixelCanvas(Size, Size);
            c.Rect(0, 0, Size, Size, Sky(0xC4E9F6));
            Clouds(c);
            PixelIso.Checker(c, s_room, Cells, Cells, Lawn(), LawnDark());
            Slab(c, Lawn());
            Fence(c);
            Flags(c);
            Box(c, 0.4f, 2f, 1.4f, 3f, 6f, Rgb(0xB5503C)); // 무대
            Box(c, 6f, 0.6f, 1.6f, 1.1f, 12f, Rgb(0xF6F0D8)); // 음식 가판
            Atop(c, 12f, new Rect(6f, 0.6f, 1.6f, 1.1f), 3f, Rgb(0xE4572E));
            Balloons(c, PixelIso.P(s_room, 0.8f, 1.6f));
            Balloons(c, PixelIso.P(s_room, 7.4f, 4.4f));
            return Finish("festival", c, Cell(3.4f, 4.6f), Folk("peer", 1f, 5.4f), Folk("peer2", 6.6f, 2f),
                Folk("peer", 5.6f, 3.8f));
        }

        // 두 벽 위를 따라 건 색 깃발.
        private static void Flags(PixelCanvas c)
        {
            Color32[] colors = { Rgb(0xE4572E), Rgb(0xF2C14E), Rgb(0x3F86C9), Rgb(0x4F9E44) };
            for (int k = 0; k < Cells * 2; k++)
            {
                var g = new Vector2(k * 0.5f + 0.05f, k * 0.5f + 0.4f);
                OnWall(c, true, g, new Vector2(20f, 26f), colors[k % colors.Length]);
                OnWall(c, false, g, new Vector2(20f, 26f), colors[(k + 2) % colors.Length]);
            }
        }

        // ---- 학원·체육관 ---------------------------------------------------------------------

        private static Scene Academy()
        {
            var c = new PixelCanvas(Size, Size);
            Shell(c, Rgb(0xE3F4EC), Rgb(0xD6EEE3), Rgb(0xC3E2D3), Rgb(0xE8C58E), Rgb(0xDDB67C));
            Mirror(c);
            Picture(c, false, new Vector2(1.4f, 3.4f), new Vector2(14f, 30f), Rgb(0x5B8DB8), Rgb(0xCFE6F7));
            Box(c, 6.2f, 0.2f, 1.6f, 0.8f, 26f, Rgb(0xB77746));
            Books(c, new Rect(6.2f, 0.2f, 1.6f, 0.8f), 16f, 2);
            Books(c, new Rect(6.2f, 0.2f, 1.6f, 0.8f), 7f, 4);
            Rug(c, new Rect(2.4f, 3f, 3.6f, 2.8f), Rgb(0x3F86C9), Rgb(0x5DA9E9));
            Mats(c, 6f, 4.4f);
            Ball(c, 6.6f, 6.4f);
            Ball(c, 1.4f, 6.6f);
            return Finish("academy", c, Cell(3.6f, 4.2f), Folk("peer", 2.4f, 6.4f), Folk("male_worker", 5.2f, 2.2f));
        }

        private static void Mirror(PixelCanvas c)
        {
            OnWall(c, true, new Vector2(1.2f, 6.8f), new Vector2(10f, 33f), Rgb(0xB9C6CF));
            OnWall(c, true, new Vector2(1.4f, 6.6f), new Vector2(12f, 31f), Rgb(0xDDF0F8));
            OnWall(c, true, new Vector2(2f, 2.6f), new Vector2(14f, 28f), Rgb(0xFFFFFF));
            OnWall(c, true, new Vector2(3f, 3.2f), new Vector2(14f, 24f), Rgb(0xFFFFFF));
        }

        // 쌓아 둔 운동 매트.
        private static void Mats(PixelCanvas c, float gx, float gy)
        {
            Box(c, gx, gy, 1.6f, 1.2f, 4f, Rgb(0xE07A5F));
            Box(c, gx + 0.1f, gy + 0.1f, 1.4f, 1f, 7f, Rgb(0xF2CC8F));
            Box(c, gx + 0.2f, gy + 0.2f, 1.2f, 0.8f, 10f, Rgb(0x81B29A));
        }

        // ---- 회사 ----------------------------------------------------------------------------

        // 사무실 자리(칸 좌표). 뒤·앞 줄을 번갈아 놓아서 다 앉아도 겹치지 않아요 (게시판 3-2-1).
        private static readonly Vector2 s_window = new Vector2(0.75f, 6.25f); // 창가 자리
        private static readonly Vector2 s_front = new Vector2(4.1f, 6.9f); // 앞줄 자리
        private static readonly Vector2 s_lead = new Vector2(2.25f, 2.25f); // 팀장석
        private static readonly Vector2 s_rookie = new Vector2(7.1f, 4.4f); // 신입석
        private static readonly Vector2 s_boss = new Vector2(6.25f, 0.75f); // 상사 자리
        private static readonly Vector2 s_ceo = new Vector2(3f, 3f);

        /// <summary>창가 자리와 팀장석에 앉기 시작하는 직급 단계예요 (설계 3-2-5의 표, 초안, 게시판 75).</summary>
        public const int WindowLevel = 2;
        public const int LeadLevel = 4;

        /// <summary>직급(1~)에 따른 사무실 내 자리: 신입석 → 창가 자리 → 팀장석.</summary>
        public static Vector2 RankSeat(int level) =>
            Cell(level >= LeadLevel ? s_lead : level >= WindowLevel ? s_window : s_rookie);

        /// <summary>상사 자리.</summary>
        public static Vector2 BossSeat => Cell(s_boss);

        /// <summary>후배 자리 셋. 내 자리가 아닌 자리를 써요.</summary>
        public static Vector2[] JuniorSeats(int level) =>
            level >= LeadLevel ? new[] { Cell(s_front), Cell(s_rookie), Cell(s_window) }
            : new[] { Cell(s_front), Cell(level >= WindowLevel ? s_rookie : s_window), Cell(s_lead) };

        /// <summary>책상 위에 쌓아 보이는 서류는 여기까지예요 (초안, 게시판 3-2-2).</summary>
        public const int MaxPapers = 6;

        private static readonly Dictionary<(Vector2, int), Sprite> s_papers = new Dictionary<(Vector2, int), Sprite>();

        /// <summary>내 책상 위에 count장 쌓인 서류예요. 장면과 같은 크기라 책상 그림 위에 겹쳐 놓아요.</summary>
        public static Sprite Papers(int level, int top, int count)
        {
            Vector2 desk = level >= top ? s_ceo : level >= LeadLevel ? s_lead
                : level >= WindowLevel ? s_window : s_rookie;
            count = Mathf.Clamp(count, 1, MaxPapers);
            if (!s_papers.TryGetValue((desk, count), out Sprite sprite) || sprite == null)
            {
                var canvas = new PixelCanvas(Size, Size);
                var sheet = new Rect(desk.x - 0.62f, desk.y + 0.62f, 0.35f, 0.4f); // 노트북 왼쪽, 내 몸을 안 가려요
                PixelIso.Box(canvas, s_room + Vector2.down * 9f, sheet, 1f + count, // 책상 높이 위에
                    Rgb(0xFFFFFF), Rgb(0xE9EDF3), Rgb(0xCDD4DF));

                sprite = s_papers[(desk, count)] = Picture(canvas, "papers");
            }

            return sprite;
        }

        /// <summary>대표실의 내 자리.</summary>
        public static Vector2 CeoSeat => Cell(s_ceo);

        /// <summary>대표실에 서 있는 팀원 자리 셋.</summary>
        public static Vector2[] CeoSpots => new[] { Cell(1.4f, 6.4f), Cell(4.2f, 6.6f), Cell(6.6f, 3.8f) };

        private static Vector2 Cell(Vector2 at) => Cell(at.x, at.y);

        private static Scene Company()
        {
            var c = new PixelCanvas(Size, Size);
            Shell(c, Rgb(0xE4EAF2), Rgb(0xDCE4EE), Rgb(0xC9D5E5), Rgb(0xB8C4D8), Rgb(0xAEBBD0));
            Skyline(c);
            Picture(c, false, new Vector2(1.5f, 3.5f), new Vector2(18f, 32f), Rgb(0x6C7A93), Rgb(0xF2F4F8));
            Box(c, 0.3f, 3.2f, 0.7f, 0.7f, 18f, Rgb(0x6FB7D8));
            Plant(c, 7.1f, 0.2f);
            return Workroom("company", c);
        }

        // 연구원의 실험실이에요 (게시판 13): 식 적은 칠판과 플라스크를 올린 실험대.
        private static Scene Lab()
        {
            var c = new PixelCanvas(Size, Size);
            Shell(c, Rgb(0xE3F0EC), Rgb(0xEEF5F3), Rgb(0xDBE9E6), Rgb(0xC3CDD1), Rgb(0xB7C2C7));
            OnWall(c, true, new Vector2(1.2f, 6.6f), new Vector2(11f, 34f), Rgb(0x8E99A8));
            OnWall(c, true, new Vector2(1.4f, 6.4f), new Vector2(13f, 32f), Rgb(0xFBFDFF));
            OnWall(c, true, new Vector2(1.9f, 4.2f), new Vector2(26f, 27f), Rgb(0x3F6EA5));
            OnWall(c, true, new Vector2(2.4f, 5.6f), new Vector2(21f, 22f), Rgb(0x3F6EA5));
            OnWall(c, true, new Vector2(1.9f, 3.2f), new Vector2(17f, 18f), Rgb(0xD9604C));
            Window(c, false, new Vector2(1.6f, 3.6f), new Vector2(14f, 33f), OfficeSky());
            Box(c, 0.2f, 2.6f, 0.9f, 2.3f, 10f, Rgb(0xDDE3E8));
            Atop(c, 10f, new Rect(0.4f, 2.9f, 0.3f, 0.3f), 7f, Rgb(0x4FB6A5));
            Atop(c, 10f, new Rect(0.4f, 3.6f, 0.3f, 0.3f), 10f, Rgb(0xD97BA6));
            Atop(c, 10f, new Rect(0.4f, 4.3f, 0.3f, 0.3f), 5f, Rgb(0xF2C14E));
            Plant(c, 7.1f, 0.2f);
            return Workroom("lab", c);
        }

        // 공무원의 관공서예요 (게시판 13): 안내판과 서류장.
        private static Scene GovOffice()
        {
            var c = new PixelCanvas(Size, Size);
            Shell(c, Rgb(0xEFEBE0), Rgb(0xF4F0E6), Rgb(0xE5DECD), Rgb(0xBFB29A), Rgb(0xB5A88F));
            OnWall(c, true, new Vector2(1.2f, 6.6f), new Vector2(14f, 33f), Rgb(0x8A5A3B));
            OnWall(c, true, new Vector2(1.4f, 6.4f), new Vector2(16f, 31f), Rgb(0x2F5D50));
            Picture(c, true, new Vector2(1.8f, 3f), new Vector2(19f, 28f), Rgb(0xF2F4F8), Rgb(0xFFF3C4));
            Picture(c, true, new Vector2(3.4f, 4.6f), new Vector2(19f, 28f), Rgb(0xF2F4F8), Rgb(0xCFE3F5));
            Picture(c, true, new Vector2(5f, 6.2f), new Vector2(19f, 28f), Rgb(0xF2F4F8), Rgb(0xF6D5CC));
            Window(c, false, new Vector2(1.6f, 3.6f), new Vector2(14f, 33f), OfficeSky());
            Box(c, 0.2f, 2.4f, 0.8f, 1.2f, 22f, Rgb(0x8E99A8));
            Box(c, 0.2f, 3.8f, 0.8f, 1.2f, 22f, Rgb(0x8E99A8));
            Plant(c, 7.1f, 0.2f);
            return Workroom("gov_office", c);
        }

        // 일하는 방의 자리 배치는 직업마다 같아요. 그래야 직급 자리·서류·팀원이 그대로 맞아요.
        private static Scene Workroom(string name, PixelCanvas c)
        {
            var desks = new List<Desk>();
            foreach (Vector2 at in new[] { s_lead, s_boss, s_window, s_front, s_rookie }) // 먼 것부터
            {
                SeatDesk(c, desks, at.x, at.y, true);
            }

            Person boss = Typing("female_worker", s_boss);
            Scene office = Finish(name, c, Cell(5.75f, 5.75f), boss, Typing("male_worker", s_front));
            return Seated(office, desks, s_rookie.x, s_rookie.y);
        }

        private static Person Typing(string who, Vector2 at) =>
            new Person { who = who, spot = Cell(at), action = "type" };

        // ---- 대표실 --------------------------------------------------------------------------

        private static Scene CompanyCeo()
        {
            var c = new PixelCanvas(Size, Size);
            var desks = new List<Desk>();
            Shell(c, Rgb(0xECE4D8), Rgb(0xD9CBB6), Rgb(0xCBBBA3), Rgb(0x7A5A44), Rgb(0x72533F));
            Skyline(c);
            Shelf(c, new Rect(4.6f, 0.2f, 2.2f, 0.8f));
            Rug(c, new Rect(2.4f, 2.6f, 4f, 3.6f), Rgb(0x8E3B46), Rgb(0xB0606A));
            SeatDesk(c, desks, s_ceo.x, s_ceo.y, true);
            Sofa(c, new Rect(0.3f, 3.4f, 1.2f, 2.4f), Rgb(0x4A5568));
            Plant(c, 7.1f, 1.4f);
            Scene room = Finish("company_ceo", c, Cell(4.6f, 4.6f), Folk("female_worker", 6.2f, 3.6f));
            return Seated(room, desks, s_ceo.x, s_ceo.y);
        }

        private static void Skyline(PixelCanvas c)
        {
            OnWall(c, true, new Vector2(1f, 7f), new Vector2(10f, 35f), Rgb(0xFFF8EC));
            OnWall(c, true, new Vector2(1.2f, 6.8f), new Vector2(12f, 33f), OfficeSky());
            OnWall(c, true, new Vector2(1.6f, 2.6f), new Vector2(12f, 24f), Rgb(0x7FA3C8));
            OnWall(c, true, new Vector2(2.8f, 4.2f), new Vector2(12f, 29f), Rgb(0x6C8DB5));
            OnWall(c, true, new Vector2(4.6f, 6f), new Vector2(12f, 21f), Rgb(0x7FA3C8));
            OnWall(c, true, new Vector2(5.6f, 6.4f), new Vector2(26f, 30f), Rgb(0xFFE08A));
        }
    }
}
