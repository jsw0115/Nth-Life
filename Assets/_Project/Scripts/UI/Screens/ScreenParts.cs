using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NthLife.UI
{
    /// <summary>
    /// 여러 화면이 함께 쓰는 조각이에요: 제목 줄, 계열 그림 칸, 보기 카드.
    /// </summary>
    public static class ScreenParts
    {
        /// <summary>
        /// 큰 제목 + 작은 설명 줄.
        /// </summary>
        public static void Heading(UiFactory ui, Transform parent, string title, string subtitle)
        {
            RectTransform block = ui.ColumnNode(parent, "Heading", 2);
            ui.Text(block, title, TextStyle.Heading(24));
            if (!string.IsNullOrEmpty(subtitle))
            {
                ui.Text(block, subtitle, TextStyle.Body(12, UiTheme.Muted));
            }
        }

        /// <summary>저장된 씬의 화면 제목을 값으로 바꿔요 (게시판 43·45). column은 Heading을 만든 곳이에요.</summary>
        public static void SetHeading(Transform column, string title, string subtitle)
        {
            TMP_Text[] texts = column.Find("Heading").GetComponentsInChildren<TMP_Text>(true);
            texts[0].text = title;
            texts[1].text = subtitle;
        }

        /// <summary>
        /// 카드 위 제목 줄을 만들고 돌려줘요 (오른쪽에 꼬리표를 더 붙일 수 있음).
        /// </summary>
        public static RectTransform CardHeader(UiFactory ui, Transform card, string title)
        {
            RectTransform header = ui.RowNode(card, "Header", 6);
            ui.Text(header, title, TextStyle.Heading(16));
            return header;
        }

        /// <summary>
        /// 계열 색 정사각형 + 분류 도트 그림 (게시판 42).
        /// </summary>
        public static void CategoryTile(UiFactory ui, Transform parent, string key, float size)
        {
            UiText.CategoryColors(key, out Color tile, out _, out _);
            ClayBox box = ui.Box(parent, "Icon", new BoxStyle(tile, UiTheme.Ink, size * 0.24f, 2, 0));
            UiFactory.Size(box, size, size);
            ui.Row(box, 0, 0, 0).childAlignment = TextAnchor.MiddleCenter;
            Image picture = ui.Picture(box.Rect, "분류 그림", PixelIcons.Category(key));
            UiFactory.Size(picture, size * 0.7f, size * 0.7f);
        }

        private const float FigureHeight = 110f;
        private const int ConfettiCount = 14;

        /// <summary>
        /// 축하 줄 맨 위에 주인공과 꽃가루를 올려요 (게시판 16). dress가 없으면 아무것도 안 해요.
        /// </summary>
        public static void Celebrate(UiFactory ui, Transform lines, Action<CharacterRig> dress)
        {
            if (dress == null)
            {
                return;
            }

            CharacterRig figure = SceneArt.Figure(ui, lines, FigureHeight);
            dress(figure);
            Transform row = figure.transform.parent.parent;
            row.SetAsFirstSibling();
            for (int i = 0; i < ConfettiCount; i++)
            {
                Confetti(ui, row, i);
            }
        }

        // 가운데 캐릭터를 비우고 양옆에 흩어요. 자리는 늘 같아요.
        private static void Confetti(UiFactory ui, Transform row, int i)
        {
            RectTransform piece = ui.Node(row, "꽃가루");
            Color[] colors = { UiTheme.Primary, UiTheme.Money, UiTheme.Good, UiTheme.Danger };
            piece.gameObject.AddComponent<Image>().color = colors[i % colors.Length];
            float side = (i % 7) * 0.045f + 0.06f;
            var at = new Vector2(i < ConfettiCount / 2 ? side : 1f - side, ((i * 5) % 7) / 7f + 0.08f);
            piece.anchorMin = piece.anchorMax = at;
            piece.sizeDelta = new Vector2(UiFactory.Px(5f), UiFactory.Px(8f));
            piece.localRotation = Quaternion.Euler(0f, 0f, i * 37f);
        }

        /// <summary>
        /// SCR-03 보기 카드: 그림 칸, 이름, 계열, 비용, 효과. 못 고르면 흐리게 + "돈이 모자라요".
        /// </summary>
        public static void ChoiceCard(UiFactory ui, Transform parent, ChoiceCardData data)
        {
            Color fill = data.Warning ? UiTheme.Hex(0xFFF2F2) : UiTheme.Surface;
            ClayBox card = ui.Box(parent, data.Title, BoxStyle.Card(fill));
            ui.Row(card, 12, 11, 12); // 카드 5장과 자연 감소 줄이 작은 화면에 들어가는 여백이에요 (게시판 43)
            CategoryTile(ui, card.Rect, data.CategoryKey, 52f);
            RectTransform info = ui.ColumnNode(card.Rect, "Info", 4);
            UiFactory.Flex(info, 1f, 0f);
            CardTop(ui, info, data);
            ui.Text(info, data.Effect, TextStyle.Body(12, UiTheme.SubInk));
            if (data.Enabled)
            {
                ui.Pressable(card).onClick.AddListener(() => data.Pick());
                return;
            }

            ui.Text(info, "돈이 모자라요", TextStyle.Strong(11, UiTheme.DangerInk));
            card.gameObject.AddComponent<CanvasGroup>().alpha = 0.5f;
        }

        private static void CardTop(UiFactory ui, Transform info, ChoiceCardData data)
        {
            RectTransform top = ui.RowNode(info, "Top", 6);
            ui.Text(top, data.Title, TextStyle.Heading(18));
            UiText.CategoryColors(data.CategoryKey, out _, out Color tagFill, out Color tagInk);
            string category = data.Warning ? "경고" : UiText.Category(data.CategoryKey);
            ui.Tag(top, category, tagFill, tagInk);
            ui.Spacer(top);
            UiFactory.NoWrap(ui.Text(top, data.Cost, TextStyle.Strong(13, UiTheme.Ink)));
        }

        /// <summary>
        /// 남는 높이를 채우고 넘치면 세로로 밀어 보는 목록 칸을 만들고, 줄을 담을 내용 칸을 돌려줘요.
        /// </summary>
        public static RectTransform ScrollList(UiFactory ui, Transform parent)
        {
            RectTransform view = ui.Node(parent, "Scroll");
            UiFactory.Size(view, -1f, 44f);
            UiFactory.Flex(view, 1f, 1f);
            view.gameObject.AddComponent<RectMask2D>();
            view.gameObject.AddComponent<Image>().color = Color.clear;
            RectTransform content = ui.ColumnNode(view, "Rows", 4);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = Vector2.one;
            content.pivot = new Vector2(0.5f, 1f);
            content.sizeDelta = Vector2.zero;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            ScrollRect scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.viewport = view;
            scroll.content = content;
            return content;
        }
    }
}
