using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace NthLife.UI
{
    /// <summary>
    /// 화면 하나예요. 에디터 메뉴에서 한 번 Build해 씬에 저장하고, 실행 중에는 Bind로 값만 바꿔요.
    /// </summary>
    public abstract class ScreenView : MonoBehaviour
    {
        [SerializeField] private bool _built;

        private CanvasGroup _group;

        /// <summary>실행 중 동적 요소(카드 등)를 만들 때 쓰는 팩토리.</summary>
        protected UiFactory Ui { get; private set; }

        /// <summary>화면 바탕을 투명하게 해서 뒤의 움직이는 배경이 보이게 할지 (팝업은 어두운 막이라 아니에요).</summary>
        protected virtual bool UsesBackdrop => true;

        /// <summary>
        /// 아직 만들지 않았으면 만들고, 실행 중이면 버튼을 연결하고 움직임을 붙여요.
        /// </summary>
        public void EnsureBuilt(UiFactory ui)
        {
            Ui = ui;
            if (!_built)
            {
                Build(ui);
                _built = true;
            }

            if (Application.isPlaying)
            {
                Wire();
                AddMotion();
            }
        }

        /// <summary>보여 주고 맨 위로 올려요. 실행 중이면 부드럽게 나타나요.</summary>
        public void Show()
        {
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            if (Application.isPlaying)
            {
                PlayShow();
            }
        }

        /// <summary>숨겨요.</summary>
        public void Hide()
        {
            gameObject.SetActive(false);
        }

        /// <summary>
        /// 나타나는 움직임이에요. 화면 전체가 떠오르며 밝아지고, 안의 칸들이 차례로 톡 튀어나와요.
        /// </summary>
        protected virtual void PlayShow()
        {
            StopAllCoroutines();
            StartEnter(UiFactory.Px(10f));
            Transform content = transform.Find("Content");
            if (content != null)
            {
                StartCoroutine(UiMotion.Pop(ChildRects(content), UiMotion.PopStagger, UiMotion.PopSeconds, 0.9f));
            }
        }

        /// <summary>화면 전체가 투명에서 불투명으로, 아래(rise 픽셀)에서 제자리로 와요.</summary>
        protected void StartEnter(float rise)
        {
            if (_group == null)
            {
                _group = GetComponent<CanvasGroup>();
            }

            if (_group == null)
            {
                _group = gameObject.AddComponent<CanvasGroup>();
            }

            StartCoroutine(UiMotion.Enter(_group, (RectTransform)transform, UiMotion.EnterSeconds, rise));
        }

        /// <summary>켜져 있는 직접 자식 칸들이에요.</summary>
        protected static List<RectTransform> ChildRects(Transform parent)
        {
            var list = new List<RectTransform>(parent.childCount);
            foreach (Transform child in parent)
            {
                if (child.gameObject.activeSelf)
                {
                    list.Add((RectTransform)child);
                }
            }

            return list;
        }

        // 씬에 이미 만들어 둔 화면에도 실행할 때 붙여요: 바탕 투명, 버튼 눌림, 캐릭터 숨쉬기.
        private void AddMotion()
        {
            Image own = GetComponent<Image>();
            if (UsesBackdrop && own != null)
            {
                own.color = Color.clear;
            }

            foreach (Button button in GetComponentsInChildren<Button>(true))
            {
                if (button.GetComponent<PressFeedback>() == null)
                {
                    button.gameObject.AddComponent<PressFeedback>();
                }
            }

            SceneArt.Animate(transform);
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
            return column;
        }

        /// <summary>
        /// 동적으로 만든 자식을 지워요.
        /// </summary>
        protected static void Clear(Transform container)
        {
            for (int i = container.childCount - 1; i >= 0; i--)
            {
                GameObject child = container.GetChild(i).gameObject;
                child.SetActive(false);
                child.transform.SetParent(null, false);
                Destroy(child);
            }
        }
    }

    /// <summary>
    /// 어두운 배경 위 가운데 상자 팝업이에요 (POP-01, POP-02).
    /// </summary>
    public abstract class PopupView : ScreenView
    {
        /// <inheritdoc />
        protected override bool UsesBackdrop => false;

        /// <inheritdoc />
        protected override void PlayShow()
        {
            StopAllCoroutines();
            StartEnter(0f);
            Transform modal = transform.Find("Modal");
            if (modal != null)
            {
                var box = new List<RectTransform> { (RectTransform)modal };
                StartCoroutine(UiMotion.Pop(box, 0f, UiMotion.PopSeconds, 0.82f));
            }
        }

        /// <summary>
        /// 어두운 배경과 가운데 상자(폭 312)를 만들고 상자를 돌려줘요.
        /// </summary>
        protected RectTransform ModalColumn(UiFactory ui)
        {
            var rect = (RectTransform)transform;
            UiFactory.Stretch(rect, 0f);
            gameObject.AddComponent<Image>().color = UiTheme.Dim;
            ClayBox modal = ui.Box(rect, "Modal", new BoxStyle(UiTheme.Surface, UiTheme.Ink, 24, 2, 5));
            modal.Rect.anchorMin = modal.Rect.anchorMax = new Vector2(0.5f, 0.5f);
            modal.Rect.sizeDelta = new Vector2(UiFactory.Px(312f), 0f);
            ui.Column(modal, 12, 22, 18).childAlignment = TextAnchor.UpperCenter;
            modal.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            return modal.Rect;
        }
    }
}
