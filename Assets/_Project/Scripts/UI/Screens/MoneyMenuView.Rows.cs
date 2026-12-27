using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NthLife.UI
{
    /// <summary>
    /// [돈] 메뉴의 줄 목록이에요. 줄 8개를 미리 만들어 두고(줄마다 글자·버튼 5개·그래프 칸), 쓰지 않는 것은 숨겨요.
    /// 그래프는 달마다 작은 막대 하나예요 (처음 가격부터 12달말까지 13칸, 구현계획_돈메뉴 M8).
    /// </summary>
    public sealed partial class MoneyMenuView
    {
        private const float RowButtonHeight = 36f; // 큰 글자로 두 줄(보증금)이 들어가요
        private const float GraphHeight = 40f;
        private const float InlineWidth = 52f;
        private const int GraphBars = 13;
        private const float BarGap = 0.008f; // 막대 사이 틈 (칸 폭의 비율)
        private const float MinBar = 0.15f; // 가장 낮은 막대도 이만큼은 보이게

        [SerializeField] private RowSlot[] _rows;

        [Serializable]
        private sealed class RowSlot
        {
            public GameObject Root;
            public TextMeshProUGUI Text;
            public GameObject ButtonRow;
            public TextMeshProUGUI Inline;
            public ClayButton[] Buttons;
            public ClayBox[] Boxes;
            public GameObject Graph;
            public RectTransform[] Bars;
        }

        /// <summary>그래프 막대 i의 높이 비율(0~1)이에요: 가장 낮은 값 MinBar, 가장 높은 값 1, 모두 같으면 한가운데예요.</summary>
        public static float BarHeight(long[] bars, int i)
        {
            long low = long.MaxValue;
            long high = long.MinValue;
            foreach (long value in bars)
            {
                low = Math.Min(low, value);
                high = Math.Max(high, value);
            }

            return high == low ? 0.5f : MinBar + (1f - MinBar) * (bars[i] - low) / (high - low);
        }

        private void BuildRows(UiFactory ui, Transform column)
        {
            RectTransform list = ui.ColumnNode(column, "줄 목록", 5);
            _rows = new RowSlot[MoneyPresenter.MaxRows];
            for (int i = 0; i < _rows.Length; i++)
            {
                _rows[i] = BuildRow(ui, list);
            }
        }

        private static RowSlot BuildRow(UiFactory ui, Transform list)
        {
            RectTransform root = ui.ColumnNode(list, "줄", 2);
            var slot = new RowSlot { Root = root.gameObject };
            slot.Text = ui.Text(root, string.Empty, TextStyle.Strong(11, UiTheme.Ink));
            RectTransform buttons = ui.RowNode(root, "버튼 줄", 4);
            slot.ButtonRow = buttons.gameObject;
            slot.Inline = UiFactory.NoWrap(ui.Text(buttons, string.Empty, TextStyle.Strong(11, UiTheme.SubInk)));
            UiFactory.Size(slot.Inline, InlineWidth, -1f);
            slot.Buttons = new ClayButton[MoneyPresenter.MaxRowButtons];
            slot.Boxes = new ClayBox[MoneyPresenter.MaxRowButtons];
            for (int i = 0; i < slot.Buttons.Length; i++)
            {
                slot.Buttons[i] = SmallButton(ui, buttons, RowButtonHeight, 11f, out slot.Boxes[i]);
            }

            BuildGraph(ui, root, slot);
            return slot;
        }

        private static void BuildGraph(UiFactory ui, Transform root, RowSlot slot)
        {
            ClayBox graph = ui.Box(root, "그래프", new BoxStyle(UiTheme.Track, UiTheme.Ink, 8, 1.5f, 0));
            UiFactory.Size(graph, -1f, GraphHeight);
            slot.Graph = graph.gameObject;
            slot.Bars = new RectTransform[GraphBars];
            for (int i = 0; i < GraphBars; i++)
            {
                RectTransform bar = ui.Node(graph.Rect, "막대");
                bar.gameObject.AddComponent<Image>().raycastTarget = false;
                slot.Bars[i] = bar;
            }
        }

        private void BindRows(MoneyMenuData data)
        {
            for (int i = 0; i < _rows.Length; i++)
            {
                BindRow(_rows[i], i < data.Rows.Count ? data.Rows[i] : null);
            }
        }

        private static void BindRow(RowSlot slot, MoneyRow row)
        {
            slot.Root.SetActive(row != null);
            if (row == null)
            {
                return;
            }

            bool hasText = !string.IsNullOrEmpty(row.Text);
            slot.Text.gameObject.SetActive(hasText && !row.Inline);
            slot.Text.text = row.Text;
            slot.Inline.gameObject.SetActive(hasText && row.Inline);
            slot.Inline.text = row.Text;
            slot.ButtonRow.SetActive(row.Buttons.Count > 0);
            for (int i = 0; i < slot.Buttons.Length; i++)
            {
                BindButton(slot, i, i < row.Buttons.Count ? row.Buttons[i] : null);
            }

            BindGraph(slot, row.Bars);
        }

        private static void BindButton(RowSlot slot, int i, CardButton data)
        {
            ClayButton button = slot.Buttons[i];
            button.gameObject.SetActive(data != null);
            if (data == null)
            {
                return;
            }

            button.SetLabel(data.Label);
            button.SetInteractable(data.Enabled);
            if (data.Selected && data.Enabled)
            {
                slot.Boxes[i].SetColors(UiTheme.Wealth, UiTheme.Primary);
            }

            button.OnClick(data.Click);
        }

        // 막대는 칸마다 폭 1/13. 처음 가격보다 오른 달은 초록, 내린 달은 빨강이에요.
        private static void BindGraph(RowSlot slot, long[] bars)
        {
            slot.Graph.SetActive(bars != null);
            if (bars == null)
            {
                return;
            }

            for (int i = 0; i < slot.Bars.Length; i++)
            {
                slot.Bars[i].gameObject.SetActive(i < bars.Length);
                if (i < bars.Length)
                {
                    PlaceBar(slot.Bars[i], i, BarHeight(bars, i), bars[i] >= bars[0]);
                }
            }
        }

        private static void PlaceBar(RectTransform bar, int i, float height, bool up)
        {
            bar.anchorMin = new Vector2((i + BarGap) / GraphBars, 0f);
            bar.anchorMax = new Vector2((i + 1 - BarGap) / GraphBars, height);
            bar.offsetMin = bar.offsetMax = Vector2.zero;
            bar.GetComponent<Image>().color = up ? UiTheme.Good : UiTheme.Danger;
        }
    }
}
