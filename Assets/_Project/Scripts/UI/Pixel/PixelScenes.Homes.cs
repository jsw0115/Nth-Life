using System.Collections.Generic;
using NthLife.Life;
using UnityEngine;

namespace NthLife.UI
{
    // 집 네 가지 (게시판 56): 부모님이 있는 본가, 작은 원룸, 빌딩이 내다보이는 오피스텔·전세, 넓은 내 집.
    // 막 이사한 집("_boxes")은 같은 방에 짐 상자가 있어요. 가구는 먼 것(gx+gy가 작은 것)부터 그려요.
    public static partial class PixelScenes
    {
        /// <summary>그 집의 장면 이름이에요. boxes면 막 이사해 짐 상자가 있어요.</summary>
        public static string HomeName(HomeStage home, bool boxes)
        {
            string name = home == HomeStage.Parents ? "home"
                : home == HomeStage.OneRoom ? "home_oneroom"
                : home == HomeStage.Owned ? "home_owned" : "home_rental";
            return boxes ? name + BoxesSuffix : name;
        }

        /// <summary>
        /// 그 집에서 가족(배우자, 태어난 차례의 자녀)이 서는 자리예요 (게시판 69, 최대 4명). 가로로 나·가족끼리 18점 넘게 떨어져요.
        /// </summary>
        public static Vector2[] FamilySpots(string scene)
        {
            string home = scene.EndsWith(BoxesSuffix, System.StringComparison.Ordinal)
                ? scene.Substring(0, scene.Length - BoxesSuffix.Length) : scene;
            switch (home)
            {
                case "home_oneroom":
                    return new[] { Cell(3.25f, 6f), Cell(6f, 1.2f), Cell(6f, 3.6f), Cell(0.9f, 6f) };
                case "home_rental":
                    return new[] { Cell(4.2f, 7f), Cell(8f, 3.2f), Cell(2.5f, 7.6f), Cell(8f, 0.9f) };
                case "home_owned":
                    return new[] { Cell(4f, 6.6f), Cell(6.5f, 4f), Cell(3f, 8f), Cell(8f, 1.2f) };
                default:
                    return new[] { Cell(7f, 4f), Cell(5f, 7.9f), Cell(8f, 2.7f), Cell(2.8f, 8f) };
            }
        }

        /// <summary>집 장면인지.</summary>
        public static bool IsHome(string name) =>
            name != null && name.StartsWith("home", System.StringComparison.Ordinal);

        private static Scene HomeRoom(string name)
        {
            bool boxes = name.EndsWith(BoxesSuffix, System.StringComparison.Ordinal);
            switch (boxes ? name.Substring(0, name.Length - BoxesSuffix.Length) : name)
            {
                case "home": return Home(name, boxes);
                case "home_oneroom": return OneRoom(name, boxes);
                case "home_rental": return Rental(name, boxes);
                case "home_owned": return Owned(name, boxes);
                default: return null;
            }
        }

        // ---- 본가 ----------------------------------------------------------------------------

        private static Scene Home(string name, bool boxes)
        {
            var c = new PixelCanvas(Size, Size);
            Shell(c, Rgb(0xF7EBD7), Rgb(0xF6E3C8), Rgb(0xEBCFAE), Rgb(0xE2B27A), Rgb(0xD7A56C));
            Window(c, true, new Vector2(2.6f, 5.4f), new Vector2(14f, 33f), WindowSky());
            FamilyPhoto(c, 0.9f);
            FamilyPhoto(c, 2.7f);
            FamilyPhoto(c, 4.5f);
            Rug(c, new Rect(3f, 3f, 3.6f, 3.2f), Rgb(0xD9776B), Rgb(0xEE9A8A));
            Bed(c);
            Box(c, 6.3f, 0.2f, 1.5f, 0.8f, 32f, Rgb(0xB77746));
            Books(c, new Rect(6.3f, 0.2f, 1.5f, 0.8f), 22f, 1);
            Books(c, new Rect(6.3f, 0.2f, 1.5f, 0.8f), 12f, 3);
            var desks = new List<Desk>();
            SeatDesk(c, desks, 3.6f, 1.2f, true);
            Plant(c, 0.5f, 6.8f);
            Cartons(c, boxes, new Vector3(6.7f, 5.4f), new Vector3(5.3f, 6.7f), new Vector3(6.6f, 6.7f));
            Person mother = Folk("female_parent", 7.6f, 1.8f);
            Scene room = Finish(name, c, Cell(4.6f, 5f), mother, Folk("male_parent", 2.6f, 6.4f));
            return Seated(room, desks, 3.6f, 1.2f);
        }

