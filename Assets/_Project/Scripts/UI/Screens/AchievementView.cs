using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NthLife.UI
{
    /// <summary>
    /// SCR-22 업적·출석: 연속 출석, 환생석, 칭호 줄과 업적 18줄 목록을 한 화면에 보여 줘요 (결정 6·32, 358).
    /// 옷장처럼 화면을 덮고 [닫기]로 돌아가요. 가진 칭호는 작은 칩 버튼이에요: 누르면 달고, 단 칭호를 누르면 벗어요 (결정 381).
    /// </summary>
    public sealed class AchievementView : ScreenView
    {
        /// <summary>머리 줄 이름.</summary>
        public const string HeaderName = "머리";

        /// <summary>[닫기] 알약 이름.</summary>
        public const string CloseName = "닫기";

        /// <summary>칭호 칩을 담는 칸 이름.</summary>
        public const string TitleChipsName = "칭호 칩";

        private const float LockedAlpha = 0.55f;
        // 칩 칸은 가장 긴 칭호("월화수목금금금" 7자, 글자 11)가 들어가는 폭이에요. 카드 안쪽 폭 300에 세 칸이 줄바꿈돼요 (제안).
        private const float ChipWidth = 94f;
        private const float ChipHeight = 26f;
        private const float ChipGap = 6f;

        [SerializeField] private TextMeshProUGUI _attendance;
        [SerializeField] private TextMeshProUGUI _stones;
        [SerializeField] private TextMeshProUGUI _titles;
        [SerializeField] private RectTransform _chips;
        [SerializeField] private RectTransform _list;
        [SerializeField] private Button _close;

        /// <summary>[닫기]를 눌렀을 때.</summary>
        public event Action Closed;

        /// <summary>값을 보여 줘요. 업적 줄은 다시 만들어요.</summary>
        public void Bind(AchievementScreenData data)
        {
            _attendance.text = data.Attendance;
            _stones.text = data.Stones;
            _titles.text = data.Titles;
            _titles.gameObject.SetActive(data.TitleChips.Count == 0); // 칩이 있으면 "아직 없어요" 글은 숨겨요
            BindChips(data);
            Clear(_list);
            foreach (AchievementLine line in data.Lines)
            {
                Row(line);
            }
        }

        /// <inheritdoc />
        protected override void Build(UiFactory ui)
        {
            RectTransform column = ScreenColumn(ui);
            BuildHeader(ui, column);
            ClayBox summary = ui.Box(column, "출석과 칭호", BoxStyle.Card(UiTheme.Surface));
            ui.Column(summary, 4, 12, 14);
            _attendance = ui.Text(summary.Rect, string.Empty, TextStyle.Strong(14, UiTheme.Ink));
            _stones = ui.Text(summary.Rect, string.Empty, TextStyle.Strong(13, UiTheme.SubInk));
            ui.Text(summary.Rect, "칭호", TextStyle.Body(11, UiTheme.Muted));
            _titles = ui.Text(summary.Rect, string.Empty, TextStyle.Strong(12, UiTheme.Ink));
            _chips = BuildChips(ui, summary.Rect);
            _list = ScreenParts.ScrollList(ui, column);
        }

        /// <inheritdoc />
        protected override void Wire()
        {
            _close.onClick.RemoveAllListeners();
            _close.onClick.AddListener(() => Closed?.Invoke());
        }

        // 칭호 칩 칸: 고정 크기 칸을 가로로 놓다가 폭이 모자라면 다음 줄로 넘겨요 (칭호 여섯 개 = 두 줄).
        private static RectTransform BuildChips(UiFactory ui, Transform parent)
        {
            RectTransform node = ui.Node(parent, TitleChipsName);
            var grid = node.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(UiFactory.Px(ChipWidth), UiFactory.Px(ChipHeight));
            grid.spacing = new Vector2(UiFactory.Px(ChipGap), UiFactory.Px(ChipGap));
            grid.childAlignment = TextAnchor.UpperLeft;
            return node;
        }

        private void BindChips(AchievementScreenData data)
        {
            Clear(_chips);
            foreach (TitleChip chip in data.TitleChips)
            {
                Color fill = chip.Worn ? UiTheme.GoodSoft : UiTheme.Surface;
                ClayBox box = Ui.Box(_chips, chip.Name, BoxStyle.Pill(fill));
                Ui.Row(box, 0, 0, 4).childAlignment = TextAnchor.MiddleCenter;
                Color ink = chip.Worn ? UiTheme.Good : UiTheme.Ink;
                TextStyle style = TextStyle.Strong(11, ink).Aligned(TextAlignmentOptions.Center);
                UiFactory.Flex(UiFactory.NoWrap(Ui.Text(box.Rect, chip.Name, style)), 1f, 0f);
                Action tap = chip.Tap;
                Button button = Ui.Pressable(box);
                button.onClick.AddListener(() => tap?.Invoke());
            }
        }

        private void BuildHeader(UiFactory ui, Transform column)
        {
            RectTransform header = ui.RowNode(column, HeaderName, 8);
            header.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleLeft;
            ui.Text(header, "업적·출석", TextStyle.Heading(26));
            ui.Spacer(header);
            ClayBox close = ui.Box(header, CloseName, BoxStyle.Pill(UiTheme.Surface));
            ui.Row(close, 0, 6, 14);
            ui.Text(close.Rect, "닫기", TextStyle.Strong(13, UiTheme.Ink));
            _close = ui.Pressable(close);
        }

        // 받은 줄은 연두 바탕, 아직 켜지지 않은 줄은 이름과 조건만 흐리게 해서 "준비 중" 꼬리표는 또렷해요.
        private void Row(AchievementLine line)
        {
            ClayBox card = Ui.Box(_list, line.Name, BoxStyle.Card(line.Done ? UiTheme.Wealth : UiTheme.Surface));
            Ui.Column(card, 3, 9, 12);
            RectTransform top = Ui.RowNode(card.Rect, "이름", 6);
            UiFactory.Flex(Ui.Text(top, line.Name, TextStyle.Heading(15)), 1f, 0f);
            Ui.Tag(top, line.Reward, UiTheme.Money, UiTheme.Ink);
            RectTransform bottom = Ui.RowNode(card.Rect, "조건", 6);
            string goal = line.Progress.Length > 0 ? $"{line.Condition} · {line.Progress}" : line.Condition;
            TextMeshProUGUI condition = Ui.Text(bottom, goal, TextStyle.Body(11, UiTheme.SubInk));
            UiFactory.Flex(condition, 1f, 0f);
            if (line.Done)
            {
                Ui.Tag(bottom, "받았어요", UiTheme.GoodSoft, UiTheme.Good);
            }
            else if (line.Locked)
            {
                Ui.Tag(bottom, "준비 중", UiTheme.Disabled, UiTheme.DisabledInk);
                top.gameObject.AddComponent<CanvasGroup>().alpha = LockedAlpha;
                condition.gameObject.AddComponent<CanvasGroup>().alpha = LockedAlpha;
            }
        }
    }
}
