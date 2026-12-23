using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NthLife.UI
{
    /// <summary>
    /// SB-11 [돈] 메뉴: 화면을 덮는 상세 화면이에요. 머리 3줄(가진 돈·순자산·파이어족 막대) → 탭 4개 → 스크롤 없는 줄 목록
    /// (줄 8개, 줄마다 버튼 5개를 미리 만들고 남는 것은 숨겨요) → 고지 → [닫기]. 시간이 멈추는 일은 컨트롤러가 해요
    /// (구현계획_돈메뉴 Task 5, 결정 370). 줄을 그리는 코드는 MoneyMenuView.Rows.cs에 있어요.
    /// </summary>
    public sealed partial class MoneyMenuView : ScreenView
    {
        private const float TabHeight = 34f;
        private const float FireBarHeight = 10f;
        private const float ColumnSpacing = 6f; // 화면이 작아서 기본 간격(10)보다 좁게 둬요

        private static readonly MoneyTab[] s_tabs =
            { MoneyTab.House, MoneyTab.Saving, MoneyTab.Stock, MoneyTab.Lottery };
        private static readonly string[] s_tabNames = { "집", "예금·적금", "주식", "복권" }; // 이름은 제안

        [SerializeField] private TextMeshProUGUI _cash;
        [SerializeField] private TextMeshProUGUI _net;
        [SerializeField] private TextMeshProUGUI _fire;
        [SerializeField] private RectTransform _fireBar;
        [SerializeField] private ClayButton[] _tabButtons;
        [SerializeField] private ClayBox[] _tabBoxes;
        [SerializeField] private TextMeshProUGUI _notice;
        [SerializeField] private ClayButton _close;

        /// <summary>탭을 눌렀을 때.</summary>
        public event Action<MoneyTab> TabPicked;

        /// <summary>[닫기]를 눌렀을 때.</summary>
        public event Action Closed;

        /// <summary>값을 보여 줘요. 버튼 동작은 데이터 안의 Action이에요.</summary>
        public void Bind(MoneyMenuData data)
        {
            _cash.text = data.Cash;
            _net.text = data.NetWorth;
            _fire.text = data.FireText;
            _fire.transform.parent.gameObject.SetActive(data.FireText.Length > 0); // 글자가 없으면 막대까지 감춰요 (게시판 78)
            float fill = Mathf.Clamp01(data.FireFill);
            _fireBar.gameObject.SetActive(fill > 0f);
            _fireBar.anchorMax = new Vector2(fill, 1f);
            ShowTabs(data.Tab);
            BindRows(data);
            _notice.text = data.Notice;
            _notice.gameObject.SetActive(!string.IsNullOrEmpty(data.Notice));
        }

        /// <inheritdoc />
        protected override void Build(UiFactory ui)
        {
            RectTransform column = ScreenColumn(ui);
            column.GetComponent<VerticalLayoutGroup>().spacing = UiFactory.Px(ColumnSpacing) * ui.GapScale;
            _cash = ui.Text(column, string.Empty, TextStyle.Heading(24));
            _net = ui.Text(column, string.Empty, TextStyle.Strong(13, UiTheme.SubInk));
            BuildFire(ui, column);
            BuildTabs(ui, column);
            BuildRows(ui, column);
            ui.Spacer(column); // [닫기]는 탭과 상관없이 늘 맨 아래예요 (게시판 57)
            TextStyle notice = TextStyle.Body(10, UiTheme.Muted).Aligned(TextAlignmentOptions.Center);
            _notice = ui.Text(column, string.Empty, notice);
            _close = ui.ActionButton(column, "닫기", ButtonKind.Secondary);
            UiFactory.Size(_close, -1f, 44f);
            Hookup();
        }

        /// <inheritdoc />
        protected override void Wire() => Hookup();

        // 탭과 [닫기]를 이어요. 만들 때도, 실행할 때도 불러요 (눌림 연결은 씬에 저장되지 않아요).
        private void Hookup()
        {
            for (int i = 0; i < _tabButtons.Length; i++)
            {
                MoneyTab tab = s_tabs[i];
                _tabButtons[i].OnClick(() => TabPicked?.Invoke(tab));
            }

            _close.OnClick(() => Closed?.Invoke());
        }

        private void BuildFire(UiFactory ui, Transform column)
        {
            RectTransform block = ui.ColumnNode(column, "파이어족", 3);
            _fire = ui.Text(block, string.Empty, TextStyle.Strong(12, UiTheme.Ink));
            ClayBox track = ui.Box(block, "막대", new BoxStyle(UiTheme.Track, UiTheme.Ink, 6, 1.5f, 0));
            UiFactory.Size(track, -1f, FireBarHeight);
            _fireBar = ui.Node(track.Rect, "채움");
            float inset = UiFactory.Px(1.5f);
            _fireBar.anchorMin = Vector2.zero;
            _fireBar.anchorMax = new Vector2(0.5f, 1f);
            _fireBar.offsetMin = new Vector2(inset, inset);
            _fireBar.offsetMax = new Vector2(0f, -inset);
            ui.Rounded(_fireBar, UiTheme.Good, 4.5f);
        }

        private void BuildTabs(UiFactory ui, Transform column)
        {
            RectTransform row = ui.RowNode(column, "탭", 6);
            _tabButtons = new ClayButton[s_tabs.Length];
            _tabBoxes = new ClayBox[s_tabs.Length];
            for (int i = 0; i < s_tabs.Length; i++)
            {
                _tabButtons[i] = SmallButton(ui, row, TabHeight, 12f, out _tabBoxes[i]);
                _tabButtons[i].SetLabel(s_tabNames[i]);
            }
        }

        // 지금 탭은 연두 바탕에 주색 테두리로 눈에 띄게 해요 (옷장 고른 칸과 같은 모양).
        private void ShowTabs(MoneyTab current)
        {
            for (int i = 0; i < s_tabs.Length; i++)
            {
                bool on = s_tabs[i] == current;
                _tabBoxes[i].SetColors(on ? UiTheme.Wealth : UiTheme.Surface, on ? UiTheme.Primary : UiTheme.Line);
            }
        }

        /// <summary>
        /// 줄 안팎에 쓰는 작은 버튼이에요: 폭은 같은 줄 버튼끼리 똑같이 나누고, 긴 글자는 두 줄까지 줄여서 담아요.
        /// </summary>
        private static ClayButton SmallButton(UiFactory ui, Transform row, float height, float size, out ClayBox box)
        {
            box = ui.Box(row, "버튼", new BoxStyle(UiTheme.Surface, UiTheme.Ink, 10, 2, 0));
            UiFactory.Size(box, -1f, height);
            UiFactory.EqualWidth(box);
            ui.Row(box, 0, 2, 4).childAlignment = TextAnchor.MiddleCenter;
            TextStyle style = TextStyle.Strong(size, UiTheme.Ink).Aligned(TextAlignmentOptions.Center);
            TextMeshProUGUI label = ui.Text(box.Rect, string.Empty, style);
            UiFactory.EqualWidth(label);
            label.enableAutoSizing = true;
            label.fontSizeMin = UiFactory.Px(8f);
            label.fontSizeMax = UiFactory.Px(size) * ui.TextScale;
            ClayButton button = box.gameObject.AddComponent<ClayButton>();
            button.Init(box, ui.Pressable(box), label, ButtonKind.Secondary);
            return button;
        }
    }
}
