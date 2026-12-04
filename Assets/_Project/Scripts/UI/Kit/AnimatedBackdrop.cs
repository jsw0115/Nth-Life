using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace NthLife.UI
{
    /// <summary>
    /// 모든 화면 뒤에 깔리는 움직이는 배경이에요 (제안, 아트 방향은 결정 95로 미정).
    /// 분홍·크림·복숭아색 세로 그라데이션 위에 큰 색 얼룩, 천천히 흐르는 점무늬, 떠오르는 비눗방울과 하트,
    /// 깜빡이는 반짝이를 올리고, 가장자리를 살짝 어둡게 해서 깊이를 줘요. 그림 파일은 없고 코드로 구워요.
    /// 자신만의 Canvas를 가져서 배경이 움직여도 앞쪽 화면 UI를 다시 그리지 않아요.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AnimatedBackdrop : MonoBehaviour
    {
        private const float DotTile = 108f;
        private const int Seed = 20261204;
        private static readonly Color s_dotTint = new Color(1f, 0.74f, 0.82f, 0.26f);
        private static readonly Vector2 s_dotDrift = new Vector2(0.012f, -0.008f);

        private readonly List<Floater> _floaters = new List<Floater>();
        private readonly List<Object> _owned = new List<Object>();
        private readonly Dictionary<FloaterKind, Sprite> _sprites = new Dictionary<FloaterKind, Sprite>();
        private RectTransform _rect;
        private RawImage _dots;
        private Vector2 _dotOffset;
        private float _clock;

        /// <summary>
        /// holder에 배경을 붙여요. 이미 붙어 있으면 그대로 둬요.
        /// </summary>
        public static AnimatedBackdrop Install(Transform holder)
        {
            var existing = holder.GetComponent<AnimatedBackdrop>();
            return existing != null ? existing : holder.gameObject.AddComponent<AnimatedBackdrop>();
        }

        private void Awake()
        {
            _rect = (RectTransform)transform;
            if (GetComponent<Canvas>() == null)
            {
                gameObject.AddComponent<Canvas>();
            }

            Image own = GetComponent<Image>();
            if (own != null)
            {
                own.raycastTarget = false;
            }

            Build(new System.Random(Seed));
        }

        private void Update()
        {
            Vector2 area = _rect.rect.size;
            if (area.x < 1f || area.y < 1f)
            {
                return;
            }

            _clock += Time.unscaledDeltaTime;
            ScrollDots(area);
            foreach (Floater floater in _floaters)
            {
                floater.Tick(_clock, area);
            }
        }

        private void OnDestroy()
        {
            foreach (Object item in _owned)
            {
                if (item != null)
                {
                    Destroy(item);
                }
            }
        }

        // 그리는 순서가 곧 앞뒤 순서예요: 그라데이션 → 얼룩 → 점무늬 → 방울·하트·반짝이 → 가장자리 어둡게.
        private void Build(System.Random rng)
        {
            Texture2D gradient = Own(BackdropArt.Gradient(UiTheme.BackdropTop, UiTheme.BackdropMid,
                UiTheme.BackdropBottom, 64));
            AddLayer("Gradient", gradient, Color.white);
            AddFloaters(rng, BackdropRecipe.Behind);
            Texture2D dots = Own(BackdropArt.Bake("Backdrop Dots", 64, BackdropArt.Dots, TextureWrapMode.Repeat));
            _dots = AddLayer("Dots", dots, s_dotTint);
            AddFloaters(rng, BackdropRecipe.Front);
            Texture2D vignette = Own(BackdropArt.Bake("Backdrop Vignette", 64, BackdropArt.Vignette,
                TextureWrapMode.Clamp));
            AddLayer("Vignette", vignette, UiTheme.Hex(0xB07A5A));
        }

        private void ScrollDots(Vector2 area)
        {
            _dotOffset += s_dotDrift * Time.unscaledDeltaTime;
            _dotOffset = new Vector2(Mathf.Repeat(_dotOffset.x, 1f), Mathf.Repeat(_dotOffset.y, 1f));
            _dots.uvRect = new Rect(_dotOffset.x, _dotOffset.y, area.x / DotTile, area.y / DotTile);
        }

        private void AddFloaters(System.Random rng, BackdropRecipe[] recipes)
        {
            foreach (BackdropRecipe recipe in recipes)
            {
                for (int i = 0; i < recipe.Count; i++)
                {
                    FloaterSpec spec = MakeSpec(rng, recipe);
                    Image image = AddSprite(recipe.Kind.ToString() + " " + i, SpriteFor(recipe.Kind));
                    _floaters.Add(new Floater(spec, image));
                }
            }
        }

        private static FloaterSpec MakeSpec(System.Random rng, BackdropRecipe recipe)
        {
            bool blob = recipe.Kind == FloaterKind.Blob;
            float speed = Range(rng, recipe.SpeedMin, recipe.SpeedMax);
            return new FloaterSpec
            {
                Kind = recipe.Kind,
                X = Range(rng, blob ? 0.1f : 0.06f, blob ? 0.9f : 0.94f),
                Y = Range(rng, blob ? 0.1f : 0f, blob ? 0.9f : 1f),
                Speed = speed,
                SwaySpeed = blob ? speed * 0.8f : Range(rng, 0.5f, 1.1f),
                Sway = Range(rng, recipe.SwayMin, recipe.SwayMax),
                Phase = Range(rng, 0f, Mathf.PI * 2f),
                Tilt = recipe.Tilt,
                Alpha = Range(rng, recipe.AlphaMin, recipe.AlphaMax),
                Size = Range(rng, recipe.SizeMin, recipe.SizeMax),
                Tint = recipe.Tints[rng.Next(recipe.Tints.Length)],
            };
        }

        private Sprite SpriteFor(FloaterKind kind)
        {
            if (_sprites.TryGetValue(kind, out Sprite sprite))
            {
                return sprite;
            }

            Texture2D texture = Own(BackdropArt.Bake("Backdrop " + kind, 96, ShapeOf(kind), TextureWrapMode.Clamp));
            sprite = Own(BackdropArt.ToSprite(texture));
            _sprites[kind] = sprite;
            return sprite;
        }

        private static System.Func<float, float, float> ShapeOf(FloaterKind kind)
        {
            switch (kind)
            {
                case FloaterKind.Bubble:
                    return BackdropArt.Bubble;
                case FloaterKind.Heart:
                    return BackdropArt.Heart;
                case FloaterKind.Sparkle:
                    return BackdropArt.Sparkle;
                default:
                    return BackdropArt.Soft;
            }
        }

        private RawImage AddLayer(string layerName, Texture texture, Color tint)
        {
            var go = new GameObject(layerName, typeof(RectTransform), typeof(RawImage));
            go.layer = gameObject.layer;
            var rect = (RectTransform)go.transform;
            rect.SetParent(transform, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            RawImage image = go.GetComponent<RawImage>();
            image.texture = texture;
            image.color = tint;
            image.raycastTarget = false;
            return image;
        }

        private Image AddSprite(string spriteName, Sprite sprite)
        {
            var go = new GameObject(spriteName, typeof(RectTransform), typeof(Image));
            go.layer = gameObject.layer;
            go.transform.SetParent(transform, false);
            Image image = go.GetComponent<Image>();
            image.sprite = sprite;
            return image;
        }

        private T Own<T>(T item) where T : Object
        {
            _owned.Add(item);
            return item;
        }

        private static float Range(System.Random rng, float min, float max)
        {
            return min + (float)rng.NextDouble() * (max - min);
        }
    }
}
