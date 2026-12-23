using System;
using TMPro;
using UnityEngine;

namespace NthLife.UI
{
    /// <summary>
    /// 장면 오른쪽 아래의 핸드폰 버튼과 그 위에 펴지는 화면이에요 (게시판 3-5). 시간은 멈추지 않아요. 씬에 저장하지 않고
    /// 처음 쓸 때 만들어요.
    /// </summary>
    // shortcut: 새 글이 와도 흔들지는 않고 버튼 색과 숫자만 바꿔요. 움직임은 게시판에서 따로 부탁하면 더해요.
    public sealed class PhoneView : MonoBehaviour
    {
        /// <summary>핸드폰 버튼 크기예요. 할 일 줄이 이만큼 비켜요.</summary>
        public const float ButtonSize = 44f;

        public const float Margin = 6f;

        private UiFactory _ui;
        private ClayButton _open;
        private RectTransform _panel;
        private RectTransform _list;
        private TextMeshProUGUI _title;
        private int _unread = -1; // 프레임마다 불러도 바뀔 때만 다시 그려요

        public event Action Opened;
        public event Action BackPressed;

        public bool IsOpen => _panel.gameObject.activeSelf;

        public static PhoneView Create(UiFactory ui, RectTransform frame)
        {
            RectTransform root = ui.Node(frame, "핸드폰");
            UiFactory.Stretch(root, 0f);
            var view = root.gameObject.AddComponent<PhoneView>();
            view._ui = ui;
            view.BuildOpenButton(ui, root);
            view.BuildPanel(ui, root);
            return view;
        }

        /// <summary>안 읽은 글이 있으면 빨간 버튼에 숫자를 붙여요.</summary>
        public void SetBadge(int unread)
        {
            if (unread == _unread)
            {
                return;
            }

            _unread = unread;
            _open.SetLabel(unread > 0 ? $"폰 {unread}" : "폰");
            _open.SetKind(unread > 0 ? ButtonKind.Danger : ButtonKind.Secondary);
        }

        public void Show(PhonePage page)
        {
            _panel.gameObject.SetActive(true);
            _title.text = page.Title;
            ScreenView.Clear(_list);
            foreach (string line in page.Lines)
            {
                _ui.Text(_list, line, TextStyle.Body(12, UiTheme.Ink));
            }

            foreach (CardButton button in page.Buttons)
            {
                ClayButton view = _ui.ActionButton(_list, button.Label, button.Kind);
                UiFactory.Size(view, -1f, ButtonSize);
                view.OnClick(button.Click);
            }
        }

        public void Close() => _panel.gameObject.SetActive(false);

        private void BuildOpenButton(UiFactory ui, RectTransform root)
        {
            _open = ui.ActionButton(root, "폰", ButtonKind.Secondary);
            var button = (RectTransform)_open.transform;
            button.anchorMin = button.anchorMax = button.pivot = new Vector2(1f, 0f);
            button.sizeDelta = new Vector2(UiFactory.Px(ButtonSize), UiFactory.Px(ButtonSize));
            button.anchoredPosition = new Vector2(-UiFactory.Px(Margin), UiFactory.Px(Margin));
            _open.OnClick(() => Opened?.Invoke());
        }

        private void BuildPanel(UiFactory ui, RectTransform root)
        {
            ClayBox box = ui.Box(root, "핸드폰 화면", BoxStyle.Card(UiTheme.Surface));
            _panel = (RectTransform)box.transform;
            UiFactory.Stretch(_panel, Margin);
            ui.Column(box, 4, 8, 8);
            RectTransform head = ui.RowNode(box.Rect, "머리", 6);
            Header(head, "뒤로", () => BackPressed?.Invoke());
            _title = ui.Text(head, string.Empty, TextStyle.Heading(16));
            UiFactory.Flex(_title, 1f, 0f);
            Header(head, "닫기", Close);
            _list = ScreenParts.ScrollList(ui, box.Rect);
            Close();
        }

        private void Header(RectTransform head, string label, Action click)
        {
            ClayButton button = _ui.ActionButton(head, label, ButtonKind.Secondary);
            UiFactory.Size(button, 56f, 36f);
            button.OnClick(click);
        }
    }
}
