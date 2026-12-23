using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NthLife.UI
{
    /// <summary>
    /// 화면 하나예요. 에디터 메뉴에서 한 번 Build해 씬에 저장하고, 실행 중에는 Bind로 값만 바꿔요.
    /// 나타날 때는 내용이 살짝 떠오르며 서서히 보여요 (사라질 때는 바로, 결정 301).
    /// </summary>
    public abstract class ScreenView : MonoBehaviour
    {
        /// <summary>나타나는 시간(초).</summary>
        public const float EnterSeconds = 0.24f;

        private const float RiseDesign = 10f;

        // 새로 그린 뒤 버튼을 받지 않는 시간(초, 실제 시간). 제안값 (구현계획_직장말풍선 최종 리뷰 Important 2).
        private const float InputLockSeconds = 0.4f;

        [SerializeField] private bool _built;
        [SerializeField] private CanvasGroup _fade;
        [SerializeField] private RectTransform _rise;

        private float _lockedAt = float.NegativeInfinity;

        /// <summary>지금 시각(초)을 주는 시계예요. 기본은 <see cref="Time.unscaledTime"/>이고, 테스트가 바꿔 끼워요.</summary>
        public Func<float> Clock { get; set; } = () => Time.unscaledTime;

        /// <summary>마지막으로 <see cref="LockInput"/>을 부른 뒤 0.4초가 안 지나 버튼을 무시하는 중인지.</summary>
        public bool InputLocked => Clock() - _lockedAt < InputLockSeconds;

        /// <summary>실행 중 동적 요소(카드 등)를 만들 때 쓰는 팩토리.</summary>
        protected UiFactory Ui { get; private set; }

        /// <summary>
        /// 아직 만들지 않았으면 만들고, 실행 중이면 버튼을 연결해요.
        /// </summary>
        public void EnsureBuilt(UiFactory ui)
        {
            Ui = ui;
            if (!_built)
            {
                Build(ui);
                _built = true;
            }

            foreach (TMP_Text text in GetComponentsInChildren<TMP_Text>(true))
            {
                text.textPreprocessor = DotBinder.Instance; // 저장된 화면의 글자에도 붙여요 (저장되지 않는 값이에요)
            }

            if (Application.isPlaying)
            {
                Wire();
            }
        }

        /// <summary>보여 주고 맨 위로 올려요.</summary>
        public void Show()
        {
            bool wasHidden = !gameObject.activeSelf;
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            if (wasHidden && Application.isPlaying && _fade != null)
            {
                StopAllCoroutines();
                StartCoroutine(Enter());
            }
        }

        /// <summary>나타나는 중 t초의 (투명도, 아래로 내려간 정도 0~1). 처음엔 빨리, 끝에선 천천히 움직여요.</summary>
        public static Vector2 EnterAt(float seconds)
        {
            float t = Mathf.Clamp01(seconds / EnterSeconds);
            float eased = 1f - (1f - t) * (1f - t) * (1f - t);
            return new Vector2(eased, 1f - eased);
        }

        private IEnumerator Enter()
        {
            for (float time = 0f; time < EnterSeconds; time += Time.unscaledDeltaTime)
            {
                Place(EnterAt(time));
                yield return null;
            }

            Place(EnterAt(EnterSeconds));
        }

        private void Place(Vector2 state)
        {
            _fade.alpha = state.x;
            if (_rise != null)
            {
                _rise.anchoredPosition = new Vector2(0f, -UiFactory.Px(RiseDesign) * state.y);
            }
        }

        /// <summary>나타날 때 서서히 보일 묶음과 살짝 떠오를 칸을 정해요 (Build 안에서).</summary>
        protected void SetEntrance(CanvasGroup fade, RectTransform rise)
        {
            _fade = fade;
            _rise = rise;
        }

        /// <summary>잠깐 버튼을 받지 않아요. 앞 화면을 두 번 누른 손가락이 새로 그린 버튼을 누르지 않게요.</summary>
        protected void LockInput() => _lockedAt = Clock();

        /// <summary>잠겨 있지 않을 때만 할 일을 불러요.</summary>
        protected Action Unlocked(Action action)
        {
            return () =>
            {
                if (!InputLocked)
                {
                    action?.Invoke();
                }
            };
        }

        /// <summary>숨겨요.</summary>
        public void Hide()
        {
            gameObject.SetActive(false);
        }

        /// <summary>계층을 만들어요 (에디터에서 한 번).</summary>
        protected abstract void Build(UiFactory ui);

        /// <summary>버튼에 할 일을 연결해요 (실행 중 한 번).</summary>
        protected abstract void Wire();

        /// <summary>
        /// 화면 바탕과 세로 배치 내용 칸을 만들어요 (위아래 18, 양옆 16, 간격 10).
        /// </summary>
        protected RectTransform ScreenColumn(UiFactory ui)
        {
            var rect = (RectTransform)transform;
            UiFactory.Stretch(rect, 0f);
            Image background = gameObject.AddComponent<Image>();
            background.color = UiTheme.Background;
            RectTransform column = ui.Node(rect, "Content");
            UiFactory.Stretch(column, 0f);
            ui.Column(column, 10, 18, 16);
            SetEntrance(column.gameObject.AddComponent<CanvasGroup>(), column);
            return column;
        }

        /// <summary>
        /// 동적으로 만든 자식을 지워요.
        /// </summary>
        protected internal static void Clear(Transform container)
        {
            for (int i = container.childCount - 1; i >= 0; i--)
            {
                GameObject child = container.GetChild(i).gameObject;
                child.SetActive(false);
                child.transform.SetParent(null, false);
                if (Application.isPlaying)
                {
                    Destroy(child);
                }
                else
                {
                    DestroyImmediate(child); // 편집 모드 테스트에서는 Destroy를 못 써요
                }
            }
        }
    }

    /// <summary>
    /// 어두운 배경 위 가운데 상자 팝업이에요 (POP-01, POP-02).
    /// </summary>
    public abstract class PopupView : ScreenView
    {
        /// <summary>어두운 배경 오브젝트 이름 (테스트·씬 확인용).</summary>
        public const string DimName = "어두운 배경";

        private const float SafeAreaReach = 200f; // 안전 영역 밖(노치·홈 막대)까지 덮게 넘치는 길이 (시안 단위, 게시판 27)

        /// <summary>
        /// 어두운 배경과 가운데 상자(폭 312)를 만들고 상자를 돌려줘요.
        /// </summary>
        protected RectTransform ModalColumn(UiFactory ui)
        {
            var rect = (RectTransform)transform;
            UiFactory.Stretch(rect, 0f);
            Image dim = ui.Picture(rect, DimName, null);
            UiFactory.Stretch(dim.rectTransform, -SafeAreaReach);
            dim.preserveAspect = false;
            dim.color = UiTheme.Dim;
            dim.raycastTarget = true; // 뒤 화면을 누르지 못하게 해요
            ClayBox modal = ui.Box(rect, "Modal", new BoxStyle(UiTheme.Surface, UiTheme.Ink, 24, 2, 5));
            modal.Rect.anchorMin = modal.Rect.anchorMax = new Vector2(0.5f, 0.5f);
            modal.Rect.sizeDelta = new Vector2(UiFactory.Px(312f), 0f);
            ui.Column(modal, 12, 22, 18).childAlignment = TextAnchor.UpperCenter;
            modal.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            SetEntrance(gameObject.AddComponent<CanvasGroup>(), modal.Rect);
            return modal.Rect;
        }

        /// <summary>팝업 가운데의 얼굴 칸을 만들어요. 그림의 위쪽(머리와 어깨)만 잘라 보여요.</summary>
        protected static RawImage BuildFace(UiFactory ui, Transform modal)
        {
            RectTransform frame = ui.Node(modal, "Face");
            UiFactory.Size(frame, -1f, 52f);
            RectTransform picture = ui.Node(frame, "Picture");
            picture.sizeDelta = new Vector2(UiFactory.Px(64f), UiFactory.Px(52f));
            var image = picture.gameObject.AddComponent<RawImage>();
            image.uvRect = new Rect(0f, 0.36f, 1f, 0.59f);
            image.raycastTarget = false;
            return image;
        }

        /// <summary>얼굴을 보여 줘요. 얼굴이 없으면 칸을 숨겨요.</summary>
        protected static void BindFace(RawImage picture, Texture2D face)
        {
            // shortcut: 얼굴 칸이 생기기 전에 저장된 씬에는 칸이 없어요. 씬을 다시 만들면 보여요.
            if (picture == null)
            {
                return;
            }

            picture.texture = face;
            picture.transform.parent.gameObject.SetActive(face != null);
        }
    }
}
