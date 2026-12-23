using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NthLife.UI
{
    /// <summary>
    /// uGUI 요소를 시안 모양으로 만들어요. 크기 인자는 모두 시안 단위(360×640)이고 UiTheme.Unit배로 키워요.
    /// </summary>
    public sealed class UiFactory
    {
        private readonly UiAssets _assets;

        /// <summary>
        /// 글꼴과 스프라이트를 받아 만들어요.
        /// </summary>
        public UiFactory(UiAssets assets)
        {
            _assets = assets;
        }

        /// <summary>새로 만드는 글자에 곱하는 배율이에요. [글자 크기: 크게]면 1보다 커요 (결정 650).</summary>
        public float TextScale { get; set; } = 1f;

        /// <summary>세로로 쌓는 사이에 곱해요. 큰 글자면 좁혀요 (결정 650).</summary>
        public float GapScale => TextScale > 1f ? UiTheme.LargeTextGapScale : 1f;

        /// <summary>캐릭터 그림 목록.</summary>
        public CharacterSet Characters => _assets.Characters;

        /// <summary>캐릭터 부품과 착장 표. 없으면 null.</summary>
        public CharacterParts Parts => _assets.Parts;

        /// <summary>거리와 실내 장면 목록. 없으면 null.</summary>
        public SceneSet Scenes => _assets.Scenes;

        /// <summary>이름에 맞는 버튼 그림. 없으면 null.</summary>
        public Sprite Icon(string name) => _assets.Icons != null ? _assets.Icons.Find(name) : null;

        /// <summary>그림을 비율 그대로 보여 주는 칸을 만들어요.</summary>
        public Image Picture(Transform parent, string name, Sprite sprite)
        {
            Image image = Node(parent, name).gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
            return image;
        }

        /// <summary>시안 단위를 기준 해상도 픽셀로 바꿔요.</summary>
        public static float Px(float design) => design * UiTheme.Unit;

        /// <summary>
        /// 빈 RectTransform을 만들어 parent 아래에 둬요.
        /// </summary>
        public RectTransform Node(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            go.layer = parent.gameObject.layer;
            return rect;
        }

        /// <summary>
        /// 부모를 가득 채우고 inset만큼 안으로 들여요.
        /// </summary>
        public static void Stretch(RectTransform rect, float insetDesign)
        {
            float inset = Px(insetDesign);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(inset, inset);
            rect.offsetMax = new Vector2(-inset, -inset);
        }

        /// <summary>
        /// 둥근 사각형 이미지를 붙여요. 반지름은 9-slice 배율로 맞춰요.
        /// </summary>
        public Image Rounded(RectTransform rect, Color color, float radiusDesign)
        {
            Image image = rect.gameObject.AddComponent<Image>();
            Sprite sprite = _assets.Rounded != null ? _assets.Rounded : PixelPanel.Get();
            image.sprite = sprite;
            image.type = Image.Type.Sliced;
            // 점 하나는 디자인 1~2.5px: 반지름이 클수록 계단이 굵어요 (작은 칩은 가늘게).
            float dot = Mathf.Clamp(radiusDesign / 5f, 1f, 2.5f);
            float border = Mathf.Max(1f, sprite.border.x);
            image.pixelsPerUnitMultiplier = border / Mathf.Max(1f, Px(dot * border));
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        /// <summary>
        /// 테두리 + 바탕 + 그림자 상자를 만들어요. 내용은 상자 RectTransform 아래에 넣어요.
        /// 그림은 배치에서 빠진 자식(Line, Fill)에 그려요. 9-slice 이미지의 원하는 크기가 배치에 섞이지 않게요.
        /// </summary>
        public ClayBox Box(Transform parent, string name, BoxStyle style)
        {
            // 도트 화면: 글자색·옅은 선 테두리는 진한 갈색 외곽선(2px 이상)으로 그려요 (결정 305).
            if (style.Line == UiTheme.Ink || style.Line == UiTheme.Line || style.Line == UiTheme.SoftLine)
            {
                style = new BoxStyle(style.Fill, UiTheme.Outline, style.Radius, Mathf.Max(2f, style.LineWidth), style.Shadow);
            }

            RectTransform rect = Node(parent, name);
            RectTransform outer = Layer(rect, "Line", 0f);
            Image line = Rounded(outer, style.Line, style.Radius);
            Shadow shadow = style.Shadow > 0f ? AddShadow(outer.gameObject, style.Shadow) : null;
            RectTransform inner = Layer(rect, "Fill", style.LineWidth);
            Image fill = Rounded(inner, style.Fill, Mathf.Max(0f, style.Radius - style.LineWidth));
            ClayBox box = rect.gameObject.AddComponent<ClayBox>();
            box.Init(line, fill, shadow);
            return box;
        }

        /// <summary>
        /// 글자가 줄을 바꾸지 않게 해요 (칩, 꼬리표, 숫자).
        /// </summary>
        public static TextMeshProUGUI NoWrap(TextMeshProUGUI text)
        {
            text.textWrappingMode = TextWrappingModes.NoWrap;
            return text;
        }

        /// <summary>
        /// 칸이 좁으면 글자를 minDesign(시안 단위)까지 줄여 한 줄에 넣어요 (결정 576). 이미 켜져 있으면 그대로예요.
        /// </summary>
        public static TextMeshProUGUI ShrinkToFit(TextMeshProUGUI text, float minDesign)
        {
            if (!text.enableAutoSizing)
            {
                text.fontSizeMax = text.fontSize;
                text.enableAutoSizing = true;
            }

            text.fontSizeMin = Px(minDesign);
            return text;
        }

        /// <summary>
        /// 이미 만든 글자의 크기를 비율만큼 바꿔요. 줄어드는 글자는 가장 큰 크기만 바꿔서 좁은 칸에는 그대로 맞춰져요 (결정 650).
        /// </summary>
        public static void Rescale(TMP_Text text, float ratio)
        {
            if (text.enableAutoSizing)
            {
                text.fontSizeMax *= ratio;
            }
            else
            {
                text.fontSize *= ratio;
            }
        }

        /// <summary>
        /// 남는 폭을 다른 칸과 똑같이 나눠 가져요 (원하는 폭 0 + 늘어남 1).
        /// </summary>
        public static void EqualWidth(Component target)
        {
            LayoutElement element = Element(target);
            element.preferredWidth = 0f;
            element.minWidth = 0f;
            element.flexibleWidth = 1f;
        }

        private RectTransform Layer(RectTransform parent, string name, float insetDesign)
        {
            RectTransform layer = Node(parent, name);
            Stretch(layer, insetDesign);
            layer.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            return layer;
        }

        /// <summary>
        /// 흰 카드에 세로 배치를 붙여요.
        /// </summary>
        public ClayBox Card(Transform parent, string name, float spacing)
        {
            ClayBox box = Box(parent, name, BoxStyle.Card(UiTheme.Surface));
            Column(box, spacing, 12, 14);
            return box;
        }

        /// <summary>
        /// 세로 배치를 붙여요. 자식은 가로로 꽉 채워요.
        /// </summary>
        public VerticalLayoutGroup Column(Component target, float spacing, float padV, float padH)
        {
            VerticalLayoutGroup group = target.gameObject.AddComponent<VerticalLayoutGroup>();
            Configure(group, spacing * GapScale, padV, padH);
            group.childForceExpandWidth = true;
            return group;
        }

        /// <summary>
        /// 가로 배치를 붙여요. 자식은 세로 가운데에 둬요.
        /// </summary>
        public HorizontalLayoutGroup Row(Component target, float spacing, float padV, float padH)
        {
            HorizontalLayoutGroup group = target.gameObject.AddComponent<HorizontalLayoutGroup>();
            Configure(group, spacing, padV, padH);
            group.childAlignment = TextAnchor.MiddleLeft;
            return group;
        }

        /// <summary>세로 배치 노드를 만들어요.</summary>
        public RectTransform ColumnNode(Transform parent, string name, float spacing)
        {
            RectTransform rect = Node(parent, name);
            Column(rect, spacing, 0, 0);
            return rect;
        }

        /// <summary>가로 배치 노드를 만들어요.</summary>
        public RectTransform RowNode(Transform parent, string name, float spacing)
        {
            RectTransform rect = Node(parent, name);
            Row(rect, spacing, 0, 0);
            return rect;
        }

        /// <summary>
        /// 가운데 정렬 가로 노드예요. 고정 크기 요소를 세로 배치 안에서 가운데에 둘 때 써요.
        /// </summary>
        public RectTransform Centered(Transform parent, float spacing)
        {
            RectTransform rect = RowNode(parent, "Centered", spacing);
            rect.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;
            return rect;
        }

        /// <summary>
        /// 남는 공간을 차지하는 빈 칸이에요. 가로 배치 안에서는 폭만, 세로 배치 안에서는 높이만 늘어나요.
        /// (가로 줄의 빈 칸이 높이까지 늘어나면 그 줄이 세로로 남는 공간을 나눠 가져 버려요.)
        /// </summary>
        public RectTransform Spacer(Transform parent)
        {
            RectTransform rect = Node(parent, "Spacer");
            bool inRow = parent.GetComponent<HorizontalLayoutGroup>() != null;
            Flex(rect, inRow ? 1f : 0f, inRow ? 0f : 1f);
            return rect;
        }

        /// <summary>
        /// 원하는 크기를 정해요. 음수면 그 방향은 그대로 둬요.
        /// </summary>
        public static LayoutElement Size(Component target, float widthDesign, float heightDesign)
        {
            LayoutElement element = Element(target);
            if (widthDesign >= 0f)
            {
                element.preferredWidth = element.minWidth = Px(widthDesign);
            }

            if (heightDesign >= 0f)
            {
                element.preferredHeight = element.minHeight = Px(heightDesign);
            }

            return element;
        }

        /// <summary>
        /// 남는 공간을 나눠 갖는 비율을 정해요.
        /// </summary>
        public static void Flex(Component target, float width, float height)
        {
            LayoutElement element = Element(target);
            element.flexibleWidth = width;
            element.flexibleHeight = height;
        }

        /// <summary>
        /// 글자를 만들어요.
        /// </summary>
        public TextMeshProUGUI Text(Transform parent, string value, TextStyle style)
        {
            RectTransform rect = Node(parent, "Text");
            TextMeshProUGUI text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            text.font = style.Title ? _assets.TitleFont : _assets.BodyFont;
            text.fontSize = Px(style.Size) * TextScale;
            text.fontStyle = style.Bold ? FontStyles.Bold : FontStyles.Normal;
            text.color = style.Color;
            text.alignment = style.Align;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.raycastTarget = false;
            text.textPreprocessor = DotBinder.Instance;
            text.text = value;
            return text;
        }

        /// <summary>
        /// 작은 꼬리표(예: "경고", 계열)를 만들고 글자를 돌려줘요.
        /// </summary>
        public TextMeshProUGUI Tag(Transform parent, string value, Color fill, Color ink)
        {
            ClayBox box = Box(parent, "Tag", BoxStyle.Flat(fill, 6));
            Row(box, 0, 1, 6);
            return NoWrap(Text(box.Rect, value, TextStyle.Strong(10, ink)));
        }

        /// <summary>
        /// 둥근 칩(나이·형편·돈)을 만들고 글자를 돌려줘요.
        /// </summary>
        public TextMeshProUGUI Chip(Transform parent, string value, Color fill)
        {
            ClayBox box = Box(parent, "Chip", BoxStyle.Pill(fill));
            Row(box, 0, 4, 8); // 가로 안쪽 여백 8: 직장 단계 가장 긴 칩 줄이 한 줄에 들어가게 (최종 리뷰)
            return NoWrap(Text(box.Rect, value, TextStyle.Strong(12, UiTheme.Ink)));
        }

        /// <summary>
        /// 동그라미를 만들어요.
        /// </summary>
        public Image Dot(Transform parent, float sizeDesign, Color fill)
        {
            ClayBox box = Box(parent, "Dot", new BoxStyle(fill, UiTheme.Ink, sizeDesign / 2f, 1.5f, 0));
            Size(box, sizeDesign, sizeDesign);
            return box.Fill;
        }

        /// <summary>
        /// 시안 Button 모양의 행동 버튼을 만들어요 (높이 52).
        /// </summary>
        public ClayButton ActionButton(Transform parent, string label, ButtonKind kind, string icon = null)
        {
            ClayBox box = Box(parent, "Button", new BoxStyle(UiTheme.Primary, UiTheme.Ink, 16, 2, 4));
            Size(box, -1f, 52f);
            Row(box, 8, 0, 0).childAlignment = TextAnchor.MiddleCenter;
            if (icon != null)
            {
                Size(Picture(box.Rect, "아이콘", Icon(icon)), 32f, 28f);
            }

            TextStyle style = TextStyle.Heading(20).Aligned(TextAlignmentOptions.Center);
            TextMeshProUGUI text = Text(box.Rect, label, style);
            ClayButton button = box.gameObject.AddComponent<ClayButton>();
            button.Init(box, Pressable(box), text, kind);
            return button;
        }

        /// <summary>
        /// 상자를 누를 수 있게 만들어요. 눌릴 때 바탕을 조금 어둡게 해요.
        /// </summary>
        public Button Pressable(ClayBox box)
        {
            box.Line.raycastTarget = true;
            Button button = box.gameObject.AddComponent<Button>();
            button.targetGraphic = box.Fill;
            ColorBlock colors = button.colors;
            colors.highlightedColor = Color.white;
            colors.selectedColor = Color.white;
            colors.pressedColor = new Color(0.85f, 0.85f, 0.85f);
            colors.disabledColor = Color.white;
            button.colors = colors;
            return button;
        }

        /// <summary>
        /// 게이지 한 줄을 만들어요 (이름 칸 84, 막대, 숫자 칸 30).
        /// </summary>
        public GaugeBar Gauge(Transform parent)
        {
            RectTransform row = RowNode(parent, "Gauge", 8);
            RectTransform labelWrap = RowNode(row, "LabelWrap", 4);
            Size(labelWrap, 84f, -1f);
            TextMeshProUGUI label = Text(labelWrap, string.Empty, TextStyle.Strong(13, UiTheme.Ink));
            GameObject warn = Tag(labelWrap, "경고", UiTheme.Danger, Color.white).transform.parent.gameObject;
            RectTransform bar = Track(row);
            TextStyle valueStyle = TextStyle.Strong(13, UiTheme.Ink).Aligned(TextAlignmentOptions.Right);
            TextMeshProUGUI value = NoWrap(Text(row, string.Empty, valueStyle));
            Size(value, 30f, -1f);
            GaugeBar gauge = row.gameObject.AddComponent<GaugeBar>();
            gauge.Init(label, warn, bar, value);
            return gauge;
        }

        private RectTransform Track(Transform row)
        {
            ClayBox track = Box(row, "Track", new BoxStyle(UiTheme.Track, UiTheme.Ink, 6, 1.5f, 0));
            Size(track, -1f, 12f);
            Flex(track, 1f, 0f);
            RectTransform bar = Node(track.Rect, "Bar");
            float inset = Px(1.5f);
            bar.anchorMin = Vector2.zero;
            bar.anchorMax = new Vector2(0.5f, 1f);
            bar.offsetMin = new Vector2(inset, inset);
            bar.offsetMax = new Vector2(0f, -inset);
            Rounded(bar, UiTheme.Primary, 4.5f);
            return bar;
        }

        private static Shadow AddShadow(GameObject go, float lengthDesign)
        {
            Shadow shadow = go.AddComponent<Shadow>();
            shadow.effectColor = UiTheme.Shade;
            shadow.effectDistance = new Vector2(0f, -Px(lengthDesign));
            return shadow;
        }

        private static void Configure(HorizontalOrVerticalLayoutGroup group, float spacing, float padV, float padH)
        {
            int vertical = Mathf.RoundToInt(Px(padV));
            int horizontal = Mathf.RoundToInt(Px(padH));
            group.padding = new RectOffset(horizontal, horizontal, vertical, vertical);
            group.spacing = Px(spacing);
            group.childControlWidth = true;
            group.childControlHeight = true;
            group.childForceExpandWidth = false;
            group.childForceExpandHeight = false;
        }

        private static LayoutElement Element(Component target)
        {
            LayoutElement element = target.GetComponent<LayoutElement>();
            return element != null ? element : target.gameObject.AddComponent<LayoutElement>();
        }
    }

    /// <summary>
    /// " · "의 점을 다음 마디에 묶어 줄 끝에 점이 남지 않게 해요 (게시판 41). text 값은 그대로이고 그릴 때만 바꿔요.
    /// 글꼴에 없는 글자(U+00A0)를 쓰지 않으려고 nobr 태그로 띄어쓰기를 묶어요.
    /// </summary>
    public sealed class DotBinder : ITextPreprocessor
    {
        public static readonly DotBinder Instance = new DotBinder();

        public string PreprocessText(string text) => text?.Replace(" · ", " <nobr>· </nobr>");
    }
}
