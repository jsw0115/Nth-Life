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
        private const float SceneWidth = 328f;

        /// <summary>
        /// heightDesign 높이의 장면을 parent 아래에 만들어요.
        /// </summary>
        public static void Build(UiFactory ui, Transform parent, float heightDesign)
        {
            var style = new BoxStyle(UiTheme.Hex(0xFFE9CC), UiTheme.Ink, 16, 2, 3);
            ClayBox room = ui.Box(parent, "장면 자리 (아트 미정)", style);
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
