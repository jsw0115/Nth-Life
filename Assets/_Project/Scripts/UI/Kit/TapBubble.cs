using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NthLife.UI
{
    /// <summary>
    /// 수업 중 캐릭터 머리 위에 뜨는 말풍선이에요 (하루 흐름 ★3). 흰 둥근 말풍선 안에 도트 음표가 있고 그 아래에
    /// 작은 이름표 띠("언어!")가 붙어요. 나타날 때 살짝 튀어나오고, 떠 있는 동안 위아래로 흔들리고, 남은 수명이
    /// 1초 이하이면 깜빡여요. 누르면 짧게 커졌다 사라져요. 누르는 칸은 그림보다 넉넉해요(44pt 이상).
    /// </summary>
    public sealed class TapBubble : MonoBehaviour
    {
        /// <summary>튀어나오는 시간(초).</summary>
        public const float PopInSeconds = 0.25f;

        /// <summary>누른 뒤 커졌다 사라지는 시간(초).</summary>
        public const float PopOutSeconds = 0.2f;

        /// <summary>남은 수명이 이 초 이하이면 깜빡여요.</summary>
        public const float BlinkBelow = 1f;

        private const float BlinkPeriod = 0.25f;
        private const float BlinkDim = 0.35f;
        private const float BobDesign = 2f;
        private const float BobHz = 1.2f;
        private const float PopScale = 1.4f;
        private const float StartScale = 0.2f;
        private const float Width = 60f; // 누르는 칸 (시안 단위)
        private const float Height = 70f;
        private const float ArtSize = 44f; // 말풍선 그림 (점 하나가 시안 2단위)

        [SerializeField] private RectTransform _art;
        [SerializeField] private Image _icon;
        [SerializeField] private TextMeshProUGUI _label;
        [SerializeField] private Button _button;
        [SerializeField] private CanvasGroup _group;

        private float _age;
        private float _remaining = float.MaxValue;
        private float _popLeft;
        private Action _onTap;

        /// <summary>보이는지 (누른 뒤 사라지는 중도 보여요).</summary>
        public bool Shown => gameObject.activeSelf;

        /// <summary>누른 뒤 커졌다 사라지는 중.</summary>
        public bool Popping => _popLeft > 0f;

        /// <summary>지금 그림 크기 배율.</summary>
        public float Scale => _art.localScale.x;

        /// <summary>지금 불투명도.</summary>
        public float Alpha => _group.alpha;

        /// <summary>지금 위아래 흔들림 (시안 단위).</summary>
        public float Bob { get; private set; }

        /// <summary>이름표 띠 글자.</summary>
        public string Label => _label.text;

        /// <summary>parent 아래에 감춘 채로 만들어요. 오브젝트 이름은 <see cref="TownMap.TapBubbleName"/>이에요.</summary>
        public static TapBubble Create(UiFactory ui, RectTransform parent)
        {
            RectTransform root = ui.Node(parent, TownMap.TapBubbleName);
            root.anchorMin = root.anchorMax = new Vector2(0.5f, 0.5f);
            root.pivot = new Vector2(0.5f, 0f);
            root.sizeDelta = new Vector2(UiFactory.Px(Width), UiFactory.Px(Height));
            TapBubble bubble = root.gameObject.AddComponent<TapBubble>();
            bubble.Build(ui, root);
            root.gameObject.SetActive(false);
            return bubble;
        }

        /// <summary>누르면 부를 일을 이어요 (실행 중 한 번). 코드로 그린 그림도 여기서 다시 끼워요.</summary>
        public void Wire(Action onTap)
        {
            _onTap = onTap;
            _icon.sprite = PixelIcons.NoteBubble();
            _button.onClick.RemoveAllListeners();
            _button.onClick.AddListener(Press);
        }

        /// <summary>
        /// 이름표 글자와 남은 수명(초)으로 보여요. 비우면 감춰요. 감춰져 있었으면 튀어나오기부터 시작해요.
        /// </summary>
        public void Show(string label, float remaining, Sprite picture = null)
        {
            if (string.IsNullOrEmpty(label))
            {
                Hide();
                return;
            }

            if (Popping)
            {
                return;
            }

            _remaining = remaining;
            _icon.sprite = picture != null ? picture : PixelIcons.NoteBubble();
            if (_label.text != label)
            {
                _label.text = label;
            }

            if (!Shown)
            {
                Begin();
            }
        }

        /// <summary>감춰요. 누른 뒤 사라지는 중이면 끝까지 보여 준 뒤 사라져요.</summary>
        public void Hide()
        {
            if (!Popping && Shown)
            {
                gameObject.SetActive(false);
            }
        }

        /// <summary>눌렀어요. 보일 때 한 번만 알려요.</summary>
        public void Press()
        {
            if (!Shown || Popping)
            {
                return;
            }

            _popLeft = PopOutSeconds;
            _onTap?.Invoke();
        }

        /// <summary>시간을 흘려 튀어나오기·흔들림·깜빡임·사라지기를 움직여요.</summary>
        public void Step(float seconds)
        {
            if (!Shown)
            {
                return;
            }

            _age += seconds;
            if (Popping)
            {
                _popLeft -= seconds;
                if (_popLeft <= 0f)
                {
                    _popLeft = 0f;
                    gameObject.SetActive(false);
                    return;
                }
            }

            Apply();
        }

        /// <summary>
        /// at을 [min + half, max − half] 안으로 넣어요. 칸이 half×2보다 좁으면 가운데예요 (화면 밖으로 나가지 않게).
        /// </summary>
        public static float KeepInside(float at, float half, float min, float max)
        {
            if (max - min < half * 2f)
            {
                return (min + max) / 2f;
            }

            return Mathf.Clamp(at, min + half, max - half);
        }

        /// <summary>튀어나오는 크기 (0에서 조금 넘쳤다가 1로, ease-out-back).</summary>
        public static float AppearScale(float age)
        {
            float t = Mathf.Clamp01(age / PopInSeconds) - 1f;
            const float c1 = 1.70158f;
            float eased = 1f + (c1 + 1f) * t * t * t + c1 * t * t;
            return Mathf.LerpUnclamped(StartScale, 1f, eased);
        }

        /// <summary>남은 수명이 1초 이하이면 반 박자씩 흐려져요.</summary>
        public static float BlinkAlpha(float age, float remaining)
        {
            if (remaining > BlinkBelow)
            {
                return 1f;
            }

            return Mathf.Repeat(age, BlinkPeriod) < BlinkPeriod / 2f ? 1f : BlinkDim;
        }

        private void Begin()
        {
            _age = 0f;
            _popLeft = 0f;
            gameObject.SetActive(true);
            Apply();
        }

        private void Apply()
        {
            float pop = _popLeft / PopOutSeconds;
            float scale = Popping ? Mathf.Lerp(PopScale, 1f, pop) : AppearScale(_age);
            Bob = Popping ? 0f : Mathf.Sin(_age * BobHz * Mathf.PI * 2f) * BobDesign;
            _art.localScale = new Vector3(scale, scale, 1f);
            _art.anchoredPosition = new Vector2(0f, UiFactory.Px(Bob));
            _group.alpha = Popping ? pop : BlinkAlpha(_age, _remaining);
        }

        // 투명한 누르는 칸 아래에 그림 묶음(말풍선 + 이름표)을 두어, 묶음만 커지고 흔들려요.
        private void Build(UiFactory ui, RectTransform root)
        {
            Image hit = root.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            _group = root.gameObject.AddComponent<CanvasGroup>();
            _art = ui.Node(root, "그림 묶음");
            _art.anchorMin = _art.anchorMax = _art.pivot = new Vector2(0.5f, 0f);
            _art.sizeDelta = root.sizeDelta;
            _icon = ui.Picture(_art, "말풍선 그림", PixelIcons.NoteBubble());
            RectTransform icon = _icon.rectTransform;
            icon.anchorMin = icon.anchorMax = icon.pivot = new Vector2(0.5f, 1f);
            icon.sizeDelta = Vector2.one * UiFactory.Px(ArtSize);
            BuildTag(ui);
            _button = root.gameObject.AddComponent<Button>();
            _button.targetGraphic = _icon;
            _button.onClick.AddListener(Press);
        }

        // 말풍선 꼬리 바로 아래의 작은 이름표 띠예요. 너비는 글자에 맞춰요.
        private void BuildTag(UiFactory ui)
        {
            RectTransform row = ui.RowNode(_art, "이름표", 0);
            row.anchorMin = row.anchorMax = row.pivot = new Vector2(0.5f, 0f);
            row.sizeDelta = new Vector2(UiFactory.Px(40f), UiFactory.Px(20f));
            row.gameObject.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            ClayBox pill = ui.Box(row, "띠", BoxStyle.Pill(UiTheme.Money));
            ui.Row(pill, 0, 1, 7).childAlignment = TextAnchor.MiddleCenter;
            _label = UiFactory.NoWrap(ui.Text(pill.Rect, string.Empty, TextStyle.Strong(10, UiTheme.Ink)));
            _label.raycastTarget = false;
        }
    }
}
