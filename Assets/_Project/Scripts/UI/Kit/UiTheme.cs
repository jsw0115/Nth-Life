using NthLife.Gauges;
using UnityEngine;

namespace NthLife.UI
{
    /// <summary>
    /// 화면 시안 v0.1(Figma "시안 안내")의 색과 크기예요. 모두 제안이에요 (아트 방향은 결정 95로 미정).
    /// </summary>
    public static class UiTheme
    {
        /// <summary>시안 크기 360×640을 기준 해상도 1080×1920(결정 96)으로 키우는 배율.</summary>
        public const float Unit = 3f;

        /// <summary>배경.</summary>
        public static readonly Color Background = Hex(0xF8EEDB);
        /// <summary>글자·테두리.</summary>
        public static readonly Color Ink = Hex(0x3A2B2B);
        /// <summary>보조 글자.</summary>
        public static readonly Color Muted = Hex(0x8A7468);
        /// <summary>조금 진한 보조 글자.</summary>
        public static readonly Color SubInk = Hex(0x5E4B47);
        /// <summary>카드 바탕.</summary>
        public static readonly Color Surface = Hex(0xFFFDF6);
        /// <summary>주요 버튼.</summary>
        public static readonly Color Primary = Hex(0xD4553A);

        // shortcut: 큰 글자는 화면 전체를 5% 키워요. 세로가 9:16인 화면은 높이에 맞춰져서 그대로예요.
        // 글자만 더 키우려면 화면마다 다시 맞춰야 해요 (게시판 37).
        private const float LargeTextZoom = 1.05f; // 초안

        /// <summary>CanvasScaler 기준 크기. 큰 글자는 가로 기준을 줄여서 모두 커져요.</summary>
        public static Vector2 ReferenceSize(bool large) =>
            new Vector2(360f * Unit / (large ? LargeTextZoom : 1f), 640f * Unit);
        /// <summary>돈 칩.</summary>
        public static readonly Color Money = Hex(0xFFE08A);
        /// <summary>집안 형편 칩.</summary>
        public static readonly Color Wealth = Hex(0xD9EFC6);
        /// <summary>경고.</summary>
        public static readonly Color Danger = Hex(0xE5484D);
        /// <summary>경고 글자.</summary>
        public static readonly Color DangerInk = Hex(0xC62828);
        /// <summary>옅은 경고 바탕.</summary>
        public static readonly Color DangerSoft = Hex(0xFFE1E1);
        /// <summary>회복·좋음 글자.</summary>
        public static readonly Color Good = Hex(0x1E7A4C);
        /// <summary>회복·좋음 바탕.</summary>
        public static readonly Color GoodSoft = Hex(0xE1ECE3);
        /// <summary>게이지 빈 칸.</summary>
        public static readonly Color Track = Hex(0xEADFC6);
        /// <summary>비활성 바탕.</summary>
        public static readonly Color Disabled = Hex(0xECE2CF);
        /// <summary>비활성 글자.</summary>
        public static readonly Color DisabledInk = Hex(0x9A8C82);
        /// <summary>비활성 테두리.</summary>
        public static readonly Color DisabledLine = Hex(0xC9BCAE);
        /// <summary>상자 테두리.</summary>
        public static readonly Color Line = Hex(0xD9C9A8);
        /// <summary>도트 상자 외곽선 (진한 갈색, 결정 305).</summary>
        public static readonly Color Outline = Hex(0x5A4038);
        /// <summary>상자 그림자 (번지지 않는 딱딱한 그림자).</summary>
        public static readonly Color Shade = new Color(0.35f, 0.25f, 0.22f, 0.38f);
        /// <summary>옅은 테두리.</summary>
        public static readonly Color SoftLine = Hex(0xD9C9A8);
        /// <summary>팝업 뒤 어둡게.</summary>
        public static readonly Color Dim = new Color(0.13f, 0.15f, 0.16f, 0.6f);

        /// <summary>
        /// 게이지 색이에요. 생존 3개와 능력치 6개가 서로 다른 색이에요.
        /// </summary>
        public static Color GaugeColor(GaugeType type)
        {
            switch (type)
            {
                case GaugeType.Stamina: return Hex(0xC98B62);
                case GaugeType.Health: return Hex(0x6E9C85);
                case GaugeType.Mental: return Hex(0x8C85AE);
                case GaugeType.Language: return Hex(0xBF7F8E);
                case GaugeType.MathScience: return Hex(0x6C8AA6);
                case GaugeType.Coding: return Hex(0x5F8F8A);
                case GaugeType.Art: return Hex(0xC79A55);
                case GaugeType.Technical: return Hex(0x8C85AE);
                default: return Hex(0x86A26A);
            }
        }

        /// <summary>
        /// 0xRRGGBB를 색으로 바꿔요.
        /// </summary>
        public static Color Hex(int rgb)
        {
            return new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f);
        }
    }
}
