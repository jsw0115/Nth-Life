using UnityEngine;

namespace NthLife.UI
{
    // 거리: 왼쪽 위에서 오른쪽 아래로 내려가는 대각선 길과 그 위쪽의 건물 다섯 곳 (결정 305, 310).
    // 길 가운데선은 화면 y = 56 + x/2예요. 사람은 보도(가운데선 위 10점)에서 걸어요.
    public static partial class PixelScenes
    {
        // 건물(집, 학교, 학원, 놀이터, 놀이동산 입구) 앞 가로 점.
        private static readonly float[] s_stops = { 28f, 54f, 80f, 106f, 132f };

        /// <summary>거리에서 그 장소(0~4) 앞에 서는 위치 (발끝, 그림 안의 비율).</summary>
        public static Vector2 StreetStand(int place)
        {
            return new Vector2(s_stops[place] / Size, RoadY(s_stops[place] / Size));
        }

        /// <summary>보도 위 발끝 높이 (비율)이에요. x는 그림 안의 가로 비율.</summary>
        public static float RoadY(float x)
        {
            return 1f - (Lane(x * Size) - 10f) / Size;
        }

        private static float Lane(float x) => 56f + x * 0.5f;

        // office면 학교 자리에 회사 건물이 서요 (취업 준비·직장, 게시판 8).
        private static Scene Street(bool office)
        {
            var c = new PixelCanvas(Size, Size);
            Ground(c);
            Cottage(c, 0);
            if (office)
            {
                Tower(c, 1);
            }
            else
            {
                Schoolhouse(c, 1);
            }

            Institute(c, 2);
            Park(c, 3);
            Funhouse(c, 4);
            TreeAt(c, 14f, 112f);
            TreeAt(c, 66f, 134f);
            TreeAt(c, 120f, 148f);
            return Finish("street", c, StreetStand(0), Walkers());
        }

        private static Person[] Walkers()
        {
            return new[]
            {
                new Person { who = "peer", spot = new Vector2(0.1f, -0.02f), speed = 0.2f },
                new Person { who = "female_worker", spot = new Vector2(0.5f, 0.025f), speed = -0.22f },
                new Person { who = "male_elementary", spot = new Vector2(0.7f, -0.02f), speed = 0.17f },
                new Person { who = "male_worker", spot = new Vector2(0.88f, 0.02f), speed = -0.19f },
                // 서 있는 친구는 길 건너 잔디밭이라 지나가는 나를 가리지 않아요 (게시판 28).
                new Person { who = "peer2", spot = Norm(new Vector2(40f, 112f)), speed = 0f },
            };
        }

        // ---- 땅과 길 -------------------------------------------------------------------------

        private static void Ground(PixelCanvas c)
        {
            c.Rect(0, 0, Size, Size, Seasonal(0xBFE3A4, 0x9AD37F, 0xE3CF93, 0xF1F6F8));
            Tufts(c);
            Band(c, -19f, -2f, Rgb(0xEADFC8));
            Band(c, -2f, -1f, Rgb(0xCDBE9F));
            Band(c, -1f, 13f, Rgb(0xA9A49E));
            Band(c, 13f, 14f, Rgb(0xCDBE9F));
            Band(c, 14f, 19f, Rgb(0xEADFC8));
            Dashes(c);
        }

        // 가운데선을 따라 가로로 늘어선 띠.
        private static void Band(PixelCanvas c, float from, float to, Color32 color)
        {
            c.Poly(new[] { new Vector2(-8f, Lane(-8f) + from), new Vector2(Size + 8f, Lane(Size + 8f) + from),
                new Vector2(Size + 8f, Lane(Size + 8f) + to), new Vector2(-8f, Lane(-8f) + to) }, color);
        }

        private static void Dashes(PixelCanvas c)
        {
            for (float x = 4f; x < Size; x += 16f)
            {
                var a = new Vector2(x, Lane(x) + 6f);
                var b = new Vector2(x + 8f, Lane(x + 8f) + 6f);
                PixelIso.Edge(c, a, b, Rgb(0xF6F0D8));
            }
        }

        // 잔디의 짙은 풀 무늬 (같은 모양이 늘 나오게 정해진 수열로 흩뿌려요).
        private static void Tufts(PixelCanvas c)
        {
            Color32 tuft = Seasonal(0xA8D68B, 0x82C168, 0xCDB473, 0xDAE5EB);
            uint seed = 12345u;
            for (int i = 0; i < 90; i++)
            {
                seed = seed * 1664525u + 1013904223u;
                int x = (int)((seed >> 8) % Size);
                seed = seed * 1664525u + 1013904223u;
                int y = (int)((seed >> 8) % Size);
                c.Rect(x, y, 2, 1, tuft);
                c.Set(x, y - 1, tuft);
            }
        }

        // ---- 건물 ----------------------------------------------------------------------------

        // 건물 한 채: 앞 꼭짓점이 보도 뒤쪽 가장자리에 닿게 놓아요.
        private static Vector2 Origin(int place, float size)
        {
            float x = s_stops[place];
            return new Vector2(x, Lane(x) - 20f - size * 8f);
        }

        private static void Cottage(PixelCanvas c, int place)
        {
            Vector2 o = Origin(place, 1.7f);
            PixelIso.Box(c, o, new Rect(0f, 0f, 1.7f, 1.7f), 22f, Rgb(0xD9604C), Rgb(0xF5D7B5), Rgb(0xD9B88F));
            Door(c, o, 1.7f, 0.5f, Rgb(0x8A5A3B));
            PixelIso.FaceLeft(c, o, 1.7f, new Vector2(1.1f, 1.5f), new Vector2(10f, 17f), Rgb(0xBFE3F0));
            PixelIso.Box(c, o + Vector2.down * 22f, new Rect(1f, 0.2f, 0.3f, 0.3f), 8f, Rgb(0xB5543F));
        }

