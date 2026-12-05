using UnityEngine;

namespace NthLife.UI
{
    /// <summary>
    /// 쿼터뷰(2:1 등각) 그리기 도구예요 (결정 305). 바닥 한 칸은 가로 16점·세로 8점의 마름모이고,
    /// 칸 좌표 (gx, gy)와 높이 z(점)를 화면 점으로 바꿔요: 화면 = 원점 + ((gx−gy)·8, (gx+gy)·4 − z).
    /// gx가 늘면 오른쪽 아래로, gy가 늘면 왼쪽 아래로 가요. 상자는 위(밝게)·왼쪽 면(중간)·오른쪽 면(어둡게)이 보여요.
    /// 방 안쪽 벽은 gx=0 면(왼쪽 벽)과 gy=0 면(오른쪽 벽)이에요.
    /// </summary>
    public static class PixelIso
    {
        public const float Half = 8f;
        public const float Quarter = 4f;

        /// <summary>칸 좌표를 화면 점으로.</summary>
        public static Vector2 P(Vector2 o, float gx, float gy, float z = 0f)
        {
            return new Vector2(o.x + (gx - gy) * Half, o.y + (gx + gy) * Quarter - z);
        }

        /// <summary>바닥(또는 높이 z의 윗면) 마름모를 채워요.</summary>
        public static void Floor(PixelCanvas c, Vector2 o, Rect cells, Color32 color, float z = 0f)
        {
            c.Poly(Ring(o, cells, z), color);
        }

        /// <summary>바둑판 무늬 바닥이에요. 칸마다 두 색을 번갈아 써요.</summary>
        public static void Checker(PixelCanvas c, Vector2 o, int w, int d, Color32 a, Color32 b)
        {
            for (int gx = 0; gx < w; gx++)
            {
                for (int gy = 0; gy < d; gy++)
                {
                    Floor(c, o, new Rect(gx, gy, 1f, 1f), (gx + gy) % 2 == 0 ? a : b);
                }
            }
        }

        /// <summary>상자 하나. 옆면은 윗면색을 어둡게 해서 만들어요. cells는 (gx, gy, 너비, 깊이)예요.</summary>
        public static void Box(PixelCanvas c, Vector2 o, Rect cells, float h, Color32 top)
        {
            Box(c, o, cells, h, top, PixelCanvas.Shade(top, 0.82f), PixelCanvas.Shade(top, 0.64f));
        }

        /// <summary>옆면 색을 따로 정한 상자예요.</summary>
        public static void Box(PixelCanvas c, Vector2 o, Rect cells, float h, Color32 top, Color32 left, Color32 right)
        {
            float x1 = cells.xMax;
            float y1 = cells.yMax;
            c.Poly(new[] { P(o, cells.x, y1, h), P(o, x1, y1, h), P(o, x1, y1, 0f), P(o, cells.x, y1, 0f) }, left);
            c.Poly(new[] { P(o, x1, cells.y, h), P(o, x1, y1, h), P(o, x1, y1, 0f), P(o, x1, cells.y, 0f) }, right);
            Floor(c, o, cells, top, h);
            Edges(c, o, cells, h, PixelCanvas.Shade(top, 0.5f));
        }

        /// <summary>왼쪽 벽(gx=0 면)에 붙는 네모. g0~g1은 gy 범위, z0~z1은 높이예요.</summary>
        public static void WallLeft(PixelCanvas c, Vector2 o, Vector2 g, Vector2 z, Color32 color)
        {
            c.Poly(new[] { P(o, 0f, g.x, z.y), P(o, 0f, g.y, z.y), P(o, 0f, g.y, z.x), P(o, 0f, g.x, z.x) }, color);
        }

        /// <summary>오른쪽 벽(gy=0 면)에 붙는 네모. g0~g1은 gx 범위, z0~z1은 높이예요.</summary>
        public static void WallRight(PixelCanvas c, Vector2 o, Vector2 g, Vector2 z, Color32 color)
        {
            c.Poly(new[] { P(o, g.x, 0f, z.y), P(o, g.y, 0f, z.y), P(o, g.y, 0f, z.x), P(o, g.x, 0f, z.x) }, color);
        }

        /// <summary>왼쪽 면(gy=gyPlane 면)에 붙는 네모. gx 범위와 높이 범위를 줘요 (상자 앞면의 문·창문용).</summary>
        public static void FaceLeft(PixelCanvas c, Vector2 o, float gyPlane, Vector2 gx, Vector2 z, Color32 color)
        {
            var corners = new[]
            {
                P(o, gx.x, gyPlane, z.y), P(o, gx.y, gyPlane, z.y), P(o, gx.y, gyPlane, z.x), P(o, gx.x, gyPlane, z.x),
            };
            c.Poly(corners, color);
        }

        /// <summary>오른쪽 면(gx=gxPlane 면)에 붙는 네모. gy 범위와 높이 범위를 줘요.</summary>
        public static void FaceRight(PixelCanvas c, Vector2 o, float gxPlane, Vector2 gy, Vector2 z, Color32 color)
        {
            var corners = new[]
            {
                P(o, gxPlane, gy.x, z.y), P(o, gxPlane, gy.y, z.y), P(o, gxPlane, gy.y, z.x), P(o, gxPlane, gy.x, z.x),
            };
            c.Poly(corners, color);
        }

        /// <summary>바닥 마름모의 네 모서리 점 (z는 높이).</summary>
        public static Vector2[] Ring(Vector2 o, Rect cells, float z)
        {
            return new[]
            {
                P(o, cells.x, cells.y, z), P(o, cells.xMax, cells.y, z),
                P(o, cells.xMax, cells.yMax, z), P(o, cells.x, cells.yMax, z),
            };
        }

        /// <summary>선 하나를 점으로 그어요.</summary>
        public static void Edge(PixelCanvas c, Vector2 a, Vector2 b, Color32 color)
        {
            c.Line(Mathf.RoundToInt(a.x), Mathf.RoundToInt(a.y), Mathf.RoundToInt(b.x), Mathf.RoundToInt(b.y), color);
        }

        // 상자의 윤곽: 윗면 둘레와 앞쪽 세 모서리 (선택 외곽선 느낌의 어두운 선).
        private static void Edges(PixelCanvas c, Vector2 o, Rect cells, float h, Color32 line)
        {
            Vector2 back = P(o, cells.x, cells.y, h);
            Vector2 right = P(o, cells.xMax, cells.y, h);
            Vector2 front = P(o, cells.xMax, cells.yMax, h);
            Vector2 left = P(o, cells.x, cells.yMax, h);
            Edge(c, back, right, line);
            Edge(c, right, front, line);
            Edge(c, front, left, line);
            Edge(c, left, back, line);
            Edge(c, left, P(o, cells.x, cells.yMax, 0f), line);
            Edge(c, front, P(o, cells.xMax, cells.yMax, 0f), line);
            Edge(c, right, P(o, cells.xMax, cells.y, 0f), line);
        }
    }
}
