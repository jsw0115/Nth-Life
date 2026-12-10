using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NthLife.UI
{
    /// <summary>
    /// SCR-22 업적·출석: 연속 출석, 환생석, 칭호 줄과 업적 18줄 목록을 한 화면에 보여 줘요 (결정 6·32, 358).
    /// 옷장처럼 화면을 덮고 [닫기]로 돌아가요. 칭호 칩은 구현계획_출석업적 Task 5에서 더해요.
    /// </summary>
    public sealed class AchievementView : ScreenView
    {
        /// <summary>머리 줄 이름.</summary>
        public const string HeaderName = "머리";

        /// <summary>[닫기] 알약 이름.</summary>
        public const string CloseName = "닫기";

        private const float LockedAlpha = 0.55f;

        [SerializeField] private TextMeshProUGUI _attendance;
        [SerializeField] private TextMeshProUGUI _stones;
        [SerializeField] private TextMeshProUGUI _titles;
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
            _list = ScreenParts.ScrollList(ui, column);
        }

        /// <inheritdoc />
        protected override void Wire()
        {
            _close.onClick.RemoveAllListeners();
            _close.onClick.AddListener(() => Closed?.Invoke());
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
            TextMeshProUGUI condition = Ui.Text(bottom, line.Condition, TextStyle.Body(11, UiTheme.SubInk));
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
