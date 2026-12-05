using UnityEngine;

namespace NthLife.UI
{
    /// <summary>
    /// 도트 모서리 상자 그림이에요 (결정 305). 9×9 점 흰 네모의 네 모서리를 계단으로 깎은 9-slice 스프라이트라서
    /// 색을 입히면 어떤 크기의 카드·버튼·칩에도 쓸 수 있고, 늘어나도 모서리 계단이 또렷해요(Point 필터).
    /// 화면은 에디터가 이 그림을 PNG 에셋(PixelPanel.png)으로 저장해서 쓰고, 에셋이 없을 때만 코드로 만들어 써요.
    /// </summary>
    public static class PixelPanel
    {
        /// <summary>모서리 한 쪽의 점 수 (9-slice 테두리 크기).</summary>
        public const int Border = 3;

        private static Sprite s_sprite;

        /// <summary>도트 모서리 9-slice 스프라이트.</summary>
        public static Sprite Get()
        {
            if (s_sprite != null)
            {
                return s_sprite;
            }

            Texture2D texture = Draw().ToTexture("도트 상자");
            const int size = Border * 3;
            var rect = new Rect(0f, 0f, size, size);
            var slice = new Vector4(Border, Border, Border, Border);
            s_sprite = Sprite.Create(texture, rect, new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, slice);
            s_sprite.name = "도트 상자";
            s_sprite.hideFlags = HideFlags.HideAndDontSave;
            return s_sprite;
        }

        /// <summary>9×9 점 그림 (에디터가 PNG 에셋으로 저장할 때도 이걸 써요).</summary>
        public static PixelCanvas Draw()
        {
            const int size = Border * 3;
            var canvas = new PixelCanvas(size, size);
            canvas.Rect(0, 0, size, size, new Color32(255, 255, 255, 255));
            Notch(canvas, 0, 0, 1, 1);
            Notch(canvas, size - 1, 0, -1, 1);
            Notch(canvas, 0, size - 1, 1, -1);
            Notch(canvas, size - 1, size - 1, -1, -1);
            return canvas;
        }

        // 모서리 점과 그 옆 두 점을 지워서 45도 계단을 만들어요 (dx, dy는 안쪽 방향).
        private static void Notch(PixelCanvas canvas, int x, int y, int dx, int dy)
        {
            canvas.Set(x, y, default);
            canvas.Set(x + dx, y, default);
            canvas.Set(x, y + dy, default);
        }
    }
}
