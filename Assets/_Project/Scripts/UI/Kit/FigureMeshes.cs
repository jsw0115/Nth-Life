using System;
using System.Collections.Generic;
using UnityEngine;

namespace NthLife.UI
{
    /// <summary>
    /// 3D 캐릭터 부품 모양을 코드로 만들어요 (결정 302). 모두 부드러운 법선을 가져서 외곽선이 끊기지 않고,
    /// 같은 모양은 한 번만 만들어 나눠 써요.
    /// </summary>
    public static class FigureMeshes
    {
        private const int Around = 20;

        private static readonly Dictionary<string, Mesh> s_cache = new Dictionary<string, Mesh>();

        /// <summary>지름 1인 공.</summary>
        public static Mesh Sphere => Cached("sphere", () => Superellipsoid(2f));

        /// <summary>한 변 1인 둥근 상자.</summary>
        public static Mesh Box => Cached("box", () => Superellipsoid(5f));

        /// <summary>아래 끝이 y=0, 위 끝이 y=1이고 지름이 1인 알약(양끝이 둥근 기둥). 팔·다리·목에 써요.</summary>
        public static Mesh Pill => Cached("pill", () => Lathe(PillProfile()));

        /// <summary>몸통: 허리가 좁고 어깨가 둥근 통 (y 0~1, 가장 넓은 지름 1).</summary>
        public static Mesh Torso => Cached("torso", () => Lathe(new[]
        {
            new Vector2(0f, 0f), new Vector2(0.30f, 0f), new Vector2(0.38f, 0.04f), new Vector2(0.44f, 0.2f),
            new Vector2(0.48f, 0.6f), new Vector2(0.5f, 0.85f), new Vector2(0.49f, 0.92f), new Vector2(0.43f, 0.97f),
            new Vector2(0.30f, 1f), new Vector2(0f, 1f),
        }));

        /// <summary>y 0~1, 아래 지름 bottom, 위 지름 top(0~1)인 통. 치마·코트에 써요.</summary>
        public static Mesh Frustum(float bottom, float top)
        {
            return Cached($"frustum{bottom:0.00}_{top:0.00}", () => Lathe(new[]
            {
                new Vector2(0f, 0f), new Vector2(bottom * 0.5f * 0.88f, 0f), new Vector2(bottom * 0.5f, 0.025f),
                new Vector2(top * 0.5f, 0.975f), new Vector2(top * 0.5f * 0.88f, 1f), new Vector2(0f, 1f),
            }));
        }

        /// <summary>
        /// XY 평면에 누운 고리. 바깥 지름이 1+2*tube예요 (안경테, 청진기). arc가 360보다 작으면 start도(0은 오른쪽,
        /// -90은 아래)에서 arc도만큼만 이어진 열린 고리라서 웃는 입이 돼요.
        /// </summary>
        public static Mesh Torus(float tube, float arc = 360f, float start = 0f)
        {
            return Cached($"torus{tube:0.000}_{arc:0}_{start:0}", () => BuildTorus(tube, arc, start));
        }

        /// <summary>
        /// 머리카락 덮개: 지름 1인 공의 위쪽만, 앞(+z)·옆·뒤에서 정수리부터 몇 도까지 덮을지 정해요.
        /// </summary>
        public static Mesh HairCap(float front, float side, float back)
        {
            return Cached($"cap{front:0}_{side:0}_{back:0}", () => BuildCap(front, side, back));
        }

        private static Mesh Cached(string key, Func<Mesh> make)
        {
            if (!s_cache.TryGetValue(key, out Mesh mesh) || mesh == null)
            {
                mesh = make();
                mesh.name = key;
                mesh.hideFlags = HideFlags.HideAndDontSave;
                s_cache[key] = mesh;
            }

            return mesh;
        }

        private static List<Vector2> PillProfile()
        {
            const int cap = 5;
            var profile = new List<Vector2>();
            for (int i = 0; i <= cap; i++)
            {
                float angle = Mathf.PI / 2f * i / cap;
                profile.Add(new Vector2(0.5f * Mathf.Sin(angle), 0.25f * (1f - Mathf.Cos(angle))));
            }

            for (int i = cap; i >= 0; i--)
            {
                float angle = Mathf.PI / 2f * i / cap;
                profile.Add(new Vector2(0.5f * Mathf.Sin(angle), 1f - 0.25f * (1f - Mathf.Cos(angle))));
            }

            return profile;
        }

        // (반지름, 높이) 점들을 아래에서 위로 한 바퀴 돌려 만든 모양. 법선은 옆 점들의 방향으로 구해요.
        private static Mesh Lathe(IList<Vector2> profile)
        {
            int rows = profile.Count;
            var verts = new Vector3[rows * (Around + 1)];
            var normals = new Vector3[verts.Length];
            for (int i = 0; i < rows; i++)
            {
                Vector2 tangent = profile[Mathf.Min(i + 1, rows - 1)] - profile[Mathf.Max(i - 1, 0)];
                Vector2 out2 = new Vector2(tangent.y, -tangent.x).normalized;
                for (int k = 0; k <= Around; k++)
                {
                    float angle = 2f * Mathf.PI * k / Around;
                    float cos = Mathf.Cos(angle);
                    float sin = Mathf.Sin(angle);
                    verts[i * (Around + 1) + k] = new Vector3(profile[i].x * cos, profile[i].y, profile[i].x * sin);
                    normals[i * (Around + 1) + k] = new Vector3(out2.x * cos, out2.y, out2.x * sin);
                }
            }

            return Finish(verts, normals, rows);
        }

