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
            var front = new PixelCanvas(Size, Size);
            SeatDesk(c, null, 3.4f, 1.2f);
            SeatDesk(c, front, 5.6f, 3f);
            SeatDesk(c, null, 6.8f, 1.2f);
            SeatDesk(c, front, 4.2f, 5f);
            Plant(c, 7f, 6.9f);
            Scene room = Finish(name, c, Cell(4.4f, 4.4f), Pupil("peer", 5.6f, 3f), Folk(teacher, 1.2f, 4.6f));
            return Seated(room, front, 4.2f, 5f);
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
            var front = new PixelCanvas(Size, Size);
            Shell(c, Rgb(0xEFE6D8), Rgb(0xE6DAC6), Rgb(0xD6C7AE), Rgb(0xA97B55), Rgb(0x9F724D));
            Window(c, true, new Vector2(3f, 5f), new Vector2(18f, 34f), WindowSky());
            Shelf(c, new Rect(0.2f, 0.4f, 0.8f, 2.2f));
            Shelf(c, new Rect(1.4f, 0.2f, 2.2f, 0.8f));
            Shelf(c, new Rect(4f, 0.2f, 2.2f, 0.8f));
            Shelf(c, new Rect(0.2f, 5.4f, 0.8f, 2.2f));
            SeatDesk(c, front, 5.6f, 3f);
            SeatDesk(c, front, 4.2f, 5f, true);
            Scene room = Finish("library", c, Cell(2.4f, 6.4f), Pupil("peer2", 5.6f, 3f));
            return Seated(room, front, 4.2f, 5f);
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

        private static Scene Company()
        {
            var c = new PixelCanvas(Size, Size);
            Shell(c, Rgb(0xE4EAF2), Rgb(0xDCE4EE), Rgb(0xC9D5E5), Rgb(0xB8C4D8), Rgb(0xAEBBD0));
            Skyline(c);
            Picture(c, false, new Vector2(1.5f, 3.5f), new Vector2(18f, 32f), Rgb(0x6C7A93), Rgb(0xF2F4F8));
            Workstation(c, 3.2f, 1f);
            Workstation(c, 5.6f, 1f);
            Workstation(c, 3.2f, 3.3f);
            Box(c, 0.3f, 4.2f, 0.7f, 0.7f, 18f, Rgb(0x6FB7D8));
            Plant(c, 0.5f, 6.8f);
            var front = new PixelCanvas(Size, Size);
            SeatDesk(c, front, 5.6f, 4.8f, true);
            Person boss = Folk("female_worker", 3.8f, 5.4f);
            Scene office = Finish("company", c, Cell(5.6f, 4.8f), boss, Folk("male_worker", 7.2f, 3.6f));
            return Seated(office, front, 5.6f, 4.8f);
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

        // 책상 + 모니터 + 의자.
        private static void Workstation(PixelCanvas c, float gx, float gy)
        {
            Box(c, gx, gy, 2f, 1.1f, 8f, Rgb(0xF2F2F2));
            Atop(c, 8f, new Rect(gx + 0.7f, gy + 0.3f, 0.7f, 0.15f), 8f, Rgb(0x343A44));
            Atop(c, 8f, new Rect(gx + 0.75f, gy + 0.46f, 0.6f, 0.04f), 6f, Rgb(0x9FD3F2));
            Box(c, gx + 0.6f, gy + 1.4f, 0.9f, 0.9f, 5f, Rgb(0x4A5568));
        }
    }
}
