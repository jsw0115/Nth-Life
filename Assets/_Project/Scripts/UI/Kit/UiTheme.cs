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
        public static readonly Color Background = Hex(0xF3EFE7);
        /// <summary>글자·테두리.</summary>
        public static readonly Color Ink = Hex(0x2F3437);
        /// <summary>보조 글자.</summary>
        public static readonly Color Muted = Hex(0x6F7377);
        /// <summary>조금 진한 보조 글자.</summary>
        public static readonly Color SubInk = Hex(0x555B60);
        /// <summary>카드 바탕.</summary>
        public static readonly Color Surface = Color.white;
        /// <summary>주요 버튼.</summary>
        public static readonly Color Primary = Hex(0x9C5540);
        /// <summary>돈 칩.</summary>
        public static readonly Color Money = Hex(0xEFE0B8);
        /// <summary>집안 형편 칩.</summary>
        public static readonly Color Wealth = Hex(0xE6EBDD);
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
        public static readonly Color Track = Hex(0xE8E2D6);
        /// <summary>비활성 바탕.</summary>
        public static readonly Color Disabled = Hex(0xEDE4D9);
        /// <summary>비활성 글자.</summary>
        public static readonly Color DisabledInk = Hex(0x9A8C82);
        /// <summary>비활성 테두리.</summary>
        public static readonly Color DisabledLine = Hex(0xC9BCAE);
        /// <summary>상자 테두리.</summary>
        public static readonly Color Line = Hex(0xD8D0C2);
        /// <summary>상자 그림자.</summary>
        public static readonly Color Shade = new Color(0.18f, 0.2f, 0.22f, 0.14f);
        /// <summary>옅은 테두리.</summary>
        public static readonly Color SoftLine = Hex(0xD8D0C2);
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