        private static void Schoolhouse(PixelCanvas c, int place)
        {
            Vector2 o = Origin(place, 1.9f);
            PixelIso.Box(c, o, new Rect(0f, 0f, 1.9f, 1.9f), 30f, Rgb(0x6FA3D8), Rgb(0xF7E08C), Rgb(0xD5BC63));
            Door(c, o, 1.9f, 0.5f, Rgb(0x8A5A3B));
            PixelIso.FaceLeft(c, o, 1.9f, new Vector2(0.4f, 1.5f), new Vector2(21f, 27f), Rgb(0xFFFFFF));
            PixelIso.FaceLeft(c, o, 1.9f, new Vector2(0.9f, 1f), new Vector2(22f, 26f), Rgb(0x3F6EA5));
            Flag(c, PixelIso.P(o, 0.9f, 0.9f, 30f));
        }

        private static void Flag(PixelCanvas c, Vector2 top)
        {
            int x = Mathf.RoundToInt(top.x);
            int y = Mathf.RoundToInt(top.y);
            c.Rect(x, y - 12, 1, 12, Rgb(0x6B5B4B));
            c.Rect(x + 1, y - 12, 6, 4, Rgb(0xE4572E));
        }

        private static void Park(PixelCanvas c, int place)
        {
            Vector2 o = Origin(place, 2f);
            PixelIso.Floor(c, o, new Rect(-0.2f, -0.2f, 2.4f, 2.4f), Seasonal(0x8CCB72, 0x6FB95A, 0xCDB169, 0xE1EAF0));
            PixelIso.Floor(c, o, new Rect(0.2f, 0.9f, 1.2f, 1f), Rgb(0xF0DFA6));
            PixelIso.Box(c, o, new Rect(0.2f, 0.1f, 0.5f, 0.5f), 18f, Rgb(0xE4572E));
            var ramp = new[]
            {
                PixelIso.P(o, 0.2f, 0.6f, 18f), PixelIso.P(o, 0.7f, 0.6f, 18f),
                PixelIso.P(o, 0.7f, 1.8f, 2f), PixelIso.P(o, 0.2f, 1.8f, 2f),
            };
            c.Poly(ramp, Rgb(0xFFD166));
            Vector2 at = PixelIso.P(o, 1.6f, 0.4f);
            TreeAt(c, at.x, at.y + 6f);
        }

        private static void Institute(PixelCanvas c, int place)
        {
            Vector2 o = Origin(place, 1.8f);
            PixelIso.Box(c, o, new Rect(0f, 0f, 1.8f, 1.8f), 28f, Rgb(0x3F6EA5), Rgb(0x9FC5E8), Rgb(0x7BA3CC));
            Door(c, o, 1.8f, 0.55f, Rgb(0x3F6EA5));
            PixelIso.FaceLeft(c, o, 1.8f, new Vector2(0.3f, 1.5f), new Vector2(19f, 26f), Rgb(0xFFFFFF));
            PixelIso.FaceLeft(c, o, 1.8f, new Vector2(0.45f, 0.85f), new Vector2(20f, 25f), Rgb(0xE4572E));
            PixelIso.FaceLeft(c, o, 1.8f, new Vector2(0.9f, 1.35f), new Vector2(20f, 25f), Rgb(0xF2C14E));
        }

        private static void Tower(PixelCanvas c, int place)
        {
            Vector2 o = Origin(place, 1.7f);
            PixelIso.Box(c, o, new Rect(0f, 0f, 1.7f, 1.7f), 46f, Rgb(0x8EA0BC), Rgb(0xB8C4D8), Rgb(0x8E9DB8));
            for (int row = 0; row < 3; row++)
            {
                float z = 9f + row * 12f;
                PixelIso.FaceLeft(c, o, 1.7f, new Vector2(0.2f, 0.7f), new Vector2(z, z + 7f), Rgb(0xE8F4FF));
                PixelIso.FaceLeft(c, o, 1.7f, new Vector2(1f, 1.5f), new Vector2(z, z + 7f), Rgb(0xE8F4FF));
                PixelIso.FaceRight(c, o, 1.7f, new Vector2(0.3f, 1.4f), new Vector2(z, z + 7f), Rgb(0xC9DCEE));
            }

            Door(c, o, 1.7f, 0.6f, Rgb(0x5A6B8C));
        }

        private static void Door(PixelCanvas c, Vector2 o, float depth, float at, Color32 color)
        {
            PixelIso.FaceLeft(c, o, depth, new Vector2(at, at + 0.4f), new Vector2(0f, 10f), color);
        }

        // 나무: 줄기와 둥근 잎. (x, y)는 줄기 아래 점이에요.
        private static void TreeAt(PixelCanvas c, float x, float y)
        {
            c.Rect(Mathf.RoundToInt(x) - 1, Mathf.RoundToInt(y) - 8, 3, 8, Rgb(0x8A5A3B));
            c.Ellipse(x, y - 15f, 9f, 8f, Leaf());
            c.Ellipse(x - 2f, y - 17f, 6f, 5f, LeafLight());
            c.Ellipse(x + 4f, y - 12f, 4f, 3.5f, LeafDark());
        }
    }
}
