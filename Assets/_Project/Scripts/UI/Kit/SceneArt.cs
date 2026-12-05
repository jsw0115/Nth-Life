using UnityEngine;
using UnityEngine.UI;

namespace NthLife.UI
{
    /// <summary>
    /// 캐릭터와 방 장면이에요 (시안의 ScenePlaceholder). 부품 캐릭터가 있으면 보여 주고(결정 297),
    /// 없으면 기본 도형 자리를 보여 줘요.
    /// 좌표는 시안의 328 폭 장면에서 가져왔고 위쪽 가운데를 기준으로 둬요.
    /// </summary>
    public static class SceneArt
    {
        private const float SceneWidth = 328f;
        private const float FootGap = 3f;

        /// <summary>
        /// heightDesign 높이의 장면을 parent 아래에 만들어요. offsets는 캐릭터마다 가운데에서 옆으로 떨어진 거리예요.
        /// </summary>
        public static CharacterView Build(UiFactory ui, Transform parent, float heightDesign, params float[] offsets)
        {
            var style = new BoxStyle(UiTheme.Hex(0xFFE9CC), UiTheme.Ink, 16, 2, 3);
            ClayBox room = ui.Box(parent, "장면", style);
            UiFactory.Size(room, -1f, heightDesign);
            room.Fill.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            var inside = (RectTransform)room.Fill.transform;
            Furniture(ui, inside);
            RectTransform placeholder = ui.Node(inside, "도형 자리");
            UiFactory.Stretch(placeholder, 0f);
            Placeholder(ui, placeholder);
            float[] places = offsets.Length > 0 ? offsets : new[] { 0f };
            CharacterView view = room.gameObject.AddComponent<CharacterView>();
            view.Init(Slots(ui, inside, heightDesign - FootGap * 2f, places), placeholder.gameObject);
            view.Show();
            return view;
        }

        private static void Furniture(UiFactory ui, RectTransform room)
        {
            SceneSet.Scene home = ui.Scenes != null ? ui.Scenes.Find("home") : null;
            if (home != null)
            {
                Image back = ui.Picture(room, "배경", home.back);
                back.rectTransform.pivot = new Vector2(0.5f, 0f);
                var fitter = back.gameObject.AddComponent<AspectRatioFitter>();
                fitter.aspectRatio = 1f;
                fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                return;
            }

            Floor(ui, room);
            Shape(ui, room, new Rect(22, 16, 64, 46), UiTheme.Hex(0xBFE3FF), 8, true);
            Shape(ui, room, new Rect(228, 52, 80, 30), UiTheme.Hex(0xC98F5E), 6, true);
            Shape(ui, room, new Rect(240, 30, 30, 22), Color.white, 4, true);
        }

        private static void Placeholder(UiFactory ui, RectTransform area)
        {
            Shape(ui, area, new Rect(146, 52, 40, 44), UiTheme.Primary, 14, true);
            Shape(ui, area, new Rect(142, 14, 48, 48), UiTheme.Hex(0xFFE0C2), 24, true);
            Shape(ui, area, new Rect(156, 35, 5, 6), UiTheme.Ink, 3, false);
            Shape(ui, area, new Rect(171, 35, 5, 6), UiTheme.Ink, 3, false);
        }

        /// <summary>
        /// heightDesign 높이 줄에 2:3 칸을 가운데 두고 부품 캐릭터를 넣어요 (버튼 안 그림 등).
        /// </summary>
        public static CharacterRig Figure(UiFactory ui, Transform parent, float heightDesign)
        {
            RectTransform row = ui.Node(parent, "그림");
            UiFactory.Size(row, -1f, heightDesign);
            RectTransform cell = ui.Node(row, "칸");
            cell.anchorMin = cell.anchorMax = cell.pivot = new Vector2(0.5f, 0f);
            cell.sizeDelta = new Vector2(UiFactory.Px(heightDesign * 2f / 3f), UiFactory.Px(heightDesign));
            return CharacterRig.Create(ui.Parts, cell);
        }

        // 캐릭터 칸은 2:3 비율이고 발끝이 아래 가운데예요 (아트 가이드 4장).
        private static CharacterRig[] Slots(UiFactory ui, RectTransform room, float height, float[] offsets)
        {
            var slots = new CharacterRig[offsets.Length];
            for (int i = 0; i < offsets.Length; i++)
            {
                RectTransform rect = ui.Node(room, "캐릭터");
                rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0f);
                rect.anchoredPosition = new Vector2(UiFactory.Px(offsets[i]), UiFactory.Px(FootGap));
                rect.sizeDelta = new Vector2(UiFactory.Px(height * 2f / 3f), UiFactory.Px(height));
                slots[i] = CharacterRig.Create(ui.Parts, rect);
            }

            return slots;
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