        // 지수 exp가 2면 공, 클수록 상자에 가까워요 (수퍼타원체).
        private static Mesh Superellipsoid(float exp)
        {
            const int rows = 15;
            float m = 2f / exp;
            var verts = new Vector3[rows * (Around + 1)];
            var normals = new Vector3[verts.Length];
            for (int j = 0; j < rows; j++)
            {
                float v = -Mathf.PI / 2f + Mathf.PI * j / (rows - 1);
                for (int k = 0; k <= Around; k++)
                {
                    float u = 2f * Mathf.PI * k / Around;
                    int at = j * (Around + 1) + k;
                    verts[at] = 0.5f * new Vector3(SPow(Mathf.Cos(v), m) * SPow(Mathf.Cos(u), m),
                        SPow(Mathf.Sin(v), m), SPow(Mathf.Cos(v), m) * SPow(Mathf.Sin(u), m));
                    normals[at] = new Vector3(SPow(Mathf.Cos(v), 2f - m) * SPow(Mathf.Cos(u), 2f - m),
                        SPow(Mathf.Sin(v), 2f - m), SPow(Mathf.Cos(v), 2f - m) * SPow(Mathf.Sin(u), 2f - m)).normalized;
                }
            }

            return Finish(verts, normals, rows);
        }

        private static Mesh BuildTorus(float tube, float arc, float start)
        {
            const int sides = 8;
            const int rows = 24;
            var verts = new Vector3[(rows + 1) * (sides + 1)];
            var normals = new Vector3[verts.Length];
            for (int i = 0; i <= rows; i++)
            {
                float u = Mathf.Deg2Rad * (start + arc * i / rows);
                for (int k = 0; k <= sides; k++)
                {
                    float w = 2f * Mathf.PI * k / sides;
                    float ring = 0.5f + tube * Mathf.Cos(w);
                    int at = i * (sides + 1) + k;
                    verts[at] = new Vector3(ring * Mathf.Cos(u), ring * Mathf.Sin(u), tube * Mathf.Sin(w));
                    normals[at] = new Vector3(Mathf.Cos(w) * Mathf.Cos(u), Mathf.Cos(w) * Mathf.Sin(u), Mathf.Sin(w));
                }
            }

            return Finish(verts, normals, rows + 1, sides + 1);
        }

        private static Mesh BuildCap(float front, float side, float back)
        {
            const int rows = 9;
            var verts = new Vector3[rows * (Around + 1)];
            var normals = new Vector3[verts.Length];
            for (int k = 0; k <= Around; k++)
            {
                float phi = 2f * Mathf.PI * k / Around;
                float reach = CapReach(Mathf.Cos(phi), front, side, back) * Mathf.Deg2Rad;
                for (int j = 0; j < rows; j++)
                {
                    float theta = reach * j / (rows - 1);
                    var dir = new Vector3(Mathf.Sin(theta) * Mathf.Sin(phi), Mathf.Cos(theta),
                        Mathf.Sin(theta) * Mathf.Cos(phi));
                    verts[j * (Around + 1) + k] = dir * 0.5f;
                    normals[j * (Around + 1) + k] = dir;
                }
            }

            return Finish(verts, normals, rows);
        }

        // 앞(c=1)에서는 front, 옆(c=0)에서는 side, 뒤(c=-1)에서는 back도까지 덮어요.
        private static float CapReach(float c, float front, float side, float back)
        {
            if (c < 0f)
            {
                return Mathf.Lerp(side, back, c * c);
            }

            // 앞쪽 45도까지는 이마선 높이를 지키고 옆으로 갈수록 귀 아래까지 내려와서, 옆모습에서도 뺨이 보여요.
            float toSide = Mathf.Acos(Mathf.Clamp01(c)) / (0.5f * Mathf.PI);
            float fringe = 9f * (1f - toSide) * (1f - toSide); // 앞머리가 가운데에서 살짝 내려와요
            return fringe + Mathf.Lerp(front, side, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.5f, 1f, toSide)));
        }

        private static Mesh Finish(Vector3[] verts, Vector3[] normals, int rows, int columns = Around + 1)
        {
            var triangles = new List<int>();
            for (int i = 0; i < rows - 1; i++)
            {
                for (int k = 0; k < columns - 1; k++)
                {
                    int a = i * columns + k;
                    int b = a + 1;
                    int c = a + columns;
                    int d = c + 1;
                    triangles.AddRange(new[] { a, c, b, b, c, d });
                }
            }

            var mesh = new Mesh { vertices = verts, normals = normals, triangles = triangles.ToArray() };
            mesh.RecalculateBounds();
            return mesh;
        }

        private static float SPow(float x, float power) => Mathf.Sign(x) * Mathf.Pow(Mathf.Abs(x), power);
    }
}