        // 오른쪽 벽에 건 가족사진: 액자 안에 머리와 옷이 보이는 두 사람.
        private static void FamilyPhoto(PixelCanvas c, float gx)
        {
            Picture(c, false, new Vector2(gx, gx + 1.4f), new Vector2(20f, 34f), Rgb(0x9B6B43), Rgb(0xCFE6F7));
            for (int i = 0; i < 2; i++)
            {
                var at = new Vector2(gx + 0.25f + i * 0.5f, gx + 0.65f + i * 0.5f);
                OnWall(c, false, at, new Vector2(22f, 26f), i == 0 ? Rgb(0xE07A5F) : Rgb(0x5B8DB8));
                OnWall(c, false, at, new Vector2(26f, 29f), Rgb(0xF1CBAF));
                OnWall(c, false, at, new Vector2(29f, 31f), Rgb(0x3F2E25));
            }
        }

        private static void Bed(PixelCanvas c)
        {
            Box(c, 0.3f, 0.5f, 2.6f, 3.6f, 5f, Rgb(0xB97A4E));
            Box(c, 0.4f, 0.6f, 2.4f, 3.4f, 8f, Rgb(0xF6F1E7));
            Box(c, 0.4f, 1.9f, 2.4f, 2.1f, 9f, Rgb(0x7FB6D9));
            Box(c, 0.7f, 0.7f, 1.8f, 0.9f, 10f, Rgb(0xFFFFFF));
        }

        // 이삿짐 상자들 (x·y는 칸, z는 바닥에서 띄운 높이). 사람 발밑에 겹치지 않는 앞쪽 바닥에 둬요.
        private static void Cartons(PixelCanvas c, bool shown, params Vector3[] at)
        {
            for (int i = 0; shown && i < at.Length; i++)
            {
                Carton(c, at[i].z, at[i].x, at[i].y);
            }
        }

        private static void Carton(PixelCanvas c, float lift, float gx, float gy)
        {
            Atop(c, lift, new Rect(gx, gy, 1.2f, 1.2f), 9f, Rgb(0xD9AE74));
            PixelIso.Floor(c, s_room + Vector2.down * (lift + 9f), new Rect(gx + 0.45f, gy, 0.3f, 1.2f), Rgb(0xF3E2B8));
        }

        // ---- 원룸 ----------------------------------------------------------------------------

        private static Scene OneRoom(string name, bool boxes)
        {
            const int n = 6;
            var c = new PixelCanvas(Size, Size);
            Shell(c, Rgb(0xE9E6DF), Rgb(0xDEDACF), Rgb(0xCFCABD), Rgb(0xCDBB9A), Rgb(0xC3B08E), n);
            Window(c, true, new Vector2(3.4f, 5f), new Vector2(18f, 32f), WindowSky());
            ClothesRail(c);
            Box(c, 2.6f, 0.2f, 0.9f, 0.9f, 24f, Rgb(0xDDE3E6));
            Kitchenette(c);
            Mattress(c);
            var desks = new List<Desk>();
            SeatDesk(c, desks, 4.9f, 2.6f, true);
            Cartons(c, boxes, new Vector3(2.4f, 4.7f), new Vector3(2.4f, 4.7f, 9f), new Vector3(4.7f, 4.7f));
            return Seated(Finish(name, c, Cell(3.6f, 3.6f)), desks, 4.9f, 2.6f);
        }

