using UnityEngine;
using UnityEngine.UI;

namespace NthLife.UI
{
    /// <summary>
    /// 캐릭터·방 그림 자리예요 (시안의 ScenePlaceholder). 아트 방향이 미정이라 기본 도형만 써요 (결정 95, 제안).
    /// 좌표는 시안의 328 폭 장면에서 가져왔고 위쪽 가운데를 기준으로 둬요.
    /// </summary>
    public static class SceneArt
    {
        /// <summary>장면 상자의 이름. 이미 씬에 만들어 둔 장면을 찾을 때도 써요.</summary>
        public const string RoomName = "장면 자리 (아트 미정)";

        /// <summary>안쪽 칸(Fill)의 자식 수: 바닥 1 + 모양 7. 이 수가 맞아야 캐릭터 움직임을 붙여요.</summary>
        public const int ShapeCount = 8;

        /// <summary>안쪽 칸 안에서 몸·머리·왼눈·오른눈이 놓인 순서 (Build에서 만드는 순서와 같아요).</summary>
        public const int BodyIndex = 4;
        public const int HeadIndex = 5;
        public const int EyeLeftIndex = 6;
        public const int EyeRightIndex = 7;

        private const float SceneWidth = 328f;

        /// <summary>
        /// heightDesign 높이의 장면을 parent 아래에 만들어요.
        /// </summary>
        public static void Build(UiFactory ui, Transform parent, float heightDesign)
        {
            var style = new BoxStyle(UiTheme.Hex(0xFFE9CC), UiTheme.Ink, 16, 2, 3);
            ClayBox room = ui.Box(parent, RoomName, style);
            UiFactory.Size(room, -1f, heightDesign);
            room.Fill.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            var inside = (RectTransform)room.Fill.transform;
            Floor(ui, inside);
            Shape(ui, inside, new Rect(22, 16, 64, 46), UiTheme.Hex(0xBFE3FF), 8, true);
            Shape(ui, inside, new Rect(228, 52, 80, 30), UiTheme.Hex(0xC98F5E), 6, true);
            Shape(ui, inside, new Rect(240, 30, 30, 22), Color.white, 4, true);
            Shape(ui, inside, new Rect(146, 52, 40, 44), UiTheme.Primary, 14, true);
            Shape(ui, inside, new Rect(142, 14, 48, 48), UiTheme.Hex(0xFFE0C2), 24, true);
            Shape(ui, inside, new Rect(156, 35, 5, 6), UiTheme.Ink, 3, false);
            Shape(ui, inside, new Rect(171, 35, 5, 6), UiTheme.Ink, 3, false);
        }

        /// <summary>
        /// root 아래의 장면(들)에 캐릭터 숨쉬기·눈 깜빡임을 붙여요. 이미 씬에 만들어 둔 장면에도 쓸 수 있어요.
        /// </summary>
        public static void Animate(Transform root)
        {
            foreach (Transform node in root.GetComponentsInChildren<Transform>(true))
            {
                if (node.name != RoomName)
                {
                    continue;
                }

                Transform fill = node.Find("Fill");
                if (fill != null)
                {
                    SceneIdle.TryAttach(fill);
                }
            }
        }

        private static void Floor(UiFactory ui, RectTransform room)
        {
            ClayBox floor = ui.Box(room, "Floor", BoxStyle.Flat(UiTheme.Hex(0xE8C9A0), 0));
            RectTransform rect = floor.Rect;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = new Vector2(1f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(0f, UiFactory.Px(34f));
        }

        private static void Shape(UiFactory ui, RectTransform room, Rect area, Color fill, float radius, bool line)
        {
            BoxStyle style = line ? new BoxStyle(fill, UiTheme.Ink, radius, 2, 0) : BoxStyle.Flat(fill, radius);
            RectTransform rect = ui.Box(room, "Shape", style).Rect;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
            float x = area.x + area.width / 2f - SceneWidth / 2f;
            float y = -(area.y + area.height / 2f);
            rect.anchoredPosition = new Vector2(UiFactory.Px(x), UiFactory.Px(y));
            rect.sizeDelta = new Vector2(UiFactory.Px(area.width), UiFactory.Px(area.height));
        }
    }
}
