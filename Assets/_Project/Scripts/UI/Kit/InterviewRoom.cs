using NthLife.Characters;
using NthLife.Core;
using UnityEngine;
using UnityEngine.UI;

namespace NthLife.UI
{
    /// <summary>
    /// 면접실 그림이에요 (게시판 10). 벽과 창문 앞에 면접관이 있고, 책상이 다리를 가려 앉은 것처럼 보여요. 회사 이름을 씨앗으로
    /// 얼굴을 정해서 같은 회사는 늘 같은 사람이에요. 크기와 색은 초안이에요.
    /// </summary>
    public static class InterviewRoom
    {
        /// <summary>면접실 오브젝트 이름.</summary>
        public const string Name = "면접실";

        private const float Width = 84f;
        private const float Height = 96f;
        private const float DeskHeight = 30f;

        /// <summary>parent 아래에 그 회사의 면접실을 만들어요. 캐릭터 부품이 없으면 방만 보여요.</summary>
        public static void Build(UiFactory ui, Transform parent, string company)
        {
            ClayBox room = ui.Box(parent, Name, new BoxStyle(UiTheme.Hex(0xE6DCC8), UiTheme.Ink, 12, 2, 0));
            UiFactory.Size(room, Width, Height);
            room.Fill.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            Transform inside = room.Fill.transform;
            ClayBox window = ui.Box(inside, "창문", new BoxStyle(UiTheme.Hex(0xBFE3F0), UiTheme.Ink, 4, 1.5f, 0));
            Place(window.Rect, 22f, 62f, 28f, 24f);
            RectTransform cell = ui.Node(inside, "면접관");
            Place(cell, 0f, 8f, Height * 2f / 3f, Height - 12f);
            Dress(CharacterRig.Create(ui.Parts, cell), ui.Parts, company);
            ClayBox desk = ui.Box(inside, "책상", new BoxStyle(UiTheme.Hex(0xB9825A), UiTheme.Ink, 4, 2, 0));
            Place(desk.Rect, 0f, -4f, Width + 8f, DeskHeight + 4f);
        }

        // 아래 가운데에서 옆으로 x, 위로 y만큼 떨어진 자리예요 (시안 단위).
        private static void Place(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0f);
            rect.anchoredPosition = new Vector2(UiFactory.Px(x), UiFactory.Px(y));
            rect.sizeDelta = new Vector2(UiFactory.Px(width), UiFactory.Px(height));
        }

        private static void Dress(CharacterRig rig, CharacterParts parts, string company)
        {
            Wardrobe wardrobe = parts != null ? parts.Wardrobe : null;
            if (wardrobe == null)
            {
                return;
            }

            var random = new SystemRandom(SystemRandom.SeedOf(company));
            string gender = random.Next(2) == 0 ? "female" : "male";
            rig.DressFor(Appearance.Roll(wardrobe.Table, gender, random), gender, "worker", "office", null);
        }
    }
}