        // 봉에 건 옷: 왼쪽 벽 안쪽.
        private static void ClothesRail(PixelCanvas c)
        {
            Color32[] clothes = { Rgb(0x5D6F82), Rgb(0xC98E7A), Rgb(0xEFE6D8), Rgb(0x6F8B7D) };
            OnWall(c, true, new Vector2(0.5f, 2.9f), new Vector2(28f, 29.5f), Rgb(0x6B5B4B));
            for (int i = 0; i < clothes.Length; i++)
            {
                float at = 0.65f + i * 0.55f;
                OnWall(c, true, new Vector2(at, at + 0.45f), new Vector2(12f + i % 2 * 3f, 28f), clothes[i]);
            }
        }

        // 싱크대와 위 찬장: 오른쪽 벽.
        private static void Kitchenette(PixelCanvas c)
        {
            OnWall(c, false, new Vector2(3.7f, 5.8f), new Vector2(27f, 37f), Rgb(0xF2F2EE));
            OnWall(c, false, new Vector2(4.7f, 4.8f), new Vector2(27f, 37f), Rgb(0xB9B5AA));
            Box(c, 3.6f, 0.2f, 2.2f, 1f, 11f, Rgb(0xB8C1C6));
            Atop(c, 11f, new Rect(3.9f, 0.45f, 0.6f, 0.5f), 1f, Rgb(0x59636B));
            Atop(c, 11f, new Rect(5f, 0.4f, 0.5f, 0.5f), 4f, Rgb(0xE4572E));
        }

        // 바닥에 깐 매트리스.
        private static void Mattress(PixelCanvas c)
        {
            Box(c, 0.2f, 2.6f, 1.9f, 3.2f, 3f, Rgb(0xF6F1E7));
            Box(c, 0.2f, 3.7f, 1.9f, 2.1f, 4f, Rgb(0x9AA7B8));
            Box(c, 0.5f, 2.7f, 1.3f, 0.7f, 5f, Rgb(0xFFFFFF));
        }

        // ---- 오피스텔·전세 -------------------------------------------------------------------

        private static Scene Rental(string name, bool boxes)
        {
            var c = new PixelCanvas(Size, Size);
            Shell(c, Rgb(0xDDE5EA), Rgb(0xE8ECEF), Rgb(0xD3DADF), Rgb(0x8C6A52), Rgb(0x82614A));
            Skyline(c);
            Picture(c, false, new Vector2(1.2f, 3f), new Vector2(18f, 32f), Rgb(0x343A44), Rgb(0x6FB7D8));
            Rug(c, new Rect(2.6f, 2.8f, 3.4f, 3.4f), Rgb(0xB8C1CC), Rgb(0xD5DCE3));
            Box(c, 4.6f, 0.3f, 3f, 2.4f, 5f, Rgb(0x4A5568));
            Box(c, 4.7f, 0.4f, 2.8f, 2.2f, 8f, Rgb(0xF4F5F7));
            Box(c, 5.8f, 0.4f, 1.7f, 2.2f, 9f, Rgb(0x5B8DB8));
            Sofa(c, new Rect(0.3f, 2.4f, 1.4f, 3.6f), Rgb(0x7D8896));
            Box(c, 0.55f, 0.55f, 0.2f, 0.2f, 26f, Rgb(0x343A44));
            Atop(c, 26f, new Rect(0.2f, 0.2f, 0.9f, 0.9f), 6f, Rgb(0xFFE7A8));
            var desks = new List<Desk>();
            SeatDesk(c, desks, 6.6f, 4.5f, true);
            Plant(c, 0.5f, 6.8f);
            Cartons(c, boxes, new Vector3(3.4f, 6.7f), new Vector3(3.4f, 6.7f, 9f), new Vector3(5.2f, 6.7f));
            return Seated(Finish(name, c, Cell(4f, 4.2f)), desks, 6.6f, 4.5f);
        }

        // 왼쪽 벽에 등을 댄 소파.
        private static void Sofa(PixelCanvas c, Rect seat, Color32 cloth)
        {
            Box(c, seat.x, seat.y, 0.5f, seat.height, 13f, cloth);
            Box(c, seat.x + 0.5f, seat.y, seat.width - 0.5f, seat.height, 7f, PixelCanvas.Shade(cloth, 1.12f));
        }

