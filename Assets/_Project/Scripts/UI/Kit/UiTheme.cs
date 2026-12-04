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
        public static readonly Color Background = Hex(0xFFF6E9);
        /// <summary>글자·테두리.</summary>
        public static readonly Color Ink = Hex(0x3B2F2A);
        /// <summary>보조 글자.</summary>
        public static readonly Color Muted = Hex(0x8A7B72);
        /// <summary>조금 진한 보조 글자.</summary>
        public static readonly Color SubInk = Hex(0x6B5D55);
        /// <summary>카드 바탕.</summary>
        public static readonly Color Surface = Color.white;
        /// <summary>주요 버튼.</summary>
        public static readonly Color Primary = Hex(0xFF8A5B);
        /// <summary>돈 칩.</summary>
        public static readonly Color Money = Hex(0xFFE08A);
        /// <summary>집안 형편 칩.</summary>
        public static readonly Color Wealth = Hex(0xFFF1B8);
        /// <summary>경고.</summary>
        public static readonly Color Danger = Hex(0xE5484D);
        /// <summary>경고 글자.</summary>
        public static readonly Color DangerInk = Hex(0xC62828);
        /// <summary>옅은 경고 바탕.</summary>
        public static readonly Color DangerSoft = Hex(0xFFE1E1);
        /// <summary>회복·좋음 글자.</summary>
        public static readonly Color Good = Hex(0x1E7A4C);
        /// <summary>회복·좋음 바탕.</summary>
        public static readonly Color GoodSoft = Hex(0xDDF5E8);
        /// <summary>게이지 빈 칸.</summary>
        public static readonly Color Track = Hex(0xF3E7D7);
        /// <summary>비활성 바탕.</summary>
        public static readonly Color Disabled = Hex(0xEDE4D9);
        /// <summary>비활성 글자.</summary>
        public static readonly Color DisabledInk = Hex(0x9A8C82);
        /// <summary>비활성 테두리.</summary>
        public static readonly Color DisabledLine = Hex(0xC9BCAE);
        /// <summary>옅은 테두리.</summary>
        public static readonly Color SoftLine = Hex(0xE3D3C1);
        /// <summary>팝업 뒤 어둡게.</summary>
        public static readonly Color Dim = new Color(0.165f, 0.125f, 0.11f, 0.6f);
        /// <summary>움직이는 배경 위쪽 (옅은 분홍). 제안, 글자 대비는 UI/UX 설계 기준으로 다시 봐요.</summary>
        public static readonly Color BackdropTop = Hex(0xFFEFF5);
        /// <summary>움직이는 배경 가운데 (기존 배경 크림).</summary>
        public static readonly Color BackdropMid = Hex(0xFFF6E9);
        /// <summary>움직이는 배경 아래쪽 (옅은 복숭아).</summary>
        public static readonly Color BackdropBottom = Hex(0xFFE9D2);

        /// <summary>
        /// 게이지 색이에요. 생존 3개와 능력치 6개가 서로 다른 색이에요.
        /// </summary>
        public static Color GaugeColor(GaugeType type)
        {
            switch (type)
            {
                case GaugeType.Stamina: return Hex(0xFF9F5A);
                case GaugeType.Health: return Hex(0x5CCB9B);
                case GaugeType.Mental: return Hex(0xA98BFF);
                case GaugeType.Language: return Hex(0xFF8FAB);
                case GaugeType.MathScience: return Hex(0x6FB6FF);
                case GaugeType.Coding: return Hex(0x4CC9B0);
                case GaugeType.Art: return Hex(0xFFB84D);
                case GaugeType.Technical: return Hex(0xA08BFF);
                default: return Hex(0x7ACB5A);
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
