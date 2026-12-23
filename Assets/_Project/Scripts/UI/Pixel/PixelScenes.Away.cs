using System.Collections.Generic;
using UnityEngine;

namespace NthLife.UI
{
    // 휴학·병역 한 해에 집 대신 보여 주는 곳 (게시판 4·71): 외국 카페, 유학 기숙사, 생활관, 훈련장. 어학연수는 교실을 써요.
    public static partial class PixelScenes
    {
        // ---- 외국 카페 (워킹홀리데이) ---------------------------------------------------------

        private static Scene CafeAbroad()
        {
            var c = new PixelCanvas(Size, Size);
            Shell(c, Rgb(0xE3EFEA), Rgb(0xD5E6DE), Rgb(0xC1D9CE), Rgb(0xB08660), Rgb(0xA57C57));
            Window(c, true, new Vector2(2.4f, 5.2f), new Vector2(14f, 33f), WindowSky());
            WorldMap(c, 4.6f);
            Counter(c);
            Table(c, 5.6f, 5.4f);
            Plant(c, 0.5f, 6.8f);
            return Finish("cafe_abroad", c, Cell(3.2f, 4.2f), Folk("female_worker", 4.6f, 2.6f),
                Folk("peer2", 2f, 6.6f));
        }

        // 오른쪽 벽의 세계 지도.
        private static void WorldMap(PixelCanvas c, float gx)
        {
            Picture(c, false, new Vector2(gx, gx + 2.6f), new Vector2(17f, 34f), Rgb(0x9B6B43), Rgb(0x9FD3F2));
            Color32 land = Rgb(0x7CC867);
            OnWall(c, false, new Vector2(gx + 0.3f, gx + 1f), new Vector2(25f, 31f), land);
            OnWall(c, false, new Vector2(gx + 0.6f, gx + 0.9f), new Vector2(20f, 25f), land);
            OnWall(c, false, new Vector2(gx + 1.4f, gx + 2.3f), new Vector2(24f, 30f), land);
        }

        // ---- 유학 기숙사 ----------------------------------------------------------------------

        private static Scene Dorm()
        {
            var c = new PixelCanvas(Size, Size);
            var desks = new List<Desk>();
            Shell(c, Rgb(0xE8E4F0), Rgb(0xDCD6EA), Rgb(0xCBC4DD), Rgb(0xC9A57A), Rgb(0xBE9A70));
            Window(c, true, new Vector2(3f, 5.4f), new Vector2(16f, 33f), WindowSky());
            WorldMap(c, 4.6f);
            Bed(c);
            Box(c, 6.6f, 3.2f, 0.9f, 0.7f, 8f, Rgb(0x5B8DB8));
            Box(c, 6.7f, 4.2f, 0.8f, 0.6f, 6f, Rgb(0xE07A5F));
            SeatDesk(c, desks, 4.2f, 2.4f, true);
            Plant(c, 0.5f, 6.8f);
            Scene room = Finish("dorm", c, Cell(3.6f, 5.4f), Folk("peer2", 6.8f, 1.6f));
            return Seated(room, desks, 4.2f, 2.4f);
        }

        // ---- 생활관 --------------------------------------------------------------------------

        private static Scene Barracks()
        {
            var c = new PixelCanvas(Size, Size);
            Shell(c, Rgb(0xE4E8DC), Rgb(0xD8DECB), Rgb(0xC8D0B8), Rgb(0x9AA088), Rgb(0x90967F));
            Window(c, true, new Vector2(3.4f, 5f), new Vector2(18f, 33f), WindowSky());
            Window(c, false, new Vector2(5.4f, 7f), new Vector2(18f, 33f), WindowSky());
            Lockers(c);
            Bunk(c, 5.7f, 0.4f);
            Bunk(c, 0.3f, 0.6f);
            Bunk(c, 0.3f, 3.6f);
            return Finish("barracks", c, Cell(4.4f, 4.8f), Folk("peer2", 6.4f, 4f), Folk("peer2", 3.6f, 6.6f));
        }

        private static void Lockers(PixelCanvas c)
        {
            for (int i = 0; i < 3; i++)
            {
                float gx = 2.6f + i * 1f;
                Box(c, gx, 0.1f, 0.9f, 0.6f, 24f, Rgb(0x8C9A7A));
                PixelIso.FaceLeft(c, s_room, 0.7f, new Vector2(gx + 0.35f, gx + 0.55f), new Vector2(13f, 15f),
                    Rgb(0x3F4636));
            }
        }

        // 2층 침대: 아래 칸, 기둥, 위 칸.
        private static void Bunk(PixelCanvas c, float gx, float gy)
        {
            Box(c, gx, gy, 2f, 2.6f, 5f, Rgb(0x6B7358));
            Box(c, gx + 0.1f, gy + 0.1f, 1.8f, 2.4f, 7f, Rgb(0xC8D0A8));
            Box(c, gx + 0.3f, gy + 0.2f, 1.4f, 0.6f, 9f, Rgb(0xF6F1E7));
            Box(c, gx, gy, 0.2f, 0.2f, 24f, Rgb(0x4A503C));
            Atop(c, 20f, new Rect(gx, gy, 2f, 2.6f), 3f, Rgb(0x7C8766));
            Box(c, gx, gy + 2.4f, 0.2f, 0.2f, 24f, Rgb(0x4A503C));
            Box(c, gx + 1.8f, gy, 0.2f, 0.2f, 24f, Rgb(0x4A503C));
            Box(c, gx + 1.8f, gy + 2.4f, 0.2f, 0.2f, 24f, Rgb(0x4A503C));
        }

        // ---- 훈련장 --------------------------------------------------------------------------

        private static Scene Drill()
        {
            var c = new PixelCanvas(Size, Size);
            c.Rect(0, 0, Size, Size, Rgb(0xC4E9F6));
            Clouds(c);
            PixelIso.Checker(c, s_room, Cells, Cells, Lawn(), LawnDark());
            Slab(c, Lawn());
            Fence(c);
            Rug(c, new Rect(1.6f, 2.4f, 5f, 4.6f), Rgb(0xC9A86A), Rgb(0xD9BC84));
            Tent(c);
            Box(c, 0.7f, 2.4f, 0.2f, 0.2f, 34f, Rgb(0x8C9298));
            Atop(c, 27f, new Rect(0.9f, 2.45f, 1.2f, 0.1f), 7f, Rgb(0xE07A5F));
            Box(c, 6.8f, 3.4f, 0.5f, 1.8f, 7f, Rgb(0x8A5A3B));
            return Finish("drill", c, Cell(3.8f, 4.6f), Folk("peer2", 5.4f, 3.2f), Folk("peer2", 2.8f, 6.6f));
        }

        private static void Tent(PixelCanvas c)
        {
            Box(c, 4f, 0.2f, 2.6f, 1.4f, 10f, Rgb(0x6E7B55));
            Atop(c, 10f, new Rect(4.3f, 0.4f, 2f, 1f), 5f, Rgb(0x7F8D63));
            PixelIso.FaceLeft(c, s_room, 1.6f, new Vector2(4.9f, 5.7f), new Vector2(0f, 9f), Rgb(0x3F4636));
        }
    }
}
