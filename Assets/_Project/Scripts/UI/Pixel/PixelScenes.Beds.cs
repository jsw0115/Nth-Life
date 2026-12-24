using UnityEngine;

namespace NthLife.UI
{
    public static partial class PixelScenes
    {
        /// <summary>누운 머리의 정수리 쪽이에요. 몸이 오른쪽 아래로 뻗는 침대는 왼쪽(-1), 그 밖에는 오른쪽(1)이에요.</summary>
        public static int HeadSide(string scene) => scene.StartsWith("home_rental", System.StringComparison.Ordinal)
            || scene.StartsWith("home_owned", System.StringComparison.Ordinal) ? -1 : 1;

        /// <summary>
        /// 장면 침대의 베개 가운데예요 (그림 좌표, 왼쪽 위가 0). 누울 침대가 없으면 null이에요 (게시판 28).
        /// </summary>
        public static Vector2? Pillow(string scene)
        {
            if (scene == null)
            {
                return null;
            }

            switch (scene.EndsWith(BoxesSuffix, System.StringComparison.Ordinal)
                ? scene.Substring(0, scene.Length - BoxesSuffix.Length) : scene)
            {
                case "dorm": // 유학 기숙사는 본가와 같은 침대예요
                case "home": return PixelIso.P(s_room, 1.6f, 1.15f, 13f);
                case "home_oneroom": return PixelIso.P(s_room, 1.15f, 3.05f, 8f);
                case "home_rental": return PixelIso.P(s_room, 5.25f, 1.5f, 12f);
                case "home_owned": return PixelIso.P(s_room, 0.95f, 1.6f, 12f);
                case "barracks": return PixelIso.P(s_room, 1.3f, 1.1f, 9f);
                default: return null;
            }
        }
    }
}
