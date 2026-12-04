using UnityEngine;

namespace NthLife.UI
{
    /// <summary>
    /// 배경 조각 한 종류를 몇 개, 어떤 크기·속도·색으로 둘지 정한 표예요. 모두 제안이고 수치는 초안이에요.
    /// 크기는 기준 해상도(1080×1920) 픽셀, 속도는 종류마다 뜻이 달라요 (Floater 참고).
    /// </summary>
    public sealed class BackdropRecipe
    {
        public FloaterKind Kind;
        public int Count;
        public float SizeMin;
        public float SizeMax;
        public float SpeedMin;
        public float SpeedMax;
        public float AlphaMin;
        public float AlphaMax;
        public float SwayMin;
        public float SwayMax;
        public float Tilt;
        public Color[] Tints;

        /// <summary>점무늬 뒤에 깔리는 큰 색 얼룩.</summary>
        public static readonly BackdropRecipe[] Behind =
        {
            new BackdropRecipe
            {
                Kind = FloaterKind.Blob, Count = 3, SizeMin = 700f, SizeMax = 1000f, SpeedMin = 0.12f,
                SpeedMax = 0.22f, AlphaMin = 0.22f, AlphaMax = 0.3f, SwayMin = 90f, SwayMax = 160f, Tilt = 0f,
                Tints = new[] { UiTheme.Hex(0xFFB3C7), UiTheme.Hex(0xCDBBFF), UiTheme.Hex(0xFFE0A3) },
            },
        };

        /// <summary>점무늬 위에 떠다니는 비눗방울·하트·반짝이.</summary>
        public static readonly BackdropRecipe[] Front =
        {
            new BackdropRecipe
            {
                Kind = FloaterKind.Bubble, Count = 9, SizeMin = 50f, SizeMax = 130f, SpeedMin = 0.018f,
                SpeedMax = 0.04f, AlphaMin = 0.45f, AlphaMax = 0.7f, SwayMin = 18f, SwayMax = 40f, Tilt = 0f,
                Tints = Pastels(),
            },
            new BackdropRecipe
            {
                Kind = FloaterKind.Heart, Count = 6, SizeMin = 38f, SizeMax = 74f, SpeedMin = 0.012f,
                SpeedMax = 0.028f, AlphaMin = 0.5f, AlphaMax = 0.7f, SwayMin = 20f, SwayMax = 36f, Tilt = 14f,
                Tints = new[] { UiTheme.Hex(0xFF9EBB), UiTheme.Hex(0xFFB3C7), UiTheme.Hex(0xFFC9A8) },
            },
            new BackdropRecipe
            {
                Kind = FloaterKind.Sparkle, Count = 14, SizeMin = 22f, SizeMax = 54f, SpeedMin = 1.2f,
                SpeedMax = 2.8f, AlphaMin = 0.7f, AlphaMax = 0.95f, SwayMin = 0f, SwayMax = 0f, Tilt = 25f,
                Tints = new[]
                {
                    UiTheme.Hex(0xFFD76A), UiTheme.Hex(0xFF9EBB), UiTheme.Hex(0xB9A2FF), UiTheme.Hex(0x8EC9FF),
                },
            },
        };

        private static Color[] Pastels()
        {
            return new[]
            {
                UiTheme.Hex(0xFFB3C7), UiTheme.Hex(0xC9B8FF), UiTheme.Hex(0xA8D8FF),
                UiTheme.Hex(0xFFE08A), UiTheme.Hex(0xBDEBD0),
            };
        }
    }
}