        // ---- 내 집 ---------------------------------------------------------------------------

        private static Scene Owned(string name, bool boxes)
        {
            var c = new PixelCanvas(Size, Size);
            Shell(c, Rgb(0xE6F0E4), Rgb(0xFBF6EA), Rgb(0xEFE7D4), Rgb(0xD8A873), Rgb(0xCD9B66));
            Balcony(c);
            OnWall(c, false, new Vector2(4.4f, 7.4f), new Vector2(15f, 32f), Rgb(0x2B2F36));
            OnWall(c, false, new Vector2(4.6f, 7.2f), new Vector2(17f, 30f), Rgb(0x6FB7D8));
            Rug(c, new Rect(3.8f, 1.8f, 3.6f, 3f), Rgb(0x6F9A7B), Rgb(0xA9C9AE));
            Box(c, 0.3f, 0.3f, 3f, 2.6f, 5f, Rgb(0x9B6B43));
            Box(c, 0.4f, 0.4f, 2.8f, 2.4f, 9f, Rgb(0xFFFDF6));
            Box(c, 1.5f, 0.4f, 1.7f, 2.4f, 10f, Rgb(0xC97B63));
            Box(c, 4.4f, 0.2f, 3f, 0.8f, 6f, Rgb(0xB77746));
            Table(c);
            Box(c, 5f, 5.4f, 2.7f, 1.1f, 7f, Rgb(0x5F9EA0));
            Box(c, 5f, 6.5f, 2.7f, 0.5f, 13f, Rgb(0x4F8C8E));
            var desks = new List<Desk>();
            SeatDesk(c, desks, 6.2f, 2.2f, true);
            Plant(c, 7.4f, 1.3f);
            Plant(c, 0.4f, 7.1f);
            Cartons(c, boxes, new Vector3(2.7f, 6.7f), new Vector3(2.7f, 6.7f, 9f), new Vector3(3.9f, 6.7f));
            return Seated(Finish(name, c, Cell(3.8f, 3.6f)), desks, 6.2f, 2.2f);
        }

        // 나무와 난간이 보이는 큰 창.
        private static void Balcony(PixelCanvas c)
        {
            OnWall(c, true, new Vector2(3.1f, 7.7f), new Vector2(3f, 37f), Rgb(0xFFFFFF));
            OnWall(c, true, new Vector2(3.3f, 7.5f), new Vector2(5f, 35f), WindowSky());
            OnWall(c, true, new Vector2(3.3f, 5f), new Vector2(5f, 21f), Rgb(0x66B856));
            OnWall(c, true, new Vector2(4.6f, 6.6f), new Vector2(5f, 17f), Rgb(0x4F9E44));
            OnWall(c, true, new Vector2(6.2f, 7.5f), new Vector2(5f, 23f), Rgb(0x7CC867));
            OnWall(c, true, new Vector2(3.3f, 7.5f), new Vector2(12f, 13.5f), Rgb(0xF4F5F7));
            for (float at = 3.6f; at < 7.5f; at += 0.6f)
            {
                OnWall(c, true, new Vector2(at, at + 0.12f), new Vector2(5f, 12f), Rgb(0xF4F5F7));
            }

            OnWall(c, true, new Vector2(5.3f, 5.5f), new Vector2(5f, 35f), Rgb(0xFFFFFF));
        }

        // 식탁과 의자 둘.
        private static void Table(PixelCanvas c)
        {
            Box(c, 0.6f, 4.2f, 0.8f, 0.8f, 6f, Rgb(0xE8C58E));
            Box(c, 1.2f, 4.6f, 1.6f, 1.6f, 10f, Rgb(0xA9693F));
            Atop(c, 10f, new Rect(1.8f, 5.2f, 0.4f, 0.4f), 4f, Rgb(0xE4572E));
            Box(c, 1.6f, 6.4f, 0.8f, 0.8f, 6f, Rgb(0xE8C58E));
        }
    }
}
